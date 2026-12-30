using System;
using System.Collections.Generic;
using System.Linq;
using FishNet;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Serializing;
using FishNet.Transporting;
using HarmonyLib;
using SDModKit.Content;
using SDModKit.Game;
using SDModKit.UI;
using Ships;
using Ships.Parts.Common;
using Ships.Parts.Common.Utils;
using Ships.Services;
using Players.Interface.Model;
using UI.Common;
using UI.Interface.Services;
using UI.Interface.Model;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>
    /// Carries the window's questions to the host and its answers back. The host reads and changes the machines itself,
    /// so a joined player sees the host's own numbers and can never change anything the host does not agree with.
    /// </summary>
    internal static class PanelLink
    {
        internal struct Ask : IBroadcast
        {
            /// <summary>The part whose window is open, and for a terminal the machine that is looked at through it.</summary>
            public uint Ship, OnShip;
            public ushort Part, OnPart;
            public byte Page, Filter;
            public string Search;
            public int Number;
            /// <summary>A button that was pressed: its row, which one, and what it said, so a changed menu never does something else.</summary>
            public short Row;
            public byte Choice;
            public string Said;
        }

        internal struct Answer : IBroadcast { public uint Ship; public ushort Part; public byte[] Bytes; }

        private static bool _serialised;

        public static void Listen(NetworkManager network)
        {
            if (!_serialised)
            {
                _serialised = true;
                GenericWriter<Ask>.SetWrite((Writer writer, Ask ask) =>
                {
                    writer.WriteUInt32(ask.Ship);
                    writer.WriteUInt32(ask.OnShip);
                    writer.WriteUInt16(ask.Part);
                    writer.WriteUInt16(ask.OnPart);
                    writer.WriteUInt8Unpacked(ask.Page);
                    writer.WriteUInt8Unpacked(ask.Filter);
                    writer.WriteString(ask.Search);
                    writer.WriteInt32(ask.Number);
                    writer.WriteInt16(ask.Row);
                    writer.WriteUInt8Unpacked(ask.Choice);
                    writer.WriteString(ask.Said);
                });
                GenericReader<Ask>.SetRead((Reader reader) => new Ask
                {
                    Ship = reader.ReadUInt32(), OnShip = reader.ReadUInt32(), Part = reader.ReadUInt16(), OnPart = reader.ReadUInt16(), Page = reader.ReadUInt8Unpacked(),
                    Filter = reader.ReadUInt8Unpacked(), Search = reader.ReadStringAllocated(), Number = reader.ReadInt32(), Row = reader.ReadInt16(), Choice = reader.ReadUInt8Unpacked(), Said = reader.ReadStringAllocated()
                });
                GenericWriter<Answer>.SetWrite((Writer writer, Answer answer) =>
                {
                    writer.WriteUInt32(answer.Ship);
                    writer.WriteUInt16(answer.Part);
                    writer.WriteUInt8ArrayAndSize(answer.Bytes);
                });
                GenericReader<Answer>.SetRead((Reader reader) => new Answer { Ship = reader.ReadUInt32(), Part = reader.ReadUInt16(), Bytes = reader.ReadUInt8ArrayAndSizeAllocated() });
            }
            network.ClientManager.RegisterBroadcast<Answer>(OnAnswer);
            network.ServerManager.RegisterBroadcast<Ask>(OnAsk, true);
        }

        public static void Send(Ask ask)
        {
            // The host's own player needs no network for this.
            if (GameRefs.IsServer) { PanelWindow.Receive(ask.Ship, ask.Part, Handle(ask)); return; }
            InstanceFinder.ClientManager?.Broadcast(ask);
        }

        private static void OnAsk(NetworkConnection player, Ask ask, Channel channel)
        {
            byte[] bytes;
            try { bytes = Handle(ask); }
            catch (Exception error) { Plugin.Log.Warning("Could not answer a control window: " + error.Message); return; }
            InstanceFinder.ServerManager.Broadcast(player, new Answer { Ship = ask.Ship, Part = ask.Part, Bytes = bytes });
        }

        private static void OnAnswer(Answer answer, Channel channel) { if (!GameRefs.IsServer) PanelWindow.Receive(answer.Ship, answer.Part, answer.Bytes); }

        private static bool Resolve(uint ship, ushort part, out ContentPart found, out Machine machine)
        {
            found = default(ContentPart);
            machine = null;
            TrackedShipServer on = GameRefs.Service<ShipsServerTracker>()?.GetShip(ship);
            if (on == null || !ContentRuntime.TryResolve(on, part, out found) || found.Def == null || !PartSetup.IsOurs(found.Def.Asset)) return false;
            machine = ContentRuntime.Of(found.Def.Id) as Machine;
            return machine != null;
        }

        private static byte[] Handle(Ask ask)
        {
            if (!Resolve(ask.Ship, ask.Part, out ContentPart window, out Machine own)) return Report.Write(Page.Gone, null);
            if (!(own is ControlTerminal)) return Settings(window, own, ask);
            if (!ControlTerminal.TryGet(ask.Ship, ask.Part, out Factory factory, out bool powered) || !powered) return Report.Write(Page.Overview, null);
            switch ((Page)ask.Page)
            {
                case Page.Settings:
                    // Only what is on the terminal's own pipes and cables can be reached through it.
                    if (!factory.Knows(ask.OnShip, ask.OnPart) || !Resolve(ask.OnShip, ask.OnPart, out ContentPart other, out Machine machine)) return Report.Write(Page.Gone, null);
                    return Settings(other, machine, ask);
                case Page.Materials:
                    // A new low-stock warning: the material in Row's place, the number in Number.
                    if (ask.Said == "low" && uint.TryParse(ask.Search, out uint id) && Materials.Known.Contains(id)) window.Config.Set("low" + id, Mathf.Clamp(ask.Number, 0, 99999));
                    return Report.Write(Page.Materials, factory.MaterialLines(window.Config));
                case Page.Fluids: return Report.Write(Page.Fluids, factory.FluidLines());
                case Page.Machines: return Report.Write(Page.Machines, factory.MachineList((MachineFilter)ask.Filter, ask.Search, ask.Number));
                case Page.Graph: return Report.Write(Page.Graph, factory.Graph((uint)ask.Number, ask.Filter));
                default: return Report.Write(Page.Overview, factory.Overview(window.Config));
            }
        }

        /// <summary>The machine's menu, without the buttons that hand items to whoever stands next to it.</summary>
        private static void Describe(Machine machine, ContentPart part, List<ConfigRow> rows, Ask ask)
        {
            machine.DescribeConfig(part, rows);
            if (ask.Ship != part.ShipId || ask.Part != part.PartId) rows.RemoveAll(r => r.Label == StorageSilo.ByHand);
        }

        private static byte[] Settings(ContentPart part, Machine machine, Ask ask)
        {
            var rows = new List<ConfigRow>();
            Describe(machine, part, rows, ask);
            if (ask.Row >= 0 && ask.Row < rows.Count)
            {
                ConfigRow row = rows[ask.Row];
                if (row.Choices != null && ask.Choice < row.Choices.Length && row.Label + "|" + row.Choices[ask.Choice] == ask.Said) row.OnChoose?.Invoke(ask.Choice);
                else if (row.Icons != null && ask.Choice < row.Icons.Count && "icon|" + row.Icons[ask.Choice].Name == ask.Said) row.Icons[ask.Choice].OnClick?.Invoke();
                rows.Clear();
                Describe(machine, part, rows, ask);
            }
            var page = new SettingsPage { Ship = part.ShipId, Part = part.PartId, Title = part.Part.Settings.fullLabel };
            if (Machines.TryGet(part.ShipId, part.PartId, out Memory memory)) page.Lamp = (byte)memory.Lamp;
            foreach (ConfigRow row in rows)
                page.Rows.Add(new RowLine
                {
                    Section = row.Section, Label = row.Label, Value = row.Value, Note = row.Note, Choices = row.Choices ?? Array.Empty<string>(),
                    Icons = row.Icons == null ? Array.Empty<IconLine>() : row.Icons.Select(i => new IconLine { Name = i.Name, State = (byte)i.State }).ToArray()
                });
            return Report.Write(Page.Settings, page);
        }
    }

    /// <summary>Opens the window on parts the kit has no menu for: tanks, thrusters and the terminal.</summary>
    public class PanelInteraction : PartInteraction
    {
        private static IReadOnlyCollection<PartInteractionConfig> _open;

        public override bool IsActive => true;
        public override float DetectionDistance => 3f;

        /// <summary>The same words the game shows on a chest, in the player's own language.</summary>
        public override IReadOnlyCollection<PartInteractionConfig> Interactions => _open ?? (_open = Words());

        private static IReadOnlyCollection<PartInteractionConfig> Words()
        {
            Ships.Interface.Settings.PartSettings chest = Resources.FindObjectsOfTypeAll<Ships.Interface.Settings.PartSettings>().FirstOrDefault(p => p != null && p.name == "StorageChest");
            PartInteraction donor = chest == null || chest.part == null ? null : chest.part.GetComponentsInChildren<PartInteraction>(true).FirstOrDefault(p => !(p is PanelInteraction));
            PartInteractionConfig[] found = donor?.Interactions?.Where(i => i.type == InteractionType.Interact).Take(1).ToArray();
            return found != null && found.Length > 0 ? found : new[] { new PartInteractionConfig { type = InteractionType.Interact, localizedLabel = new UnityEngine.Localization.LocalizedString() } };
        }

        public override bool Interact(InteractionType type)
        {
            if (type != InteractionType.Interact || !HostGate.Allowed) return false;
            PanelWindow.Open(PartContext.ShipId, PartContext.PartId, this is TerminalInteraction);
            return true;
        }

        /// <summary>Puts this on a part's pattern once. A part made from a chest has its own way in, which this replaces.</summary>
        public static void Fit(ContentPartDef def, GameObject prefab)
        {
            if (prefab.GetComponentInChildren<PanelInteraction>(true) != null) return;
            PartInteraction old = prefab.GetComponentsInChildren<PartInteraction>(true).FirstOrDefault(p => p.gameObject.layer == 6 && p.GetComponent<BoxCollider>() != null);
            if (old != null)
            {
                GameObject body = old.gameObject;
                DestroyImmediate(old);
                Add(body, def);
                return;
            }
            Transform home = prefab.transform.Find("Interactions");
            // Named after the model, which the game looks up by this name to draw the outline around it.
            var added = new GameObject("SDModKitMeshes") { layer = 6, tag = "Interactable" };
            added.transform.SetParent(home != null ? home : prefab.transform, false);
            BoxCollider box = added.AddComponent<BoxCollider>();
            box.center = def.BoundsCenter;
            box.size = def.BoundsSize + Vector3.one * 0.04f;
            Add(added, def);
        }

        private static void Add(GameObject body, ContentPartDef def)
        {
            if (def.Asset == ControlTerminal.PartAsset) body.AddComponent<TerminalInteraction>();
            else body.AddComponent<PanelInteraction>();
        }
    }

    /// <summary>The same on the Control Terminal. A kind of its own, because a copy of a part keeps its pieces but not what was noted on them.</summary>
    public sealed class TerminalInteraction : PanelInteraction { }

    /// <summary>The window itself. Drawn in the mod kit's style, sized to the screen.</summary>
    public sealed class PanelWindow : MonoBehaviour, IClosableMenu
    {
        private const float Width = 1180f, Height = 720f;
        private static PanelWindow _window;

        private uint _ship;
        private ushort _part;
        private bool _open, _terminal, _dark;
        private MenuTracker _tracker;
        private Page _page = Page.Overview;
        private (uint Ship, ushort Part) _looking;
        private Page _back = Page.Machines;
        private MachineFilter _filter;
        private string _search = "", _lowText = "";
        private int _first, _sort;
        private bool _upward;
        private uint _graph = Goods.Steel, _lowFor;
        private int _minutes = 5;
        private float _nextAsk, _openedAt, _heardAt;
        private Vector2 _scroll;
        private readonly Dictionary<Page, object> _answers = new Dictionary<Page, object>();
        private GUIStyle _big, _cell, _right, _small, _centre;
        private Texture2D _white;

        public static void Open(uint ship, ushort part, bool terminal)
        {
            if (_window == null)
            {
                var home = new GameObject("MAPanelWindow");
                DontDestroyOnLoad(home);
                _window = home.AddComponent<PanelWindow>();
            }
            _window.Show(ship, part, terminal);
        }

        public static void Dismiss() { if (_window != null) _window.Close(); }

        private void Show(uint ship, ushort part, bool terminal)
        {
            if (_open) Close();
            _ship = ship;
            _part = part;
            _terminal = terminal;
            _page = _terminal ? Page.Overview : Page.Settings;
            _looking = (ship, part);
            _answers.Clear();
            _search = "";
            _first = 0;
            _dark = false;
            _open = true;
            _openedAt = _heardAt = Time.unscaledTime;
            _nextAsk = 0f;
            ModalInput.Capture();
            // The game's own list of open menus frees the mouse and closes this with Escape.
            _tracker = GameRefs.Service<MenuTracker>();
            if (_tracker != null) _tracker.TrackMenu(this);
        }

        public void Close()
        {
            if (!_open) return;
            _open = false;
            GUIUtility.keyboardControl = 0;
            if (_tracker != null) _tracker.UntrackMenu(this);
            ModalInput.Release();
        }

        private void OnDestroy() => Close();

        internal static void Receive(uint ship, ushort part, byte[] bytes)
        {
            if (_window == null || !_window._open || _window._ship != ship || _window._part != part) return;
            _window._heardAt = Time.unscaledTime;
            // An overview with nothing in it means the terminal has no power.
            if (bytes.Length == 1 && bytes[0] == (byte)Page.Overview) { _window._dark = true; return; }
            _window._dark = false;
            Page page = Report.Read(bytes, out object data);
            if (page == Page.Gone)
            {
                if (_window._terminal && _window._page == Page.Settings) _window.Go(_window._back);
                else _window.Close();
                return;
            }
            _window._answers[page] = data;
        }

        private void Update()
        {
            if (!_open) return;
            ModalInput.Hold();
            if (!GameRefs.InWorld) { Close(); return; }
            if (Time.unscaledTime < _nextAsk) return;
            _nextAsk = Time.unscaledTime + 1f;
            Request();
        }

        private PanelLink.Ask Question() => new PanelLink.Ask
        {
            Ship = _ship, Part = _part, OnShip = _looking.Ship, OnPart = _looking.Part, Page = (byte)_page, Row = -1, Said = "",
            Filter = _page == Page.Graph ? (byte)_minutes : (byte)_filter, Search = _page == Page.Machines ? _search : "", Number = _page == Page.Graph ? (int)_graph : _first
        };

        private void Request() => PanelLink.Send(Question());

        private void Go(Page page)
        {
            _page = page;
            _scroll = Vector2.zero;
            _search = "";
            _first = 0;
            GUIUtility.keyboardControl = 0;
            Request();
            _nextAsk = Time.unscaledTime + 1f;
        }

        private void Inspect(uint ship, ushort part)
        {
            if (_page != Page.Settings) _back = _page;
            _looking = (ship, part);
            _answers.Remove(Page.Settings);
            Go(Page.Settings);
        }

        // ---- drawing ----

        private void Styles()
        {
            if (_big != null && _white != null) return;
            _white = Texture2D.whiteTexture;
            _cell = new GUIStyle(Theme.RowLabel) { fixedWidth = 0f, alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Clip, margin = new RectOffset(0, 0, 0, 0), padding = new RectOffset(4, 4, 0, 0) };
            _right = new GUIStyle(_cell) { alignment = TextAnchor.MiddleRight };
            _centre = new GUIStyle(_cell) { alignment = TextAnchor.MiddleCenter };
            _small = new GUIStyle(_cell) { fontSize = 11 };
            _small.normal.textColor = Theme.TextDim;
            _big = new GUIStyle(_cell) { fontSize = 22, fontStyle = FontStyle.Bold };
        }

        private void OnGUI()
        {
            if (!_open) return;
            Styles();
            GUI.skin = null;
            float scale = Mathf.Min(Screen.width / (Width + 60f), Screen.height / (Height + 60f));
            Matrix4x4 before = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var window = new Rect((Screen.width / scale - Width) / 2f, (Screen.height / scale - Height) / 2f, Width, Height);
            GUI.depth = -50;
            GUILayout.BeginArea(window, GUIContent.none, Theme.Window);
            try { Draw(); }
            catch (Exception error) when (!(error is ExitGUIException)) { GUILayout.Label("This page could not be shown: " + error.Message, Theme.BadText); }
            GUILayout.EndArea();
            GUI.matrix = before;
        }

        private void Draw()
        {
            GUILayout.BeginHorizontal();
            var settings = _answers.TryGetValue(Page.Settings, out object own) ? own as SettingsPage : null;
            GUILayout.Label(_terminal ? "Factory Control Terminal" : settings?.Title ?? "", Theme.Header);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Close (Esc)", GUILayout.Width(100f), GUILayout.Height(26f))) { Close(); GUIUtility.ExitGUI(); }
            GUILayout.EndHorizontal();
            if (_terminal)
            {
                GUILayout.BeginHorizontal();
                foreach (var tab in new[] { (Page.Overview, "Overview"), (Page.Materials, "Materials"), (Page.Fluids, "Fluids"), (Page.Machines, "Machines"), (Page.Graph, "Statistics") })
                {
                    bool here = _page == tab.Item1 || _page == Page.Settings && tab.Item1 == Page.Machines;
                    if (GUILayout.Button(tab.Item2, here ? Theme.NavItemActive : Theme.NavItem, GUILayout.Width(150f), GUILayout.Height(30f)) && _page != tab.Item1) Go(tab.Item1);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(6f);
            if (Time.unscaledTime - _heardAt > 6f) { GUILayout.Label("The host is not answering.", Theme.WarnText); return; }
            if (_dark) { GUILayout.Label("No power. The terminal needs " + ControlTerminal.Watts + " W on its yellow socket.", Theme.WarnText); return; }
            if (!_answers.TryGetValue(_page, out object data) || data == null) { GUILayout.Label("Reading the network...", Theme.Note); return; }
            switch (_page)
            {
                case Page.Overview: DrawOverview((Overview)data); break;
                case Page.Materials: DrawMaterials((List<StockLine>)data); break;
                case Page.Fluids: DrawFluids((List<StockLine>)data); break;
                case Page.Machines: DrawMachines((MachinePage)data); break;
                case Page.Graph: DrawGraph((Graph)data); break;
                default: DrawSettings((SettingsPage)data); break;
            }
        }

        private void Fill(Rect at, Color colour)
        {
            Color before = GUI.color;
            GUI.color = colour;
            GUI.DrawTexture(at, _white);
            GUI.color = before;
        }

        private void Write(Rect at, string text, GUIStyle style, Color? colour = null)
        {
            Color before = GUI.contentColor;
            if (colour.HasValue) GUI.contentColor = colour.Value;
            GUI.Label(at, text, style);
            GUI.contentColor = before;
        }

        private void Bar(Rect at, float fill, Color colour)
        {
            Fill(at, new Color(0.08f, 0.11f, 0.14f));
            Fill(new Rect(at.x + 1f, at.y + 1f, (at.width - 2f) * Mathf.Clamp01(fill), at.height - 2f), colour);
        }

        private void Card(Rect at, string title, string value, string note, Color colour, float fill = -1f)
        {
            Fill(at, Theme.Section);
            Fill(new Rect(at.x, at.y, 4f, at.height), colour);
            Write(new Rect(at.x + 12f, at.y + 8f, at.width - 20f, 18f), title, _small, Theme.TextDim);
            Write(new Rect(at.x + 12f, at.y + 27f, at.width - 20f, 30f), value, _big, Theme.Text);
            if (fill >= 0f) Bar(new Rect(at.x + 16f, at.y + 61f, at.width - 32f, 9f), fill, colour);
            Write(new Rect(at.x + 12f, at.y + (fill >= 0f ? 71f : 60f), at.width - 20f, 18f), note, _small, Theme.TextDim);
        }

        private void DrawOverview(Overview o)
        {
            Rect area = GUILayoutUtility.GetRect(Width - 40f, 206f);
            float w = (area.width - 30f) / 4f;
            Rect At(int column, int row) => new Rect(area.x + column * (w + 10f), area.y + row * 103f, w, 94f);
            Card(At(0, 0), "Connected machines", o.Connected.ToString(), o.Idle + " idle", Theme.Accent);
            Card(At(1, 0), "Running", o.Active.ToString(), o.Connected == 0 ? "" : (o.Active * 100 / o.Connected) + "% of all", Theme.Good);
            Card(At(2, 0), "Waiting or blocked", (o.Waiting + o.Blocked).ToString(), o.Waiting + " waiting, " + o.Blocked + " blocked", o.Waiting + o.Blocked > 0 ? Theme.Warn : Theme.Good);
            Card(At(3, 0), "Without power", o.Unpowered.ToString(), o.Unpowered == 0 ? "all have what they need" : "need more power", o.Unpowered > 0 ? Theme.Bad : Theme.Good);
            Card(At(0, 1), "Item storage", (o.ItemFill * 100f).ToString("0") + "%", o.Items.ToString("#,0") + " items", o.ItemFill > 0.9f ? Theme.Warn : Theme.Accent, o.ItemFill);
            Card(At(1, 1), "Fluid storage", (o.FluidFill * 100f).ToString("0") + "%", "all fluids together", Theme.Accent, o.FluidFill);
            Card(At(2, 1), "Power available", Report.Kilo(o.Available), Report.Kilo(o.Given) + " in use", Theme.Accent, o.Available <= 0f ? 0f : o.Given / o.Available);
            Card(At(3, 1), "Power wanted", Report.Kilo(o.Demand), o.Demand > o.Available * 1.001f ? "more than there is" : "covered", o.Demand > o.Available * 1.001f ? Theme.Bad : Theme.Good, o.Available <= 0f ? (o.Demand > 0f ? 1f : 0f) : o.Demand / o.Available);
            GUILayout.Space(8f);
            GUILayout.Label(o.Warnings.Count == 0 ? "No warnings" : "Warnings (" + o.Warnings.Count + ")", Theme.SectionTitle);
            _scroll = GUILayout.BeginScrollView(_scroll);
            foreach (Warning warning in o.Warnings)
            {
                Rect row = GUILayoutUtility.GetRect(10f, 30f, GUILayout.ExpandWidth(true));
                Fill(new Rect(row.x, row.y, row.width, 27f), Theme.Section);
                Fill(new Rect(row.x, row.y, 4f, 27f), warning.Level >= 2 ? Theme.Bad : Theme.Warn);
                Write(new Rect(row.x + 12f, row.y, row.width - 140f, 27f), warning.Text, _cell, Theme.Text);
                if ((warning.Ship != 0 || warning.Part != 0) && GUI.Button(new Rect(row.xMax - 110f, row.y + 3f, 100f, 21f), "Inspect")) Inspect(warning.Ship, warning.Part);
            }
            if (o.Warnings.Count == 0) GUILayout.Label("Everything on this network has what it needs.", Theme.Note);
            GUILayout.EndScrollView();
            GUILayout.Label("Rates count the last 5 minutes. This terminal has been counting for " + (o.Minutes < 15f ? o.Minutes.ToString("0.0") : "15") + " minutes.", Theme.Note);
        }

        private bool Heading(Rect at, string text, int sort, bool right = true)
        {
            bool on = _sort == sort;
            if (!GUI.Button(at, text + (on ? _upward ? "  ^" : "  v" : ""), right ? _right : _cell)) return false;
            if (on) _upward = !_upward; else { _sort = sort; _upward = sort == 0; }
            return true;
        }

        private static Texture Icon(uint id) => ItemCatalog.Thumbnail(id);

        private static readonly float[] Columns = { 0f, 44f, 330f, 440f, 570f, 700f, 830f, 970f };

        private void DrawMaterials(List<StockLine> lines)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Search", Theme.Note, GUILayout.Width(50f));
            _search = GUILayout.TextField(_search, 40, GUILayout.Width(240f));
            GUILayout.Space(16f);
            GUILayout.Label("Click a heading to sort. Click a name for its graph. Per minute, over the last 5 minutes.", Theme.Note);
            GUILayout.EndHorizontal();
            Rect head = GUILayoutUtility.GetRect(10f, 26f, GUILayout.ExpandWidth(true));
            Fill(head, Theme.Raised);
            string[] names = { "Material", "Stored", "Made", "Used", "Net", "Lasts", "Warn below" };
            for (int i = 0; i < names.Length; i++) Heading(new Rect(head.x + Columns[i + 1], head.y, i == 0 ? 280f : 120f, 26f), names[i], i, i > 0);
            Func<StockLine, float> key = _sort == 1 ? l => l.Stock : _sort == 2 ? l => l.Made : _sort == 3 ? l => l.Used : _sort == 4 ? l => l.Net : _sort == 5 ? l => l.Left < 0f ? float.MaxValue : l.Left : (Func<StockLine, float>)(l => l.Low);
            IEnumerable<StockLine> shown = lines.Where(l => _search.Length == 0 || Materials.Name(l.Id).IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0);
            shown = _sort == 0 ? _upward ? shown.OrderBy(l => Materials.Name(l.Id)) : shown.OrderByDescending(l => Materials.Name(l.Id)) : _upward ? shown.OrderBy(key) : shown.OrderByDescending(key);
            _scroll = GUILayout.BeginScrollView(_scroll);
            int n = 0;
            foreach (StockLine line in shown)
            {
                Rect row = GUILayoutUtility.GetRect(10f, 32f, GUILayout.ExpandWidth(true));
                bool low = line.Low > 0 && line.Stock < line.Low;
                if (n++ % 2 == 0) Fill(row, Theme.Section);
                if (low) Fill(new Rect(row.x, row.y, 4f, row.height), Theme.Warn);
                Rect Cell(int i, float width) => new Rect(row.x + Columns[i], row.y, width, 32f);
                Texture icon = Icon(line.Id);
                if (icon != null) GUI.DrawTexture(new Rect(row.x + 10f, row.y + 2f, 28f, 28f), icon, ScaleMode.ScaleToFit);
                if (GUI.Button(Cell(1, 280f), Materials.Name(line.Id) + (low ? "   low" : ""), _cell)) { _graph = line.Id; Go(Page.Graph); }
                Write(Cell(2, 120f), line.Stock.ToString("#,0"), _right, line.Stock <= 0f ? Theme.TextDim : low ? Theme.Warn : Theme.Text);
                Write(Cell(3, 120f), Rate(line.Made), _right, Theme.Text);
                Write(Cell(4, 120f), Rate(line.Used), _right, Theme.Text);
                Write(Cell(5, 120f), Signed(line.Net), _right, line.Net < -0.05f ? Theme.Bad : line.Net > 0.05f ? Theme.Good : Theme.TextDim);
                Write(Cell(6, 130f), Report.Left(line.Left), _right, line.Left >= 0f && line.Left < 15f ? Theme.Warn : Theme.TextDim);
                Rect set = Cell(7, 130f);
                if (_lowFor == line.Id)
                {
                    _lowText = new string(GUI.TextField(new Rect(set.x + 20f, set.y + 6f, 60f, 20f), _lowText, 5).Where(char.IsDigit).ToArray());
                    if (GUI.Button(new Rect(set.x + 84f, set.y + 6f, 40f, 20f), "Set"))
                    {
                        PanelLink.Ask ask = Question();
                        ask.Said = "low";
                        ask.Search = line.Id.ToString();
                        int.TryParse(_lowText, out ask.Number);
                        PanelLink.Send(ask);
                        _lowFor = 0;
                    }
                }
                else if (GUI.Button(new Rect(set.x + 40f, set.y + 6f, 84f, 20f), line.Low > 0 ? line.Low.ToString("#,0") : "Set")) { _lowFor = line.Id; _lowText = line.Low > 0 ? line.Low.ToString() : ""; }
            }
            if (n == 0) GUILayout.Label(lines.Count == 0 ? "No chests or silos on this network yet." : "Nothing matches.", Theme.Note);
            GUILayout.EndScrollView();
        }

        private static string Rate(float value) => value < 0.05f ? "-" : value.ToString(value < 10f ? "0.0" : "#,0");
        private static string Signed(float value) => Mathf.Abs(value) < 0.05f ? "0" : value.ToString(Mathf.Abs(value) < 10f ? "+0.0;-0.0" : "+#,0;-#,0");

        private void DrawFluids(List<StockLine> lines)
        {
            if (lines.Count == 0) GUILayout.Label("No fluids on this network. Connect the terminal's fluid sockets to your fluid pipes.", Theme.Note);
            foreach (StockLine line in lines)
            {
                Rect box = GUILayoutUtility.GetRect(10f, 112f, GUILayout.ExpandWidth(true));
                box.height = 102f;
                Color colour = Glow.Fluid(line.Id);
                Fill(box, Theme.Section);
                Fill(new Rect(box.x, box.y, 5f, box.height), colour);
                Texture icon = Icon(line.Id);
                if (icon != null) GUI.DrawTexture(new Rect(box.x + 14f, box.y + 8f, 30f, 30f), icon, ScaleMode.ScaleToFit);
                if (GUI.Button(new Rect(box.x + 50f, box.y + 8f, 240f, 30f), Materials.Name(line.Id), _big)) { _graph = line.Id; Go(Page.Graph); }
                Write(new Rect(box.x + 300f, box.y + 8f, box.width - 320f, 30f), Pipes.Amount(line.Stock) + " of " + Pipes.Amount(line.Capacity) + "   " + (line.Fill * 100f).ToString("0") + "%", _right, Theme.Text);
                Bar(new Rect(box.x + 16f, box.y + 42f, box.width - 36f, 22f), line.Fill, colour);
                float w = (box.width - 40f) / 4f;
                string[] words = { "Made  " + Rate(line.Made) + " / min", "Used  " + Rate(line.Used) + " / min", "Net  " + Signed(line.Net) + " / min", line.Left < 0f ? "Not running out" : "Empty in " + Report.Left(line.Left) };
                for (int i = 0; i < 4; i++) Write(new Rect(box.x + 16f + i * w, box.y + 70f, w, 26f), words[i], _cell, i == 2 && line.Net < -0.05f || i == 3 && line.Left >= 0f && line.Left < 15f ? Theme.Warn : Theme.TextDim);
            }
            GUILayout.FlexibleSpace();
            GUILayout.Label("Counts every pipe and tank joined to the terminal once. A closed valve keeps two pipes apart, both are counted.", Theme.Note);
        }

        private void DrawMachines(MachinePage page)
        {
            GUILayout.BeginHorizontal();
            string[] names = { "All", "Running", "Idle", "Waiting", "Blocked", "Unpowered", "Controls" };
            for (int i = 0; i < names.Length; i++)
                if (GUILayout.Button(names[i], (int)_filter == i ? Theme.NavItemActive : Theme.NavItem, GUILayout.Width(92f)) && (int)_filter != i) { _filter = (MachineFilter)i; _first = 0; Request(); }
            GUILayout.Space(16f);
            GUILayout.Label("Search", Theme.Note, GUILayout.Width(50f));
            string search = GUILayout.TextField(_search, 40, GUILayout.Width(200f));
            if (search != _search) { _search = search; _first = 0; _nextAsk = Mathf.Min(_nextAsk, Time.unscaledTime + 0.3f); }
            GUILayout.EndHorizontal();
            Rect head = GUILayoutUtility.GetRect(10f, 26f, GUILayout.ExpandWidth(true));
            Fill(head, Theme.Raised);
            float[] x = { 30f, 280f, 430f, 830f, 930f };
            string[] titles = { "Machine", "Makes", "Status", "Last minute", "Power" };
            for (int i = 0; i < x.Length; i++) Write(new Rect(head.x + x[i], head.y, 200f, 26f), titles[i], _cell, Theme.TextDim);
            _scroll = GUILayout.BeginScrollView(_scroll);
            int n = 0;
            foreach (MachineLine line in page.Lines)
            {
                Rect row = GUILayoutUtility.GetRect(10f, 30f, GUILayout.ExpandWidth(true));
                if (n++ % 2 == 0) Fill(row, Theme.Section);
                Fill(new Rect(row.x + 11f, row.y + 9f, 12f, 12f), Glow.Of((Lamp)line.Lamp));
                Write(new Rect(row.x + x[0], row.y, 245f, 30f), line.Name, _cell, Theme.Text);
                if (line.Making != 0)
                {
                    Texture icon = Icon(line.Making);
                    if (icon != null) GUI.DrawTexture(new Rect(row.x + x[1], row.y + 3f, 24f, 24f), icon, ScaleMode.ScaleToFit);
                    Write(new Rect(row.x + x[1] + 26f, row.y, 122f, 30f), Materials.Name(line.Making), _small, Theme.TextDim);
                }
                Write(new Rect(row.x + x[2], row.y, 395f, 30f), line.Status, _cell, line.Lamp == (byte)Lamp.Blocked ? Theme.Bad : line.Lamp == (byte)Lamp.Waiting || line.Lamp == (byte)Lamp.NoPower ? Theme.Warn : Theme.Text);
                Write(new Rect(row.x + x[3], row.y, 95f, 30f), Rate(line.Rate), _cell, Theme.Text);
                Write(new Rect(row.x + x[4], row.y, 110f, 30f), line.Watts <= 0f ? "-" : line.Share < 0.99f ? (line.Share * 100f).ToString("0") + "% of " + Report.Kilo(line.Watts) : Report.Kilo(line.Watts), _cell, Theme.TextDim);
                if (line.Settings && GUI.Button(new Rect(row.xMax - 86f, row.y + 5f, 76f, 20f), "Open")) Inspect(line.Ship, line.Part);
            }
            if (n == 0) GUILayout.Label(_filter == MachineFilter.All && _search.Length == 0 ? "No machines on this network." : "No machines match.", Theme.Note);
            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            GUILayout.Label(page.Total == 0 ? "" : (page.First + 1) + " to " + (page.First + page.Lines.Count) + " of " + page.Total, Theme.Note);
            GUILayout.FlexibleSpace();
            GUI.enabled = page.First > 0;
            if (GUILayout.Button("Previous", GUILayout.Width(90f))) { _first = page.First - Report.PerPage; Request(); }
            GUI.enabled = page.First + page.Lines.Count < page.Total;
            if (GUILayout.Button("Next", GUILayout.Width(90f))) { _first = page.First + Report.PerPage; Request(); }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        private void DrawGraph(Graph graph)
        {
            GUILayout.BeginHorizontal();
            foreach (int minutes in new[] { 1, 5, 15 })
                if (GUILayout.Button(minutes + (minutes == 1 ? " minute" : " minutes"), _minutes == minutes ? Theme.NavItemActive : Theme.NavItem, GUILayout.Width(110f))) { _minutes = minutes; Request(); }
            GUILayout.Space(20f);
            GUILayout.Label(Materials.Name(_graph), Theme.Header);
            GUILayout.EndHorizontal();
            // Every material and fluid as a picture to click, in rows of the window's width.
            uint[] all = Materials.Known.Concat(Materials.Fluids).ToArray();
            const float size = 38f;
            int across = Mathf.FloorToInt((Width - 50f) / size), down = Mathf.CeilToInt(all.Length / (float)across);
            Rect icons = GUILayoutUtility.GetRect(10f, down * size, GUILayout.ExpandWidth(true));
            for (int i = 0; i < all.Length; i++)
            {
                var at = new Rect(icons.x + i % across * size, icons.y + i / across * size, size - 3f, size - 3f);
                Fill(at, all[i] == _graph ? Theme.AccentDim : Theme.Section);
                if (GUI.Button(at, new GUIContent("", Materials.Name(all[i])), GUIStyle.none)) { _graph = all[i]; _answers.Remove(Page.Graph); Request(); }
                Texture icon = Icon(all[i]);
                if (icon != null) GUI.DrawTexture(new Rect(at.x + 2f, at.y + 2f, at.width - 4f, at.height - 4f), icon, ScaleMode.ScaleToFit);
            }
            GUILayout.Space(6f);
            int points = graph.Id == _graph ? graph.Made.Length : 0;
            if (points < 2) { GUILayout.Label(GUI.tooltip.Length > 0 ? GUI.tooltip : "Nothing recorded for this yet. A point is added every 5 seconds.", Theme.Note); return; }
            Plot("Made and used per minute", 220f, points, (graph.Made, Theme.Good, "Made"), (graph.Used, Theme.Bad, "Used"));
            Plot("Stored", 170f, points, (graph.Stock, Glow.Fluid(_graph) is Color c && Materials.Fluids.Contains(_graph) ? c : Theme.Accent, "Stored"));
            GUILayout.Label(GUI.tooltip.Length > 0 ? GUI.tooltip : "One point every 5 seconds. Nothing here is estimated: it is what the machines really moved.", Theme.Note);
        }

        private void Plot(string title, float height, int points, params (float[] Values, Color Colour, string Name)[] lines)
        {
            Rect box = GUILayoutUtility.GetRect(10f, height, GUILayout.ExpandWidth(true));
            box.height -= 8f;
            Fill(box, Theme.Section);
            Write(new Rect(box.x + 10f, box.y + 3f, 300f, 20f), title, _small, Theme.TextDim);
            float most = Mathf.Max(1f, lines.Max(l => l.Values.Take(points).Max())), x = box.xMax - 20f;
            foreach (var line in Enumerable.Reverse(lines))
            {
                x -= 150f;
                Fill(new Rect(x, box.y + 9f, 10f, 10f), line.Colour);
                Write(new Rect(x + 12f, box.y + 3f, 138f, 20f), line.Name + "  " + line.Values[points - 1].ToString("#,0.#"), _small, Theme.Text);
            }
            var plot = new Rect(box.x + 60f, box.y + 28f, box.width - 80f, box.height - 50f);
            for (int i = 0; i <= 4; i++)
            {
                float y = plot.yMax - plot.height * i / 4f;
                Fill(new Rect(plot.x, y, plot.width, 1f), new Color(1f, 1f, 1f, 0.07f));
                Write(new Rect(box.x, y - 9f, 56f, 18f), (most * i / 4f).ToString(most < 8f ? "0.0" : "#,0"), new GUIStyle(_small) { alignment = TextAnchor.MiddleRight }, Theme.TextDim);
            }
            Write(new Rect(plot.x - 4f, plot.yMax + 2f, 120f, 18f), Mathf.Max(1, Mathf.RoundToInt((points - 1) * History.Step / 60f)) + " min ago", _small, Theme.TextDim);
            Write(new Rect(plot.xMax - 60f, plot.yMax + 2f, 64f, 18f), "now", new GUIStyle(_small) { alignment = TextAnchor.MiddleRight }, Theme.TextDim);
            if (Event.current.type != EventType.Repaint) return;
            foreach (var line in lines)
                for (int i = 1; i < points; i++)
                    Line(new Vector2(plot.x + plot.width * (i - 1) / (points - 1), plot.yMax - plot.height * line.Values[i - 1] / most), new Vector2(plot.x + plot.width * i / (points - 1), plot.yMax - plot.height * line.Values[i] / most), line.Colour);
        }

        /// <summary>A line made of thin upright strips. Turning the drawing itself would go wrong inside a scaled window.</summary>
        private void Line(Vector2 from, Vector2 to, Color colour)
        {
            float wide = Mathf.Max(1f, to.x - from.x);
            int steps = Mathf.Clamp(Mathf.CeilToInt(wide / 2f), 1, 60);
            for (int i = 0; i < steps; i++)
            {
                float a = Mathf.Lerp(from.y, to.y, i / (float)steps), b = Mathf.Lerp(from.y, to.y, (i + 1f) / steps);
                Fill(new Rect(from.x + wide * i / steps, Mathf.Min(a, b) - 1f, wide / steps + 0.5f, Mathf.Abs(a - b) + 2f), colour);
            }
        }

        private static Dictionary<string, uint> _byName;
        private static uint Named(string name)
        {
            if (_byName == null || _byName.Count == 0)
            {
                _byName = new Dictionary<string, uint>();
                foreach (uint id in Materials.Known.Concat(Materials.Fluids)) _byName[Materials.Name(id)] = id;
            }
            return name != null && _byName.TryGetValue(name, out uint found) ? found : 0;
        }

        private void DrawSettings(SettingsPage page)
        {
            if (page.Ship != _looking.Ship || page.Part != _looking.Part) return;
            if (_terminal)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("< Back", GUILayout.Width(90f))) { Go(_back); GUIUtility.ExitGUI(); }
                Rect lamp = GUILayoutUtility.GetRect(26f, 24f, GUILayout.Width(26f));
                Fill(new Rect(lamp.x + 8f, lamp.y + 6f, 12f, 12f), Glow.Of((Lamp)page.Lamp));
                GUILayout.Label(page.Title, Theme.Header);
                GUILayout.EndHorizontal();
            }
            _scroll = GUILayout.BeginScrollView(_scroll);
            for (int i = 0; i < page.Rows.Count; i++)
            {
                RowLine row = page.Rows[i];
                if (row.Section.Length > 0) { GUILayout.Space(6f); GUILayout.Label(row.Section, Theme.SectionTitle); continue; }
                if (row.Note.Length > 0) { GUILayout.Label(row.Note, Theme.Note); continue; }
                Rect at = GUILayoutUtility.GetRect(10f, row.Icons.Length > 0 ? 46f * Mathf.CeilToInt(row.Icons.Length / 18f) : 32f, GUILayout.ExpandWidth(true));
                Fill(new Rect(at.x, at.y, at.width, at.height - 3f), Theme.Section);
                Write(new Rect(at.x + 10f, at.y, 300f, 29f), row.Label, _cell, Theme.Text);
                // Some labels already end in the value, because the kit's narrow menus leave it out.
                if (row.Icons.Length == 0 && !row.Label.EndsWith(": " + row.Value)) Write(new Rect(at.x + 310f, at.y, row.Choices.Length > 0 ? 260f : at.width - 330f, 29f), row.Value, _cell, Theme.Accent);
                for (int c = 0; c < row.Choices.Length; c++)
                {
                    float wide = Mathf.Min(130f, 540f / row.Choices.Length);
                    var button = new Rect(at.xMax - (row.Choices.Length - c) * (wide + 4f) - 6f, at.y + 4f, wide, 21f);
                    if (GUI.Button(button, row.Choices[c], row.Choices[c] == row.Value ? Theme.NavItemActive : GUI.skin.button)) Press(i, c, row.Label + "|" + row.Choices[c]);
                }
                for (int c = 0; c < row.Icons.Length; c++)
                {
                    var button = new Rect(at.x + 230f + c % 18 * 46f, at.y + 2f + c / 18 * 46f, 40f, 38f);
                    Fill(button, row.Icons[c].State != 0 ? Theme.AccentDim : Theme.Raised);
                    if (GUI.Button(button, new GUIContent("", row.Icons[c].Name), GUIStyle.none)) Press(i, c, "icon|" + row.Icons[c].Name);
                    Texture icon = Icon(Named(row.Icons[c].Name));
                    if (icon != null) GUI.DrawTexture(new Rect(button.x + 4f, button.y + 3f, 32f, 32f), icon, ScaleMode.ScaleToFit);
                    else Write(button, row.Icons[c].Name, _small);
                }
            }
            GUILayout.EndScrollView();
            GUILayout.Label(GUI.tooltip.Length > 0 ? GUI.tooltip : " ", Theme.Note);
        }

        private void Press(int row, int choice, string said)
        {
            PanelLink.Ask ask = Question();
            ask.Row = (short)row;
            ask.Choice = (byte)choice;
            ask.Said = said;
            PanelLink.Send(ask);
            _nextAsk = Time.unscaledTime + 1f;
        }
    }
}
