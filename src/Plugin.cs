using System;
using System.Linq;
using MelonLoader;
using Research.Interface.Values;
using SDModKit;
using SDModKit.Api;
using SDModKit.Content;
using SDModKit.Util;
using Ships.Interface.Settings;
using SDModKit.Configuration;
using UnityEngine;

[assembly: MelonInfo(typeof(MaterialAutomation.Plugin), "Material Automation", "0.1.0", "levisnakes", "https://github.com/levisnakes/stellardrive-material-automation")]
[assembly: MelonGame("CuriousOwlGames", "StellarDrive")]
[assembly: MelonAdditionalDependencies("SDModKit")]

namespace MaterialAutomation
{
    public sealed class Plugin : MelonMod
    {
        public const string Guid = "stellardrive.materialautomation";
        internal static MelonLogger.Instance Log;
        private float _nextSetupCheck;

        public override void OnInitializeMelon()
        {
            Log = LoggerInstance;
            ContentRegistry.Behaviour("ma_drill", () => new WoodDrill());
            ContentRegistry.Behaviour("ma_miner", () => new AutoMiner());
            ContentRegistry.Behaviour("ma_feeder", () => new Feeder());
            ContentRegistry.Behaviour("ma_sorter", () => new Sorter());
            ContentRegistry.Behaviour("ma_monitor", () => new StockMonitor());
            ContentPack pack = ContentRegistry.LoadEmbedded(typeof(Plugin).Assembly, "MaterialAutomation.pack.json");
            ModKit.Register(new AutomationMod(), ConfigFile.For(Guid));
            if (pack == null) Log.Error("The parts file did not load, so no parts were added.");
            else foreach (string problem in pack.Problems) Log.Warning(problem);
        }

        public override void OnUpdate()
        {
            HostGate.Update();
            // The game can rebuild its part list on a scene change, so this is checked again every few seconds.
            if (Time.unscaledTime < _nextSetupCheck) return;
            _nextSetupCheck = Time.unscaledTime + 3f;
            PartSetup.UnlockDrill();
            PartSetup.AddSpinners();
        }
    }

    public sealed class AutomationMod : SDMod
    {
        public override string Id => Plugin.Guid;
        public override string Name => "Material Automation";
        public override void OnWorldExit() => Machines.Clear();
    }

    internal static class PartSetup
    {
        private const string DrillAsset = "MAWoodDrill";

        /// <summary>The wood drill comes with the game's own Starting Parts, so it needs no research.</summary>
        public static void UnlockDrill()
        {
            PartSettings drill = ContentRegistry.PartByAsset(DrillAsset);
            if (drill == null) return;
            foreach (ResearchSettings research in Resources.FindObjectsOfTypeAll<ResearchSettings>())
            {
                if (research == null || research.id != 0 || research.unlockedParts == null || research.unlockedParts.Length == 0) continue;
                if (research.unlockedParts.Any(p => p != null && p.id == drill.id)) continue;
                research.unlockedParts = research.unlockedParts.Concat(new[] { drill }).ToArray();
                Plugin.Log.Msg("Wood Drill added to " + research.techName + ".");
            }
        }

        public static void AddSpinners()
        {
            foreach (string asset in new[] { DrillAsset, "MAAutoMiner" })
            {
                PartSettings settings = ContentRegistry.PartByAsset(asset);
                if (settings == null || settings.part == null) continue;
                foreach (MeshFilter filter in settings.part.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.name == "ma_auger" && filter.GetComponent<Spinner>() == null) filter.gameObject.AddComponent<Spinner>();
                }
            }
        }
    }
}
