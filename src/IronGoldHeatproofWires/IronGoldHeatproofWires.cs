using System;
using Database;
using HarmonyLib;
using TUNING;

namespace IronGoldHeatproofWires
{
    public sealed class Mod : KMod.UserMod2
    {
    }

    internal static class WireSet
    {
        internal const string IdPrefix = "IronGoldHeatproof";

        internal static readonly string[] Originals =
        {
            WireConfig.ID, WireBridgeConfig.ID,
            WireRefinedConfig.ID, WireRefinedBridgeConfig.ID,
            WireRubberConfig.ID, WireRubberBridgeConfig.ID,
            WireHighWattageConfig.ID, WireBridgeHighWattageConfig.ID,
            WireRefinedHighWattageConfig.ID, WireRefinedBridgeHighWattageConfig.ID,
            LogicWireConfig.ID, LogicWireBridgeConfig.ID,
            LogicRibbonConfig.ID, LogicRibbonBridgeConfig.ID
        };

        internal static bool IsHeatproof(BuildingDef def) =>
            def != null && def.PrefabID.StartsWith(IdPrefix, StringComparison.Ordinal);

        internal static bool IsChinese =>
            Localization.GetLocale()?.Code?.StartsWith("zh", StringComparison.OrdinalIgnoreCase) == true;

        internal static BuildingDef Configure(BuildingDef def)
        {
            def.PrefabID = IdPrefix + def.PrefabID;
            def.name = def.PrefabID;
            // Def.InitDef rebuilds the building tag from the new PrefabID.
            def.InitDef();

            // Keep the vanilla Mass and MaterialCategory so the heatproof version uses
            // exactly the same recipe as the original building.
            var overlay = def.ViewMode == OverlayModes.Logic.ID
                ? OverlayModes.Logic.HighlightItemIDs
                : OverlayScreen.WireIDs;
            GeneratedBuildings.RegisterWithOverlay(overlay, def.PrefabID);
            return def;
        }
    }

    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class RegisterWireSet
    {
        private static void Prefix()
        {
            bool chinese = WireSet.IsChinese;
            foreach (string original in WireSet.Originals)
            {
                string id = WireSet.IdPrefix + original;
                string key = "STRINGS.BUILDINGS.PREFABS." + id.ToUpperInvariant() + ".";
                string source = "STRINGS.BUILDINGS.PREFABS." + original.ToUpperInvariant() + ".";
                string name = Strings.Get(source + "NAME");
                name = STRINGS.UI.StripLinkFormatting(name);
                Strings.Add(key + "NAME", (chinese ? "耐高温" : "Heatproof ") + name);
                Strings.Add(key + "DESC", Strings.Get(source + "DESC").ToString());
                Strings.Add(key + "EFFECT", Strings.Get(source + "EFFECT").ToString() + "\n" +
                    (chinese ? "成品不会因高温熔化。" : "The completed building does not melt at high temperatures."));
                BUILDINGS.PLANSUBCATEGORYSORTING[id] = BUILDINGS.PLANSUBCATEGORYSORTING[original];
            }
        }

        private static void Postfix()
        {
            foreach (string original in WireSet.Originals)
            {
                string id = WireSet.IdPrefix + original;
                if (Assets.GetBuildingDef(id) == null)
                    continue;

                foreach (PlanScreen.PlanInfo category in BUILDINGS.PLANORDER)
                {
                    var buildings = category.buildingAndSubcategoryData;
                    int sourceIndex = buildings.FindIndex(item => item.Key == original);
                    if (sourceIndex < 0)
                        continue;

                    if (!buildings.Exists(item => item.Key == id))
                        ModUtil.AddBuildingToPlanScreen(category.category, id, buildings[sourceIndex].Value, original);
                    break;
                }
            }
        }
    }

    [HarmonyPatch(typeof(Techs), nameof(Techs.PostProcess))]
    internal static class RegisterResearch
    {
        private static void Prefix(Techs __instance)
        {
            foreach (string original in WireSet.Originals)
            {
                string id = WireSet.IdPrefix + original;
                Tech tech = __instance.TryGetTechForTechItem(original);
                if (tech != null && !tech.unlockedItemIDs.Contains(id))
                    tech.AddUnlockedItemIDs(id);
            }
        }
    }

    public sealed class HeatproofWireConfig : WireConfig
    {
        public override BuildingDef CreateBuildingDef() => WireSet.Configure(base.CreateBuildingDef());
    }

    public sealed class HeatproofWireBridgeConfig : WireBridgeConfig
    {
        public override BuildingDef CreateBuildingDef() => WireSet.Configure(base.CreateBuildingDef());
    }

    public sealed class HeatproofConductiveWireConfig : WireRefinedConfig
    {
        public override BuildingDef CreateBuildingDef() => WireSet.Configure(base.CreateBuildingDef());
    }

    public sealed class HeatproofConductiveWireBridgeConfig : WireRefinedBridgeConfig
    {
        public override BuildingDef CreateBuildingDef() => WireSet.Configure(base.CreateBuildingDef());
    }

    public sealed class HeatproofInsulatedWireConfig : WireRubberConfig
    {
        public override BuildingDef CreateBuildingDef() => WireSet.Configure(base.CreateBuildingDef());
    }

    public sealed class HeatproofInsulatedWireBridgeConfig : WireRubberBridgeConfig
    {
        public override BuildingDef CreateBuildingDef() => WireSet.Configure(base.CreateBuildingDef());
    }

    public sealed class HeatproofHeaviWattWireConfig : WireHighWattageConfig
    {
        public override BuildingDef CreateBuildingDef() => WireSet.Configure(base.CreateBuildingDef());
    }

    public sealed class HeatproofHeaviWattJointPlateConfig : WireBridgeHighWattageConfig
    {
        public override BuildingDef CreateBuildingDef() => WireSet.Configure(base.CreateBuildingDef());
    }

    public sealed class HeatproofHeaviWattConductiveWireConfig : WireRefinedHighWattageConfig
    {
        public override BuildingDef CreateBuildingDef() => WireSet.Configure(base.CreateBuildingDef());
    }

    public sealed class HeatproofHeaviWattConductiveJointPlateConfig : WireRefinedBridgeHighWattageConfig
    {
        public override BuildingDef CreateBuildingDef() => WireSet.Configure(base.CreateBuildingDef());
    }

    public sealed class HeatproofLogicWireConfig : LogicWireConfig
    {
        public override BuildingDef CreateBuildingDef() => WireSet.Configure(base.CreateBuildingDef());
    }

    public sealed class HeatproofLogicWireBridgeConfig : LogicWireBridgeConfig
    {
        public override BuildingDef CreateBuildingDef() => WireSet.Configure(base.CreateBuildingDef());
    }

    public sealed class HeatproofLogicRibbonConfig : LogicRibbonConfig
    {
        public override BuildingDef CreateBuildingDef() => WireSet.Configure(base.CreateBuildingDef());
    }

    public sealed class HeatproofLogicRibbonBridgeConfig : LogicRibbonBridgeConfig
    {
        public override BuildingDef CreateBuildingDef() => WireSet.Configure(base.CreateBuildingDef());
    }
}
