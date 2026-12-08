// FactionTankAtlas.cs — 加载分层坦克图集，共享车体/炮塔姿态以绘制、点击命中及框选。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：LoadFactionTankAtlases、TankDirectionIndex、FactionTankMuzzle、DrawFactionTank。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
namespace SignalFront;

// 本分文件负责：加载分层坦克图集并协调车体、炮塔方向和锚点；与同名 partial 类型共享状态。
public partial class Main
{
    private long tankArtDrawCount;
    /// <summary>分层坦克图集的纹理、帧布局与方向元数据。</summary>
    private sealed record TankAtlas(Texture2D Hull,Texture2D Turret,int Directions,int Columns,int Frame,float LogicalSize);
    private readonly Dictionary<Faction,TankAtlas> factionTankAtlases=new();
    private readonly Dictionary<Faction,Vector2[]> factionTankMuzzles=new();
    private bool factionTankAtlasEnabled=!OS.GetCmdlineUserArgs().Contains("--legacy-tank-art");
    private void LoadFactionTankAtlases()
    {
        if(!factionTankAtlasEnabled&&!OS.GetCmdlineUserArgs().Contains("--faction-tank-audit"))return;
        foreach(var faction in Factions.Playable)
        {
            string path=$"res://Assets/Factions/{faction}/Tank/";
            if(!FileAccess.FileExists(path+"atlas-v1.json"))continue;
            using var data=JsonDocument.Parse(FileAccess.GetFileAsString(path+"atlas-v1.json"));
            var root=data.RootElement;
            int count=root.GetProperty("directions").GetInt32(),columns=root.GetProperty("columns").GetInt32();
            int pixels=root.GetProperty("framePixels").GetInt32();
            var hull=GD.Load<Texture2D>(path+"hull-atlas-v1.png");var turret=GD.Load<Texture2D>(path+"turret-atlas-v1.png");
            if(root.GetProperty("version").GetInt32()!=1||count<4||columns<=0||pixels<=0||
                hull.GetWidth()!=columns*pixels||hull.GetHeight()!=(count+columns-1)/columns*pixels||turret.GetSize()!=hull.GetSize())
                throw new InvalidOperationException($"Invalid tank atlas: {faction}");
            factionTankAtlases[faction]=new(hull,turret,count,columns,pixels,root.GetProperty("logicalFrameSize").GetSingle());
            var muzzles=root.GetProperty("muzzleOffsets").EnumerateArray().Select(point=>new Vector2(point[0].GetSingle(),point[1].GetSingle())).ToArray();
            if(muzzles.Length!=count||muzzles.Any(point=>!point.IsFinite()))
                throw new InvalidOperationException($"Invalid tank muzzle anchors: {faction}");
            factionTankMuzzles[faction]=muzzles;
        }
    }
    internal static int TankDirectionIndex(Vector2 facing,int count)
    {
        if(facing.LengthSquared()<.001f)return 0;
        return Mathf.PosMod(Mathf.RoundToInt(facing.Angle()/Mathf.Tau*count),count);
    }
    private static Vector2 TankArtPoint(Vector2 facing,float x,float y,float height=0)
    {
        var side=new Vector2(-facing.Y,facing.X);var p=facing*x+side*y;
        return new Vector2(p.X-p.Y,(p.X+p.Y)*.57f-height);
    }
    // Shared presentation-only bob phase can be reconstructed from immutable launch
    // facts, even after the shooter moves, turns or dies. No saved rule state changes.
    private static float TankHover(Faction faction,Vector2 position,float time)=>faction==Faction.Resonance
        ?Mathf.Sin(time*3+position.X+position.Y)*.5f:0;
    // Returns unscaled content-pixel offset from the ground pivot. Metadata is
    // authoritative for the atlas; historical/procedural shots keep their fallback.
    private Vector2 FactionTankMuzzle(Shot shot)
    {
        var heading=shot.To-shot.From;
        if(!factionTankAtlasEnabled||!factionTankMuzzles.TryGetValue(shot.SourceFaction,out var offsets))
            return TankMuzzleOffset(heading);
        return offsets[TankDirectionIndex(heading,offsets.Length)]+new Vector2(0,-TankHover(shot.SourceFaction,shot.From,shot.At));
    }
    // Hit tests and rendering share the same moving hull and independently aimed turret.
    private (Vector2 Hull,Vector2 Turret) TankHeadings(Unit unit,TankAtlas atlas)
    {
        var hullFacing=unit.Facing.Normalized();if(hullFacing.LengthSquared()<.001f)hullFacing=Vector2.Right;
        // Under revision 31 the rules turn the hull themselves (Simulation.TurnHull), so the drawn hull is the
        // rule heading; older worlds snap the heading to the next waypoint and let the painter swing it.
        bool moving=unit.Path.Count>0&&!sim.Rules.VehicleTurning;
        if(moving&&(unit.Path[0]-unit.Position).LengthSquared()>.001f)hullFacing=(unit.Path[0]-unit.Position).Normalized();
        var turretFacing=unit.Facing.Normalized();if(turretFacing.LengthSquared()<.001f)turretFacing=hullFacing;
        // Aim is presentation-only. It never changes orders, facing, timing or saved state.
        if(sim.Get(unit.Target) is {} target&&target.Alive&&sim.CanSee(unit.Team,target)&&
            target.Position.DistanceSquaredTo(unit.Position)<=unit.Range*unit.Range)
            turretFacing=(target.Position-unit.Position).Normalized();
        // Hull and turret swing toward their rule headings instead of snapping; recoil and marks still
        // follow the quantised atlas pose below.
        hullFacing=RenderHeading(unit,hullFacing,HullHeading);
        turretFacing=RenderHeading(unit,turretFacing,TurretHeading);
        // Ownership marks and recoil follow the same discrete pose as the pixels.
        hullFacing=Vector2.FromAngle(TankDirectionIndex(hullFacing,atlas.Directions)*Mathf.Tau/atlas.Directions);
        turretFacing=Vector2.FromAngle(TankDirectionIndex(turretFacing,atlas.Directions)*Mathf.Tau/atlas.Directions);
        return (hullFacing,turretFacing);
    }
    // Fast kick followed by a softer return; drawing and hit testing share it.
    private static float TankRecoil(float age)
    {
        float remaining=1-Mathf.Clamp(age/.20f,0,1);
        return 1.8f*remaining*remaining;
    }
    private bool FactionTankHit(Unit unit,Vector2 point)
    {
        if(unit.Kind!=Kind.Tank||!factionTankAtlasEnabled||!factionTankAtlases.TryGetValue(unit.Faction,out var atlas))return false;
        var (hull,turret)=TankHeadings(unit,atlas);
        var local=(point-UnitScreen(unit))/camera.Zoom;
        float hover=TankHover(unit.Faction,unit.Position,sim.Time);
        float recoil=TankRecoil(sim.Time-unit.LastVisualShotAt);
        return TankLayerHit(atlas,atlas.Hull,hull,local-new Vector2(0,-hover))||
            TankLayerHit(atlas,atlas.Turret,turret,local+TankArtPoint(turret,recoil,0)-new Vector2(0,-hover));
    }
    private bool TankLayerHit(TankAtlas atlas,Texture2D texture,Vector2 heading,Vector2 local)
    {
        var sample=local+Vector2.One*atlas.LogicalSize*.5f;
        if(sample.X<0||sample.Y<0||sample.X>=atlas.LogicalSize||sample.Y>=atlas.LogicalSize)return false;
        if(!buildingHitImages.TryGetValue(texture,out var mask))buildingHitImages[texture]=mask=ArtImages.AlphaMask(texture);
        int frame=TankDirectionIndex(heading,atlas.Directions);
        var pixel=sample/atlas.LogicalSize*atlas.Frame+new Vector2(frame%atlas.Columns,frame/atlas.Columns)*atlas.Frame;
        return mask.GetPixel((int)pixel.X,(int)pixel.Y).A>=.15f;
    }
    private readonly Dictionary<(Texture2D,int),Rect2> tankSelectionBounds=new();
    private Rect2 TankLayerBounds(TankAtlas atlas,Texture2D texture,Vector2 heading)
    {
        int frame=TankDirectionIndex(heading,atlas.Directions);
        if(tankSelectionBounds.TryGetValue((texture,frame),out var bounds))return bounds;
        if(!buildingHitImages.TryGetValue(texture,out var mask))buildingHitImages[texture]=mask=ArtImages.AlphaMask(texture);
        int minX=atlas.Frame,minY=atlas.Frame,maxX=-1,maxY=-1;
        for(int y=0;y<atlas.Frame;y++)for(int x=0;x<atlas.Frame;x++)
            if(mask.GetPixel(frame%atlas.Columns*atlas.Frame+x,frame/atlas.Columns*atlas.Frame+y).A>=.15f)
            {minX=Math.Min(minX,x);minY=Math.Min(minY,y);maxX=Math.Max(maxX,x);maxY=Math.Max(maxY,y);}
        float scale=atlas.LogicalSize/atlas.Frame;
        bounds=maxX<0?new Rect2():new Rect2(new Vector2(minX,minY)*scale-Vector2.One*atlas.LogicalSize*.5f,new Vector2(maxX-minX+1,maxY-minY+1)*scale);
        tankSelectionBounds[(texture,frame)]=bounds;return bounds;
    }
    // Screen-space silhouette bounds include the visible body above the ground pivot.
    // This is presentation only: neither drag selection nor pixel picking changes world state.
    private Rect2 UnitSelectionBounds(Unit unit)
    {
        var local=new Rect2(-18,-22,36,36);
        if(unit.Kind==Kind.Tank&&factionTankAtlasEnabled&&factionTankAtlases.TryGetValue(unit.Faction,out var atlas))
        {
            var (hull,turret)=TankHeadings(unit,atlas);
            local=TankLayerBounds(atlas,atlas.Hull,hull).Merge(TankLayerBounds(atlas,atlas.Turret,turret)).Grow(2);
        }
        else if(unit.Kind==Kind.Artillery&&factionArtilleryAtlasEnabled&&factionArtilleryAtlases.TryGetValue(unit.Faction,out var gun))
            local=TankLayerBounds(gun,gun.Hull,unit.Facing).Merge(TankLayerBounds(gun,gun.Turret,unit.Facing)).Grow(3);
        var position=UnitScreen(unit);
        if(drawingBattle)position=CameraPoint(position);
        return new Rect2(position+local.Position*camera.Zoom,local.Size*camera.Zoom);
    }
    private bool DrawFactionTank(Unit unit,Vector2 position,Color owner)
    {
        if(!factionTankAtlasEnabled||!factionTankAtlases.TryGetValue(unit.Faction,out var atlas))return false;
        tankArtDrawCount++;
        // A queued route is not physical motion: blocked tanks must not spin
        // their decorative tread highlights while their hull remains stationary.
        bool moving=unitPoses.IsDisplacing(unit);
        var (hullFacing,turretFacing)=TankHeadings(unit,atlas);
        void Layer(Texture2D texture,Vector2 heading,Vector2 offset)
        {
            int frame=TankDirectionIndex(heading,atlas.Directions);
            DrawTextureRectRegion(Lit(texture),new Rect2(position+offset-Vector2.One*atlas.LogicalSize*.5f,Vector2.One*atlas.LogicalSize),
                new Rect2(new Vector2(frame%atlas.Columns,frame/atlas.Columns)*atlas.Frame,Vector2.One*atlas.Frame),NightUnitLight);
        }
        float hover=TankHover(unit.Faction,unit.Position,sim.Time);
        Layer(atlas.Hull,hullFacing,new Vector2(0,-hover));
        // Narrow ownership marks remain independent of the neutral rendered material.
        for(int side=-1;side<=1;side+=2)
        {
            DrawLine(position+TankArtPoint(hullFacing,-10,side*10,7+hover),position+TankArtPoint(hullFacing,-3,side*10,7+hover),owner,1.7f,true);
            if(moving&&unit.Faction!=Faction.Resonance)
            {
                float tread=(unitPoses.TravelDistance(unit)*10)%5;
                DrawLine(position+TankArtPoint(hullFacing,-9+tread,side*12,2),position+TankArtPoint(hullFacing,-7+tread,side*12,2),new Color("b8b9b5"),1,true);
            }
        }
        float recoil=TankRecoil(sim.Time-unit.LastVisualShotAt);
        Layer(atlas.Turret,turretFacing,-TankArtPoint(turretFacing,recoil,0)+new Vector2(0,-hover));
        DrawLine(position+TankArtPoint(turretFacing,-4,-3,12+hover),position+TankArtPoint(turretFacing,-4,3,12+hover),owner,2,true);
        return true;
    }
}
