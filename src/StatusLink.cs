using System.Collections.Generic;
using FishNet;
using FishNet.Broadcast;
using FishNet.Managing;
using FishNet.Serializing;
using FishNet.Transporting;
using SDModKit.Game;
using UnityEngine;
using PartKey = System.ValueTuple<uint, ushort>;

namespace MaterialAutomation
{
    /// <summary>
    /// Tells joined players how every machine is doing, for lights and moving parts. Only what has changed is sent, four
    /// times a second at most, and everything once every five seconds for players who have just joined.
    /// </summary>
    internal static class StatusLink
    {
        internal struct Batch : IBroadcast { public List<Entry> Entries; }
        internal struct Text : IBroadcast { public uint Ship; public ushort Part; public string Words; }
        internal struct Entry { public uint Ship; public ushort Part; public byte Bits, Level; }

        /// <summary>What there is to see on a machine.</summary>
        internal struct View { public Lamp Lamp; public bool Working; public float Level; public float At; }

        /// <summary>Entries in one message. Eight bytes each, so a message stays small.</summary>
        private const int PerBatch = 120;
        private const float Forget = 12f;
        private static readonly Dictionary<PartKey, View> Views = new Dictionary<PartKey, View>();
        private static readonly Dictionary<PartKey, ushort> Sent = new Dictionary<PartKey, ushort>();
        private static readonly Dictionary<PartKey, string> Words = new Dictionary<PartKey, string>(), SentWords = new Dictionary<PartKey, string>();
        private static bool _serialised;
        private static float _next, _nextAll;

        public static void Clear()
        {
            Views.Clear();
            Sent.Clear();
            Words.Clear();
            SentWords.Clear();
        }

        /// <summary>The host looks at the machine itself, everyone else at what the host last said.</summary>
        public static bool TryGet(uint ship, ushort part, out View view)
        {
            if (!GameRefs.IsServer) return Views.TryGetValue((ship, part), out view) && Time.unscaledTime - view.At < Forget;
            view = default(View);
            if (!Machines.TryGet(ship, part, out Memory memory)) return false;
            view = new View { Lamp = memory.Lamp, Working = memory.Working, Level = memory.Level };
            return true;
        }

        public static string Sign(uint ship, ushort part) => Words.TryGetValue((ship, part), out string words) ? words : "";
        /// <summary>Host only: what a terminal's screen says from now on.</summary>
        public static void Write(uint ship, ushort part, string words) => Words[(ship, part)] = words;

        public static void Listen(NetworkManager network)
        {
            if (!_serialised)
            {
                _serialised = true;
                GenericWriter<Batch>.SetWrite((Writer writer, Batch batch) =>
                {
                    writer.WriteUInt8Unpacked((byte)batch.Entries.Count);
                    foreach (Entry entry in batch.Entries)
                    {
                        writer.WriteUInt32(entry.Ship);
                        writer.WriteUInt16(entry.Part);
                        writer.WriteUInt8Unpacked(entry.Bits);
                        writer.WriteUInt8Unpacked(entry.Level);
                    }
                });
                GenericReader<Batch>.SetRead((Reader reader) =>
                {
                    var batch = new Batch { Entries = new List<Entry>() };
                    int count = reader.ReadUInt8Unpacked();
                    for (int i = 0; i < count; i++)
                        batch.Entries.Add(new Entry { Ship = reader.ReadUInt32(), Part = reader.ReadUInt16(), Bits = reader.ReadUInt8Unpacked(), Level = reader.ReadUInt8Unpacked() });
                    return batch;
                });
                GenericWriter<Text>.SetWrite((Writer writer, Text text) =>
                {
                    writer.WriteUInt32(text.Ship);
                    writer.WriteUInt16(text.Part);
                    writer.WriteString(text.Words);
                });
                GenericReader<Text>.SetRead((Reader reader) => new Text { Ship = reader.ReadUInt32(), Part = reader.ReadUInt16(), Words = reader.ReadStringAllocated() });
            }
            network.ClientManager.RegisterBroadcast<Batch>(OnBatch);
            network.ClientManager.RegisterBroadcast<Text>(OnText);
        }

        private static void OnBatch(Batch batch, Channel channel)
        {
            if (GameRefs.IsServer) return;
            foreach (Entry entry in batch.Entries)
                Views[(entry.Ship, entry.Part)] = new View { Lamp = (Lamp)(entry.Bits & 15), Working = (entry.Bits & 16) != 0, Level = entry.Level / 255f, At = Time.unscaledTime };
        }

        private static void OnText(Text text, Channel channel) { if (!GameRefs.IsServer) Words[(text.Ship, text.Part)] = text.Words; }

        /// <summary>Called every frame. Does nothing unless this is the host and someone has joined.</summary>
        public static void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.25f;
            NetworkManager network = InstanceFinder.NetworkManager;
            if (network == null || !network.IsServerStarted || network.ServerManager.Clients.Count < 2) return;
            bool all = Time.unscaledTime >= _nextAll;
            if (all) _nextAll = Time.unscaledTime + 5f;
            List<Entry> entries = null;
            foreach (KeyValuePair<uint, Dictionary<ushort, Memory>> ship in Machines.All)
            {
                foreach (KeyValuePair<ushort, Memory> machine in ship.Value)
                {
                    Memory memory = machine.Value;
                    byte bits = (byte)((byte)memory.Lamp | (memory.Working ? 16 : 0)), level = (byte)Mathf.RoundToInt(Mathf.Clamp01(memory.Level) * 255f);
                    // Small changes in a level wait for the next full round, so a slowly filling tank is not sent all the time.
                    ushort now = (ushort)(bits << 8 | level >> 4);
                    if (!all && Sent.TryGetValue((ship.Key, machine.Key), out ushort before) && before == now) continue;
                    Sent[(ship.Key, machine.Key)] = now;
                    if (entries == null) entries = new List<Entry>();
                    entries.Add(new Entry { Ship = ship.Key, Part = machine.Key, Bits = bits, Level = level });
                    if (entries.Count < PerBatch) continue;
                    network.ServerManager.Broadcast(new Batch { Entries = entries });
                    entries = null;
                }
            }
            if (entries != null) network.ServerManager.Broadcast(new Batch { Entries = entries });
            foreach (KeyValuePair<PartKey, string> sign in Words)
            {
                if (!all && SentWords.TryGetValue(sign.Key, out string before) && before == sign.Value) continue;
                SentWords[sign.Key] = sign.Value;
                network.ServerManager.Broadcast(new Text { Ship = sign.Key.Item1, Part = sign.Key.Item2, Words = sign.Value });
            }
        }
    }
}
