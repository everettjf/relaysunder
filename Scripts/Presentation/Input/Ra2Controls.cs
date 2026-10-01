// Ra2Controls.cs — 把停止、守卫、展开与散开快捷键转成战斗操作。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：StopOrder、GuardOrder、DeployOrder、ScatterOrder。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// Red Alert 2 style controls: right-button drag scrolling, edge scrolling, stop/guard/deploy/scatter,
// jump to the last event, and same-kind double-click selection. Every helper here reuses the
// existing order and camera APIs; none of them changes simulation rules.
public partial class Main
{
    // A right click becomes a scroll only after the pointer travels this far. Four pixels turned ordinary hand
    // jitter and trackpad clicks into tiny drags that issued no order, so one click often seemed to do nothing.
    private const float RightDragThreshold=10f;
    private const float EdgeScrollMargin=16f;
    private const float EdgeScrollPixelsPerSecond=1100f;
    private const ulong DoubleClickWindowMilliseconds=400;

    private bool rightButtonHeld,rightButtonDragged,rightClickReady;
    private Vector2 rightButtonPressAt;
    private ulong lastLeftClickAt;
    private int lastLeftClickUnit=-1;
    private Simulation? lastEventWorld;
    private float lastTrackedDestructionAt=-1;
    private readonly System.Collections.Generic.Dictionary<int,float> trackedUnitHealth=new();
    private float attackTrackAt,lastUnitAttackAt=-1;
    private int attackTrackOwner=-1;
    private Vector2? lastEventPosition;

    private UnitStatus[] SelectedTroops()=>battle.Queries.SelectedUnits(LocalOwner,selected,mobileOnly:true);

    // S: cancel the current mission and hold exactly where the unit stands.
    private void StopOrder()
    {
        if(!running||sim.Finished||BattleSuspended)return;
        attackMove=false;if(tutorial!=null)tutorialReleased=true;
        int count=battle.Orders.ControlSelection(LocalOwner,selected,SelectionCommand.Stop);
        PlayUnitAcknowledgement(count>0?"order":"reject");
        lastEvent=count==0?Loc.T("Nothing selected to stop."):Loc.F("Stopped {0} units. Q returns AI control.",count);
    }

    // G: hold position but leave local reactions active, so the unit may still retreat when threatened.
    private void GuardOrder()
    {
        if(!running||sim.Finished||BattleSuspended)return;
        attackMove=false;if(tutorial!=null)tutorialReleased=true;
        int count=battle.Orders.ControlSelection(LocalOwner,selected,SelectionCommand.Guard);
        PlayUnitAcknowledgement(count>0?"order":"reject");
        lastEvent=count==0?Loc.T("Nothing selected to guard."):Loc.F("Guarding with {0} units. Local reactions stay active.",count);
    }

    // D: only units that actually deploy respond, matching the original's unit-specific deploy key.
    private void DeployOrder()
    {
        if(!running||sim.Finished||BattleSuspended)return;
        attackMove=false;if(tutorial!=null)tutorialReleased=true;
        int count=battle.Orders.ControlSelection(LocalOwner,selected,SelectionCommand.Deploy);
        PlayUnitAcknowledgement(count>0?"order":"reject");
        lastEvent=count==0?Loc.T("Deploy applies to siege crawlers and Atlas carriers."):Loc.F("Deploying {0} units.",count);
    }

    // X: short evasive move away from visible threats and incoming shells.
    private void ScatterOrder()
    {
        if(!running||sim.Finished||BattleSuspended)return;
        attackMove=false;if(tutorial!=null)tutorialReleased=true;
        int count=battle.Orders.ControlSelection(LocalOwner,selected,SelectionCommand.Scatter);
        PlayUnitAcknowledgement(count>0?"order":"reject");
        lastEvent=count==0?Loc.T("Nothing selected to scatter."):Loc.F("Scattered {0} units.",count);
    }

    // Space: look at the place of the most recent event, exactly like the original.
    private void JumpToLastEvent()
    {
        if(!running||sim.Finished)return;
        var point=lastEventPosition??sim.Base(LocalOwner).Position;
        camera.Offset+=battleCenter-Project(point);
        ClampBattleCamera();
    }

    private void TrackLastEvent()
    {
        if(!running)return;
        if(lastEventWorld!=sim||attackTrackOwner!=LocalOwner)
        {lastEventWorld=sim;lastTrackedDestructionAt=-1;lastEventPosition=null;trackedUnitHealth.Clear();attackTrackAt=0;lastUnitAttackAt=-1;attackTrackOwner=LocalOwner;}
        if(sim.Time>=attackTrackAt)
        {
            attackTrackAt=sim.Time+.1f;
            var troops=battle.Queries.SelectedUnits(LocalOwner,sim.Units.Select(u=>u.Id).ToHashSet());
            foreach(var unit in troops)
            {
                if(trackedUnitHealth.TryGetValue(unit.Id,out float hp)&&unit.Hp<hp-.01f){lastEventPosition=unit.Position;lastUnitAttackAt=sim.Time;}
                trackedUnitHealth[unit.Id]=unit.Hp;
            }
            var alive=troops.Select(u=>u.Id).ToHashSet();
            foreach(int id in trackedUnitHealth.Keys.Where(id=>!alive.Contains(id)).ToArray())trackedUnitHealth.Remove(id);
        }
        if(lastEventPosition==null&&coreDamageAlert.Visible(sim))lastEventPosition=sim.Base(LocalOwner).Position;
        foreach(var effect in sim.Destructions)
        {
            if(effect.At<=lastTrackedDestructionAt)continue;
            if((effect.SeenBy&(1<<LocalOwner))==0||!ViewerVisible(effect.Position))continue;
            lastTrackedDestructionAt=effect.At;if(effect.At>=lastUnitAttackAt)lastEventPosition=effect.Position;
        }
    }

    // Red Alert 2 scrolls while the pointer rests against the edge of the battlefield. It is limited
    // to the battlefield rectangle, to a focused window and to a battle that is actually running, so
    // it can never fight the pause overlay, a dialog or the sidebar.
    private void EdgeScroll(float delta)=>EdgeScrollAt(GetViewport().GetMousePosition(),delta);

    private void EdgeScrollAt(Vector2 pointer,float delta)
    {
        edgeScrollDirection=Vector2.Zero;
        if(!EdgeScrollActive(pointer))edgeScrollHeld=0;
        if(!running||sim.Finished||BattleSuspended||!GetWindow().HasFocus())return;
        if(pointer.X<0||pointer.X>=BattleRight||pointer.Y<0||pointer.Y>=BattleBottom)return;
        if(MinimapPanel.HasPoint(pointer))return;
        var direction=Vector2.Zero;
        if(pointer.X<EdgeScrollMargin)direction.X=1;
        else if(pointer.X>BattleRight-EdgeScrollMargin)direction.X=-1;
        if(pointer.Y<0+EdgeScrollMargin)direction.Y=1;
        else if(pointer.Y>BattleBottom-EdgeScrollMargin)direction.Y=-1;
        edgeScrollDirection=direction;
        if(direction==Vector2.Zero)return;
        edgeScrollHeld+=delta;
        camera.Offset+=direction.Normalized()*(EdgeScrollPixelsPerSecond*scrollSpeed*ScrollRamp(edgeScrollHeld)*delta);
        ClampBattleCamera();
    }

    private bool EdgeScrollActive(Vector2 pointer)=>pointer.X<EdgeScrollMargin||pointer.X>BattleRight-EdgeScrollMargin||
        pointer.Y<EdgeScrollMargin||pointer.Y>BattleBottom-EdgeScrollMargin;

    // E: every unit of the selected kinds on screen; pressed again with the same kinds, across the whole map.
    private ulong lastTypeSelectAt;
    private void SelectSameType()
    {
        if(!running||sim.Finished||BattleSuspended)return;
        var kinds=sim.Units.Where(u=>u.Alive&&u.Team==LocalOwner&&!u.Building&&selected.Contains(u.Id)).Select(u=>u.Kind).ToHashSet();
        if(kinds.Count==0){lastEvent=Loc.T("Select a unit first, then E selects its type.");return;}
        ulong now=Time.GetTicksMsec();
        var onScreen=sim.Units.Where(u=>u.Team==LocalOwner&&u.Alive&&!u.Building&&kinds.Contains(u.Kind)&&OnBattleScreen(UnitScreen(u))).Select(u=>u.Id).ToHashSet();
        // A second press expands to the map when the first already selected everything that was visible.
        bool mapWide=now-lastTypeSelectAt<=1500&&onScreen.IsSubsetOf(selected);
        lastTypeSelectAt=now;
        selection.ClearTargets();
        foreach(var candidate in sim.Units.Where(u=>u.Team==LocalOwner&&u.Alive&&!u.Building&&kinds.Contains(u.Kind)))
            if(mapWide||onScreen.Contains(candidate.Id))selected.Add(candidate.Id);
        PlayUnitAcknowledgement("select");
        ShowSelectionFeedback(Loc.F(mapWide?"Same type across the map: {0}":"Same type selected: {0}",selected.Count));
    }

    private bool OnBattleScreen(Vector2 point)=>point.X>=0&&point.X<BattleRight&&point.Y>=0&&point.Y<BattleBottom;

    private void SelectAllOfKind(Unit unit)
    {
        selection.ClearTargets();
        foreach(var candidate in sim.Units.Where(u=>u.Team==LocalOwner&&u.Alive&&u.Kind==unit.Kind&&!u.Building))
        {
            var point=UnitScreen(candidate);
            if(point.X<0||point.X>=BattleRight||point.Y<0||point.Y>=BattleBottom)continue;
            selected.Add(candidate.Id);
        }
        PlayUnitAcknowledgement("select");
        ShowSelectionFeedback(Loc.F("Same type selected: {0}",selected.Count));
    }

    private void RightButtonPressed(Vector2 position)
    {
        rightClickReady=false;
        if(position.X>=BattleRight||position.Y<0||position.Y>=BattleBottom)return;
        swallowRightRelease=false;rightButtonHeld=true;rightButtonDragged=false;rightButtonPressAt=position;
    }

    private bool RightButtonReleased(Vector2 releasePosition)
    {
        if(!rightButtonHeld&&!rightButtonDragged)return false;
        bool dragged=rightButtonDragged;
        rightClickReady=rightButtonHeld&&!dragged&&releasePosition.X>=0&&releasePosition.X<BattleRight&&
            releasePosition.Y>=0&&releasePosition.Y<BattleBottom;
        rightButtonHeld=false;
        rightButtonDragged=false;panningBattle=false;
        return dragged;
    }

    private void CancelRightButtonGesture()
    {rightButtonHeld=false;rightButtonDragged=false;rightClickReady=false;}

    private bool RightButtonMotion(InputEventMouseMotion motion)
    {
        if(!rightButtonHeld)return false;
        if(!rightButtonDragged&&motion.Position.DistanceTo(rightButtonPressAt)>RightDragThreshold)
        {rightButtonDragged=true;panningBattle=true;dragging=false;}
        if(!rightButtonDragged)return false;
        // Joystick mode scrolls every frame from the pull distance (ContinuousCameraScroll); grab mode moves
        // the map with the pointer.
        if(!rightDragJoystick){camera.Offset+=motion.Relative;ClampBattleCamera();}
        return true;
    }
}
