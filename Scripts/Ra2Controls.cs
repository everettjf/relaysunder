using Godot;
using System;
using System.Linq;
namespace SignalFront;
// Red Alert 2 style controls: right-button drag scrolling, edge scrolling, stop/guard/deploy/scatter,
// jump to the last event, and same-kind double-click selection. Every helper here reuses the
// existing order and camera APIs; none of them changes simulation rules.
public partial class Main
{
    private const float RightDragThreshold=4f;
    private const float EdgeScrollMargin=16f;
    private const float EdgeScrollPixelsPerSecond=1100f;
    private const ulong DoubleClickWindowMilliseconds=400;

    private bool rightButtonHeld,rightButtonDragged;
    private Vector2 rightButtonPressAt;
    private ulong lastLeftClickAt;
    private int lastLeftClickUnit=-1;
    private Simulation? lastEventWorld;
    private float lastTrackedDestructionAt=-1;
    private Vector2? lastEventPosition;

    private Unit[] SelectedTroops()=>sim.Units.Where(u=>u.Alive&&!u.Building&&selected.Contains(u.Id)).ToArray();

    // S: cancel the current mission and hold exactly where the unit stands.
    private void StopOrder()
    {
        if(!running||sim.Finished||BattleSuspended)return;
        attackMove=false;if(tutorial!=null)tutorialReleased=true;
        int count=0;
        foreach(var unit in SelectedTroops())
        {
            sim.Order(unit,"hold",-1,unit.Position,"Stopped",true);
            unit.LockUntil=float.PositiveInfinity;count++;
        }
        lastEvent=count==0?Loc.T("Nothing selected to stop."):Loc.F("Stopped {0} units. Q returns AI control.",count);
    }

    // G: hold position but leave local reactions active, so the unit may still retreat when threatened.
    private void GuardOrder()
    {
        if(!running||sim.Finished||BattleSuspended)return;
        attackMove=false;if(tutorial!=null)tutorialReleased=true;
        int count=0;
        foreach(var unit in SelectedTroops())
        {
            sim.Order(unit,"hold",-1,unit.Position,"Guarding position",true);
            unit.LockUntil=0;count++;
        }
        lastEvent=count==0?Loc.T("Nothing selected to guard."):Loc.F("Guarding with {0} units. Local reactions stay active.",count);
    }

    // D: only units that actually deploy respond, matching the original's unit-specific deploy key.
    private void DeployOrder()
    {
        if(!running||sim.Finished||BattleSuspended)return;
        attackMove=false;if(tutorial!=null)tutorialReleased=true;
        int count=0;
        foreach(var unit in SelectedTroops())
        {
            if(unit.Kind is not (Kind.Artillery or Kind.Atlas))continue;
            sim.Order(unit,"hold",-1,unit.Position,"Deploying",true);
            unit.LockUntil=float.PositiveInfinity;count++;
        }
        lastEvent=count==0?Loc.T("Deploy applies to siege crawlers and Atlas carriers."):Loc.F("Deploying {0} units.",count);
    }

    // X: short evasive move away from visible threats and incoming shells.
    private void ScatterOrder()
    {
        if(!running||sim.Finished||BattleSuspended)return;
        attackMove=false;if(tutorial!=null)tutorialReleased=true;
        int count=0;
        foreach(var unit in SelectedTroops())if(sim.ScatterOrder(unit))count++;
        lastEvent=count==0?Loc.T("Nothing selected to scatter."):Loc.F("Scattered {0} units.",count);
    }

    // Space: look at the place of the most recent event, exactly like the original.
    private void JumpToLastEvent()
    {
        if(!running||sim.Finished)return;
        var point=lastEventPosition??sim.Base(0).Position;
        battleOffset+=battleCenter-Project(point);
        ClampBattleCamera();
    }

    private void TrackLastEvent()
    {
        if(!running)return;
        if(lastEventWorld!=sim){lastEventWorld=sim;lastTrackedDestructionAt=-1;lastEventPosition=null;}
        if(coreDamageAlert.Visible(sim)){lastEventPosition=sim.Base(0).Position;return;}
        foreach(var effect in sim.Destructions)
        {
            if(effect.At<=lastTrackedDestructionAt)continue;
            if((effect.SeenBy&1)==0||!sim.IsVisible(0,effect.Position))continue;
            lastTrackedDestructionAt=effect.At;lastEventPosition=effect.Position;
        }
    }

    // Red Alert 2 scrolls while the pointer rests against the edge of the battlefield. It is limited
    // to the battlefield rectangle, to a focused window and to a battle that is actually running, so
    // it can never fight the pause overlay, a dialog or the sidebar.
    private void EdgeScroll(float delta)=>EdgeScrollAt(GetViewport().GetMousePosition(),delta);

    private void EdgeScrollAt(Vector2 pointer,float delta)
    {
        if(!running||sim.Finished||BattleSuspended||!GetWindow().HasFocus())return;
        if(pointer.X<0||pointer.X>=BattleRight||pointer.Y<88||pointer.Y>=BattleBottom)return;
        if(MinimapPanel.HasPoint(pointer))return;
        var direction=Vector2.Zero;
        if(pointer.X<EdgeScrollMargin)direction.X=1;
        else if(pointer.X>BattleRight-EdgeScrollMargin)direction.X=-1;
        if(pointer.Y<88+EdgeScrollMargin)direction.Y=1;
        else if(pointer.Y>BattleBottom-EdgeScrollMargin)direction.Y=-1;
        if(direction==Vector2.Zero)return;
        battleOffset+=direction*(EdgeScrollPixelsPerSecond*delta);
        ClampBattleCamera();
    }

    private void SelectAllOfKind(Unit unit)
    {
        selected.Clear();
        foreach(var candidate in sim.Units.Where(u=>u.Team==0&&u.Alive&&u.Kind==unit.Kind&&!u.Building))
        {
            var point=UnitScreen(candidate);
            if(point.X<0||point.X>=BattleRight||point.Y<88||point.Y>=BattleBottom)continue;
            selected.Add(candidate.Id);
        }
    }

    private void RightButtonPressed(Vector2 position)
    {
        if(position.X>=BattleRight||position.Y<80||position.Y>=BattleBottom)return;
        rightButtonHeld=true;rightButtonDragged=false;rightButtonPressAt=position;
    }

    private bool RightButtonReleased()
    {
        rightButtonHeld=false;
        if(!rightButtonDragged)return false;
        rightButtonDragged=false;panningBattle=false;
        return true;
    }

    private bool RightButtonMotion(InputEventMouseMotion motion)
    {
        if(!rightButtonHeld)return false;
        if(!rightButtonDragged&&motion.Position.DistanceTo(rightButtonPressAt)>RightDragThreshold)
        {rightButtonDragged=true;panningBattle=true;dragging=false;}
        if(!rightButtonDragged)return false;
        battleOffset+=motion.Relative;ClampBattleCamera();
        return true;
    }
}
