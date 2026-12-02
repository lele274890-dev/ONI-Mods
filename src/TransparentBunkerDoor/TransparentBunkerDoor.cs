using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using Database;
using HarmonyLib;
using TUNING;
using UnityEngine;

namespace TransparentBunkerDoor
{
    public sealed class Mod : KMod.UserMod2
    {
        internal static Harmony Patcher { get; private set; }

        public override void OnLoad(Harmony harmony)
        {
            Patcher = harmony;
            base.OnLoad(harmony);
        }
    }

    public sealed class TransparentBunkerDoorConfig : BunkerDoorConfig
    {
        public new const string ID = "TransparentBunkerDoor";

        public override BuildingDef CreateBuildingDef()
        {
            BuildingDef def = base.CreateBuildingDef();
            def.PrefabID = ID;
            def.name = ID;
            def.InitDef();
            def.BlockTileIsTransparent = true;
            return def;
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            base.DoPostConfigureComplete(go);
            go.GetComponent<KPrefabID>().prefabSpawnFn += instance =>
                instance.GetComponent<KBatchedAnimController>().TintColour = new Color32(170, 226, 248, 112);
            go.AddOrGet<RegolithDigger>();
        }
    }

    public sealed class RegolithDigger : KMonoBehaviour, ISim1000ms
    {
        [MyCmpReq] private Door door = null;

        public void Sim1000ms(float dt)
        {
            if (door.IsOpen())
                return;

            int world = this.GetMyWorldId();
            foreach (int doorCell in door.building.PlacementCells)
            {
                if (!Grid.Solid[doorCell])
                    continue;

                DoorLight.EnsureClosedCellIsTransparent(doorCell);
                int cell = Grid.CellAbove(doorCell);
                // Work downward through each pile, keeping the supported layers in place as we dig.
                int top = Grid.InvalidCell;
                while (IsNaturalRegolith(cell, world))
                {
                    top = cell;
                    cell = Grid.CellAbove(cell);
                }

                if (top != Grid.InvalidCell)
                    SimMessages.Dig(top);
            }
        }

        private static bool IsNaturalRegolith(int cell, int world)
        {
            return Grid.IsValidCellInWorld(cell, world) && Grid.Element[cell].id == SimHashes.Regolith &&
                Grid.Solid[cell] && !Grid.Foundation[cell] &&
                Grid.Objects[cell, (int)ObjectLayer.FoundationTile] == null;
        }
    }

    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class RegisterBuilding
    {
        private static void Prefix()
        {
            DoorPatches.Apply(Mod.Patcher);

            bool chinese = Localization.GetLocale()?.Code?.StartsWith("zh", StringComparison.OrdinalIgnoreCase) == true;
            const string key = "STRINGS.BUILDINGS.PREFABS.TRANSPARENTBUNKERDOOR.";
            Strings.Add(key + "NAME", chinese ? "透明地堡门" : "Transparent Bunker Door");
            Strings.Add(key + "DESC", chinese ? "关闭时允许光线通过的地堡门。" : "A bunker door that transmits light while closed.");
            Strings.Add(key + "EFFECT", chinese ? "抵挡陨石，让下方的太阳能板继续接收阳光，并在关闭时自动挖掘正上方堆积的浮土。"
                : "Protects against meteors, lets sunlight reach solar panels below, and automatically digs regolith piled directly above it while closed.");

            BUILDINGS.PLANSUBCATEGORYSORTING[TransparentBunkerDoorConfig.ID] =
                BUILDINGS.PLANSUBCATEGORYSORTING[BunkerDoorConfig.ID];
        }

        private static void Postfix()
        {
            if (Assets.GetBuildingDef(TransparentBunkerDoorConfig.ID) == null)
                return;

            foreach (PlanScreen.PlanInfo category in BUILDINGS.PLANORDER)
            {
                var buildings = category.buildingAndSubcategoryData;
                int vanilla = buildings.FindIndex(item => item.Key == BunkerDoorConfig.ID);
                if (vanilla < 0)
                    continue;

                if (!buildings.Exists(item => item.Key == TransparentBunkerDoorConfig.ID))
                    ModUtil.AddBuildingToPlanScreen(category.category, TransparentBunkerDoorConfig.ID,
                        buildings[vanilla].Value, BunkerDoorConfig.ID);
                return;
            }
        }
    }

    [HarmonyPatch(typeof(Techs), nameof(Techs.PostProcess))]
    internal static class RegisterResearch
    {
        private static void Prefix(Techs __instance)
        {
            Tech tech = __instance.TryGetTechForTechItem(BunkerDoorConfig.ID);
            if (tech != null && !tech.unlockedItemIDs.Contains(TransparentBunkerDoorConfig.ID))
                tech.AddUnlockedItemIDs(TransparentBunkerDoorConfig.ID);
        }
    }

    internal static class DoorLight
    {
        private const byte Transparent = (byte)Sim.Cell.Properties.Transparent;

        internal static bool IsTransparentDoor(Door door)
        {
            return door.building != null && door.building.Def.PrefabID == TransparentBunkerDoorConfig.ID;
        }

        internal static void EnsureClosedCellIsTransparent(int cell)
        {
            if ((Grid.Properties[cell] & Transparent) == 0)
                SimMessages.SetCellProperties(cell, Transparent);
        }

        internal static void SetTransparency(Door door, IList<int> cells, bool transparent)
        {
            if (!IsTransparentDoor(door))
                return;

            // Change only the light flag. Door retains ownership of the simulation cells and all solid flags.
            foreach (int cell in cells ?? door.building.PlacementCells)
            {
                if (!Grid.IsValidCell(cell))
                    continue;

                if (transparent)
                    SimMessages.SetCellProperties(cell, Transparent);
                else
                    SimMessages.ClearCellProperties(cell, Transparent);
            }
        }
    }

    internal static class DoorPatches
    {
        private static bool applied;

        internal static void Apply(Harmony harmony)
        {
            if (applied)
                return;

            // Harmony can run Door's static constructor when applying a patch. The constructor
            // reads this animation from Assets, so wait until building registration.
            if (!Assets.TryGetAnim("anim_use_remote_kanim", out KAnimFile remoteAnimation))
            {
                Debug.LogWarning("[TransparentBunkerDoor] Door patches require the loaded remote-control animation.");
                return;
            }

            var doorType = typeof(Door);
            var cachedAnimations = (KAnimFile[])AccessTools.DeclaredField(doorType, "OVERRIDE_ANIMS")?.GetValue(null);
            if (cachedAnimations != null && cachedAnimations.Length > 0 && cachedAnimations[0] == null)
                cachedAnimations[0] = remoteAnimation;

            harmony.Patch(AccessTools.DeclaredMethod(doorType, "SetSimState"),
                postfix: new HarmonyMethod(typeof(DoorPatches), nameof(UpdateLight)),
                transpiler: new HarmonyMethod(typeof(DoorPatches), nameof(Transpiler)));
            harmony.Patch(AccessTools.DeclaredMethod(doorType, "OnCleanUp"),
                prefix: new HarmonyMethod(typeof(DoorPatches), nameof(ClearLight)));
            applied = true;
            Debug.Log("[TransparentBunkerDoor] Door patches applied after the remote-control animation loaded.");
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var element = AccessTools.Field(typeof(PrimaryElement), nameof(PrimaryElement.ElementID));
            var getClosedCellElement = AccessTools.DeclaredMethod(typeof(DoorPatches), nameof(GetClosedCellElement));
            foreach (CodeInstruction instruction in instructions)
            {
                yield return instruction;
                if (!instruction.LoadsField(element))
                    continue;

                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Call, getClosedCellElement);
            }
        }

        private static SimHashes GetClosedCellElement(SimHashes original, Door door)
        {
            // Glass transmits light through the occupied simulation cell. The door's primary material
            // and its steel construction refund are independent of the cell material.
            return DoorLight.IsTransparentDoor(door) ? SimHashes.Glass : original;
        }

        private static void UpdateLight(Door __instance, bool is_door_open, IList<int> cells)
        {
            DoorLight.SetTransparency(__instance, cells, !is_door_open);
        }
        private static void ClearLight(Door __instance)
        {
            DoorLight.SetTransparency(__instance, null, false);
        }
    }
}
