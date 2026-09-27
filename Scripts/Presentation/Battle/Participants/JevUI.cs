// JevUI.cs — 配置 Jev 与 Laya 外部代理并管理本地连接入口。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：LocalJevKey、SetupJev、UpdateJevProviderSetup、StartJevMatch。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
namespace SignalFront;
// 本分文件负责：配置 Jev 与 Laya 外部代理并管理本地连接入口；与同名 partial 类型共享状态。
public partial class Main
{
    private AgentSession? agentSession;
    private AgentHttpServer? agentServer;
    private JevDriver? jev;
    private AcceptDialog jevDialog=null!;
    private LineEdit jevKey=null!;
    private OptionButton jevProviderChoice=null!;
    private OptionButton jevCadence=null!,jevFactionChoice=null!,jevMapChoice=null!;
    private static readonly double[] JevIntervals={.5,1,2,3};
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
        if(DistributionPolicy.MacAppStore)return "";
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
        jevDialog=new AcceptDialog{Title=Loc.T("AI opponent"),Size=new(490,340),Exclusive=true,DialogHideOnOk=false,Theme=CreateDialogTheme()};AddChild(jevDialog);AlignDialogActions(jevDialog);
        var form=new VBoxContainer();jevDialog.AddChild(form);
        var description=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(450,36)};Loc.Bind(description,"Choose a model to command your faction against the rules AI.");form.AddChild(description);
        var battlefield=new HBoxContainer();form.AddChild(battlefield);
        var factionLabel=new Label();Loc.Bind(factionLabel,"Faction");battlefield.AddChild(factionLabel);
        jevFactionChoice=new OptionButton();foreach(var faction in Factions.Playable)jevFactionChoice.AddItem(Factions.Name(faction));jevFactionChoice.Select(0);battlefield.AddChild(jevFactionChoice);
        var battlefieldLabel=new Label();Loc.Bind(battlefieldLabel,"Battlefield");battlefield.AddChild(battlefieldLabel);
        jevMapChoice=new OptionButton();foreach(var choice in Enum.GetValues<ParticipantMap>().Where(m=>(int)m<5||WorldAtlas.Briefs[(int)m-5].Players==2))jevMapChoice.AddItem(Loc.T(ParticipantBattlefield.Name(choice)),(int)choice);jevMapChoice.Select(jevMapChoice.GetItemIndex(5));battlefield.AddChild(jevMapChoice);
        for(int index=0;index<5;index++)jevMapChoice.SetItemDisabled(index,true);
        var setup=new HBoxContainer();form.AddChild(setup);
        var fundsLabel=new Label();Loc.Bind(fundsLabel,"Starting credits");setup.AddChild(fundsLabel);setup.AddChild(StartingFundsChoice());
        var timing=new HBoxContainer();form.AddChild(timing);var timingLabel=new Label();Loc.Bind(timingLabel,"Minimum decision interval");timing.AddChild(timingLabel);
        jevCadence=new OptionButton();foreach(double seconds in JevIntervals)jevCadence.AddItem($"{seconds:0.#} s");jevCadence.Select(1);timing.AddChild(jevCadence);
        jevKey=new LineEdit{Secret=true,PlaceholderText="JEV_API_KEY",CustomMinimumSize=new(440,36)};form.AddChild(jevKey);
        jevProviderChoice=new OptionButton();foreach(var name in LayaAvailable?new[]{"Jev","Laya"}:new[]{"Jev"})jevProviderChoice.AddItem(name);form.AddChild(jevProviderChoice);
        jevProviderChoice.ItemSelected+=_=>UpdateJevProviderSetup();
        jevSetupStatus=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(440,52)};form.AddChild(jevSetupStatus);
        jevDialog.GetOkButton().Text=Loc.T("Start AI match");jevDialog.Confirmed+=()=>StartJevMatch(jevProviderChoice.Selected==1?AgentProvider.Laya:AgentProvider.Jev,jevKey.Text);
        jevPanel=new PanelContainer{Visible=false,MouseFilter=Control.MouseFilterEnum.Stop};ui.AddChild(jevPanel);
        jevPanel.AddThemeStyleboxOverride("panel",new StyleBoxFlat{BgColor=new Color(UiPalette.Surface+"ea"),BorderColor=new Color(UiPalette.Border),BorderWidthTop=1,BorderWidthLeft=1,BorderWidthBottom=1,BorderWidthRight=1,CornerRadiusTopLeft=10,CornerRadiusTopRight=10,CornerRadiusBottomLeft=10,CornerRadiusBottomRight=10,ContentMarginLeft=14,ContentMarginRight=14,ContentMarginTop=10,ContentMarginBottom=10});
        jevPanel.Resized+=PositionJevPanel;
        var column=new VBoxContainer();column.AddThemeConstantOverride("separation",8);jevPanel.AddChild(column);
        jevHeader=new Button{Text="JEV",Flat=true,ClipText=true,Alignment=HorizontalAlignment.Left};column.AddChild(jevHeader);
        jevHeader.Pressed+=()=>{jevExpanded=!jevExpanded;jevDetails.Visible=jevExpanded;jevPanel.Size=Vector2.Zero;};
        jevDetails=new VBoxContainer();jevDetails.AddThemeConstantOverride("separation",7);column.AddChild(jevDetails);
        jevMetrics=new Label();jevMetrics.AddThemeFontSizeOverride("font_size",12);jevDetails.AddChild(jevMetrics);
        jevDeadline=new ProgressBar{MaxValue=8,ShowPercentage=false,CustomMinimumSize=new(0,4)};jevDetails.AddChild(jevDeadline);
        jevAction=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(300,34)};jevDetails.AddChild(jevAction);
        for(int i=0;i<3;i++)
        {jevOptions[i]=new Label{TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis};jevOptions[i].AddThemeFontSizeOverride("font_size",11);jevDetails.AddChild(jevOptions[i]);jevBars[i]=new ProgressBar{MaxValue=1,ShowPercentage=false,CustomMinimumSize=new(0,5)};jevBars[i].AddThemeStyleboxOverride("fill",new StyleBoxFlat{BgColor=UiPalette.Accent,CornerRadiusTopLeft=3,CornerRadiusTopRight=3,CornerRadiusBottomLeft=3,CornerRadiusBottomRight=3});jevDetails.AddChild(jevBars[i]);}
        jevFeed=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(300,65)};jevFeed.AddThemeFontSizeOverride("font_size",11);jevDetails.AddChild(jevFeed);
        var controls=new HBoxContainer();jevDetails.AddChild(controls);
        jevPause=new Button{Text=Loc.T("Pause model")};controls.AddChild(jevPause);jevPause.Pressed+=()=>{if(jev!=null)jev.Paused=!jev.Paused;};
        var copy=new Button{Text=Loc.T("Copy API connection")};controls.AddChild(copy);Loc.Bind(copy,"Copy API connection");
        copy.Pressed+=()=>{if(agentServer!=null)DisplayServer.ClipboardSet(System.Text.Json.JsonSerializer.Serialize(new{url=agentServer.Address,token=agentServer.Token}));};
    }
    private void ShowJev()
    {Loc.Refresh(jevDialog);jevDialog.Title=Loc.T("AI opponent");jevDialog.GetOkButton().Text=Loc.T("Start AI match");for(int i=0;i<Factions.Playable.Count;i++)jevFactionChoice.SetItemText(i,Factions.Name(Factions.Playable[i]));for(int i=0;i<jevMapChoice.ItemCount;i++)jevMapChoice.SetItemText(i,Loc.T(ParticipantBattlefield.Name((ParticipantMap)jevMapChoice.GetItemId(i))));jevKey.Text=LocalJevKey();UpdateJevProviderSetup();jevDialog.PopupCentered();}
    private void UpdateJevProviderSetup()
    {
        int provider=jevProviderChoice.Selected;jevKey.Visible=provider==0;
        jevSetupStatus.Text=Loc.T(provider==1?"Start the local Laya service on port 18772 first.":jevKey.Text.Length>0?"Local key loaded. Stored only for this session.":"Enter a Jev API key before starting.");
    }
    private void StartJevMatch(AgentProvider? provider,string key)
    {
        if(provider==null||provider==AgentProvider.Laya&&!LayaAvailable)return;
        if(provider==AgentProvider.Jev&&string.IsNullOrWhiteSpace(key)){jevSetupStatus.Text=Loc.T("A TypeSafe API key is required.");return;}
        if(provider==AgentProvider.Laya&&!LocalLayaReady()){jevSetupStatus.Text=Loc.T("Start the local Laya service on port 18772 first.");return;}
        if(AiDataConsent.Require(jevDialog,"https://api.typesafe.ai/v1/systemone","battle observations and action choices",()=>StartJevMatch(provider,key)))return;
        StopJev();
        AgentHttpServer? server=null;
        try{if(!DistributionPolicy.MacAppStore)server=new AgentHttpServer();}
        catch(Exception){jevSetupStatus.Text=Loc.T("Could not open local API port 18771.");return;}
        var faction=Factions.FromChoice(jevFactionChoice.Selected);
        var config=new MatchParticipants(new[]{new ParticipantConfig(0,0,ParticipantController.ExternalAgent,faction,0,0)
            {RuleBaseline=provider==AgentProvider.Laya},
            new ParticipantConfig(1,1,ParticipantController.Computer,Factions.DefaultOpponent(faction),1,1)},
            battlefield:(ParticipantMap)jevMapChoice.GetSelectedId());
        if(models.ItemCount==0){AddModelChoice(RulesOnlyModel);models.Select(0);}
        StartParticipantMatch(config);agentServer=server;agentSession=new(sim,0,provider==AgentProvider.Laya&&startingFunds==5000);if(provider!=null)jev=JevDriverFactory.Create(agentSession,key,intervalSeconds:JevIntervals[Math.Max(0,jevCadence.Selected)],provider:provider.Value);
        jevKey.Text="";jevDialog.Hide();jevExpanded=true;jevDetails.Visible=true;jevPanel.Size=Vector2.Zero;
        if(!recording.Active)ToggleReplayRecording();UpdateJevPanel();
    }
    private static bool LocalLayaReady()
    {
        if(!LayaAvailable)return false;
        try
        {
            using var http=new System.Net.Http.HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromMilliseconds(600)};
            using var json=System.Text.Json.JsonDocument.Parse(http.GetStringAsync("http://127.0.0.1:18772/health").GetAwaiter().GetResult());
            return json.RootElement.GetProperty("ready").GetBoolean();
        }
        catch(Exception){return false;}
    }
    private void StopJev()
    {jev?.Dispose();jev=null;agentServer?.Dispose();agentServer=null;agentSession=null;if(jevPanel!=null)jevPanel.Visible=false;}
    private void TickJev()
    {
        if(agentSession==null)return;
        if(agentSession.World!=sim||!running||replayUi.Session!=null){StopJev();return;}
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
        jevPause.Disabled=jev==null;jevPause.Text=Loc.T(jev?.Paused==true?"Resume model":"Pause model");
        string state=jev?.State??"External API";
        var recent=agentSession.Events.Where(e=>!e.Action.StartsWith("Keep existing")).TakeLast(3).Reverse();
        var last=agentSession.Events.LastOrDefault(e=>e.Applied&&!e.Action.StartsWith("Keep existing"));
        string modelLabel=jev?.Provider==AgentProvider.Laya?"LAYA":"JEV";
        jevHeader.Text=$"{modelLabel} · {Loc.T(state)}  {(jevExpanded?"▾":"▸")}";
        jevHeader.TooltipText=last?.Action??"";
        if(!jevExpanded&&last!=null)jevHeader.Text=$"{modelLabel} · {AgentActionLabel(last.Action)} ▸";
        if(jev==null)
        {
            jevMetrics.Text=Loc.T("External API connected to seat 1");jevDeadline.Visible=false;
            jevAction.Text=last==null?Loc.T("Waiting for controller"):AgentActionLabel(last.Action);
            foreach(var option in jevOptions)option.Visible=false;foreach(var bar in jevBars)bar.Visible=false;
            jevFeed.Text=string.Join("\n",recent.Select(e=>$"{(e.Applied?"✓":"×")} {AgentActionLabel(e.Action)}"));return;
        }
        jevDeadline.Visible=true;
        jevMetrics.Text=$"{jev.Model} · {jev.IntervalSeconds:0.#} s\n"+Loc.F("Calls {0}   Applied {1}   Errors {2}",jev.Calls,jev.Applied,jev.Errors)+"\n"+Loc.F("Latency {0} ms   Late {1}   Tokens {2}",(int)jev.LastLatency,jev.Late,jev.Tokens);
        if(jev.Provider==AgentProvider.Laya)jevMetrics.Text+="\n"+Loc.T(agentSession.AdviceStatus);
        jevDeadline.Value=jev.DeadlineRemaining;
        jevAction.Text=Loc.T(jev.State=="Deciding"?"Choosing from legal actions":"Latest decision")+"\n"+(last==null?Loc.T("Waiting for model"):AgentActionLabel(last.Action));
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
