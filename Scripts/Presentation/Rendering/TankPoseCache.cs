// TankPoseCache.cs — 烘焙并复用坦克姿态，退出时释放缓存纹理。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawCachedTank、BakeTankPose、DisposeTankPoses。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SignalFront;
// 本分文件负责：烘焙并复用坦克姿态，退出时释放缓存纹理；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly bool tankPoseCacheEnabled=OS.GetCmdlineUserArgs().Contains("--tank-pose-cache");
    /// <summary>坦克缓存姿态的索引信息。</summary>
    private readonly record struct TankPose(Vector2 Facing,Color Color,bool Detail);
    /// <summary>缓存坦克姿态所需的纹理与绘制数据。</summary>
    private sealed class TankTexture(Texture2D texture,long usedAt)
    {public readonly Texture2D Texture=texture;public long UsedAt=usedAt;}
    private readonly Dictionary<TankPose,TankTexture> tankTextures=new();
    private readonly Dictionary<TankPose,int> tankPoseVisits=new();
    private readonly HashSet<TankPose> failedTankPoses=new();
    private bool tankBakeBusy,tankCacheClosed;
    private long tankCacheClock;
    private int tankCacheHits,tankCacheMisses,tankCacheBakes,tankCacheEvictions;
    // 64 x 512-square RGBA textures with mipmaps: approximately 85 MiB maximum.
    private const int TankPoseLimit=64;
    private bool DrawCachedTank(Unit unit,Vector2 position,Color color)
    {
        if(!tankPoseCacheEnabled||tankCacheClosed||GetWindow().Size.X/ScreenSize.X*camera.Zoom>4)return false;
        var key=new TankPose(unit.Facing,color,camera.Zoom>=.7f);long clock=++tankCacheClock;
        if(tankTextures.TryGetValue(key,out var cached))
        {
            cached.UsedAt=clock;tankCacheHits++;
            DrawTextureRect(cached.Texture,new Rect2(position-new Vector2(64,64),new Vector2(128,128)),false);return true;
        }
        tankCacheMisses++;
        int visits=tankPoseVisits.GetValueOrDefault(key)+1;
        if(tankPoseVisits.Count>=256&&!tankPoseVisits.ContainsKey(key))tankPoseVisits.Clear();
        tankPoseVisits[key]=visits;
        if(!tankBakeBusy&&visits>=3&&!failedTankPoses.Contains(key))_=BakeTankPose(key);
        return false;
    }
    private async Task BakeTankPose(TankPose key)
    {
        tankBakeBusy=true;
        var viewport=new SubViewport{Size=new(512,512),TransparentBg=true,Disable3D=true,RenderTargetUpdateMode=SubViewport.UpdateMode.Once};
        try
        {
            // Called from _Draw: defer scene-tree mutation until drawing has completed.
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            if(tankCacheClosed||!IsInsideTree())return;
            AddChild(viewport);
            viewport.AddChild(new TankPoseDrawing{Position=new(256,256),Scale=new(4,4),Facing=key.Facing,BodyColor=key.Color,Detail=key.Detail});
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            if(tankCacheClosed||!IsInsideTree())return;
            using var pixels=viewport.GetTexture().GetImage();
            if(pixels==null||pixels.IsEmpty()||!pixels.GetUsedRect().HasArea())throw new InvalidOperationException("Empty tank pose");
            pixels.Convert(Image.Format.Rgba8);var rgba=pixels.GetData();
            for(int i=0;i<rgba.Length;i+=4)
            {
                int alpha=rgba[i+3];if(alpha==0)continue;
                for(int channel=0;channel<3;channel++)rgba[i+channel]=(byte)Math.Min(255,(rgba[i+channel]*255+alpha/2)/alpha);
            }
            pixels.SetData(512,512,false,Image.Format.Rgba8,rgba);pixels.FixAlphaEdges();pixels.GenerateMipmaps();
            var texture=ImageTexture.CreateFromImage(pixels);
            if(tankTextures.Count>=TankPoseLimit)
            {
                var victim=tankTextures.MinBy(pair=>pair.Value.UsedAt);victim.Value.Texture.Dispose();tankTextures.Remove(victim.Key);tankCacheEvictions++;
            }
            tankTextures.Add(key,new(texture,++tankCacheClock));tankCacheBakes++;
        }
        catch(Exception)
        {
            if(failedTankPoses.Count>=256)failedTankPoses.Clear();failedTankPoses.Add(key);
        }
        finally{tankBakeBusy=false;if(GodotObject.IsInstanceValid(viewport))viewport.QueueFree();}
    }
    private void DisposeTankPoses()
    {
        tankCacheClosed=true;foreach(var item in tankTextures.Values)item.Texture.Dispose();tankTextures.Clear();tankPoseVisits.Clear();failedTankPoses.Clear();
    }
}
/// <summary>把坦克姿态渲染到缓存纹理的绘制节点。</summary>
public partial class TankPoseDrawing : Node2D
{
    public Vector2 Facing;
    public Color BodyColor;
    public bool Detail;
    public override void _Draw()=>Main.DrawBattleTankArt(this,new Unit{Kind=Kind.Tank,Facing=Facing},Vector2.Zero,BodyColor,Detail?1:.5f);
}
