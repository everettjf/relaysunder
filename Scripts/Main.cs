using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SignalFront;
public partial class Main : Node2D
{
    private Simulation sim=new(expandedMap:false);
    private readonly OllamaBrain brain=new();
    private CancellationTokenSource session=new();
    private readonly CancellationTokenSource lifetime=new();
    private Task<BrainResult>? pending;
    private readonly HashSet<int> selected=new();
    private readonly Dictionary<int,int[]> groups=new();
    private Control ui=null!,menu=null!,sidebar=null!,result=null!;
    private Label connection=null!,hud=null!,details=null!,network=null!,feed=null!,outcome=null!;
    private OptionButton models=null!,level=null!,mapChoice=null!,difficultyChoice=null!;
    private HSlider interval=null!;
    private Label requestGapLabel=null!;
    private Button start=null!;
    // Replay recording and playback. Recording captures the starting world, every external input and a
    // world hash every thirty ticks; playback is the same ReplaySession the headless verifier drives.
    private bool replayRecording;
    private string replayStartedUtc="";
    private ReplaySession? replaySession;
    private int replaySpeed=1;
    private bool replayPaused;
    private bool replayScrubbing;
    private int replayScrubTick,replayHoverTick=-1,replayDiagnosticTick=-1;
    private string replayPath="";
    private bool running,paused,dragging,attackMove;
    private Vector2 dragStart,mouse;
    private float nextDecision,accumulator;
    private int cursor,requests;
    private string model="qwen2.5:7b",status="Not connected",lastEvent="Select a unit to inspect its intent and orders.";
    private bool tactical=true;
    private float decisionInterval=1;
    private readonly Color cyan=new("91bcf3"),red=new("ef967d"),ink=new(UiPalette.Surface),muted=new(UiPalette.Muted);
    private Texture2D commandHub=null!,groundTexture=null!,photonTexture=null!,fusionTexture=null!,refineryTexture=null!,factoryTexture=null!,barracksTexture=null!,droneBayTexture=null!,turretPlatformTexture=null!;
    private Vector2 drawingOrigin;
    private Vector2 ViewportOrigin()
    {
        var size=ScreenSize;
        return new(470+(size.X-300-980)*.5f,142+(size.Y-124-676)*.5f);
    }
    // Thousands of water/vehicle vertices share one viewport during a draw.
    private Vector2 origin=>drawingBattle?drawingOrigin:ViewportOrigin();
    private static readonly Vector2 scale=new(21,12);
    private Vector2 Project(Vector2 p){var point=origin+new Vector2((p.X-p.Y)*scale.X,(p.X+p.Y)*scale.Y);return drawingBattle?point:CameraPoint(point);}
    private Vector2 Unproject(Vector2 p){p=CameraInverse(p)-origin;return new((p.X/scale.X+p.Y/scale.Y)/2,(p.Y/scale.Y-p.X/scale.X)/2);}
    public override void _Ready()
    {
        var persistenceStage=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--participant-persistence-audit="));
        if(persistenceStage!=null)
        {
            const string root="/private/tmp/ra7-participant-persistence";System.IO.Directory.CreateDirectory(root);
            SessionPath=root+"/session.cfg";ParticipantSettingsPath=root+"/participant-setup.json";ParticipantProfilesPath=root+"/participant-profiles.json";
        }
        else if(OS.GetCmdlineUserArgs().Contains("--participant-load-recording-audit")||OS.GetCmdlineUserArgs().Contains("--three-faction-ui-audit")||OS.GetCmdlineUserArgs().Contains("--faction-artillery-audit")||OS.GetCmdlineUserArgs().Contains("--faction-tank-audit")||OS.GetCmdlineUserArgs().Contains("--aircraft-performance-audit")||OS.GetCmdlineUserArgs().Contains("--faction-aircraft-audit")||OS.GetCmdlineUserArgs().Any(a=>a.StartsWith("--participant-native-stress=")))
        {
            string root=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"ra7-load-recording-"+Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(root);
            SessionPath=root+"/session.cfg";ParticipantSettingsPath=root+"/participant-setup.json";ParticipantProfilesPath=root+"/participant-profiles.json";
        }
        const string keychainAuditFlag="--participant-keychain-audit";
        if(OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith(keychainAuditFlag+"=")) is {} keychainAudit)
        {SetProcess(false);_=ParticipantKeychainAudit.Run(GetTree(),keychainAudit.Split('=',2)[1]);return;}
        if(OS.GetCmdlineUserArgs().Contains("--support-cohort-benchmark")){SetProcess(false);_=AiSupportBenchmark.Cohort(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--support-model-benchmark")){SetProcess(false);_=AiSupportBenchmark.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--packed-ground-army-benchmark")){SetProcess(false);_=AiBenchmark.PackedGroundArmy(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--packed-ground-benchmark")){SetProcess(false);_=AiBenchmark.PackedGround(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--counter-benchmark")){SetProcess(false);CounterBenchmark.Run(GetTree());return;}
        // Movement-rule flags are read before any audit's early return: a handler that returns from _Ready
        // immediately would otherwise run in whichever mode the switch happened to hold. The routing benchmark
        // suite earlier read --eight-way-movement after its own return and silently measured four-way twice.
        if(OS.GetCmdlineUserArgs().Contains("--eight-way-movement"))Simulation.EightWayMovement=true;
        if(OS.GetCmdlineUserArgs().Contains("--grid-movement"))Simulation.EightWayMovement=false;
        if(OS.GetCmdlineUserArgs().Contains("--participant-provider-live")){SetProcess(false);_=ParticipantProviderLiveAudit.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--participant-live-match")){SetProcess(false);_=ParticipantLiveMatchAudit.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--participant-stress-audit")){SetProcess(false);ParticipantStressAudit.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--multi-participant-benchmark")){SetProcess(false);ParticipantSimulationTests.Benchmark(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--playtest-suite")){SetProcess(false);PlaytestSuite.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--skirmish-benchmark")){SetProcess(false);SkirmishBenchmark.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--naval-model-audit")){SetProcess(false);_=NavalModelAudit.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--economy-progression-audit")){SetProcess(false);EconomyProgressionAudit.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-cancellation-benchmark")){SetProcess(false);_=AiCancellationBenchmark.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--live-air-benchmark")){SetProcess(false);_=LiveAirBenchmark.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-air-cohort-benchmark")){SetProcess(false);_=AirCohortBenchmark.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--swarm-benchmark")){SetProcess(false);_=SwarmBenchmark.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--destruction-preview")){Visible=false;SetProcess(false);SetProcessUnhandledInput(false);GetTree().Root.CallDeferred(Node.MethodName.AddChild,new DestructionPreview());return;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-air-benchmark")){SetProcess(false);_=AiBenchmark.AirRoles(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-role-controls")){SetProcess(false);AiBenchmark.RoleControls(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-role-benchmark")){SetProcess(false);_=AiBenchmark.Roles(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-strategy-benchmark")){SetProcess(false);AiBenchmark.Strategies(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-fixture-audit")){SetProcess(false);AiBenchmark.Audit(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--shared-facts-benchmark")){SetProcess(false);_=AiBenchmark.SharedFacts(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-batch-benchmark")){SetProcess(false);_=AiBenchmark.Batches(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-facts-benchmark")){SetProcess(false);_=AiBenchmark.Run(GetTree(),factsComparison:true);return;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-reason-benchmark")){SetProcess(false);_=AiBenchmark.Run(GetTree(),false,true);return;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-input-benchmark")){SetProcess(false);_=AiBenchmark.Run(GetTree(),true);return;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-benchmark")){SetProcess(false);_=AiBenchmark.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--traffic-match-audit")){SetProcess(false);UnitPresenceTests.AuditMatch(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--self-test")){SetProcess(false);_ = Tests.Run(GetTree(),OS.GetCmdlineUserArgs().Contains("--live-ollama"));return;}
        if(OS.GetCmdlineUserArgs().Contains("--mining-benchmark")){SetProcess(false);MiningBenchmark.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--routing-benchmark")){SetProcess(false);RoutingBenchmark.Run(GetTree());return;}
        pauseOnDestruction=OS.GetCmdlineUserArgs().Contains("--pause-on-destruction");
        TextureFilter=TextureFilterEnum.LinearWithMipmaps;
        TextureRepeat=TextureRepeatEnum.Enabled;
        photonTexture=GD.Load<Texture2D>("res://Assets/Buildings/photon-array-v1.png");
        refineryTexture=GD.Load<Texture2D>("res://Assets/Buildings/refinery-v1.png");
        droneBayTexture=GD.Load<Texture2D>("res://Assets/Buildings/drone-bay-v1.png");
        barracksTexture=GD.Load<Texture2D>("res://Assets/Buildings/barracks-v1.png");
        factoryTexture=GD.Load<Texture2D>("res://Assets/Buildings/vehicle-factory-v1.png");
        fusionTexture=GD.Load<Texture2D>("res://Assets/Buildings/fusion-plant-v1.png");
        turretPlatformTexture=GD.Load<Texture2D>("res://Assets/Buildings/turret-platform-v1.png");
        groundTexture=GD.Load<Texture2D>("res://Assets/Terrain/earth-v1.png");
        LoadEnvironmentArt();
        LoadFactionArt();LoadFactionTankAtlases();LoadFactionAircraftAtlases();LoadFactionArtilleryAtlases();LoadFactionRepairAtlases();LoadFactionHarvesterAtlases();
        if(OS.GetCmdlineUserArgs().Contains("--faction-art-load-audit"))
        {
            SetProcess(false);
            bool loaded=factionBuildingArt.Count==23&&factionBuildingArt.Values.All(t=>t!=null&&t.GetWidth()>0)&&factionTankAtlases.Count==3&&factionAircraftAtlases.Count==3&&factionArtilleryAtlases.Count==3&&factionRepairAtlases.Count==3&&factionHarvesterAtlases.Count==3&&
                factionRenderedBodies.Count==Factions.Playable.Sum(f=>RenderedBodies.Count(k=>FactionRoster.Get(f,k).Available));
            // Counts only prove that the sets which were expected did load. This proves the other direction:
            // every kind a playable faction can own reaches the screen with art, so a new Kind cannot ship
            // invisible while every count above still matches.
            bool HasArt(Faction faction,Kind kind)
            {
                if(factionRenderedBodies.ContainsKey((faction,kind)))return true;
                if(FactionBuildingTexture(kind,faction)!=null)return true;
                // Structure sprites that are shared by every faction live in their own fields, reached
                // through RawBuildingSprite, not in the per-faction building dictionary.
                if(RawBuildingSprite(kind).Texture!=null)return true;
                // The five original unit categories still keep a dictionary each rather than the shared
                // keyed set. Infantry now belongs to that shared rendered-body set.
                return kind switch
                {
                    Kind.Tank=>factionTankAtlases.ContainsKey(faction),
                    Kind.Artillery=>factionArtilleryAtlases.ContainsKey(faction),
                    Kind.Medic=>factionRepairAtlases.ContainsKey(faction),
                    Kind.Harvester=>factionHarvesterAtlases.ContainsKey(faction),
                    Kind.Hornet=>factionAircraftAtlases.ContainsKey(faction),
                    _=>false,
                };
            }
            var unartworked=new List<string>();int checkedPairs=0;
            foreach(var kind in Enum.GetValues<Kind>())
            foreach(var faction in Factions.Playable)
            {
                if(!FactionRoster.Get(faction,kind).Available)continue;
                checkedPairs++;
                if(!HasArt(faction,kind))unartworked.Add($"{faction}/{kind}");
            }
            loaded=loaded&&unartworked.Count==0;
            GD.Print(loaded?$"FACTION_ART_LOAD_OK every kind a faction can own has art ({checkedPairs} faction/kind pairs checked): twenty-three structure sprites, three tank, three aircraft, three artillery, three repair, three harvester and {factionRenderedBodies.Count} rendered bodies":
                $"FACTION_ART_LOAD_FAILED strike={factionRenderedBodies.Count}/{Factions.Playable.Sum(f=>RenderedBodies.Count(k=>FactionRoster.Get(f,k).Available))} unartworked=[{string.Join(", ",unartworked)}]");
            GetTree().Quit(loaded?0:1);return;
        }
        commandHub=GD.Load<Texture2D>("res://Assets/Buildings/command-hub-v1.png");
        SetupAudio();
        DisplayServer.WindowSetTitle("SIGNAL FRONT - Local Intelligence");
        ui=new Control{MouseFilter=Control.MouseFilterEnum.Ignore,Theme=CreateInterfaceTheme()};AddChild(ui);
        hud=LabelAt(ui,"",new(28,22),new(920,48),13,new Color(UiPalette.Ink));
        SetupEconomyUI();
        // Created before the ability buttons so the panel draws behind them.
        SetupAbilityPanel();
        SetupStormButton();
        SetupWarheadButton();
        SetupChronoFieldButtons();
        SetupTransportButton();
        SetupMainMenu();
        SetupDebrief();
        SetupModelProviderUI();
        SetupParticipantLobby();SetupParticipantProfiles();SetupParticipantView();SetupJev();
        sidebar.Visible=false;
        supportButton=ButtonAt(ui,"Support [R]",new(205,105),new(300,32),BeginSupport);supportButton.Visible=false;supportButton.TooltipText=Loc.T("Operational factory, full power, $400. 90s cooldown, 2.5s warning. Interrupt by destroying/disabling the factory or cutting power.");
        SetupAiDiagnostics();
        SetupAudioSettings();
        SetupFieldManual();
        SetupMapPicker();
        SetupReplayBrowser();
        SetupReplayOrdersPanel();
        SetupReplayDiagnosticsPanel();
        SetupReplayComparisonPanel();
        SetupReplayDiffPanel();
        LoadSessionSettings();
        SetupCoreAlert();
        SetupFocusPause();
        droneBodyBakeTask=BakeDroneBodies();
        ApplyResponsiveLayout();
        GetViewport().SizeChanged+=ApplyResponsiveLayout;
        if(OS.GetCmdlineUserArgs().Contains("--resource-review")){SetProcess(false);_=ReviewResources();return;}
        if(OS.GetCmdlineUserArgs().Contains("--jev-live-audit")||OS.GetCmdlineUserArgs().Contains("--jev-ui-audit")){SetProcess(false);_=AuditJev(OS.GetCmdlineUserArgs().Contains("--jev-live-audit"));return;}
        if(OS.GetCmdlineUserArgs().Contains("--naval-training-audit")){SetProcess(false);_=AuditNavalTraining();return;}
        if(OS.GetCmdlineUserArgs().Contains("--tutorial-flow-audit")){SetProcess(false);_=AuditTutorialFlow();return;}
        if(OS.GetCmdlineUserArgs().Contains("--dialog-layout-audit")){SetProcess(false);_=AuditDialogLayout();return;}
        if(OS.GetCmdlineUserArgs().Contains("--quit-flow-audit"))
        {RequestQuit();GD.Print("QUIT_CONFIRM_SENT");quitDialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);return;}
        if(OS.GetCmdlineUserArgs().Contains("--aircraft-performance-audit")){SetProcess(false);_=AuditAircraftPerformance();return;}
        if(OS.GetCmdlineUserArgs().Contains("--faction-aircraft-audit")){SetProcess(false);_=AuditFactionAircraft();return;}
        if(OS.GetCmdlineUserArgs().Contains("--faction-artillery-audit")){SetProcess(false);_=AuditFactionArtillery();return;}
        if(OS.GetCmdlineUserArgs().Contains("--faction-tank-audit")){SetProcess(false);_=AuditFactionTanks();return;}
        if(OS.GetCmdlineUserArgs().Contains("--unit-presence-review")){SetProcess(false);_=AuditUnitPresence();return;}
        if(OS.GetCmdlineUserArgs().Contains("--environment-review")){SetProcess(false);_=AuditEnvironmentReview();return;}
        if(OS.GetCmdlineUserArgs().Contains("--terrain-audit")){SetProcess(false);_=AuditTerrainRendering();return;}
        if(OS.GetCmdlineUserArgs().Contains("--replay-benchmark")){SetProcess(false);QuitWithAudio(ReplayBenchmark.Run());return;}
        if(OS.GetCmdlineUserArgs().Contains("--replay-compare")){SetProcess(false);QuitWithAudio(ReplayComparisonCli.Run(GD.Print,GD.PrintErr));return;}
        if(OS.GetCmdlineUserArgs().Any(arg=>arg.StartsWith("--skirmish-compare=",StringComparison.Ordinal))){SetProcess(false);QuitWithAudio(SkirmishCompare.Run(GD.Print,GD.PrintErr));return;}
        if(OS.GetCmdlineUserArgs().Any(arg=>arg.StartsWith("--replay-diff=",StringComparison.Ordinal))){SetProcess(false);QuitWithAudio(ReplayDiffIO.Run(GD.Print,GD.PrintErr));return;}
        if(OS.GetCmdlineUserArgs().Any(arg=>arg.StartsWith("--prune-recordings=",StringComparison.Ordinal))){SetProcess(false);QuitWithAudio(ReplayStorage.Run(GD.Print,GD.PrintErr));return;}
        if(OS.GetCmdlineUserArgs().Contains("--replay-storage")){SetProcess(false);QuitWithAudio(ReplayStorage.RunStorage(GD.Print,GD.PrintErr));return;}
        if(OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--replay-verify=",StringComparison.Ordinal)) is { } replayVerifyArg)
        {
            SetProcess(false);
            int exit=ReplayFileVerifier.Run(replayVerifyArg["--replay-verify=".Length..],GD.Print,GD.PrintErr);
            QuitWithAudio(exit);return;
        }
        if(OS.GetCmdlineUserArgs().Contains("--camera-render-audit")||OS.GetCmdlineUserArgs().Contains("--photon-render-audit")){_=AuditCameraRendering();return;}
        if(OS.GetCmdlineUserArgs().Contains("--music-audit")){SetProcess(false);_=AuditMusic();return;}
        if(OS.GetCmdlineUserArgs().Contains("--native-match-audit")){_=AuditNativeMatch();return;}
        if(OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--participant-native-stress=")) is {} nativeStress)
        {SetProcess(false);_=AuditParticipantNativeStress(int.Parse(nativeStress.Split('=')[1]));return;}
        if(persistenceStage!=null){SetProcess(false);_=AuditParticipantPersistence(persistenceStage.Split('=',2)[1]);return;}
        if(OS.GetCmdlineUserArgs().Contains("--three-faction-ui-audit")){SetProcess(false);_=AuditThreeFactionUI();return;}
        if(OS.GetCmdlineUserArgs().Contains("--participant-lobby-audit")){SetProcess(false);_=AuditParticipantLobby();return;}
        if(OS.GetCmdlineUserArgs().Contains("--participant-replay-audit")){SetProcess(false);_=AuditParticipantReplay();return;}
        if(OS.GetCmdlineUserArgs().Contains("--participant-load-recording-audit"))
        {
            SetProcess(false);
            try{AuditSaveEntry();AuditParticipantLoadRecording();QuitWithAudio();}
            catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
            return;
        }
        if(OS.GetCmdlineUserArgs().Contains("--super-command-audit"))
        {
            SetProcess(false);
            try{AuditSuperCommand();QuitWithAudio();}catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
            return;
        }
        if(OS.GetCmdlineUserArgs().Contains("--provider-ui-audit")){SetProcess(false);_=AuditModelProviderUI();return;}
        if(OS.GetCmdlineUserArgs().Contains("--ui-layout-audit")){SetProcess(false);_=AuditUiLayout();return;}
        if(OS.GetCmdlineUserArgs().Contains("--locale-audit")){SetProcess(false);_=AuditLocale();return;}
        if(OS.GetCmdlineUserArgs().Contains("--superweapon-audit")){SetProcess(false);_=AuditSuperweapon();return;}
        if(OS.GetCmdlineUserArgs().Contains("--effects-audit")){_=AuditEffects();return;}
        if(OS.GetCmdlineUserArgs().Contains("--unit-draw-benchmark")){_=AuditUnitDrawBenchmark();return;}
        if(OS.GetCmdlineUserArgs().Contains("--ui-capture")){_=AuditUiCapture();return;}
        if(OS.GetCmdlineUserArgs().Contains("--ui-glyph-audit")){_=AuditUiGlyphs();return;}
        if(OS.GetCmdlineUserArgs().Contains("--strike-air-audit")){SetProcess(false);_=AuditStrikeAir();return;}
        if(OS.GetCmdlineUserArgs().Contains("--air-controls-fixture")||OS.GetCmdlineUserArgs().Contains("--hornet-controls-fixture"))StartAirControlsFixture();else _=RefreshModels();
    }
    private Control Panel(Control parent,Vector2 p,Vector2 size,Color color)
    {var c=new Panel{Position=p,Size=size};var s=new StyleBoxFlat{BgColor=color,BorderColor=new Color(UiPalette.Border),BorderWidthBottom=1,BorderWidthTop=1,BorderWidthLeft=1,BorderWidthRight=1,CornerRadiusTopLeft=6,CornerRadiusTopRight=6,CornerRadiusBottomLeft=6,CornerRadiusBottomRight=6};c.AddThemeStyleboxOverride("panel",s);parent.AddChild(c);return c;}
    private Font font=>Loc.File;
    private Color PaperLabelColor(Node parent,Color? color)
    {
        for(Node? node=parent;node!=null;node=node.GetParent())
            if(node.HasMeta("paper_surface"))
                return color==muted?new Color(UiPalette.PaperMuted):color==cyan||color==UiPalette.Technology?new Color("086777")
                    :color==red?new Color("a43d2d"):new Color(UiPalette.Ink);
        return color??UiPalette.Foreground;
    }
    private Label LabelAt(Control parent,string text,Vector2 p,Vector2 size,int fs,Color? color=null)
    {var l=new Label{Position=p,Size=size,AutowrapMode=TextServer.AutowrapMode.WordSmart,MouseFilter=Control.MouseFilterEnum.Ignore};l.AddThemeFontSizeOverride("font_size",fs);l.AddThemeColorOverride("font_color",PaperLabelColor(parent,color));parent.AddChild(l);Loc.Bind(l,text);return l;}
    private Button ButtonAt(Control parent,string text,Vector2 p,Vector2 size,Action action)
    {var b=new Button{Position=p,Size=size,FocusMode=Control.FocusModeEnum.None};b.Pressed+=()=>{action();PlayCue("click");};parent.AddChild(b);Loc.Bind(b,text);return b;}
    private const string RulesOnlyModel="Rules only (no model)";
    // Stored model identifiers remain stable across language switches and old saves.
    private void AddModelChoice(string name)
    {
        models.AddItem(name==RulesOnlyModel?Loc.T(RulesOnlyModel):name);
        models.SetItemMetadata(models.ItemCount-1,name);
    }
    private string ModelChoiceName(int index)
    {
        var metadata=models.GetItemMetadata(index);
        return metadata.VariantType==Variant.Type.String?metadata.AsString():models.GetItemText(index);
    }
    private void RefreshModelChoiceLabels()
    {
        for(int index=0;index<models.ItemCount;index++)
        {
            string name=ModelChoiceName(index);
            models.SetItemText(index,name==RulesOnlyModel?Loc.T(RulesOnlyModel):name);
        }
    }
    private int modelRefreshRevision;
    private void ApplyModelList(int revision,string[] list)
    {
        if(revision!=modelRefreshRevision)return;
        string selectedMode=models.Selected>=0?ModelChoiceName(models.Selected):RulesOnlyModel;
        models.Clear();AddModelChoice(RulesOnlyModel);
        foreach(var name in list.Where(name=>!string.IsNullOrWhiteSpace(name)&&name!=RulesOnlyModel).Distinct())AddModelChoice(name);
        EnsureCompatibleModel();models.Select(0);
        // A session restore wins over the previous in-memory selection: the list only exists now.
        string wanted=SavedModelName.Length>0&&SavedModelName!=RulesOnlyModel?SavedModelName:selectedMode;
        for(int i=1;i<models.ItemCount;i++)if(ModelChoiceName(i)==wanted){models.Select(i);break;}
        start.Disabled=false;UpdateMenuAiControls();
        connection.Text=Loc.T(models.ItemCount>1?"Choose rules only, Ollama, or a configured API.":"No local model found. Rules-only skirmish is ready.");
    }
    private void UpdateMenuAiControls()
    {
        if(interval==null||requestGapLabel==null)return;
        bool hybrid=models.Selected>=0&&ModelChoiceName(models.Selected)!=RulesOnlyModel;
        interval.Editable=hybrid;interval.Visible=hybrid;
        models.TooltipText=Loc.T("Optional local AI: start with a small model. Larger models can slow the game while generating. Choose Rules only for offline play without model load.");
        Loc.Bind(requestGapLabel,hybrid?"Request gap (0.5 - 5s)":"Local rules / No model requests");
        requestGapLabel.Size=new Vector2(MenuContentWidth,18);
        interval.TooltipText=Loc.T("Minimum gap between local model requests. Unit reactions continue between requests.");
        UpdateMenuStartHint();
    }
    private async Task RefreshModels()
    {
        int revision=++modelRefreshRevision;
        if(models.ItemCount==0){AddModelChoice(RulesOnlyModel);models.Select(0);}
        EnsureCompatibleModel();start.Disabled=false;UpdateMenuAiControls();connection.Text="Play is available. Checking optional Ollama models...";
        try{ApplyModelList(revision,await brain.Models(lifetime.Token));}
        catch(Exception e)
        {
            if(revision==modelRefreshRevision)connection.Text="Ollama offline. Rules only and configured API remain available.";
            GD.Print(e.Message);
        }
    }
    private void StartMatch()
    {
        AutoSaveRecording("New match started");
        battleZoom=1;battleOffset=Vector2.Zero;panningBattle=false;
        if(models.ItemCount==0)return;
        airControlsFixture=false;drillMode=false;tutorial=null;navalTraining=false;
        session.Cancel();session.Dispose();session=new();pending=null;sim=new(mapChoice.Selected,Factions.FromChoice(factionChoice.Selected),Factions.DefaultOpponent(Factions.FromChoice(factionChoice.Selected)),startingCredits:startingFunds,wideOreFields:true){Difficulty=(OpponentDifficulty)difficultyChoice.Selected};targetingSupport=false;buildTab.Visible=true;trainTab.Visible=false;selected.Clear();groups.Clear();placing=null;commandFeedbackUntil=-1;requests=0;ResetAiMetrics();cursor=0;nextDecision=0;accumulator=0;
        model=ModelChoiceName(models.Selected);tactical=level.Selected==0;foreach(var u in sim.Units)u.AiLevel=tactical?1:0;foreach(var t in sim.Teams)t.DefaultAi=tactical?1:0;decisionInterval=(float)interval.Value;
        running=true;paused=false;attackMove=false;menu.Visible=false;result.Visible=false;sidebar.Visible=true;status=Loc.T(model==RulesOnlyModel?"Rules active / manual tactical commands":"Preparing unit decisions");lastEvent=Loc.T("Right-click to command. Q returns AI control.");
        ResetBattleCamera();
        // Building the terrain caches here rather than on the first battle draw keeps a one-off ~18 ms build
        // out of the first rendered frame: measured at 4K the first frame spent 32 ms drawing against 17 ms
        // afterwards, and the terrain pass alone accounted for 18 ms of the first three frames.
        RefreshTerrainStyle();
        GD.Print($"MATCH_START model={model} tactical={tactical}");
    }
    private void ShowMenu(){StopJev();StopParticipantModels();SaveSessionSettings();AutoSaveRecording("Left the match");airControlsFixture=false;running=false;paused=false;session.Cancel();ResetTrackedRequest();pending=null;menu.Visible=true;sidebar.Visible=false;result.Visible=false;mapPicker.Visible=false;SelectMenuTab(false);SyncMapEntry();RefreshSaveEntry();UpdateMenuAiControls();}
    // F6 toggles recording. The log is written next to the player's settings when recording stops.
    private string? replayStartSnapshot;
    // The path of the last recording saved this session, so tests and the event feed can name the file
    // instead of guessing which one is newest.
    public string LastSavedReplayPath="";
    private bool replayRuleLayer=true;
    private readonly System.Collections.Generic.List<(int Tick,ulong Hash)> replayHashes=new();
    private void ToggleReplayRecording()
    {
        if(!running||sim.Finished){lastEvent=Loc.T("Start a match before recording a replay.");return;}
        if(!replayRecording)
        {
            if(sim.Participants!=null)sim.ResetPathPlanning();
            sim.Replay.Clear();sim.Recording=true;replayRecording=true;replayStartedUtc=DateTime.UtcNow.ToString("O");
            replayStartSnapshot=SaveGame.Encode(sim.Snapshot(model,tactical,decisionInterval));replayHashes.Clear();
            replayRuleLayer=!(airControlsFixture||drillMode||(tutorial!=null&&tutorial.Stage!=10));
            lastEvent=Loc.T("Recording a replay. It is saved when you stop, when the match ends, or when you leave.");
            return;
        }
        StopReplayRecording("Recording stopped");
    }
    // A recording is never silently lost: the match ending, leaving for the menu, quitting the game and
    // closing the window all save it first. The log is built from the snapshot captured when recording
    // started, so it stays valid even after the match has finished.
    private void AutoSaveRecording(string reason)
    {
        if(replayRecording)StopReplayRecording(reason);
    }
    private void StopReplayRecording(string reason)
    {
        sim.Recording=false;replayRecording=false;
        if(sim.Participants!=null)
        {
            if(replayHashes.Count>0&&replayHashes[^1].Tick==sim.TickIndex)replayHashes.RemoveAt(replayHashes.Count-1);
            replayHashes.Add((sim.TickIndex,sim.WorldHash()));
        }
        var log=new ReplayLog
        {
            Version=sim.Participants==null?1:2,
            CreatedUtc=replayStartedUtc,MapIndex=sim.MapIndex,
            PlayerFaction=(int)sim.Teams[0].Faction,EnemyFaction=(int)sim.Teams[1].Faction,
            Difficulty=sim.Difficulty,Model=model,Tactical=tactical,Gap=decisionInterval,
            InitialSnapshot=replayStartSnapshot,HybridRuleLayer=replayRuleLayer,Entries=sim.Replay.ToList(),Hashes=replayHashes.ToList(),
            MatchFinished=sim.Finished,Winner=sim.Winner,EndReason=sim.EndReason,FinalTicks=sim.TickIndex,
        };
        try
        {
            var path=ReplayIO.Save(log);
            LastSavedReplayPath=path;
            lastEvent=Loc.F("{0}: replay saved ({1} inputs, {2} hash samples) as {3}",reason,log.Entries.Count,log.Hashes.Count,System.IO.Path.GetFileName(path));
            GD.Print($"REPLAY_SAVED path={path} entries={log.Entries.Count} hashes={log.Hashes.Count}");
        }
        catch(Exception error){lastEvent=Loc.F("Replay could not be saved: {0}",error.Message);GD.PrintErr(error);}
        replayHashes.Clear();replayStartSnapshot=null;
    }
    // F7 opens the replay browser; a chosen recording plays back through the live renderer.
    private void ToggleReplayPlayback()
    {
        if(replaySession!=null){StopReplayPlayback();return;}
        ShowReplayBrowser();
    }
    private void StartReplayPlayback(string path,ReplayLog log)
    {
        try
        {
            AutoSaveRecording("Playback started");StopParticipantModels();spectatorOwner=-1;
            replaySession=new ReplaySession(log);
            sim=replaySession.Sim;selected.Clear();groups.Clear();placing=null;pending=null;session.Cancel();
            running=true;paused=false;replayPaused=false;replaySpeed=1;replayScrubbing=false;replayHoverTick=-1;replayZoomLevel=0;replayDiagnosticTick=-1;replayPath=path;menu.Visible=false;result.Visible=false;sidebar.Visible=true;
            airControlsFixture=false;drillMode=false;tutorial=null;navalTraining=false;
            ResetBattleCamera();
            lastEvent=Loc.F("Replay: {0} / {1} inputs / {2}. Space pauses, 1-4 set speed, arrows seek, , and . step orders, Home/End jump, +/- or the wheel zoom the timeline, L lists the recorded orders, D writes a diagnostics bundle, Esc exits.",BattleMapName,log.Entries.Count,TimeText(replaySession.DurationTicks));
            GD.Print($"REPLAY_PLAYING path={path} entries={log.Entries.Count} hashes={log.Hashes.Count}");
        }
        catch(Exception error){lastEvent="Replay could not be read: "+error.Message;GD.PrintErr(error);}
    }
    // Seeking replays the recording to the requested point, so the hash comparison still guards the jump.
    private void SeekReplay(int tick,string label)
    {
        if(replaySession==null)return;
        replaySession.SeekTo(tick);
        sim=replaySession.Sim;
        lastEvent=Loc.F("{0}: {1} of {2}",label,TimeText(replaySession.Sim.TickIndex),TimeText(replaySession.DurationTicks))+(replaySession.Verified?"":Loc.T(" (hash mismatch)"));
    }
    private static string TimeText(int ticks)=>$"{(int)(ticks/30)/60:00}:{(int)(ticks/30)%60:00}";
    private void StopReplayPlayback()
    {
        var status=replaySession?.Status??"";
        replaySession=null;replayPaused=false;replaySpeed=1;replayScrubbing=false;replayHoverTick=-1;
        replayOrdersVisible=false;replayOrdersPanel.Visible=false;replayOrdersHighlight=-1;replayDiagnosticTick=-1;replayPath="";
        lastEvent=status.Length>0?Loc.T(status):Loc.T("Replay stopped.");
        ShowMenu();
    }
    private void TogglePause(){if(running&&!sim.Finished){paused=!paused;dragging=false;panningBattle=false;if(!paused)lastEvent=Loc.T("Battle resumed.");}}
    private void SelectAll(){selected.Clear();foreach(var u in sim.Units.Where(u=>u.Alive&&u.Team==0&&!u.Building&&u.Armed))selected.Add(u.Id);}
    private void Autonomy(){if(!running||sim.Finished||BattleSuspended)return;attackMove=false;if(tutorial!=null)tutorialReleased=true;if(drillMode){lastEvent=Loc.T("Training uses manual control. Right-click to move.");return;}foreach(var u in sim.Units.Where(u=>selected.Contains(u.Id)&&u.Alive)){sim.ReturnToAutonomy(u,model==RulesOnlyModel?Loc.T("Local reactions enabled; current task continues"):Loc.T("Awaiting next AI decision"));}nextDecision=0;lastEvent=model==RulesOnlyModel?"Manual lock released. Local reactions active; right-click to direct movement and attacks.":"AI control restored. Current actions continue until new orders arrive.";}
    private void Hold(){if(!running||sim.Finished||BattleSuspended)return;attackMove=false;foreach(var u in sim.Units.Where(u=>selected.Contains(u.Id)&&u.Alive)){sim.Order(u,"hold",-1,u.Position,Loc.T("Holding player position"),true);u.LockUntil=float.PositiveInfinity;}lastEvent=Loc.T("Holding position. Press Q to restore AI control.");}
    public override void _Process(double delta)
    {
        TickJev();
        long processCallbackStarted=System.Diagnostics.Stopwatch.GetTimestamp();
        long allocMark=profileAllocations?GC.GetAllocatedBytesForCurrentThread():0;
        if(running&&!BattleSuspended&&(!sim.Finished||replaySession!=null))
        {
            accumulator+=MathF.Min((float)delta,.1f);
            if(replaySession!=null)
            {
                // Playback: each simulated step applies the recorded inputs for that tick, then runs the
                // same rule layer the live match ran, through the shared ReplaySession.
                if(!replayPaused)while(accumulator>=1f/30&&!replaySession.Finished)
                {
                    for(int step=0;step<replaySpeed&&!replaySession.Finished;step++)replaySession.Step();
                    accumulator-=1f/30;
                }
                else accumulator=0;
                UpdateReplayOrdersHighlight();
                if(!replaySession.Verified&&replayDiagnosticTick!=replaySession.DivergentTick)
                {
                    replayDiagnosticTick=replaySession.DivergentTick;
                    string bundle=ReplayDiagnostics.Write(replaySession,"in-game playback",replayPath);
                    lastEvent=Loc.F("Replay diverged at {0}:{1}. Diagnostics written to {2}",$"{(int)(replaySession.DivergentTick/30)/60:00}",$"{(int)(replaySession.DivergentTick/30)%60:00}",bundle);
                    GD.Print($"REPLAY_DIAGNOSTICS path={bundle} tick={replaySession.DivergentTick}");
                }
                if(replaySession.Finished)lastEvent=Loc.T(replaySession.Status);
                string window=ReplaySpan<ReplayDuration?Loc.F(" / view {0}-{1}",TimeText(ReplayViewStart),TimeText(ReplayViewStart+ReplaySpan)):"";
                UpdateParticipantView();
                hud.Text=Loc.F("REPLAY / {0} / {1} of {2} / {3}% / x{4}{5}{6}",BattleMapName.ToUpperInvariant(),TimeText(sim.TickIndex),TimeText(replaySession.DurationTicks),replaySession.ProgressPercent,replaySpeed,window,Loc.T(replayPaused?" / PAUSED":""))+(replaySession.Verified?"":" / HASH MISMATCH");
                UpdateEconomyUI();QueueRedraw();return;
            }
            while(accumulator>=1f/30)
            {
                if(replayRecording&&sim.Participants!=null&&sim.TickIndex%30==0&&(replayHashes.Count==0||replayHashes[^1].Tick!=sim.TickIndex))
                    replayHashes.Add((sim.TickIndex,sim.WorldHash()));
                if(!airControlsFixture&&!drillMode&&(tutorial==null||tutorial.Stage==10))sim.TickHybridAi();
                sim.Tick(1f/30);accumulator-=1f/30;
                if(replayRecording&&sim.Participants==null&&sim.TickIndex%30==0&&(replayHashes.Count==0||replayHashes[^1].Tick!=sim.TickIndex))
                    replayHashes.Add((sim.TickIndex,sim.WorldHash()));
                if(pauseOnDestruction&&sim.Destructions.Any(e=>(e.SeenBy&1)!=0&&ViewerVisible(e.Position))){paused=true;pauseOnDestruction=false;accumulator=0;break;}}
            UpdateSiegeDrill();
            UpdateTutorial();
            UpdateNavalTraining();
            TickParticipantModels();
            CancelObsoleteRequest();
            if(pending?.IsCompleted==true)
            {
                var response=pending.GetAwaiter().GetResult();nextAiDiagnosticsAt=0;pending=null;requests++;inFlight=Array.Empty<int>();
                requestCancellation?.Dispose();requestCancellation=null;
                if(!obsoleteRequestCancelled&&response.Error==""){lastInference=response;inferenceSamples.Enqueue(response.Seconds);while(inferenceSamples.Count>64)inferenceSamples.Dequeue();}
                if(obsoleteRequestCancelled){cancelledObsoleteCalls++;status="Obsolete request cancelled / replanning";GD.Print("OLLAMA_OBSOLETE_CANCELLED");}
                else if(response.Error!=""){failedCalls++;consecutiveModelFailures=Math.Min(4,consecutiveModelFailures+1);modelRetryAt=sim.Time+Math.Min(30,5*(1<<(consecutiveModelFailures-1)));status="Model offline / local rules active";lastEvent="Model unavailable. Local reactions and your orders remain active.";GD.Print("OLLAMA_ERROR "+response.Error);}
                else {bool recovered=consecutiveModelFailures>0;consecutiveModelFailures=0;modelRetryAt=0;if(recovered)lastEvent="Model reconnected. Hybrid tactics restored.";long applyBegan=nativeMatchAudit?System.Diagnostics.Stopwatch.GetTimestamp():0;int count=0;foreach(var d in response.Decisions){bool accepted=sim.Apply(d.Id,d.Revision,d.Action,d.Target,d.Reason,true,out var rejection);AuditSupportDecision(d,accepted);if(accepted)count++;else GD.Print($"OLLAMA_REJECT unit={d.Id} action={d.Action} target={d.Target} reason={rejection}");}if(nativeMatchAudit){double applyMilliseconds=System.Diagnostics.Stopwatch.GetElapsedTime(applyBegan).TotalMilliseconds;nativeApplyReplies++;nativeApplyMilliseconds+=applyMilliseconds;nativeApplyMaxMilliseconds=Math.Max(nativeApplyMaxMilliseconds,applyMilliseconds);}rejectedOrders+=response.Decisions.Count()-count;status=$"Received {count} / {response.Seconds:F1}s";GD.Print($"OLLAMA_APPLIED {count} latency={response.Seconds:F1} inputTokens={response.PromptTokens} outputTokens={response.OutputTokens} prefill={response.PromptSeconds:F2}s generation={response.OutputSeconds:F2}s total={sim.Applied}");}
                nextDecision=sim.Time+(obsoleteRequestCancelled?0:decisionInterval);
            }
            if(sim.Participants==null&&model!=RulesOnlyModel&&!sim.Finished&&!airControlsFixture&&!drillMode&&(tutorial==null||tutorial.Stage==10)&&pending==null&&sim.Time>=nextDecision&&sim.Time>=modelRetryAt)
            {
                bool adaptive=!OS.GetCmdlineUserArgs().Contains("--fixed-batches");
                bool supportCohorts=OS.GetCmdlineUserArgs().Contains("--support-cohorts");
                var batch=AiScheduling.Next(sim,adaptive,supportCohorts);
                if(batch.Length>0){foreach(var u in batch){GD.Print($"OLLAMA_REQUEST unit={u.Id} kind={u.Kind} team={u.Team} at={sim.Time:F1} schedulingAge={AiScheduling.Age(u,sim.Time):F1} priority={AiScheduling.Priority(u,sim.Time):F1} trigger={sim.AiReviewReason(u)}");sim.BeginAiRequest(u);}inFlight=batch.Select(u=>u.Id).ToArray();inferenceStarted=Time.GetTicksMsec();nextAiDiagnosticsAt=0;pending=brain.Decide(model,sim,batch,true,BeginTrackedRequest(batch),includeReason:false,leanFacts:OS.GetCmdlineUserArgs().Contains("--lean-facts"),keyedOutput:adaptive,packedGround:supportCohorts&&adaptive&&batch.All(u=>u.Kind==Kind.Medic));status="Local rules active / awaiting model...";}else nextDecision=sim.Time+1;
            }

        }
            if(running&&sim.Finished&&!result.Visible){AutoSaveRecording("Match complete");session.Cancel();ResetTrackedRequest();pending=null;status="Match complete";result.Visible=true;sidebar.Visible=false;UpdateDebrief();GD.Print($"MATCH_END winner={sim.Winner} time={sim.Time} decisions={sim.Applied}");}
        if(profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();allocProcessSim+=allocNow-allocMark;allocMark=allocNow;}
        if(!sim.Finished)destructionAfterEnd=0;else if(running&&!paused)destructionAfterEnd+=MathF.Min((float)delta,.1f);
        selected.RemoveWhere(id=>sim.Get(id)==null);
        UpdateAudio();
        UpdateMusic(delta);
        if(profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();allocUiAudio+=allocNow-allocMark;allocMark=allocNow;}
        UpdateCoreAlert();
        TrackLastEvent();
        if(profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();allocUiAlert+=allocNow-allocMark;allocMark=allocNow;}
        UpdateEconomyUI();
        if(profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();allocUiEconomy+=allocNow-allocMark;allocMark=allocNow;}
        if(running&&drillMode){hud.Text=Loc.T("ARTILLERY DRILL / Destroy the training battery");economyHint.Text=Loc.T("Dodge rings / close within 2.5 tiles");feed.Text=Loc.T("Right-click to move. Approach the battery to exploit its minimum range.");}
        UpdateSupportUI();
        UpdateStormButton();
        UpdateWarheadButton();
        UpdateChronoFieldButtons();
        UpdateTransportButton();
        if(profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();allocUiSupport+=allocNow-allocMark;allocMark=allocNow;}
        UpdateAiDiagnostics();
        UpdateParticipantView();
        if(profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();allocUiAi+=allocNow-allocMark;allocMark=allocNow;}
        UpdateTutorialUI();
        UpdateNavalTrainingUI();
        if(airControlsFixture)hud.Text=Loc.T("DEV AIR CONTROLS / Manual fixture / AI disabled");
        EdgeScroll((float)delta);
        if(profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();allocProcessUi+=allocNow-allocMark;allocMark=allocNow;}
        QueueRedraw();
        if(profileAllocations){allocProcessOther+=GC.GetAllocatedBytesForCurrentThread()-allocMark;allocFrames++;}
        LastProcessMilliseconds=System.Diagnostics.Stopwatch.GetElapsedTime(processCallbackStarted).TotalMilliseconds;
    }
    public override void _UnhandledInput(InputEvent e)
    {
        if(superCommandDialog?.Visible==true)return;
        if(e is InputEventKey commandKey&&commandKey.Pressed&&!commandKey.Echo&&commandKey.Keycode==Key.Slash&&!commandKey.ShiftPressed)
        {OpenSuperCommand();GetViewport().SetInputAsHandled();return;}
        if(battleOptions.GetPopup().Visible)return;
        // During playback the only controls are pause, speed, hash status and exit: a recorded match has
        // to run exactly as recorded, so orders, selection and camera keys are ignored.
        if(replaySession!=null)
        {
            if(e is InputEventKey replayKey&&replayKey.Pressed&&!replayKey.Echo)
            {
                // While the recorded-order list is open the arrows and Enter belong to the list, so a
                // viewer can walk the decisions without the view jumping between them.
                if(replayOrdersVisible&&replayKey.Keycode!=Key.L&&ReplayOrdersKey(replayKey.Keycode))
                {
                    GetViewport().SetInputAsHandled();
                    return;
                }
                int step=replayKey.ShiftPressed?30*30:5*30;
                switch(replayKey.Keycode)
                {
                    case Key.Escape:StopReplayPlayback();break;
                    case Key.Space:replayPaused=!replayPaused;lastEvent=Loc.T(replayPaused?"Replay paused.":"Replay running.");break;
                    case Key.Key1:replaySpeed=1;break;
                    case Key.Key2:replaySpeed=2;break;
                    case Key.Key3:replaySpeed=4;break;
                    case Key.Key4:replaySpeed=8;break;
                    case Key.F7:StopReplayPlayback();break;
                    case Key.Left:SeekReplay(replaySession.Sim.TickIndex-step,$"Back {step/30}s");break;
                    case Key.Right:SeekReplay(replaySession.Sim.TickIndex+step,$"Forward {step/30}s");break;
                    case Key.Home:SeekReplay(0,"Back to the start");break;
                    case Key.End:SeekReplay(replaySession.DurationTicks,"Jump to the end");break;
                    case Key.Comma:SeekReplay(replaySession.PreviousEntryTick(),"Previous order");break;
                    case Key.Period:SeekReplay(replaySession.NextEntryTick(),"Next order");break;
                    case Key.L:ToggleReplayOrders();break;
                    case Key.K:ToggleReplayDiagnostics();break;
                    case Key.J:ToggleReplayComparison();break;
                    case Key.Y:ToggleReplayDiff();break;
                    case Key.D:
                    {
                        string bundle=ReplayDiagnostics.Write(replaySession,"manual snapshot",replayPath);
                        lastEvent=Loc.F("Replay diagnostics written to {0}",bundle);
                        break;
                    }
                    case Key.Equal:ZoomReplay(1);break;
                    case Key.Minus:ZoomReplay(-1);break;
                }
                GetViewport().SetInputAsHandled();
                return;
            }
            var timeline=ReplayTimelineRect;
            if(e is InputEventMouseButton replayButton&&replayButton.ButtonIndex==MouseButton.Left)
            {
                if(replayButton.Pressed&&timeline.Grow(4).HasPoint(replayButton.Position))
                {
                    // Scrubbing previews the position while the button is held and replays to it on
                    // release: seeking is a re-simulation, so doing it on every motion event would stutter.
                    replayScrubbing=true;replayScrubTick=ReplayTickAt(replayButton.Position.X);replayPaused=true;
                    lastEvent=Loc.F("Scrub to {0} of {1}",TimeText(replayScrubTick),TimeText(replaySession.DurationTicks));
                }
                else if(!replayButton.Pressed&&replayScrubbing)
                {
                    replayScrubbing=false;SeekReplay(replayScrubTick,"Scrubbed");
                }
                GetViewport().SetInputAsHandled();
                return;
            }
            if(e is InputEventMouseButton wheel&&(wheel.ButtonIndex==MouseButton.WheelUp||wheel.ButtonIndex==MouseButton.WheelDown))
            {
                if(wheel.Pressed)ZoomReplay(wheel.ButtonIndex==MouseButton.WheelUp?1:-1);
                GetViewport().SetInputAsHandled();
                return;
            }
            if(e is InputEventMouseMotion replayMotion)
            {
                bool overlapping=timeline.Grow(4).HasPoint(replayMotion.Position);
                if(replayScrubbing)
                {
                    replayScrubTick=ReplayTickAt(replayMotion.Position.X);
                    var (nearest,label)=NearestReplayOrder(replayScrubTick);
                    lastEvent=Loc.F("Scrub to {0} of {1} / nearest order {2}",TimeText(replayScrubTick),TimeText(replaySession.DurationTicks),label);
                    _=nearest;
                }
                int hover=overlapping?ReplayTickAt(replayMotion.Position.X):-1;
                if(hover!=replayHoverTick)
                {
                    replayHoverTick=hover;
                    if(hover>=0)
                    {
                        var (nearest,label)=NearestReplayOrder(hover);
                        lastEvent=Loc.F("Timeline {0} / nearest order {1}",TimeText(hover),label);
                        _=nearest;
                    }
                }
                return;
            }
            return;
        }
        // The replay viewer panels stay reachable after playback has been left, so a recorded match can be
        // inspected (diff, comparison, diagnostics) without starting it again.
        if(e is InputEventKey viewerKey&&viewerKey.Pressed&&!viewerKey.Echo)
        {
            if(viewerKey.Keycode==Key.Y){ToggleReplayDiff();return;}
            if(viewerKey.Keycode==Key.J){ToggleReplayComparison();return;}
            if(viewerKey.Keycode==Key.K){ToggleReplayDiagnostics();return;}
        }
        if(e is InputEventKey displayKey&&displayKey.Pressed&&!displayKey.Echo&&displayKey.Keycode==Key.F11)
        {
            ToggleFullscreen();
            GetViewport().SetInputAsHandled();
            return;
        }
        if(quitDialog.Visible||providerDialog.Visible||participantLobby.Visible)return;
        if(mapPicker.Visible)
        {
            if(e is InputEventKey pickerKey&&pickerKey.Pressed&&pickerKey.Keycode==Key.Escape)MapPickerCancel();
            return;
        }
        if(replayBrowser.Visible)
        {
            if(e is InputEventKey browserKey&&browserKey.Pressed&&!browserKey.Echo)
            {
                if(browserKey.Keycode==Key.Escape){replayBrowser.Visible=false;return;}
                if(browserKey.Keycode==Key.Delete){DeleteSelectedReplay();return;}
                if(browserKey.Keycode==Key.Up)SelectReplayRow(replaySelected-1);
                if(browserKey.Keycode==Key.Down)SelectReplayRow(replaySelected+1);
                if(browserKey.Keycode==Key.Enter||browserKey.Keycode==Key.KpEnter)PlayReplayAt(replaySelected);
            }
            return;
        }
        if(e is InputEventKey manualKey&&manualKey.Pressed&&!manualKey.Echo&&(manualKey.Keycode==Key.F1||(fieldManual.Visible&&manualKey.Keycode==Key.Escape))){ToggleFieldManual();return;}
        if(fieldManual.Visible)return;
        if(e is InputEventKey audioKey&&audioKey.Pressed&&!audioKey.Echo&&(audioKey.Keycode==Key.F10||(audioSettings.Visible&&audioKey.Keycode==Key.Escape))){ToggleAudioSettings();return;}
        if(audioSettings.Visible)return;
        if(e is InputEventKey monitor&&monitor.Pressed&&!monitor.Echo&&monitor.Keycode==Key.F8){if(running&&!drillMode&&!sim.Finished)ToggleAiMonitor();return;}
        if(e is InputEventKey saveKey&&saveKey.Pressed&&!saveKey.Echo){if(saveKey.Keycode==Key.F5){QuickSave();return;}if(saveKey.Keycode==Key.F9){QuickLoad();return;}}
        if(e is InputEventKey replayHotkey&&replayHotkey.Pressed&&!replayHotkey.Echo)
        {
            if(replayHotkey.Keycode==Key.F6){ToggleReplayRecording();return;}
            if(replayHotkey.Keycode==Key.F7){ToggleReplayPlayback();return;}
        }
        if(!running||sim.Finished)return;
        if(paused&&e is InputEventMouseButton resumeClick&&resumeClick.Pressed&&resumeClick.ButtonIndex==MouseButton.Left&&PauseResumeBounds.HasPoint(resumeClick.Position))
        {TogglePause();return;}
        if(CameraInput(e))return;
        if(ParticipantSpectatorInput(e))return;
        if(paused&&e is InputEventKey resumeKey&&resumeKey.Pressed&&!resumeKey.Echo&&resumeKey.Keycode==Key.Pause)
        {TogglePause();return;}
        if(SupportInput(e))return;
        if(StormInput(e))return;
        if(WarheadInput(e))return;
        if(ChronoFieldInput(e))return;
        if(TransportInput(e))return;
        if(!paused&&EconomyInput(e))return;
        if(e is InputEventKey k&&k.Pressed&&!k.Echo)
        {
            // Escape opens the battle menu, which suspends play exactly like the original; pause
            // itself moved to the Pause key and Space became the jump-to-last-event key.
            if(k.Keycode==Key.Escape)
            {
                if(attackMove){attackMove=false;lastEvent=Loc.T("Attack-move cancelled.");return;}
                battleOptions.ShowPopup();return;
            }
            if(k.Keycode==Key.Pause){TogglePause();return;}
            if(k.Keycode==Key.Space){JumpToLastEvent();return;}
            if(paused)return;
            if(k.Keycode==Key.Tab)SelectAll();
            if(k.Keycode==Key.Q)Autonomy();
            if(k.Keycode==Key.H)Hold();
            if(k.Keycode==Key.S)StopOrder();
            if(k.Keycode==Key.G)GuardOrder();
            if(k.Keycode==Key.D)DeployOrder();
            if(k.Keycode==Key.X)ScatterOrder();
            if(k.Keycode==Key.A)attackMove=sim.Units.Any(u=>u.Alive&&u.Team==0&&!u.Building&&selected.Contains(u.Id));
            if(k.Keycode>=Key.Key0&&k.Keycode<=Key.Key9)
                UseControlGroup(k.Keycode==Key.Key0?9:(int)k.Keycode-(int)Key.Key1,k.CtrlPressed||k.MetaPressed,Time.GetTicksMsec());
        }
        if(paused)return;
        if(e is InputEventMouseMotion mm){mouse=mm.Position;}
        if(e is InputEventMouseButton b&&b.Position.X<BattleRight)
        {
            if(b.ButtonIndex==MouseButton.Left)
            {
                if(b.Pressed){dragging=true;dragStart=b.Position;mouse=b.Position;}
                else if(dragging)
                {
                    int previousSelection=selected.Count==1?selected.First():-1;
                    dragging=false;if(!b.ShiftPressed)selected.Clear();
                    var rect=new Rect2(dragStart,b.Position-dragStart).Abs();
                    var candidates=sim.Units.Where(u=>u.Team==0&&u.Alive);
                    if(rect.Size.Length()>8){foreach(var u in candidates.Where(u=>!u.Building&&rect.HasPoint(UnitScreen(u))))selected.Add(u.Id);}
                    else
                    {
                        var hit=b.AltPressed?CycleBuildingPick(candidates,b.Position,previousSelection):PickBattleUnit(candidates,b.Position);
                        if(hit!=null)selected.Add(hit.Id);
                        // Red Alert 2: a double click selects every unit of that type on screen.
                        ulong now=Time.GetTicksMsec();
                        if(hit!=null&&!hit.Building&&hit.Id==lastLeftClickUnit&&now-lastLeftClickAt<=DoubleClickWindowMilliseconds&&hit.Team==0)
                            SelectAllOfKind(hit);
                        else if(now-lastLeftClickAt>DoubleClickWindowMilliseconds||hit?.Id!=lastLeftClickUnit)
                        {lastLeftClickAt=now;lastLeftClickUnit=hit?.Id??-1;}
                    }
                }
            }
            if(b.ButtonIndex==MouseButton.Right&&!b.Pressed)
            {
                var p=SurfaceUnproject(b.Position);
                // Ctrl forces fire on whatever is under the pointer, visible or not, and forces a
                // plain move on empty ground, matching the original's force modifiers.
                bool force=b.CtrlPressed||b.MetaPressed;
                // Shift-queued orders: the unit finishes what it is doing, then works through the queue.
                // Relay capture and mining assignments stay direct orders because they are loops, not
                // steps the unit can finish.
                bool queue=b.ShiftPressed;
                var target=PickBattleUnit(sim.Units.Where(u=>sim.AreHostile(0,u.Team)&&(force||CanView(u))),b.Position);
                // Right-clicking a friendly lifter with troops selected boards them, which is the order a
                // transport game expects; the troops never receive a move order in that case.
                var ownLifter=target==null?PickBattleUnit(sim.Units.Where(u=>u.Alive&&u.Team==0&&u.Kind==Kind.Lifter&&selected.Contains(u.Id)==false),b.Position):null;
                if(ownLifter!=null&&selected.Count>0&&TryLoadOnto(ownLifter))return;
                if(target==null&&!sim.InAirBounds(p))return;
                var oreTarget=sim.Ores.Where(o=>ViewerExplored(o.Position)&&(o.FieldRadius>0?SurfaceUnproject(b.Position).DistanceTo(o.Position)<=o.FieldRadius:Project(o.Position).DistanceTo(b.Position)<25*battleZoom)).FirstOrDefault();
                var ordered=sim.Units.Where(u=>u.Alive&&!u.Building&&selected.Contains(u.Id)).ToArray();
                bool relayClicked=RelayHit(b.Position);
                var movers=ordered.Where(u=>!(relayClicked&&u.Kind is Kind.Infantry or Kind.Rocket)&&!(u.Kind==Kind.Harvester&&oreTarget!=null)).ToArray();
                var formation=target==null?sim.FormationSlots(movers,p):new Dictionary<int,Vector2>();
                bool miningCommand=false;int i=0;foreach(var u in ordered)
                {if(!queue&&u.Kind is Kind.Infantry or Kind.Rocket&&RelayHit(b.Position)){sim.Order(u,"capture",20000,sim.RelayPosition,"Player capture objective",true);i++;continue;}if(!queue&&u.Kind==Kind.Harvester&&oreTarget!=null){miningCommand=true;if(sim.AssignMining(u,oreTarget.Id,out lastEvent))i++;continue;}if(target==null&&!formation.ContainsKey(u.Id))continue;var goal=target!=null?p:formation[u.Id];sim.Order(u,target!=null&&u.Armed?"attack":attackMove&&!force?"advance":"move",target?.Id??-1,target?.Position??goal,queue?"Queued player order":"Player objective / Q returns AI control",true,queue);i++;}
                if(i>0){commandFeedbackPosition=target?.Position??p;commandFeedbackAttack=target!=null||attackMove;commandFeedbackUntil=sim.Time+1;}
                attackMove=false;if(!miningCommand)lastEvent=queue?Loc.F("{0} orders queued. They run in order as each finishes.",i):Loc.F("Orders sent to {0} units. Q restores AI control.",i);
            }
        }
    }
    private readonly Vector2[] diamondVertices=new Vector2[4];
    private void Diamond(Vector2 p,float x,float y,Color color)
    {
        diamondVertices[0]=p+new Vector2(0,-y);diamondVertices[1]=p+new Vector2(x,0);
        diamondVertices[2]=p+new Vector2(0,y);diamondVertices[3]=p+new Vector2(-x,0);
        DrawColoredPolygon(diamondVertices,color);
    }
    // A thin timeline across the bottom of the battlefield while a replay plays: progress, playhead and a
    // mark for every recorded order, so a viewer can see where the decisions are and jump between them.
    // One definition of the timeline geometry, shared by drawing and by the mouse handling, so a click
    // cannot land somewhere other than the track that is drawn. A match of an hour would otherwise crowd
    // hundreds of order marks into a few hundred pixels, so the track can zoom to a window around the
    // playhead; the whole recording stays visible as a thin context strip above it.
    private Rect2 ReplayTimelineRect=>new(8,BattleBottom-7,Mathf.Max(48,BattleRight-16),5);
    private Rect2 ReplayContextRect=>new(8,BattleBottom-6,Mathf.Max(48,BattleRight-16),3);
    private int replayZoomLevel;
    private int ReplayDuration=>replaySession?.DurationTicks??0;
    // Zoom spans are derived from the recording rather than a fixed ladder: a six-second fixture still gets
    // real zoom levels (halving), while a long match also gets minute and half-minute windows to find a
    // thirty-second moment in.
    private int[] ReplayZoomSpans
    {
        get
        {
            int duration=ReplayDuration;
            if(duration<=0)return new[]{1};
            var spans=new System.Collections.Generic.List<int>();
            for(int divisor=2;divisor<=16;divisor*=2)
            {
                int half=duration/divisor;
                if(half>=45&&!spans.Contains(half))spans.Add(half);
            }
            foreach(int seconds in new[]{600,300,120,60,30})
            {
                int span=seconds*30;
                if(span<duration&&!spans.Contains(span))spans.Add(span);
            }
            spans.Sort((a,b)=>b.CompareTo(a));
            return spans.Count==0?new[]{Math.Max(1,duration)}:spans.ToArray();
        }
    }
    private int ReplaySpan
    {
        get
        {
            int duration=ReplayDuration;
            if(duration<=0)return 1;
            if(replayZoomLevel<=0)return duration;
            var spans=ReplayZoomSpans;
            return spans[Math.Clamp(replayZoomLevel-1,0,spans.Length-1)];
        }
    }
    private int ReplayMaxZoomLevel=>ReplayZoomSpans.Length;
    private int ReplayViewStart
    {
        get
        {
            int duration=ReplayDuration,span=ReplaySpan;
            if(span>=duration)return 0;
            int playhead=replayScrubbing?replayScrubTick:replaySession?.Sim.TickIndex??0;
            return Math.Clamp(playhead-span/2,0,duration-span);
        }
    }
    private float ReplayXForTick(int tick,Rect2 rect)
    {
        int span=ReplaySpan;
        if(span<=0)return rect.Position.X;
        float progress=Mathf.Clamp((float)(tick-ReplayViewStart)/span,0,1);
        return rect.Position.X+rect.Size.X*progress;
    }
    private int ReplayTickAt(float x)
    {
        if(replaySession==null)return 0;
        var rect=ReplayTimelineRect;
        float progress=Mathf.Clamp((x-rect.Position.X)/Mathf.Max(1,rect.Size.X),0,1);
        return Math.Clamp(ReplayViewStart+(int)MathF.Round(progress*ReplaySpan),0,Math.Max(0,ReplayDuration));
    }
    private void ZoomReplay(int direction)
    {
        int previous=replayZoomLevel;
        replayZoomLevel=Math.Clamp(replayZoomLevel+direction,0,ReplayMaxZoomLevel);
        if(replayZoomLevel!=previous)
            lastEvent=Loc.F("Timeline view {0}-{1} of {2}",TimeText(ReplayViewStart),TimeText(ReplayViewStart+ReplaySpan),TimeText(ReplayDuration));
    }
    // The recorded order nearest a tick, used for the hover readout and the highlighted notch.
    private (int Tick,string Label) NearestReplayOrder(int tick)
    {
        if(replaySession==null||replaySession.Log.Entries.Count==0)return (0,"");
        var best=replaySession.Log.Entries[0];int bestDistance=Math.Abs(best.Tick-tick);
        foreach(var entry in replaySession.Log.Entries)
        {
            int distance=Math.Abs(entry.Tick-tick);
            if(distance<bestDistance){best=entry;bestDistance=distance;}
        }
        return (best.Tick,$"{TimeText(best.Tick)} {best.Action} unit {best.UnitId}");
    }
    private void DrawReplayTimeline()
    {
        if(replaySession==null||!running)return;
        float left=8,right=Mathf.Max(left+40,BattleRight-8),y=BattleBottom-7,height=5;
        var track=new Rect2(left,y,right-left,height);
        int duration=ReplayDuration,span=ReplaySpan,viewStart=ReplayViewStart;
        // Whole-recording context strip with a bracket for the visible window.
        if(span<duration)
        {
            DrawRect(ReplayContextRect,new Color(ink,.8f));
            float bracketStart=left+(right-left)*Mathf.Clamp((float)viewStart/duration,0,1);
            float bracketWidth=(right-left)*Mathf.Clamp((float)span/duration,0,1);
            DrawRect(new Rect2(bracketStart,ReplayContextRect.Position.Y,Mathf.Max(2,bracketWidth),ReplayContextRect.Size.Y),new Color(cyan,.75f));
        }
        DrawRect(track,new Color(ink,.85f));
        int playhead=replayScrubbing?replayScrubTick:replaySession.Sim.TickIndex;
        float head=ReplayXForTick(playhead,track);
        DrawRect(new Rect2(left+1,y+1,Mathf.Max(0,head-left-1),height-2),cyan);
        foreach(var entry in replaySession.Log.Entries)
        {
            if(entry.Tick<viewStart||entry.Tick>viewStart+span)continue;
            float x=ReplayXForTick(entry.Tick,track);
            DrawRect(new Rect2(x,y-2,1,height+4),new Color(1,1,1,.55f));
        }
        if(replayHoverTick>=0)
        {
            var (tick,_)=NearestReplayOrder(replayHoverTick);
            float mark=ReplayXForTick(tick,track);
            DrawRect(new Rect2(mark-1,y-5,2,height+10),new Color(1,1,1,.85f));
        }
        DrawRect(new Rect2(head-1,y-3,2,height+6),replayScrubbing?new Color(1,1,1,1):new Color(1,1,1,.95f));
        // The nearest order is also labelled on the canvas, so a viewer does not have to read the event
        // feed to know what a mark is.
        if((replayHoverTick>=0||replayScrubbing)&&playhead>=0)
        {
            var (tick,label)=NearestReplayOrder(replayScrubbing?replayScrubTick:replayHoverTick);
            if(label.Length>0)
            {
                var font=Loc.File;
                var text=$"{label}  /  view {TimeText(viewStart)}-{TimeText(viewStart+span)}";
                float width=font.GetStringSize(text,HorizontalAlignment.Left,-1,11).X;
                float boxX=Mathf.Clamp(ReplayXForTick(tick,track)-width*.5f,4,Mathf.Max(4,BattleRight-width-8));
                DrawRect(new Rect2(boxX-6,y-30,width+12,18),new Color(0,0,0,.78f));
                DrawString(font,new Vector2(boxX,y-17),text,HorizontalAlignment.Left,-1,11,new Color(1,1,1,.95f));
            }
        }
    }
    // Per-frame callback costs, recorded unconditionally (two timestamp reads) so the native match audit can
    // say whether a slow frame was spent in the update callback or in drawing.
    public double LastProcessMilliseconds,LastDrawMilliseconds;
    private Vector4 drawAdditionalPhaseMilliseconds;
    private Vector4 minimapPhaseMilliseconds;
    // `--draw-phases` records where the first frames are spent: the battle draw builds several caches on
    // first use, and guessing which one costs tens of milliseconds has already proved a waste of time.
    private readonly System.Collections.Generic.List<(string Name,double Ms)> drawPhaseTotals=new();
    private int drawPhaseFrames;
    private readonly bool MeasureDrawPhases=OS.GetCmdlineUserArgs().Contains("--draw-phases");
    // Reused by every frame; cleared and refilled in _Draw so the sort never allocates.
    private readonly System.Collections.Generic.List<Unit> DrawOrder=new();
    private void RecordDrawPhase(string name,long started)
    {
        if(!MeasureDrawPhases||drawPhaseFrames>=3)return;
        double ms=System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        for(int index=0;index<drawPhaseTotals.Count;index++)
            if(drawPhaseTotals[index].Name==name){drawPhaseTotals[index]=(name,drawPhaseTotals[index].Ms+ms);return;}
        drawPhaseTotals.Add((name,ms));
    }
    private void ReportDrawPhases()
    {
        if(!MeasureDrawPhases||drawPhaseFrames!=3)return;
        drawPhaseFrames++;
        foreach(var phase in drawPhaseTotals.OrderByDescending(entry=>entry.Ms))
            GD.Print($"DRAW_PHASE {phase.Name} totalMs={phase.Ms:F2} overFirst3Frames");
    }
    public override void _Draw()
    {
        long drawCallbackStarted=System.Diagnostics.Stopwatch.GetTimestamp();
        if(commandHub==null||groundTexture==null||photonTexture==null||fusionTexture==null||refineryTexture==null||factoryTexture==null||barracksTexture==null||droneBayTexture==null)return;
        if(!running&&menu.Visible){DrawMenuBackdrop();LastDrawMilliseconds=System.Diagnostics.Stopwatch.GetElapsedTime(drawCallbackStarted).TotalMilliseconds;return;}
        long drawStarted=measureDrawSubmission?System.Diagnostics.Stopwatch.GetTimestamp():0;
        long drawAllocatedBefore=measureDrawSubmission?GC.GetAllocatedBytesForCurrentThread():0;
        long phaseStart=System.Diagnostics.Stopwatch.GetTimestamp();
        DrawRect(new Rect2(Vector2.Zero,ScreenSize),new Color("182b35"));RecordDrawPhase("tacticalBackdrop",phaseStart);
        hoveredBuildingLabel=HoveredBuildingLabel(GetViewport().GetMousePosition());
        drawingOrigin=ViewportOrigin();drawingBattle=true;
        worldLabels.Clear();
        buildingLabelObstacles.Clear();
        healthOverlays.Clear();
        DrawSetTransform(battleOffset,0,Vector2.One*battleZoom);
        phaseStart=System.Diagnostics.Stopwatch.GetTimestamp();
        if(measureDrawSubmission)drawAdditionalPhaseMilliseconds.X=(float)System.Diagnostics.Stopwatch.GetElapsedTime(drawCallbackStarted).TotalMilliseconds;
        DrawBattleTerrain();RecordDrawPhase("battleTerrain",phaseStart);
        if(measureDrawSubmission)drawAdditionalPhaseMilliseconds.Y=(float)System.Diagnostics.Stopwatch.GetElapsedTime(phaseStart).TotalMilliseconds;
        long phaseStarted=measureDrawSubmission?System.Diagnostics.Stopwatch.GetTimestamp():0;
        phaseStart=System.Diagnostics.Stopwatch.GetTimestamp();
        DrawWaterSurround();
        DrawWater();RecordDrawPhase("water",phaseStart);
        DrawBattleScars();
        // Ground half of the area effects, under the units: a radius tints the battlefield instead of covering
        // the troops standing in it. The air half stays with each effect's own draw call, after the units.
        DrawEffectGround();
        if(measureDrawSubmission)drawPhaseMilliseconds.X=(float)System.Diagnostics.Stopwatch.GetElapsedTime(phaseStarted).TotalMilliseconds;
        phaseStart=System.Diagnostics.Stopwatch.GetTimestamp();
        DrawEconomy();RecordDrawPhase("economy",phaseStart);
        if(measureDrawSubmission)drawAdditionalPhaseMilliseconds.Z=(float)System.Diagnostics.Stopwatch.GetElapsedTime(phaseStart).TotalMilliseconds;
        if(measureDrawSubmission)phaseStarted=System.Diagnostics.Stopwatch.GetTimestamp();
        long allocUnitsBefore=measureDrawSubmission?GC.GetAllocatedBytesForCurrentThread():0;
        // Keep a generous body/shadow/selection margin. Buildings still register label obstacles.
        var mobileDrawViewport=new Rect2(Vector2.Zero,ScreenSize).Grow(256*battleZoom);
        // Sorted into a reused buffer instead of a fresh LINQ query every frame. The order is
        // identical (aircraft last, then back-to-front by depth), but the previous form allocated a
        // sorted copy and its iterators on every draw: the 90-unit native sample spends about a third
        // of its 3.3 ms draw submission in this pass alone.
        DrawOrder.Clear();DrawOrder.AddRange(sim.Units);
        DrawOrder.Sort(static (left,right)=>
        {
            int air=left.Airborne.CompareTo(right.Airborne);
            if(air!=0)return air;
            int depth=(left.Position.X+left.Position.Y).CompareTo(right.Position.X+right.Position.Y);
            // List.Sort is unstable and the query it replaces was not, so equal-depth units keep the
            // creation order that the original stable sort preserved.
            return depth!=0?depth:left.Id.CompareTo(right.Id);
        });
        foreach(var u in DrawOrder)
        {
            // Plateaus shallower than this unit are already on the canvas, so a plateau behind the
            // unit is drawn while one beside or in front of it still hides what stands behind it.
            var depthCell=Simulation.Cell(u.Position);
            DrawMesaBodiesBehind(depthCell.X+depthCell.Y);
            if(!CanView(u))continue;
            var p=UnitScreen(u);
            if(!u.Building&&!mobileDrawViewport.HasPoint(CameraPoint(p)))continue;
            var color=ParticipantColor(u.Team);
            if(!u.Alive){Diamond(p,9,5,new Color("192b30"));DrawLine(p-new Vector2(4,3),p+new Vector2(5,2),new Color("596164"),2);continue;}
            long unitStarted=profileUnitDrawing?System.Diagnostics.Stopwatch.GetTimestamp():0;
            long unitAllocatedBefore=profileUnitDrawing?GC.GetAllocatedBytesForCurrentThread():0;
            if(u.Building&&BuildingLabelBounds(u.Kind) is var labelBounds&&labelBounds.HasArea())
                buildingLabelObstacles.Add(new Rect2(CameraPoint(p+labelBounds.Position),labelBounds.Size*battleZoom));
            if(selected.Contains(u.Id))DrawSelectionMarker(u,p);
            DrawContactShadow(u);
            // Rendered bodies are tried first for every kind that has an atlas, so the procedural
            // drawing below is the fallback rather than a second code path that can drift.
            if(u.Kind==Kind.Tidebreaker&&DrawRenderedBody(u,p,color)){ }
            else if(u.Kind==Kind.Tidebreaker)DrawFrigate(u,p,color);
            else if(u.Kind==Kind.Atlas&&DrawRenderedBody(u,p,color)){ }
            else if(u.Kind==Kind.Atlas)DrawAtlas(u,p,color);
            else if(u.Kind==Kind.Kestrel&&DrawRenderedBody(u,p,color)){ }
            else if(u.Kind==Kind.Kestrel)DrawKestrel(u,p,color);
            else if(u.Kind==Kind.Tank){if(!DrawFactionTank(u,p,color)&&!DrawCachedTank(u,p,color))DrawBattleTank(u,p,color);DrawStationaryArmor(u,p,color);DrawSignalFocus(u,p,color);}
            else if(u.Kind==Kind.PrismTank)
            {
                if(!DrawRenderedBody(u,p,color)){DrawBattleTank(u,p,color);DrawCircle(p+new Vector2(0,-23),5,new Color("9bedff"));}
                if(u.PhotonCharge>0)DrawCircle(p+new Vector2(0,-23),2+u.PhotonCharge*4,new Color(.7f,.9f,1,.65f));
            }
            else if(u.Kind==Kind.Artillery)DrawSiegeCrawler(u,p,color);
            else if(u.Kind is Kind.Harvester or Kind.Medic)DrawUtilityVehicle(u,p,color);
            else if(u.Kind is Kind.Wisp or Kind.Hornet or Kind.Skyhammer or Kind.Marauder or Kind.Lifter){DrawWisp(u,p,color);if(u.Kind==Kind.Hornet)DrawSignalFocus(u,p,color);}
            else if(u.Kind==Kind.Base)
            {DrawBuildingSprite(Kind.Base,p,u.Faction==Faction.Legacy&&u.Team!=0?new Color(1,.75f,.68f):Colors.White,u.Faction);DrawLine(p+new Vector2(-16,18),p+new Vector2(16,18),color,3);}
            else if(u.Building)DrawStructure(u,p,color);
            else if(u.Kind is Kind.Infantry or Kind.Rocket){if(!DrawRenderedBody(u,p,color))DrawInfantry(u,p,color);}
            else missingBodyRenderers?.Add(u.Kind);

            if(u.Hp<u.MaxHp||selected.Contains(u.Id)&&(u.Building||selected.Count<=8))
                healthOverlays.Add((u,p,color));
            if(profileUnitDrawing)
            {
                double elapsed=System.Diagnostics.Stopwatch.GetElapsedTime(unitStarted).TotalMilliseconds;
                unitDrawTotals.TryGetValue(u.Kind,out var prior);unitDrawTotals[u.Kind]=(prior.Milliseconds+elapsed,prior.Draws+1);
                unitAllocTotals.TryGetValue(u.Kind,out var priorAlloc);unitAllocTotals[u.Kind]=priorAlloc+GC.GetAllocatedBytesForCurrentThread()-unitAllocatedBefore;
            }
        }
        RecordDrawPhase("units",phaseStart);
        DrawMesaBodiesBehind(int.MaxValue);
        if(measureDrawSubmission){drawPhaseMilliseconds.Y=(float)System.Diagnostics.Stopwatch.GetElapsedTime(phaseStarted).TotalMilliseconds;phaseStarted=System.Diagnostics.Stopwatch.GetTimestamp();allocDrawUnits+=GC.GetAllocatedBytesForCurrentThread()-allocUnitsBefore;}
        DrawWeaponFeedback();

        DrawDestructions();
        DrawEnvironmentAtmosphere();
        long allocFogBefore=measureDrawSubmission?GC.GetAllocatedBytesForCurrentThread():0;
        phaseStart=System.Diagnostics.Stopwatch.GetTimestamp();
        DrawFogAndMinimap();RecordDrawPhase("fogAndMinimap",phaseStart);
        if(measureDrawSubmission)allocDrawFog+=GC.GetAllocatedBytesForCurrentThread()-allocFogBefore;
        DrawSelectedOrderPaths();
        DrawCommandFeedback();
        DrawRelay();
        DrawSiegeWarnings();
        DrawInterceptions();
        DrawSupport();
        DrawStorms();
        DrawWarheads();
        DrawChronoField();
        DrawHealthOverlays();
        if(measureDrawSubmission){drawPhaseMilliseconds.Z=(float)System.Diagnostics.Stopwatch.GetElapsedTime(phaseStarted).TotalMilliseconds;phaseStarted=System.Diagnostics.Stopwatch.GetTimestamp();}
        DrawWorldLabels();
        if(measureDrawSubmission)drawPhaseMilliseconds.W=(float)System.Diagnostics.Stopwatch.GetElapsedTime(phaseStarted).TotalMilliseconds;
        long overlayStarted=measureDrawSubmission?System.Diagnostics.Stopwatch.GetTimestamp():0;
        drawingBattle=false;
        DrawSetTransform(Vector2.Zero);
        phaseStart=System.Diagnostics.Stopwatch.GetTimestamp();
        DrawMinimap();RecordDrawPhase("minimap",phaseStart);
        long remainingOverlayStarted=measureDrawSubmission?System.Diagnostics.Stopwatch.GetTimestamp():0;
        DrawDefenseCoverageLegend();
        if(dragging)DrawRect(new Rect2(dragStart,mouse-dragStart).Abs(),new Color(cyan,.65f),false,1);
        DrawPlacementHint();
        DrawReplayTimeline();
        DrawOvertimeBanner();
        if(paused&&!terrainComparisonCapture)DrawPauseOverlay();
        if(measureDrawSubmission)minimapPhaseMilliseconds.W=(float)System.Diagnostics.Stopwatch.GetElapsedTime(remainingOverlayStarted).TotalMilliseconds;
        RecordDrawPhase("overlays",phaseStart);
        if(measureDrawSubmission)drawAdditionalPhaseMilliseconds.W=(float)System.Diagnostics.Stopwatch.GetElapsedTime(overlayStarted).TotalMilliseconds;
        LastDrawMilliseconds=System.Diagnostics.Stopwatch.GetElapsedTime(drawCallbackStarted).TotalMilliseconds;
        if(MeasureDrawPhases)drawPhaseFrames++;
        ReportDrawPhases();
        if(measureDrawSubmission){drawSubmissionMilliseconds+=System.Diagnostics.Stopwatch.GetElapsedTime(drawStarted).TotalMilliseconds;drawSubmissionCount++;allocDraw+=GC.GetAllocatedBytesForCurrentThread()-drawAllocatedBefore;}
    }
    public override void _ExitTree(){StopJev();DisposeTankPoses();DisposeDroneBodies();StopParticipantModels();foreach(var provider in participantProviders.Values)provider.Dispose();AutoSaveRecording("Application exited");if(systemQuitConnected){GetWindow().CloseRequested-=HandleSystemQuit;systemQuitConnected=false;}foreach(var stream in StopAudioPlayback())stream.Dispose();foreach(var image in buildingHitImages.Values)image.Dispose();buildingHitImages.Clear();TeardownFocusPause();ResetTrackedRequest();session.Cancel();session.Dispose();lifetime.Cancel();lifetime.Dispose();brain.Dispose();}
}
