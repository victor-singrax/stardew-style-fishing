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

internal sealed partial class LinecasterCatalog : MonoBehaviour
{
    private static LinecasterCatalog instance;
    private static readonly AccessTools.FieldRef<InputHandler, HeroActions> Actions =
        AccessTools.FieldRefAccess<InputHandler, HeroActions>("inputActions");
    // Unity scans field types even when this component is never installed.
    private object asset;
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
    private CatalogOwner catalog;
    private CatalogLureIcons lureIcons;
    private TMProOld.TMP_Text revealLabel;
    private string revealCaption, spotsCaption;
    private TMProOld.TMP_Text spotsLabel;
    private static readonly System.Reflection.MethodInfo RefreshSelection =
        AccessTools.Method(typeof(CollectionViewBoard), "SetDisplay", new[] { typeof(InventoryItemSelectable) });
    private GameObject root;
    private bool busy;
    private int closedFrame = -1;
    private readonly List<Renderer> hidden = new();
    private readonly List<Canvas> canvases = new();

    internal void Install(Harmony harmony, ManualLogSource logger)
    {
        log = logger;
        asset = ManagedAsset<GameObject>.FromSceneAsset("Bay_Mansion_Interior", "Collection View Board");
        harmony.Patch(AccessTools.Method(typeof(InventoryItemToolManager), "SetDisplay", new[] { typeof(InventoryItemSelectable) }),
            postfix: new HarmonyMethod(typeof(LinecasterCatalog), nameof(Display)));
        harmony.Patch(AccessTools.Method(typeof(InventoryPaneInput), "Update"),
            prefix: new HarmonyMethod(typeof(LinecasterCatalog), nameof(AllowInput)));
        harmony.Patch(AccessTools.Method(typeof(HutongGames.PlayMaker.Actions.ListenForInventoryShortcut), "OnUpdate"),
            prefix: new HarmonyMethod(typeof(LinecasterCatalog), nameof(AllowPaneSwitch)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(InputHandler), "PauseAllowed"),
            prefix: new HarmonyMethod(typeof(LinecasterCatalog), nameof(AllowPause)));
        foreach (var method in new[] { "OpenAnimation", "CloseAnimation" })
            harmony.Patch(AccessTools.Method(typeof(InventoryPaneStandalone), method),
                postfix: new HarmonyMethod(typeof(LinecasterCatalog), nameof(UseMenuClock)));
        harmony.Patch(RefreshSelection, postfix: new HarmonyMethod(typeof(LinecasterCatalog), nameof(ShowRevealHint)));
        instance = this;
        try { InstallTab(harmony); }
        catch (Exception ex) { log.LogWarning("Fishing tab unavailable: " + ex); }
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
                    combinedUse = originalUse + "    ·    Catalog [Pause/F6]";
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
            text.text = "Reelbug Catalog  [Pause / F6]";
            clone.AlphaSelf = 1f;
        }
        if (prompt) prompt.SetActive(show);
    }

    private bool Selected => tools && tools.isActiveAndEnabled && pane && pane.IsPaneActive &&
        PlayerData.instance.isInventoryOpen && IsLinecaster(tools.CurrentSelected);

    private static bool Pressed()
    {
        var gm = GameManager.SilentInstance;
        return Input.GetKeyDown(KeyCode.F6) || (gm && gm.inputHandler && Actions(gm.inputHandler).Pause.WasPressed);
    }

    private static bool AllowPaneSwitch() => (instance && instance.fromTab) || AllowShortcut();

    private static bool AllowShortcut() => !instance || !FishingDiagnostics.CatalogEnabled || !(instance.busy ||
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

    private static void ShowRevealHint(CollectionViewBoard __instance, InventoryItemSelectable __0)
    {
        if (!instance || instance.board != __instance || __0 is not CollectionViewBoardItem cell ||
            cell.Item is not CatalogEntry entry || entry.IsVisibleInCollection()) return;
        var text = Traverse.Create(__instance).Field("descriptionText").GetValue<TMProOld.TextMeshPro>();
        if (!text) return;
        string hint = entry.HintDescription.IsEmpty ? "" : (string)entry.HintDescription;
        text.text = hint;
        if (instance.catalog.SpotsRevealed)
            text.text = string.IsNullOrEmpty(hint) ? entry.Spots.TrimStart() : hint + entry.Spots;
    }

    private void InstallRevealPrompt()
    {
        UpdateRevealCaption();
        var confirm = board.transform.Find("Container/Action Confirm");
        var cancel = board.transform.Find("Container/Action Cancel");
        if (!confirm || !cancel) return;
        var center = (confirm.localPosition + cancel.localPosition) * 0.5f;
        TMProOld.TMP_Text AddPrompt(string name, Platform.MenuActions action, float offset)
        {
            var copy = Instantiate(confirm, confirm.parent, false);
            copy.name = name;
            copy.localPosition = center + Vector3.right * offset;
            copy.gameObject.SetActive(false);
            var icon = copy.GetComponentInChildren<MenuButtonIcon>(true);
            var label = copy.Find("Text")?.GetComponent<TMProOld.TMP_Text>();
            if (!icon || !label) { Destroy(copy.gameObject); return null; }
            Traverse.Create(icon).Field("menuAction").SetValue(action);
            var localized = label.GetComponent<SetTextMeshProGameText>();
            if (localized) localized.enabled = false;
            label.enableWordWrapping = false;
            copy.gameObject.SetActive(true);
            return label;
        }
        confirm.localPosition = center + Vector3.left * (catalog.HasMissing ? 6f : 4f);
        cancel.localPosition = center + Vector3.right * (catalog.HasMissing ? 6.2f : 4.2f);
        spotsLabel = AddPrompt("Action Spots", Platform.MenuActions.Extra, catalog.HasMissing ? -2.85f : -1f);
        if (catalog.HasMissing)
            revealLabel = AddPrompt("Action Fish", Platform.MenuActions.Super, 2.35f);
        UpdateRevealCaption();
    }

    private void UpdateRevealCaption()
    {
        bool pt = FishingMenuPortuguese.Active;
        string Action(bool visible) => pt ? (visible ? "Ocultar " : "Revelar ") : (visible ? "Hide " : "Reveal ");
        spotsCaption = Action(catalog.SpotsRevealed) + (pt ? "locais" : "fishing spots");
        revealCaption = Action(catalog.Revealed) + (pt ? "peixes" : "fish");
        if (spotsLabel) spotsLabel.text = spotsCaption;
        if (revealLabel) revealLabel.text = revealCaption;
    }

    private void LateUpdate()
    {
        lureIcons?.Refresh(board && !closing && board.CurrentSelected is CollectionViewBoardItem cell &&
            cell.Item is CatalogEntry && catalog.SpotsRevealed);
        if (spotsLabel && spotsLabel.text != spotsCaption) spotsLabel.text = spotsCaption;
        // The cloned localization component may refresh its original caption on enable.
        if (revealLabel && revealLabel.text != revealCaption) revealLabel.text = revealCaption;
    }

    private void ToggleReveal(bool locations)
    {
        // Keep the original cells, selection, scroll position and empty rings.
        if (locations) catalog.SpotsRevealed = !catalog.SpotsRevealed;
        else catalog.Revealed = !catalog.Revealed;
        UpdateRevealCaption();
        foreach (var cell in board.GetComponentsInChildren<CollectionViewBoardItem>(true))
        {
            if (cell.Item is not CatalogEntry entry || entry.Caught) continue;
            var icon = Traverse.Create(cell).Field("itemIcon").GetValue<NestedFadeGroupSpriteRenderer>();
            if (!icon) continue;
            if (catalog.Revealed) icon.Sprite = entry.GetCollectionIcon();
            icon.AlphaSelf = catalog.Revealed ? 0.58f : 0f;
        }
        if (board.CurrentSelected)
            RefreshSelection.Invoke(board, new object[] { board.CurrentSelected });
    }

    private void Navigate()
    {
        var actions = Actions(GameManager.SilentInstance.inputHandler);
        if (Pressed() || actions.MenuCancel.WasPressed || Input.GetKeyDown(KeyCode.Escape))
        {
            if (fromTab) { ReturnToTools(); return; }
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
        if (actions.MenuExtra.WasPressed || Input.GetKeyDown(KeyCode.F7))
        {
            ToggleReveal(true);
            return;
        }
        if (catalog.HasMissing && (actions.MenuSuper.WasPressed || Input.GetKeyDown(KeyCode.F9)))
        {
            ToggleReveal(false);
            return;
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
        if (instance != this) return;
        bool active = tab && tab.IsPaneActive && PlayerData.instance.isInventoryOpen && FishingDiagnostics.CatalogEnabled;
        if (!active) attempted = false;
        if (!FishingDiagnostics.CatalogEnabled || (busy && fromTab && !active))
        {
            if (busy) { StopAllCoroutines(); Restore(); }
            return;
        }
        if (!busy)
        {
            if (active && !attempted)
            {
                attempted = fromTab = true;
                StartCoroutine(Open());
            }
            else if (!active && closedFrame != Time.frameCount && Selected && Pressed()) StartCoroutine(Open());
            return;
        }
        if (!fromTab && !Selected) { StopAllCoroutines(); Restore(); }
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
            var owner = catalog = new CatalogOwner();
            board.UpdateList(owner);
            var caster = fromTab ? linecaster : (tools.CurrentSelected as InventoryItemToolBase)?.ItemData as ToolItemCycleState;
            if (caster) lureIcons = new CatalogLureIcons(board, caster);
            board.BoardClosed += Restore;
            if (!fromTab)
            {
                foreach (var renderer in tools.GetComponentsInChildren<Renderer>(true))
                    if (!renderer.forceRenderingOff) { hidden.Add(renderer); renderer.forceRenderingOff = true; }
                foreach (var canvas in tools.GetComponentsInChildren<Canvas>(true))
                    if (canvas.enabled) { canvases.Add(canvas); canvas.enabled = false; }
            }
            transitionDeadline = Time.unscaledTime + 0.75f;
            InstallRevealPrompt();
            board.OpenBoard();
            opened = true;
            if (FishingDiagnostics.DiagnosticsEnabled) log.LogInfo($"Opened the mansion catalog with {owner.Count} reelbugs.");
        }
        finally
        {
            if (!opened)
            {
                bool returnToTools = fromTab && tab && tab.IsPaneActive;
                Restore();
                if (returnToTools) ReturnToTools();
            }
        }
    }

    private void Restore()
    {
        if (board)
        {
            if (FishingDiagnostics.DiagnosticsEnabled) log.LogDebug("Closed catalog.");
            board.BoardClosed -= Restore;
        }
        if (root) { root.SetActive(false); Destroy(root); }
        root = null;
        lureIcons = null;
        board = null;
        catalog = null;
        revealLabel = spotsLabel = null;
        fromTab = false;
        foreach (var renderer in hidden) if (renderer) renderer.forceRenderingOff = false;
        foreach (var canvas in canvases) if (canvas) canvas.enabled = true;
        hidden.Clear();
        canvases.Clear();
        closedFrame = Time.frameCount;
        held = null;
        closing = false;
        busy = false;
    }

    private void OnDisable() { if (busy) Restore(); }
}

// Keep discovery and read flags local to this view. No NPC interaction or deposit.
internal sealed class CatalogOwner : ICollectionViewBoardOwner, ICollectionViewBoardSection
{
    private readonly CatalogEntry[] entries;
    public int Count => entries.Length;
    internal bool Revealed { get; set; }
    internal bool HasMissing { get; }
    internal bool SpotsRevealed { get; set; }
    internal int CaughtCount => entries.Count(e => e.Caught);
    public CatalogOwner()
    {
        var list = Resources.FindObjectsOfTypeAll<CollectableItemReelbugList>().FirstOrDefault();
        var items = list ? list.GetReelbugItems() :
            CollectableItemManager.Instance.GetAllCollectables().OfType<CollectableItemReelbug>();
        var lures = new Dictionary<string, Reelbug.LureTypes>();
        var fish = GlobalSettings.Reelbugs.GetAllReelbugs();
        if (fish != null)
            foreach (var species in fish)
            {
                var collectible = species ? species.GetCollectibleReelbug() : null;
                if (collectible) lures[collectible.name] = species.GetRequiredLureType();
            }
        entries = items.Select(item => new CatalogEntry(item, this,
            lures.TryGetValue(item.name, out var lure) ? lure : Reelbug.LureTypes.None)).ToArray();
        HasMissing = entries.Any(e => !e.Caught);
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
    private readonly CatalogOwner owner;
    internal bool Caught { get; }
    private string spots;
    internal string Spots => spots ??= FishingSpots.Describe(name, required);
    private readonly Reelbug.LureTypes required;
    public CatalogEntry(CollectableItemReelbug item, CatalogOwner catalog, Reelbug.LureTypes lure)
    {
        source = item;
        owner = catalog;
        required = lure;
        Caught = source.IsVisibleInCollection() || item.CollectedAmount > 0;
        IsSeen = true;
    }
    public string name => source.name;
    public bool IsSeen { get; set; }
    public bool IsSeenOverridden => false;
    public bool IsSeenOverrideValue { get; set; }
    public bool CanDeposit => false;
    public string GetCollectionName() => source.GetCollectionName();
    public string GetCollectionDesc(bool full)
    {
        if (!IsVisibleInCollection()) return "";
        string status = Caught ? "" : "<size=80%><color=#EACB91>" +
            (FishingMenuPortuguese.Active ? "Ainda não capturado" : "Not caught yet") + "</color></size>\n";
        return status + source.GetCollectionDesc(full) + (owner.SpotsRevealed ? Spots : "");
    }
    public Sprite GetCollectionIcon() => source.GetCollectionIcon();
    public bool IsListedInCollection() => source.IsListedInCollection();
    public bool IsListedInDeskCollection() => source.IsListedInDeskCollection();
    public bool IsVisibleInCollection() => Caught || owner.Revealed;
    public bool IsRequiredInCollection() => source.IsRequiredInCollection();
    public Color HintColor => source.HintColor;
    public LocalisedString HintDescription => source.HintDescription;
}
