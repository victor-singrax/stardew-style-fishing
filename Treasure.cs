using System;
using BepInEx.Configuration;

namespace StardewStyleFishing;

internal sealed class TreasureSettings
{
    internal const string Section = "Treasure";
    internal readonly bool Enabled, PracticeChest;
    internal readonly float Chance, Delay, Seconds, RatingBonus;
    internal readonly (int Weight, int Min, int Max)[] Tiers;
    internal readonly int TotalWeight;

    internal TreasureSettings(ConfigFile file)
    {
        float Number(string key, float value, float min, float max, string description)
        {
            var entry = file.Bind(Section, key, value, new ConfigDescription(description, new AcceptableValueRange<float>(min, max)));
            return float.IsNaN(entry.Value) || float.IsInfinity(entry.Value) ? value : entry.Value;
        }
        int Count(string key, int value, string description) =>
            file.Bind(Section, key, value, new ConfigDescription(description, new AcceptableValueRange<int>(0, 1000))).Value;

        Enabled = file.Bind(Section, "TreasureChests", true, "Collect treasure by covering its marker, then land the fish.").Value;
        Chance = Number("ChestChance", 15, 0, 100, "Chance of a chest per fish, in percent.") / 100;
        Delay = Number("ChestDelay", 0.45f, 0, 30, "Seconds before the chest appears.");
        Seconds = Number("ChestSeconds", 1.5f, 0.1f, 30, "Total seconds on the marker to secure the chest.");
        RatingBonus = Number("RatingBonus", 0, 0, 100, "Extra loot percent at rating 100. Scales linearly from zero.") / 100;
        PracticeChest = file.Bind(Section, "PracticeChest", false, "Always show a chest in practice. No rewards are granted.").Value;

        (int, int, int) Tier(string name, int weight, int min, int max, string currency)
        {
            int odds = Count(name + "Weight", weight, "Relative chance of this reward. Zero disables this tier.");
            int low = Count(name + "Min", min, $"Minimum {currency} before bonuses.");
            int high = Count(name + "Max", max, $"Maximum {currency} before bonuses.");
            return (odds, Math.Min(low, high), Math.Max(low, high));
        }
        Tiers = new[]
        {
            Tier("Common", 50, 5, 15, "rosaries"),
            Tier("Uncommon", 30, 3, 8, "shell shards"),
            Tier("Rare", 15, 20, 40, "rosaries"),
            Tier("Epic", 5, 50, 100, "rosaries")
        };
        foreach (var tier in Tiers) TotalWeight += tier.Weight;
    }
}

internal struct TreasureRound
{
    private TreasureSettings settings;
    private float covered;
    private bool practice, resolved;
    private int rating;
    internal float Height { get; private set; }
    internal bool Visible { get; private set; }
    internal float Fill => settings == null ? 0f : Math.Min(1f, covered / settings.Seconds);
    internal bool Secured => Fill >= 1f;

    internal void Start(TreasureSettings options, Random rng, bool eligible, bool training, int fishRating)
    {
        this = default;
        if (!options.Enabled || !eligible || options.TotalWeight == 0 ||
            (!(training && options.PracticeChest) && rng.NextDouble() >= options.Chance)) return;
        settings = options;
        practice = training;
        rating = fishRating;
        Height = 0.08f + 0.84f * (float)rng.NextDouble();
    }

    // Return only the part of this frame spent charging, never the time after completion.
    internal float Advance(float elapsed, float dt, float bar, float halfBar)
    {
        if (settings == null || elapsed < settings.Delay || Secured) return 0f;
        Visible = true;
        if (Math.Abs(bar - Height) > halfBar) return 0f;
        float added = Math.Min(Math.Min(dt, elapsed - settings.Delay), settings.Seconds - covered);
        covered += added;
        return added;
    }

    internal (bool Shards, int Amount) Finish(bool won, Random rng)
    {
        if (resolved) return default;
        resolved = true;
        if (!won || practice || !Secured) return default;
        int roll = rng.Next(settings.TotalWeight);
        for (int i = 0; i < settings.Tiers.Length; i++)
        {
            var tier = settings.Tiers[i];
            roll -= tier.Weight;
            if (roll >= 0) continue;
            int count = rng.Next(tier.Min, tier.Max + 1);
            return (i == 1, (int)Math.Round(count * (1 + settings.RatingBonus * rating / 100f), MidpointRounding.AwayFromZero));
        }
        return default;
    }
}
