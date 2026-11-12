// BattleCamera.cs — 处理镜头移动、缩放、旋转与边界限制。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：ResetBattleCamera、ZoomBattle、ZoomBattleBy、_Input。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：处理镜头移动、缩放、旋转与边界限制；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly BattleCameraTransform camera=new();
    private float DefaultBattleZoom=>BattleCameraTransform.OpeningZoom(sim.ExpandedMap,BattleRight,ViewCellsAcross);
    private bool minimapDragging,minimapRightHeld,swallowRightRelease;
    private bool drawingBattle,panningBattle;
    private Vector2 minimapOrigin=>new(ScreenSize.X-274,142);
    private Vector2 minimapCell=>new(256f/sim.Width,116f/sim.Height);
    private Vector2 battleCenter=>new(BattleRight*.5f,BattleBottom*.5f);
    private Rect2 MinimapBounds=>new(minimapOrigin,new Vector2(sim.Width,sim.Height)*minimapCell);
    private Rect2 MinimapPanel=>new(minimapOrigin-new Vector2(6,20),new(268,160));
    private Vector2 CameraPoint(Vector2 point)=>camera.Transform(point);
    private Vector2 CameraInverse(Vector2 point)=>camera.Inverse(point);
    private void ResetBattleCamera()
    {
        camera.Zoom=DefaultBattleZoom;camera.Offset=Vector2.Zero;panningBattle=false;CancelRightButtonGesture();minimapDragging=minimapRightHeld=swallowRightRelease=false;
        // Focus the opening view on the player's own core on every map, so the first thing on screen
        // is the base the player has to defend rather than the middle of the theater.
        camera.Offset=battleCenter-Project(sim.Base(LocalOwner).Position+new Vector2(3,0));
    }
    private void ClampBattleCamera()=>camera.Clamp(sim.ExpandedMap,sim.Width,sim.Height,battleCenter,origin);
    private void ZoomBattle(Vector2 point,bool closer)
    {
        ZoomBattleBy(point,closer?1.3f:1/1.3f);
    }
    private void ZoomBattleBy(Vector2 point,float factor)
    {
        if(!float.IsFinite(factor)||factor<=0)return;
        camera.ZoomAt(point,factor);
        ClampBattleCamera();
    }

    public override void _Input(InputEvent input)
    {
#if DIAGNOSTICS
        TraceOfficeControlsInput(input);
#endif
        if(CaptureKeyBinding(input)){GetViewport().SetInputAsHandled();return;}
        if(input is InputEventMouseButton {ButtonIndex:MouseButton.Right,Pressed:true})rightClickReady=false;
        // A drag can end over GUI or outside the window, where _UnhandledInput never sees
        // the release. Do not leave a selection rectangle attached to the next pointer move.
        if(dragging)
        {
            if(input is InputEventMouseButton {ButtonIndex:MouseButton.Left,Pressed:false} leftRelease&&
                (leftRelease.Position.X<0||leftRelease.Position.X>=BattleRight||leftRelease.Position.Y<0||leftRelease.Position.Y>=BattleBottom||
                 MinimapPanel.HasPoint(leftRelease.Position)||TopHudContains(leftRelease.Position)))dragging=false;
            else if(input is InputEventMouseMotion leftState&&(leftState.ButtonMask&MouseButtonMask.Left)==0)dragging=false;
        }
        // Cancelling placement owns the whole click, including a GUI-consumed release.
        if(ConsumeCancelledRightRelease(input)){GetViewport().SetInputAsHandled();return;}
        // GUI controls may consume releases before _UnhandledInput sees them.
        if(input is InputEventMouseButton mapRelease&&!mapRelease.Pressed)
        {
            if(mapRelease.ButtonIndex==MouseButton.Left)minimapDragging=false;
            if(mapRelease.ButtonIndex==MouseButton.Right&&minimapRightHeld&&!MinimapBounds.HasPoint(mapRelease.Position))
            {minimapRightHeld=false;GetViewport().SetInputAsHandled();return;}
        }
        if(input is InputEventMouseButton released&&!released.Pressed)
        {
            if(released.ButtonIndex==MouseButton.Right&&RightButtonReleased(released.Position))
            {GetViewport().SetInputAsHandled();return;}
            if(released.ButtonIndex==MouseButton.Middle)panningBattle=false;
        }
        // The radar is drawn over the sidebar, whose GUI background would otherwise consume input.
        bool pointerAllowed=running&&!sim.Finished&&!battleOptions.GetPopup().Visible&&!audioSettings.Visible&&
            !fieldManual.Visible&&!quitDialog.Visible&&providerDialog?.Visible!=true&&!participantLobby.Visible&&replayUi.Session==null;
        if(pointerAllowed&&((input is InputEventMouseButton mb&&MinimapPanel.HasPoint(mb.Position))||
            (input is InputEventMouseMotion motion&&(minimapDragging||minimapRightHeld||rightButtonHeld))))
        {if(CameraInput(input)){GetViewport().SetInputAsHandled();return;}}
        if(!battleOptions.GetPopup().Visible&&running&&!sim.Finished&&!audioSettings.Visible&&!fieldManual.Visible&&!quitDialog.Visible&&input is InputEventKey&&CameraInput(input))
            GetViewport().SetInputAsHandled();
    }
    private bool CanCommandMinimap=>running&&!sim.Finished&&!BattleSuspended&&!IsParticipantSpectator&&
        replayUi.Session==null&&placing==null&&!targetingSupport&&!targetingStorm&&!targetingWarhead&&!targetingChrono&&!targetingField;
    private Vector2 MinimapWorld(Vector2 point)
    {
        var target=(point-minimapOrigin)/minimapCell;
        return new(Mathf.Clamp(target.X,0,sim.Width-1),Mathf.Clamp(target.Y,0,sim.Height-1));
    }
    private void FocusMinimap(Vector2 point)
    {
        camera.Offset+=battleCenter-Project(MinimapWorld(point));ClampBattleCamera();
    }
    private bool ConsumeCancelledRightRelease(InputEvent input)
    {
        if(input is not InputEventMouseButton {ButtonIndex:MouseButton.Right,Pressed:false}||!swallowRightRelease)return false;
        swallowRightRelease=false;rightButtonHeld=false;rightButtonDragged=false;return true;
    }
    private bool CameraInput(InputEvent input)
    {
        if(ConsumeCancelledRightRelease(input))return true;
        // Recover even when a release happened outside the window or over a popup.
        if(input is InputEventMouseMotion state)
        {
            if((state.ButtonMask&MouseButtonMask.Left)==0)minimapDragging=false;
            if((state.ButtonMask&MouseButtonMask.Right)==0){CancelRightButtonGesture();minimapRightHeld=false;}
            if(minimapDragging)
            {
                if(MinimapBounds.HasPoint(state.Position))FocusMinimap(state.Position);
                return true;
            }
            if((state.ButtonMask&(MouseButtonMask.Right|MouseButtonMask.Middle))==0)panningBattle=false;
        }
        if(input is InputEventGesture gesture)
        {
            var point=gesture.Position;
            if(point.X<0||point.X>=BattleRight||point.Y<0||point.Y>=BattleBottom||MinimapPanel.HasPoint(point))return false;
            if(gesture is InputEventMagnifyGesture magnify){ZoomBattleBy(point,magnify.Factor);return true;}
            if(gesture is InputEventPanGesture pan)
            {
                if(!float.IsFinite(pan.Delta.X)||!float.IsFinite(pan.Delta.Y))return true;
                dragging=false;panningBattle=false;camera.Offset-=pan.Delta*35;ClampBattleCamera();return true;
            }
        }
        if(input is InputEventKey cameraKey&&cameraKey.Pressed&&!cameraKey.CtrlPressed&&!cameraKey.MetaPressed&&!cameraKey.AltPressed)
        {
            if(cameraKey.Keycode is Key.Equal or Key.Plus or Key.Minus)
            {ZoomBattle(battleCenter,cameraKey.Keycode!=Key.Minus);return true;}
            var movement=cameraKey.Keycode switch
            {Key.Left=>new Vector2(35,0),Key.Right=>new Vector2(-35,0),Key.Up=>new Vector2(0,35),Key.Down=>new Vector2(0,-35),_=>Vector2.Zero};
            // A press nudges the view at once; holding is continuous and smooth (ContinuousCameraScroll).
            if(movement!=Vector2.Zero){if(!cameraKey.Echo){camera.Offset+=movement*scrollSpeed;ClampBattleCamera();}return true;}
        }
        if(input is InputEventKey key&&key.Pressed&&!key.Echo&&key.Keycode==Key.Home)
        {ResetBattleCamera();return true;}
        if(input is InputEventMouseButton button)
        {
            if(button.ButtonIndex==MouseButton.Middle&&!button.Pressed){panningBattle=false;return true;}
            if(button.ButtonIndex==MouseButton.Right&&!button.Pressed&&minimapRightHeld&&!MinimapBounds.HasPoint(button.Position))
            {minimapRightHeld=false;return true;}
            if(MinimapPanel.HasPoint(button.Position))
            {
                dragging=false;panningBattle=false;
                if(!MinimapAvailable)
                {
                    if(button.Pressed&&button.ButtonIndex is MouseButton.Left or MouseButton.Right)
                        lastEvent=Loc.T("The battlefield map needs a powered radar station.");
                    minimapDragging=minimapRightHeld=false;return true;
                }
                bool inside=MinimapBounds.HasPoint(button.Position);
                if(button.ButtonIndex==MouseButton.Left)
                {
                    minimapDragging=button.Pressed&&inside&&groundTarget==GroundTarget.None;
                    if(button.Pressed&&inside)
                    {
                        if(groundTarget!=GroundTarget.None&&CanCommandMinimap)IssueBattleOrder(MinimapWorld(button.Position),button,true);
                        else FocusMinimap(button.Position);
                    }
                }
                if(button.ButtonIndex==MouseButton.Right)
                {
                    if(button.Pressed)minimapRightHeld=inside;
                    else
                    {
                        bool issue=minimapRightHeld&&inside;minimapRightHeld=false;
                        if(issue&&CanCommandMinimap)
                        {
                            var target=MinimapWorld(button.Position);
                            if(!sim.Units.Any(u=>u.Alive&&u.Team==LocalOwner&&!u.Building&&selected.Contains(u.Id))&&
                               SelectedBuilding() is {} producer&&IsProductionBuilding(producer)&&producer.Ready)
                                battle.Commands.Execute(new RallyCommand(LocalOwner,producer.Id,target),out lastEvent);
                            else IssueBattleOrder(target,button,true);
                        }
                    }
                }
                return true;
            }
            if(button.Position.X>=BattleRight||button.Position.Y<0||button.Position.Y>=BattleBottom)return false;
            // Red Alert 2 scrolling: the right button orders on a click and scrolls on a drag. The
            // press is recorded here and the order is issued on release only if the pointer never
            // crossed the drag threshold.
            if(button.ButtonIndex==MouseButton.Right)
            {
                if(button.Pressed){RightButtonPressed(button.Position);return false;}
                return RightButtonReleased(button.Position);
            }
            if(button.ButtonIndex==MouseButton.Middle){panningBattle=button.Pressed;return true;}
            if(button.Pressed&&button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                ZoomBattle(button.Position,button.ButtonIndex==MouseButton.WheelUp);
                return true;
            }
        }
        if(input is InputEventMouseMotion rightMotion&&rightButtonHeld&&RightButtonMotion(rightMotion))
        {mouse=rightMotion.Position;return true;}
        if(input is InputEventMouseMotion motion&&panningBattle)
        {camera.Offset+=motion.Relative;ClampBattleCamera();mouse=motion.Position;return true;}
        return false;
    }
}
