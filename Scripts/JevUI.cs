using Godot;
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
namespace SignalFront;
public partial class Main
{
    private AgentSession? agentSession;
    private AgentHttpServer? agentServer;
    private JevDriver? jev;
    private AcceptDialog jevDialog=null!;
    private LineEdit jevKey=null!;
    private CheckBox jevUseModel=null!;
    private OptionButton jevCadence=null!;
    private static readonly double[] JevIntervals={.1,.2,.5,1};
    private Label jevSetupStatus=null!;
    private PanelContainer jevPanel=null!;
    private VBoxContainer jevDetails=null!;
    private Button jevHeader=null!,jevPause=null!;
    private Label jevMetrics=null!,jevAction=null!,jevFeed=null!;
    private ProgressBar jevDeadline=null!;
    private readonly Label[] jevOptions=new Label[3];
    private readonly ProgressBar[] jevBars=new ProgressBar[3];
    private bool jevExpanded=true;
    private double jevUiAt;
    internal static string LocalJevKey()
    {
        var key=OS.GetEnvironment("JEV_API_KEY");if(!string.IsNullOrWhiteSpace(key))return key;
        // Read this one literal assignment; never source arbitrary shell code.
        var path=Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),".zshrc");
        if(!File.Exists(path))return "";
        foreach(var line in File.ReadLines(path))
        {
            var match=Regex.Match(line,"^\\s*(?:export\\s+)?JEV_API_KEY\\s*=\\s*(?:\"([^\"$`]+)\"|'([^']+)'|([A-Za-z0-9_.-]+))\\s*(?:#.*)?$");
            if(match.Success)key=Enumerable.Range(1,3).Select(i=>match.Groups[i].Value).First(v=>v.Length>0);
        }
        return key;
    }
    private void SetupJev()
    {
        jevDialog=new AcceptDialog{Title=Loc.T("Jev player"),Size=new(490,280),Exclusive=true,DialogHideOnOk=false,Theme=CreateDialogTheme()};AddChild(jevDialog);
        var form=new VBoxContainer();jevDialog.AddChild(form);
        var description=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(450,48)};Loc.Bind(description,"Jev controls Bastion. Watch a match against the rules AI.");form.AddChild(description);
        var setup=new HBoxContainer();form.AddChild(setup);
        var fundsLabel=new Label();Loc.Bind(fundsLabel,"Starting credits");setup.AddChild(fundsLabel);setup.AddChild(StartingFundsChoice());
        var timing=new HBoxContainer();form.AddChild(timing);var timingLabel=new Label();Loc.Bind(timingLabel,"Decision interval");timing.AddChild(timingLabel);
        jevCadence=new OptionButton();foreach(double seconds in JevIntervals)jevCadence.AddItem($"{seconds*1000:0} ms");jevCadence.Select(1);timing.AddChild(jevCadence);
        jevKey=new LineEdit{Secret=true,PlaceholderText="JEV_API_KEY",CustomMinimumSize=new(440,36)};form.AddChild(jevKey);
        jevUseModel=new CheckBox{Text=Loc.T("Use Jev (uncheck for external API control)"),ButtonPressed=true};form.AddChild(jevUseModel);Loc.Bind(jevUseModel,"Use Jev (uncheck for external API control)");
        jevSetupStatus=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(440,52)};form.AddChild(jevSetupStatus);
        jevDialog.GetOkButton().Text=Loc.T("Start Jev match");jevDialog.Confirmed+=()=>StartJevMatch(jevUseModel.ButtonPressed,jevKey.Text);
        jevPanel=new PanelContainer{Visible=false,MouseFilter=Control.MouseFilterEnum.Stop};ui.AddChild(jevPanel);
        jevPanel.AddThemeStyleboxOverride("panel",new StyleBoxFlat{BgColor=new Color("0b192bea"),BorderColor=new Color("31566a"),BorderWidthTop=1,BorderWidthLeft=1,BorderWidthBottom=1,BorderWidthRight=1,CornerRadiusTopLeft=10,CornerRadiusTopRight=10,CornerRadiusBottomLeft=10,CornerRadiusBottomRight=10,ContentMarginLeft=14,ContentMarginRight=14,ContentMarginTop=10,ContentMarginBottom=10});
        jevPanel.Resized+=PositionJevPanel;
        var column=new VBoxContainer();column.AddThemeConstantOverride("separation",8);jevPanel.AddChild(column);
        jevHeader=new Button{Text="JEV",Flat=true,ClipText=true,Alignment=HorizontalAlignment.Left};column.AddChild(jevHeader);
        jevHeader.Pressed+=()=>{jevExpanded=!jevExpanded;jevDetails.Visible=jevExpanded;jevPanel.Size=Vector2.Zero;};
        jevDetails=new VBoxContainer();jevDetails.AddThemeConstantOverride("separation",7);column.AddChild(jevDetails);
        jevMetrics=new Label();jevMetrics.AddThemeFontSizeOverride("font_size",12);jevDetails.AddChild(jevMetrics);
        jevDeadline=new ProgressBar{MaxValue=8,ShowPercentage=false,CustomMinimumSize=new(0,4)};jevDetails.AddChild(jevDeadline);
        jevAction=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(300,34)};jevDetails.AddChild(jevAction);
        for(int i=0;i<3;i++)
        {jevOptions[i]=new Label{TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis};jevOptions[i].AddThemeFontSizeOverride("font_size",11);jevDetails.AddChild(jevOptions[i]);jevBars[i]=new ProgressBar{MaxValue=1,ShowPercentage=false,CustomMinimumSize=new(0,5)};jevBars[i].AddThemeStyleboxOverride("fill",new StyleBoxFlat{BgColor=new Color("63d5c5"),CornerRadiusTopLeft=3,CornerRadiusTopRight=3,CornerRadiusBottomLeft=3,CornerRadiusBottomRight=3});jevDetails.AddChild(jevBars[i]);}
        jevFeed=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(300,65)};jevFeed.AddThemeFontSizeOverride("font_size",11);jevDetails.AddChild(jevFeed);
        var controls=new HBoxContainer();jevDetails.AddChild(controls);
        jevPause=new Button{Text=Loc.T("Pause Jev")};controls.AddChild(jevPause);jevPause.Pressed+=()=>{if(jev!=null)jev.Paused=!jev.Paused;};
        var copy=new Button{Text=Loc.T("Copy API connection")};controls.AddChild(copy);Loc.Bind(copy,"Copy API connection");
        copy.Pressed+=()=>{if(agentServer!=null)DisplayServer.ClipboardSet(System.Text.Json.JsonSerializer.Serialize(new{url=agentServer.Address,token=agentServer.Token}));};
    }
    private void ShowJev()
    {jevDialog.Title=Loc.T("Jev player");jevDialog.GetOkButton().Text=Loc.T("Start Jev match");jevKey.Text=LocalJevKey();jevSetupStatus.Text=Loc.T(jevKey.Text.Length>0?"Local key loaded. Stored only for this session.":"Enter a TypeSafe key or use external API control.");jevDialog.PopupCentered();}
    private void StartJevMatch(bool useModel,string key)
    {
        if(useModel&&string.IsNullOrWhiteSpace(key)){jevSetupStatus.Text=Loc.T("A TypeSafe API key is required.");return;}
        StopJev();
        AgentHttpServer server;
        try{server=new AgentHttpServer();}
        catch(Exception){jevSetupStatus.Text=Loc.T("Could not open local API port 18771.");return;}
        var config=new MatchParticipants(new[]{new ParticipantConfig(0,0,ParticipantController.ExternalAgent,Faction.Bastion,0,0),new ParticipantConfig(1,1,ParticipantController.Computer,Faction.Veil,1,1)});
        if(models.ItemCount==0){AddModelChoice(RulesOnlyModel);models.Select(0);}
        StartParticipantMatch(config);agentServer=server;agentSession=new(sim,0);if(useModel)jev=new(agentSession,key,intervalSeconds:JevIntervals[Math.Max(0,jevCadence.Selected)]);
        jevKey.Text="";jevDialog.Hide();jevExpanded=true;jevDetails.Visible=true;jevPanel.Size=Vector2.Zero;
        if(!replayRecording)ToggleReplayRecording();UpdateJevPanel();
    }
    private void StopJev()
    {jev?.Dispose();jev=null;agentServer?.Dispose();agentServer=null;agentSession=null;if(jevPanel!=null)jevPanel.Visible=false;}
    private void TickJev()
    {
        if(agentSession==null)return;
        if(agentSession.World!=sim||!running||replaySession!=null){StopJev();return;}
        agentServer?.Pump(agentSession,jev?.Status()??new{state="External API"},BattleSuspended||sim.Finished);
        jev?.Tick(BattleSuspended);UpdateJevPanel();
    }
    private void PositionJevPanel()=>jevPanel.Position=new(ScreenSize.X-jevPanel.Size.X-14,Math.Max(70,ScreenSize.Y-jevPanel.Size.Y-160));
    private void UpdateJevPanel()
    {
        if(agentSession==null)return;
        jevPanel.Visible=running;jevPanel.CustomMinimumSize=new(Math.Min(338,ScreenSize.X-28),0);jevPanel.Size=jevPanel.GetCombinedMinimumSize();
        PositionJevPanel();
        if(Time.GetTicksMsec()<jevUiAt)return;jevUiAt=Time.GetTicksMsec()+200;
        jevPause.Disabled=jev==null;jevPause.Text=Loc.T(jev?.Paused==true?"Resume Jev":"Pause Jev");
        string state=jev?.State??"External API";
        var recent=agentSession.Events.Where(e=>!e.Action.StartsWith("Keep existing")).TakeLast(3).Reverse();
        var last=agentSession.Events.LastOrDefault(e=>e.Applied&&!e.Action.StartsWith("Keep existing"));
        jevHeader.Text=$"JEV · {Loc.T(state)}  {(jevExpanded?"▾":"▸")}";
        jevHeader.TooltipText=last?.Action??"";
        if(!jevExpanded&&last!=null)jevHeader.Text=$"JEV · {AgentActionLabel(last.Action)} ▸";
        if(jev==null)
        {
            jevMetrics.Text=Loc.T("External API connected to seat 1");jevDeadline.Visible=false;
            jevAction.Text=last==null?Loc.T("Waiting for controller"):AgentActionLabel(last.Action);
            foreach(var option in jevOptions)option.Visible=false;foreach(var bar in jevBars)bar.Visible=false;
            jevFeed.Text=string.Join("\n",recent.Select(e=>$"{(e.Applied?"✓":"×")} {AgentActionLabel(e.Action)}"));return;
        }
        jevDeadline.Visible=true;
        jevMetrics.Text=$"{jev.Model} · {jev.IntervalSeconds*1000:0} ms\n"+Loc.F("Calls {0}   Applied {1}   Errors {2}",jev.Calls,jev.Applied,jev.Errors)+"\n"+Loc.F("Latency {0} ms   Late {1}   Tokens {2}",(int)jev.LastLatency,jev.Late,jev.Tokens);
        jevDeadline.Value=jev.DeadlineRemaining;
        jevAction.Text=Loc.T(jev.State=="Deciding"?"Choosing from legal actions":"Latest decision")+"\n"+(last==null?Loc.T("Waiting for Jev"):AgentActionLabel(last.Action));
        var selected=jev.Choices.FirstOrDefault(c=>c.Channel=="economy")??jev.Choices.FirstOrDefault();
        var probabilities=selected?.Probabilities.OrderByDescending(p=>p.Value).Take(3).ToArray();
        for(int i=0;i<3;i++)
        {
            bool visible=probabilities!=null&&i<probabilities.Length;jevOptions[i].Visible=jevBars[i].Visible=visible;if(!visible)continue;
            var option=probabilities![i];var candidate=jev.Candidates.FirstOrDefault(c=>c.Id==option.Key);
            jevOptions[i].Text=$"{option.Value:P0}  {AgentActionLabel(candidate?.Label??option.Key)}";jevBars[i].Value=option.Value;
        }
        jevFeed.Text=jev.LastError!=""?Loc.F("API error: {0}",jev.LastError):string.Join("\n",recent.Select(e=>$"{(e.Applied?"✓":"×")} {AgentActionLabel(e.Action)}"));
    }
    private static string AgentActionLabel(string label)
    {
        if(label.StartsWith("Build ")&&Enum.TryParse<Kind>(label.Split(' ',':')[1],out var building))
            return Loc.F("Build {0}",Loc.T(Content.Get(building).Name));
        if(label.StartsWith("Produce ")&&Enum.TryParse<Kind>(label.Split(' ',':')[1],out var unit))
            return Loc.F("Recruit {0}",Loc.T(Content.Get(unit).Name));
        if(label.StartsWith("Assign harvester"))
            return Loc.T("Assign idle harvester to ore");
        if(label.StartsWith("Attack visible"))
            return Loc.T("Attack visible enemy");
        return Loc.T(label);
    }
}
