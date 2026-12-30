using System.Collections.Generic;
using System.Linq;
using Audio.Interface;
using FishNet;
using FishNet.Broadcast;
using FishNet.Managing;
using FishNet.Serializing;
using FishNet.Transporting;
using SDModKit.Content;
using SDModKit.Game;
using Ships.Parts.Common;
using Ships.Parts.Common.Model;
using Ships.Parts.Common.Utils;
using UnityEngine;
using PartKey = System.ValueTuple<uint, ushort>;

namespace MaterialAutomation
{
    /// <summary>Tells every player what a Trash Chute has just destroyed.</summary>
    internal static class TrashLink
    {
        internal struct Gone : IBroadcast
        {
            public uint Ship;
            public ushort Part;
            public uint Item;
            public byte Shown;
        }

        private static readonly Dictionary<PartKey, TrashPiece> Pieces = new Dictionary<PartKey, TrashPiece>();
        private static bool _serialised;

        public static void Clear() => Pieces.Clear();
        public static void Add(uint ship, ushort part, TrashPiece piece) => Pieces[(ship, part)] = piece;

        public static void Listen(NetworkManager network)
        {
            if (!_serialised)
            {
                _serialised = true;
                GenericWriter<Gone>.SetWrite((Writer writer, Gone gone) =>
                {
                    writer.WriteUInt32(gone.Ship);
                    writer.WriteUInt16(gone.Part);
                    writer.WriteUInt32(gone.Item);
                    writer.WriteUInt8Unpacked(gone.Shown);
                });
                GenericReader<Gone>.SetRead((Reader reader) => new Gone
                {
                    Ship = reader.ReadUInt32(),
                    Part = reader.ReadUInt16(),
                    Item = reader.ReadUInt32(),
                    Shown = reader.ReadUInt8Unpacked()
                });
            }
            network.ClientManager.RegisterBroadcast<Gone>(OnGone);
        }

        private static void OnGone(Gone gone, Channel channel)
        {
            if (Pieces.TryGetValue((gone.Ship, gone.Part), out TrashPiece piece) && piece != null && piece.isActiveAndEnabled) piece.Drop(gone.Item, gone.Shown);
        }

        public static void Send(ContentPart part, uint item, int destroyed)
        {
            NetworkManager network = InstanceFinder.NetworkManager;
            if (destroyed <= 0 || network == null || !network.IsServerStarted) return;
            network.ServerManager.Broadcast(new Gone { Ship = part.ShipId, Part = part.PartId, Item = item, Shown = (byte)TrashDrop.Shown(destroyed) });
        }
    }

    /// <summary>
    /// Shows destroyed items falling into the bin. They are bare pictures of the items, with no body to bump into
    /// and nothing to pick up, and they only exist on each player's own screen.
    /// </summary>
    public sealed class TrashPiece : MonoBehaviour, IContextAwarePart
    {
        private const int Most = 12;
        private const float SeenFrom = 40f;

        private sealed class Falling { public Transform Body; public float Age, Size; public Vector3 Side, Spin; public bool Loud; }
        private readonly List<Falling> _falling = new List<Falling>();
        private float _nextSound;

        public void SetContext(ShipPartContext context) => TrashLink.Add(context.Part.ShipId, context.Part.PartId, this);

        internal void Drop(uint item, int count)
        {
            Camera eye = Camera.main;
            if (eye != null && (eye.transform.position - transform.position).sqrMagnitude > SeenFrom * SeenFrom) return;
            for (int i = 0; i < count && _falling.Count < Most; i++)
            {
                Transform body = Copy(item, out float size);
                if (body == null) return;
                _falling.Add(new Falling
                {
                    // One after the other. A negative age is still waiting.
                    Body = body, Age = -0.13f * i - Random.Range(0f, 0.06f), Size = size, Loud = i == 0,
                    Side = new Vector3(Random.Range(-0.09f, 0.09f), 0f, Random.Range(-0.07f, 0.07f)), Spin = Random.onUnitSphere * 200f
                });
            }
        }

        private void Update()
        {
            for (int i = _falling.Count - 1; i >= 0; i--)
            {
                Falling one = _falling[i];
                float before = one.Age;
                one.Age += Time.deltaTime;
                if (one.Loud && before < TrashDrop.Fall && one.Age >= TrashDrop.Fall) Thud();
                if (one.Body == null || TrashDrop.Done(one.Age))
                {
                    if (one.Body != null) Destroy(one.Body.gameObject);
                    _falling.RemoveAt(i);
                    continue;
                }
                one.Body.localPosition = one.Side + Vector3.up * TrashDrop.Height(one.Age);
                one.Body.localScale = Vector3.one * (one.Size * TrashDrop.Scale(one.Age));
                if (one.Age < TrashDrop.Fall) one.Body.Rotate(one.Spin * Time.deltaTime, Space.Self);
            }
        }

        /// <summary>At most twice a second, however much is thrown out.</summary>
        private void Thud()
        {
            if (Time.time < _nextSound) return;
            _nextSound = Time.time + 0.45f;
            GameRefs.Service<IAudioPlayer>()?.PlayAudioEvent3D("event:/Tools/RemovePart", gameObject);
        }

        /// <summary>Copies only what can be seen of an item, and says how to scale it to the size of the bin.</summary>
        private Transform Copy(uint item, out float size)
        {
            size = 1f;
            GameObject model = (ItemCatalog.ById(item) ?? ContentItems.Get(item))?.itemObject;
            if (model == null) return null;
            Transform root = model.transform;
            LODGroup detail = model.GetComponentInChildren<LODGroup>(true);
            Renderer[] nearest = detail == null || detail.lodCount == 0 ? null : detail.GetLODs()[0].renderers;
            var body = new GameObject("MATrash") { layer = gameObject.layer }.transform;
            body.SetParent(transform, false);
            body.localScale = Vector3.zero;
            var holder = new GameObject("MATrashModel") { layer = gameObject.layer }.transform;
            holder.SetParent(body, false);
            bool any = false;
            Bounds bounds = default;
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                MeshRenderer look = filter.GetComponent<MeshRenderer>();
                if (filter.sharedMesh == null || look == null || !look.enabled || !Visible(filter.transform, root) || nearest != null && !nearest.Contains(look)) continue;
                Matrix4x4 place = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var copy = new GameObject("MATrashMesh") { layer = gameObject.layer };
                copy.transform.SetParent(holder, false);
                copy.transform.localPosition = place.GetColumn(3);
                copy.transform.localRotation = place.rotation;
                copy.transform.localScale = place.lossyScale;
                copy.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                MeshRenderer shown = copy.AddComponent<MeshRenderer>();
                shown.sharedMaterials = look.sharedMaterials;
                shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Bounds mesh = filter.sharedMesh.bounds;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = place.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1)));
                    if (any) bounds.Encapsulate(corner);
                    else { bounds = new Bounds(corner, Vector3.zero); any = true; }
                }
            }
            float longest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (!any || longest < 0.0001f) { Destroy(body.gameObject); return null; }
            holder.localPosition = -bounds.center;
            body.localRotation = Random.rotation;
            size = TrashDrop.Size / longest;
            return body;
        }

        private static bool Visible(Transform piece, Transform root)
        {
            for (; piece != null && piece != root; piece = piece.parent) if (!piece.gameObject.activeSelf) return false;
            return true;
        }

        private void OnDisable()
        {
            foreach (Falling one in _falling) if (one.Body != null) Destroy(one.Body.gameObject);
            _falling.Clear();
        }
    }
}
