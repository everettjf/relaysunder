// ControlSettings.cs — 保存与应用镜头滚动速度、摇杆式右键拖动、上下文光标和平滑显示等操控偏好。
// 学习顺序：Scripts/Presentation/Audio/AudioFeedback.cs（设置面板）→ Scripts/Presentation/Input/Ra2Controls.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；设置在 SetupAudio 读取、保存设置时写入 user://settings.cfg 的 controls 节。
// 阅读入口：LoadControlSettings、SaveControlSettings、BuildControlSettings、ContinuousCameraScroll。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;

// Control preferences are presentation-only: none of them changes an order, a rule or a replay. Command-line
// runs (audits, captures) ignore the saved file so their input expectations do not depend on the player's
// choices, the same way the language preference is handled.
public partial class Main
{
    private float scrollSpeed=1;
    // Opening and Home zoom: cells across the battlefield. 50 is the far view the maps were laid out for;
    // players start at the normal view, where units read closer to the classic scale.
    private int viewDistance=2;
    private static readonly int[] ViewDistanceCells={32,42,50};
    private float ViewCellsAcross=>ViewDistanceCells[Math.Clamp(viewDistance,0,2)];
    private bool rightDragJoystick;
    // Revision 24 matches only; older rules and the computer keep on-site construction.
    private bool buildReadyThenPlace;
    private float keyScrollHeld,edgeScrollHeld;
    private const float JoystickPixelsPerSecondPerPixel=9f,JoystickMaxPixelsPerSecond=3200f;

    private void LoadControlSettings(ConfigFile config,bool commandLineRun)
    {
        if(commandLineRun)return;
        var speed=config.GetValue("controls","scroll_speed",1f);
        if(speed.VariantType is Variant.Type.Float or Variant.Type.Int&&double.IsFinite(speed.AsDouble()))
            scrollSpeed=Math.Clamp((float)speed,.4f,2.5f);
        // Red Alert 2 scrolls with the right button like a joystick; that is the default outside audits.
        rightDragJoystick=ReadBool(config,"controls","right_drag_joystick",true);
        var view=config.GetValue("controls","view_distance",1);
        viewDistance=view.VariantType==Variant.Type.Int?Math.Clamp((int)view,0,2):1;
        contextCursorsEnabled=ReadBool(config,"controls","context_cursors",true);
        unitPoses.Enabled=unitPoses.Enabled&&ReadBool(config,"controls","motion_smoothing",true);
        leftClickOrders=ReadBool(config,"controls","left_click_orders",false);
        buildReadyThenPlace=ReadBool(config,"controls","build_then_place",true);
        LoadKeyBindings(config,commandLineRun);
    }

    private static bool ReadBool(ConfigFile config,string section,string key,bool fallback)
    {
        var value=config.GetValue(section,key,fallback);
        return value.VariantType==Variant.Type.Bool?(bool)value:fallback;
    }

    private void SaveControlSettings(ConfigFile config)
    {
        config.SetValue("controls","scroll_speed",scrollSpeed);
        config.SetValue("controls","view_distance",viewDistance);
        config.SetValue("controls","right_drag_joystick",rightDragJoystick);
        config.SetValue("controls","context_cursors",contextCursorsEnabled);
        config.SetValue("controls","motion_smoothing",unitPoses.Enabled);
        config.SetValue("controls","left_click_orders",leftClickOrders);
        config.SetValue("controls","build_then_place",buildReadyThenPlace);
        SaveKeyBindings(config);
    }

    /// <summary>Adds the Controls column to the settings panel; x and width describe the column.</summary>
    private void BuildControlSettings(Control box,float x,float width)
    {
        LabelAt(box,"CONTROLS",new(x,74),new(width,24),13);
        LabelAt(box,"Scroll speed",new(x,100),new(width,20),12);
        var speed=new HSlider{Name="ScrollSpeed",Position=new(x,126),Size=new(width,24),MinValue=.4,MaxValue=2.5,Step=.1,Value=scrollSpeed};
        speed.TooltipText=Loc.T("Edge, arrow-key and right-button scrolling speed.");
        speed.ValueChanged+=v=>scrollSpeed=(float)v;box.AddChild(speed);
        CheckSetting(box,"Joystick right-drag scrolling",new(x,162),width,rightDragJoystick,v=>rightDragJoystick=v,
            "Red Alert 2 style: hold the right button and move away from the press point; the further you pull, the faster the view scrolls. Untick to drag the map directly.");
        CheckSetting(box,"Context cursors",new(x,200),width,contextCursorsEnabled,v=>{contextCursorsEnabled=v;},
            "The pointer shows what a click will do: move, attack, enter, capture, harvest, rally, sell or repair, and a no-go sign for blocked ground.");
        CheckSetting(box,"Smooth unit motion",new(x,238),width,unitPoses.Enabled,v=>unitPoses.Enabled=v,
            "Draw units between simulation steps and turn them smoothly. Visual only; rules, saves and replays are unchanged.");
        CheckSetting(box,"Left-click orders",new(x,276),width,leftClickOrders,v=>leftClickOrders=v,
            "Classic Red Alert 2 scheme: with units selected, left-click the ground or an enemy to order; right-click deselects. Right-drag still scrolls.");
        LabelAt(box,"View distance",new(x,352),new(120,24),12);
        var view=new OptionButton{Name="ViewDistance",Position=new(x+125,350),Size=new(width-125,28),FocusMode=Control.FocusModeEnum.None};
        foreach(var option in new[]{"Near","Normal","Far"})view.AddItem(Loc.T(option));
        view.Selected=Math.Clamp(viewDistance,0,2);view.TooltipText=Loc.T("How much of the battlefield the opening view and Home show. Near and Normal draw units larger; Far shows the most ground.");
        view.ItemSelected+=index=>viewDistance=(int)index;box.AddChild(view);
        BuildGraphicsQualitySetting(box,x,388,width);
        CheckSetting(box,"Build, then place",new(x,314),width,buildReadyThenPlace,v=>buildReadyThenPlace=v,
            "Structures are built in the sidebar and wait as READY until you click the card again and place them. Untick to choose the site first and build on it. Custom battles only; older saves keep on-site construction.");
    }

    private void CheckSetting(Control box,string text,Vector2 position,float width,bool value,Action<bool> changed,string tooltip)
    {
        var toggle=new CheckButton{Position=position,Size=new(width,30),ButtonPressed=value,FocusMode=Control.FocusModeEnum.None};
        box.AddChild(toggle);Loc.Bind(toggle,text);toggle.TooltipText=Loc.T(tooltip);
        toggle.Toggled+=v=>changed(v);
    }

    /// <summary>
    /// Per-frame scrolling that is not driven by one input event: arrow keys held down and the joystick-style
    /// right drag. Runs after the simulation step so the camera and drawn units move in the same frame.
    /// </summary>
    private void ContinuousCameraScroll(float delta)
    {
        if(!running||sim.Finished||BattleSuspended||replayUi.Session!=null||!GetWindow().HasFocus()){keyScrollHeld=0;return;}
        if(rightButtonDragged&&rightDragJoystick)
        {
            var pull=GetViewport().GetMousePosition()-rightButtonPressAt;
            float speed=Math.Min(pull.Length()*JoystickPixelsPerSecondPerPixel,JoystickMaxPixelsPerSecond)*scrollSpeed;
            if(pull.LengthSquared()>1){camera.Offset-=pull.Normalized()*speed*delta;ClampBattleCamera();}
        }
        if(mapEditor?.Visible==true||superCommandDialog?.Visible==true)return;
        var direction=Vector2.Zero;
        if(Input.IsKeyPressed(Key.Left))direction.X+=1;
        if(Input.IsKeyPressed(Key.Right))direction.X-=1;
        if(Input.IsKeyPressed(Key.Up))direction.Y+=1;
        if(Input.IsKeyPressed(Key.Down))direction.Y-=1;
        if(direction==Vector2.Zero||Input.IsKeyPressed(Key.Ctrl)||Input.IsKeyPressed(Key.Meta)||Input.IsKeyPressed(Key.Alt)){keyScrollHeld=0;return;}
        // The first press already nudged the view in CameraInput; holding keeps it moving and ramps up.
        keyScrollHeld+=delta;
        if(keyScrollHeld<.12f)return;
        camera.Offset+=direction.Normalized()*EdgeScrollPixelsPerSecond*scrollSpeed*ScrollRamp(keyScrollHeld)*delta;
        ClampBattleCamera();
    }

    // Scrolling starts a little slower and reaches full speed in a third of a second, so a short touch
    // positions precisely and a long hold covers the map.
    private static float ScrollRamp(float held)=>Mathf.Lerp(.55f,1f,Mathf.Clamp(held/.35f,0,1));
}
