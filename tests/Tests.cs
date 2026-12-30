using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json;
using Items.Model; using MaterialAutomation; using Mono.Cecil; using Ships.Interface.Model.Parts.State; using Ships.Interface.Model.Parts.StateTypes;
int bad = 0; void Check(string name, bool ok) { if (!ok) bad++; Console.WriteLine((ok ? "pass  " : "FAIL  ") + name); }
IStoragePart Box(params (int slot, uint id, int n)[] items) { IStoragePart b = new StorageState(); foreach (var i in items) b = b.WithUpdatedSlot((byte)i.slot, new InventorySlot { HasItem = true, ItemId = i.id, Quantity = (byte)i.n }); return b; }

var box = Box(); Check("adds across stacks", ItemLogic.Add(ref box, 101, 45, 20) == 45 && box.GetSlot(2).Quantity == 5);
Check("a full box refuses", ItemLogic.Add(ref box, 101, 1000, 20) == 155 && ItemLogic.Count(box, 101) == 200 && !ItemLogic.HasRoom(box, 101, 20));
Check("remove empties slots", ItemLogic.Remove(ref box, 101, 190) == 190 && ItemLogic.Count(box, 101) == 10 && !box.GetSlot(9).HasItem);
var drill = Box(); ItemLogic.Add(ref drill, 101, 999, 20, 1);
Check("drill keeps slot 0 for wood", !drill.GetSlot(0).HasItem && ItemLogic.Count(drill, 101) == 180 && !ItemLogic.HasRoom(drill, 101, 20, 1));
var rng = new Random(1); bool kept = true, noOver = true;
for (int run = 0; run < 20000; run++) {
  uint[] ids = { 101, 110, 112 }; IStoragePart a = Box(), b = Box();
  for (int i = 0; i < 10; i++) { if (rng.Next(2) == 0) a = a.WithUpdatedSlot((byte)i, new InventorySlot { HasItem = true, ItemId = ids[rng.Next(3)], Quantity = (byte)rng.Next(1, 21) }); if (rng.Next(3) > 0) b = b.WithUpdatedSlot((byte)i, new InventorySlot { HasItem = true, ItemId = ids[rng.Next(3)], Quantity = (byte)rng.Next(1, 21) }); }
  var before = ids.Select(x => ItemLogic.Count(a, x) + ItemLogic.Count(b, x)).ToArray(); uint id = ids[rng.Next(3)]; int ask = rng.Next(0, 60), had = ItemLogic.Count(a, id);
  int moved = ItemLogic.Move(ref a, ref b, id, ask, 20);
  kept &= before.SequenceEqual(ids.Select(x => ItemLogic.Count(a, x) + ItemLogic.Count(b, x))) && had - ItemLogic.Count(a, id) == moved;
  noOver &= moved <= ask; for (int i = 0; i < 10; i++) noOver &= b.GetSlot((byte)i).Quantity <= 20;
}
Check("20,000 random moves never create or lose items", kept); Check("moves never exceed the request or a stack", noOver);
bool on = false; var seen = new List<bool>(); foreach (int n in new[] { 50, 19, 20, 99, 100, 60, 19 }) seen.Add(on = ItemLogic.Refill(on, n, 20, 100));
Check("monitor turns on when low and off when full", seen.SequenceEqual(new[] { false, true, true, true, false, false, true }));
Check("low above high still turns off", !ItemLogic.Refill(true, 50, 50, 10));
var w = new List<KeyValuePair<uint, int>> { new(101, 3), new(112, 1) }; int iron = 0; for (int i = 0; i < 4000; i++) if (ItemLogic.Pick(w, i / 4000.0) == 101) iron++;
Check("drill picks follow the rocks around it", iron == 3000);

var up = new UnityEngine.Vector3(0, 1, 0); UnityEngine.Vector3 V(float x, float y, float z) => new(x, y, z);
Check("saw reaches a tree beside the blade, not one 3 m away", SawLogic.Touches(V(0, 1, 0), V(0, 0, 0), up, V(2, 0, 0)) && !SawLogic.Touches(V(0, 1, 0), V(0, 0, 0), up, V(3, 0, 0)));
Check("saw flies over trees below it", !SawLogic.Touches(V(0, 20, 0), V(0, 0, 0), up, V(0, 0, 0)));
Check("saw looks ahead when moving, never behind", SawLogic.Touches(V(0, 1, 0), V(0, 0, 20), up, V(0, 0, 8)) && !SawLogic.Touches(V(0, 1, 0), V(0, 0, 20), up, V(0, 0, -8)));
bool hit = true; for (int speed = 1; speed <= 60; speed++) { bool cut = false; for (float z = 0; z < 99 && !cut; z += speed * 0.02f) cut = SawLogic.Touches(V(0, 1, z), V(0, 0, speed), up, V(1.5f, 0, 100)); hit &= cut; }
Check("saw catches a tree at 1 to 60 m/s before reaching it", hit);
string game = @"C:\Program Files (x86)\Steam\steamapps\common\StellarDrive Demo\"; string managed = game + @"StellarDrive_Data\Managed\";
string dll = args[0]; var resolver = new DefaultAssemblyResolver(); resolver.AddSearchDirectory(managed); resolver.AddSearchDirectory(game + @"MelonLoader\net35"); resolver.AddSearchDirectory(game + "Mods");
var mod = ModuleDefinition.ReadModule(dll, new ReaderParameters { AssemblyResolver = resolver });
var missing = new List<string>(); foreach (var r in mod.GetMemberReferences()) { try { if (r is MethodReference mr ? mr.Resolve() == null : ((FieldReference)r).Resolve() == null) missing.Add(r.FullName); } catch (Exception e) { missing.Add(r.FullName + " " + e.Message); } }
missing.RemoveAll(x => x.Contains("[") && x.Contains("System.")); foreach (var x in missing) Console.WriteLine("   " + x);
Check("every game call exists in the installed game", missing.Count == 0);
Check("netstandard is in the game folder", File.Exists(managed + "netstandard.dll"));
var ships = ModuleDefinition.ReadModule(managed + "Ships.dll"); var upd = ships.GetType("Ships.Cables.SignalConnectionsServerUpdater"); var vals = ships.GetType("Ships.Cables.SignalConnectionGroupValues");
Check("signal hooks match", vals.Methods.Any(m => m.Name == "GetSocketSignal" && m.Parameters.Single().Name == "entityPartSocket") && vals.Methods.Any(m => m.Name == "TryAddSocket" && m.Parameters.Select(p => p.Name).Take(2).SequenceEqual(new[] { "socket", "inputs" })) && new[] { "BuildOperationsStackCache", "RecurseQueueEvaluation" }.All(n => upd.Methods.Any(m => m.Name == n)) && upd.Fields.Any(f => f.Name == "_operationsToTraverse"));
var op = upd.NestedTypes.Single(t => t.Name == "SignalEvaluationOperation"); Check("signal step layout matches", op.Fields.Any(f => f.Name == "Operation") && op.Fields.Any(f => f.Name == "CableGroupId") && upd.NestedTypes.Single(t => t.Name == "OperationType").Fields.Any(f => f.Name == "EvaluateCableGroup"));
Check("power hook matches", ships.GetType("Ships.TrackedShipServer").Methods.Any(m => m.Name == "WritePowerRequests" && m.Parameters.Single().Name == "deltaTime"));
var players = ModuleDefinition.ReadModule(managed + "Players.dll"); var research = ModuleDefinition.ReadModule(managed + "Research.dll");
Check("host check hooks match", players.GetType("Players.Services.PlayerShipSocketHoverTracker").Methods.Any(m => m.Name == "SetSocket" && m.Parameters.Single().Name == "partSocket") && research.GetType("Research.ResearchClientProxy").Methods.Any(m => m.Name == "IsPartUnlocked" && m.Parameters.Single().Name == "part"));
using var pack = JsonDocument.Parse(new StreamReader(((EmbeddedResource)mod.Resources.Single(r => r.Name == "MaterialAutomation.pack.json")).GetResourceStream()).ReadToEnd());
Check("model files are packed in", new[] { "ma_auger", "ma_sawblade" }.All(n => mod.Resources.Any(r => r.Name == "MaterialAutomation." + n + ".obj")));
var code = mod.GetType("MaterialAutomation.Plugin").NestedTypes.Count; var parts = pack.RootElement.GetProperty("parts").EnumerateArray().ToList();
Check("socket numbers run 0,1,2", parts.All(p => p.GetProperty("sockets").EnumerateArray().Select((s, i) => s.GetProperty("id").GetInt32() == i).All(x => x)));
string registry = "\n" +  string.Join("\n", File.ReadAllLines(game + @"UserData\DemoUnlockAll_registry.txt").Where(l => !parts.Concat(pack.RootElement.GetProperty("research").EnumerateArray()).Any(p => l.Contains(" : " + (p.TryGetProperty("label", out var q) ? q : p.GetProperty("name")).GetString() + " :")))); Check("part and research numbers are free", parts.Concat(pack.RootElement.GetProperty("research").EnumerateArray()).All(p => !registry.Contains("\n  " + p.GetProperty("id").GetInt32() + " :")));
Console.WriteLine(bad == 0 ? "ALL PASS" : bad + " FAILED"); return bad;
