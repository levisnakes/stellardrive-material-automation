using System.Collections.Generic;
using Audio.Interface;
using FishNet;
using FishNet.Broadcast;
using FishNet.Managing;
using FishNet.Serializing;
using FishNet.Transporting;
using SDModKit.Content;
using SDModKit.Game;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.Common;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.Parts.StateTypes;
using Ships.Parts.Common;
using Ships.Parts.Common.Model;
using Ships.Parts.Common.Utils;
using UnityEngine;
using PartKey = System.ValueTuple<uint, ushort>;

namespace MaterialAutomation
{
    /// <summary>Tells every player where each turret points and when it fires.</summary>
    internal static class TurretLink
    {
        internal struct Move : IBroadcast
        {
            public uint Ship;
            public ushort Part;
            public float Yaw, Pitch, Distance;
            public bool Firing;
        }

        internal struct View { public TurretAim Aim; public float Distance; public bool Firing; public float At; }

        private static readonly Dictionary<PartKey, View> Views = new Dictionary<PartKey, View>();
        private static NetworkManager _network;
        private static bool _serialised;

        public static bool TryGet(uint ship, ushort part, out View view) => Views.TryGetValue((ship, part), out view);
        public static void Clear() => Views.Clear();

        /// <summary>Called every frame, so a new game session is listened to as soon as it starts.</summary>
        public static void Update()
        {
            NetworkManager network = InstanceFinder.NetworkManager;
            if (network == null || network == _network || !(network.IsServerStarted || network.IsClientStarted)) return;
            if (!_serialised)
            {
                _serialised = true;
                GenericWriter<Move>.SetWrite((Writer writer, Move move) =>
                {
                    writer.WriteUInt32(move.Ship);
                    writer.WriteUInt16(move.Part);
                    writer.WriteSingle(move.Yaw);
                    writer.WriteSingle(move.Pitch);
                    writer.WriteSingle(move.Distance);
                    writer.WriteBoolean(move.Firing);
                });
                GenericReader<Move>.SetRead((Reader reader) => new Move
                {
                    Ship = reader.ReadUInt32(),
                    Part = reader.ReadUInt16(),
                    Yaw = reader.ReadSingle(),
                    Pitch = reader.ReadSingle(),
                    Distance = reader.ReadSingle(),
                    Firing = reader.ReadBoolean()
                });
            }
            _network = network;
            network.ClientManager.RegisterBroadcast<Move>(OnMove);
            TrashLink.Listen(network);
            StatusLink.Listen(network);
            PanelLink.Listen(network);
        }

        private static void OnMove(Move move, Channel channel)
            => Views[(move.Ship, move.Part)] = new View
            {
                Aim = new TurretAim { Yaw = move.Yaw, Pitch = move.Pitch }, Distance = move.Distance, Firing = move.Firing, At = Time.time
            };

        /// <summary>Sends ten times a second while the turret has a target, then once more when it stops.</summary>
        public static void Send(ContentPart part, TurretState turret, float deltaTime)
        {
            bool resting = !turret.Target.HasValue && !turret.Firing;
            turret.NextSend -= deltaTime;
            if (resting ? turret.Resting : turret.NextSend > 0f) return;
            turret.Resting = resting;
            turret.NextSend = 0.1f;
            NetworkManager network = InstanceFinder.NetworkManager;
            if (network == null || !network.IsServerStarted) return;
            network.ServerManager.Broadcast(new Move
            {
                Ship = part.ShipId, Part = part.PartId, Yaw = turret.Aim.Yaw, Pitch = turret.Aim.Pitch, Distance = turret.Distance, Firing = turret.Firing
            });
        }
    }

    /// <summary>Turns one piece of the turret. Pieces named ma_yaw_ turn round, pieces named ma_aim_ also tilt.</summary>
    public sealed class TurretPiece : MonoBehaviour, IContextAwarePart
    {
        private ShipPartContext _context;
        private bool _placed;
        private TurretAim _aim = new TurretAim { Pitch = 20f };
        private bool Tilts => name.StartsWith("ma_aim_");

        public void SetContext(ShipPartContext context)
        {
            _context = context;
            _placed = true;
            // One piece of the gun carries the beam.
            if (name == "ma_aim_light" && GetComponent<TurretBeam>() == null) gameObject.AddComponent<TurretBeam>();
        }

        internal bool TryView(out TurretLink.View view)
        {
            view = default;
            return _placed && TurretLink.TryGet(_context.Part.ShipId, _context.Part.PartId, out view);
        }

        /// <summary>The core in the turret. Joined players read it from the inventory, which the game shares with everyone.</summary>
        internal Core Core()
        {
            if (GameRefs.IsServer) return Machines.TryGet(_context.Part.ShipId, _context.Part.PartId, out Memory memory) && memory.Turret != null ? memory.Turret.Core : MaterialAutomation.Core.None;
            return _context.ShipStateRead != null && _context.ShipStateRead.TryGetStatefulPart(_context.Part.PartId, out StatefulPart part)
                ? MaterialAutomation.Core.In(part.State as IStoragePart) : MaterialAutomation.Core.None;
        }

        private void Update()
        {
            if (!TryView(out TurretLink.View view)) return;
            // Faster than the turret itself, so the gun never lags behind the shot.
            _aim = _aim.Towards(view.Aim, 2f * LaserTurret.DegreesPerSecond * Time.deltaTime);
            transform.localRotation = Quaternion.Euler(Tilts ? -_aim.Pitch : 0f, _aim.Yaw, 0f);
        }
    }

    /// <summary>The beam, its glow where it lands, and its sound.</summary>
    public sealed class TurretBeam : MonoBehaviour
    {
        private static readonly Color Glow = new Color(1f, 0.45f, 0.2f), BlueGlow = new Color(0.25f, 0.6f, 1f), WhiteGlow = new Color(0.9f, 0.95f, 1f);
        /// <summary>The game's name for the colour of its laser material.</summary>
        private const string BeamColour = "Color_bf5473cc1058405c9c4527f79a647fc4";
        private static readonly Dictionary<uint, Material> Beams = new Dictionary<uint, Material>();
        private TurretPiece _piece;
        private LineRenderer _line;
        private Light _light;
        private bool _on;
        private float _showUntil;

        private void Awake()
        {
            _piece = GetComponent<TurretPiece>();
            var beam = new GameObject("MABeam") { layer = gameObject.layer };
            beam.transform.SetParent(transform, false);
            _line = beam.AddComponent<LineRenderer>();
            _line.useWorldSpace = false;
            _line.positionCount = 2;
            _line.widthMultiplier = 0.09f;
            _line.numCapVertices = 4;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _line.SetPosition(0, new Vector3(0f, 0f, LaserTurret.Muzzle));
            var spot = new GameObject("MAGlow") { layer = gameObject.layer };
            spot.transform.SetParent(transform, false);
            _light = spot.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = Glow;
            _light.range = 6f;
            _light.intensity = 4f;
            _line.enabled = _light.enabled = false;
        }

        private void Update()
        {
            bool heard = _piece.TryView(out TurretLink.View view);
            // Each shot is short, so it is always shown long enough to see. An old message never leaves a beam on.
            if (heard && view.Firing && Time.time - view.At < 0.3f) _showUntil = Mathf.Max(_showUntil, view.At + 0.25f);
            bool on = heard && Time.time < _showUntil;
            if (on != _on) Switch(on);
            if (!on) return;
            float end = Mathf.Max(view.Distance, LaserTurret.Muzzle + 0.1f);
            if (view.Firing)
            {
                _line.SetPosition(1, new Vector3(0f, 0f, end));
                _light.transform.localPosition = new Vector3(0f, 0f, end - 0.3f);
            }
            _line.widthMultiplier = 0.09f + 0.025f * Mathf.Sin(Time.time * 70f);
        }

        private void Switch(bool on)
        {
            _on = on;
            if (on)
            {
                uint core = _piece.Core().Id;
                _line.sharedMaterial = Beam(core);
                _light.color = core == Core.Star ? WhiteGlow : core == Core.Laser ? BlueGlow : Glow;
            }
            _line.enabled = on && _line.sharedMaterial != null;
            _light.enabled = on;
            IAudioPlayer audio = GameRefs.Service<IAudioPlayer>();
            if (audio == null) return;
            if (on) audio.PlayAudioEvent3D("event:/Tools/MiningLaser", gameObject);
            else audio.StopAudioEvent3D("event:/Tools/MiningLaser", gameObject);
        }

        /// <summary>Orange like the mining tool without a core, blue with a Laser Core, white with a Star Core.</summary>
        private static Material Beam(uint core)
        {
            if (Beams.TryGetValue(core, out Material made) && made != null) return made;
            Material plain = ContentAssets.Material("LaserMat") ?? ContentAssets.Material("RecyclerToolVfxBeamParticle");
            if (core == 0 || plain == null || !plain.HasProperty(BeamColour)) return plain;
            made = new Material(plain) { hideFlags = HideFlags.DontUnloadUnusedAsset };
            made.SetColor(BeamColour, core == Core.Star ? new Color(26f, 28f, 32f) : new Color(3.7f, 15f, 36f));
            return Beams[core] = made;
        }

        private void OnDisable()
        {
            if (_on) Switch(false);
        }
    }
}
