using System.Collections.Generic;
using Newtonsoft.Json;
using PeterHan.PLib.Options;

namespace ColoredMealwood
{
    [ConfigFile("Production.json", true, true)]
    public sealed class ProductionOptions : IOptions
    {
        private static ProductionOptions active = new ProductionOptions();

        [JsonProperty("multipliers")]
        public Dictionary<string, float> Multipliers { get; set; } = new Dictionary<string, float>();

        internal static void LoadSaved()
        {
            active = POptions.ReadSettings<ProductionOptions>() ?? new ProductionOptions();
        }

        internal static float GetYield(string id, float baseQuantity, float defaultMultiplier)
        {
            var quantity = baseQuantity * active.GetMultiplier(id, defaultMultiplier);
            return IsPositiveFinite(quantity) ? quantity : baseQuantity;
        }

        private float GetMultiplier(string id, float defaultMultiplier)
        {
            if (Multipliers != null && Multipliers.TryGetValue(id, out var value) && IsPositiveFinite(value))
                return value;
            return IsPositiveFinite(defaultMultiplier) ? defaultMultiplier : 1f;
        }

        private static bool IsPositiveFinite(float value)
        {
            return value > 0f && !float.IsPositiveInfinity(value);
        }

        public IEnumerable<IOptionsEntry> CreateOptions()
        {
            foreach (var seed in Mod.ProductionVarieties)
                yield return new SeedMultiplierEntry(seed.Id, seed.Name + "（" + seed.Food + "）", seed.DefaultMultiplier);
        }

        public void OnOptionsChanged()
        {
            active = this;
        }

        private sealed class SeedMultiplierEntry : FloatOptionsEntry
        {
            private readonly string id;
            private readonly float defaultMultiplier;

            public SeedMultiplierEntry(string id, string title, float defaultMultiplier)
                : base(id, new OptionAttribute(title, "单次收获量 = 基础产量 × 此品种的倍率。填 1 为原产量。",
                    "各品种收获倍率") { Format = "G" }, null)
            {
                this.id = id;
                this.defaultMultiplier = defaultMultiplier;
            }

            public override void ReadFrom(object settings)
            {
                Value = ((ProductionOptions)settings).GetMultiplier(id, defaultMultiplier);
            }

            public override bool WriteTo(object settings)
            {
                var options = (ProductionOptions)settings;
                var value = (float)Value;
                if (!IsPositiveFinite(value) || value == options.GetMultiplier(id, defaultMultiplier))
                    return false;

                if (options.Multipliers == null)
                    options.Multipliers = new Dictionary<string, float>();
                options.Multipliers[id] = value;
                return true;
            }
        }
    }
}
