// AudioFeedback.cs — 合成并轮换战斗音效、调度命中层与玩家反馈，按族群冷却和优先级混音。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：ShotCue、Voice、Pcm、HandleSystemQuit。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
/// <summary>生成战斗反馈所需的 PCM 音频采样。</summary>
public static class SoundSynthesis
{
    public const int CombatVariants=4;
    public static readonly string[] CombatCues={"shot","impact","photon","airshot","cannon","rifle","rocket","drone_gun","aa","pd","naval","missile","arty","incoming","explosion","explosion_big",
        "impact_metal","impact_earth","impact_energy","ricochet","air_burst","building_collapse","impact_water"};
    // Distinct landing layers are presentation events, never a second damage event.
    public static string? ImpactCue(Shot shot)=>shot.Heal||shot.PhotonLink||shot.From==shot.To||shot.SourceKind==Kind.StormConduit?null:
        shot.Photon||shot.SourceKind==Kind.PrismTank?"impact_energy":shot.ToAir?"air_burst":
        shot.SourceKind==Kind.Rocket?"impact_earth":shot.SourceKind is Kind.Infantry or Kind.Hornet?"ricochet":"impact_metal";
    // The landing layer follows what the round struck (Main.ClassifyImpact): a tank shell into a lake splashes
    // instead of ringing on armour, and a bullet into sand or concrete thuds instead of ricocheting. Energy and
    // air bursts keep their own voices.
    internal static string? MaterialImpactCue(string? cue,ImpactMaterial? material)=>cue is null or "impact_energy" or "air_burst"?cue:material switch
    {
        ImpactMaterial.Water=>"impact_water",
        ImpactMaterial.Ground or ImpactMaterial.Structure when cue is "impact_metal" or "ricochet"=>"impact_earth",
        ImpactMaterial.Infantry when cue=="impact_metal"=>"impact_earth",
        _=>cue
    };
    // Weapon fire is separated by the shooter's kind so a rifle crack, a tank cannon, a rocket
    // launch, a siege report, an anti-air burst and a point-defence tick all sound different.
    public static string? ShotCue(Shot shot)
    {
        if(shot.PhotonLink)return null;
        if(shot.Heal)return "repair";
        if(shot.Photon)return "photon";
        if(shot.From==shot.To)return "impact";
        if(shot.FromAir)return shot.SourceKind==Kind.Hornet?"drone_gun":"airshot";
        return shot.SourceKind switch
        {
            Kind.Tank or Kind.Turret or Kind.Base=>"cannon",
            Kind.Infantry or Kind.Harvester=>"rifle",
            Kind.Rocket=>"rocket",
            Kind.Artillery=>"arty",
            Kind.Atlas=>"missile",
            Kind.Sentinel=>"aa",
            Kind.Aegis=>"pd",
            Kind.PhotonArray or Kind.PrismTank=>"photon",
            Kind.Tidebreaker or Kind.Corsair=>"naval",
            Kind.Hornet=>"drone_gun",
            Kind.Kestrel=>"airshot",
            _=>"shot"
        };
    }
    // Duration, base frequency, pitch sweep across the sample, noise mix, attack and decay exponent.
    private static (float Duration,float Frequency,float Sweep,float Noise,float Attack,float Decay) Voice(string cue)=>cue switch
    {
        "click"=>(.04f,1200f,-.2f,.08f,.002f,2.2f),
        "ready"=>(.12f,740f,0f,0f,.004f,2f),
        "warning"=>(.32f,420f,-.05f,.05f,.01f,1.6f),
        "power_low"=>(.38f,280f,-.45f,.02f,.012f,1.4f),
        "cannon"=>(.28f,150f,-.35f,.5f,.002f,2.6f),
        "rifle"=>(.07f,900f,-.5f,.45f,.001f,3.2f),
        "rocket"=>(.32f,320f,.2f,.55f,.008f,2.2f),
        "drone_gun"=>(.10f,640f,-.25f,.3f,.003f,2.4f),
        "aa"=>(.09f,1050f,-.3f,.28f,.002f,2.6f),
        "pd"=>(.06f,1500f,-.2f,.18f,.001f,3f),
        "naval"=>(.36f,120f,-.3f,.55f,.004f,2.4f),
        "missile"=>(.55f,220f,.35f,.4f,.02f,1.6f),
        "arty"=>(.45f,95f,-.25f,.65f,.003f,2.2f),
        "incoming"=>(.55f,1500f,-.75f,.22f,.05f,1.2f),
        "impact"=>(.25f,90f,-.2f,.6f,.001f,2.6f),
        "explosion"=>(.40f,70f,-.3f,.75f,.001f,2.2f),
        "explosion_big"=>(.85f,48f,-.35f,.8f,.002f,1.8f),
        "impact_metal"=>(.30f,460f,-.65f,.68f,.001f,3.4f),
        "impact_earth"=>(.42f,82f,-.4f,.83f,.002f,2.3f),
        "impact_energy"=>(.29f,1350f,-.7f,.16f,.002f,2.1f),
        "ricochet"=>(.16f,2100f,-.8f,.44f,.001f,3.1f),
        "air_burst"=>(.26f,190f,-.5f,.88f,.001f,2.5f),
        "impact_water"=>(.38f,140f,-.55f,.86f,.003f,1.9f),
        "building_collapse"=>(1.10f,58f,-.55f,.86f,.008f,1.9f),
        "photon"=>(.24f,980f,.05f,.04f,.003f,2f),
        "repair"=>(.16f,600f,.2f,.02f,.004f,1.8f),
        "airshot"=>(.09f,210f,-.2f,.8f,.002f,2.4f),
        "shot"=>(.12f,130f,-.25f,.55f,.002f,2.4f),
        "victory"=>(.65f,520f,.6f,.02f,.01f,1.4f),
        "defeat"=>(.65f,190f,-.5f,.04f,.01f,1.4f),
        _=>(.12f,300f,0f,.3f,.004f,2f)
    };
    public static byte[] Pcm(string cue,int variant=0)
    {
        if(variant<0||variant>=CombatVariants)throw new ArgumentOutOfRangeException(nameof(variant));
        const int rate=22050;
        var voice=Voice(cue);
        // Original nonverbal acknowledgement motifs: two pitch variants per role/action.
        // They are presentation-only PCM, with no random simulation state or speech assets.
        if(cue.StartsWith("ack_",StringComparison.Ordinal))
        {
            var parts=cue.Split('_');
            float frequency=parts[1] switch{"infantry"=>620,"air"=>1020,_=>340};
            float sweep=parts[2] switch{"select"=>.08f,"move"=>.35f,"attack"=>-.15f,"order"=>0f,_=>-.55f};
            voice=(.19f,frequency*(parts[3]=="1"?1.12f:1),sweep,.035f,.008f,1.7f);
        }
        if(variant>0)voice=(voice.Duration,voice.Frequency*(variant switch{1=>.91f,2=>1.06f,_=>1.14f}),voice.Sweep*(1+variant*.08f),Math.Min(.95f,voice.Noise+variant*.025f),voice.Attack,voice.Decay+variant*.12f);
        int count=(int)(rate*voice.Duration);var bytes=new byte[count*2];var random=new Random(41+variant*7919);
        for(int i=0;i<count;i++)
        {
            float t=(float)i/rate,progress=t/voice.Duration;
            float pitch=voice.Frequency*(1+voice.Sweep*progress);
            float wave=MathF.Sin(Mathf.Tau*pitch*t);
            // A second harmonic keeps the low thumps and explosions audible on small speakers.
            if(voice.Frequency<300)wave=wave*.8f+MathF.Sin(Mathf.Tau*pitch*2*t)*.25f;
            if(cue=="photon")wave=wave*.65f+MathF.Sin(Mathf.Tau*pitch*2.01f*t)*.2f;
            if(cue=="repair")wave=(wave+MathF.Sin(Mathf.Tau*pitch*1.5f*t))*.22f;
            if(voice.Noise>0)wave=wave*(1-voice.Noise)+((float)random.NextDouble()*2-1)*voice.Noise;
            // Original metallic rings, earth rumble and falling debris layers.
            // Fixed seeds provide auditionable variants without simulation RNG.
            if(cue is "impact_metal" or "ricochet")wave=wave*.65f+MathF.Sin(Mathf.Tau*(voice.Frequency*2.73f)*t)*MathF.Exp(-t*28)*.28f;
            if(cue is "impact_earth" or "building_collapse")wave=wave*.75f+MathF.Sin(Mathf.Tau*43*t)*.22f+MathF.Sin(Mathf.Tau*113*t)*MathF.Exp(-t*5)*.12f;
            if(cue=="impact_energy")wave=wave*.7f+MathF.Sin(Mathf.Tau*voice.Frequency*1.51f*t)*.23f;
            // Splash: a low body under the noise burst, then bright bubbling droplets that fall back.
            if(cue=="impact_water")wave=wave*.7f+MathF.Sin(Mathf.Tau*(380+260*MathF.Sin(t*55))*t)*MathF.Exp(-t*9)*.18f+MathF.Sin(Mathf.Tau*58*t)*.16f;
            float envelope=MathF.Min(1,t/voice.Attack)*MathF.Pow(1-progress,voice.Decay);
            short sample=(short)(wave*envelope*8500);bytes[i*2]=(byte)(sample&255);bytes[i*2+1]=(byte)((sample>>8)&255);
        }
        return bytes;
    }
}
// 本分文件负责：把可见战斗事件与玩家操作转成音效，并处理离局与退出前的录制保存；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly Dictionary<string,AudioStream> cues=new();
    private readonly Dictionary<string,int> combatVariantNext=new();
    private readonly List<Shot> pendingImpactAudio=new();
    private readonly List<AudioStreamPlayer> voices=new();
    private readonly Dictionary<AudioStreamPlayer,int> voicePriorities=new();
    private const int CriticalAudioPriority=3,ResultAudioPriority=4;
    private readonly HashSet<Shot> heardShots=new();
    private readonly HashSet<Shell> heardShells=new();
    private readonly HashSet<Shell> previousShells=new();
    private readonly List<Shell> impactScratch=new();
    private readonly Dictionary<string,double> cueNextAt=new();
    private readonly HashSet<Destruction> heardDestructions=new();
    private Simulation? audioWorld;
    private int audioViewOwner=int.MinValue;
    private string heardNotice="";
    private bool heardResult,mutedAudio;
    private double acknowledgementNextAt;
    private int acknowledgementVariant;
    private bool? observedPowerLow;
    private bool powerAlertPending;
    private float nextPowerAlertAt;
    private float effectsVolume=.55f;
    private Control audioSettings=null!;
    private Button displayModeButton=null!;
    private Button languageButton=null!;
    private Label settingsSaveStatus=null!;
    private ConfirmationDialog quitDialog=null!;
    private bool quitWasPaused;
    private bool openingQuitDialog;
    private bool leaveForMenu;
    private bool systemQuitConnected;
    private void HandleSystemQuit()
    {
        if(quittingApplication||quitDialog.Visible)return;
        RequestQuit();
    }
    // Quitting during a match must still keep any replay being recorded.
    private void AutoSaveRecordingBeforeQuit()=>AutoSaveRecording("Application quit");
    private void RequestQuit()
    {
        leaveForMenu=false;
        quitDialog.Title=Loc.T("Quit RelaySunder");quitDialog.OkButtonText=Loc.T("Quit game");
        OpenLeaveDialog(Loc.T(running&&!sim.Finished?"Quit the game? Unsaved match progress will be lost.":"Quit RelaySunder?"));
    }
    private void RequestMainMenu()
    {
        if(!running||sim.Finished){ShowMenu();return;}
        leaveForMenu=true;
        quitDialog.Title=Loc.T("Leave this match");quitDialog.OkButtonText=Loc.T("Leave match");
        OpenLeaveDialog(Loc.T("Return to the main menu? Unsaved match progress will be lost.\nChoose Keep playing to return and save with F5 first."));
    }
    private void OpenLeaveDialog(string message)
    {
        dragging=false;panningBattle=false;minimapDragging=minimapRightHeld=false;
        quitWasPaused=paused;if(running)paused=true;
        quitDialog.CancelButtonText=Loc.T("Keep playing");
        quitDialog.DialogText=message;
        openingQuitDialog=true;
        try{quitDialog.PopupCentered(new Vector2I(540,188));}
        finally{openingQuitDialog=false;}
    }
    private void ToggleFullscreen()
    {
        if(!displayModeTransition.IsCompleted)return;
        var target=GetWindow().Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen
            ?Window.ModeEnum.Windowed:Window.ModeEnum.Fullscreen;
        displayModeTransition=ChangeDisplayMode(target);
    }
    // The label names the mode the window is in right now, so it is bound as a renderer: switching language
    // re-reads the sentence and toggling fullscreen re-reads the state.
    private void UpdateDisplayModeLabel()
    {
        if(!Loc.HasRenderer(displayModeButton))
            Loc.BindRender(displayModeButton,()=>Loc.T(GetWindow().Mode is Window.ModeEnum.Fullscreen
                or Window.ModeEnum.ExclusiveFullscreen?"Display: Fullscreen [F11]":"Display: Windowed [F11]"));
        else Loc.Refresh(displayModeButton);
    }
    private bool settingsWasPaused;
    private CheckButton rainEnvironmentToggle=null!;
    private CheckButton nightEnvironmentToggle=null!;
    private void UpdateLanguageLabel()=>Loc.BindRender(languageButton,()=>$"{Loc.T("Language")}: {Loc.Name(Loc.Language)}");
    // Keep the current language name dynamic during both live switches and UI refreshes.
    private void ToggleLanguage()
    {
        Loc.SetLanguage(Loc.Language==GameLanguage.SimplifiedChinese?GameLanguage.English:GameLanguage.SimplifiedChinese,ui);
        UpdateLanguageLabel();UpdateDisplayModeLabel();RefreshMenuLanguage();
        SetSettingTooltips();
    }
    private void SetSettingTooltips()
    {
        languageButton.TooltipText=Loc.T("Switch between English and Simplified Chinese. The change applies immediately and is saved with the other settings.");
        displayModeButton.TooltipText=Loc.T("Toggle borderless fullscreen. On Mac, F11 may require Fn. New launches start fullscreen.");
        rainEnvironmentToggle.TooltipText=Loc.T("Rain in Stormbreak Harbor, Sunken Megalopolis and Tempest Coast Reforged. Visual only; Reduce environment motion hides falling rain.");
        nightEnvironmentToggle.TooltipText=Loc.T("Night lighting in Stormbreak Harbor, Sunken Megalopolis and Tempest Coast Reforged. Rain and night are separate modes.");
    }
    private void SetupAudio()
    {
        using var config=new ConfigFile();if(config.Load("user://settings.cfg")==Error.Ok)
        {var volume=config.GetValue("audio","volume",.55f);if(volume.VariantType is Variant.Type.Float or Variant.Type.Int)effectsVolume=Math.Clamp((float)volume,0,1);var mute=config.GetValue("audio","mute",false);if(mute.VariantType==Variant.Type.Bool)mutedAudio=(bool)mute;if(!float.IsFinite(effectsVolume))effectsVolume=.55f;var focus=config.GetValue("gameplay","pause_unfocused",true);if(focus.VariantType==Variant.Type.Bool)pauseWhenUnfocused=(bool)focus;}
        var motionPreference=config.GetValue("display","reduce_environment_motion",false);
        reduceEnvironmentMotion=motionPreference.VariantType==Variant.Type.Bool&&(bool)motionPreference;
        musicMode=config.GetValue("audio","music_mode",BattleMusic.AutoMode).AsString();
        var musicPreference=config.GetValue("audio","music",DefaultMusicVolume);
        if((musicPreference.VariantType is Variant.Type.Float or Variant.Type.Int)&&double.IsFinite(musicPreference.AsDouble()))
        {
            musicVolume=Math.Clamp((float)musicPreference,0,1);
            // Anyone who never moved the slider still carries the older, louder default.
            if(Math.Abs(musicVolume-LegacyDefaultMusicVolume)<.001f)musicVolume=DefaultMusicVolume;
        }
        var languagePreference=config.GetValue("gameplay","language","en");
        // Command-line runs must not depend on the player's saved file: an audit asserts on English strings,
        // and the locale audit is the one run that asks for Chinese on purpose.
        var userArgs=OS.GetCmdlineUserArgs();
        bool localeAudit=userArgs.Contains("--locale-audit");
        bool commandLineRun=Array.Exists(userArgs,arg=>arg.StartsWith("--",StringComparison.Ordinal));
        var rainPreference=config.GetValue("display","rain_environment",false);
        rainEnvironment=!commandLineRun&&rainPreference.VariantType==Variant.Type.Bool&&(bool)rainPreference;
        var nightPreference=config.GetValue("display","night_environment",false);
        nightEnvironment=!commandLineRun&&!rainEnvironment&&nightPreference.VariantType==Variant.Type.Bool&&(bool)nightPreference;
        LoadControlSettings(config,commandLineRun);
        LoadGraphicsQuality(config,commandLineRun);
        // Eight-way routes are the player default, as in the classic games. Command-line runs never read the
        // saved preference: suites and audits choose the mode with --eight-way-movement / --grid-movement.
        if(!commandLineRun)Simulation.EightWayMovement=ReadBool(config,"gameplay","eight_way_movement",true);
        Loc.SetLanguage(localeAudit?GameLanguage.SimplifiedChinese:
            commandLineRun?GameLanguage.English:Loc.Parse(languagePreference.AsString()));
        GD.Print($"LOCALE_SETTING language={Loc.Store(Loc.Language)} saved={Loc.Store(Loc.Parse(languagePreference.AsString()))}");
        foreach(string cue in new[]{"click","ready","warning","power_low","shot","impact","photon","repair","airshot","victory","defeat",
            "cannon","rifle","rocket","drone_gun","aa","pd","naval","missile","arty","incoming","explosion","explosion_big"})
            cues[cue]=LoadSoundOverride(cue)??new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=22050,Data=SoundSynthesis.Pcm(cue)};
        // Recorded effects: a file under Assets/Audio/Sfx/ named after the cue (and "_v1".."_v3" for its variants)
        // replaces the synthesized sound; cues without a file keep the synthesis, so a partial set is fine.
        foreach(string cue in SoundSynthesis.CombatCues)
            for(int variant=0;variant<SoundSynthesis.CombatVariants;variant++)
            {
                string name=variant==0?cue:$"{cue}_v{variant}";
                if(variant>0||!cues.ContainsKey(cue))cues[name]=LoadSoundOverride(name)??new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=22050,Data=SoundSynthesis.Pcm(cue,variant)};
            }
        // Unit voices: radio chatter per family, action and variant; announcer phrases per event. A recorded file
        // under Assets/Audio/Voice/ with the same cue name takes precedence over the synthesized line.
        foreach(string family in VoiceSynthesis.Families)
            foreach(string action in VoiceSynthesis.Actions)
                for(int variant=0;variant<VoiceSynthesis.Variants;variant++)
                {
                    string cue=$"ack_{family}_{action}_{variant}";
                    cues[cue]=LoadVoiceOverride(cue)??new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=VoiceSynthesis.Rate,Data=VoiceSynthesis.Pcm(family,action,variant)};
                }
        foreach(string cue in new[]{"nuke_launch","nuke_blast"})
            cues[cue]=LoadVoiceOverride(cue)??new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=VoiceSynthesis.Rate,Data=VoiceSynthesis.Nuclear(cue)};
        foreach(string key in VoiceSynthesis.Announcements)
        {
            string cue="eva_"+key;
            cues[cue]=LoadVoiceOverride(cue)??new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=VoiceSynthesis.Rate,Data=VoiceSynthesis.Announcement(key)};
        }
        for(int i=0;i<10;i++){var player=new AudioStreamPlayer();AddChild(player);voices.Add(player);}
        SetupMusic();
    }
    private bool PlayCue(string cue,int? priorityOverride=null)
    {
        if(quittingApplication||mutedAudio||effectsVolume<=0||!cues.TryGetValue(cue,out var stream))return false;
        // Sustained fire would otherwise stack one voice per shot into a wall of noise; rapid weapon
        // cues are spaced so the mix stays readable.
        double now=Time.GetTicksMsec()/1000.0;
        double spacing=cue switch{"rifle"=>.055,"cannon"=>.07,"drone_gun"=>.05,"aa"=>.05,"pd"=>.04,"airshot"=>.05,
            "photon"=>.08,"repair"=>.12,"rocket"=>.09,"naval"=>.09,"arty"=>.1,
            "incoming"=>.25,"missile"=>.3,"shot"=>.06,"impact"=>.08,"explosion"=>.08,"explosion_big" or "building_collapse"=>.18,"click"=>.06,
            "impact_metal" or "impact_earth" or "impact_energy" or "ricochet" or "air_burst" or "impact_water"=>.09,_=>0};
        if(spacing>0&&cueNextAt.TryGetValue(cue,out var nextAllowed)&&now<nextAllowed)return false;
        // Critical system alerts must preempt even heavy combat. Results remain
        // above those alerts; callers can still lower ordinary event priority.
        int priority=priorityOverride??(cue switch{"victory" or "defeat"=>ResultAudioPriority,"warning" or "power_low"=>CriticalAudioPriority,
            "incoming" or "explosion_big" or "building_collapse"=>2,"click" or "ready" or "explosion"=>1,_=>0});
        var voice=voices.FirstOrDefault(v=>!v.Playing);
        if(voice==null)
        {
            voice=voices.Where(v=>voicePriorities.GetValueOrDefault(v)<priority)
                .OrderBy(v=>voicePriorities.GetValueOrDefault(v)).FirstOrDefault();
            if(voice==null)return false;
            voice.Stop();
        }
        voicePriorities[voice]=priority;
        if(Array.IndexOf(SoundSynthesis.CombatCues,cue)>=0)
        {
            int variant=combatVariantNext.GetValueOrDefault(cue)%SoundSynthesis.CombatVariants;
            stream=cues[variant==0?cue:$"{cue}_v{variant}"];combatVariantNext[cue]=variant+1;
        }
        float gain=cue is "impact_metal" or "impact_earth" or "impact_energy" or "ricochet" or "air_burst" or "impact_water"?.55f:1;
        voice.Stream=stream;voice.VolumeDb=Mathf.LinearToDb(effectsVolume*gain);voice.Play();
        // Only accepted playback starts the interval. A saturated low-priority
        // attempt must not silence the next audible opportunity.
        if(spacing>0)cueNextAt[cue]=now+spacing;
        return true;
    }
    // Routing audits compare cue families, since successful playback rotates
    // variants while priority and cooldown still belong to the canonical cue.
    private bool MatchesCue(AudioStream? stream,string cue)
    {
        if(cues.TryGetValue(cue,out var primary)&&stream==primary)return true;
        for(int variant=1;variant<SoundSynthesis.CombatVariants;variant++)
            if(cues.TryGetValue($"{cue}_v{variant}",out var alternate)&&stream==alternate)return true;
        return false;
    }
    // Game-thread lifecycle reset: old-world/old-view sounds and cooldowns cannot
    // survive a menu transition or suppress feedback in the next session.
    private void ResetBattleAudio()
    {
        foreach(var voice in voices)voice.Stop();
        voicePriorities.Clear();cueNextAt.Clear();
        combatVariantNext.Clear();pendingImpactAudio.Clear();
        acknowledgementNextAt=0;acknowledgementVariant=0;
        observedPowerLow=null;powerAlertPending=false;nextPowerAlertAt=0;
        heardShots.Clear();heardShells.Clear();previousShells.Clear();impactScratch.Clear();heardDestructions.Clear();
        audioWorld=null;audioViewOwner=int.MinValue;heardNotice="";heardResult=false;
    }
    // Game-thread user-input feedback. One stable representative per selection;
    // a shared wall-clock cooldown also coalesces double-click/group callbacks.
    // Failed playback does not consume cooldown; alerts/results keep higher priority.
    private void PlayUnitAcknowledgement(string action)
    {
        if(!running||sim.Finished||BattleSuspended||IsParticipantSpectator||replayUi.Session!=null)return;
        double now=Time.GetTicksMsec()/1000.0;
        // Rapid orders retain a short confirmation without layering spoken lines.
        if(now<acknowledgementNextAt){PlayCue("click",1);return;}
        var members=battle.Queries.SelectedUnits(LocalOwner,selected,mobileOnly:true);
        if(members.Length==0&&action!="reject")return;
        var kind=members.OrderBy(u=>u.Id).FirstOrDefault().Kind;
        // Each unit family answers in its own voice (VoiceSynthesis.Family); the lowest id speaks for a group.
        string family=members.Length==0?"armor":VoiceSynthesis.Family(kind);
        if(PlayCue($"ack_{family}_{action}_{acknowledgementVariant%VoiceSynthesis.Variants}",1))
        {acknowledgementNextAt=now+.28;acknowledgementVariant++;}
    }
    // Presentation-only edge detection from the local economy query. Opening or
    // loading an already-underpowered base seeds a silent baseline. A continuing
    // outage sounds once; restored supply cancels pending playback. Saturated
    // channels retry, while muted events are consumed instead of replayed later.
    private void UpdatePowerAudio()
    {
        if(IsParticipantSpectator||replayUi.Session!=null||sim.LocalHumanOwner is not { } owner)
        {observedPowerLow=null;powerAlertPending=false;return;}
        var economy=battle.Queries.Economy(owner);
        bool low=economy.Supply<economy.Demand;
        if(observedPowerLow==null){observedPowerLow=low;return;}
        if(!low)powerAlertPending=false;
        else if(observedPowerLow==false)powerAlertPending=true;
        observedPowerLow=low;
        if(mutedAudio||effectsVolume<=0){powerAlertPending=false;return;}
        if(powerAlertPending&&sim.Time>=nextPowerAlertAt&&PlayCue("power_low"))
        {powerAlertPending=false;nextPowerAlertAt=sim.Time+12;}
    }
    private string ResultAudioCue()
    {
        // A mission decides its own result, also on a custom map that runs as a two-seat participant match.
        if(sim.Participants==null||sim.Mission!=null)return sim.Winner==0?"victory":sim.Winner==1?"defeat":"ready";
        // Winner is only a representative owner. Match the debrief's local-human
        // alliance result; an observer or a draw receives neutral completion.
        if(sim.LocalHumanOwner is not {} owner||sim.Lifecycle!.Outcome==MatchOutcome.Draw)return "ready";
        return sim.Lifecycle.WinningAlliance==sim.Participants.Players[owner].AllianceId?"victory":"defeat";
    }
    private void UpdateAudio()
    {
        if(!running)return;
        if(audioWorld!=sim)
        {ResetBattleAudio();audioWorld=sim;audioViewOwner=ViewOwner;heardNotice=sim.Notice;}
        else if(audioViewOwner!=ViewOwner)
        {
            // Do not replay existing short events while cycling observer seats.
            // Still-hidden persistent shells may warn when subsequently discovered.
            bool resultAlreadyHeard=heardResult;
            ResetBattleAudio();audioWorld=sim;audioViewOwner=ViewOwner;heardNotice=sim.Notice;heardResult=resultAlreadyHeard;
            heardShots.UnionWith(sim.Shots);heardDestructions.UnionWith(sim.Destructions);
            heardShells.UnionWith(sim.Shells.Where(shell=>ViewerVisible(shell.From)||ViewerVisible(shell.To)));
            previousShells.UnionWith(sim.Shells);
        }
        if(sim.Finished)
        {
            if(!heardResult)
            {
                foreach(var voice in voices)voice.Stop();
                heardResult=true;PlayCue(ResultAudioCue(),ResultAudioPriority);
            }
            return;
        }
        if(BattleSuspended)return;
        UpdatePowerAudio();
        // The announcer already spoke for this change (unit ready, construction complete): no second chime.
        if(sim.Notice!=heardNotice){heardNotice=sim.Notice;if(Time.GetTicksMsec()/1000.0-announcementPlayedAt>.5)PlayCue("ready");}
        foreach(var shot in sim.Shots)
            if(heardShots.Add(shot)&&ViewerVisible(shot.From)&&ViewerVisible(shot.To))
            {
                if(SoundSynthesis.ShotCue(shot) is {} cue)PlayCue(cue,0);
                if(!mutedAudio&&effectsVolume>0&&SoundSynthesis.ImpactCue(shot)!=null&&pendingImpactAudio.Count<128)pendingImpactAudio.Add(shot);
            }
        for(int i=pendingImpactAudio.Count-1;i>=0;i--)
        {
            var shot=pendingImpactAudio[i];
            float delay=HasTravellingImpact(shot)?shot.SourceKind==Kind.Skyhammer?.12f:DirectShotTravel(shot):0;
            if(sim.Time<shot.At+delay)continue;
            pendingImpactAudio.RemoveAt(i);
            // Muted/hidden/late events are consumed; they never replay as a backlog.
            if(sim.Time-shot.At<.5f&&ViewerVisible(shot.To)&&
                SoundSynthesis.MaterialImpactCue(SoundSynthesis.ImpactCue(shot),impactMaterials.TryGetValue(shot,out var material)?material:null) is {} cue)PlayCue(cue,0);
        }
        // Shells get a distinct treatment from instant shots: the launch report is heard when the
        // battery is in view, the whistle is heard when the impact point is, and the landing itself
        // is reported when the tracked shell leaves the world.
        foreach(var shell in sim.Shells)
        {
            bool atTarget=ViewerVisible(shell.To),atSource=ViewerVisible(shell.From);
            if((atTarget||atSource)&&heardShells.Add(shell))
            {
                if(atTarget)PlayCue(shell.CruiseMissile?"missile":"incoming",2);
                else PlayCue(shell.CruiseMissile?"missile":"arty",0);
            }
            previousShells.Add(shell);
        }
        impactScratch.Clear();
        foreach(var shell in previousShells)if(!sim.Shells.Contains(shell))impactScratch.Add(shell);
        foreach(var shell in impactScratch)
        {
            previousShells.Remove(shell);
            if(sim.Time>=shell.Impact-.1f&&ViewerVisible(shell.To))PlayCue(shell.CruiseMissile?"explosion_big":"explosion",shell.CruiseMissile?2:1);
        }
        foreach(var effect in sim.Destructions)if(heardDestructions.Add(effect)&&ViewerWitnessed(effect))PlayCue(effect.Building&&effect.Kind!=Kind.Wall?"building_collapse":"explosion",effect.Building&&effect.Kind!=Kind.Wall?2:1);
        heardDestructions.IntersectWith(sim.Destructions);
        heardShots.IntersectWith(sim.Shots);heardShells.IntersectWith(sim.Shells);
    }
    private void SetupAudioSettings()
    {
        GetTree().AutoAcceptQuit=false;
        GetWindow().CloseRequested+=HandleSystemQuit;systemQuitConnected=true;
        quitDialog=new ConfirmationDialog{Title=Loc.T("Quit RelaySunder"),OkButtonText=Loc.T("Quit game"),CancelButtonText=Loc.T("Keep playing"),Exclusive=true};
        AddChild(quitDialog);
        quitDialog.Theme=CreateDialogTheme();
        quitDialog.DialogAutowrap=true;
        quitDialog.GetLabel().VerticalAlignment=VerticalAlignment.Top;
        AlignDialogActions(quitDialog);
        StylePrimaryAction(quitDialog.GetOkButton());
        quitDialog.Confirmed+=()=>{if(leaveForMenu)ShowMenu();else{AutoSaveRecordingBeforeQuit();QuitWithAudio();}};
        quitDialog.Canceled+=()=>paused=quitWasPaused;
        audioSettings=new ColorRect{Size=ScreenSize,Color=new Color(0,0,0,.8f),Visible=false};ui.AddChild(audioSettings);
        var box=Panel(audioSettings,new(170,160),new(940,570),new Color(UiPalette.Surface));
        LabelAt(box,"GAME SETTINGS",new(30,22),new(510,36),22);
        LabelAt(box,"Effects volume",new(30,74),new(510,24),13);
        var slider=new HSlider{Position=new(30,100),Size=new(510,24),MinValue=0,MaxValue=1,Step=.05,Value=effectsVolume};box.AddChild(slider);
        slider.ValueChanged+=v=>{effectsVolume=(float)v;foreach(var voice in voices)voice.VolumeDb=v<=0?-80:Mathf.LinearToDb((float)v);};
        LabelAt(box,"Music volume",new(30,136),new(290,24),13);
        var musicSlider=new HSlider{Name="MusicVolume",Position=new(30,162),Size=new(290,24),MinValue=0,MaxValue=1,Step=.05,Value=musicVolume};box.AddChild(musicSlider);
        BuildMusicChoice(box,new(340,158),new(200,30));
        ButtonAt(box,"Next track",new(340,128),new(200,26),NextMusicTrack).TooltipText=Loc.T("Skip to the next theme or soundtrack file.");
        musicSlider.ValueChanged+=v=>{musicVolume=(float)v;UpdateMusic(0);};
        var mute=new CheckButton{Text=Loc.T("Mute all game audio"),Position=new(30,204),Size=new(300,30),ButtonPressed=mutedAudio};box.AddChild(mute);
        Loc.Bind(mute,"Mute all game audio");
        mute.Toggled+=v=>{mutedAudio=v;if(v)foreach(var voice in voices)voice.Stop();UpdateMusic(0);};
        ButtonAt(box,"Test sound",new(340,204),new(200,30),()=>PlayCue("ready"));
        var focus=new CheckButton{Text=Loc.T("Pause when window loses focus"),Position=new(30,242),Size=new(510,30),ButtonPressed=pauseWhenUnfocused};box.AddChild(focus);
        Loc.Bind(focus,"Pause when window loses focus");
        focus.TooltipText=Loc.T("Pause local matches when switching apps. Resume manually with Pause.");
        focus.Toggled+=v=>pauseWhenUnfocused=v;
        // An optional rule, not a display setting: off, units walk the grid as they always have.
        var diagonal=new CheckButton{Text=Loc.T("Eight-way movement"),Position=new(30,280),Size=new(510,30),ButtonPressed=Simulation.EightWayMovement};
        diagonal.TooltipText=Loc.T("Units step diagonally and their routes are drawn as straight segments. Untick for classic grid movement. Equal travel time per leg, but a straight line crosses different ground, so it can change how a match plays out. Applies to new matches; saves and replays keep the mode they were made with.");
        diagonal.Toggled+=v=>Simulation.EightWayMovement=v;
        box.AddChild(diagonal);
        Loc.Bind(diagonal,"Eight-way movement");
        displayModeButton=ButtonAt(box,"Display: Fullscreen [F11]",new(30,320),new(300,30),ToggleFullscreen);
        displayModeButton.TooltipText=Loc.T("Toggle borderless fullscreen. On Mac, F11 may require Fn. New launches start fullscreen.");
        UpdateDisplayModeLabel();
        languageButton=new Button{Text="",Position=new(340,320),Size=new(200,30),FocusMode=Control.FocusModeEnum.None};
        languageButton.Pressed+=()=>{ToggleLanguage();PlayCue("click");};box.AddChild(languageButton);
        languageButton.TooltipText=Loc.T("Switch between English and Simplified Chinese. The change applies immediately and is saved with the other settings.");
        UpdateLanguageLabel();
        var motion=new CheckButton{Position=new(30,356),Size=new(510,30),ButtonPressed=reduceEnvironmentMotion};
        box.AddChild(motion);Loc.Bind(motion,"Reduce environment motion");motion.Toggled+=v=>reduceEnvironmentMotion=v;
        var rain=new CheckButton{Position=new(30,394),Size=new(510,30),ButtonPressed=rainEnvironment};
        rainEnvironmentToggle=rain;
        box.AddChild(rain);Loc.Bind(rain,"Rain ambience");
        rain.Toggled+=v=>{rainEnvironment=v;if(v&&nightEnvironmentToggle!=null)nightEnvironmentToggle.ButtonPressed=false;};
        rain.TooltipText=Loc.T("Rain in Stormbreak Harbor, Sunken Megalopolis and Tempest Coast Reforged. Visual only; Reduce environment motion hides falling rain.");
        nightEnvironmentToggle=new CheckButton{Position=new(30,432),Size=new(510,30),ButtonPressed=nightEnvironment};
        box.AddChild(nightEnvironmentToggle);Loc.Bind(nightEnvironmentToggle,"Night ambience");
        nightEnvironmentToggle.Toggled+=v=>{nightEnvironment=v;if(v)rainEnvironmentToggle.ButtonPressed=false;};
        SetSettingTooltips();
        BuildControlSettings(box,580,330);
        BuildKeyBindingPanel(box,new(580,500),new(330,34));
        settingsSaveStatus=LabelAt(box,"",new(30,470),new(510,20),12);
        StylePrimaryAction(ButtonAt(box,"Save and close",new(30,500),new(180,34),CloseAudioSettings));
        var closeUnsaved=ButtonAt(box,"Close unsaved",new(220,500),new(145,34),()=>{audioSettings.Visible=false;paused=settingsWasPaused;});
        closeUnsaved.TooltipText=Loc.T("Keep changes for this session without saving them for the next launch.");
        ButtonAt(box,"Quit game",new(375,500),new(165,34),RequestQuit);
    }
    private void ToggleAudioSettings()
    {
        if(audioSettings.Visible){CloseAudioSettings();return;}
        dragging=false;panningBattle=false;minimapDragging=minimapRightHeld=false;
        settingsWasPaused=paused;if(running)paused=true;settingsSaveStatus.Text="";UpdateDisplayModeLabel();audioSettings.Visible=true;audioSettings.MoveToFront();
    }
    private void CloseAudioSettings()
        =>SaveAndCloseAudioSettings("user://settings.cfg");
    private void SaveAndCloseAudioSettings(string path)
    {
        using var config=new ConfigFile();config.Load(path);config.SetValue("display","reduce_environment_motion",reduceEnvironmentMotion);config.SetValue("audio","volume",effectsVolume);config.SetValue("audio","music",musicVolume);config.SetValue("audio","music_mode",musicMode);config.SetValue("audio","mute",mutedAudio);config.SetValue("gameplay","pause_unfocused",pauseWhenUnfocused);config.SetValue("gameplay","eight_way_movement",Simulation.EightWayMovement);config.SetValue("gameplay","language",Loc.Store(Loc.Language));
        SaveControlSettings(config);SaveGraphicsQuality(config);
        config.SetValue("display","rain_environment",rainEnvironment);
        config.SetValue("display","night_environment",nightEnvironment);
        if(config.Save(path)!=Error.Ok)
        {
            settingsSaveStatus.Text=Loc.T("Could not save settings. Check free disk space and try again.");
            return;
        }
        settingsSaveStatus.Text="";
        audioSettings.Visible=false;paused=settingsWasPaused;
    }
}
