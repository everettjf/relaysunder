// WaterSheen.cs — 水面高光层：离屏小视口里的着色器生成可平铺的动态水纹，叠加绘制在现有水面网格之上。
// 学习顺序：Scripts/Presentation/Battle/World/NavalMovementView.cs（DrawWater、WaterDrawChunk）→ Assets/Shaders/water_sheen.gdshader → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；SetupWaterSheen 建立离屏视口与贴图，DrawWaterSheen 在 DrawWater 提交完底色网格后调用。
//           只改表现：仅“高”画质（或 --water-sheen）启用，标准画质与命令行审计默认关闭；不进入模拟、拾取、存档或回放。
// 阅读入口：SetupWaterSheen、WaterSheenActive、DrawWaterSheen。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md、docs/RENDER_PERFORMANCE.md。

using Godot;
using System;
namespace SignalFront;

// The water is one vertex-coloured mesh drawn inside Main._Draw, between the terrain and everything that stands on
// it. A canvas item has one material for all of its commands, so the water cannot carry a shader of its own without
// splitting the battlefield into separate nodes. Instead a shader runs in a 256 px off-screen viewport and its
// output, a tileable pattern of glint lines, is drawn over the same mesh as a repeating texture in world space. The
// draw order is untouched and the cost is one small viewport plus one extra triangle array per visible chunk.
public partial class Main
{
    private SubViewport? waterSheenViewport;
    private ShaderMaterial? waterSheenMaterial;
    private CanvasTexture? waterSheenTexture;
    private bool waterSheenForced;
    private readonly Color[] waterSheenColor=new Color[1];
    // World cells covered by one repeat of the pattern.
    private const float WaterSheenCells=12f;

    private void SetupWaterSheen()
    {
        waterSheenForced=Array.IndexOf(OS.GetCmdlineUserArgs(),"--water-sheen")>=0;
        var shader=GD.Load<Shader>("res://Assets/Shaders/water_sheen.gdshader");
        if(shader==null)return;
        waterSheenMaterial=new ShaderMaterial{Shader=shader};
        waterSheenViewport=new SubViewport{Name="WaterSheen",Size=new Vector2I(256,256),TransparentBg=true,Disable3D=true,
            RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled};
        waterSheenViewport.AddChild(new ColorRect{Size=new Vector2(256,256),Material=waterSheenMaterial});
        AddChild(waterSheenViewport);
        // The repeat is a property of this texture alone, so no other draw of the battlefield starts to wrap.
        waterSheenTexture=new CanvasTexture{DiffuseTexture=waterSheenViewport.GetTexture(),
            TextureRepeat=CanvasItem.TextureRepeatEnum.Enabled,TextureFilter=CanvasItem.TextureFilterEnum.Linear};
    }

    // The canvas texture must let go of the viewport's texture before the viewport is freed with the scene.
    private void DisposeWaterSheen()
    {
        if(waterSheenTexture!=null){waterSheenTexture.DiffuseTexture=null;waterSheenTexture.Dispose();waterSheenTexture=null;}
        waterSheenMaterial?.Dispose();waterSheenMaterial=null;
    }

    /// <summary>High quality (or --water-sheen) on a map with water; never with the legacy environment comparison.</summary>
    private bool WaterSheenActive=>waterSheenTexture!=null&&running&&sim.Water.Count>0&&!legacyEnvironment&&
        (waterSheenForced||graphicsQuality==GraphicsQualityLevel.High&&Array.IndexOf(OS.GetCmdlineUserArgs(),"--no-water-sheen")<0);

    /// <summary>Called from DrawWater after the base mesh: overlays the glint pattern on every visible chunk.
    /// The viewport only renders while the layer is in use.</summary>
    private void DrawWaterSheen(float waterTime)
    {
        bool active=WaterSheenActive;
        if(waterSheenViewport!=null)
        {
            var mode=active?SubViewport.UpdateMode.Always:SubViewport.UpdateMode.Disabled;
            if(waterSheenViewport.RenderTargetUpdateMode!=mode)waterSheenViewport.RenderTargetUpdateMode=mode;
        }
        if(!active)return;
        waterSheenMaterial!.SetShaderParameter("time",waterTime);
        // Glints are sunlight: weaker in rain and at night, when the surface is dull.
        float strength=NightEnvironmentActive?.07f:RainWeatherActive?.08f:.16f;
        waterSheenColor[0]=new Color(1,1,1,strength);
        var texture=waterSheenTexture!.GetRid();
        foreach(var chunk in waterChunks)
        {
            if(!chunk.Visible)continue;
            if(chunk.Uvs==null)
            {
                chunk.Uvs=new Vector2[chunk.SourceVertices.Length];
                for(int i=0;i<chunk.Uvs.Length;i++)chunk.Uvs[i]=waterWorld[chunk.SourceVertices[i]]/WaterSheenCells;
            }
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),chunk.Indices,chunk.Vertices,waterSheenColor,chunk.Uvs,null,null,texture);
        }
    }
}
