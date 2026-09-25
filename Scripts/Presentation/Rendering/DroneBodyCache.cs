// DroneBodyCache.cs — 烘焙、复用并释放无人机机体图像缓存。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：BakeDroneBodies、DrawCachedDrone、DrawDroneBody。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：烘焙、复用并释放无人机机体图像缓存；与同名 partial 类型共享状态。
public partial class Main
{
    private int droneCacheDraws;
    private readonly Texture2D?[] droneBodies=new Texture2D?[8];
    private Task? droneBodyBakeTask;
    private int DroneBodyCacheIndex(Unit unit)=>sim.Participants==null?unit.Team:2+sim.Participants.Players[unit.Team].ColorSlot;
    private void DisposeDroneBodies()
    {for(int i=0;i<droneBodies.Length;i++){droneBodies[i]?.Dispose();droneBodies[i]=null;}}
    private async Task BakeDroneBodies()
    {
        if(DisplayServer.GetName()=="headless"||OS.GetCmdlineUserArgs().Contains("--direct-drone-bodies"))return;
        for(int team=0;team<droneBodies.Length;team++)
        {
            if(!GodotObject.IsInstanceValid(this)||!IsInsideTree())return;
            var viewport=new SubViewport{Size=new(512,512),TransparentBg=true,Disable3D=true,
                RenderTargetUpdateMode=SubViewport.UpdateMode.Once};
            try
            {
                AddChild(viewport);
                viewport.AddChild(new DroneBodyDrawing{Position=new(256,256),Scale=new(8,8),BodyColor=team<2?(team==0?cyan:red):new Color(ParticipantColors[team-2])});
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(!GodotObject.IsInstanceValid(this)||!IsInsideTree())return;
                using var pixels=viewport.GetTexture().GetImage();
                if(pixels==null||pixels.IsEmpty()||!pixels.GetUsedRect().HasArea())continue;
                // Viewport color is premultiplied; ordinary sprite blending expects straight alpha.
                pixels.Convert(Image.Format.Rgba8);
                var rgba=pixels.GetData();
                for(int i=0;i<rgba.Length;i+=4)
                {
                    int alpha=rgba[i+3];if(alpha==0)continue;
                    for(int channel=0;channel<3;channel++)rgba[i+channel]=(byte)Math.Min(255,(rgba[i+channel]*255+alpha/2)/alpha);
                }
                pixels.SetData(512,512,false,Image.Format.Rgba8,rgba);pixels.FixAlphaEdges();
                pixels.GenerateMipmaps();droneBodies[team]=ImageTexture.CreateFromImage(pixels);
            }
            catch(Exception e){GD.Print("DRONE_CACHE_FALLBACK "+e.Message);}
            finally{if(GodotObject.IsInstanceValid(viewport))viewport.QueueFree();}
        }
        if(!GodotObject.IsInstanceValid(this)||!IsInsideTree())return;
        if(droneBodies.All(texture=>texture!=null))GD.Print("DRONE_BODY_CACHE_READY scale=8 pixels=512 mipmaps=true");
        QueueRedraw();
    }
    private bool DrawCachedDrone(Unit unit,Vector2 p)
    {
        // Keep direct geometry if a future display/zoom combination exceeds the baked resolution.
        float pixelsPerUnit=GetWindow().Size.X/ScreenSize.X*camera.Zoom;
        if(unit.Team<0||unit.Team>=sim.Teams.Length||pixelsPerUnit>8)return false;
        int index=DroneBodyCacheIndex(unit);
        if(index<0||index>=droneBodies.Length||droneBodies[index] is not {} texture)return false;
        droneCacheDraws++;DrawTextureRect(texture,new Rect2(p-new Vector2(32,32),new Vector2(64,64)),false);return true;
    }
    internal static void DrawDroneBody(CanvasItem canvas,Vector2 p,Color color)
    {
        var frame=new Color("8297a8");var dark=new Color("263441");
        canvas.DrawMultiline(new[]{p+new Vector2(-12,-5),p+new Vector2(12,5),p+new Vector2(-12,5),p+new Vector2(12,-5)},dark,4,true);
        canvas.DrawMultiline(new[]{p+new Vector2(-12,-6),p+new Vector2(12,4),p+new Vector2(-12,4),p+new Vector2(12,-6)},frame,1,true);
        foreach(var offset in RotorOffsets)
        {
            var rotor=p+offset;
            canvas.DrawCircle(rotor,5.2f,new Color("192630"));
            canvas.DrawArc(rotor,4.7f,0,Mathf.Tau,20,frame,1.1f,true);
            canvas.DrawArc(rotor,3.3f,0,Mathf.Tau,16,new Color(color,.6f),.7f,true);
            canvas.DrawLine(rotor-new Vector2(2.7f,0),rotor+new Vector2(2.7f,0),new Color("526979"),.8f,true);
            canvas.DrawLine(rotor-new Vector2(0,2.1f),rotor+new Vector2(0,2.1f),new Color("526979"),.8f,true);
            canvas.DrawCircle(rotor,1.1f,color.Lightened(.15f));
        }
        void Face(Color fill,params Vector2[] points)=>canvas.DrawColoredPolygon(points.Select(point=>p+point).ToArray(),fill);
        Face(dark,new(-8,-1),new(0,-6),new(8,-1),new(8,2),new(0,6),new(-8,2));
        Face(new Color("b0c0cb"),new(-7,-2),new(0,-6),new(0,3),new(-7,0));
        Face(new Color("657e91"),new(0,-6),new(7,-2),new(7,0),new(0,3));
        Face(new Color("172b3c"),new(0,-4),new(3,-2),new(0,0),new(-3,-2));
        canvas.DrawLine(p+new Vector2(-2.5f,-2),p+new Vector2(0,-3.5f),color.Lightened(.4f),.9f,true);
        canvas.DrawLine(p+new Vector2(-5,1),p+new Vector2(-1,3),color,1.4f,true);
        canvas.DrawLine(p+new Vector2(1,3),p+new Vector2(5,1),color,1.4f,true);
        canvas.DrawCircle(p+new Vector2(-3,3),.75f,new Color("e5f7ff"));
        canvas.DrawCircle(p+new Vector2(3,3),.75f,new Color("e5f7ff"));
    }
}
/// <summary>用于无人机机体缓存烘焙的绘制节点。</summary>
public partial class DroneBodyDrawing : Node2D
{
    public Color BodyColor;
    public override void _Draw()=>Main.DrawDroneBody(this,Vector2.Zero,BodyColor);
}
