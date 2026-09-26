// ParticipantView.cs — 按观看者身份提供颜色、联盟和可见性查询。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：ControllerLabel、SetupParticipantView、UpdateParticipantView、ParticipantSpectatorInput。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;
// 本分文件负责：按观看者身份提供颜色、联盟和可见性查询；与同名 partial 类型共享状态。
public partial class Main
{
    private int spectatorOwner=-1;
    private int LocalOwner=>sim.LocalHumanOwner??0;
    private OptionButton participantViewChoice=null!;
    private Label participantStanding=null!;
    private Label participantViewStatus=null!;
    private bool IsParticipantSpectator=>sim.Participants!=null&&
        (replayUi.Session!=null||sim.LocalHumanOwner is not { } owner||!sim.Lifecycle!.IsActive(owner));
    private string BattleMapName=>sim.Participants==null?Maps.DisplayName(sim.MapIndex):Loc.T(sim.Map.Name);
    private int ViewOwner=>IsParticipantSpectator?spectatorOwner:LocalOwner;
    private static readonly string[] ParticipantColors={"65d4dd","f07868","9ad36c","bf9aef","f2bd64","739feb"};
    private static readonly Color[] ParticipantPalette=ParticipantColors.Select(value=>new Color(value)).ToArray();
    private Color ParticipantColor(int owner)=>sim.Participants==null?(owner==0?cyan:red):ParticipantPalette[sim.Participants.Players[owner].ColorSlot];
    private static string ControllerLabel(ParticipantConfig participant)=>participant.Controller switch
    {
        ParticipantController.LocalHuman=>Loc.T("Human"),
        ParticipantController.ExternalAgent when participant.ExternalProvider==AgentProvider.Jev=>Loc.T("Jev"),
        ParticipantController.ExternalAgent when LayaAvailable&&participant.ExternalProvider==AgentProvider.Laya=>Loc.T("Laya"),
        _=>Loc.T("Rules")
    };
    private bool CanView(Unit unit)=>ViewOwner<0||sim.CanSee(ViewOwner,unit);
    private bool ViewerVisible(Vector2 point)=>ViewOwner<0||sim.IsVisible(ViewOwner,point);
    // A seat must have witnessed the event and still see its location. Full-map observers
    // intentionally bypass both restrictions; changing seats never changes the stored mask.
    private bool ViewerWitnessed(Destruction effect)=>
        (ViewOwner<0||(effect.SeenBy&(1<<ViewOwner))!=0)&&ViewerVisible(effect.Position);
    private bool ViewerExplored(Vector2 point)=>ViewOwner<0||sim.IsExplored(ViewOwner,point);
    private bool ViewerCellVisible(int x,int y)=>ViewOwner<0||sim.Visible[ViewOwner,x,y];
    private bool ViewerCellExplored(int x,int y)=>ViewOwner<0||sim.Explored[ViewOwner,x,y];
    private int ViewerOreAmount(Ore ore)=>ViewOwner<0?ore.Amount:sim.KnownOreAmount(ViewOwner,ore);
    private void SetupParticipantView()
    {
        participantViewChoice=LobbyChoice(new[]{"Spectate / full map","Seat 1","Seat 2","Seat 3","Seat 4","Seat 5","Seat 6"},220);
        participantViewChoice.Position=new(22,244);participantViewChoice.Visible=false;ui.AddChild(participantViewChoice);
        participantViewChoice.ItemSelected+=_=>{spectatorOwner=participantViewChoice.Selected-1;if(spectatorOwner>=0){camera.Offset+=battleCenter-Project(sim.Base(spectatorOwner).Position);ClampBattleCamera();}};
        participantStanding=LabelAt(ui,"",new(22,286),new(260,175),13);participantStanding.Visible=false;
        participantViewStatus=LabelAt(ui,"",new(22,22),new(920,60),16,Colors.White);participantViewStatus.Visible=false;
        participantViewStatus.AddThemeColorOverride("font_shadow_color",Colors.Black);
        participantViewStatus.AddThemeConstantOverride("shadow_offset_x",1);participantViewStatus.AddThemeConstantOverride("shadow_offset_y",1);
    }
    private void UpdateParticipantView()
    {
        if(participantViewChoice==null)return;
        bool multi=running&&sim.Participants!=null;
        participantViewChoice.Visible=multi&&IsParticipantSpectator&&!sim.Finished;
        participantStanding.Visible=multi&&IsParticipantSpectator&&!sim.Finished;
        participantViewStatus.Visible=multi&&IsParticipantSpectator;
        if(!multi)return;
        for(int i=1;i<participantViewChoice.ItemCount;i++)participantViewChoice.SetItemDisabled(i,i>sim.Teams.Length);
        if(IsParticipantSpectator)
        {
            selection.ClearTargets();placing=null;attackMove=false;sidebar.Visible=false;
            supportButton.Visible=false;stormButton.Visible=false;warheadButton.Visible=false;chronoButton.Visible=false;fieldButton.Visible=false;transportButton.Visible=false;coreAlertButton.Visible=false;
            hud.Text=ViewOwner<0?Loc.F("SPECTATING / {0} participants",sim.Teams.Length):Loc.F("Seat {0} / credits ${1} / units {2}",ViewOwner+1,(int)sim.Teams[ViewOwner].Credits,sim.MobileCount(ViewOwner));
            participantViewStatus.Text=replayUi.Session!=null?
                Loc.F("REPLAY / {0} / {1} of {2} / x{3}",BattleMapName,TimeText(sim.TickIndex),TimeText(replayUi.Session.DurationTicks),replayUi.Speed)+Loc.T(replayUi.Paused?" / PAUSED":""):
                hud.Text+" / "+TimeText(sim.TickIndex);
            participantStanding.Text=Loc.T("SPECTATING / no unit control")+"\n"+string.Join("\n",sim.Participants!.Players.Select(p=>
                Loc.F("Seat {0} / alliance {1} / {2}",p.Id+1,p.AllianceId+1,Loc.T(sim.Lifecycle!.IsActive(p.Id)?"Active":"Eliminated"))+" / "+ControllerLabel(p)));
        }
    }
    private bool ParticipantSpectatorInput(InputEvent input)
    {
        if(!IsParticipantSpectator)return false;
        if(input is InputEventKey k&&k.Pressed&&!k.Echo)
        {
            if(k.Keycode==Key.Escape)battleOptions.ShowPopup();
            if(k.Keycode==Key.Pause)TogglePause();
        }
        return true;
    }
    private void UpdateParticipantDebrief()
    {
        bool draw=sim.Lifecycle!.Outcome==MatchOutcome.Draw;
        bool human=sim.Participants!.Players.Any(p=>p.Controller==ParticipantController.LocalHuman);
        bool won=!draw&&human&&sim.Lifecycle.WinningAlliance==sim.Participants.Players[LocalOwner].AllianceId;
        outcome.Text=Loc.T(draw?"DRAW":human?(won?"VICTORY":"DEFEAT"):"BATTLE COMPLETE");outcome.Modulate=draw?Colors.White:human&&!won?red:cyan;
        debriefReason.Text=draw?Loc.T("All command cores were destroyed."):Loc.F("Alliance {0} wins.",sim.Lifecycle.WinningAlliance!.Value+1);
        debriefStats.Text=Loc.F("TIME {0} / PARTICIPANTS {1}",$"{(int)sim.Time/60:00}:{(int)sim.Time%60:00}",sim.Teams.Length);
        debriefComparison.Visible=false;debriefSkirmish.Visible=false;debriefAdvice.Visible=true;
        debriefAdvice.Position=new(36,236);debriefAdvice.Size=new(608,200);
        debriefAdvice.Text=Loc.T("Seat / alliance / income / produced / status")+"\n"+string.Join("\n",sim.Participants.Players.Select(p=>
            $"{p.Id+1} / {p.AllianceId+1} / ${sim.Teams[p.Id].Earned} / {sim.Teams[p.Id].Produced} / "+Loc.T(sim.Lifecycle.IsActive(p.Id)?"Active":"Eliminated")));
        debriefReplay.Position=new(36,456);debriefMenu.Position=new(352,456);result.Size=new(680,532);
        debriefShade.MoveToFront();result.MoveToFront();ApplyResponsiveLayout();
    }
}
