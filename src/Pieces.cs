using System.Collections.Generic;
using System.Linq;
using Audio.Interface;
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

namespace MaterialAutomation
{
    /// <summary>A piece of a model that knows which part it belongs to.</summary>
    public abstract class LivePiece : MonoBehaviour, IContextAwarePart
    {
        internal ShipPartContext Context { get; private set; }
        /// <summary>True on a part standing on a ship, never on the pattern that parts are copied from.</summary>
        internal bool Placed { get; private set; }

        public void SetContext(ShipPartContext context)
        {
            Context = context;
            if (Placed) return;
            Placed = true;
            OnPlaced();
        }

        protected virtual void OnPlaced() { }

        private protected bool TryView(out StatusLink.View view)
        {
            view = default(StatusLink.View);
            return Placed && StatusLink.TryGet(Context.Part.ShipId, Context.Part.PartId, out view);
        }

        protected float Level(float without) => TryView(out StatusLink.View view) ? view.Level : without;

        internal bool TryPart(out StatefulPart part)
        {
            part = null;
            return Placed && Context.ShipStateRead != null && Context.ShipStateRead.TryGetStatefulPart(Context.Part.PartId, out part);
        }
    }

    /// <summary>A piece of a model that does something while its machine is working.</summary>
    public abstract class WorkingPiece : LivePiece
    {
        private StorageState _last;
        private float _lastChange = -100f;
        /// <summary>How long after its last change a joined player's machine still counts as working.</summary>
        protected virtual float Linger => 20f;
        /// <summary>One of the game's own looping sounds, heard while the machine works.</summary>
        protected virtual string Loop => null;
        private bool _leads, _humming;
        /// <summary>Only one piece of a model makes the sound.</summary>
        protected bool Leads => _leads;
        private float _nextHum;

        protected override void OnPlaced()
        {
            // A model can have several moving pieces. Only the first makes the sound.
            _leads = transform.parent == null || transform.parent.GetComponentsInChildren<WorkingPiece>(true)[0] == this;
            Prepare();
        }

        protected virtual void Prepare() { }

        /// <summary>Starts or stops the looping sound. Asks again now and then, because the game may have dropped it.</summary>
        protected void Hum(bool on)
        {
            if (!_leads || Loop == null || (on ? _humming && Time.time < _nextHum : !_humming)) return;
            IAudioPlayer audio = GameRefs.Service<IAudioPlayer>();
            _humming = on;
            _nextHum = Time.time + 1f;
            if (audio == null) return;
            if (on) audio.PlayAudioEvent3D(Loop, gameObject);
            else audio.StopAudioEvent3D(Loop, gameObject);
        }

        protected void PlayOnce(string sound)
        {
            if (_leads) GameRefs.Service<IAudioPlayer>()?.PlayAudioEvent3D(sound, gameObject);
        }

        protected virtual void OnDisable() => Hum(false);

        protected bool Working()
        {
            if (!Placed) return false;
            if (StatusLink.TryGet(Context.Part.ShipId, Context.Part.PartId, out StatusLink.View view)) return view.Working;
            if (GameRefs.IsServer) return false;
            // Until the host has said how the machine is doing, a recent change in it stands in for "working".
            if (Context.ShipStateRead == null || !Context.ShipStateRead.TryGetStatefulPart(Context.Part.PartId, out StatefulPart part)) return false;
            if (!ReferenceEquals(part.State, _last))
            {
                if (_last != null) _lastChange = Time.time;
                _last = part.State as StorageState;
            }
            return Time.time - _lastChange < Linger;
        }
    }

    /// <summary>Turns drill bits, blades, rollers, rotors and fans.</summary>
    public sealed class Spinner : WorkingPiece
    {
        private const string Motor = "event:/Ships/DockingMagnet", Whine = "event:/Tools/MiningLaserSpark";
        /// <summary>The start of a piece's name, its top speed in degrees a second, and its sound.</summary>
        private static readonly (string Name, float Speed, string Sound)[] Kinds =
        {
            ("ma_spin_saw", 900f, Whine), ("ma_spin_bit", 220f, Motor), ("ma_spin_roller", 160f, Motor), ("ma_spin_spool", 50f, Motor),
            ("ma_spin_rotor", 700f, Motor), ("ma_spin_fan", 540f, Motor), ("ma_spin_meter", 240f, null)
        };

        private float _speed, _top = 220f;
        private string _sound = Motor;
        protected override float Linger => 4f;
        protected override string Loop => _sound;

        protected override void Prepare()
        {
            foreach (var kind in Kinds) if (name.StartsWith(kind.Name)) { _top = kind.Speed; _sound = kind.Sound; }
        }

        private void Update()
        {
            bool working = Working();
            Hum(working);
            // A fast turning piece spins faster the harder the machine works.
            float want = !working ? 0f : _top * Mathf.Lerp(0.35f, 1f, _top > 200f ? Level(1f) : 1f);
            _speed = Mathf.MoveTowards(_speed, want, 2f * _top * Time.deltaTime);
            if (_speed > 0f) transform.Rotate(0f, -_speed * Time.deltaTime, 0f, Space.Self);
        }
    }

    /// <summary>Moves a press's ram up and down.</summary>
    public sealed class Ram : WorkingPiece
    {
        private const float Stroke = 0.10f;
        private Vector3 _rest;
        private float _time;

        protected override void Prepare() => _rest = transform.localPosition;

        private void Update()
        {
            if (!Working() && _time <= 0f) return;
            // Always finishes its stroke, so it stops at the top.
            float before = _time;
            _time += Time.deltaTime / 1.5f;
            if (before < 0.5f && _time >= 0.5f) PlayOnce("event:/Ships/FuelAdded");
            if (_time >= 1f) _time = 0f;
            transform.localPosition = _rest + Vector3.down * (Stroke * Mathf.Sin(_time * Mathf.PI));
        }
    }

    /// <summary>Firelight in kilns, smelters and the foundry.</summary>
    public sealed class Fire : WorkingPiece
    {
        private Light _light;
        private float _heat;
        private readonly FireSound _sound = new FireSound();

        protected override void Prepare()
        {
            var fire = new GameObject("MAFire") { layer = gameObject.layer };
            fire.transform.SetParent(transform, false);
            fire.transform.localPosition = GetComponent<MeshFilter>().sharedMesh.bounds.center;
            _light = fire.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = new Color(1f, 0.5f, 0.2f);
            _light.range = 3f;
            _light.enabled = false;
        }

        private void Update()
        {
            if (_light == null) return;
            _heat = Mathf.MoveTowards(_heat, Working() ? 1f : 0f, Time.deltaTime);
            if (Leads) _sound.Play(gameObject, _heat);
            _light.enabled = _heat > 0f;
            _light.intensity = _heat * (2f + 0.5f * Mathf.PerlinNoise(Time.time * 5f, 0f));
        }

        protected override void OnDisable() => _sound.Stop();
    }

    /// <summary>An assembler's arm. Turns to a place on the table, goes down, comes up and turns to the next.</summary>
    public sealed class Arm : WorkingPiece
    {
        private const float Beat = 1.1f, Down = 0.05f;
        private Vector3 _rest;
        private Quaternion _turn;
        private float _time, _from, _to;
        private int _step;
        protected override string Loop => "event:/Ships/DockingMagnet";

        protected override void Prepare()
        {
            _rest = transform.localPosition;
            _turn = transform.localRotation;
            // The second arm of a pair works half a beat behind the first.
            if (name.StartsWith("ma_arm_b")) _step = 2;
        }

        private void Update()
        {
            bool working = Working();
            Hum(working);
            if (!working && _time <= 0f) return;
            _time += Time.deltaTime / Beat;
            if (_time >= 1f)
            {
                _time = 0f;
                _step = (_step + 1) % 5;
                _from = _to;
                // Always the same places in the same order, so all pieces of one arm move as one.
                _to = working ? new[] { 0f, 50f, -35f, 80f, -70f }[_step] : _from;
            }
            float turn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_time / 0.5f)), dip = Mathf.Sin(Mathf.Clamp01((_time - 0.5f) / 0.5f) * Mathf.PI);
            transform.localRotation = _turn * Quaternion.Euler(0f, Mathf.Lerp(_from, _to, turn), 0f);
            transform.localPosition = _rest + Vector3.down * (Down * dip);
        }
    }

    /// <summary>The lights in an electrolyzer's chambers, which glow in turn while it works.</summary>
    public sealed class Cell : WorkingPiece
    {
        private Material _glow;
        private float _heat;
        protected override string Loop => "event:/Ships/DockingMagnet";

        protected override void Prepare() => _glow = Glow.Make(GetComponent<MeshRenderer>());

        private void Update()
        {
            if (_glow == null) return;
            bool working = Working();
            Hum(working);
            _heat = Mathf.MoveTowards(_heat, working ? 1f : 0f, Time.deltaTime);
            float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * 4f + transform.localPosition.x * 9f);
            _glow.SetColor("_BaseColor", Color.Lerp(new Color(0.10f, 0.22f, 0.26f), new Color(0.55f, 1f, 1f) * pulse, _heat));
        }
    }

    /// <summary>Materials that shine by themselves.</summary>
    internal static class Glow
    {
        private static Shader _shader;
        private static readonly Dictionary<Color, Material> Shared = new Dictionary<Color, Material>();

        private static Shader Unlit => _shader != null ? _shader : _shader = Shader.Find("Universal Render Pipeline/Unlit");

        /// <summary>One material for every piece of the same colour.</summary>
        public static Material Of(Color colour)
        {
            if (Shared.TryGetValue(colour, out Material found) && found != null) return found;
            if (Unlit == null) return null;
            found = new Material(Unlit) { name = "ma_glow", hideFlags = HideFlags.DontUnloadUnusedAsset };
            found.SetColor("_BaseColor", colour);
            return Shared[colour] = found;
        }

        /// <summary>A material of its own for a piece whose colour keeps changing.</summary>
        public static Material Make(MeshRenderer renderer)
        {
            if (renderer == null || Unlit == null) return null;
            return renderer.material = new Material(Unlit) { name = "ma_glow_own" };
        }

        /// <summary>The same colour for a fluid everywhere: on tanks, on screens and in the terminal.</summary>
        public static Color Fluid(uint id)
            => id == Goods.Ethanol ? new Color(1f, 0.62f, 0.2f) : id == Goods.Oxygen ? new Color(0.35f, 0.85f, 1f) : id == Goods.Hydrogen ? new Color(0.72f, 0.5f, 1f) : new Color(0.75f, 0.8f, 0.85f);

        public static Color Of(Lamp lamp)
        {
            switch (lamp)
            {
                case Lamp.Running: return new Color(0.25f, 1f, 0.35f);
                case Lamp.Waiting: return new Color(1f, 0.85f, 0.15f);
                case Lamp.Blocked: return new Color(1f, 0.2f, 0.15f);
                case Lamp.NoPower: return new Color(0.2f, 0.5f, 1f);
                case Lamp.Idle: return new Color(0.92f, 0.95f, 1f);
                default: return new Color(0.07f, 0.08f, 0.09f);
            }
        }
    }

    /// <summary>The status light.</summary>
    public sealed class LampPiece : LivePiece
    {
        private MeshRenderer _renderer;
        private Lamp _shown = (Lamp)255;
        private float _next;

        protected override void OnPlaced() => _renderer = GetComponent<MeshRenderer>();

        private void Update()
        {
            if (_renderer == null || Time.time < _next) return;
            _next = Time.time + 0.25f;
            Lamp lamp = TryView(out StatusLink.View view) ? view.Lamp : Lamp.Off;
            if (lamp == _shown) return;
            Material glow = Glow.Of(Glow.Of(lamp));
            if (glow == null) return;
            _shown = lamp;
            _renderer.sharedMaterial = glow;
        }
    }

    /// <summary>The level in a tank's window or on a silo. Reads the part itself, which every player has.</summary>
    public sealed class LevelPiece : LivePiece
    {
        private MeshRenderer _renderer;
        private Vector3 _full;
        private float _level = -1f, _next, _want;
        private uint _fluid = uint.MaxValue;

        protected override void OnPlaced()
        {
            _renderer = GetComponent<MeshRenderer>();
            _full = transform.localScale;
        }

        private void Update()
        {
            if (_renderer == null) return;
            if (Time.time >= _next)
            {
                _next = Time.time + 0.2f;
                Read();
            }
            if (Mathf.Abs(_level - _want) < 0.0005f) return;
            _level = _level < 0f ? _want : Mathf.MoveTowards(_level, _want, Time.deltaTime * 0.7f);
            _renderer.enabled = _level > 0.002f;
            transform.localScale = new Vector3(_full.x, Mathf.Max(0.001f, _full.y * _level), _full.z);
        }

        private void Read()
        {
            _want = 0f;
            if (!TryPart(out StatefulPart part)) return;
            if (part.State is FluidTankState tank)
            {
                if (BigTank.TryGetSize(Context.Settings.id, out float size)) _want = Mathf.Clamp01(tank.FluidQuantity / size);
                if (tank.FluidItemId == _fluid) return;
                _fluid = tank.FluidItemId;
                Material glow = Glow.Of(Glow.Fluid(_fluid));
                if (glow != null) _renderer.sharedMaterial = glow;
            }
            else if (part.State is IStoragePart silo) _want = Mathf.Clamp01(ItemLogic.Kinds(silo).Sum(id => ItemLogic.Count(silo, id)) / (float)StorageSilo.Capacity);
        }
    }

    /// <summary>The wheel of a valve: a turn and a half between closed and open.</summary>
    public sealed class Wheel : LivePiece
    {
        private Quaternion _closed;
        private float _turn;

        protected override void OnPlaced() => _closed = transform.localRotation;

        private void Update()
        {
            float want = TryView(out StatusLink.View view) ? view.Level * 540f : 0f;
            if (Mathf.Approximately(_turn, want)) return;
            _turn = Mathf.MoveTowards(_turn, want, 420f * Time.deltaTime);
            transform.localRotation = _closed * Quaternion.Euler(0f, _turn, 0f);
        }
    }

    /// <summary>What the small screens on machines say.</summary>
    internal static class Signs
    {
        public static void Register()
        {
            Screens.Provide("ma_silo", Silo);
            Screens.Provide("ma_terminal", Terminal);
        }

        /// <summary>A screen does not know which part it is on. The status light beside it does.</summary>
        private static LivePiece Part(GameObject screen) => screen.transform.parent == null ? null : screen.transform.parent.GetComponentInChildren<LampPiece>(true);

        private static ScreenFrame Silo(GameObject screen)
        {
            LivePiece piece = Part(screen);
            if (piece == null || !piece.TryPart(out StatefulPart part) || !(part.State is IStoragePart silo)) return default(ScreenFrame);
            uint item = ItemLogic.Kinds(silo).FirstOrDefault();
            return new ScreenFrame { Text = item == 0 ? "Empty" : Materials.Name(item) + "\n" + ItemLogic.Count(silo, item).ToString("#,0") };
        }

        private static ScreenFrame Terminal(GameObject screen)
        {
            LivePiece piece = Part(screen);
            return new ScreenFrame { Text = piece != null && piece.Placed ? StatusLink.Sign(piece.Context.Part.ShipId, piece.Context.Part.PartId) : "" };
        }
    }
}
