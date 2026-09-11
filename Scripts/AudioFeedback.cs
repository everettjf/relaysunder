using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
public static class SoundSynthesis
{
    public static string? ShotCue(Shot shot)=>shot.PhotonLink?null:shot.Heal?"repair":shot.Photon?"photon":shot.From==shot.To?"impact":shot.FromAir?"airshot":"shot";
    public static byte[] Pcm(string cue)
    {
        const int rate=22050;float duration=cue is "victory" or "defeat"?.65f:cue=="impact"?.25f:cue=="photon"?.24f:cue=="repair"?.16f:cue=="airshot"?.09f:.12f;
        int count=(int)(rate*duration);var bytes=new byte[count*2];var random=new Random(41);
        float frequency=cue switch{"photon"=>980,"repair"=>600,"airshot"=>210,"ready"=>740,"warning"=>420,"impact"=>90,"shot"=>130,"victory"=>520,"defeat"=>190,_=>880};
        for(int i=0;i<count;i++)
        {
            float t=(float)i/rate,progress=t/duration;
            float pitch=frequency*(cue=="victory"?1+(int)(progress*3)*.25f:cue=="defeat"?1-progress*.5f:1-progress*.2f);
            float wave=MathF.Sin(Mathf.Tau*pitch*t);
            if(cue=="photon")wave=wave*.65f+MathF.Sin(Mathf.Tau*pitch*2.01f*t)*.2f;
            if(cue=="repair")wave=(wave+MathF.Sin(Mathf.Tau*pitch*1.5f*t))*.22f;
            if(cue=="airshot")wave=wave*.2f+((float)random.NextDouble()*2-1)*.8f;
            if(cue is "shot" or "impact")wave=wave*.35f+((float)random.NextDouble()*2-1)*.65f;
            float envelope=MathF.Min(1,t/.004f)*MathF.Pow(1-progress,2);
            short sample=(short)(wave*envelope*8500);bytes[i*2]=(byte)(sample&255);bytes[i*2+1]=(byte)((sample>>8)&255);
        }
        return bytes;
    }
}
public partial class Main
{
    private readonly Dictionary<string,AudioStreamWav> cues=new();
    private readonly List<AudioStreamPlayer> voices=new();
    private readonly Dictionary<AudioStreamPlayer,int> voicePriorities=new();
    private readonly HashSet<Shot> heardShots=new();
    private readonly HashSet<Shell> heardShells=new();
    private readonly HashSet<Destruction> heardDestructions=new();
    private Simulation? audioWorld;
    private string heardNotice="";
    private bool heardResult,mutedAudio;
    private float effectsVolume=.55f;
    private Control audioSettings=null!;
    private Button displayModeButton=null!;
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
    private void RequestQuit()
    {
        leaveForMenu=false;
        quitDialog.Title="Quit Signal Front";quitDialog.OkButtonText="Quit game";
        OpenLeaveDialog(running&&!sim.Finished?"Quit the game? Unsaved match progress will be lost.":"Quit Signal Front?");
    }
    private void RequestMainMenu()
    {
        if(!running||sim.Finished){ShowMenu();return;}
        leaveForMenu=true;
        quitDialog.Title="Leave this match";quitDialog.OkButtonText="Leave match";
        OpenLeaveDialog("Return to the main menu? Unsaved match progress will be lost.\nChoose Keep playing to return and save with F5 first.");
    }
    private void OpenLeaveDialog(string message)
    {
        dragging=false;panningBattle=false;
        quitWasPaused=paused;if(running)paused=true;
        quitDialog.DialogText=message;
        openingQuitDialog=true;
        try{quitDialog.PopupCentered(new Vector2I(500,160));}
        finally{openingQuitDialog=false;}
    }
    private void ToggleFullscreen()
    {
        var window=GetWindow();
        if(window.Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen)
        {
            var usable=DisplayServer.ScreenGetUsableRect(window.CurrentScreen);
            window.Mode=Window.ModeEnum.Windowed;
            if(usable.Size.X>0&&usable.Size.Y>0)
            {
                // Leave room for the desktop and title bar; both APIs use screen pixels.
                int height=Math.Max(1,(int)Math.Min(usable.Size.Y*.85,usable.Size.X*.85/1.6));
                window.Size=new Vector2I((int)(height*1.6),height);
                window.Position=usable.Position+(usable.Size-window.Size)/2;
            }
        }
        else window.Mode=Window.ModeEnum.Fullscreen;
        UpdateDisplayModeLabel();
    }
    private void UpdateDisplayModeLabel()
    {
        displayModeButton.Text=GetWindow().Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen
            ?"Display: Fullscreen [F11]":"Display: Windowed [F11]";
    }
    private bool settingsWasPaused;
    private void SetupAudio()
    {
        using var config=new ConfigFile();if(config.Load("user://settings.cfg")==Error.Ok)
        {var volume=config.GetValue("audio","volume",.55f);if(volume.VariantType is Variant.Type.Float or Variant.Type.Int)effectsVolume=Math.Clamp((float)volume,0,1);var mute=config.GetValue("audio","mute",false);if(mute.VariantType==Variant.Type.Bool)mutedAudio=(bool)mute;if(!float.IsFinite(effectsVolume))effectsVolume=.55f;var focus=config.GetValue("gameplay","pause_unfocused",true);if(focus.VariantType==Variant.Type.Bool)pauseWhenUnfocused=(bool)focus;}
        var musicPreference=config.GetValue("audio","music",.3f);
        if((musicPreference.VariantType is Variant.Type.Float or Variant.Type.Int)&&double.IsFinite(musicPreference.AsDouble()))
            musicVolume=Math.Clamp((float)musicPreference,0,1);
        foreach(string cue in new[]{"click","ready","warning","shot","impact","photon","repair","airshot","victory","defeat"})cues[cue]=new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=22050,Data=SoundSynthesis.Pcm(cue)};
        for(int i=0;i<6;i++){var player=new AudioStreamPlayer();AddChild(player);voices.Add(player);}
        SetupMusic();
    }
    private void PlayCue(string cue,int? priorityOverride=null)
    {
        if(quittingApplication||mutedAudio||effectsVolume<=0||!cues.TryGetValue(cue,out var stream))return;
        int priority=priorityOverride??(cue switch{"victory" or "defeat"=>3,"warning"=>2,"click" or "ready"=>1,_=>0});
        var voice=voices.FirstOrDefault(v=>!v.Playing);
        if(voice==null)
        {
            voice=voices.Where(v=>voicePriorities.GetValueOrDefault(v)<priority)
                .OrderBy(v=>voicePriorities.GetValueOrDefault(v)).FirstOrDefault();
            if(voice==null)return;
            voice.Stop();
        }
        voicePriorities[voice]=priority;
        voice.Stream=stream;voice.VolumeDb=Mathf.LinearToDb(effectsVolume);voice.Play();
    }
    private void UpdateAudio()
    {
        if(!running)return;
        if(audioWorld!=sim){foreach(var voice in voices)voice.Stop();audioWorld=sim;heardShots.Clear();heardShells.Clear();heardDestructions.Clear();heardNotice=sim.Notice;heardResult=false;}
        if(sim.Finished)
        {
            if(!heardResult)
            {
                foreach(var voice in voices)voice.Stop();
                heardResult=true;PlayCue(sim.Winner==0?"victory":"defeat");
            }
            return;
        }
        if(BattleSuspended)return;
        if(sim.Notice!=heardNotice){heardNotice=sim.Notice;PlayCue("ready");}
        foreach(var shot in sim.Shots)if(heardShots.Add(shot)&&sim.IsVisible(0,shot.To)&&SoundSynthesis.ShotCue(shot) is { } cue)PlayCue(cue,0);
        foreach(var shell in sim.Shells)if(sim.IsVisible(0,shell.To)&&heardShells.Add(shell))PlayCue("warning");
        foreach(var effect in sim.Destructions)if(heardDestructions.Add(effect)&&(effect.SeenBy&1)!=0&&sim.IsVisible(0,effect.Position))PlayCue("impact");
        heardDestructions.IntersectWith(sim.Destructions);
        heardShots.IntersectWith(sim.Shots);heardShells.IntersectWith(sim.Shells);
    }
    private void SetupAudioSettings()
    {
        GetTree().AutoAcceptQuit=false;
        GetWindow().CloseRequested+=HandleSystemQuit;systemQuitConnected=true;
        quitDialog=new ConfirmationDialog{Title="Quit Signal Front",OkButtonText="Quit game",CancelButtonText="Keep playing",Exclusive=true};
        AddChild(quitDialog);
        quitDialog.Confirmed+=()=>{if(leaveForMenu)ShowMenu();else QuitWithAudio();};
        quitDialog.Canceled+=()=>paused=quitWasPaused;
        audioSettings=new ColorRect{Size=ScreenSize,Color=new Color(0,0,0,.8f),Visible=false};ui.AddChild(audioSettings);
        var box=Panel(audioSettings,new(355,158),new(570,484),ink);
        LabelAt(box,"GAME SETTINGS",new(30,24),new(510,40),24);
        LabelAt(box,"Effects volume",new(30,86),new(510,26),14);
        var slider=new HSlider{Position=new(30,128),Size=new(510,30),MinValue=0,MaxValue=1,Step=.05,Value=effectsVolume};box.AddChild(slider);
        slider.ValueChanged+=v=>{effectsVolume=(float)v;foreach(var voice in voices)voice.VolumeDb=v<=0?-80:Mathf.LinearToDb((float)v);};
        LabelAt(box,"Music volume",new(30,158),new(510,26),14);
        var musicSlider=new HSlider{Name="MusicVolume",Position=new(30,198),Size=new(510,30),MinValue=0,MaxValue=1,Step=.05,Value=musicVolume};box.AddChild(musicSlider);
        musicSlider.ValueChanged+=v=>{musicVolume=(float)v;UpdateMusic(0);};
        var mute=new CheckButton{Text="Mute all game audio",Position=new(30,248),Size=new(300,32),ButtonPressed=mutedAudio};box.AddChild(mute);
        mute.Toggled+=v=>{mutedAudio=v;if(v)foreach(var voice in voices)voice.Stop();UpdateMusic(0);};
        ButtonAt(box,"Test sound",new(340,248),new(200,32),()=>PlayCue("ready"));
        var focus=new CheckButton{Text="Pause when window loses focus",Position=new(30,292),Size=new(510,32),ButtonPressed=pauseWhenUnfocused};box.AddChild(focus);
        focus.TooltipText="Pause local matches when switching apps. Resume manually with Pause.";
        focus.Toggled+=v=>pauseWhenUnfocused=v;
        displayModeButton=ButtonAt(box,"Display: Fullscreen [F11]",new(30,338),new(510,36),ToggleFullscreen);
        displayModeButton.TooltipText="Toggle borderless fullscreen. On Mac, F11 may require Fn. New launches start fullscreen.";
        UpdateDisplayModeLabel();
        settingsSaveStatus=LabelAt(box,"",new(30,382),new(510,24),13);
        ButtonAt(box,"Save and close",new(30,414),new(180,40),CloseAudioSettings);
        var closeUnsaved=ButtonAt(box,"Close unsaved",new(220,414),new(145,40),()=>{audioSettings.Visible=false;paused=settingsWasPaused;});
        closeUnsaved.TooltipText="Keep changes for this session without saving them for the next launch.";
        ButtonAt(box,"Quit game",new(375,414),new(165,40),RequestQuit);
    }
    private void ToggleAudioSettings()
    {
        if(audioSettings.Visible){CloseAudioSettings();return;}
        dragging=false;panningBattle=false;
        settingsWasPaused=paused;if(running)paused=true;settingsSaveStatus.Text="";UpdateDisplayModeLabel();audioSettings.Visible=true;audioSettings.MoveToFront();
    }
    private void CloseAudioSettings()
        =>SaveAndCloseAudioSettings("user://settings.cfg");
    private void SaveAndCloseAudioSettings(string path)
    {
        using var config=new ConfigFile();config.Load(path);config.SetValue("audio","volume",effectsVolume);config.SetValue("audio","music",musicVolume);config.SetValue("audio","mute",mutedAudio);config.SetValue("gameplay","pause_unfocused",pauseWhenUnfocused);
        if(config.Save(path)!=Error.Ok)
        {
            settingsSaveStatus.Text="Could not save settings. Check free disk space and try again.";
            return;
        }
        settingsSaveStatus.Text="";
        audioSettings.Visible=false;paused=settingsWasPaused;
    }
}
