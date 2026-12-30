using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MaterialAutomation
{
    /// <summary>What the host tells a player's window. No game services here, so the tests can run it outside the game.</summary>
    public enum Page : byte { Settings = 0, Overview = 1, Materials = 2, Fluids = 3, Machines = 4, Graph = 5, Gone = 6 }

    public sealed class Warning
    {
        /// <summary>1 is worth knowing, 2 stops something.</summary>
        public byte Level;
        public string Text;
        /// <summary>A machine it is about, or 0.</summary>
        public uint Ship;
        public ushort Part;
    }

    public sealed class Overview
    {
        public int Connected, Active, Idle, Waiting, Blocked, Unpowered;
        public float ItemFill, FluidFill;
        public int Items;
        /// <summary>Watts.</summary>
        public float Available, Demand, Given;
        /// <summary>How long the terminal has been counting, in minutes, up to 15.</summary>
        public float Minutes;
        public List<Warning> Warnings = new List<Warning>();
    }

    /// <summary>One material or fluid. Rates are per minute.</summary>
    public sealed class StockLine
    {
        public uint Id;
        public float Stock, Capacity, Made, Used;
        /// <summary>Minutes until there is none left, or -1.</summary>
        public float Left = -1f;
        /// <summary>Warn below this, 0 for never.</summary>
        public int Low;
        public float Net => Made - Used;
        public float Fill => Capacity <= 0f ? 0f : Math.Min(1f, Stock / Capacity);
    }

    public sealed class MachineLine
    {
        public uint Ship;
        public ushort Part;
        public string Name = "", Status = "";
        public uint Making;
        public byte Lamp;
        /// <summary>Made or, for an engine, used in the last minute.</summary>
        public float Rate;
        public float Watts, Share;
        /// <summary>It has settings that can be opened from here.</summary>
        public bool Settings;
    }

    public sealed class MachinePage { public int Total, First; public List<MachineLine> Lines = new List<MachineLine>(); }

    public sealed class Graph
    {
        public uint Id;
        /// <summary>Oldest first, one point every five seconds. Made and used are per minute.</summary>
        public float[] Made = Array.Empty<float>(), Used = Array.Empty<float>(), Stock = Array.Empty<float>();
    }

    public struct IconLine { public string Name; public byte State; }

    public sealed class RowLine
    {
        public string Section = "", Label = "", Value = "", Note = "";
        public string[] Choices = Array.Empty<string>();
        public IconLine[] Icons = Array.Empty<IconLine>();
    }

    public sealed class SettingsPage
    {
        public uint Ship;
        public ushort Part;
        public string Title = "";
        public byte Lamp;
        public List<RowLine> Rows = new List<RowLine>();
    }

    /// <summary>Which machines the list shows.</summary>
    public enum MachineFilter : byte { All = 0, Running = 1, Idle = 2, Waiting = 3, Blocked = 4, Unpowered = 5, Controls = 6 }

    /// <summary>Turns pages into bytes and back.</summary>
    public static class Report
    {
        /// <summary>Machines on one page of the list, so a big factory is never sent whole.</summary>
        public const int PerPage = 40;

        public static byte[] Write(Page page, object data)
        {
            using (var stream = new MemoryStream())
            using (var w = new BinaryWriter(stream))
            {
                w.Write((byte)page);
                switch (data)
                {
                    case Overview o:
                        foreach (int n in new[] { o.Connected, o.Active, o.Idle, o.Waiting, o.Blocked, o.Unpowered, o.Items }) w.Write(n);
                        foreach (float f in new[] { o.ItemFill, o.FluidFill, o.Available, o.Demand, o.Given, o.Minutes }) w.Write(f);
                        w.Write((ushort)o.Warnings.Count);
                        foreach (Warning warning in o.Warnings) { w.Write(warning.Level); w.Write(warning.Text); w.Write(warning.Ship); w.Write(warning.Part); }
                        break;
                    case List<StockLine> lines:
                        w.Write((ushort)lines.Count);
                        foreach (StockLine s in lines) { w.Write(s.Id); w.Write(s.Stock); w.Write(s.Capacity); w.Write(s.Made); w.Write(s.Used); w.Write(s.Left); w.Write(s.Low); }
                        break;
                    case MachinePage m:
                        w.Write(m.Total); w.Write(m.First); w.Write((ushort)m.Lines.Count);
                        foreach (MachineLine line in m.Lines)
                        {
                            w.Write(line.Ship); w.Write(line.Part); w.Write(line.Name); w.Write(line.Status); w.Write(line.Making);
                            w.Write(line.Lamp); w.Write(line.Rate); w.Write(line.Watts); w.Write(line.Share); w.Write(line.Settings);
                        }
                        break;
                    case Graph g:
                        w.Write(g.Id); w.Write((ushort)g.Made.Length);
                        for (int i = 0; i < g.Made.Length; i++) { w.Write(g.Made[i]); w.Write(g.Used[i]); w.Write(g.Stock[i]); }
                        break;
                    case SettingsPage p:
                        w.Write(p.Ship); w.Write(p.Part); w.Write(p.Title); w.Write(p.Lamp); w.Write((ushort)p.Rows.Count);
                        foreach (RowLine row in p.Rows)
                        {
                            w.Write(row.Section ?? ""); w.Write(row.Label ?? ""); w.Write(row.Value ?? ""); w.Write(row.Note ?? "");
                            w.Write((byte)row.Choices.Length); foreach (string choice in row.Choices) w.Write(choice);
                            w.Write((byte)row.Icons.Length); foreach (IconLine icon in row.Icons) { w.Write(icon.Name ?? ""); w.Write(icon.State); }
                        }
                        break;
                }
                w.Flush();
                return stream.ToArray();
            }
        }

        public static Page Read(byte[] bytes, out object data)
        {
            data = null;
            using (var r = new BinaryReader(new MemoryStream(bytes)))
            {
                var page = (Page)r.ReadByte();
                switch (page)
                {
                    case Page.Overview:
                        var o = new Overview { Connected = r.ReadInt32(), Active = r.ReadInt32(), Idle = r.ReadInt32(), Waiting = r.ReadInt32(), Blocked = r.ReadInt32(), Unpowered = r.ReadInt32(), Items = r.ReadInt32(),
                            ItemFill = r.ReadSingle(), FluidFill = r.ReadSingle(), Available = r.ReadSingle(), Demand = r.ReadSingle(), Given = r.ReadSingle(), Minutes = r.ReadSingle() };
                        for (int i = r.ReadUInt16(); i > 0; i--) o.Warnings.Add(new Warning { Level = r.ReadByte(), Text = r.ReadString(), Ship = r.ReadUInt32(), Part = r.ReadUInt16() });
                        data = o;
                        break;
                    case Page.Materials:
                    case Page.Fluids:
                        var lines = new List<StockLine>();
                        for (int i = r.ReadUInt16(); i > 0; i--)
                            lines.Add(new StockLine { Id = r.ReadUInt32(), Stock = r.ReadSingle(), Capacity = r.ReadSingle(), Made = r.ReadSingle(), Used = r.ReadSingle(), Left = r.ReadSingle(), Low = r.ReadInt32() });
                        data = lines;
                        break;
                    case Page.Machines:
                        var m = new MachinePage { Total = r.ReadInt32(), First = r.ReadInt32() };
                        for (int i = r.ReadUInt16(); i > 0; i--)
                            m.Lines.Add(new MachineLine { Ship = r.ReadUInt32(), Part = r.ReadUInt16(), Name = r.ReadString(), Status = r.ReadString(), Making = r.ReadUInt32(),
                                Lamp = r.ReadByte(), Rate = r.ReadSingle(), Watts = r.ReadSingle(), Share = r.ReadSingle(), Settings = r.ReadBoolean() });
                        data = m;
                        break;
                    case Page.Graph:
                        var g = new Graph { Id = r.ReadUInt32() };
                        int points = r.ReadUInt16();
                        g.Made = new float[points]; g.Used = new float[points]; g.Stock = new float[points];
                        for (int i = 0; i < points; i++) { g.Made[i] = r.ReadSingle(); g.Used[i] = r.ReadSingle(); g.Stock[i] = r.ReadSingle(); }
                        data = g;
                        break;
                    case Page.Settings:
                        var p = new SettingsPage { Ship = r.ReadUInt32(), Part = r.ReadUInt16(), Title = r.ReadString(), Lamp = r.ReadByte() };
                        for (int i = r.ReadUInt16(); i > 0; i--)
                        {
                            var row = new RowLine { Section = r.ReadString(), Label = r.ReadString(), Value = r.ReadString(), Note = r.ReadString(), Choices = new string[r.ReadByte()] };
                            for (int c = 0; c < row.Choices.Length; c++) row.Choices[c] = r.ReadString();
                            row.Icons = new IconLine[r.ReadByte()];
                            for (int c = 0; c < row.Icons.Length; c++) row.Icons[c] = new IconLine { Name = r.ReadString(), State = r.ReadByte() };
                            p.Rows.Add(row);
                        }
                        data = p;
                        break;
                }
                return page;
            }
        }

        public static string Kilo(float watts) => watts < 1000f ? watts.ToString("0") + " W" : (watts / 1000f).ToString("0.0") + " kW";

        public static string Left(float minutes) => minutes < 0f ? "-" : minutes < 1f ? "under a minute" : minutes < 90f ? minutes.ToString("0") + " min" : (minutes / 60f).ToString("0.0") + " h";

        /// <summary>One machine as the warnings see it.</summary>
        public struct Trouble { public byte Lamp; public string About; public uint Ship; public ushort Part; }

        /// <summary>Puts alike problems together, the ones that stop something first.</summary>
        public static List<Warning> Warnings(IEnumerable<Trouble> machines, IEnumerable<StockLine> materials, IEnumerable<StockLine> fluids, float available, float demand, Func<uint, string> name)
        {
            var found = new List<Warning>();
            if (demand > 1f && demand > available * 1.001f) found.Add(new Warning { Level = 2, Text = "Electrical demand exceeds supply: " + Kilo(demand) + " wanted, " + Kilo(available) + " available" });
            foreach (var group in machines.Where(m => (m.Lamp == 2 || m.Lamp == 3) && !string.IsNullOrEmpty(m.About)).GroupBy(m => (m.Lamp, m.About)))
            {
                int count = group.Count();
                Trouble first = group.First();
                string who = count == 1 ? "1 machine" : count + " machines";
                found.Add(new Warning { Level = 2, Ship = first.Ship, Part = first.Part, Text = group.Key.Lamp == 2 ? who + " waiting for " + group.Key.About : who + " stopped: " + group.Key.About });
            }
            var wanted = new HashSet<string>(machines.Where(m => m.Lamp == 2).Select(m => m.About ?? ""));
            foreach (StockLine m in materials)
            {
                string what = name(m.Id);
                if (m.Low > 0 && m.Stock < m.Low) found.Add(new Warning { Level = 1, Text = "Low on " + what.ToLowerInvariant() + ": " + m.Stock.ToString("0") + " of " + m.Low });
                else if (m.Stock <= 0f && (m.Used > 0f || wanted.Contains(what.ToLowerInvariant()))) found.Add(new Warning { Level = 1, Text = what + " inventory empty" });
                else if (m.Left >= 0f && m.Left < 30f) found.Add(new Warning { Level = 1, Text = what + " consumption exceeds production, empty in " + Left(m.Left) });
            }
            foreach (StockLine f in fluids)
            {
                string what = name(f.Id);
                // Pipes without a tank are always nearly full or empty, so they are left out.
                if (f.Capacity < 20f) continue;
                if (f.Fill >= 0.99f) found.Add(new Warning { Level = 1, Text = what + " storage full" });
                else if (f.Fill < 0.2f) found.Add(new Warning { Level = 1, Text = what + " supply below 20%" });
                else if (f.Left >= 0f && f.Left < 15f) found.Add(new Warning { Level = 1, Text = what + " runs out in " + Left(f.Left) });
            }
            return found.OrderByDescending(w => w.Level).Take(40).ToList();
        }

        public static bool Shows(MachineFilter filter, byte lamp, bool control)
        {
            if (filter == MachineFilter.Controls) return control;
            if (control) return false;
            switch (filter)
            {
                case MachineFilter.Running: return lamp == 1;
                case MachineFilter.Waiting: return lamp == 2;
                case MachineFilter.Blocked: return lamp == 3;
                case MachineFilter.Unpowered: return lamp == 4;
                case MachineFilter.Idle: return lamp == 0 || lamp == 5;
                default: return true;
            }
        }
    }
}
