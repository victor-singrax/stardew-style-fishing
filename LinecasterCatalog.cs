using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using HarmonyLib;
using Silksong.AssetHelper.ManagedAssets;
using TeamCherry.Localization;
using TeamCherry.NestedFadeGroup;
using UnityEngine;

namespace StardewStyleFishing;

internal sealed class LinecasterCatalog : MonoBehaviour
{
    private static LinecasterCatalog instance;
    private static readonly AccessTools.FieldRef<InputHandler, HeroActions> Actions =
        AccessTools.FieldRefAccess<InputHandler, HeroActions>("inputActions");
    // Unity scans field types even when this component is never installed.
    private object asset;
    private FishingHelperGuide guide;
    private string Shortcut => guide == null ? "Pause/F6" :
        guide.Key == KeyCode.None ? "Pause" : $"Pause/{guide.Key}";
    private static object MansionAsset() =>
        ManagedAsset<GameObject>.FromSceneAsset("Bay_Mansion_Interior", "Collection View Board");
    private ManualLogSource log;
    private InventoryItemToolManager tools;
    private InventoryPane pane;
    private GameObject prompt;
    private TMProOld.TMP_Text useLabel;
    private string originalUse, combinedUse;
    private InventoryItemManager.SelectionDirection? held;
    private float repeatAt;
    private bool closing;
    private float transitionDeadline;
    private static readonly System.Reflection.MethodInfo Close =
        AccessTools.Method(typeof(CollectionViewBoard), "CloseBoard");
    private CollectionViewBoard board;
    private GameObject root;
    private bool busy;
    private int closedFrame = -1;
    private readonly List<Renderer> hidden = new();
    private readonly List<Canvas> canvases = new();

    internal void Install(Harmony harmony, ManualLogSource logger, FishingHelperGuide helper)
    {
        log = logger;
        guide = helper;
        if (guide == null) asset = MansionAsset();
        harmony.Patch(AccessTools.Method(typeof(InventoryItemToolManager), "SetDisplay", new[] { typeof(InventoryItemSelectable) }),
            postfix: new HarmonyMethod(typeof(LinecasterCatalog), nameof(Display)));
        harmony.Patch(AccessTools.Method(typeof(InventoryPaneInput), "Update"),
            prefix: new HarmonyMethod(typeof(LinecasterCatalog), nameof(AllowInput)));
        harmony.Patch(AccessTools.Method(typeof(HutongGames.PlayMaker.Actions.ListenForInventoryShortcut), "OnUpdate"),
            prefix: new HarmonyMethod(typeof(LinecasterCatalog), nameof(AllowShortcut)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(InputHandler), "PauseAllowed"),
            prefix: new HarmonyMethod(typeof(LinecasterCatalog), nameof(AllowPause)));
        foreach (var method in new[] { "OpenAnimation", "CloseAnimation" })
            harmony.Patch(AccessTools.Method(typeof(InventoryPaneStandalone), method),
                postfix: new HarmonyMethod(typeof(LinecasterCatalog), nameof(UseMenuClock)));
        instance = this;
        if (FishingDiagnostics.DiagnosticsEnabled) log.LogInfo("Linecaster catalog enabled.");
    }

    private static void Display(InventoryItemToolManager __instance, InventoryItemSelectable __0)
    {
        if (!instance || !FishingDiagnostics.CatalogEnabled) return;
        try { instance.ShowPrompt(__instance, __0); }
        catch (Exception ex) { instance.log.LogError(ex); }
    }

    private static bool IsLinecaster(InventoryItemSelectable item) =>
        item is InventoryItemToolBase tool && tool && tool.ItemData && tool.ItemData.name == "Linecaster";

    private void ShowPrompt(InventoryItemToolManager manager, InventoryItemSelectable item)
    {
        if (tools != manager)
        {
            if (prompt) Destroy(prompt);
            tools = manager;
            pane = tools.GetComponent<InventoryPane>();
        }
        if (useLabel && useLabel.text == combinedUse) useLabel.text = originalUse;
        useLabel = null;
        bool show = IsLinecaster(item);
        if (show)
        {
            var combo = Traverse.Create(manager).Field("comboButtonPromptDisplay").GetValue<InventoryItemComboButtonPromptDisplay>();
            if (combo && combo.gameObject.activeSelf)
            {
                useLabel = Traverse.Create(combo).Field("promptText").GetValue<TMProOld.TMP_Text>();
                if (useLabel)
                {
                    originalUse = useLabel.text;
                    combinedUse = originalUse + $"    ·    Catalog [{Shortcut}]";
                    useLabel.text = combinedUse;
                    show = false;
                }
            }
        }
        // Unequipped tools have no use label, so use the free row above the lure selector.
        if (show && !prompt)
        {
            var row = Traverse.Create(manager).Field("customTogglePrompt").GetValue<NestedFadeGroupBase>();
            var label = Traverse.Create(manager).Field("customTogglePromptText").GetValue<TMProOld.TMP_Text>();
            if (!row || !label) return;
            var clone = Instantiate(row, row.transform.parent, false);
            prompt = clone.gameObject;
            clone.transform.SetSiblingIndex(row.transform.GetSiblingIndex());
            var text = clone.GetComponentsInChildren<TMProOld.TMP_Text>(true).First(t => t.name == label.name);
            // Keep the original text styling and layout, without the lure button glyph.
            for (var child = text.transform; child != clone.transform; child = child.parent)
                foreach (Transform sibling in child.parent)
                    if (sibling != child) sibling.gameObject.SetActive(false);
            text.text = $"Reelbug Catalog  [{Shortcut}]";
            clone.AlphaSelf = 1f;
        }
        if (prompt) prompt.SetActive(show);
    }

    private bool Selected => tools && tools.isActiveAndEnabled && pane && pane.IsPaneActive &&
        PlayerData.instance.isInventoryOpen && IsLinecaster(tools.CurrentSelected);

    private static bool Pressed()
    {
        var gm = GameManager.SilentInstance;
        return Input.GetKeyDown(instance.guide?.Key ?? KeyCode.F6) || (gm && gm.inputHandler && Actions(gm.inputHandler).Pause.WasPressed);
    }

    private static bool AllowShortcut() => !instance || !FishingDiagnostics.CatalogEnabled || !(instance.busy || instance.guide?.Visible == true ||
        instance.closedFrame == Time.frameCount || (instance.Selected && Pressed()));

    private static bool AllowPause(ref bool __result)
    {
        if (AllowShortcut()) return true;
        __result = false;
        return false;
    }

    // Only one input path should consume a direction, including on the opening frame.
    private static bool AllowInput() => AllowShortcut();

    private static void UseMenuClock(InventoryPaneStandalone __instance, ref IEnumerator __result)
    {
        if (instance && instance.root && __instance.gameObject == instance.root)
            __result = Unscaled(__result);
    }

    private static IEnumerator Unscaled(IEnumerator animation)
    {
        while (animation.MoveNext())
        {
            if (animation.Current is WaitForSeconds delay)
                yield return new WaitForSecondsRealtime(Traverse.Create(delay).Field("m_Seconds").GetValue<float>());
            else yield return animation.Current;
        }
    }

    private void Navigate()
    {
        var actions = Actions(GameManager.SilentInstance.inputHandler);
        if (Pressed() || actions.MenuCancel.WasPressed || Input.GetKeyDown(KeyCode.Escape))
        {
            closing = true;
            transitionDeadline = Time.unscaledTime + 1.5f;
            Close.Invoke(board, null);
            return;
        }
        if (board.IsActionsBlocked)
        {
            if (Time.unscaledTime < transitionDeadline) return;
            // The inventory may still be paused when the standalone pane finishes.
            AccessTools.PropertySetter(typeof(InventoryItemManager), "IsActionsBlocked").Invoke(board, new object[] { false });
            var cursor = root.GetComponentInChildren<InventoryCursor>(true);
            if (cursor) cursor.Activate();
            if (FishingDiagnostics.DiagnosticsEnabled) log.LogDebug("Restored catalog focus after the opening transition.");
        }
        if (actions.MenuSubmit.WasPressed) board.SubmitButtonSelected();
        if (actions.MenuSubmit.WasReleased) board.SubmitButtonReleaseSelected();
        InventoryItemManager.SelectionDirection? direction =
            actions.Left.IsPressed ? InventoryItemManager.SelectionDirection.Left :
            actions.Right.IsPressed ? InventoryItemManager.SelectionDirection.Right :
            actions.Up.IsPressed ? InventoryItemManager.SelectionDirection.Up :
            actions.Down.IsPressed ? InventoryItemManager.SelectionDirection.Down : null;
        if (direction == null) { held = null; return; }
        bool repeat = direction == held;
        if (repeat && Time.unscaledTime < repeatAt) return;
        held = direction;
        repeatAt = Time.unscaledTime + (repeat ? 0.12f : 0.32f);
        var previous = board.CurrentSelected;
        board.MoveSelection(direction.Value);
        if (FishingDiagnostics.DiagnosticsEnabled && previous != board.CurrentSelected) log.LogDebug($"Catalog moved {direction}.");
    }

    private void Update()
    {
        if (instance != this || !FishingDiagnostics.CatalogEnabled) return;
        if (guide != null)
        {
            // Fishing Helper handles its own key in LateUpdate, even outside the inventory.
            // Leave that path alone to avoid toggling twice on the same frame.
            if (Input.GetKeyDown(guide.Key) || (!guide.Visible && !Selected)) return;
            var gm = GameManager.SilentInstance;
            if (!gm || !gm.inputHandler) return;
            var actions = Actions(gm.inputHandler);
            bool cancel = guide.Visible && actions.MenuCancel.WasPressed;
            if (cancel || actions.Pause.WasPressed)
            {
                closedFrame = Time.frameCount;
                try { guide.Toggle(cancel); }
                catch (Exception ex) { log.LogError(ex); }
            }
            return;
        }
        if (!busy)
        {
            if (closedFrame != Time.frameCount && Selected && Pressed()) StartCoroutine(Open());
            return;
        }
        if (!Selected) { StopAllCoroutines(); Restore(); }
        else if (board && !closing) Navigate();
        else if (closing && Time.unscaledTime >= transitionDeadline) Restore();
    }

    private IEnumerator Open()
    {
        busy = true;
        bool opened = false;
        try
        {
            var handle = ((ManagedAsset<GameObject>)asset).Load();
            yield return handle;
            if (handle.OperationException != null || !handle.Result)
                throw new InvalidOperationException("Could not load the mansion board.", handle.OperationException);
            root = Instantiate(handle.Result);
            foreach (var animator in root.GetComponentsInChildren<Animator>(true))
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            root.SetActive(true);
            // The standalone pane deactivates itself in Start before its first PaneStart.
            yield return null;
            board = root.GetComponent<CollectionViewBoard>();
            var owner = new CatalogOwner();
            board.UpdateList(owner);
            board.BoardClosed += Restore;
            foreach (var renderer in tools.GetComponentsInChildren<Renderer>(true))
                if (!renderer.forceRenderingOff) { hidden.Add(renderer); renderer.forceRenderingOff = true; }
            foreach (var canvas in tools.GetComponentsInChildren<Canvas>(true))
                if (canvas.enabled) { canvases.Add(canvas); canvas.enabled = false; }
            transitionDeadline = Time.unscaledTime + 0.75f;
            board.OpenBoard();
            opened = true;
            if (FishingDiagnostics.DiagnosticsEnabled) log.LogInfo($"Opened the mansion catalog with {owner.Count} reelbugs.");
        }
        finally
        {
            if (!opened) Restore();
        }
    }

    private void Restore()
    {
        if (board)
        {
            if (FishingDiagnostics.DiagnosticsEnabled) log.LogDebug("Returning from the catalog to the Linecaster.");
            board.BoardClosed -= Restore;
        }
        if (root) Destroy(root);
        root = null;
        board = null;
        foreach (var renderer in hidden) if (renderer) renderer.forceRenderingOff = false;
        foreach (var canvas in canvases) if (canvas) canvas.enabled = true;
        hidden.Clear();
        canvases.Clear();
        closedFrame = Time.frameCount;
        held = null;
        closing = false;
        busy = false;
    }

    private void OnDestroy() => guide?.Restore();
    private void OnDisable() { if (busy) Restore(); }
}

// Keep discovery and read flags local to this view. No NPC interaction or deposit.
internal sealed class CatalogOwner : ICollectionViewBoardOwner, ICollectionViewBoardSection
{
    private readonly CatalogEntry[] entries;
    public int Count => entries.Length;
    public CatalogOwner()
    {
        var list = Resources.FindObjectsOfTypeAll<CollectableItemReelbugList>().FirstOrDefault();
        var items = list ? list.GetReelbugItems() :
            CollectableItemManager.Instance.GetAllCollectables().OfType<CollectableItemReelbug>();
        entries = items.Select(item => new CatalogEntry(item)).ToArray();
        if (entries.Length == 0) throw new InvalidOperationException("No reelbugs found.");
        Sections = new ICollectionViewBoardSection[] { this };
    }
    public IReadOnlyList<ICollectionViewBoardSection> Sections { get; }
    public bool HasGramaphone => false;
    public CollectableRelic GetPlayingRelic() => null;
    public void StopPlayingRelic() { }
    public void PlayOnGramaphone(CollectableRelic relic) { }
    public bool IsValidItemType(ICollectionViewerItem item) => item is CatalogEntry;
    public void DoNewItemDeposit(string name) { }
    public bool IsItemNew(ICollectionViewerItem item) => false;
    public LocalisedString GetHeading() => default;
    public bool IsActive => true;
    public bool ShowEmptySlots => true;
    public CollectionViewBoardItem.NotchTypes NotchType => (CollectionViewBoardItem.NotchTypes)1;
    public bool CheckIsListActive(ICollectionViewBoardOwner owner, bool check, Action<ICollectionViewerItem> emit)
    {
        foreach (var entry in entries) emit?.Invoke(entry);
        return true;
    }
}

internal sealed class CatalogEntry : ICollectionViewerItem
{
    private readonly ICollectionViewerItem source;
    private readonly bool caught;
    public CatalogEntry(CollectableItemReelbug item)
    {
        source = item;
        caught = source.IsVisibleInCollection() || item.CollectedAmount > 0;
        IsSeen = true;
    }
    public string name => source.name;
    public bool IsSeen { get; set; }
    public bool IsSeenOverridden => false;
    public bool IsSeenOverrideValue { get; set; }
    public bool CanDeposit => false;
    public string GetCollectionName() => source.GetCollectionName();
    public string GetCollectionDesc(bool full) => source.GetCollectionDesc(full);
    public Sprite GetCollectionIcon() => source.GetCollectionIcon();
    public bool IsListedInCollection() => source.IsListedInCollection();
    public bool IsListedInDeskCollection() => source.IsListedInDeskCollection();
    public bool IsVisibleInCollection() => caught;
    public bool IsRequiredInCollection() => source.IsRequiredInCollection();
    public Color HintColor => source.HintColor;
    public LocalisedString HintDescription => source.HintDescription;
}
