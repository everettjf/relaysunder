// BattleGrade.cs — 战场后处理层：按地图地貌与昼夜设置调色参数，并在"高"画质下开启泛光与暗角。
// 学习顺序：Scripts/Presentation/Rendering/GraphicsQuality.cs → Assets/Shaders/battle_grade.gdshader → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；SetupBattleGrade 在界面根节点之前加入一个覆盖战场区域的 ColorRect，
//           UpdateBattleGrade 在每次 _Draw 开头同步尺寸、可见性与参数。只改表现：不进入模拟、拾取、存档或回放；标准画质与命令行审计默认关闭。
// 阅读入口：SetupBattleGrade、UpdateBattleGrade、GradeFor。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md、docs/RENDER_PERFORMANCE.md。

using Godot;
using System;
namespace SignalFront;

// Everything on the battlefield is drawn by Main._Draw with flat colours and pre-rendered sprites, so the picture had
// no shared light: an explosion was as bright as the grass beside it and every biome had the same neutral cast. One
// screen-space pass after the battlefield and before the interface adds a glow to what is already bright (muzzle
// flashes, explosions, energy weapons, snow in sun), separates warm highlights from cool shadows per biome and pulls
// the corners down slightly. The interface is drawn afterwards and is not affected.
public partial class Main
{
    private ColorRect? battleGrade;
    private ShaderMaterial? battleGradeMaterial;
    private TerrainStyle? battleGradeStyle;
    private bool battleGradeNight,battleGradeRain;
    // --battle-grade forces the pass on in a command-line run (captures and performance comparisons).
    private bool battleGradeForced;

    private readonly record struct Grade(Color Highlight,Color Shadow,float Saturation,float Contrast,float Bloom,float Threshold,float Vignette);

    // Restrained on purpose: team colours and health bars must stay readable, so tints stay within a few percent.
    private static Grade GradeFor(TerrainStyle style,bool night,bool rain)
    {
        var grade=style switch
        {
            // Snow is already near white: only what is brighter than the ground itself may glow.
            TerrainStyle.Snow=>new Grade(new(1.01f,1.01f,1.03f),new(.92f,.96f,1.05f),1.03f,1.05f,.14f,.975f,.14f),
            TerrainStyle.Desert=>new Grade(new(1.06f,1.02f,.94f),new(.98f,.94f,.98f),1.06f,1.07f,.30f,.88f,.18f),
            TerrainStyle.Volcanic=>new Grade(new(1.07f,.99f,.93f),new(.94f,.90f,.96f),1.08f,1.10f,.44f,.80f,.22f),
            TerrainStyle.Oil=>new Grade(new(1.05f,1.01f,.95f),new(.93f,.94f,.98f),1.04f,1.08f,.36f,.84f,.20f),
            TerrainStyle.Ashen=>new Grade(new(1.03f,1.01f,.98f),new(.93f,.95f,1.02f),1.02f,1.08f,.36f,.84f,.20f),
            TerrainStyle.Coast=>new Grade(new(1.04f,1.03f,.98f),new(.92f,.97f,1.05f),1.06f,1.05f,.30f,.88f,.16f),
            TerrainStyle.Marsh=>new Grade(new(1.02f,1.04f,.97f),new(.93f,.97f,1.00f),1.05f,1.05f,.30f,.88f,.18f),
            TerrainStyle.Highland=>new Grade(new(1.05f,1.03f,.97f),new(.93f,.96f,1.04f),1.06f,1.06f,.30f,.88f,.16f),
            _=>new Grade(new(1.05f,1.03f,.96f),new(.93f,.96f,1.04f),1.06f,1.06f,.32f,.88f,.16f)
        };
        // Night already darkens the ground itself; lights should bloom more and the cast turns cold.
        if(night)grade=grade with{Highlight=new(1.0f,1.02f,1.08f),Shadow=new(.86f,.92f,1.08f),Saturation=grade.Saturation*.94f,Bloom=grade.Bloom+.22f,Threshold=grade.Threshold-.10f,Vignette=grade.Vignette+.08f};
        else if(rain)grade=grade with{Highlight=new(.98f,1.0f,1.03f),Shadow=new(.92f,.96f,1.03f),Saturation=grade.Saturation*.90f,Bloom=grade.Bloom*.8f};
        return grade;
    }

    private void SetupBattleGrade()
    {
        battleGradeForced=Array.IndexOf(OS.GetCmdlineUserArgs(),"--battle-grade")>=0;
        var shader=GD.Load<Shader>("res://Assets/Shaders/battle_grade.gdshader");
        if(shader==null)return;
        battleGradeMaterial=new ShaderMaterial{Shader=shader};
        battleGrade=new ColorRect{Name="BattleGrade",Material=battleGradeMaterial,MouseFilter=Control.MouseFilterEnum.Ignore,Visible=false};
        AddChild(battleGrade);
        // Directly above this node's own drawing and below every interface control.
        MoveChild(battleGrade,0);
    }

    /// <summary>Whether the pass runs: High quality (or --battle-grade) during a battle, never over the menu backdrop.</summary>
    private bool BattleGradeActive=>battleGrade!=null&&(running||replayUi.Session!=null)&&!menu.Visible&&
        (battleGradeForced||graphicsQuality==GraphicsQualityLevel.High&&Array.IndexOf(OS.GetCmdlineUserArgs(),"--no-battle-grade")<0);

    private void UpdateBattleGrade()
    {
        if(battleGrade==null||battleGradeMaterial==null)return;
        bool active=BattleGradeActive;
        if(battleGrade.Visible!=active)battleGrade.Visible=active;
        if(!active){battleGradeStyle=null;return;}
        var size=new Vector2(BattleRight,BattleBottom);
        if(battleGrade.Size!=size){battleGrade.Position=Vector2.Zero;battleGrade.Size=size;}
        var style=sim.Map.Style;bool night=NightEnvironmentActive,rain=rainEnvironment;
        if(battleGradeStyle==style&&battleGradeNight==night&&battleGradeRain==rain)return;
        battleGradeStyle=style;battleGradeNight=night;battleGradeRain=rain;
        var grade=GradeFor(style,night,rain);
        battleGradeMaterial.SetShaderParameter("highlight_tint",new Vector3(grade.Highlight.R,grade.Highlight.G,grade.Highlight.B));
        battleGradeMaterial.SetShaderParameter("shadow_tint",new Vector3(grade.Shadow.R,grade.Shadow.G,grade.Shadow.B));
        battleGradeMaterial.SetShaderParameter("saturation",grade.Saturation);
        battleGradeMaterial.SetShaderParameter("contrast",grade.Contrast);
        battleGradeMaterial.SetShaderParameter("bloom",grade.Bloom);
        battleGradeMaterial.SetShaderParameter("bloom_threshold",grade.Threshold);
        battleGradeMaterial.SetShaderParameter("vignette",grade.Vignette);
    }
}
