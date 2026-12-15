using BepInEx.Logging;
using HarmonyLib;
using HutongGames.PlayMaker;
using UnityEngine;

namespace StardewStyleFishing;

public sealed partial class FishingMinigame : MonoBehaviour
{
    private const string MinigameState = "Stardew-Style Fishing Minigame";
    private FishingSettings settings;
    private SpeciesProfile profile;
    private readonly System.Random movementSeeds = new();
    private FishMotion fishMotion;
    private readonly System.Random treasureRng = new();
    private TreasureRound chest;
    private Texture2D chestIcon;
    private (Color Window, Color Track) hudColors;
    private Reelbug.LureTypes activeLure;
    private Texture2D halo;
    private float halfBar;
    private float gain;
    private float loss;
    private GameObject selectedLure;
    private ReelbugGroup selectedWater;
    private Reelbug selectedReelbug;
    private static FishingMinigame instance;
    private static readonly AccessTools.FieldRef<InputHandler, HeroActions> InputActions =
        AccessTools.FieldRefAccess<InputHandler, HeroActions>("inputActions");

    private static readonly System.Action<Fsm, FsmState> SetActiveState =
        (System.Action<Fsm, FsmState>)AccessTools.PropertySetter(typeof(Fsm), "ActiveState")
            .CreateDelegate(typeof(System.Action<Fsm, FsmState>));

    private ManualLogSource log;
    private Fsm fishing;
    private Fsm wonLure;
    private string[] practiceNames;
    private int practiceIndex;
    private int practiceRating;
    private float nextDigitDeadline;
    private bool practiceOpen;
    private bool practicing;
    private string practiceResult = "";
    private float alignedSeconds;
    private Fsm pendingWait;
    private Texture2D frameTexture;
    private Texture2D windowTexture;
    private Texture2D areaWindow;
    private GUIStyle practiceStyle, perfectStyle;
    private Texture2D clippedWindow;
    private Color32[] classicPixels, regionalPixels, clippedPixels;
    private int[] firstRow, lastRow;
    private int cachedTop = -1, cachedHeight;
    private bool cachedRegional;
    private Texture2D reelbugTexture;
    private Texture2D lavaIcon;
    private Texture2D lifebloodIcon;
    private Fsm pendingHook;
    private Sprite speciesIcon;
    private RenderTexture iconSurface;
    private Material iconMaterial;
    private Texture activeIcon;
    private Texture2D glintTexture;
    private PerfectCatch perfect;
    private float exitDuration;
    private bool perfectWin;
    private float exitRemaining;
    private float alignmentLight;
    private float elapsed;
    private float bar;
    private BarMotion barMotion;
    private float fish;
    private float progress;

    internal void Install(Harmony harmony, ManualLogSource logger, FishingSettings options)
    {
        log = logger;
        chestIcon = LoadArt("Treasure");
        frameTexture = LoadArt("Frame");
        windowTexture = LoadArt("Window");
        areaWindow = CreateWindowMask(windowTexture);
        PrepareWindowClip();
        reelbugTexture = LoadArt("Reelbug");
        lavaIcon = LoadArt("ReelbugLava");
        lifebloodIcon = LoadArt("ReelbugLifeblood");
        glintTexture = LoadArt("Glint");
        halo = CreateHalo();
        Configure(options);
        instance = this;
        InstallFeedback(harmony);
        var method = AccessTools.Method(typeof(Fsm), "EnterState", new[] { typeof(FsmState) });
        harmony.Patch(method, prefix: new HarmonyMethod(typeof(FishingMinigame), nameof(OnEnterState)));
        if (options.Diagnostics) logger.LogInfo("Fishing minigame hook installed.");
    }

    internal void Configure(FishingSettings options)
    {
        preview = null;
        settings = options;
        perfect?.Destroy();
        perfect = new PerfectCatch(gameObject, settings, log);
        fishing = pendingHook = hookedLure = wonLure = null;
        pulseLength = 0f;
        selectedLure = null;
        selectedReelbug = null;
        selectedWater = null;
        practiceNames = null;
        practiceOpen = practicing = false;
        exitRemaining = 0f;
    }

    private static void OnEnterState(Fsm __instance, ref FsmState __0)
    {
        if (instance.settings.Diagnostics) FishingDiagnostics.LogFishingState(__instance, __0);
        var state = __0?.Name;
        // Lures are pooled. A win belongs to one cast, even if the same lure rolls the same species again.
        if (instance.wonLure == __instance && state is "Init" or "Recycle" or "Wait Start" or "Hooked" or "Hook Fail")
            instance.wonLure = null;
        if (state != "Set Reelbug" && state != "Hooked" && state != "Attack" && state != "Wait Start" && state != "Wait For Reelbug")
            return;
        if (__instance.Name != "Control" || !__instance.Owner ||
            !__instance.Owner.name.StartsWith("Linecaster Lure", System.StringComparison.Ordinal))
            return;

        if (state == "Set Reelbug")
        {
            // REEL also reaches this state on an empty pull. The selected reelbug is only
            // a candidate until Attack Win marks it as hooked. Mirror the native BoolTest
            // before bypassing the state's actions, and consume our win before Collect.
            bool wonThisCast = instance.wonLure == __instance;
            if (wonThisCast) instance.wonLure = null;
            if (!instance.settings.FishDirectToInventory || IsSnagged(__instance))
                return;
            if (__instance.Variables.FindFsmBool("Reelbug Hooked")?.Value != true ||
                (instance.settings.EnableMinigame && !wonThisCast))
            {
                if (instance.settings.Diagnostics)
                    instance.log.LogInfo("No confirmed catch for this pull. Leaving retrieval to the game.");
                return;
            }
            if (__instance.GetState("Recycle") is not FsmState recycle) return;
            var fish = instance.GetCurrentReelbug(__instance);
            var item = fish ? fish.GetCollectibleReelbug() : null;
            if (item)
            {
                item.Collect(1, true);
                SetActiveState(__instance, recycle);
                __0 = recycle;
            }
            return;
        }

        if (state == "Hooked")
        {
            if (instance.settings.EnableMinigame && instance.UsesPulseWindow &&
                !IsSnagged(__instance) && !instance.ShouldSkipJunk(__instance))
            {
                instance.hookedLure = __instance;
                instance.Pulse(0.105f, 0.68f, 0.18f);
            }
            // Let the lure finish its bite effects before sending the normal pull event.
            if (instance.settings.EnableMinigame && instance.settings.AutoHook &&
                !instance.ShouldSkipJunk(__instance))
                instance.pendingHook = __instance;
            return;
        }
        if (state != "Attack")
        {
            if (instance.settings.BiteWaitMultiplier != 1f)
                instance.AdjustWait(__instance, state);
            return;
        }
        if (!instance.settings.EnableMinigame || instance.fishing == __instance)
            return;

        // The lure also handles snagged quest items. Keep their original interaction.
        if (IsSnagged(__instance))
        {
            if (instance.settings.Diagnostics) instance.log.LogInfo("Keeping vanilla reeling for a snagged item.");
            return;
        }

        if (__instance.GetState("Attack Win") == null || __instance.GetState("Hook Fail") == null)
        {
            instance.log.LogWarning("Fishing minigame skipped: missing catch or escape state.");
            return;
        }

        if (instance.ShouldSkipJunk(__instance))
        {
            // Use the game's Attack actions to finish the pull and notify Hornet.
            // The vanilla hit consumes one point of Attack HP.
            var attackHp = __instance.Variables.FindFsmInt("Attack HP");
            if (attackHp != null)
                attackHp.Value = 1;
            return;
        }

        var manager = GameManager.SilentInstance;
        if (!manager || !manager.inputHandler)
        {
            instance.log.LogWarning("Fishing minigame skipped: player input unavailable.");
            return;
        }

        var minigame = new FsmState(__instance) { Name = MinigameState };
        minigame.Actions = System.Array.Empty<FsmStateAction>();
        SetActiveState(__instance, minigame);
        __0 = minigame;
        instance.StartRound(__instance);
    }

    private void AdjustWait(Fsm lure, string state)
    {
        // Wait Start rolls the delay. False nibbles return to Wait For Reelbug
        // with the remaining time, so scale only the first entry after each roll.
        if (state == "Wait Start")
        {
            pendingWait = lure;
            return;
        }
        if (pendingWait != lure)
            return;

        pendingWait = null;
        var wait = lure.Variables.FindFsmFloat("Wait Time");
        if (wait == null || wait.Value <= 0f)
            return;

        var original = wait.Value;
        wait.Value = original * settings.BiteWaitMultiplier;
        if (settings.Diagnostics)
            log.LogInfo($"Linecaster wait adjusted from {original:F2}s to {wait.Value:F2}s.");
    }

    internal static void RememberSelection(GameObject lure, Reelbug candidate, ReelbugGroup water)
    {
        if (!instance)
            return;
        instance.selectedLure = lure;
        instance.selectedWater = water;
        instance.selectedReelbug = candidate;
    }

    private bool ShouldSkipJunk(Fsm lure) =>
        settings.SkipJunkMinigame && FishingDiagnostics.IsJunk(GetCurrentReelbug(lure));

    private static bool IsSnagged(Fsm fsm) =>
        fsm.Variables.FindFsmBool("Send Snagged Item Events")?.Value == true;

    private Reelbug GetCurrentReelbug(Fsm fsm)
    {
        // Read the final selection after lure retries, including rolls for junk.
        var reelbug = fsm.Variables.FindFsmObject("Reelbug Reference")?.Value as Reelbug;
        if (!reelbug && selectedLure == fsm.Owner.gameObject)
            reelbug = selectedReelbug;
        return reelbug;
    }

    private SpeciesProfile ResolveProfile(Reelbug reelbug)
    {
        selectedLure = null;
        selectedReelbug = null;

        SetSpeciesIcon(reelbug);
        if (settings.Mode == FishingMode.Classic)
            return null;
        if (!reelbug)
        {
            log.LogWarning("No reelbug reference for this cast. Using classic movement.");
            return null;
        }

        var result = SpeciesProfile.Find(reelbug.name);
        if (result == null && !reelbug.name.StartsWith("Junk", System.StringComparison.Ordinal))
            log.LogWarning("Unknown reelbug. Using classic movement.");
        return result;
    }

    private void SetSpeciesIcon(Reelbug fish)
    {
        var item = settings.ShowReelbugIcon && fish ? fish.GetCollectibleReelbug() : null;
        speciesIcon = item ? item.GetCollectionIcon() : null;
        if (settings.Diagnostics && settings.ShowReelbugIcon && fish)
            log.LogDebug($"Marker for {fish.name}: {(speciesIcon ? speciesIcon.name : "default")}");
    }

    // The inventory atlas packs sprites tightly. Use the original triangles and UVs
    // so adjacent sprites never bleed into the marker, even on flipped entries.
    private void RenderSpeciesIcon()
    {
        if (!iconMaterial)
        {
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
            if (!shader) return;
            iconMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        if (!iconSurface)
            iconSurface = new RenderTexture(160, 160, 0, RenderTextureFormat.ARGB32)
                { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };

        var vertices = speciesIcon.vertices;
        var uv = speciesIcon.uv;
        var indices = speciesIcon.triangles;
        var bounds = speciesIcon.bounds;
        var center = (Vector2)bounds.center;
        float scale = 0.98f / Mathf.Max(bounds.size.x, bounds.size.y);
        var previous = RenderTexture.active;
        GL.PushMatrix();
        try
        {
            RenderTexture.active = iconSurface;
            GL.Clear(true, true, Color.clear);
            GL.LoadOrtho();
            iconMaterial.mainTexture = speciesIcon.texture;
            if (!iconMaterial.SetPass(0)) return;
            GL.Begin(GL.TRIANGLES);
            GL.Color(Color.white);
            foreach (int i in indices)
            {
                var point = (vertices[i] - center) * scale;
                GL.TexCoord2(uv[i].x, uv[i].y);
                GL.Vertex3(0.5f + point.x, 0.5f + point.y, 0f);
            }
            GL.End();
            activeIcon = iconSurface;
        }
        finally
        {
            GL.PopMatrix();
            RenderTexture.active = previous;
        }
    }

    private void StartRound(Fsm fsm)
    {
        var water = selectedLure == fsm.Owner.gameObject ? selectedWater : null;
        selectedWater = null;
        wonLure = null;
        fishing = fsm;
        var reelbug = GetCurrentReelbug(fsm);
        var target = ResolveProfile(reelbug);
        InitializeRound(target, water);
        chest.Start(settings.Treasure, treasureRng, reelbug && reelbug.GetCollectibleReelbug(),
            false, target?.Rating ?? 0);
    }

    private void InitializeRound(SpeciesProfile target, ReelbugGroup water)
    {
        activeLure = (Reelbug.LureTypes)PlayerData.instance.LinecasterToolState;
        activeIcon = activeLure switch
        {
            Reelbug.LureTypes.Lava when settings.LureIcons => lavaIcon,
            Reelbug.LureTypes.Lifeblood when settings.LureIcons => lifebloodIcon,
            _ => reelbugTexture
        };
        if (speciesIcon && speciesIcon.texture)
        {
            try { RenderSpeciesIcon(); }
            catch (System.Exception ex) { log.LogWarning($"Could not render {speciesIcon.name}: {ex.Message}"); }
        }
        hudColors = settings.GetHudColors(water);
        profile = target;
        fishMotion = profile != null && settings.Movement == FishMovement.Dynamic
            ? new FishMotion(profile, movementSeeds.Next(), settings.MovementSpeed) : null;
        (halfBar, gain, loss) = settings.Rates(profile);
        exitRemaining = 0f;
        alignmentLight = 1f;
        elapsed = 0f;
        barMotion = default;
        bar = Mathf.Clamp(settings.BarStart, halfBar, 1f - halfBar);
        fish = 0.5f;
        progress = settings.Start;
        perfectWin = false;
        perfect.Reset();
        if (settings.Diagnostics && !practicing) log.LogInfo(profile == null ? "Classic round started." : "Species round started.");
    }

    private void UpdatePractice()
    {
        if (Input.GetKeyDown(KeyCode.F8))
        {
            practiceOpen = !practiceOpen;
            nextDigitDeadline = 0f;
            practicing = false;
            practiceResult = "";
            exitRemaining = 0f;
            if (practiceNames == null)
            {
                practiceNames = SpeciesProfile.NamesByRating();
                practiceIndex = System.Array.FindIndex(practiceNames, name => SpeciesProfile.Find(name).Rating >= 50);
                practiceIndex = Mathf.Max(0, practiceIndex);
                practiceRating = SpeciesProfile.Find(practiceNames[practiceIndex]).Rating;
            }
        }
        if (!practiceOpen) return;

        int step = Input.GetKeyDown(KeyCode.PageUp) ? 1 : Input.GetKeyDown(KeyCode.PageDown) ? -1 : 0;
        int delta = Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus) ? 1 :
            Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus) ? -1 : 0;
        int digit = -1;
        for (int i = 0; i <= 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i))
                digit = i;
        }
        if (step != 0 || delta != 0 || digit >= 0 || Input.GetKeyDown(KeyCode.Home))
        {
            practiceIndex = (practiceIndex + step + practiceNames.Length) % practiceNames.Length;
            int amount = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 10 : 1;
            if (digit >= 0)
            {
                int prefix = Time.unscaledTime < nextDigitDeadline ? practiceRating : 0;
                practiceRating = Mathf.Min(100, prefix * 10 + digit);
                nextDigitDeadline = Time.unscaledTime + 1f;
            }
            else
            {
                nextDigitDeadline = 0f;
                practiceRating = delta == 0 ? SpeciesProfile.Find(practiceNames[practiceIndex]).Rating :
                    Mathf.Clamp(practiceRating + delta * amount, 0, 100);
            }
            practicing = false;
            exitRemaining = 0f;
            practiceResult = "";
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            practicing = true;
            alignedSeconds = 0f;
            practiceResult = "";
            speciesIcon = null;
            if (settings.ShowReelbugIcon)
                foreach (var fish in GlobalSettings.Reelbugs.GetAllReelbugs())
                    if (fish && fish.name == practiceNames[practiceIndex])
                    {
                        SetSpeciesIcon(fish);
                        break;
                    }
            InitializeRound(SpeciesProfile.Find(practiceNames[practiceIndex]).WithRating(practiceRating), null);
            chest.Start(settings.Treasure, treasureRng, true, true, practiceRating);
        }
        if (practicing)
        {
            bool held = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.F) ||
                InControl.InputManager.ActiveDevice.RightBumper.IsPressed ||
                InControl.InputManager.ActiveDevice.Action1.IsPressed;
            AdvanceRound(Time.unscaledDeltaTime, held);
        }
        else exitRemaining = Mathf.Max(0f, exitRemaining - Time.unscaledDeltaTime);
    }

    private void Update()
    {
        var manager = GameManager.SilentInstance;
        if (hookedLure != null && (!hookedLure.Owner || !hookedLure.Owner.isActiveAndEnabled ||
            hookedLure.ActiveStateName != "Hooked"))
            hookedLure = null;
        if (pendingHook != null && manager && !manager.IsGamePaused())
        {
            var lure = pendingHook;
            pendingHook = null;
            if (fishing == null && lure.Owner && lure.Owner.isActiveAndEnabled &&
                lure.ActiveStateName == "Hooked" &&
                !IsSnagged(lure))
                lure.Event("ATTACK");
        }
        if (settings.PracticeMode && manager && manager.IsGamePaused() && fishing == null)
        {
            if (practiceOpen || (Input.GetKeyDown(KeyCode.F8) && manager.IsGameplayScene()))
                UpdatePractice();
            return;
        }
        if (practiceOpen)
        {
            practiceOpen = false;
            practicing = false;
            exitRemaining = 0f;
        }
        if (fishing == null)
        {
            if (exitRemaining > 0f)
                exitRemaining = Mathf.Max(0f, exitRemaining - Time.deltaTime);
            return;
        }

        if (!fishing.Owner || !fishing.Owner.isActiveAndEnabled || fishing.ActiveStateName != MinigameState)
        {
            if (settings.Diagnostics) log.LogInfo($"Fishing interrupted by the game after {elapsed:F1}s at {progress:P0} progress (state: {fishing.ActiveStateName}).");
            fishing = null;
            return;
        }

        if (!manager || !manager.inputHandler || manager.IsGamePaused())
            return;

        var actions = InputActions(manager.inputHandler);
        var held = actions.Cast.IsPressed
            || actions.QuickCast.IsPressed
            || InControl.InputManager.ActiveDevice.Action1.IsPressed
            || Input.GetKey(KeyCode.Space);
        AdvanceRound(Time.deltaTime, held);
    }

    private void AdvanceRound(float dt, bool held)
    {
        elapsed += dt;
        bar = barMotion.Advance(bar, halfBar, dt, held, settings);
        float time = elapsed * settings.MovementSpeed;
        fish = fishMotion?.Position(time) ?? profile?.Position(time) ?? Mathf.Clamp01(0.5f +
            settings.Amplitude * Mathf.Sin(time * settings.Frequency) +
            settings.Ripple * Mathf.Sin(time * settings.RippleFrequency));
        var aligned = OnFish;
        alignmentLight = Mathf.MoveTowards(alignmentLight, aligned ? 1f : 0f, settings.LightTime > 0 ? dt / settings.LightTime : 1f);
        float charging = chest.Advance(elapsed, dt, bar, halfBar);
        if (charging > 0f) perfect.Track(true, elapsed, charging);
        perfect.Track(aligned, elapsed, dt - charging);
        if (practicing && aligned) alignedSeconds += dt;
        var rate = aligned ? gain : -loss;
        progress = Mathf.Clamp01(progress + rate * dt);
        if (progress is > 0f and < 1f)
            return;

        // Let the game resolve the catch immediately while the HUD fades independently.
        var won = progress >= 1f;
        perfectWin = won && perfect.Eligible;
        exitDuration = perfectWin ? Mathf.Max(0.9f, settings.FadeOut) : settings.FadeOut;
        exitRemaining = exitDuration;
        if (perfectWin)
            perfect.Celebrate(practicing);
        if (practicing)
        {
            practicing = false;
            var result = perfectWin && settings.ShowPerfectText ? FishingMenuPortuguese.Text("Perfect!") : won ? "Caught" : "Escaped";
            practiceResult = $"{result}   {elapsed:F1}s   {alignedSeconds / elapsed:P0} on target";
            if (settings.Diagnostics) log.LogInfo($"Practice {practiceNames[practiceIndex]} ({practiceRating}): {practiceResult}");
            return;
        }
        if (UsesPulseWindow)
        {
            if (won) Pulse(0.16f, 0.52f, 0.65f);
            else Pulse(0.085f, 0.08f, 0.46f);
        }
        var fsm = fishing;
        fishing = null;
        if (settings.Diagnostics) log.LogInfo(won ? $"Catch meter filled after {elapsed:F1}s." : $"Catch meter emptied after {elapsed:F1}s.");
        var loot = chest.Finish(won, treasureRng);
        // SetState can synchronously send REEL back to the lure.
        wonLure = won && settings.FishDirectToInventory ? fsm : null;
        fsm.SetState(won ? "Attack Win" : "Hook Fail");
        if (loot.Amount > 0)
        {
            if (loot.Shards) CurrencyManager.AddShards(loot.Amount);
            else CurrencyManager.AddGeo(loot.Amount);
        }
    }

    private void OnGUI()
    {
        if (preview != null)
        {
            if (Event.current.type == EventType.Repaint && GameManager.SilentInstance && GameManager.SilentInstance.IsMenuScene())
                DrawPreview();
            return;
        }
        if ((!practiceOpen && fishing == null && exitRemaining <= 0f) ||
            Event.current.type != EventType.Repaint || !GameManager.SilentInstance)
            return;
        if (practiceOpen && GameManager.SilentInstance.IsGamePaused())
        {
            var oldColor = GUI.color;
            GUI.color = new Color(0.015f, 0.025f, 0.05f, 0.95f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            var style = practiceStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
            style.fontSize = Mathf.Max(10, Mathf.RoundToInt(Mathf.Min(Screen.width / 90f, Screen.height / 48f)));
            string name = practiceNames[practiceIndex];
            string status = practicing ? $"{elapsed:F1}s    {progress:P0} progress" : practiceResult;
            GUI.Label(new Rect(Screen.width * 0.04f, 0, Screen.width * 0.36f, Screen.height),
                $"FISHING PRACTICE   /   {practiceIndex + 1} of {practiceNames.Length}\n\n" +
                $"{name}   ·   Rating {practiceRating}\n{status}\n\n" +
                "PgUp / PgDn    Change species\nType rating    0 to 100\n+ / -    Rating   (Shift for 10)\nHome    Restore species rating\n\n" +
                "R    Start / retry\nSpace / F / RB / A    Raise bar\nF8    Close", style);
            GUI.color = oldColor;
            if (!practicing && exitRemaining <= 0f) return;
        }
        else if (GameManager.SilentInstance.IsGamePaused() || (fishing == null && exitRemaining <= 0f))
            return;

        var entrance = settings.FadeIn > 0 ? Mathf.SmoothStep(0f, 1f, elapsed / settings.FadeIn) : 1f;
        var exit = fishing == null && !practicing ? 1f - exitRemaining / exitDuration : 0f;
        var won = progress >= 1f;
        var pulse = Mathf.Sin(exit * Mathf.PI);
        var fadeTime = perfectWin ? Mathf.InverseLerp(0.45f, 1f, exit) : exit;
        var fade = settings.Opacity * entrance * (1f - Mathf.SmoothStep(0f, 1f, fadeTime));
        var scale = Mathf.Min(Screen.height / 1080f, Screen.width / 900f);
        scale *= settings.Scale * Mathf.Lerp(settings.EntryScale, 1f, entrance);
        // Reserve the title throughout the round so a perfect catch never shifts the frame.
        float headroom = settings.PerfectEnabled && settings.ShowPerfectText ? 54f : 0f;
        scale = Mathf.Min(scale, Screen.height / (520f + headroom));
        var drift = settings.EntryDrift * (1f - entrance) + (won ? settings.WinDrift : settings.EscapeDrift) * exit;
        var origin = new Vector2(Mathf.Clamp(Screen.width * settings.Horizontal - 70f * scale, 0, Screen.width - 160f * scale),
            Mathf.Clamp(Screen.height * settings.Vertical + (drift - 260f) * scale, headroom * scale, Screen.height - 520f * scale));
        var previous = GUI.color;

        void Draw(Texture texture, Rect bounds, Color tint, float radius = 0f)
        {
            tint.a *= fade;
            GUI.color = radius > 0f ? Color.white : tint;
            var rect = new Rect(origin + bounds.position * scale, bounds.size * scale);
            if (radius > 0f)
                GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true, 0f, tint, 0f, radius * scale);
            else
                GUI.DrawTexture(rect, texture);
        }

        try
        {
            Draw(frameTexture, new Rect(0, 0, 160, 520), settings.FrameTint);
            bool regional = hudColors.Track.a > 0f;
            if (regional)
                Draw(Texture2D.whiteTexture, new Rect(41, 68, 58, 385), hudColors.Track, 15f);
            const float trackLength = 360f;
            const float bottom = 440f;
            var barHeight = trackLength * 2f * halfBar;
            var barTop = bottom - (bar + halfBar) * trackLength;
            var fishCenter = bottom - fish * trackLength;
            var fillHeight = progress * trackLength;
            var dim = settings.DimTint;
            dim.a = settings.DimOpacity;
            var inactive = regional ? new Color(0.82f, 0.82f, 0.82f, dim.a) : dim;
            var windowTint = hudColors.Window * Color.Lerp(inactive, Color.white, alignmentLight);
            // Extend only the outer edge near each stop. The inner edge stays aligned with the hitbox.
            float topExtension = 14f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(101f, 80f, barTop));
            float bottomExtension = 14f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(419f, 440f, barTop + barHeight));
            var windowBounds = new Rect(37, barTop - topExtension, 66, barHeight + topExtension + bottomExtension);
            var window = topExtension + bottomExtension > 0f
                ? ClipWindow(windowBounds, regional)
                : regional ? areaWindow : windowTexture;
            Draw(window, windowBounds, windowTint);

            if (chest.Visible)
            {
                float y = bottom - chest.Height * trackLength;
                // Keep the target at its real height during the icon's short rise and settle.
                float t = Mathf.Clamp01((elapsed - settings.Treasure.Delay) / 0.28f);
                float u = 1f - t;
                float settle = u * u * (2.6f * u - 1.6f);
                float zoom = 1f - 0.48f * settle;
                float reveal = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t * 2.4f));
                var gold = new Color(1f, 0.78f, 0.32f, reveal);
                var ink = new Color(0.045f, 0.035f, 0.07f, 0.96f * reveal);
                bool covered = Mathf.Abs(bar - chest.Height) <= halfBar;
                if (covered || chest.Secured)
                    Draw(halo, new Rect(0, y - 22, 40, 44), gold);
                Draw(chestIcon, new Rect(18.5f - 17.5f * zoom, y - 0.5f + 9f * settle - 14.5f * zoom,
                    35f * zoom, 29f * zoom), new Color(1f, 1f, 1f, reveal));
                if (t < 1f && !chest.Secured)
                    Draw(glintTexture, new Rect(17, y - 17 - 7 * t, 22, 20),
                        new Color(1f, 0.91f, 0.66f, reveal * Mathf.Sin(t * Mathf.PI)));
                if (!chest.Secured)
                {
                    Draw(Texture2D.whiteTexture, new Rect(34, y - 3, 14, 6), ink, 2);
                    Draw(Texture2D.whiteTexture, new Rect(35, y - 1.5f, 12, 3), gold, 1);
                }
                Draw(Texture2D.whiteTexture, new Rect(2, y + 14, 33, 7), ink, 3);
                if (chest.Fill > 0)
                    Draw(Texture2D.whiteTexture, new Rect(4, y + 16, 29 * chest.Fill, 3), gold, 1);
                if (chest.Secured)
                    Draw(glintTexture, new Rect(18, y - 22, 26, 24), Color.white);
            }

            var fishTint = settings.MarkerTint * (won ? Color.white : Color.Lerp(Color.white, dim, pulse));
            var fishDrift = (won ? -settings.WinLift : settings.EscapeDrop) * exit;
            var iconSize = (activeIcon == iconSurface ? new Vector2(54, 54) : new Vector2(57, 39)) * settings.IconScale;
            var iconCenter = new Vector2(70, fishCenter + fishDrift);
            Draw(activeIcon, new Rect(iconCenter - iconSize * 0.5f, iconSize), fishTint);

            if (fillHeight > 0f)
            {
                var tip = bottom - fillHeight;
                float radius = Mathf.Min(settings.Radius, fillHeight * 0.5f);
                float visibility = Mathf.Clamp01(fillHeight / 10f);
                float glow = visibility * (0.62f + 0.26f * alignmentLight);
                float size = won ? 1f + settings.WinPulse * pulse : 1f;
                var glint = settings.GlowTint;
                var meter = new Rect(114, tip, 10, fillHeight);
                bool lava = activeLure == Reelbug.LureTypes.Lava;
                if (settings.LureMeterEffects && (lava || activeLure == Reelbug.LureTypes.Lifeblood))
                {
                    var edge = lava ? settings.LavaMeter : settings.LifebloodMeter;
                    var core = lava ? new Color(1f, 0.81f, 0.18f) : new Color(0.28f, 0.94f, 1f);
                    float phase = elapsed * (lava ? 4.5f : 2.6f);
                    float intensity = 0.9f + 0.1f * Mathf.Sin(phase);
                    var light = edge;
                    light.a = Mathf.Clamp01(settings.Glow * intensity * visibility);
                    Draw(halo, new Rect(102, tip - 9, 34, fillHeight + 18), light);
                    Draw(Texture2D.whiteTexture, meter, edge, radius);
                    if (fillHeight > 4f)
                    {
                        var inner = new Rect(116, tip + 1, 6, fillHeight - 2);
                        Draw(Texture2D.whiteTexture, inner, Color.Lerp(edge, core, intensity), radius);
                        // Keep the flowing highlights inside the actual progress level.
                        for (int i = 0; i < 7; i++)
                        {
                            float offset = Mathf.Repeat(elapsed * (lava ? 38f : 54f) + i * 53f, trackLength);
                            float length = lava ? 14f + 5f * Mathf.Sin(phase + i) : 4f + i % 3;
                            if (offset + length >= fillHeight - 1f) continue;
                            float x = 119f + 1.6f * Mathf.Sin(phase + i * 2.4f);
                            var shine = lava ? new Color(1f, 0.98f, 0.62f) : Color.white;
                            Draw(halo, new Rect(x - 3, bottom - offset - length, 6, length), shine);
                        }
                    }
                    glint = Color.Lerp(core, Color.white, 0.55f);
                    Draw(halo, new Rect(99, tip - 20, 40, 40), light);
                    size *= 1.25f * intensity;
                }
                else
                {
                    Draw(Texture2D.whiteTexture, meter, settings.MeterTint, radius);
                }
                Draw(glintTexture, new Rect(119 - 18 * size, tip - 16 * size, 36 * size, 32 * size),
                    glint * new Color(1f, 1f, 1f, Mathf.Clamp01(glow * settings.Glow)));
            }

            if (perfectWin)
            {
                float sweep = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(exit * 1.8f));
                float y = Mathf.Lerp(451, 66, sweep);
                var gold = new Color(1f, 0.77f, 0.24f, Mathf.Sin(sweep * Mathf.PI));
                for (int x = 38; x <= 102; x += 64)
                {
                    Draw(halo, new Rect(x - 17, y - 72, 34, 144), gold);
                    Draw(glintTexture, new Rect(x - 17, y - 15, 34, 30), gold);
                }
                if (settings.PerfectParticles)
                {
                    for (int i = 0; i < 16; i++)
                    {
                        float t = Mathf.Clamp01((exit - (i % 4) * 0.045f) * 1.2f);
                        float side = i % 2 == 0 ? -1 : 1;
                        float x = 70 + side * (32 + (45 + i % 5 * 11) * (2 * t - t * t));
                        float py = 58 + i * 25 - 100 * t + 12 * Mathf.Sin(i + 5 * t);
                        float alpha = Mathf.Sin(t * Mathf.PI);
                        Draw(halo, new Rect(x - 1.8f, py - 9, 3.6f, 18), new Color(1f, 0.91f, 0.62f, alpha));
                        Draw(glintTexture, new Rect(x - 7, py - 6, 14, 12), new Color(1, 1, 1, alpha));
                    }
                }
                if (settings.ShowPerfectText)
                {
                    var title = perfectStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
                    title.fontSize = Mathf.Max(8, Mathf.RoundToInt(28 * scale));
                    title.fontStyle = perfect.TitleFont ? FontStyle.Normal : FontStyle.Bold;
                    title.font = perfect.TitleFont ? perfect.TitleFont : GUI.skin.label.font;
                    title.normal.textColor = Color.white;
                    string message = FishingMenuPortuguese.Text("Perfect!");
                    float left = Mathf.Clamp(origin.x + 70 * scale - 90 * scale, 0, Screen.width - 181 * scale);
                    var rect = new Rect(left, Mathf.Max(0, origin.y - (40 + 14 * exit) * scale), 180 * scale, 40 * scale);
                    GUI.color = new Color(0.08f, 0.04f, 0.01f, fade);
                    GUI.Label(new Rect(rect.x + scale, rect.y + 2 * scale, rect.width, rect.height), message, title);
                    GUI.color = new Color(1f, 0.88f, 0.46f, fade);
                    GUI.Label(rect, message, title);
                }
            }
        }
        finally
        {
            GUI.color = previous;
        }
    }

    private static Texture2D CreateHalo()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float falloff = Mathf.Max(0f, 1f - dx * dx - dy * dy);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, falloff * falloff));
            }
        }
        texture.Apply(false, true);
        return texture;
    }

    private void PrepareWindowClip()
    {
        int width = windowTexture.width;
        classicPixels = windowTexture.GetPixels32();
        regionalPixels = areaWindow.GetPixels32();
        clippedPixels = new Color32[classicPixels.Length];
        clippedWindow = new Texture2D(width, windowTexture.height, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            hideFlags = HideFlags.HideAndDontSave
        };

        // Artwork is authored at 3x. Walk from inside the track to the first
        // opaque trim or transparent pixel in each column, including the diamonds.
        var frame = frameTexture.GetPixels32();
        firstRow = new int[width];
        lastRow = new int[width];
        for (int x = 0; x < width; x++)
        {
            bool Interior(int y)
            {
                var pixel = frame[(frameTexture.height - 1 - y) * frameTexture.width + 37 * 3 + x];
                return pixel.a > 220 && pixel.r < 110 && pixel.b > pixel.r + 5;
            }
            int top = 80 * 3 - 1, bottom = 440 * 3;
            while (top >= 66 * 3 && Interior(top)) top--;
            while (bottom < 454 * 3 && Interior(bottom)) bottom++;
            firstRow[x] = top + 1;
            lastRow[x] = bottom;
        }
        frameTexture.Apply(false, true);
        areaWindow.Apply(false, true);
        windowTexture.Apply(false, true);
    }

    private Texture2D ClipWindow(Rect bounds, bool regional)
    {
        int top = Mathf.RoundToInt(bounds.y * 3);
        int height = Mathf.RoundToInt(bounds.height * 3);
        if (cachedTop == top && cachedHeight == height && cachedRegional == regional)
            return clippedWindow;

        cachedTop = top;
        cachedHeight = height;
        cachedRegional = regional;
        int width = clippedWindow.width, rows = clippedWindow.height;
        var source = regional ? regionalPixels : classicPixels;
        System.Array.Copy(source, clippedPixels, source.Length);
        for (int x = 0; x < width; x++)
        {
            int above = Mathf.Clamp(Mathf.CeilToInt((firstRow[x] - top) * (float)rows / height), 0, rows);
            int below = Mathf.Clamp(Mathf.CeilToInt((top + height - lastRow[x]) * (float)rows / height), 0, rows);
            for (int y = 0; y < above; y++)
                clippedPixels[(rows - 1 - y) * width + x].a = 0;
            for (int y = 0; y < below; y++)
                clippedPixels[y * width + x].a = 0;
        }
        clippedWindow.SetPixels32(clippedPixels);
        clippedWindow.Apply();
        return clippedWindow;
    }

    private static Texture2D CreateWindowMask(Texture2D source)
    {
        // Preserve the silk trim and strengthen the translucent center for regional tints.
        var pixels = source.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
        {
            float alpha = pixels[i].a / 255f;
            float coverage = alpha + 0.85f * alpha * (1f - alpha);
            pixels[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * coverage));
        }
        var mask = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            hideFlags = HideFlags.HideAndDontSave
        };
        mask.SetPixels32(pixels);
        mask.Apply(true, false);
        return mask;
    }

    private static Texture2D LoadArt(string name)
    {
        var assembly = typeof(FishingMinigame).Assembly;
        using var stream = assembly.GetManifestResourceStream($"Art.{name}.png");
        using var buffer = new System.IO.MemoryStream();
        stream.CopyTo(buffer);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            hideFlags = HideFlags.HideAndDontSave
        };
        if (!ImageConversion.LoadImage(texture, buffer.ToArray(), name != "Window" && name != "Frame"))
        {
            Destroy(texture);
            throw new System.IO.InvalidDataException($"Could not load fishing artwork: {name}");
        }
        return texture;
    }

    private void OnDestroy()
    {
        perfect?.Destroy();
        Destroy(glintTexture);
        if (halo) Destroy(halo);
        Destroy(chestIcon);
        Destroy(frameTexture);
        Destroy(windowTexture);
        Destroy(areaWindow);
        Destroy(clippedWindow);
        if (iconSurface) Destroy(iconSurface);
        if (iconMaterial) Destroy(iconMaterial);
        Destroy(reelbugTexture);
        if (lavaIcon) Destroy(lavaIcon);
        if (lifebloodIcon) Destroy(lifebloodIcon);
    }
}
