using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using ElementData;
using HarmonyLib;

namespace IronGoldHeatproofWires
{
    [HarmonyPatch(typeof(StructureTemperatureComponents), nameof(StructureTemperatureComponents.DoMelt))]
    internal static class ProtectCompletedWires
    {
        private static bool Prefix(PrimaryElement primary_element)
        {
            return !primary_element.TryGetComponent(out BuildingComplete building) || !WireSet.IsHeatproof(building.Def);
        }
    }

    // The two joint plates place a solid element in the simulation grid. Keep their
    // construction and refund materials separate from this heatproof grid element.
    internal static class JointPlateElement
    {
        private const string ElementName = "IronGoldHeatproofJointPlate";
        private const string NameKey = "STRINGS.ELEMENTS.IRONGOLDHEATPROOFJOINTPLATE.NAME";
        internal static readonly SimHashes Id = (SimHashes)Hash.SDBMLower(ElementName);
        private static readonly MethodInfo CloneObject = AccessTools.DeclaredMethod(typeof(object), "MemberwiseClone");

        [HarmonyPatch(typeof(ElementLoader), nameof(ElementLoader.Load))]
        private static class RegisterSubstance
        {
            private static void Prefix(Dictionary<string, SubstanceTable> substanceTablesByDlc)
            {
                SubstanceTable table = substanceTablesByDlc[""];
                if (table.GetSubstance(Id) != null)
                    return;

                var substance = (Substance)CloneObject.Invoke(table.GetSubstance(SimHashes.Iron), null);
                substance.elementID = Id;
                table.GetList().Add(substance);
            }
        }

        [HarmonyPatch(typeof(ElementLoader), nameof(ElementLoader.CollectElementsFromYAML))]
        private static class RegisterElement
        {
            private static void Postfix(List<ElementEntry> __result)
            {
                if (__result.Exists(entry => entry.elementId == ElementName))
                    return;

                Strings.Add(NameKey, WireSet.IsChinese ? "耐高温接线板材料" : "Heatproof Joint Plate Material");
                var element = (ElementEntry)CloneObject.Invoke(
                    __result.Find(entry => entry.elementId == nameof(SimHashes.Iron)), null);
                element.elementId = ElementName;
                element.localizationID = NameKey;
                element.highTemp = Sim.MaxTemperature + 1000f;
                element.highTempTransitionTarget = ElementName;
                element.materialCategory = null;
                element.tags = new[] { "HideFromSpawnTool" };
                element.isDisabled = true;
                __result.Add(element);
            }
        }

        [HarmonyPatch]
        private static class UseForJointPlateCells
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                // The vanilla spawn callback is a closure over the per-cell mass and sim callback.
                Type occupier = typeof(SimCellOccupier);
                yield return occupier.GetNestedTypes(BindingFlags.NonPublic)
                    .SelectMany(AccessTools.GetDeclaredMethods)
                    .Single(method => method.Name.StartsWith("<OnSpawn>b__", StringComparison.Ordinal));
                yield return AccessTools.DeclaredMethod(occupier, nameof(SimCellOccupier.DestroySelf));
            }

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                FieldInfo element = AccessTools.Field(typeof(PrimaryElement), nameof(PrimaryElement.ElementID));
                MethodInfo getter = AccessTools.DeclaredMethod(typeof(UseForJointPlateCells), nameof(GetElement));
                foreach (CodeInstruction instruction in instructions)
                {
                    if (instruction.LoadsField(element))
                    {
                        instruction.opcode = OpCodes.Call;
                        instruction.operand = getter;
                    }
                    yield return instruction;
                }
            }

            private static SimHashes GetElement(PrimaryElement primary)
            {
                if (primary.TryGetComponent(out BuildingComplete building) && building.Def.IsFoundation &&
                    WireSet.IsHeatproof(building.Def))
                    return Id;

                return primary.ElementID;
            }
        }
    }
}
