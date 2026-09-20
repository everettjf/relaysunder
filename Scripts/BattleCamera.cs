using Godot;
namespace SignalFront;
public partial class Main
{
    private float battleZoom=1;
    // Opening view: show roughly fifty tiles across the battlefield so buildings stay legible on every
    // map size, instead of one fixed factor that made a 96 x 72 theater look like a plan. ResetBattleCamera
    // centres it on the player's own core, and the wheel or + / - zooms out for the wider picture.
    private const float OpeningTilesAcross=50f;
    private float DefaultBattleZoom
    {
        get
        {
            if(!sim.ExpandedMap)return 1;
            float viewport=Mathf.Max(320,BattleRight);
            return Mathf.Clamp(viewport/(scale.X*OpeningTilesAcross),.6f,1.4f);
        }
    }
    private Vector2 battleOffset;
    private bool drawingBattle,panningBattle;
    private static readonly Vector2 minimapOrigin=new(28,120);
    private Vector2 minimapCell=>new(144f/sim.Width,100f/sim.Height);
    private Vector2 battleCenter=>new(BattleRight*.5f,BattleBottom*.5f);
    private Rect2 MinimapBounds=>new(minimapOrigin,new Vector2(sim.Width,sim.Height)*minimapCell);
    private static Rect2 MinimapPanel=>new(minimapOrigin-new Vector2(6,20),new(156,140));
    private Vector2 CameraPoint(Vector2 point)=>point*battleZoom+battleOffset;
    private Vector2 CameraInverse(Vector2 point)=>(point-battleOffset)/battleZoom;
    private void ResetBattleCamera()
    {
        battleZoom=DefaultBattleZoom;battleOffset=Vector2.Zero;panningBattle=false;
        // Focus the opening view on the player's own core on every map, so the first thing on screen
        // is the base the player has to defend rather than the middle of the theater.
        battleOffset=battleCenter-Project(sim.Base(0).Position+new Vector2(3,0));
    }
    private void ClampBattleCamera()
    {
        if(!sim.ExpandedMap)return;
        var center=Unproject(battleCenter);
        // Keep the center a sub-pixel distance inside the edge; inverse projection can
        // otherwise round a clamped zero to a tiny negative value on large maps.
        var bounded=new Vector2(Mathf.Clamp(center.X,.001f,sim.Width-1.001f),Mathf.Clamp(center.Y,.001f,sim.Height-1.001f));
        var unscaled=origin+new Vector2((bounded.X-bounded.Y)*scale.X,(bounded.X+bounded.Y)*scale.Y);
        battleOffset=battleCenter-unscaled*battleZoom;
    }
    private void ZoomBattle(Vector2 point,bool closer)
    {
        ZoomBattleBy(point,closer?1.3f:1/1.3f);
    }
    private void ZoomBattleBy(Vector2 point,float factor)
    {
        if(!float.IsFinite(factor)||factor<=0)return;
        var anchor=CameraInverse(point);
        battleZoom=Mathf.Clamp(battleZoom*factor,.2f,2.5f);
        battleOffset=point-anchor*battleZoom;ClampBattleCamera();
    }
    public override void _Input(InputEvent input)
    {
        // GUI controls may consume releases before _UnhandledInput sees them.
        if(input is InputEventMouseButton released&&!released.Pressed)
        {
            if(released.ButtonIndex==MouseButton.Right&&RightButtonReleased())
            {GetViewport().SetInputAsHandled();return;}
            if(released.ButtonIndex==MouseButton.Middle)panningBattle=false;
        }
        if(!battleOptions.GetPopup().Visible&&running&&!sim.Finished&&!audioSettings.Visible&&!fieldManual.Visible&&!quitDialog.Visible&&input is InputEventKey&&CameraInput(input))
            GetViewport().SetInputAsHandled();
    }
    private bool CameraInput(InputEvent input)
    {
        // Recover even when a release happened outside the window or over a popup.
        if(input is InputEventMouseMotion state)
        {
            if((state.ButtonMask&MouseButtonMask.Right)==0)RightButtonReleased();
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
                dragging=false;panningBattle=false;battleOffset-=pan.Delta*35;ClampBattleCamera();return true;
            }
        }
        if(input is InputEventKey cameraKey&&cameraKey.Pressed&&!cameraKey.CtrlPressed&&!cameraKey.MetaPressed&&!cameraKey.AltPressed)
        {
            if(cameraKey.Keycode is Key.Equal or Key.Plus or Key.Minus)
            {ZoomBattle(battleCenter,cameraKey.Keycode!=Key.Minus);return true;}
            var movement=cameraKey.Keycode switch
            {Key.Left=>new Vector2(35,0),Key.Right=>new Vector2(-35,0),Key.Up=>new Vector2(0,35),Key.Down=>new Vector2(0,-35),_=>Vector2.Zero};
            if(movement!=Vector2.Zero){battleOffset+=movement;ClampBattleCamera();return true;}
        }
        if(input is InputEventKey key&&key.Pressed&&!key.Echo&&key.Keycode==Key.Home)
        {ResetBattleCamera();return true;}
        if(input is InputEventMouseButton button)
        {
            if(button.ButtonIndex==MouseButton.Middle&&!button.Pressed){panningBattle=false;return true;}
            if(MinimapPanel.HasPoint(button.Position))
            {
                dragging=false;panningBattle=false;
                if(button.Pressed&&button.ButtonIndex==MouseButton.Left&&MinimapBounds.HasPoint(button.Position))
                {
                    var target=(button.Position-minimapOrigin)/minimapCell;
                    battleOffset+=battleCenter-Project(target);ClampBattleCamera();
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
                return RightButtonReleased();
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
        {battleOffset+=motion.Relative;ClampBattleCamera();mouse=motion.Position;return true;}
        return false;
    }
}
