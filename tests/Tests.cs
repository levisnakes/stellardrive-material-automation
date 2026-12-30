using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json;
using Items.Model; using MaterialAutomation; using Mono.Cecil; using Ships.Interface.Model.Parts.State; using Ships.Interface.Model.Parts.StateTypes;
int bad = 0; void Check(string name, bool ok) { if (!ok) bad++; Console.WriteLine((ok ? "pass  " : "FAIL  ") + name); }
IStoragePart Box(params (int slot, uint id, int n)[] items) { IStoragePart b = new StorageState(); foreach (var i in items) b = b.WithUpdatedSlot((byte)i.slot, new InventorySlot { HasItem = true, ItemId = i.id, Quantity = (byte)i.n }); return b; }

var box = Box(); Check("adds across stacks", ItemLogic.Add(ref box, 101, 45, 20) == 45 && box.GetSlot(2).Quantity == 5);
Check("a full box refuses", ItemLogic.Add(ref box, 101, 1000, 20) == 155 && ItemLogic.Count(box, 101) == 200 && !ItemLogic.HasRoom(box, 101, 1, 20));
Check("remove empties slots", ItemLogic.Remove(ref box, 101, 190) == 190 && ItemLogic.Count(box, 101) == 10 && !box.GetSlot(9).HasItem);
IStoragePart tight = Box(Enumerable.Range(0, 10).Select(i => (i, 101u, i == 0 ? 18 : 20)).ToArray());
Check("a rock that only partly fits is left standing", ItemLogic.HasRoom(tight, 101, 2, 20) && !ItemLogic.HasRoom(tight, 101, 3, 20) && !ItemLogic.HasRoom(tight, 110, 1, 20));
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

bool Near(float a, float b, float by = 0.01f) => Math.Abs(a - b) <= by;
Check("turret angles: ahead, right, left, up", TurretAim.TryAt(0, 0, 5, out var t0) && Near(t0.Yaw, 0) && Near(t0.Pitch, 0) && TurretAim.TryAt(5, 0, 0, out var t1) && Near(t1.Yaw, 90) && TurretAim.TryAt(-5, 0, 0, out var t2) && Near(t2.Yaw, -90) && TurretAim.TryAt(0, 5, 5, out var t3) && Near(t3.Pitch, 45));
Check("turret will not fire down through its own base", !TurretAim.TryAt(0, -5, 1, out _) && TurretAim.TryAt(0, -2, 5, out _));
var shortWay = new TurretAim { Yaw = 170 }.Towards(new TurretAim { Yaw = -170 }, 15); Check("turret turns the short way round", Near(shortWay.Yaw, -175));
bool lands = true; double worst = 0; for (int k = 0; k < 5000; k++) { var gun = new TurretAim { Yaw = rng.Next(-180, 180), Pitch = rng.Next(-35, 88) }; if (!TurretAim.TryAt(rng.Next(-30, 31) + .5f, rng.Next(-8, 31), rng.Next(-30, 31) + .5f, out var goal)) continue; double time = 0; while (!gun.IsOn(goal, 1f) && time < 5) { gun = gun.Towards(goal, 240f * 0.02f); time += 0.02; } lands &= gun.IsOn(goal, 1f); worst = Math.Max(worst, time); }
Check("turret always gets on target, in " + worst.ToString("0.00") + " s at worst", lands && worst <= 0.8);
InventorySlot Slot(uint id, int n) => n > 0 ? new InventorySlot { HasItem = true, ItemId = id, Quantity = (byte)n } : default;
// Burns until empty in 50 steps a second. Returns seconds alight, total push (wood second = 1) and the strongest moment.
(double time, double push, double top) RunOut(InventorySlot s, float partial, uint alight, bool blast, float throttle = 1, float wood = 20) { double time = 0, push = 0, top = 0; for (int k = 0; k < 200000; k++) { float o = Fuel.Burn(ref s, ref partial, ref alight, throttle, 0.02f, wood, blast); if (o <= 0) break; time += 0.02; push += o * 0.02; top = Math.Max(top, o); } return (time, push, top); }
bool Runs(InventorySlot s, bool blast, double time, double power) { var r = RunOut(s, 0, 0, blast); return Math.Abs(r.time - time) < time * 0.01 + 0.05 && Math.Abs(r.top - power) < 0.001 && Math.Abs(r.push - time * power) < time * power * 0.01; }
Check("wood burns exactly as in the game: 20 s each, full thrust", Runs(Slot(110, 3), false, 60, 1));
Check("charcoal: 4500 thrust for 40 s, Star Fuel: 6000 for 60 s", Runs(Slot(27110, 3), false, 120, 1.5) && Runs(Slot(27111, 3), false, 180, 2) && 3000 * 1.5 == 4500);
Check("Blast Thruster: 9000 for 20 s, 12000 for 30 s, no wood", Runs(Slot(27110, 3), true, 60, 3) && Runs(Slot(27111, 3), true, 90, 4) && RunOut(Slot(110, 3), 0, 0, true).push == 0);
Check("half throttle gives half the thrust for twice as long", RunOut(Slot(27110, 1), 0, 0, false, .5f) is var half && Math.Abs(half.time - 80) < .5 && Math.Abs(half.top - .75) < .001);
Check("changing fuel finishes the old piece first", RunOut(Slot(27111, 1), .5f, 110, false) is var swap && Math.Abs(swap.time - 70) < .5 && Math.Abs(swap.push - (10 + 120)) < 1);
var idle = Slot(27110, 5); float idlePart = 0; uint idleLit = 0; Fuel.Burn(ref idle, ref idlePart, ref idleLit, 0, .02f, 20, false); Check("no throttle uses no fuel", idle.Quantity == 5 && idlePart == 0);
bool fair = true; for (int k = 0; k < 2000; k++) { uint[] ids = { 110, 27110, 27111, 9400 }; uint waiting = ids[rng.Next(4)], lit = ids[rng.Next(4)]; int n = rng.Next(0, 6); float p = (float)rng.NextDouble() * .99f; double E(uint id) { var f = Fuel.Of(id, false); return 20.0 * f.Power * f.Life; } double want = n * E(waiting) + p * E(lit); double got = RunOut(Slot(waiting, n), p, lit, false).push; fair &= Math.Abs(got - want) < 0.5 + want * 0.01; }
Check("2,000 random mixes never gain or lose fuel", fair);
Check("coal from another mod still burns like wood", Fuel.Of(9400, false).Power == 1 && Runs(Slot(9400, 2), false, 40, 1));
uint Pick(uint holding, bool blast, uint[] allow, params uint[] have) => Fuel.Choose(holding, blast, allow.Contains, have.Contains); uint[] any = { 110, 27110, 27111 };
Check("feeder gives the best fuel there is", Pick(0, false, any, 110, 27110) == 27110 && Pick(0, false, any, 110) == 110 && Pick(0, false, any) == 0);
Check("feeder waits for the old fuel to run out before changing", Pick(110, false, any, 110, 27110) == 0 && Pick(110, false, any, 110) == 110 && Pick(27111, false, any, 110) == 0);
Check("feeder keeps to the player's choice and never puts wood in a Blast Thruster", Pick(0, false, new uint[] { 110 }, any) == 110 && Pick(0, true, any, 110) == 0 && Pick(0, true, any, 110, 27110) == 27110);
int Stack(uint id) => 20; bool exact = true; foreach (var recipe in Recipe.All) { var full = Box(recipe.Inputs.Select((q, i) => (i, q.Id, 20)).ToArray()); int most = recipe.Inputs.Min(q => 20 / q.Count), n = 0; while (recipe.TryMake(ref full, Stack)) n++; exact &= n == most && ItemLogic.Count(full, recipe.Output) == n * recipe.Made && recipe.Inputs.All(q => ItemLogic.Count(full, q.Id) == 20 - n * q.Count) && recipe.Missing(full) != 0; }
Check("recipes use exactly their ingredients and stop when short", exact);
IStoragePart crammed = Box(Enumerable.Range(0, 10).Select(i => (i, i == 0 ? 110u : 101u, 20)).ToArray()); var wasFull = crammed; Check("a full machine keeps its ingredients", !Recipe.Kiln.TryMake(ref crammed, Stack) && ReferenceEquals(crammed, wasFull));
// Pipes are letters, parts are numbers: saw -a- 1 -b- 2 -c- 3, with 3 looping back to 1 and 4 on its own pipe.
var pipes = new Dictionary<string, int[]> { ["a"] = new[] { 1 }, ["b"] = new[] { 1, 2 }, ["c"] = new[] { 2, 3 }, ["loop"] = new[] { 3, 1 }, ["other"] = new[] { 4 } };
List<int> Line(Func<int, bool> passes) => Chain.Follow(new[] { "a" }, p => pipes[p], n => passes(n) ? pipes.Where(p => p.Value.Contains(n)).Select(p => p.Key) : Enumerable.Empty<string>());
Check("a daisy chain is followed to the end, each part once", Line(n => true).OrderBy(n => n).SequenceEqual(new[] { 1, 2, 3 }) && Line(n => true)[0] == 1);
Check("the line stops at a part that does not pass items on", Line(n => n != 2).Contains(2) && Line(n => n == 1).SequenceEqual(new[] { 1, 2, 3 }) && Line(n => false).SequenceEqual(new[] { 1 }));
var far = Enumerable.Range(0, 200).ToArray(); Check("a chain of 200 machines is followed in order", Chain.Follow(new[] { 0 }, p => far.Where(n => n == p || n == p - 1), n => new[] { n, n + 1 }).SequenceEqual(far));

var up = new UnityEngine.Vector3(0, 1, 0); UnityEngine.Vector3 V(float x, float y, float z) => new(x, y, z);
bool Cut(UnityEngine.Vector3 tip, UnityEngine.Vector3 v, UnityEngine.Vector3 u, UnityEngine.Vector3 foot, float reach = 2.5f, float height = 15f) => CutLogic.Touches(tip, v, u, foot, reach, height);
Check("drill reaches a rock beside it, not one far below", Cut(V(0, 1, 0), V(0, 0, 0), up, V(2.8f, 0, 0), 3f, 5f) && !Cut(V(0, 6, 0), V(0, 0, 0), up, V(0, 0, 0), 3f, 5f));
Check("saw reaches a tree beside the blade, not one 3 m away", Cut(V(0, 1, 0), V(0, 0, 0), up, V(2, 0, 0)) && !Cut(V(0, 1, 0), V(0, 0, 0), up, V(3, 0, 0)));
Check("saw flies over trees below it", !Cut(V(0, 20, 0), V(0, 0, 0), up, V(0, 0, 0)));
Check("saw looks ahead when moving, never behind", Cut(V(0, 1, 0), V(0, 0, 20), up, V(0, 0, 8)) && !Cut(V(0, 1, 0), V(0, 0, 20), up, V(0, 0, -8)));
bool hit = true; for (int speed = 1; speed <= 60; speed++) { bool cut = false; for (float z = 0; z < 99 && !cut; z += speed * 0.02f) cut = Cut(V(0, 1, z), V(0, 0, speed), up, V(1.5f, 0, 100)); hit &= cut; }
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
var acc = players.GetTypes().Single(t => t.Name == "PlayerInventoryTransactions").NestedTypes.Single(t => t.Name == "ChestAccessor");
Check("fuel by hand hook matches", acc.Methods.Any(m => m.Name == "CanReceiveItem" && m.Parameters.Single().Name == "itemId") && new[] { "_storagePart", "_state" }.All(n => acc.Fields.Any(f => f.Name == n)));
bool Hook(string type, string method, string arg, params string[] fields) { var t = ships.GetTypes().Single(x => x.Name == type); return t.Methods.Count(m => m.Name == method && m.Parameters.Single().Name == arg) == 1 && fields.All(n => t.Fields.Any(f => f.Name == n)); }
Check("thruster and generator hooks match", Hook("WoodThrustersUpdater", "Update", "deltaTime", "_ship") && Hook("PowerGeneratorUpdaters", "Update", "deltaTime", "_ship", "_power") && Hook("PowerGeneratorUpdaters", "WriteProductionCapacity", "deltaTime", "_ship", "_power") && Hook("ThrusterFlameVFX", "SetIntensity", "intensity"));
double Const(string type, string field) => Convert.ToDouble(resolver.Resolve(AssemblyNameReference.Parse("Ships.Interface")).MainModule.GetTypes().Single(t => t.Name == type).Fields.Single(f => f.Name == field).Constant);
Check("wood burns at the speed the mod expects", Math.Abs(1 / Const("WoodThrusterState", "WoodConsumptionRate") - Fuel.ThrusterSeconds) < .01 && Math.Abs(1 / Const("WoodPowerGeneratorState", "WoodConsumptionRate") - Fuel.GeneratorSeconds) < .01 && Const("WoodThrusterState", "ThrustStrength") == 3000);
var kit = ModuleDefinition.ReadModule(game + @"Mods\SDModKit.dll"); Check("Blast Thruster body hook matches", kit.GetTypes().Single(t => t.Name == "ContentBuilder").Methods.Single(m => m.Name == "Configure").Parameters.Select(p => p.Name).ToHashSet().IsSupersetOf(new[] { "def", "prefab" }));
Check("host check hooks match", players.GetType("Players.Services.PlayerShipSocketHoverTracker").Methods.Any(m => m.Name == "SetSocket" && m.Parameters.Single().Name == "partSocket") && research.GetType("Research.ResearchClientProxy").Methods.Any(m => m.Name == "IsPartUnlocked" && m.Parameters.Single().Name == "part"));
using var pack = JsonDocument.Parse(new StreamReader(((EmbeddedResource)mod.Resources.Single(r => r.Name == "MaterialAutomation.pack.json")).GetResourceStream()).ReadToEnd());
string[] used = pack.RootElement.GetProperty("parts").EnumerateArray().Select(p => p.GetProperty("visual")).Concat(pack.RootElement.GetProperty("items").EnumerateArray().Select(p => p.GetProperty("model"))).SelectMany(p => p.GetProperty("meshes").EnumerateArray()).Where(m => m.TryGetProperty("resource", out _)).Select(m => m.GetProperty("resource").GetString()).ToArray();
string Obj(string n) => new StreamReader(((EmbeddedResource)mod.Resources.Single(r => r.Name == "MaterialAutomation." + n)).GetResourceStream()).ReadToEnd();
Check("model files and texture are packed in", used.Length > 30 && used.Append("ma_ink.png").All(n => mod.Resources.Any(r => r.Name == "MaterialAutomation." + n)));
Check("drill, saw and turret have moving pieces", new[] { "ma_spin_bit_mid.obj", "ma_spin_saw_light.obj", "ma_yaw_light.obj", "ma_aim_light.obj" }.All(n => used.Contains(n)));
// The game mirrors X on load. After that the blade's edge must turn clockwise going up from the tip, so Spinner's turn carries material back towards the ship.
double Wind(string n) { double sum = 0, last = double.NaN; foreach (var e in Obj(n).Split('\n').Where(l => l.StartsWith("v ")).Select(l => l.Split(' ').Skip(1).Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).GroupBy(v => Math.Round(v[1], 2)).OrderBy(g => g.Key).Select(g => g.OrderByDescending(v => v[0] * v[0] + v[2] * v[2]).First())) { double a = Math.Atan2(e[2], -e[0]); if (!double.IsNaN(last)) { double d = a - last; while (d > Math.PI) d -= 2 * Math.PI; while (d < -Math.PI) d += 2 * Math.PI; sum += d; } last = a; } return sum; }
Check("drill spiral winds the right way for its spin", Wind("ma_spin_bit_mid.obj") < -12);
bool Outward(string n) { var v = new List<double[]>(); double vol = 0; foreach (string l in Obj(n).Split('\n')) { var w = l.Trim().Split(' '); if (w[0] == "v") v.Add(w.Skip(1).Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray()); else if (w[0] == "f") { var t = w.Skip(1).Select(x => v[int.Parse(x.Split('/')[0]) - 1]).ToArray(); vol += t[0][0] * (t[1][1] * t[2][2] - t[1][2] * t[2][1]) - t[0][1] * (t[1][0] * t[2][2] - t[1][2] * t[2][0]) + t[0][2] * (t[1][0] * t[2][1] - t[1][1] * t[2][0]); } } return vol > 0; }
Check("every model's faces point outwards", used.All(Outward));
foreach (string asset in new[] { "MAWoodDrill", "MAShipSaw", "MABlastThruster" }) {
  var p = pack.RootElement.GetProperty("parts").EnumerateArray().Single(x => x.GetProperty("asset").GetString() == asset); double low = 9, high = 0;
  foreach (var m in p.GetProperty("visual").GetProperty("meshes").EnumerateArray().Where(m => !m.GetProperty("resource").GetString().StartsWith("ma_spin"))) foreach (string l in Obj(m.GetProperty("resource").GetString()).Split('\n').Where(l => l.StartsWith("v "))) { double y = double.Parse(l.Split(' ')[2], System.Globalization.CultureInfo.InvariantCulture); low = Math.Min(low, y); high = Math.Max(high, y); }
  Check(asset + " attaches to walls, its back flat on the wall", p.GetProperty("snapping").GetString() == "PreciseOnAny" && Math.Abs(low) < 0.01 && high > 0.5); }
var code = mod.GetType("MaterialAutomation.Plugin").NestedTypes.Count; var parts = pack.RootElement.GetProperty("parts").EnumerateArray().ToList();
Check("socket numbers run 0,1,2", parts.All(p => p.GetProperty("sockets").EnumerateArray().Select((s, i) => s.GetProperty("id").GetInt32() == i).All(x => x)));
string registry = "\n" +  string.Join("\n", File.ReadAllLines(game + @"UserData\DemoUnlockAll_registry.txt").Where(l => !new[] { "27100 : Wood Drill :", "27101 : Auto Miner :", "27101 : Auto Mining :" }.Any(l.Contains) && !parts.Concat(pack.RootElement.GetProperty("research").EnumerateArray()).Any(p => l.Contains(" : " + (p.TryGetProperty("label", out var q) ? q : p.GetProperty("name")).GetString() + " :")))); Check("part and research numbers are free", parts.Concat(pack.RootElement.GetProperty("research").EnumerateArray()).All(p => !registry.Contains("\n  " + p.GetProperty("id").GetInt32() + " :")));
Check("item numbers are free", pack.RootElement.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt32()).SequenceEqual(new[] { 27110, 27111, 27112, 27113, 27114 }) && !new[] { 27110, 27111, 27112, 27113, 27114 }.Any(n => System.Text.RegularExpressions.Regex.IsMatch(registry, @"^  (?!(Charcoal : 27110|Star Fuel : 27111|Steel : 27112|Laser Core : 27113|Star Core : 27114)\s*$)\S.* : " + n + @"\s*$", System.Text.RegularExpressions.RegexOptions.Multiline)));
foreach (var recipe in Recipe.All) { var p = parts.Single(x => x.GetProperty("asset").GetString() == recipe.Asset); string types = string.Join(",", p.GetProperty("sockets").EnumerateArray().Select(q => q.GetProperty("type").GetString())); Check(recipe.Asset + " has its cables in the right order", types == (recipe.Watts > 0 ? "item,item,power,signal" : "item,item,signal")); }
var known = new HashSet<string> { "101", "102", "103", "104", "109", "110", "112" }; var unlocked = pack.RootElement.GetProperty("research").EnumerateArray().SelectMany(r => r.GetProperty("parts").EnumerateArray().Select(q => q.GetString())).ToList();
Check("every machine can be researched, and steel is only needed after the Smelter", Recipe.All.Select(r => r.Asset).Append("MABlastThruster").All(unlocked.Contains) && parts.Where(p => p.GetProperty("asset").GetString() != "MABlastThruster").Concat(pack.RootElement.GetProperty("research").EnumerateArray()).All(p => p.GetProperty("cost").EnumerateObject().All(c => known.Contains(c.Name))));
// The game's own research boxes (8890 is Cables Management): number, column, row, what it needs.
var tree = new List<(int id, int x, int y, int[] needs)> { (1,0,3,new int[0]), (2,1,3,new[]{1}), (6,1,5,new[]{1}), (17,1,1,new[]{1}), (8890,1,2,new[]{1}), (7,2,6,new[]{6}), (18,2,5,new[]{6}), (8,2,4,new[]{2}), (12,2,3,new[]{2}), (14,2,1,new[]{17}), (20,3,4,new[]{8}), (16,3,5,new[]{18}), (15,3,2,new[]{12}), (4,4,2,new[]{15}), (22,5,3,new[]{12}) };
tree.AddRange(pack.RootElement.GetProperty("research").EnumerateArray().Select(r => (r.GetProperty("id").GetInt32(), r.GetProperty("position")[0].GetInt32(), r.GetProperty("position")[1].GetInt32(), r.GetProperty("requires").EnumerateArray().Select(q => q.GetInt32()).ToArray())));
var lines = tree.SelectMany(t => t.needs.Select(n => tree.Single(q => q.id == n)).Select(q => (from: q.id, to: t.id, x1: q.x * 500 + 205, y1: q.y * 260, x2: t.x * 500 - 205, y2: t.y * 260))).ToList();
Check("research boxes sit in free cells", tree.Select(t => (t.x, t.y)).Distinct().Count() == tree.Count);
Check("no research line runs through a box", lines.All(l => l.x1 < l.x2 && Enumerable.Range(1, 199).All(i => { double x = l.x1 + (l.x2 - l.x1) * i / 200.0, y = l.y1 + (l.y2 - l.y1) * i / 200.0; return tree.All(t => t.id == l.from || t.id == l.to || Math.Abs(x - t.x * 500) > 205 || Math.Abs(y - t.y * 260) > 85); })));
double Side(int ax, int ay, int bx, int by, int cx, int cy) => Math.Sign((double)(bx - ax) * (cy - ay) - (double)(by - ay) * (cx - ax));
Check("our research lines cross no other line", lines.Where(l => l.to >= 27100 && l.to < 27200).All(l => lines.All(m => l.from == m.from || l.to == m.to || !(Side(l.x1, l.y1, l.x2, l.y2, m.x1, m.y1) * Side(l.x1, l.y1, l.x2, l.y2, m.x2, m.y2) < 0 && Side(m.x1, m.y1, m.x2, m.y2, l.x1, l.y1) * Side(m.x1, m.y1, m.x2, m.y2, l.x2, l.y2) < 0))));
foreach (var p in parts) {
  double low = p.GetProperty("visual").GetProperty("meshes").EnumerateArray().Where(m => m.TryGetProperty("resource", out var r) && !r.GetString().StartsWith("ma_spin") && !r.GetString().StartsWith("ma_yaw") && !r.GetString().StartsWith("ma_aim")).SelectMany(m => Obj(m.GetProperty("resource").GetString()).Split('\n').Where(l => l.StartsWith("v ")).Select(l => double.Parse(l.Split(' ')[2], System.Globalization.CultureInfo.InvariantCulture) + m.GetProperty("position")[1].GetDouble())).Min();
  Check(p.GetProperty("label").GetString() + " goes on any surface, flat against it", p.GetProperty("snapping").GetString() == "PreciseOnAny" && Math.Abs(low) < 0.01); }
// How the game picks a position along one direction, from its PreciseSnappingDetection: a quarter-tile grid, moved by an eighth for sizes under 1.
double Snap(double at, double size) { double o = size < 1 ? .5 : 0; return (Math.Round(at * 4 + o) - o) / 4; }
bool Reaches(double size, double goal) => Enumerable.Range(-100, 201).Any(i => Math.Abs(Snap(i / 100.0, size) - goal) < 1e-9);
Check("a part that lists its exact size misses the middle of a tile, one that lists a full tile reaches it", !Reaches(.94, 0) && !Reaches(.27, 0) && new[] { 0, .25, .5, -.25 }.All(g => Reaches(1, g)));
var center = mod.GetType("MaterialAutomation.CenterOnTiles").Methods.Single(m => m.Name == "Postfix"); var configure = kit.GetTypes().Single(t => t.Name == "ContentBuilder").Methods.Single(m => m.Name == "Configure");
Check("centering hook matches and covers every part", center.Parameters.All(q => configure.Parameters.Any(r => r.Name == q.Name && r.ParameterType.FullName == q.ParameterType.FullName)) && parts.All(p => mod.GetType("MaterialAutomation.PartSetup").Methods.Single(m => m.Name == ".cctor").Body.Instructions.Any(i => (i.Operand as string) == p.GetProperty("asset").GetString()) || mod.GetTypes().SelectMany(t => t.Fields).Any(f => f.HasConstant && (f.Constant as string) == p.GetProperty("asset").GetString())));
var snapper = ModuleDefinition.ReadModule(managed + "Tools.dll").GetTypes().Single(t => t.Name == "PreciseSnappingDetection").Methods.Single(m => m.Name == "SnapInsideCoord");
Check("the game still snaps parts the way this was worked out", snapper.Body.Instructions.Count(i => i.OpCode.Name == "ldc.r4" && (float)i.Operand == 1f) >= 3 && snapper.Body.Instructions.Any(i => i.OpCode.Name == "ldc.i4.4"));
int[][] Tidy(params int[][] rows) => TabCleaner.Clean(rows, id => id is 27100 or 27106);
Check("the Extra tab goes when it holds only the drill and saw", Tidy(new[] { 27100, 27106 }) is { Length: 0 });
Check("other parts in Extra stay, without the drill and saw", Tidy(new[] { 27100, 5, 27106 }, new[] { 27100 }, new[] { 7, 8 }) is { Length: 2 } left && left[0].SequenceEqual(new[] { 5 }) && left[1].SequenceEqual(new[] { 7, 8 }));
Check("tabs without the mod's parts are not touched", Tidy(new[] { 1, 2 }, null) == null && TabCleaner.Clean<int>(null, id => true) == null && Tidy() == null);
Check("every part of the mod asks for the Automation tab", parts.All(p => p.GetProperty("buildTab").GetString() == "Automation"));
var menu = ModuleDefinition.ReadModule(managed + "UI.dll").GetType("UI.BuildMenu.BuildMenu"); var tidy = mod.GetType("MaterialAutomation.OneTabPerPart").Methods.Single(m => m.Name == "Prefix");
Check("build menu hook matches and runs after the kit's", menu.Methods.Count(m => m.Name == "Start") == 1 && menu.Fields.Any(f => f.Name == "tabsConfig" && f.FieldType.FullName + "&" == tidy.Parameters.Single().ParameterType.FullName) && tidy.CustomAttributes.Any(a => a.AttributeType.Name == "HarmonyPriority" && (int)a.ConstructorArguments[0].Value == 0)
  && kit.GetTypes().Single(t => t.Name == "CustomParts").Methods.Any(m => m.Name == "BeforeBuildMenuStart" && m.CustomAttributes.All(a => a.AttributeType.Name != "HarmonyPriority")));
var menus = kit.GetTypes().Single(t => t.Name == "ContentConfigMenu");
MethodDefinition[] Takes(params string[] types) => menus.Methods.Where(m => m.IsStatic && m.IsPrivate && m.ReturnType.FullName == "System.Void" && m.Parameters.Select(q => q.ParameterType.FullName).SequenceEqual(types)).ToArray();
const string ListOf = "System.Collections.Generic.List`1<SDModKit.Content.";
var drawRows = Takes(ListOf + "ConfigRow>"); var drawIcons = Takes("UnityEngine.Transform", ListOf + "ConfigIcon>");
Check("the kit's two menu drawing methods are found, each exactly once", drawRows.Length == 1 && drawIcons.Length == 1 && menus.Fields.Any(f => f.Name == "_layout" && f.IsStatic && f.FieldType.Name == "MenuLayout"));
Check("the kit names each row after its label and its picture grid Icons", drawIcons[0].Body.Instructions.Any(i => (i.Operand as string) == "Icons") && Takes("SDModKit.Content.ConfigRow").Any(m => m.Body.Instructions.Any(i => (i.Operand as string) == "row")));
var panelTypes = mod.GetTypes().Where(t => t.Name is "Feeder" or "Sorter" or "StockMonitor" or "TrashChute").ToArray();
Check("every picture row in a panel menu has a label to find it by", panelTypes.Length == 4 && parts.Count(p => p.TryGetProperty("menu", out var m) && m.GetString() == "panel") == 4
  && panelTypes.All(t => { var calls = t.Methods.Single(m => m.Name == "DescribeConfig").Body.Instructions.Where(i => i.Operand is MethodReference r && r.Name == "Picker").ToArray(); return calls.Length > 0 && calls.All(c => c.Previous.OpCode.Name != "ldnull"); }));
Check("the status is sent along with the settings", mod.GetTypes().Single(t => t.Name == "Machine").Methods.Where(m => m.Name is "Every" or "AddStatus").All(m => m.Body.Instructions.Any(i => (i.Operand as string) == "status")));
Check("with no up, as among asteroids, only the distance counts", CutLogic.Touches(new(0, 2, 0), default, default, default, 3, 5) && CutLogic.Touches(new(0, -2.5f, 0), default, default, default, 3, 5) && !CutLogic.Touches(new(0, 0, 3.5f), default, default, default, 3, 5) && CutLogic.Touches(new(0, 0, 5), new(0, 0, -10), default, default, 3, 5));
MethodDefinition Mine(string type, string method) => mod.GetTypes().Single(t => t.Name == type).Methods.Single(m => m.Name == method);
bool Calls(MethodDefinition m, string name) => m.Body.Instructions.Any(i => (i.Operand as MethodReference)?.Name == name);
Check("a rock is handed out once: taking it switches it off, and every machine takes it the same way", Calls(Mine("Ground", "Take"), "set_enabled") && Calls(Mine("Ground", "Take"), "get_enabled") && Calls(Mine("Ground", "Rocks"), "get_enabled") && Calls(Mine("FrontCutter", "Cut"), "Take") && Calls(Mine("LaserTurret", "Collect"), "Take"));
var planets = ModuleDefinition.ReadModule(managed + "Planets.dll"); var tools = ModuleDefinition.ReadModule(managed + "Tools.dll");
Check("asteroid ore is found under its asteroid, where the game puts it", Calls(Mine("Ground", "Rocks"), "GetComponentsInChildren") && planets.GetTypes().Single(t => t.Name == "RingAsteroidPhysics").Methods.Single(m => m.Name == "GenerateResourceColliders").Body.Instructions.Any(i => i.Operand is MethodReference r && r.Name == "Instantiate" && r.Parameters.Count == 2));
var marker = tools.GetTypes().Single(t => t.Name == "SocketHighlightPreview").Methods.Where(m => m.Name == "UpdateVisuals").ToArray();
Check("pipe marker fix matches the game", marker.Length == 1 && marker[0].Parameters[0].Name == "cableType" && Mine("PipeMarker", "Prefix").Parameters[0].ParameterType.FullName == marker[0].Parameters[0].ParameterType.FullName + "&");
var drawer = ships.GetTypes().Single(t => t.Name == "CablesVisuals"); var held = Mine("HeldCable", "Prefix");
Check("held cable fix matches the game", drawer.Methods.Count(m => m.Name == "UpdateHeldCableVisuals") == 1 && drawer.Methods.Single(m => m.Name == "UpdateHeldCableVisuals").Parameters[0].Name == held.Parameters[0].Name && drawer.Fields.Single(f => f.Name == "_ships").FieldType.FullName == held.Parameters[1].ParameterType.FullName);
var heard = mod.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody).SelectMany(m => m.Body.Instructions).Select(i => i.Operand as string).Where(x => x != null && x.StartsWith("event:/")).Distinct().ToArray();
Fmod.Load(game + @"StellarDrive_Data\"); foreach (string x in heard) { var (found, is3d) = Fmod.Event(x); Check("the game has the sound " + x + ", heard from its place", found && is3d); }
Check("all six sounds were checked", heard.Length == 6);
Check("ranges are 50, 75 and 100 m, and the best core counts", Core.In(Box()).Range == 50 && Core.In(Box((0, Core.Laser, 1))).Range == 75 && Core.In(Box((3, Core.Laser, 5), (7, Core.Star, 1))).Range == 100 && Core.In(null) == Core.None && Core.In(Box((0, 101, 20))) == Core.None);
Check("the menu, power and beam all follow the core", new[] { 3000f, 4000f, 5000f }.SequenceEqual(new[] { Core.None, Core.All[1], Core.All[0] }.Select(c => c.Watts)) && Mine("PowerRequests", "Postfix").Body.Instructions.Any(i => (i.Operand as FieldReference)?.FullName.Contains("Core::Watts") == true));
Check("the Smelter makes steel unless told otherwise, and each thing has its own settings", Recipe.Chosen("MASmelter", 0) == Recipe.Smelter && Recipe.Chosen("MASmelter", Core.Star) == Recipe.StarCore && Recipe.Chosen("MASmelter", 999) == Recipe.Smelter && Recipe.Chosen("MAKiln", Core.Star) == Recipe.Kiln && Recipe.Chosen("MAFeeder", 0) == null && Recipe.Smelter.Key("stop") == "stop" && Recipe.All.Select(r => r.Asset + r.Key("stop")).Distinct().Count() == Recipe.All.Length && Recipe.Smelter.Stop == 40);
Check("ingredients for every recipe fit in a machine with room for the result", Recipe.All.All(r => r.Inputs.Sum(q => (q.Count * r.Ready + 19) / 20) <= 9));
var techs = pack.RootElement.GetProperty("research").EnumerateArray().ToDictionary(r => r.GetProperty("id").GetInt32());
Check("both cores have their research, in the right order", techs[27107].GetProperty("name").GetString() == "Laser Core" && techs[27108].GetProperty("name").GetString() == "Star Core" && Recipe.LaserCore.Research == 27107 && Recipe.StarCore.Research == 27108 && techs[27107].GetProperty("requires")[0].GetInt32() == 27105 && techs[27108].GetProperty("requires")[0].GetInt32() == 27107);
Check("trash keeps what it is told to keep", ItemLogic.Extra(130, 100, 20) == 20 && ItemLogic.Extra(105, 100, 20) == 5 && ItemLogic.Extra(100, 100, 20) == 0 && ItemLogic.Extra(0, 0, 20) == 0 && ItemLogic.Extra(7, 0, 20) == 7 && ItemLogic.Extra(50, -5, 20) == 20);
int pile = 500; for (int k = 0; k < 200; k++) pile -= ItemLogic.Extra(pile, 60, 20); Check("left running, trash stops exactly at the limit", pile == 60);
var ages = Enumerable.Range(0, 800).Select(i => i / 1000f).ToArray(); Check("trash falls down into the bin and shrinks only below the rim", ages.Zip(ages.Skip(1)).All(p => TrashDrop.Height(p.Second) <= TrashDrop.Height(p.First)) && ages.Where(a => a > .1f && TrashDrop.Scale(a) < 1).All(a => TrashDrop.Height(a) + TrashDrop.Size / 2 < TrashDrop.Rim) && TrashDrop.Scale(.7f) == 0 && TrashDrop.Scale(-1) == 0 && new[] { 0, 1, 1, 2, 3 }.SequenceEqual(new[] { 0, 1, 2, 5, 20 }.Select(TrashDrop.Shown)));
double Height(string n, bool top) { var y = Obj(n).Split('\n').Where(l => l.StartsWith("v ")).Select(l => double.Parse(l.Split(' ')[2], System.Globalization.CultureInfo.InvariantCulture)); return top ? y.Max() : y.Min(); } Check("the bin's rim is where falling items expect it", Math.Abs(Height("ma_trash_yellow.obj", true) - TrashDrop.Rim) < .005 && used.Contains("ma_trash_dark.obj"));
Check("falling trash is only a picture, and every player is told", !new[] { "Rigidbody", "Collider", "NetworkObject", "Instantiate" }.Any(w => mod.GetTypes().Single(t => t.Name == "TrashPiece").Methods.Where(m => m.HasBody).SelectMany(m => m.Body.Instructions).Any(i => i.Operand is MemberReference r && r.FullName.Contains(w))) && Mine("TrashChute", "ServerTick").Body.Instructions.Any(i => (i.Operand as MethodReference)?.FullName.Contains("TrashLink::Send") == true));
var opened = kit.GetTypes().Single(t => t.Name == "ContentMenus").Methods.Single(m => m.Name == "AfterShowMenu"); var first = opened.Body.Instructions.First(i => i.Operand is MethodReference).Operand as MethodDefinition;
Check("the host answers joined players' menus from the start", opened.IsPublic && opened.IsStatic && first != null && first.Parameters.Count == 0 && first.Body.Instructions.Count(i => (i.Operand as MethodReference)?.Name == "RegisterBroadcast") == 3 && Calls(Mine("HostGate", "AnswerMenus"), "AfterShowMenu") && Calls(Mine("HostGate", "Update"), "AnswerMenus"));
Check("trash starts with nothing picked", !parts.Single(p => p.GetProperty("asset").GetString() == "MATrashChute").TryGetProperty("config", out _) && Calls(Mine("TrashChute", "ServerTick"), "GetIds") && Calls(Mine("TrashChute", "ServerTick"), "ChainedStores"));
var physicsUpdater = ModuleDefinition.ReadModule(managed + "Assembly-CSharp.dll").GetTypes().Single(t => t.Name == "WorldPhysicsServerUpdater"); var colliders = planets.GetTypes().Single(t => t.Name == "PlanetColliders");
Check("ground loading hook matches the game", physicsUpdater.Methods.Count(m => m.Name == "ConvertTrackedObjectForColliderGen" && m.ReturnType.Name == "ObjectThatNeedsCollisionGen") == 1 && planets.GetTypes().Single(t => t.Name == "PlanetCollidersServer").Fields.Any(f => f.Name == "_planetColliders") && colliders.Fields.Single(f => f.Name == "_generationPasses").FieldType.FullName.StartsWith("System.Collections.Generic.Dictionary`2<System.UInt32,") && colliders.NestedTypes.Single(t => t.Name == "ObjectColliderGenerationPass") is var passType && !passType.IsValueType && passType.Fields.Single(f => f.Name == "PosAtLastGeneration").FieldType.Name == "Vector3" && Convert.ToDouble(colliders.Fields.Single(f => f.Name == "DistanceUpdateThreshold").Constant) == 50);
var laserMat = File.ReadAllBytes(game + @"StellarDrive_Data\sharedassets0.assets"); Check("the beam colour's name is in the game's files", laserMat.AsSpan().IndexOf(System.Text.Encoding.ASCII.GetBytes("Color_bf5473cc1058405c9c4527f79a647fc4")) >= 0 && mod.GetTypes().Single(t => t.Name == "TurretBeam").Fields.Any(f => (f.Constant as string) == "Color_bf5473cc1058405c9c4527f79a647fc4"));
Check("versions agree and older versions are kept apart", pack.RootElement.GetProperty("version").GetString() == "0.8.1" && (ushort)Convert.ToInt32(mod.GetTypes().Single(t => t.Name == "HostGate").Fields.Single(f => f.Name == "Protocol").Constant) == 8);
Console.WriteLine(bad == 0 ? "ALL PASS" : bad + " FAILED"); return bad;

static class Fmod {
  const string D = "fmodstudio"; static IntPtr system;
  [System.Runtime.InteropServices.DllImport(D)] static extern int FMOD_Studio_System_Create(out IntPtr s, uint v);
  [System.Runtime.InteropServices.DllImport(D)] static extern int FMOD_Studio_System_GetCoreSystem(IntPtr s, out IntPtr c);
  [System.Runtime.InteropServices.DllImport(D)] static extern int FMOD_System_SetOutput(IntPtr c, int o);
  [System.Runtime.InteropServices.DllImport(D)] static extern int FMOD_Studio_System_Initialize(IntPtr s, int n, uint a, uint b, IntPtr x);
  [System.Runtime.InteropServices.DllImport(D)] static extern int FMOD_Studio_System_LoadBankFile(IntPtr s, byte[] f, uint fl, out IntPtr b);
  [System.Runtime.InteropServices.DllImport(D)] static extern int FMOD_Studio_System_GetEvent(IntPtr s, byte[] p, out IntPtr e);
  [System.Runtime.InteropServices.DllImport(D)] static extern int FMOD_Studio_EventDescription_Is3D(IntPtr e, out int d);
  static byte[] Z(string t) => System.Text.Encoding.UTF8.GetBytes(t + "\0");
  public static void Load(string data) {
    System.Runtime.InteropServices.NativeLibrary.SetDllImportResolver(typeof(Fmod).Assembly, (n, a, p) => n == D ? System.Runtime.InteropServices.NativeLibrary.Load(data + @"Plugins\x86_64\fmodstudio.dll") : IntPtr.Zero);
    FMOD_Studio_System_Create(out system, 0x20300); FMOD_Studio_System_GetCoreSystem(system, out var core); FMOD_System_SetOutput(core, 2); FMOD_Studio_System_Initialize(system, 8, 0, 0, IntPtr.Zero);
    foreach (string b in new[] { "Master.strings", "Master", "SFX" }) FMOD_Studio_System_LoadBankFile(system, Z(data + @"StreamingAssets\" + b + ".bank"), 0, out _);
  }
  public static (bool, bool) Event(string path) { bool ok = FMOD_Studio_System_GetEvent(system, Z(path), out var e) == 0; int d = 0; if (ok) FMOD_Studio_EventDescription_Is3D(e, out d); return (ok, d != 0); }
}
