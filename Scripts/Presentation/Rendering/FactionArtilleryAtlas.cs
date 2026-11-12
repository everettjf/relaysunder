// FactionArtilleryAtlas.cs — 绘制阵营火炮图集、后坐与炮口。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：LoadFactionArtilleryAtlases、FactionSiegeMuzzle、ArtilleryRecoil、FactionArtilleryHit。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
namespace SignalFront;
// 本分文件负责：绘制阵营火炮图集、后坐与炮口；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly Dictionary<Faction,TankAtlas> factionArtilleryAtlases=new();
    private bool factionArtilleryAtlasEnabled=!OS.GetCmdlineUserArgs().Contains("--legacy-artillery-art");
    private long artilleryArtDrawCount;
    private readonly Dictionary<Faction,Vector3> artilleryMuzzles=new();
    private void LoadFactionArtilleryAtlases()
    {
        if(!factionArtilleryAtlasEnabled&&!OS.GetCmdlineUserArgs().Contains("--faction-artillery-audit"))return;
        foreach(var faction in Factions.Playable)
        {
            string path=$"res://Assets/Factions/{faction}/Artillery/";
            if(!FileAccess.FileExists(path+"atlas-v1.json"))continue;
            using var data=JsonDocument.Parse(FileAccess.GetFileAsString(path+"atlas-v1.json"));
            var root=data.RootElement;
            int count=root.GetProperty("directions").GetInt32(),columns=root.GetProperty("columns").GetInt32();
            int pixels=root.GetProperty("framePixels").GetInt32();
            var hull=GD.Load<Texture2D>(path+"hull-atlas-v1.png");var turret=GD.Load<Texture2D>(path+"turret-atlas-v1.png");
            if(root.GetProperty("version").GetInt32()!=1||count<4||columns<=0||pixels<=0||
                hull.GetWidth()!=columns*pixels||hull.GetHeight()!=(count+columns-1)/columns*pixels||turret.GetSize()!=hull.GetSize())
                throw new InvalidOperationException($"Invalid artillery atlas: {faction}");
            var muzzle=root.GetProperty("muzzleModel");
            float scale=root.GetProperty("logicalFrameSize").GetSingle()/root.GetProperty("cameraOrthoSize").GetSingle();
            float ratio=root.GetProperty("projectionYRatio").GetSingle();
            artilleryMuzzles[faction]=new Vector3(muzzle[0].GetSingle()*scale/Mathf.Sqrt(2),muzzle[1].GetSingle()*scale/Mathf.Sqrt(2),muzzle[2].GetSingle()*scale*Mathf.Sqrt(1-ratio*ratio));
            factionArtilleryAtlases[faction]=new(hull,turret,count,columns,pixels,root.GetProperty("logicalFrameSize").GetSingle());
        }
    }
    private Vector2 FactionSiegeMuzzle(Vector2 heading,Faction faction)
    {
        if(!factionArtilleryAtlasEnabled||!factionArtilleryAtlases.TryGetValue(faction,out var atlas))return SiegeMuzzleOffset(heading);
        var facing=Vector2.FromAngle(TankDirectionIndex(heading,atlas.Directions)*Mathf.Tau/atlas.Directions);
        var muzzle=artilleryMuzzles[faction];
        return TankArtPoint(facing,muzzle.X,muzzle.Y,muzzle.Z);
    }
    private Vector2 ArtilleryRecoil(Unit unit,int directions)
    {
        float recoil=Mathf.Clamp(1-(sim.Time-unit.LastVisualShotAt)/.28f,0,1)*3;
        var facing=Vector2.FromAngle(TankDirectionIndex(RenderHeading(unit,unit.Facing,TurretHeading),directions)*Mathf.Tau/directions);
        return -TankArtPoint(facing,recoil,0);
    }
    // The chassis follows its route and the gun its aim; both swing at the visual turn rate.
    private Vector2 ArtilleryHull(Unit unit)=>RenderHeading(unit,unit.Path.Count>0&&!sim.Rules.VehicleTurning?unit.Path[0]-unit.Position:unit.Facing,HullHeading);
    private bool FactionArtilleryHit(Unit unit,Vector2 point)
    {
        if(unit.Kind!=Kind.Artillery||!factionArtilleryAtlasEnabled||!factionArtilleryAtlases.TryGetValue(unit.Faction,out var atlas))return false;
        var local=(point-UnitScreen(unit))/camera.Zoom+Vector2.One*atlas.LogicalSize*.5f;
        bool LayerHit(Texture2D texture,Vector2 heading,Vector2 offset)
        {
            var sample=local-offset;
            if(sample.X<0||sample.Y<0||sample.X>=atlas.LogicalSize||sample.Y>=atlas.LogicalSize)return false;
            if(!buildingHitImages.TryGetValue(texture,out var mask))buildingHitImages[texture]=mask=ArtImages.AlphaMask(texture);
            int frame=TankDirectionIndex(heading,atlas.Directions);
            var pixel=sample/atlas.LogicalSize*atlas.Frame+new Vector2(frame%atlas.Columns,frame/atlas.Columns)*atlas.Frame;
            return mask.GetPixel((int)pixel.X,(int)pixel.Y).A>=.15f;
        }
        return LayerHit(atlas.Hull,ArtilleryHull(unit),Vector2.Zero)||LayerHit(atlas.Turret,RenderHeading(unit,unit.Facing,TurretHeading),ArtilleryRecoil(unit,atlas.Directions));
    }
    private bool DrawFactionArtillery(Unit unit,Vector2 position,Color owner)
    {
        if(!factionArtilleryAtlasEnabled||!factionArtilleryAtlases.TryGetValue(unit.Faction,out var atlas))return false;
        artilleryArtDrawCount++;
        var hull=ArtilleryHull(unit);
        int hullIndex=TankDirectionIndex(hull,atlas.Directions),turretIndex=TankDirectionIndex(RenderHeading(unit,unit.Facing,TurretHeading),atlas.Directions);
        void Layer(Texture2D texture,int frame,Vector2 offset)=>DrawTextureRectRegion(Lit(texture),new Rect2(position+offset-Vector2.One*atlas.LogicalSize*.5f,Vector2.One*atlas.LogicalSize),
            new Rect2(new Vector2(frame%atlas.Columns,frame/atlas.Columns)*atlas.Frame,Vector2.One*atlas.Frame),NightUnitLight);
        Layer(atlas.Hull,hullIndex,Vector2.Zero);Layer(atlas.Turret,turretIndex,ArtilleryRecoil(unit,atlas.Directions));
        var facing=Vector2.FromAngle(hullIndex*Mathf.Tau/atlas.Directions);
        for(int side=-1;side<=1;side+=2)
            DrawLine(position+TankArtPoint(facing,-10,side*9,10),position+TankArtPoint(facing,-3,side*9,10),owner,2,true);
        return true;
    }
}
