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

[assembly: MelonInfo(typeof(MaterialAutomation.Plugin), "Material Automation", "0.2.0", "levisnakes", "https://github.com/levisnakes/stellardrive-material-automation")]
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
            ContentRegistry.Behaviour("ma_saw", () => new ShipSaw());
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
            PartSetup.UnlockStartingParts();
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

        /// <summary>The wood drill and saw come with the game's own Starting Parts, so they need no research.</summary>
        public static void UnlockStartingParts()
        {
            Unlock(DrillAsset);
            Unlock(ShipSaw.Asset);
        }

        private static void Unlock(string asset)
        {
            PartSettings added = ContentRegistry.PartByAsset(asset);
            if (added == null) return;
            foreach (ResearchSettings research in Resources.FindObjectsOfTypeAll<ResearchSettings>())
            {
                if (research == null || research.id != 0 || research.unlockedParts == null || research.unlockedParts.Length == 0) continue;
                if (research.unlockedParts.Any(p => p != null && p.id == added.id)) continue;
                research.unlockedParts = research.unlockedParts.Concat(new[] { added }).ToArray();
                Plugin.Log.Msg(added.fullLabel + " added to " + research.techName + ".");
            }
        }

        public static void AddSpinners()
        {
            foreach (string asset in new[] { DrillAsset, "MAAutoMiner", ShipSaw.Asset })
            {
                PartSettings settings = ContentRegistry.PartByAsset(asset);
                if (settings == null || settings.part == null) continue;
                foreach (MeshFilter filter in settings.part.GetComponentsInChildren<MeshFilter>(true))
                {
                    if ((filter.name == "ma_auger" || filter.name == "ma_sawblade") && filter.GetComponent<Spinner>() == null) filter.gameObject.AddComponent<Spinner>();
                }
            }
        }
    }
}
