using System;
using System.Linq;
using BepInEx.Configuration;
using System.Collections.Generic;

namespace StardewStyleFishing;

public enum FishingMode
{
    Species,
    Classic
}

internal sealed class SpeciesProfile
{
    // Each leg gives a destination (% from bottom) and travel time (hundredths of a second).
    // Repeating a destination creates a deliberate pause. Every loop returns to the center.
    private readonly (int Height, int Duration)[] legs;
    private readonly int cycle;
    internal readonly int Rating;

    private SpeciesProfile(int difficulty, params (int Height, int Duration)[] path)
    {
        Rating = difficulty;
        legs = path;
        foreach (var leg in legs)
            cycle += leg.Duration;
    }

    internal static void Configure(ConfigFile file, Action<string> warn)
    {
        foreach (var name in Defaults.Keys)
        {
            var original = Defaults[name];
            var rating = file.Bind("Ratings", name, original.Rating, new ConfigDescription(
                "Higher ratings narrow the window, reduce gain and increase loss.",
                new AcceptableValueRange<int>(0, 100)));
            var sequence = string.Join(" ", original.legs.Select(leg => $"{leg.Height}:{leg.Duration}"));
            var path = file.Bind("Paths", name, sequence,
                "Space-separated height:duration pairs. Height is 0-100 percent from the bottom. Duration is 1-6000 hundredths of a second. End at height 50.");
            if (!TryParsePath(path.Value, out var legs))
            {
                warn($"Invalid path for {name}. Using its built-in movement.");
                legs = original.legs;
            }
            Profiles[name] = new SpeciesProfile(rating.Value, legs);
        }
    }

    internal static bool TryParsePath(string text, out (int Height, int Duration)[] legs)
    {
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        legs = new (int, int)[parts.Length];
        if (parts.Length is 0 or > 256)
            return false;

        for (int i = 0; i < parts.Length; i++)
        {
            var pair = parts[i].Split(':');
            if (pair.Length != 2 || !int.TryParse(pair[0], out int height) ||
                !int.TryParse(pair[1], out int duration) || height is < 0 or > 100 ||
                duration is < 1 or > 6000)
                return false;
            legs[i] = (height, duration);
        }
        return legs[legs.Length - 1].Height == 50;
    }

    // The last leg closes the fixed loop. It is not a preferred resting height.
    internal (int Height, int Duration) SampleLeg(Random random) => legs[random.Next(Math.Max(1, legs.Length - 1))];

    internal float Position(float seconds)
    {
        float time = seconds * 100f % cycle;
        float start = 0.5f;
        foreach (var leg in legs)
        {
            float end = leg.Height / 100f;
            if (time < leg.Duration)
            {
                float t = time / leg.Duration;
                float eased = t * t * (3f - 2f * t);
                return start + (end - start) * eased;
            }
            time -= leg.Duration;
            start = end;
        }
        return 0.5f;
    }

    internal static string[] NamesByRating() =>
        Profiles.OrderBy(pair => pair.Value.Rating).ThenBy(pair => pair.Key).Select(pair => pair.Key).ToArray();

    internal SpeciesProfile WithRating(int rating) => new SpeciesProfile(rating, legs);

    internal static SpeciesProfile Find(string name)
    {
        if (name == null || !Profiles.TryGetValue(name, out var profile))
            return null;
        return profile;
    }

    // Keys are the game's locale-independent Reelbug asset names.
    private static readonly Dictionary<string, SpeciesProfile> Profiles = new(StringComparer.Ordinal)
    {
        // A pair of wing beats followed by a long glide.
        ["Angel"] = new(63, (71,41), (62,25), (88,48), (26,134), (50,61)),
        // Elastic jelly pulses, recovering to the same height after each drop.
        ["Blue Jelly"] = new(48, (75,43), (38,78), (75,48), (19,104), (50,48)),
        ["Blue Prawn"] = new(65, (72,32), (60,33), (83,34), (43,59), (24,35), (50,53)),
        ["Blue Tock"] = new(58, (31,64), (69,46), (58,29), (79,44), (27,81), (50,57)),
        // Lava currents, heavy shells and burrowing.
        ["Bone Basic"] = new(22, (30,91), (38,56), (69,115), (50,85)),
        ["Bone Urchin"] = new(36, (16,80), (16,63), (33,47), (13,59), (50,99)),
        ["Bone Worm"] = new(68, (18,57), (18,88), (77,68), (63,26), (15,78), (50,97)),
        ["Bone Worm Tiny"] = new(27, (25,74), (35,34), (19,46), (28,41), (50,76)),
        ["Cauldron Bug"] = new(44, (34,44), (13,60), (13,40), (59,96), (31,65), (50,60)),
        // A heavy hunter winds up before lunging.
        ["Chunky"] = new(69, (40,42), (40,47), (84,53), (72,45), (24,69), (50,66)),
        ["Cloverleaf"] = new(12, (64,84), (56,62), (62,73), (40,97), (50,69)),
        ["Coral Nut"] = new(31, (29,58), (40,37), (20,51), (20,89), (50,93)),
        ["Cucumber"] = new(18, (36,82), (42,44), (60,79), (55,42), (50,58)),
        // Deep-water species pulse in distinct groups near the seabed.
        ["Deep Fly"] = new(74, (22,57), (45,36), (19,40), (46,38), (14,48), (65,78), (50,42)),
        ["Deep Jelly"] = new(61, (17,69), (57,53), (32,59), (70,51), (23,98), (50,54)),
        ["Deep Worm"] = new(77, (26,47), (41,32), (15,41), (34,31), (12,37), (68,85), (50,48)),
        ["Dragonfly"] = new(72, (67,41), (67,50), (21,55), (35,32), (81,62), (50,67)),
        ["Flit"] = new(93, (84,59), (61,43), (92,49), (92,56), (36,106), (73,74), (50,60)),
        ["Spindle Gold"] = new(34, (63,46), (47,47), (67,55), (43,65), (50,48)),
        ["Goldsack"] = new(33, (59,45), (32,61), (43,40), (19,62), (50,91)),
        // Whiskers probe twice before a blind strike.
        ["Gourd"] = new(57, (57,32), (41,38), (48,32), (48,42), (80,47), (30,94), (50,55)),
        ["Grand Iceflake"] = new(55, (22,64), (22,95), (60,58), (60,58), (28,62), (50,70)),
        ["Grand Jelly"] = new(42, (14,97), (14,44), (66,104), (40,87), (50,58)),
        ["Greyrag"] = new(10, (40,87), (40,66), (57,95), (50,78)),
        // Hermits retreat, float in a pod, or charge point first.
        ["Hermit Basic"] = new(28, (30,55), (30,59), (49,67), (32,52), (50,62)),
        ["Hermit Pod"] = new(24, (62,66), (62,54), (37,88), (54,68), (50,50)),
        ["Hermit Point"] = new(60, (28,47), (28,50), (74,58), (52,68), (22,51), (50,60)),
        ["Iceflake"] = new(26, (33,51), (33,79), (52,54), (52,61), (50,75)),
        ["Iceshard"] = new(70, (78,45), (78,32), (29,62), (29,36), (66,55), (50,37)),
        ["Jelly"] = new(19, (64,61), (37,107), (55,59), (50,66)),
        ["Kelp Jelly"] = new(38, (29,68), (53,47), (44,52), (65,55), (30,91), (50,58)),
        ["Kite"] = new(76, (81,51), (46,79), (15,41), (64,73), (50,50)),
        ["Long Kite"] = new(89, (31,83), (31,40), (86,72), (68,34), (19,79), (50,67)),
        // Buoyant larvae hover high, with short diving or spitting motions.
        ["Mosquito Larva"] = new(29, (80,84), (72,45), (86,57), (74,55), (50,74)),
        ["Mosquito Larva Spit"] = new(46, (69,60), (69,55), (87,27), (54,65), (62,38), (50,48)),
        ["Moss"] = new(11, (42,74), (53,60), (34,87), (50,78)),
        ["Muckbaby"] = new(52, (35,32), (56,32), (39,30), (67,43), (43,62), (50,37)),
        ["Mucklip"] = new(32, (36,52), (52,58), (34,51), (58,74), (50,45)),
        ["Pondskater"] = new(23, (67,54), (60,44), (73,49), (73,43), (50,73)),
        ["Prawn Baby"] = new(45, (74,53), (57,44), (69,35), (28,76), (50,49)),
        ["Red Crab"] = new(79, (25,55), (61,52), (35,43), (76,61), (76,31), (24,86), (50,67)),
        ["Redleaf"] = new(21, (61,69), (61,41), (45,52), (32,70), (50,80)),
        ["Redwing"] = new(47, (69,48), (56,33), (77,51), (38,80), (50,59)),
        ["Rock"] = new(25, (22,75), (22,72), (29,52), (18,57), (50,86)),
        ["Rock Glow"] = new(54, (26,54), (26,48), (58,48), (16,75), (36,39), (50,53)),
        ["Sail"] = new(59, (83,67), (57,77), (27,53), (72,73), (50,56)),
        ["Scuttler"] = new(39, (28,51), (40,32), (22,37), (35,32), (27,27), (50,65)),
        ["Sea Crab"] = new(30, (37,43), (46,37), (27,55), (27,42), (50,61)),
        ["Sea Slug"] = new(8, (61,104), (37,148), (50,107)),
        ["Seahorse"] = new(56, (72,53), (45,45), (70,51), (33,61), (58,51), (50,41)),
        ["Servitor"] = new(82, (85,69), (85,46), (15,126), (15,46), (74,102), (50,53)),
        ["Shardswimmer"] = new(51, (34,61), (18,37), (18,35), (62,69), (41,55), (50,50)),
        ["Spindle"] = new(35, (65,44), (43,47), (62,41), (34,65), (50,47)),
        ["Stick"] = new(14, (55,60), (55,88), (36,94), (36,43), (50,80)),
        ["Swamp Worm"] = new(20, (24,91), (34,53), (21,66), (50,92)),
        ["Tarslug"] = new(16, (39,92), (27,70), (32,52), (50,84)),
        ["Urchin"] = new(37, (32,44), (32,69), (55,67), (25,69), (50,74)),
        ["White Flit"] = new(86, (77,49), (44,66), (83,62), (55,58), (23,70), (50,62)),
        ["Wispcroak"] = new(91, (26,59), (26,49), (89,92), (79,36), (20,106), (20,48), (50,55)),
        ["Worm"] = new(67, (32,34), (58,37), (30,42), (30,32), (73,54), (50,45))
    };
    private static readonly Dictionary<string, SpeciesProfile> Defaults = new(Profiles, StringComparer.Ordinal);
}
