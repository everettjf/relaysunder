// Main.cs — Godot 场景入口，组合战斗会话、界面、模型客户端和绘制生命周期。
// 学习顺序：README.md → Application/Battle/BattleSession.cs → Presentation/Runtime/MainRuntime.cs。
// 使用方式：由 Main.tscn 实例化；跟随 _Ready、_Process、_Draw、_ExitTree 阅读完整生命周期。
// 阅读入口：_Ready、_Process（MainRuntime.cs）、_Draw、_ExitTree。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SignalFront;
// 本分文件负责：Godot 场景入口，组合战斗会话、界面、模型客户端和绘制生命周期；与同名 partial 类型共享状态。
public partial class Main : Node2D, IBattleUnitArt
{
    private readonly FrameMetrics metrics = new();
    partial void AuditSupportDecision(Decision decision, bool accepted);
    private BattleHud battleHud = null!;
    private Label hud => battleHud.Header;

    private readonly BattleSession battle = new();
    private readonly ReplayRecorder recording = new(SaveGame.Encode);
    private Simulation sim { get => battle.World; set => battle.World = value; }
    private bool running { get => battle.Running; set => battle.Running = value; }
    private bool paused { get => battle.Paused; set => battle.Paused = value; }
    private float accumulator { get => battle.Accumulator; set => battle.Accumulator = value; }

    private Func<bool> pauseAfterTick = null!;
    private readonly OllamaBrain brain = new();
    private CancellationTokenSource session = new();
    private readonly CancellationTokenSource lifetime = new();
    private readonly ModelDecisionController modelDecisions = new();
    private Task<BrainResult>? pending => modelDecisions.Pending;
    private bool obsoleteRequestCancelled => modelDecisions.Obsolete;

    private readonly BattleSelection selection = new();
    private HashSet<int> selected => selection.Units;
    private Dictionary<int, int[]> groups => selection.Groups;

    private Control ui = null!, menu = null!, sidebar = null!, result = null!;
    private Label connection = null!, details = null!, network = null!, feed = null!, outcome = null!;
    private OptionButton models = null!, level = null!, mapChoice = null!, difficultyChoice = null!;
    private HSlider interval = null!;
    private Label requestGapLabel = null!;
    private Button start = null!;
    // Replay recording and playback. Recording captures the starting world, every external input and a
    // world hash every thirty ticks; playback is the same ReplaySession the headless verifier drives.
    private readonly ReplayUiState replayUi = new();
    private bool dragging;
    private Vector2 dragStart, mouse;
    private float nextDecision;
    private int cursor, requests;
    private string model = "qwen2.5:7b", status = "Not connected", lastEvent = "Select a unit to inspect its intent and orders.";
    private bool tactical = true;
    private float decisionInterval = 1;
    private readonly Color cyan = new("91bcf3"), red = new("ef967d"), ink = new(UiPalette.Surface), muted = new(UiPalette.Muted);
    private Texture2D commandHub = null!, groundTexture = null!, photonTexture = null!, fusionTexture = null!, refineryTexture = null!, factoryTexture = null!, barracksTexture = null!, droneBayTexture = null!, turretPlatformTexture = null!;
    private Vector2 drawingOrigin;
    private Vector2 ViewportOrigin()
    {
        var size = ScreenSize;
        return new(470 + (size.X - 300 - 980) * .5f, 142 + (size.Y - 124 - 676) * .5f);
    }

    // Thousands of water/vehicle vertices share one viewport during a draw.
    private Vector2 origin => drawingBattle ? drawingOrigin : ViewportOrigin();

    private static readonly Vector2 scale = BattleCameraTransform.ProjectionScale;
    private Vector2 Project(Vector2 p)
    {
        var point = BattleCameraTransform.Project(p, origin);
        return drawingBattle ? point : CameraPoint(point);
    }

    private Vector2 Unproject(Vector2 p) => camera.Unproject(p, origin);
    /// <summary>场景加载后组合服务、资源和控件；诊断与生产启动由互斥编译入口分派。</summary>
    public override void _Ready()
    {
        pauseAfterTick = PauseAfterDestruction;
        battle.BeforeStep = world=>{unitPoses.CaptureBeforeTick(world);CaptureWeaponFeedback(world);};
        // Display interpolation and turn smoothing are on by default; the flag restores tick-exact drawing
        // for pixel comparisons against older captures.
        unitPoses.Enabled = !OS.GetCmdlineUserArgs().Contains("--no-motion-smoothing");
        labelHudIntersects = TopHudIntersects;
        if (TryRunPreloadDiagnostics())
            return;
        pauseOnDestruction = OS.GetCmdlineUserArgs().Contains("--pause-on-destruction");
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        TextureRepeat = TextureRepeatEnum.Enabled;
        photonTexture = GD.Load<Texture2D>("res://Assets/Buildings/photon-array-v1.png");
        refineryTexture = GD.Load<Texture2D>("res://Assets/Buildings/refinery-v1.png");
        droneBayTexture = GD.Load<Texture2D>("res://Assets/Buildings/drone-bay-v1.png");
        barracksTexture = GD.Load<Texture2D>("res://Assets/Buildings/barracks-v1.png");
        factoryTexture = GD.Load<Texture2D>("res://Assets/Buildings/vehicle-factory-v1.png");
        fusionTexture = GD.Load<Texture2D>("res://Assets/Buildings/fusion-plant-v1.png");
        turretPlatformTexture = GD.Load<Texture2D>("res://Assets/Buildings/turret-platform-v1.png");
        groundTexture = GD.Load<Texture2D>("res://Assets/Terrain/earth-v1.png");
        LoadEnvironmentArt();
        LoadFactionArt();
        LoadFactionTankAtlases();
        LoadFactionAircraftAtlases();
        LoadFactionArtilleryAtlases();
        LoadFactionRepairAtlases();
        LoadFactionHarvesterAtlases();
        if (TryAuditFactionArtLoad())
            return;
        commandHub = GD.Load<Texture2D>("res://Assets/Buildings/command-hub-v1.png");
        SetupAudio();
        DisplayServer.WindowSetTitle("Orbiraze");
        ui = new Control
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Theme = CreateInterfaceTheme()
        };
        AddChild(ui);
        SetupBattleGrade();
        SetupWaterSheen();
        SetupBattleLights();
        battleHud = new BattleHud(LabelAt(ui, "", new(28, 22), new(920, 48), 13, UiPalette.Foreground));
        SetupEconomyUI();
        // Created before the ability buttons so the panel draws behind them.
        SetupAbilityPanel();
        SetupStormButton();
        SetupWarheadButton();
        SetupChronoFieldButtons();
        SetupTransportButton();
        SetupMainMenu();
        SetupDebrief();
        SetupMissionView();
        SetupModelProviderUI();
        SetupParticipantLobby();
        SetupParticipantProfiles();
        SetupParticipantView();
        SetupJev();
        sidebar.Visible = false;
        supportButton = ButtonAt(ui, "Support [R]", new(205, 105), new(300, 32), BeginSupport);
        supportButton.Visible = false;
        supportButton.TooltipText = Loc.T("Operational factory, full power, $400. 90s cooldown, 2.5s warning. Interrupt by destroying/disabling the factory or cutting power.");
        SetupAiDiagnostics();
        SetupAudioSettings();
        SetupFieldManual();
        SetupMapPicker();
        SetupCampaignMenu();
        SetupReplayBrowser();
        SetupReplayOrdersPanel();
        SetupReplayDiagnosticsPanel();
        SetupReplayComparisonPanel();
        SetupReplayDiffPanel();
        LoadSessionSettings();
        SetupCoreAlert();
        SetupAnnouncer();
        SetupFocusPause();
        droneBodyBakeTask = BakeDroneBodies();
        ApplyResponsiveLayout();
        GetViewport().SizeChanged += ApplyResponsiveLayout;
        if (TryRunLoadedDiagnostics())
            return;
#if DIAGNOSTICS
        if (OS.GetCmdlineUserArgs().Contains("--air-controls-fixture") || OS.GetCmdlineUserArgs().Contains("--hornet-controls-fixture"))
        {
            StartAirControlsFixture();
            return;
        }

#endif
        _ = RefreshModels();
    }

    private Control Panel(Control parent, Vector2 p, Vector2 size, Color color)
    {
        var c = new Panel
        {
            Position = p,
            Size = size
        };
        var s = new StyleBoxFlat
        {
            BgColor = color,
            BorderColor = new Color(UiPalette.Border),
            BorderWidthBottom = 1,
            BorderWidthTop = 1,
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            CornerRadiusTopLeft = 6,
            CornerRadiusTopRight = 6,
            CornerRadiusBottomLeft = 6,
            CornerRadiusBottomRight = 6
        };
        c.AddThemeStyleboxOverride("panel", s);
        parent.AddChild(c);
        return c;
    }

    private Font font => Loc.File;

    private Color InterfaceLabelColor(Color? color)
    {
        return color == cyan ? UiPalette.Accent : color ?? UiPalette.Foreground;
    }

    private Label LabelAt(Control parent, string text, Vector2 p, Vector2 size, int fs, Color? color = null)
    {
        var l = new Label
        {
            Position = p,
            Size = size,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        l.AddThemeFontSizeOverride("font_size", fs);
        l.AddThemeColorOverride("font_color", InterfaceLabelColor(color));
        parent.AddChild(l);
        Loc.Bind(l, text);
        return l;
    }

    private Button ButtonAt(Control parent, string text, Vector2 p, Vector2 size, Action action)
    {
        var b = new Button
        {
            Position = p,
            Size = size,
            FocusMode = Control.FocusModeEnum.None
        };
        b.Pressed += () =>
        {
            action();
            PlayCue("click");
        };
        parent.AddChild(b);
        Loc.Bind(b, text);
        return b;
    }

    private const string RulesOnlyModel = "Rules only (no model)";
    // Stored model identifiers remain stable across language switches and old saves.
    private void AddModelChoice(string name)
    {
        models.AddItem(name == RulesOnlyModel ? Loc.T(RulesOnlyModel) : name);
        models.SetItemMetadata(models.ItemCount - 1, name);
    }

    private string ModelChoiceName(int index)
    {
        var metadata = models.GetItemMetadata(index);
        return metadata.VariantType == Variant.Type.String ? metadata.AsString() : models.GetItemText(index);
    }

    private void RefreshModelChoiceLabels()
    {
        for (int index = 0; index < models.ItemCount; index++)
        {
            string name = ModelChoiceName(index);
            models.SetItemText(index, name == RulesOnlyModel ? Loc.T(RulesOnlyModel) : name);
        }
    }

    private int modelRefreshRevision;
    private void ApplyModelList(int revision, string[] list)
    {
        if (revision != modelRefreshRevision)
            return;
        if (!LegacyModelDiagnostics) list = Array.Empty<string>();
        string selectedMode = models.Selected >= 0 ? ModelChoiceName(models.Selected) : RulesOnlyModel;
        models.Clear();
        AddModelChoice(RulesOnlyModel);
        foreach (var name in list.Where(name => !string.IsNullOrWhiteSpace(name) && name != RulesOnlyModel).Distinct())
            AddModelChoice(name);
        EnsureCompatibleModel();
        models.Select(0);
        // A session restore wins over the previous in-memory selection: the list only exists now.
        string wanted = SavedModelName.Length > 0 && SavedModelName != RulesOnlyModel ? SavedModelName : selectedMode;
        for (int i = 1; i < models.ItemCount; i++)
            if (ModelChoiceName(i) == wanted)
            {
                models.Select(i);
                break;
            }

        start.Disabled = false;
        UpdateMenuAiControls();
        connection.Text = !LegacyModelDiagnostics ? Loc.T(LayaAvailable?"AI controllers: Jev or Laya (macOS).":"AI controller: Jev.") : Loc.T(models.ItemCount > 1 ? "Choose rules only, Ollama, or a configured API." : "No local model found. Rules-only skirmish is ready.");
    }

    private void UpdateMenuAiControls()
    {
        if (interval == null || requestGapLabel == null)
            return;
        bool hybrid = LegacyModelDiagnostics && models.Selected >= 0 && ModelChoiceName(models.Selected) != RulesOnlyModel;
        interval.Editable = hybrid;
        interval.Visible = hybrid;
        models.TooltipText = Loc.T("Optional local AI: start with a small model. Larger models can slow the game while generating. Choose Rules only for offline play without model load.");
        Loc.Bind(requestGapLabel, hybrid ? "Request gap (0.5 - 5s)" : "Local rules / No model requests");
        requestGapLabel.Size = new Vector2(MenuContentWidth, 18);
        interval.TooltipText = Loc.T("Minimum gap between local model requests. Unit reactions continue between requests.");
        UpdateMenuStartHint();
    }

    private async Task RefreshModels()
    {
        int revision = ++modelRefreshRevision;
        if (!LegacyModelDiagnostics)
        {
            SavedModelName=RulesOnlyModel;
            ApplyModelList(revision,Array.Empty<string>());
            connection.Text=Loc.T(LayaAvailable?"AI controllers: Jev or Laya (macOS).":"AI controller: Jev.");
            return;
        }
        if (models.ItemCount == 0)
        {
            AddModelChoice(RulesOnlyModel);
            models.Select(0);
        }

        EnsureCompatibleModel();
        start.Disabled = false;
        UpdateMenuAiControls();
        connection.Text = "Play is available. Checking optional Ollama models...";
        try
        {
            ApplyModelList(revision, await brain.Models(lifetime.Token));
        }
        catch (Exception e)
        {
            if (revision == modelRefreshRevision)
                connection.Text = "Ollama offline. Rules only and configured API remain available.";
            GD.Print(e.Message);
        }
    }

    // modernControls: a player's quick skirmish gets the current control and movement rules. Tutorials, drills and
    // diagnostics call this without it and keep the rules their scripts and baselines were written for.
    private void StartMatch(bool modernControls = false)
    {
        if (models.ItemCount == 0)
            return;
        var world = new Simulation(mapChoice.Selected, Factions.FromChoice(factionChoice.Selected), Factions.DefaultOpponent(Factions.FromChoice(factionChoice.Selected)), startingCredits: startingFunds, wideOreFields: true, officeGarrisons: true)
        {
            Difficulty = (OpponentDifficulty)difficultyChoice.Selected,
            ModernControls = modernControls,
            SurfaceMovementRecovery = modernControls,
            SoftBodySpacing = modernControls,
            ShapedFootprints = modernControls,
            WideVehicleSpacing = modernControls,
            CombinedArms = modernControls,
            // A player's skirmish meets a different personality each time; drills and diagnostics stay Balanced.
            OpponentStyle = modernControls ? QuickSkirmishStyle() : RuleSet.Balanced
        };
        StartBattleWorld(world);
        if (world.OpponentStyle != RuleSet.Balanced)
            lastEvent = Loc.F("Opponent style: {0}", Loc.T(world.OpponentStyle.ToString()));
    }

    // Chosen once per match and stored in the world, so saves and replays keep the same opponent. Command-line runs
    // (audits, captures, benchmarks) stay Balanced unless --opponent-style=<name> asks for one.
    private static RuleSet QuickSkirmishStyle()
    {
        var args = OS.GetCmdlineUserArgs();
        var asked = args.FirstOrDefault(a => a.StartsWith("--opponent-style="));
        if (asked != null)
            return Enum.TryParse<RuleSet>(asked["--opponent-style=".Length..], true, out var style) && Enum.IsDefined(style) ? style : RuleSet.Balanced;
        if (args.Length > 0)
            return RuleSet.Balanced;
        var styles = Enum.GetValues<RuleSet>();
        return styles[(int)(GD.Randi() % (uint)styles.Length)];
    }

    // Shared composition for catalogue and custom-map starts; no temporary world is required.
    private void StartBattleWorld(Simulation world)
    {
        TransitionBattle(world, BattleMode.Live, "New match started");
        camera.Zoom = 1;
        camera.Offset = Vector2.Zero;
        SelectCatalog(CatalogSection.Structures);
        model = LegacyModelDiagnostics ? ModelChoiceName(models.Selected) : RulesOnlyModel;
        tactical = level.Selected == 0;
        battle.ConfigureStartingAi(tactical);
        decisionInterval = (float)interval.Value;
        running = true;
        paused = false;
        attackMove = false;
        menu.Visible = false;
        result.Visible = false;
        sidebar.Visible = true;
        status = Loc.T(model == RulesOnlyModel ? "Rules active / manual tactical commands" : "Preparing unit decisions");
        lastEvent = Loc.T("Right-click to command. Q returns AI control.");
        ResetBattleCamera();
        // Building the terrain caches here rather than on the first battle draw keeps a one-off ~18 ms build
        // out of the first rendered frame: measured at 4K the first frame spent 32 ms drawing against 17 ms
        // afterwards, and the terrain pass alone accounted for 18 ms of the first three frames.
        RefreshTerrainStyle();
        GD.Print($"MATCH_START model={model} tactical={tactical}");
    }

    private void ShowMenu()
    {
        SaveSessionSettings();
        TransitionBattle(null, BattleMode.Menu, "Left the match");
        participantSessionJevKey = "";
        mapPicker.Visible = false;
        SelectMenuTab(false);
        SyncMapEntry();
        RefreshSaveEntry();
        UpdateMenuAiControls();
        if(editorPlaytest){editorPlaytest=false;ShowMapEditor();}
    }

    private void TogglePause()
    {
        if (running && !sim.Finished)
        {
            paused = !paused;
            dragging = false;
            panningBattle = false;
            CancelRightButtonGesture();
            minimapDragging = minimapRightHeld = false;
            if (!paused)
                lastEvent = Loc.T("Battle resumed.");
        }
    }

    private void SelectAll()
    {
        selection.ClearTargets();
        foreach (var u in sim.Units.Where(u => u.Alive && u.Team == LocalOwner && !u.Building && u.Armed))
            selected.Add(u.Id);
        ShowSelectionFeedback(Loc.F("Army selected: {0}", selected.Count));
    }

    private void Autonomy()
    {
        if (!running || sim.Finished || BattleSuspended)
            return;
        attackMove = false;
        if (tutorial != null)
            tutorialReleased = true;
        if (drillMode)
        {
            lastEvent = Loc.T("Training uses manual control. Right-click to move.");
            return;
        }

        foreach (var u in battle.Queries.SelectedUnits(LocalOwner, selected))
        {
            battle.Commands.Execute(new PlayerControlCommand(LocalOwner, u.Id, PlayerControl.Autonomy, model == RulesOnlyModel ? Loc.T("Local reactions enabled; current task continues") : Loc.T("Awaiting next AI decision")), out _);
        }

        nextDecision = 0;
        lastEvent = model == RulesOnlyModel ? "Manual lock released. Local reactions active; right-click to direct movement and attacks." : "AI control restored. Current actions continue until new orders arrive.";
    }

    private void Hold()
    {
        if (!running || sim.Finished || BattleSuspended)
            return;
        attackMove = false;
        foreach (var u in battle.Queries.SelectedUnits(LocalOwner, selected))
        {
            battle.Commands.Execute(new PlayerUnitOrder(LocalOwner, u.Id, UnitAction.Hold, -1, u.Position, Loc.T("Holding player position")), out _);
        }

        lastEvent = Loc.T("Holding position. Press Q to restore AI control.");
    }

    private readonly Vector2[] diamondVertices = new Vector2[4];
    // A diamond is a convex quad and is submitted as a four-point primitive. DrawColoredPolygon's polygon
    // command cost about 5.7 µs per call (the command itself, not its triangulation: an explicit triangle array
    // costs the same), and at a few hundred contact shadows a frame that was most of the unit pass; the
    // primitive costs a tenth. The primitive rasterises the quad's shared edge differently from the polygon
    // command - 179 of 1,024,000 pixels along shadow diagonals in one 4K capture - which the project accepted
    // on 2026-10-19 as the one departure from pixel-identical drawing changes (RENDER_PERFORMANCE.md).
    private readonly Color[] diamondColors = new Color[4];
    private void Diamond(Vector2 p, float x, float y, Color color)
    {
        diamondVertices[0] = p + new Vector2(0, -y);
        diamondVertices[1] = p + new Vector2(x, 0);
        diamondVertices[2] = p + new Vector2(0, y);
        diamondVertices[3] = p + new Vector2(-x, 0);
        diamondColors[0] = diamondColors[1] = diamondColors[2] = diamondColors[3] = color;
        DrawPrimitive(diamondVertices, diamondColors, null);
    }

    // Per-frame callback costs, recorded unconditionally (two timestamp reads) so the native match audit can
    // say whether a slow frame was spent in the update callback or in drawing.
    public double LastProcessMilliseconds, LastDrawMilliseconds;
    private Vector4 drawAdditionalPhaseMilliseconds;
    private Vector4 minimapPhaseMilliseconds;
    // `--draw-phases` records where the first frames are spent: the battle draw builds several caches on
    // first use, and guessing which one costs tens of milliseconds has already proved a waste of time.
    private readonly System.Collections.Generic.List<(string Name, double Ms)> drawPhaseTotals = new();
    private int drawPhaseFrames;
    private readonly bool MeasureDrawPhases = OS.GetCmdlineUserArgs().Contains("--draw-phases");
    // Reused by every frame; cleared and refilled in _Draw so the sort never allocates.
    private readonly BattleRenderer battleRenderer = new();
    private void RecordDrawPhase(string name, long started)
    {
        if (!MeasureDrawPhases || drawPhaseFrames >= 3)
            return;
        double ms = System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        for (int index = 0; index < drawPhaseTotals.Count; index++)
            if (drawPhaseTotals[index].Name == name)
            {
                drawPhaseTotals[index] = (name, drawPhaseTotals[index].Ms + ms);
                return;
            }

        drawPhaseTotals.Add((name, ms));
    }

    private void ReportDrawPhases()
    {
        if (!MeasureDrawPhases || drawPhaseFrames != 3)
            return;
        drawPhaseFrames++;
        foreach (var phase in drawPhaseTotals.OrderByDescending(entry => entry.Ms))
            GD.Print($"DRAW_PHASE {phase.Name} totalMs={phase.Ms:F2} overFirst3Frames");
    }

    /// <summary>按地形、单位、效果、标签与屏幕覆盖层顺序提交绘制；改变顺序会影响遮挡和点击预期。</summary>
    public override void _Draw()
    {
        long drawCallbackStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        // Synchronised with the drawing it grades (audits redraw without _Process running).
        UpdateBattleGrade();
        // Parks the light pool while the menu backdrop is drawn; the battle path below places the lights.
        if (!BattleLightsActive) UpdateBattleLights();
        if (commandHub == null || groundTexture == null || photonTexture == null || fusionTexture == null || refineryTexture == null || factoryTexture == null || barracksTexture == null || droneBayTexture == null)
            return;
        if (!running && menu.Visible)
        {
            DrawMenuBackdrop();
            LastDrawMilliseconds = System.Diagnostics.Stopwatch.GetElapsedTime(drawCallbackStarted).TotalMilliseconds;
            return;
        }

        long drawStarted = metrics.measureDrawSubmission ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
        long drawAllocatedBefore = metrics.measureDrawSubmission ? GC.GetAllocatedBytesForCurrentThread() : 0;
        long phaseStart = System.Diagnostics.Stopwatch.GetTimestamp();
        DrawRect(new Rect2(Vector2.Zero, ScreenSize), new Color("182b35"));
        RecordDrawPhase("tacticalBackdrop", phaseStart);
        hoveredBuildingLabel = HoveredBuildingLabel(GetViewport().GetMousePosition());
        drawingOrigin = ViewportOrigin();
        drawingBattle = true;
        // After the projection origin is set: light positions use the same projection as the drawing.
        UpdateBattleLights();
        battleHud.BeginFrame();
        healthOverlays.Clear();
        // The warhead's screen shake moves the battlefield drawing only; input and the interface stay put.
        DrawSetTransform(camera.Offset + BattleShake, 0, Vector2.One * camera.Zoom);
        phaseStart = System.Diagnostics.Stopwatch.GetTimestamp();
        if (metrics.measureDrawSubmission)
            drawAdditionalPhaseMilliseconds.X = (float)System.Diagnostics.Stopwatch.GetElapsedTime(drawCallbackStarted).TotalMilliseconds;
        DrawBattleTerrain();
        RecordDrawPhase("battleTerrain", phaseStart);
        if (metrics.measureDrawSubmission)
            drawAdditionalPhaseMilliseconds.Y = (float)System.Diagnostics.Stopwatch.GetElapsedTime(phaseStart).TotalMilliseconds;
        long phaseStarted = metrics.measureDrawSubmission ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
        phaseStart = System.Diagnostics.Stopwatch.GetTimestamp();
        DrawWaterSurround();
        DrawWater();
        DrawBridges();
        DrawRainGround();
        DrawNightGround();
        RecordDrawPhase("water", phaseStart);
        PrepareGroundDecorations();
        DrawMovementTracks();
        DrawBattleScars();
        SortGroundDecorations();
        // Ground half of the area effects, under the units: a radius tints the battlefield instead of covering
        // the troops standing in it. The air half stays with each effect's own draw call, after the units.
        DrawEffectGround();
        DrawNukeGround();
        if (metrics.measureDrawSubmission)
            metrics.drawPhaseMilliseconds.X = (float)System.Diagnostics.Stopwatch.GetElapsedTime(phaseStarted).TotalMilliseconds;
        phaseStart = System.Diagnostics.Stopwatch.GetTimestamp();
        DrawEconomy();
        RecordDrawPhase("economy", phaseStart);
        if (metrics.measureDrawSubmission)
            drawAdditionalPhaseMilliseconds.Z = (float)System.Diagnostics.Stopwatch.GetElapsedTime(phaseStart).TotalMilliseconds;
        if (metrics.measureDrawSubmission)
            phaseStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        long allocUnitsBefore = metrics.measureDrawSubmission ? GC.GetAllocatedBytesForCurrentThread() : 0;
        long unitsStarted = metrics.measureDrawSubmission ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
        PrepareSecondaryParticles();
        PrepareBuildingVisualStates();
        PrepareLandscapeFocus();
        if (metrics.measureDrawSubmission) metrics.RecordEffectDraw("unitsPrepare", ref unitsStarted);
        battleRenderer.DrawUnits(sim.Units, this, camera, ScreenSize, selected, LocalOwner, this, metrics, buildingLabelObstacles, healthOverlays, hoveredUnitId);
        if (metrics.measureDrawSubmission) metrics.RecordEffectDraw("unitsPass", ref unitsStarted);
        RecordDrawPhase("units", phaseStart);
        DrawMesaBodiesBehind(int.MaxValue);
        DrawLandscapeFocusMarkers();
        if (metrics.measureDrawSubmission) metrics.RecordEffectDraw("unitsMesaAndFocus", ref unitsStarted);
        if (metrics.measureDrawSubmission)
        {
            metrics.drawPhaseMilliseconds.Y = (float)System.Diagnostics.Stopwatch.GetElapsedTime(phaseStarted).TotalMilliseconds;
            phaseStarted = System.Diagnostics.Stopwatch.GetTimestamp();
            metrics.allocDrawUnits += GC.GetAllocatedBytesForCurrentThread() - allocUnitsBefore;
        }

        // Measured in groups (FrameMetrics.effectDrawTotals) only while draw submission is being measured.
        long effectStarted = metrics.measureDrawSubmission ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
        DrawWeaponFeedback();
        if (metrics.measureDrawSubmission) metrics.RecordEffectDraw("weaponFeedback", ref effectStarted);
        DrawDestructions();
        if (metrics.measureDrawSubmission) metrics.RecordEffectDraw("destructions", ref effectStarted);
        DrawEnvironmentAtmosphere();
        if (metrics.measureDrawSubmission) metrics.RecordEffectDraw("atmosphere", ref effectStarted);
        long allocFogBefore = metrics.measureDrawSubmission ? GC.GetAllocatedBytesForCurrentThread() : 0;
        phaseStart = System.Diagnostics.Stopwatch.GetTimestamp();
        DrawFogAndMinimap();
        RecordDrawPhase("fogAndMinimap", phaseStart);
        if (metrics.measureDrawSubmission)
        {
            metrics.allocDrawFog += GC.GetAllocatedBytesForCurrentThread() - allocFogBefore;
            metrics.RecordEffectDraw("fogAndMinimap", ref effectStarted);
        }
        DrawSelectedOrderPaths();
        DrawCommandFeedback();
        if (metrics.measureDrawSubmission) metrics.RecordEffectDraw("ordersAndFeedback", ref effectStarted);
        DrawTechSites();
        DrawCrates();
        DrawRelay();
        DrawSiegeWarnings();
        DrawInterceptions();
        DrawSupport();
        DrawStorms();
        DrawWarheads();
        DrawChronoField();
        if (metrics.measureDrawSubmission) metrics.RecordEffectDraw("sitesAndPowers", ref effectStarted);
        DrawHealthOverlays();
        if (metrics.measureDrawSubmission) metrics.RecordEffectDraw("healthOverlays", ref effectStarted);
        if (metrics.measureDrawSubmission)
        {
            metrics.drawPhaseMilliseconds.Z = (float)System.Diagnostics.Stopwatch.GetElapsedTime(phaseStarted).TotalMilliseconds;
            phaseStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        }

        DrawWorldLabels();
        if (metrics.measureDrawSubmission)
            metrics.drawPhaseMilliseconds.W = (float)System.Diagnostics.Stopwatch.GetElapsedTime(phaseStarted).TotalMilliseconds;
        long overlayStarted = metrics.measureDrawSubmission ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
        drawingBattle = false;
        DrawSetTransform(Vector2.Zero);
        DrawNukeFlash();
        DrawCommandRejection();
        DrawSelectionFeedback();
        DrawSelectionPreview();
        radarLayer.Visible = running;
        radarLayer.QueueRedraw();
        long remainingOverlayStarted = metrics.measureDrawSubmission ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
        DrawDefenseCoverageLegend();
        if (dragging)
            DrawRect(new Rect2(dragStart, mouse - dragStart).Abs(), new Color(cyan, .65f), false, 1);
        DrawPlacementHint();
        DrawAttackMoveCursor();
        DrawReplayTimeline();
        DrawOvertimeBanner();
        if (paused && !terrainComparisonCapture)
            DrawPauseOverlay();
        if (metrics.measureDrawSubmission)
            minimapPhaseMilliseconds.W = (float)System.Diagnostics.Stopwatch.GetElapsedTime(remainingOverlayStarted).TotalMilliseconds;
        RecordDrawPhase("overlays", phaseStart);
        if (metrics.measureDrawSubmission)
            drawAdditionalPhaseMilliseconds.W = (float)System.Diagnostics.Stopwatch.GetElapsedTime(overlayStarted).TotalMilliseconds;
        LastDrawMilliseconds = System.Diagnostics.Stopwatch.GetElapsedTime(drawCallbackStarted).TotalMilliseconds;
        if (MeasureDrawPhases)
            drawPhaseFrames++;
        ReportDrawPhases();
        if (metrics.measureDrawSubmission)
        {
            metrics.drawSubmissionMilliseconds += System.Diagnostics.Stopwatch.GetElapsedTime(drawStarted).TotalMilliseconds;
            metrics.drawSubmissionCount++;
            metrics.allocDraw += GC.GetAllocatedBytesForCurrentThread() - drawAllocatedBefore;
        }
    }

    /// <summary>退出场景时取消会话和模型工作，并释放音频、图像与姿态缓存等资源。</summary>
    public override void _ExitTree()
    {
        StopJev();
        StopParticipantExternalDrivers();
        DisposeTankPoses();
        DisposeDroneBodies();
        DisposeCursorArt();
        DisposeWaterSheen();
        DisposeBattleLights();
        landscapeBuildingMask?.Dispose();
        waterfrontMask?.Dispose();
        terrainDayMaterial?.Dispose();
        terrainNightMaterial?.Dispose();
        StopParticipantModels();
        foreach (var provider in participantProviders.Values)
            provider.Dispose();
        AutoSaveRecording("Application exited");
        if (systemQuitConnected)
        {
            GetWindow().CloseRequested -= HandleSystemQuit;
            systemQuitConnected = false;
        }

        foreach (var stream in StopAudioPlayback())
            stream.Dispose();
        foreach (var image in buildingHitImages.Values)
            image.Dispose();
        buildingHitImages.Clear();
        buildingVisibleAlphaBounds.Clear();
        TeardownFocusPause();
        ResetTrackedRequest();
        session.Cancel();
        session.Dispose();
        lifetime.Cancel();
        lifetime.Dispose();
        brain.Dispose();
    }
}
