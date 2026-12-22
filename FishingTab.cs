using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace StardewStyleFishing;

internal sealed partial class LinecasterCatalog
{
    private InventoryPane tab;
    private InventoryPaneList inventory;
    private ToolItemCycleState linecaster;
    private Sprite tabSprite;
    private bool fromTab, attempted;

    private static void InstallTab(Harmony harmony)
    {
        harmony.Patch(AccessTools.PropertyGetter(typeof(InventoryPane), "IsAvailable"),
            prefix: new HarmonyMethod(typeof(LinecasterCatalog), nameof(TabAvailable)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(InventoryPane), "DisplayName"),
            prefix: new HarmonyMethod(typeof(LinecasterCatalog), nameof(TabName)));
        // After Awake resizes the array, before Start allocates its icon slots.
        harmony.Patch(AccessTools.Method(typeof(InventoryPaneList), "Start"),
            prefix: new HarmonyMethod(typeof(LinecasterCatalog), nameof(AppendTab)));
    }

    private static void AppendTab(InventoryPaneList __instance, ref InventoryPane[] ___panes)
    {
        if (!instance || instance.inventory == __instance || ___panes == null) return;
        GameObject go = null;
        try
        {
            var template = ___panes.First(p => p && p.ListIcon);
            if (!instance.tabSprite)
            {
                var art = FishingMinigame.LoadArt("Reelbug");
                instance.tabSprite = Sprite.Create(art, new Rect(0, 0, art.width, art.height),
                    new Vector2(.5f, .5f), art.width / (1.45f * template.ListIcon.bounds.size.x));
            }
            go = new GameObject("Fishing") { layer = template.gameObject.layer };
            go.SetActive(false);
            go.transform.SetParent(template.transform.parent, false);
            go.AddComponent<TeamCherry.NestedFadeGroup.NestedFadeGroup>();
            var fishing = go.AddComponent<InventoryPane>();
            Traverse.Create(fishing).Field("listIcon").SetValue(instance.tabSprite);
            instance.inventory = __instance;
            instance.tab = fishing;
            ___panes = ___panes.Concat(new[] { fishing }).ToArray();
            instance.log.LogInfo("Registered Fishing inventory tab.");
        }
        catch (Exception ex)
        {
            if (go) Destroy(go);
            instance.log.LogWarning("Could not add Fishing tab: " + ex);
        }
    }

    private static bool TabAvailable(InventoryPane __instance, ref bool __result)
    {
        if (!instance || instance.tab != __instance) return true;
        if (!instance.linecaster)
            instance.linecaster = Resources.FindObjectsOfTypeAll<ToolItemCycleState>()
                .FirstOrDefault(t => t && t.name == "Linecaster");
        __result = FishingDiagnostics.CatalogEnabled && instance.linecaster && instance.linecaster.IsUnlockedNotHidden;
        return false;
    }

    private static bool TabName(InventoryPane __instance, ref string __result)
    {
        if (!instance || instance.tab != __instance) return true;
        __result = FishingMenuPortuguese.Active ? "Pesca" : "Fishing";
        try
        {
            var data = instance.catalog ?? new CatalogOwner();
            __result = $"<size=74%>{__result} {data.CaughtCount}/{data.Count}</size>";
        }
        catch (Exception ex) { instance.log.LogDebug(ex); }
        return false;
    }

    private void ReturnToTools()
    {
        var control = PlayMakerFSM.FindFsmOnGameObject(inventory.gameObject, "Inventory Control");
        var index = control?.FsmVariables.FindFsmInt("Target Pane Index");
        if (index == null) return;
        index.Value = 1;
        control.SendEvent("MOVE PANE TO");
    }
}
