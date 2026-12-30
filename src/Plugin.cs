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

[assembly: MelonInfo(typeof(MaterialAutomation.Plugin), "Material Automation", "0.8.0", "levisnakes", "https://github.com/levisnakes/stellardrive-material-automation")]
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
            ContentRegistry.Behaviour("ma_drill", () => new ShipDrill());
            ContentRegistry.Behaviour("ma_miner", () => new LaserTurret());
            ContentRegistry.Behaviour("ma_feeder", () => new Feeder());
            ContentRegistry.Behaviour("ma_sorter", () => new Sorter());
            ContentRegistry.Behaviour("ma_monitor", () => new StockMonitor());
            ContentRegistry.Behaviour("ma_saw", () => new ShipSaw());
            ContentRegistry.Behaviour("ma_trash", () => new TrashChute());
            ContentRegistry.Behaviour("ma_kiln", () => new Processor(Recipe.Kiln.Asset));
            ContentRegistry.Behaviour("ma_press", () => new Processor(Recipe.Press.Asset));
            ContentRegistry.Behaviour("ma_smelter", () => new Processor(Recipe.Smelter.Asset));
            ContentPack pack = ContentRegistry.LoadEmbedded(typeof(Plugin).Assembly, "MaterialAutomation.pack.json");
            ModKit.Register(new AutomationMod(), ConfigFile.For(Guid));
            if (pack == null) Log.Error("The parts file did not load, so no parts were added.");
            else foreach (string problem in pack.Problems) Log.Warning(problem);
        }

        public override void OnUpdate()
        {
            HostGate.Update();
            TurretLink.Update();
            // The game can rebuild its part list on a scene change, so this is checked again every few seconds.
            if (Time.unscaledTime < _nextSetupCheck) return;
            _nextSetupCheck = Time.unscaledTime + 3f;
            PartSetup.UnlockStartingParts();
            PartSetup.DressModels();
        }
    }

    public sealed class AutomationMod : SDMod
    {
        public override string Id => Plugin.Guid;
        public override string Name => "Material Automation";
        public override void OnWorldExit()
        {
            Machines.Clear();
            TurretLink.Clear();
            Reach.Clear();
            TrashLink.Clear();
            Burners.Clear();
        }
    }

    internal static class PartSetup
    {
        public static bool IsOurs(string asset) => Parts.Contains(asset);
        public static bool IsOurs(ushort part) => Parts.Any(asset => ContentRegistry.PartByAsset(asset)?.id == part);

        /// <summary>The drill and saw come with the game's own Starting Parts, so they need no research.</summary>
        public static void UnlockStartingParts()
        {
            Unlock(ShipDrill.PartAsset);
            Unlock(ShipSaw.PartAsset);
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

        private static readonly string[] Parts = { ShipDrill.PartAsset, ShipSaw.PartAsset, LaserTurret.PartAsset, "MAPipeJunction", "MAFeeder", "MASorter", "MAStockMonitor", "MATrashChute", "MAKiln", "MAFuelPress", "MASmelter", Burners.BlastAsset };
        private static readonly uint[] Items = { Fuel.Charcoal, Fuel.StarFuel, Recipe.Steel, Core.Laser, Core.Star };
        private static Texture2D _ink;

        /// <summary>Gives the mod's models the inked texture the game's own parts have, and makes the moving pieces spin.</summary>
        public static void DressModels()
        {
            if (_ink == null)
            {
                _ink = EmbeddedAssets.Texture(typeof(Plugin).Assembly, "MaterialAutomation.ma_ink.png");
                if (_ink != null) _ink.wrapMode = TextureWrapMode.Repeat;
            }
            foreach (string asset in Parts)
            {
                PartSettings settings = ContentRegistry.PartByAsset(asset);
                if (settings != null) Dress(settings.part);
            }
            foreach (uint id in Items) Dress(ContentItems.Get(id)?.itemObject);
        }

        private static void Dress(GameObject model)
        {
            if (model == null) return;
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.name.StartsWith("ma_")) continue;
                Material material = filter.GetComponent<MeshRenderer>()?.sharedMaterial;
                if (_ink != null && material != null && material.HasProperty("_Albedo") && material.GetTexture("_Albedo") == null) material.SetTexture("_Albedo", _ink);
                if ((filter.name.StartsWith("ma_yaw_") || filter.name.StartsWith("ma_aim_")) && filter.GetComponent<TurretPiece>() == null) filter.gameObject.AddComponent<TurretPiece>();
                if (filter.name.StartsWith("ma_spin_") && filter.GetComponent<Spinner>() == null) filter.gameObject.AddComponent<Spinner>();
                if (filter.name.StartsWith("ma_fire_") && filter.GetComponent<Fire>() == null) filter.gameObject.AddComponent<Fire>();
                if (filter.name == "ma_trash_dark" && filter.GetComponent<TrashPiece>() == null) filter.gameObject.AddComponent<TrashPiece>();
                if (filter.name.StartsWith("ma_ram_") && filter.GetComponent<Ram>() == null) filter.gameObject.AddComponent<Ram>();
            }
        }
    }
}
