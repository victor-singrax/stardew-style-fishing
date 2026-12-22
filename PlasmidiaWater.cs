using HutongGames.PlayMaker;
using UnityEngine;

namespace StardewStyleFishing;

internal sealed class PlasmidiaWater
{
    private Fsm water;
    private Fsm range;
    private Fsm intro;
    private bool waterLifeblood;
    private bool rangeLifeblood;

    internal void ObserveInit(Fsm fsm)
    {
        if (!fsm.Owner || fsm.Name is not ("Control" or "Configure Water" or "Intro Sequence")) return;
        var owner = fsm.Owner.gameObject;
        if (!string.Equals(owner.scene.name, "Bay_Cave_10", System.StringComparison.OrdinalIgnoreCase)) return;

        if (owner.name == "Boss Scene" && fsm.Name == "Intro Sequence")
            intro = fsm;
        else if (owner.name == "Boss Scene" && fsm.Name == "Configure Water")
        {
            water = fsm;
            waterLifeblood = HasLifeblood(PlayerData.instance);
        }
        else if (owner.name == "Surface Water Region Control" && fsm.Name == "Control")
        {
            range = fsm;
            rangeLifeblood = HasLifeblood(PlayerData.instance);
        }
    }

    private static bool HasLifeblood(PlayerData data) =>
        data != null && data.LinecasterToolState == (int)Reelbug.LureTypes.Lifeblood;

    internal void Refresh()
    {
        if (intro == null) return;
        if (!intro.Owner)
        {
            intro = water = range = null;
            return;
        }
        if (!intro.Owner.isActiveAndEnabled || intro.ActiveStateName != "Unencountered") return;
        var data = PlayerData.instance;
        if (data == null || data.defeatedBlueAngel) return;

        bool equipped = HasLifeblood(data);
        // Both controllers cache the lure in Init. Let the game select the water
        // and check Hornet's position again, only while waiting for the first hook.
        if (waterLifeblood != equipped && water?.Owner && water.Owner.isActiveAndEnabled &&
            water.ActiveStateName is "Boss" or "Normal")
            water.SetState("Init");
        if (rangeLifeblood != equipped && range?.Owner && range.Owner.isActiveAndEnabled &&
            range.ActiveStateName is "Out of Range" or "In Range, Locket Equipped")
            range.SetState("Init");
    }
}
