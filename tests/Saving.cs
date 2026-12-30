// Runs the built mod's own saving code with the kit's own settings, outside the game: what is written has to come back the same.
using System; using System.IO; using System.Reflection;

static class Saving {
  const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
  public static void Run(Action<string, bool> Check, string dll, string game, string managed) {
    AppDomain.CurrentDomain.AssemblyResolve += (_, a) => { string n = new AssemblyName(a.Name).Name + ".dll"; foreach (string d in new[] { managed, game + @"Mods\", game + @"MelonLoader\net35\" }) if (File.Exists(d + n)) return Assembly.LoadFrom(d + n); return null; };
    var mod = Assembly.LoadFrom(dll); var kit = Assembly.LoadFrom(game + @"Mods\SDModKit.dll"); Type T(string n) => mod.GetType("MaterialAutomation." + n, true); var configType = kit.GetType("SDModKit.Content.PartConfig", true); var json = configType.GetProperty("Raw").PropertyType;
    object Config(string text) => configType.GetConstructors(Any)[0].Invoke(new[] { text == null ? null : json.GetMethod("Parse", new[] { typeof(string) }).Invoke(null, new object[] { text }) }); string Text(object c) => configType.GetProperty("Raw").GetValue(c).ToString();
    float F(object c, string k) => (float)configType.GetMethod("GetFloat").Invoke(c, new object[] { k, -1f }); int I(object c, string k) => (int)configType.GetMethod("GetInt").Invoke(c, new object[] { k, -1 });
    var rng = new Random(3); bool tanks = true, fire = true; var save = T("Tanks").GetMethod("Save", Any); var saveFire = T("GeneratorSaving").GetMethod("Save", Any);
    for (int run = 0; run < 2000; run++) {
      object memory = Activator.CreateInstance(T("Memory"), true), config = Config(null); float[] held = { (float)rng.NextDouble() * 16, rng.Next(3) == 0 ? 0f : (float)rng.NextDouble() * 8 }; T("Memory").GetField("Tanks", Any).SetValue(memory, held); save.Invoke(null, new[] { config, memory });
      object back = Config(Text(config)); for (int i = 0; i < 2; i++) tanks &= held[i] > 0 ? F(back, "tank" + i) == held[i] : F(back, "tank" + i) <= 0;
      held[0] = 0; save.Invoke(null, new[] { config, memory }); tanks &= F(Config(Text(config)), "tank0") == 0;
      object burning = Activator.CreateInstance(T("GeneratorState")); float heat = (float)rng.NextDouble() * 300000; uint fuel = new uint[] { 110, 27110, 27111, 9400 }[rng.Next(4)]; T("GeneratorState").GetField("Heat").SetValue(burning, heat); T("GeneratorState").GetField("Alight").SetValue(burning, fuel); saveFire.Invoke(null, new[] { burning, config }); back = Config(Text(config)); fire &= F(back, "heat") == heat && I(back, "alight") == (int)fuel; }
    Check("fluid inside machines is saved and loaded exactly, also when it has run out", tanks); Check("fuel that is alight is saved and loaded exactly", fire);
    object none = Activator.CreateInstance(T("Memory"), true), empty = Config(null); save.Invoke(null, new[] { empty, none }); Check("a machine without fluids writes nothing", Text(empty).Replace(" ", "") == "{}");
  }
}
