using System.Collections.Generic;
using System.Linq;
using TeamCherry.Localization;

namespace StardewStyleFishing;

internal static class FishingSpots
{
    // Collectable asset names mapped to the game's localized destination keys.
    // Collapse sub-pools within a destination and exclude generic/test pools.
    private static readonly Dictionary<string, string> Locations = new()
    {
        ["Reelbug Angel"] = "CITY_OF_SONG",
        ["Reelbug Blue Jelly"] = "BAY_LOCATION_DEEPCAVE",
        ["Reelbug Blue Prawn"] = "BAY_LOCATION_ARMADA BAY_LOCATION_BLUEISLAND BAY_LOCATION_MANSION BAY_LOCATION_RAFT",
        ["Reelbug Blue Tock"] = "BAY_LOCATION_BLUEISLAND",
        ["Reelbug Bone Basic"] = "DOCKS PATH_OF_BONE WILDS LAVA_WEAVER_SHRINE",
        ["Reelbug Bone Urchin"] = "WILDS DOCKS LAVA_WEAVER_SHRINE",
        ["Reelbug Bone Worm"] = "DOCKS PATH_OF_BONE WILDS LAVA_WEAVER_SHRINE",
        ["Reelbug Bone Worm Tiny"] = "BONETOWN_GRAVEYARD CRAWLSPACE MOSS_CAVE PATH_OF_BONE WEAVER_SHRINE WILDS DOCKS",
        ["Reelbug Cauldron Bug"] = "CAULDRON",
        ["Reelbug Chunky"] = "CRAW_LAKE GREYMOOR",
        ["Reelbug Cloverleaf"] = "ARBORIUM CLOVER",
        ["Reelbug Coralnut"] = "THE_SLAB",
        ["Reelbug Cucumber"] = "BAY_LOCATION_MANSION BAY_LOCATION_PILLARS",
        ["Reelbug Deep Fly"] = "BAY_LOCATION_DEEPCAVE",
        ["Reelbug Deep Jelly"] = "BAY_LOCATION_BLUEISLAND",
        ["Reelbug Deep Worm"] = "BAY_LOCATION_DEEPCAVE",
        ["Reelbug Dragonfly"] = "ARBORIUM BONETOWN_GRAVEYARD CLOVER CRAWLSPACE MOSS_CAVE WEAVER_SHRINE",
        ["Reelbug Flit"] = "BAY_LOCATION_ARMADA BAY_LOCATION_FORT BAY_LOCATION_MANSION BAY_LOCATION_RAFT UNDERSEA",
        ["Reelbug Gold Spindle"] = "CITY_OF_SONG",
        ["Reelbug Goldsack"] = "AQUEDUCT SWAMP DUSTPENS WHITELAKE",
        ["Reelbug Gourd"] = "AQUEDUCT SWAMP WHITELAKE",
        ["Reelbug Grand Iceflake"] = "ICECORE PEAK",
        ["Reelbug Grand Jelly"] = "BAY_LOCATION_DEEPCAVE",
        ["Reelbug Greyrag"] = "CRAW_LAKE GREYMOOR",
        ["Reelbug Hermit Basic"] = "BAY_LOCATION_REEF",
        ["Reelbug Hermit Pod"] = "BAY_LOCATION_REEF",
        ["Reelbug Hermit Point"] = "BAY_LOCATION_REEF",
        ["Reelbug Iceflake"] = "ICECORE PEAK",
        ["Reelbug Iceshard"] = "ICECORE PEAK",
        ["Reelbug Jelly"] = "BAY_LOCATION_DEEPCAVE",
        ["Reelbug Kelp Jelly"] = "BAY_LOCATION_DEEPCAVE",
        ["Reelbug Kite"] = "GREYMOOR SHELLWOOD_THICKET",
        ["Reelbug Long Kite"] = "WHITELAKE SWAMP",
        ["Reelbug Mosquito Larva"] = "SWAMP DUSTPENS BAY_LOCATION_TOWN",
        ["Reelbug Mosquito Spit Larva"] = "AQUEDUCT SWAMP WHITELAKE",
        ["Reelbug Moss"] = "BONETOWN_GRAVEYARD CRAWLSPACE MOSS_CAVE WEAVER_SHRINE",
        ["Reelbug Muckbaby"] = "SWAMP DUSTPENS BAY_LOCATION_TOWN",
        ["Reelbug Mucklip"] = "DUSTPENS SWAMP WISP",
        ["Reelbug Pondskater"] = "ARBORIUM SHELLWOOD_THICKET",
        ["Reelbug Prawn Baby"] = "BAY_LOCATION_FORT BAY_LOCATION_MANSION BAY_LOCATION_TOWN BAY_LOCATION_TWINS SWAMP UNDERSEA DUSTPENS",
        ["Reelbug Red Crab"] = "BAY_LOCATION_ARMADA BAY_LOCATION_CLAM BAY_LOCATION_PILLARS",
        ["Reelbug Redleaf"] = "CRAW_LAKE GREYMOOR SHELLWOOD_THICKET WISP",
        ["Reelbug Redwing"] = "SPRINTMASTER_CAVE WHITELAKE SWAMP",
        ["Reelbug Rock"] = "DOCKS PATH_OF_BONE WILDS LAVA_WEAVER_SHRINE",
        ["Reelbug Rock Glow"] = "DOCKS PATH_OF_BONE WILDS LAVA_WEAVER_SHRINE",
        ["Reelbug Sail"] = "SPRINTMASTER_CAVE",
        ["Reelbug Scuttler"] = "ARBORIUM DUSTPENS GREYMOOR SHELLWOOD_THICKET SWAMP THE_SLAB WEAVER_SHRINE WISP",
        ["Reelbug Sea Crab"] = "BAY_LOCATION_CLAM BAY_LOCATION_TOWN",
        ["Reelbug Sea Slug"] = "BAY_LOCATION_DEEPCAVE BAY_LOCATION_FORT BAY_LOCATION_TAVERN BAY_LOCATION_TOWN BAY_LOCATION_TWINS SWAMP UNDERSEA DUSTPENS",
        ["Reelbug Seahorse"] = "BAY_LOCATION_DEEPCAVE",
        ["Reelbug Servitor"] = "SWAMP WEAVER_SHRINE DUSTPENS",
        ["Reelbug Shardswimmer"] = "CAULDRON WILDS",
        ["Reelbug Spindle"] = "BAY_LOCATION_PILLARS BAY_LOCATION_TAVERN BAY_LOCATION_TWINS",
        ["Reelbug Stick Insect"] = "ARBORIUM SHELLWOOD_THICKET",
        ["Reelbug Swamp Worm"] = "AQUEDUCT DUSTPENS SWAMP BAY_LOCATION_TOWN WHITELAKE WISP",
        ["Reelbug Tar Slug"] = "DOCKS WILDS LAVA_WEAVER_SHRINE",
        ["Reelbug Urchin"] = "BAY_LOCATION_CLAM BAY_LOCATION_TAVERN",
        ["Reelbug White Flit"] = "WHITELAKE",
        ["Reelbug Wispcroak"] = "GREYMOOR WISP",
        ["Reelbug Worm"] = "BAY_LOCATION_DEEPCAVE",
    };

    internal static string LureName(int lure) => Language.Get(lure switch
    {
        1 => "INV_NAME_LAVA_LURE",
        2 => "INV_NAME_LOCKET_LURE",
        _ => "UI_POPUP_LINECASTERLURE"
    }, "Bay");

    private static string Detail(string name, string key)
    {
        bool pt = FishingMenuPortuguese.Active;
        string hint = (name, key) switch
        {
            ("Reelbug Blue Prawn" or "Reelbug Blue Tock" or "Reelbug Deep Jelly", "BAY_LOCATION_BLUEISLAND")
                or ("Reelbug Blue Prawn", "BAY_LOCATION_MANSION") => pt ? "inclui o porão" : "also in the cellar",
            ("Reelbug Grand Jelly" or "Reelbug Deep Fly", "BAY_LOCATION_DEEPCAVE") => pt ? "poça mais funda" : "deepest pool",
            ("Reelbug Blue Jelly" or "Reelbug Jelly", "BAY_LOCATION_DEEPCAVE") => pt ? "tente a poça superior" : "try the upper pool",
            ("Reelbug Deep Worm", "BAY_LOCATION_DEEPCAVE") => pt ? "tente a poça do meio" : "try the middle pool",
            ("Reelbug Sea Slug" or "Reelbug Seahorse" or "Reelbug Worm", "BAY_LOCATION_DEEPCAVE") => pt ? "entrada" : "entrance",
            ("Reelbug Cucumber" or "Reelbug Flit", "BAY_LOCATION_MANSION") => pt ? "perto do gazebo a leste" : "by the eastern gazebo",
            ("Reelbug Hermit Basic", "BAY_LOCATION_REEF") => pt ? "perto do desembarque" : "near the landing",
            ("Reelbug Hermit Pod" or "Reelbug Hermit Point", "BAY_LOCATION_REEF") => pt ? "tente a poça central" : "try the middle pool",
            ("Reelbug Gold Spindle" or "Reelbug Angel", "CITY_OF_SONG") => Language.Get("HANG", "Map Zones"),
            ("Reelbug Bone Worm Tiny", "DOCKS") => pt ? "leste" : "east",
            ("Reelbug Rock Glow", "DOCKS") => pt ? "centro e parte inferior" : "middle and lower pools",
            ("Reelbug Pondskater", "SHELLWOOD_THICKET") => pt ? "parte inferior" : "lower pools",
            ("Reelbug Servitor", "WEAVER_SHRINE") => pt ? "parte inferior" : "lower pools",
            ("Reelbug Grand Iceflake", "PEAK") => pt ? "parte superior" : "upper pools",
            ("Reelbug Swamp Worm" or "Reelbug Goldsack" or "Reelbug Mosquito Spit Larva" or "Reelbug Gourd", "WHITELAKE") => pt ? "oeste" : "west",
            ("Reelbug Muckbaby" or "Reelbug Mosquito Larva" or "Reelbug Swamp Worm", "BAY_LOCATION_TOWN") => pt ? "cercados externos" : "outer pens",
            _ => ""
        };
        return string.IsNullOrEmpty(hint) ? "" : $" ({hint})";
    }

    internal static string Describe(string name, Reelbug.LureTypes required)
    {
        if (!Locations.TryGetValue(name, out var keys)) return "";
        var groups = new SortedDictionary<int, List<string>>();
        foreach (var location in keys.Split(' '))
        {
            // Weavenest Atla has ordinary water and lava pools.
            bool lava = location == "LAVA_WEAVER_SHRINE";
            string key = lava ? "WEAVER_SHRINE" : location;
            string sheet = key.StartsWith("BAY_LOCATION_") ? "Bay" : "Map Zones";
            if (!Language.Has(key, sheet)) continue;
            // Lava is a property of the water, not necessarily the species.
            int lure = lava || key is "DOCKS" or "WILDS" or "PATH_OF_BONE" or "CAULDRON"
                ? 1 : required == Reelbug.LureTypes.Lifeblood ? 2 : 0;
            if (!groups.TryGetValue(lure, out var spots)) groups[lure] = spots = new List<string>();
            spots.Add(Language.Get(key, sheet).Replace("<br>", " ") + Detail(name, key));
        }
        if (groups.Count == 0) return "";
        string title = FishingMenuPortuguese.Active ? "Locais de pesca" : "Fishing spots";
        string result = "\n\n<size=80%><color=#A9D9DF>" + title + "</color>";
        int gap = 25;
        foreach (var group in groups)
        {
            string separator = groups.Count > 1 || group.Value.Count > 4 ? "  ·  " : "\n";
            result += $"\n<size={gap}%>\u00A0</size>\n<color=#F6E9CE>      " + LureName(group.Key) + "</color>\n" +
                string.Join(separator, group.Value.Distinct());
            gap = 40;
        }
        return result + "</size>";
    }
}
