// BuildingPicking.cs — 结合建筑图像和实际轮廓处理命中、选择与目录缩略图。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：RawBuildingSprite、BuildingSprite、CatalogThumbnail、DrawBuildingSprite。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

// 本分文件负责：结合建筑图像和实际轮廓处理命中、选择与目录缩略图；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly Dictionary<Texture2D,Image> buildingHitImages=new();
    private float buildingArtScale=1;
    private (Texture2D? Texture,Rect2 Bounds) RawBuildingSprite(Kind kind)=>kind switch
    {
        Kind.Base=>(commandHub,new(-58,-92,116,116)),
        Kind.PhotonArray=>(photonTexture,new(-43,-105,86,116)),
        Kind.PowerPlant=>(fusionTexture,new(-46,-77,92,92)),
        Kind.Refinery=>(refineryTexture,new(-50,-77,100,100)),
        Kind.Factory=>(factoryTexture,new(-54,-80,108,108)),
        Kind.Barracks=>(barracksTexture,new(-46,-74,92,92)),
        Kind.DroneBay=>(droneBayTexture,new(-51,-78,102,102)),
        Kind.Turret=>(turretPlatformTexture,new(-42,-62,84,84)),
        // Procedural shipyard: reserve its rotated piers and gantry for label routing.
        Kind.Shipyard=>(null,new(-55,-64,110,96)),
        Kind.Aegis=>(null,new(-24,-49,48,58)),
        Kind.Sentinel=>(null,new(-32,-74,64,64)),
        // Procedural storm conduit: a mast with a coil head, drawn in Superweapons.cs.
        Kind.SignalSpire=>(null,new(-52,-96,104,104)),
        Kind.StormConduit=>(null,new(-52,-96,104,104)),
        // Procedural missile silo: a low blast door with a raised launch rail, drawn in Warhead.cs.
        Kind.MissileSilo=>(null,new(-50,-80,100,100)),
        // Procedural chrono chamber and field emitter, drawn in SuperweaponPowers.cs.
        Kind.ChronoChamber=>(null,new(-36,-64,72,84)),
        Kind.FieldEmitter=>(null,new(-30,-70,60,88)),
        // Rendered radar station (tools/render_faction_tanks.py --unit Radar --static --aspect 80:92).
        Kind.Radar=>(null,new(-40,-80,80,92)),
        // Procedural wall block, drawn in WallView.cs.
        Kind.Wall=>(null,new(-18,-36,36,46)),
        _=>(null,default)
    };
    private (Texture2D? Texture,Rect2 Bounds) BuildingSprite(Kind kind,Faction faction=Faction.Legacy)
    {
        if(TryShapedBuildingArt(kind,faction,out var shaped))return shaped;
        var sprite=RawBuildingSprite(kind);
        if(FactionBuildingTexture(kind,faction) is {} texture)
        {
            var bounds=sprite.Bounds;
            if(factionBuildingGroundPivots.TryGetValue(FactionRoster.Get(faction,kind).ArtId,out var pivot))
                bounds=new Rect2(-pivot*bounds.Size,bounds.Size);
            sprite=(texture,bounds);
        }
        if(kind is Kind.Base or Kind.PowerPlant or Kind.Refinery or Kind.Factory or Kind.Barracks or Kind.DroneBay)
            return (sprite.Texture,new Rect2(sprite.Bounds.Position*buildingArtScale,sprite.Bounds.Size*buildingArtScale));
        return sprite;
    }
    private readonly Dictionary<(Kind,Faction,bool),Texture2D> catalogThumbnails=new();
    // Catalog cards draw a building into a 38x31 box from a 1254x1254 source, so the GPU was downscaling six
    // megabytes of texture per card at draw time - soft on screen and expensive in video memory. One cached
    // 128 px thumbnail per kind and faction is sharper (a proper filtered resize once, with mipmaps) and a
    // fraction of the footprint. The world renderer keeps using the full-resolution sprite.
    private Texture2D? CatalogThumbnail(Kind kind,Faction faction)
    {
        var key=(kind,faction,TryShapedBuildingArt(kind,faction,out _));
        if(catalogThumbnails.TryGetValue(key,out var cached))return cached;
        var sprite=BuildingSprite(kind,faction);
        if(sprite.Texture is not { } source)return null;
        using var image=source.GetImage();
        if(image==null||image.IsEmpty())return null;
        var display=sprite.Bounds.Size;
        float fit=128/Mathf.Max(display.X,display.Y);
        image.Resize(Mathf.Max(1,Mathf.RoundToInt(display.X*fit)),Mathf.Max(1,Mathf.RoundToInt(display.Y*fit)),Image.Interpolation.Lanczos);
        image.GenerateMipmaps();
        var thumbnail=ImageTexture.CreateFromImage(image);
        catalogThumbnails[key]=thumbnail;
        return thumbnail;
    }
    private void DrawBuildingSprite(Kind kind,Vector2 position,Color tint,Faction faction=Faction.Legacy)
    {
        var (texture,bounds)=BuildingSprite(kind,faction);
        if(texture!=null)DrawTextureRect(texture,new Rect2(position+bounds.Position,bounds.Size),false,tint*NightUnitLight);
    }
    private bool BattleHit(Unit unit,Vector2 point)
    {
        var (texture,bounds)=BuildingSprite(unit.Kind,unit.Faction);
        var local=(point-UnitScreen(unit))/camera.Zoom;
        if(texture==null&&unit.Kind==Kind.Shipyard)return ShipyardHit(unit,local);
        if(texture==null&&unit.Kind==Kind.Sentinel)return SentinelHit(local);
        if(texture==null&&unit.Kind==Kind.Aegis)return AegisHit(local);
        if(texture==null&&unit.Kind==Kind.Wall)return Mathf.Abs(local.X)<18&&local.Y>-36&&local.Y<10;
        if(unit.Kind==Kind.Turret&&TurretGunHit(VisualFacing(unit),local))return true;
        if(texture==null)return local.LengthSquared()<(unit.Building?900:484);
        if(!bounds.HasPoint(local))return false;
        if(!buildingHitImages.TryGetValue(texture,out var image))
        {
            image=texture.GetImage();
            if(image==null||image.IsEmpty())return false;
            buildingHitImages[texture]=image;
        }
        var pixel=(local-bounds.Position)/bounds.Size*image.GetSize();
        // Ignore transparent margins and faint cutout residue. Cache CPU images;
        // do not read a GPU texture on every mouse event. Footprint-true sprites carry their cast shadow as
        // partial alpha, so only their opaque body counts: a click in a building's shadow reaches what stands there.
        return image.GetPixel((int)pixel.X,(int)pixel.Y).A>=(shapedTextures.Contains(texture)?.6f:.15f);
    }
    private bool ShipyardHit(Unit yard,Vector2 point)
    {
        var toward=ShipyardDirection(yard);
        Vector2 P(float x,float y,float z=0)=>ShipyardPoint(toward,x,y,z);
        bool Block(float x,float y,float width,float depth,float height)
        {
            var hull=Geometry2D.ConvexHull(new[]{P(x,y),P(x+width,y),P(x+width,y+depth),P(x,y+depth),
                P(x,y,height),P(x+width,y,height),P(x+width,y+depth,height),P(x,y+depth,height)});
            return Geometry2D.IsPointInPolygon(point,hull);
        }
        bool Beam(Vector2 a,Vector2 b,float radius)=>point.DistanceSquaredTo(Geometry2D.GetClosestPointToSegment(point,a,b))<=radius*radius;
        // Test solid architecture separately so the open launch channel remains clickable water.
        return Block(-20,-16,40,22,5)||Block(-20,6,7,28,4)||Block(13,6,7,28,4)
            ||Block(-17,-13,18,14,24)||Block(5,-12,11,12,10)
            ||Beam(P(-17,14,4),P(-17,14,32),4)||Beam(P(17,14,4),P(17,14,32),4)
            ||Beam(P(-17,14,32),P(17,14,32),4);
    }
    private Unit? CycleBuildingPick(IEnumerable<Unit> units,Vector2 point,int current)
    {
        var hits=units.Where(u=>u.Alive&&u.Building&&BattleHit(u,point))
            .OrderByDescending(u=>u.Position.X+u.Position.Y).ThenByDescending(u=>u.Id).ToArray();
        if(hits.Length==0)return PickBattleUnit(units,point);
        int index=System.Array.FindIndex(hits,u=>u.Id==current);
        var next=hits[(index+1)%hits.Length];
        lastEvent=Loc.F("{0} / overlapping structure {1} of {2}",next.Name,(index+1)%hits.Length+1,hits.Length);
        return next;
    }
    private static Vector2 PickCenterOffset(Unit unit)=>unit.Airborne?Vector2.Zero:Content.IsInfantry(unit.Kind)?new(0,-12):new(0,-7);
    private Unit? PickBattleUnit(IEnumerable<Unit> units,Vector2 point)
    {
        var candidates=units.Where(u=>u.Alive).ToArray();
        // Keep troops accessible around large production sprites, using the
        // established nearest-anchor priority inside their small click radius.
        // Distance is measured to the middle of the drawn body, not to the feet: a soldier stands about two dozen
        // pixels tall, so a click on one man's helmet used to land nearer the feet of the man behind him.
        // Keep a 14-logical-pixel target when zoomed out. Godot has already mapped
        // physical/DPI coordinates into this viewport; do not multiply DPI twice.
        var troop=Selection.Pick(candidates.Where(u=>!u.Building),point,u=>UnitScreen(u)+PickCenterOffset(u)*camera.Zoom,Mathf.Max(camera.Zoom,14f/22));
        troop??=candidates.Where(u=>FactionTankHit(u,point)||FactionAircraftHit(u,point)||FactionArtilleryHit(u,point)||FactionRepairHit(u,point)||FactionHarvesterHit(u,point))
            .OrderBy(u=>UnitScreen(u).DistanceSquaredTo(point)).ThenByDescending(u=>u.Airborne)
            .ThenByDescending(u=>u.Position.X+u.Position.Y).ThenByDescending(u=>u.Id).FirstOrDefault();
        return troop??candidates.Where(u=>u.Building&&BattleHit(u,point))
            .OrderByDescending(u=>u.Airborne)
            .ThenByDescending(u=>u.Position.X+u.Position.Y)
            .ThenByDescending(u=>u.Id).FirstOrDefault();
    }
}
