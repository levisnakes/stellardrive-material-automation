using System;
using System.Collections.Generic;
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

[assembly: MelonInfo(typeof(MaterialAutomation.Plugin), "Material Automation", "0.9.0", "levisnakes", "https://github.com/levisnakes/stellardrive-material-automation")]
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
            foreach (Kind kind in Kind.All)
                if (Industry.TryGetValue(kind.Asset, out string id)) ContentRegistry.Behaviour(id, () => new Processor(kind.Asset));
            ContentRegistry.Behaviour("ma_generator", () => new IndustrialGenerator());
            ContentRegistry.Behaviour("ma_silo", () => new StorageSilo());
            ContentRegistry.Behaviour("ma_splitter", () => new PrioritySplitter());
            ContentRegistry.Behaviour("ma_intake", () => new IndustrialIntake());
            ContentRegistry.Behaviour("ma_tank", () => new BigTank(BigTank.IndustrialSize, false));
            ContentRegistry.Behaviour("ma_advtank", () => new BigTank(BigTank.AdvancedSize, true));
            ContentRegistry.Behaviour("ma_fluidmonitor", () => new FluidMonitor());
            ContentRegistry.Behaviour("ma_valve", () => new FluidValve());
            ContentRegistry.Behaviour("ma_flowmeter", () => new FlowMeter());
            ContentRegistry.Behaviour("ma_dock", () => new FluidDock());
            ContentRegistry.Behaviour("ma_chemthruster", () => new FluidEngine(EngineType.Chemical));
            ContentRegistry.Behaviour("ma_hydthruster", () => new FluidEngine(EngineType.Hydrogen));
            ContentRegistry.Behaviour("ma_terminal", () => new ControlTerminal());
            Signs.Register();
            ContentPack pack = ContentRegistry.LoadEmbedded(typeof(Plugin).Assembly, "MaterialAutomation.pack.json");
            ModKit.Register(new AutomationMod(), ConfigFile.For(Guid));
            if (pack == null) Log.Error("The parts file did not load, so no parts were added.");
            else foreach (string problem in pack.Problems) Log.Warning(problem);
        }

        /// <summary>The machines of version 0.9 that follow recipes, and what the parts file calls them.</summary>
        private static readonly Dictionary<string, string> Industry = new Dictionary<string, string>
        {
            ["MAMechanicalPress"] = "ma_mechpress", ["MAWireMill"] = "ma_wiremill", ["MAAssembler"] = "ma_assembler", ["MAAlloyFoundry"] = "ma_foundry",
            ["MAIndustrialAssembler"] = "ma_indassembler", ["MAIndustrialSmelter"] = "ma_indsmelter", ["MAIndustrialKiln"] = "ma_indkiln",
            ["MAIndustrialDistiller"] = "ma_distiller", ["MAElectrolyzer"] = "ma_electrolyzer", ["MAIndustrialElectrolyzer"] = "ma_indelectrolyzer"
        };

        public override void OnUpdate()
        {
            HostGate.Update();
            TurretLink.Update();
            StatusLink.Update();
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
            Network.Clear();
            StatusLink.Clear();
            ControlTerminal.Clear();
            PanelWindow.Dismiss();
        }
    }

    internal static class PartSetup
    {
        public static bool IsOurs(string asset) => Parts.Contains(asset);
        public static bool IsOurs(ushort part) => Parts.Any(asset => ContentRegistry.PartByAsset(asset)?.id == part);

        /// <summary>The drill and saw come with the game's own Starting Parts, so they need no research.</summary>
        public static void UnlockStartingParts()
        {
            Unlock(ContentRegistry.PartByAsset(ShipDrill.PartAsset), 0);
            Unlock(ContentRegistry.PartByAsset(ShipSaw.PartAsset), 0);
            // The Fluid Dock is no use without docking doors, and the game itself only gives them to a few players.
            Unlock(SDModKit.Game.PartLookup.ById(DockingDoor), FluidDockResearch);
        }

        internal const ushort DockingDoor = 42, FluidDockResearch = 27125;

        private static void Unlock(PartSettings added, ushort by)
        {
            if (added == null) return;
            foreach (ResearchSettings research in Resources.FindObjectsOfTypeAll<ResearchSettings>())
            {
                if (research == null || research.id != by || research.unlockedParts == null || research.unlockedParts.Length == 0) continue;
                if (research.unlockedParts.Any(p => p != null && p.id == added.id)) continue;
                research.unlockedParts = research.unlockedParts.Concat(new[] { added }).ToArray();
                Plugin.Log.Msg(added.fullLabel + " added to " + research.techName + ".");
            }
        }

        private static readonly string[] Parts =
        {
            ShipDrill.PartAsset, ShipSaw.PartAsset, LaserTurret.PartAsset, "MAPipeJunction", "MAFeeder", "MASorter", "MAStockMonitor", "MATrashChute", "MAKiln", "MAFuelPress", "MASmelter", Burners.BlastAsset,
            "MAMechanicalPress", "MAWireMill", "MAAssembler", "MAAlloyFoundry", "MAIndustrialAssembler", "MAIndustrialSmelter", "MAIndustrialKiln", IndustrialGenerator.PartAsset, StorageSilo.PartAsset, PrioritySplitter.PartAsset,
            "MAIndustrialDistiller", IndustrialIntake.PartAsset, BigTank.Industrial, BigTank.Advanced, FluidMonitor.PartAsset, FluidValve.PartAsset, FlowMeter.PartAsset, "MAElectrolyzer", "MAIndustrialElectrolyzer",
            "MAIndustrialThruster", "MAHydrogenThruster", ControlTerminal.PartAsset, FluidDock.PartAsset
        };
        /// <summary>Parts whose window is the mod's own, because the kit only gives menus to parts that keep items.</summary>
        private static readonly HashSet<string> OwnWindow = new HashSet<string> { BigTank.Industrial, BigTank.Advanced, "MAIndustrialThruster", "MAHydrogenThruster", ControlTerminal.PartAsset };
        private static readonly uint[] Items = new[] { Fuel.Charcoal, Fuel.StarFuel, Recipe.Steel, Core.Laser, Core.Star }.Concat(Goods.New).ToArray();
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
                if (settings == null) continue;
                Dress(settings.part);
                if (OwnWindow.Contains(asset) && settings.part != null) PanelInteraction.Fit(ContentRegistry.PartDef(settings.id), settings.part);
            }
            foreach (uint id in Items) Dress(ContentItems.Get(id)?.itemObject);
        }

        /// <summary>What moves or lights up, by the start of its name.</summary>
        private static readonly (string Name, Type Type)[] Pieces =
        {
            ("ma_yaw_", typeof(TurretPiece)), ("ma_aim_", typeof(TurretPiece)), ("ma_spin_", typeof(Spinner)), ("ma_fire_", typeof(Fire)), ("ma_trash_dark", typeof(TrashPiece)), ("ma_ram_", typeof(Ram)),
            ("ma_arm_", typeof(Arm)), ("ma_cell_", typeof(Cell)), ("ma_lamp_", typeof(LampPiece)), ("ma_level_", typeof(LevelPiece)), ("ma_turn_", typeof(Wheel))
        };

        private static void Dress(GameObject model)
        {
            if (model == null) return;
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.name.StartsWith("ma_")) continue;
                Material material = filter.GetComponent<MeshRenderer>()?.sharedMaterial;
                if (_ink != null && material != null && material.HasProperty("_Albedo") && material.GetTexture("_Albedo") == null) material.SetTexture("_Albedo", _ink);
                foreach (var piece in Pieces)
                {
                    if (!filter.name.StartsWith(piece.Name)) continue;
                    if (filter.GetComponent(piece.Type) == null) filter.gameObject.AddComponent(piece.Type);
                    break;
                }
            }
        }
    }
}
