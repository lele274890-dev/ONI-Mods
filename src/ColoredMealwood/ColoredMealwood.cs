using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using HarmonyLib;
using Klei.AI;
using Newtonsoft.Json;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;
using TUNING;
using UnityEngine;

namespace ColoredMealwood
{
    public sealed class Mod : KMod.UserMod2
    {
        private const string DefaultCrop = "BasicPlantFood";
        private const string PlantAnimId = "coloredmealwood_fruits_kanim";
        private static readonly HashedString VanillaFruit = "swap_crop01";
        private static readonly Dictionary<string, KAnimHashedString> CropFruits = new(StringComparer.Ordinal)
        {
            { "FishMeat", "swap_crop_fish" },
            { "Meat", "swap_crop_meat" },
            { "PrickleFruit", "swap_crop_berry" },
            { "Mushroom", "swap_crop_mushroom" },
            { "Lettuce", "swap_crop_lettuce" },
            { "RawEgg", "swap_crop_raw_egg" },
            { "ShellfishMeat", "swap_crop_shellfish" },
            { "ColdWheatSeed", "swap_crop_sleet_wheat" },
            { "BeanPlantSeed", "swap_crop_nosh_bean" },
            { "SpiceNut", "swap_crop_peppernut" },
        };
        private static readonly Regex ValidId = new Regex(@"\A[a-z][a-z0-9_]{0,31}\z");
        private static readonly Regex ValidColor = new Regex(@"\A#[0-9a-fA-F]{6}\z");
        private static readonly Dictionary<Tag, Color32> Tints = new Dictionary<Tag, Color32>();
        private static readonly Dictionary<Tag, (Variant Variety, string Food)> PlantVarieties =
            new Dictionary<Tag, (Variant Variety, string Food)>();
        private static string configPath;

        internal static IEnumerable<(string Id, string Name, string Food, float DefaultMultiplier)> ProductionVarieties
        {
            get
            {
                foreach (var entry in PlantVarieties.Values)
                    yield return (entry.Variety.id, entry.Variety.name, entry.Food, entry.Variety.productionMultiplier);
            }
        }

        public override void OnLoad(Harmony harmony)
        {
            configPath = Path.Combine(path, "Variants.json");
            PUtil.InitLibrary();
            new POptions().RegisterOptions(this, typeof(ProductionOptions));
            base.OnLoad(harmony);
        }

        [HarmonyPatch(typeof(EntityConfigManager), nameof(EntityConfigManager.LoadGeneratedEntities))]
        private static class RegisterVariants
        {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix()
            {
                Tints.Clear();
                PlantVarieties.Clear();
                ProductionOptions.LoadSaved();
                var config = ReadConfig();
                if (config == null)
                    return;

                var registeredIds = new HashSet<string>(StringComparer.Ordinal);
                var registered = 0;
                foreach (var variant in config.variants)
                {
                    if (!Validate(variant, registeredIds, out var tint))
                        continue;

                    var food = ResolveFood(variant);
                    var plantName = STRINGS.CREATURES.SPECIES.BASICSINGLEHARVESTPLANT.NAME
                        + "（" + variant.name + "）";
                    var seedName = STRINGS.CREATURES.SPECIES.SEEDS.BASICSINGLEHARVESTPLANT.NAME
                        + "（" + variant.name + "）";
                    var foodName = food.GetProperName();
                    CreateVariant(variant, food.PrefabID().Name, tint, plantName, seedName, foodName);
                    registered++;
                }

                Debug.Log("[ColoredMealwood] Registered " + registered + " colored varieties.");
            }
        }

        [HarmonyPatch]
        private static class UpdateProduction
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(Crop), nameof(Crop.SpawnAndGetConfiguredFruit));
                yield return AccessTools.Method(typeof(Crop), nameof(Crop.InformationDescriptors));
            }

            private static void Prefix(Crop __instance, Crop.CropVal ___cropVal)
            {
                if (!__instance || !PlantVarieties.TryGetValue(__instance.gameObject.PrefabID(), out var entry)
                    || ___cropVal?.products == null || ___cropVal.products.Count != 1)
                    return;

                var product = ___cropVal.products[0];
                var quantity = entry.Variety.GetYield();
                if (product.quantity != quantity)
                    ___cropVal.products[0] = new Crop.CropVal.ProductInfo(product.cropId, quantity);
            }
        }

        [HarmonyPatch(typeof(Crop), nameof(Crop.InformationDescriptors))]
        private static class ShowProduction
        {
            private static void Postfix(Crop __instance, GameObject go, Crop.CropVal ___cropVal,
                List<Descriptor> __result)
            {
                if (__result.Count != 1 || !PlantVarieties.ContainsKey(__instance.gameObject.PrefabID())
                    || ___cropVal?.products == null || ___cropVal.products.Count != 1)
                    return;

                // Klei's food descriptor uses calories per unit. Colored crops can drop several units.
                var product = ___cropVal.products[0];
                var food = Assets.GetPrefab(product.cropId);
                if (food == null || !food.TryGetComponent<Edible>(out var edible))
                    return;

                var baseCalories = edible.FoodInfo.CaloriesPerUnit * product.quantity;
                var yieldFactor = go.GetComponent<Modifiers>().GetPreModifiedAttributeValue(
                    Db.Get().PlantAttributes.YieldFactor);
                var baseAmount = GameUtil.GetFormattedCalories(baseCalories);
                var actualAmount = GameUtil.GetFormattedCalories(baseCalories * yieldFactor);
                __result[0] = new Descriptor(
                    string.Format(STRINGS.UI.UISIDESCREENS.PLANTERSIDESCREEN.YIELD, food.GetProperName(), actualAmount),
                    string.Format(STRINGS.UI.UISIDESCREENS.PLANTERSIDESCREEN.TOOLTIPS.YIELD, "", baseAmount, actualAmount),
                    Descriptor.DescriptorType.Effect);
            }
        }

        [HarmonyPatch(typeof(Def), nameof(Def.GetUISprite), typeof(object), typeof(string), typeof(bool))]
        private static class TintIcons
        {
            private static void Postfix(object item, ref Tuple<Sprite, Color> __result)
            {
                if (item is GameObject entity && entity.TryGetComponent<KPrefabID>(out var prefab)
                    && Tints.TryGetValue(prefab.PrefabTag, out var tint) && __result?.first != null)
                {
                    __result = new Tuple<Sprite, Color>(__result.first, tint);
                }
            }
        }

        private static Settings ReadConfig()
        {
            try
            {
                var settings = JsonConvert.DeserializeObject<Settings>(File.ReadAllText(configPath));
                if (settings?.variants == null)
                    throw new JsonSerializationException("Expected a variants array.");
                return settings;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                || exception is JsonException)
            {
                Debug.LogWarning("[ColoredMealwood] Could not read " + configPath + ": " + exception.Message);
                return null;
            }
        }

        private static bool Validate(Variant variant, HashSet<string> registeredIds, out Color32 tint)
        {
            tint = default;
            if (variant?.id == null || !ValidId.IsMatch(variant.id) || !registeredIds.Add(variant.id))
            {
                Debug.LogWarning("[ColoredMealwood] Skipping missing, invalid or duplicate id: " + variant?.id);
                return false;
            }

            if (string.IsNullOrWhiteSpace(variant.name))
                variant.name = variant.id;

            if (variant.color == null || !ValidColor.IsMatch(variant.color))
            {
                Debug.LogWarning("[ColoredMealwood] Invalid color for '" + variant.id + "'. Using white.");
                variant.color = "#FFFFFF";
            }
            var rgb = uint.Parse(variant.color.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            tint = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

            if (float.IsNaN(variant.quantity) || float.IsInfinity(variant.quantity) || variant.quantity <= 0)
            {
                Debug.LogWarning("[ColoredMealwood] Invalid quantity for '" + variant.id + "'. Using 1.");
                variant.quantity = 1;
            }
            return true;
        }

        private static GameObject ResolveFood(Variant variant)
        {
            var food = string.IsNullOrWhiteSpace(variant.crop) ? null : Assets.TryGetPrefab(variant.crop);
            if (food != null && food.TryGetComponent<Pickupable>(out _)
                && (food.TryGetComponent<Edible>(out _) || food.GetComponent<KPrefabID>().HasTag(GameTags.CookingIngredient)))
                return food;

            Debug.LogWarning("[ColoredMealwood] Unknown food '" + variant.crop + "' for '" + variant.id
                + "'. Using meal lice.");
            return Assets.GetPrefab(DefaultCrop);
        }

        private static void CreateVariant(
            Variant variant, string cropId, Color32 tint, string plantName, string seedName, string foodName)
        {
            var plantId = "ColoredMealwood_Plant_" + variant.id;
            var description = "收获物：" + foodName;
            var anim = Assets.TryGetAnim(PlantAnimId, out var fruitAnim) && fruitAnim != null
                ? fruitAnim
                : Assets.GetAnim("meallice_kanim");
            var plant = EntityTemplates.CreatePlacedEntity(
                plantId, plantName, description, 1f, anim, "idle_empty",
                Grid.SceneLayer.BuildingBack, 1, 2, DECOR.PENALTY.TIER1);
            plant.AddOrGet<InfoDescription>().subtitle =
                STRINGS.CREATURES.SPECIES.BASICSINGLEHARVESTPLANT.SUBTITLE;

            var originalHarvest = BasicSingleHarvestPlantConfig.HARVEST;
            var harvest = new Crop.CropVal(
                new List<Crop.CropVal.ProductInfo> { new Crop.CropVal.ProductInfo(cropId, variant.GetYield()) },
                variant.GetGrowTime(originalHarvest.cropDuration), originalHarvest.renewable);
            EntityTemplates.ExtendEntityToBasicPlant(plant, harvest,
                safe_elements: new[] { SimHashes.Oxygen, SimHashes.ContaminatedOxygen, SimHashes.CarbonDioxide },
                can_tinker: false, max_radiation: 4600f,
                baseTraitId: plantId + "_Original", baseTraitName: plantName);
            plant.AddOrGet<StandardCropPlant>();
            plant.AddOrGet<LoopingSounds>();
            plant.AddOrGet<DirectlyEdiblePlant_Growth>();
            plant.AddOrGet<PlantFiberProducer>().amount = BasicSingleHarvestPlantConfig.PLANT_FIBER_PRODUCED_PER_CYCLE;
            EntityTemplates.ExtendPlantToFertilizable(plant, new[]
            {
                new PlantElementAbsorber.ConsumeInfo
                {
                    tag = GameTags.Dirt,
                    massConsumptionRate = BasicSingleHarvestPlantConfig.DIRT_RATE
                }
            });

            var seedId = "ColoredMealwood_Seed_" + variant.id;
            var seed = EntityTemplates.CreateAndRegisterSeedForPlant(
                plant, dlcRestrictions: null, SeedProducer.ProductionType.Harvest,
                seedId, seedName, description, Assets.GetAnim("seed_meallice_kanim"),
                additionalTags: new List<Tag> { GameTags.CropSeed }, sortOrder: 1,
                domesticatedDescription: STRINGS.CREATURES.SPECIES.BASICSINGLEHARVESTPLANT.DOMESTICATEDDESC,
                width: 0.3f, height: 0.3f);
            var preview = EntityTemplates.CreateAndRegisterPreviewForPlant(
                seed, "ColoredMealwood_Preview_" + variant.id, anim, "place", 1, 2);

            SetTint(seed, tint);
            RegisterIconTint(plant, tint);
            RegisterIconTint(preview, tint);
            ApplyFruitAppearance(plant, anim, cropId);
            var identity = plant.GetComponent<KPrefabID>();
            PlantVarieties.Add(identity.PrefabTag, (variant, Util.StripTextFormatting(foodName)));
            Assets.AddPrefab(identity);
            RegisterSeedRecipe(seedId, description);
        }

        private static void SetTint(GameObject prefab, Color32 tint)
        {
            var identity = prefab.GetComponent<KPrefabID>();
            Tints[identity.PrefabTag] = tint;
            identity.prefabSpawnFn += instance => instance.GetComponent<KBatchedAnimController>().TintColour = tint;
        }

        private static void RegisterIconTint(GameObject prefab, Color32 tint)
        {
            Tints[prefab.GetComponent<KPrefabID>().PrefabTag] = tint;
        }

        private static void ApplyFruitAppearance(GameObject prefab, KAnimFile anim, string cropId)
        {
            if (!CropFruits.TryGetValue(cropId, out var fruit))
                return;

            var symbol = anim.GetData()?.build?.GetSymbol(fruit);
            if (symbol == null)
            {
                Debug.LogWarning("[ColoredMealwood] Missing fruit art for '" + cropId + "'. Using mealwood fruit art.");
                return;
            }

            SymbolOverrideControllerUtil.AddToPrefab(prefab);
            var identity = prefab.GetComponent<KPrefabID>();
            identity.prefabSpawnFn += instance => instance.GetComponent<SymbolOverrideController>()
                .AddSymbolOverride(VanillaFruit, symbol);
        }

        private static void RegisterSeedRecipe(string seedId, string description)
        {
            var ingredients = new[] { new ComplexRecipe.RecipeElement(BasicSingleHarvestPlantConfig.SEED_ID, 1) };
            var results = new[] { new ComplexRecipe.RecipeElement(seedId, 1) };
            var id = ComplexRecipeManager.MakeRecipeID(MicrobeMusherConfig.ID, ingredients, results);
            _ = new ComplexRecipe(id, ingredients, results)
            {
                time = 10,
                description = description,
                nameDisplay = ComplexRecipe.RecipeNameDisplay.Result,
                fabricators = new List<Tag> { MicrobeMusherConfig.ID },
                sortOrder = 20
            };
        }

        private sealed class Settings
        {
            public List<Variant> variants = null;
        }

        private sealed class Variant
        {
            public string id = null;
            public string name = null;
            public string color = null;
            public string crop = null;
            public float quantity = 1;
            public float growthMultiplier = 1;
            public float productionMultiplier = 1;

            public float GetGrowTime(float baseDuration)
            {
                var duration = baseDuration / growthMultiplier;
                return float.IsFinite(duration) && duration > 0f ? duration : baseDuration;
            }

            public float GetYield()
            {
                return ProductionOptions.GetYield(id, quantity, productionMultiplier);
            }
        }
    }
}
