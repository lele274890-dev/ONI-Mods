using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace ObsidianHeatproofPipes
{
    public sealed class Mod : KMod.UserMod2
    {
    }

    internal static class PipeMaterial
    {
        internal static bool IsProtected(PrimaryElement material)
        {
            if (material == null || material.ElementID != SimHashes.Obsidian ||
                !material.TryGetComponent(out BuildingComplete building))
                return false;

            switch (building.Def.PrefabID)
            {
                case LiquidConduitConfig.ID:
                case GasConduitConfig.ID:
                case InsulatedLiquidConduitConfig.ID:
                case InsulatedGasConduitConfig.ID:
                case LiquidConduitRadiantConfig.ID:
                case GasConduitRadiantConfig.ID:
                    return true;
                default:
                    return false;
            }
        }
    }

    [HarmonyPatch]
    internal static class RadiantPipeMaterials
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.DeclaredMethod(typeof(LiquidConduitRadiantConfig), nameof(LiquidConduitRadiantConfig.CreateBuildingDef));
            yield return AccessTools.DeclaredMethod(typeof(GasConduitRadiantConfig), nameof(GasConduitRadiantConfig.CreateBuildingDef));
        }

        private static void Postfix(BuildingDef __result)
        {
            string primaryMaterial = __result.MaterialCategory[0];
            const string obsidian = nameof(SimHashes.Obsidian);
            foreach (string category in primaryMaterial.Split('&'))
            {
                if (string.Equals(category, obsidian, StringComparison.OrdinalIgnoreCase))
                    return;
            }

            // Building definitions can share the game's static material arrays.
            string[] categories = (string[])__result.MaterialCategory.Clone();
            categories[0] = primaryMaterial + "&" + obsidian;
            __result.MaterialCategory = categories;
        }
    }

    [HarmonyPatch(typeof(StructureTemperatureComponents), nameof(StructureTemperatureComponents.DoMelt))]
    internal static class ProtectPipeBody
    {
        private static bool Prefix(PrimaryElement primary_element)
        {
            return !PipeMaterial.IsProtected(primary_element);
        }
    }

    [HarmonyPatch(typeof(Conduit), "OnConduitBoiling")]
    internal static class ProtectPipeFromBoiling
    {
        private static bool Prefix(Conduit __instance)
        {
            if (!PipeMaterial.IsProtected(__instance.GetComponent<PrimaryElement>()))
                return true;

            // Let the contents vent as usual when they can no longer be carried by the pipe.
            __instance.GetFlowManager().EmptyConduit(__instance.Cell);
            return false;
        }
    }

    [HarmonyPatch(typeof(ConduitDamageFeedback), "OnConduitBoiling")]
    internal static class SuppressBoilingDamageStatus
    {
        private static bool Prefix(ConduitDamageFeedback __instance)
        {
            return !PipeMaterial.IsProtected(__instance.GetComponent<PrimaryElement>());
        }
    }
}
