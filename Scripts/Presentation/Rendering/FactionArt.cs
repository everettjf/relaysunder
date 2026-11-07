// FactionArt.cs — 加载阵营建筑素材并表现超级武器充能。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：LoadFactionArt、LoadShapedBuildingArt、ShapedAnchor、DrawSuperweaponCharge。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Text.Json;
namespace SignalFront;

// 本分文件负责：加载阵营建筑素材并表现超级武器充能；与同名 partial 类型共享状态。
public partial class Main
{
    // Presentation is addressed through roster ArtId, independent of owner colour/controller.
    private readonly Dictionary<string,Texture2D> factionBuildingArt=new();
    private readonly Dictionary<string,Vector2> factionBuildingGroundPivots=new();
    private readonly Dictionary<string,Vector2> factionBuildingWeaponPivots=new();
    // Footprint-true building art (tools/render_faction_buildings.py). Bounds are logical pixels relative to the
    // footprint centre's ground point, read from each sprite's metadata. Production halls changed shape in 0.11, so
    // their art is drawn only in worlds with shaped footprints and archived worlds keep the square art their
    // footprints were made for. The core, defences and superweapons kept their footprints, so their art stands on
    // the same cells in every world, including menus with no world.
    private static readonly Kind[] ShapedArtKinds={Kind.Factory,Kind.Barracks,Kind.Refinery,Kind.PowerPlant,Kind.DroneBay,
        Kind.Base,Kind.Turret,Kind.Sentinel,Kind.Aegis,Kind.PhotonArray,Kind.Radar,Kind.StormConduit,Kind.MissileSilo,
        Kind.SignalSpire,Kind.ChronoChamber,Kind.FieldEmitter};
    private static readonly HashSet<Kind> FootprintKeptShape=ShapedArtKinds
        .Where(kind=>Content.ShapedFootprint(kind).SequenceEqual(Content.Footprint(kind))).ToHashSet();
    private readonly Dictionary<(Kind,Faction),(Texture2D Texture,Rect2 Bounds)> shapedBuildingArt=new();
    private readonly HashSet<Texture2D> shapedTextures=new();
    // Opaque body of each footprint-true sprite in logical pixels from its top-left corner, without the cast shadow.
    private readonly Dictionary<Texture2D,Rect2> shapedBodies=new();
    // Live-state points recorded with each render (muzzle, charge glow, warhead well), in logical pixels from the
    // ground point the sprite is drawn at.
    private readonly Dictionary<(Kind,Faction),Dictionary<string,Vector2>> shapedAnchors=new();
    // The turret's rotating head: a direction atlas centred on the "head" anchor of its pad.
    private readonly Dictionary<Faction,DirectionalAtlas> turretHeads=new();
    /// <summary>The footprint-true sprite for this kind and faction when the current world draws it.</summary>
    private bool TryShapedBuildingArt(Kind kind,Faction faction,out (Texture2D Texture,Rect2 Bounds) art)
    {
        if(!shapedBuildingArt.TryGetValue((kind,faction),out art))return false;
        return FootprintKeptShape.Contains(kind)||sim!=null&&sim.Rules.ShapedFootprints;
    }
    /// <summary>A named live-state point of the footprint-true art, relative to the drawn ground point; null when this
    /// world draws other art for the kind or the render recorded no such point.</summary>
    private Vector2? ShapedAnchor(Kind kind,Faction faction,string name)=>
        TryShapedBuildingArt(kind,faction,out _)&&shapedAnchors.TryGetValue((kind,faction),out var points)&&points.TryGetValue(name,out var point)?point:null;
    private void LoadShapedBuildingArt()
    {
        foreach(var faction in Factions.Playable)
        foreach(var kind in ShapedArtKinds)
        {
            string folder=$"res://Assets/Factions/{faction}/{kind}";
            if(!ResourceLoader.Exists(folder+"/shaped-v1.png"))continue;
            using var metadata=JsonDocument.Parse(FileAccess.GetFileAsString(folder+"/shaped-v1.json"));
            var size=metadata.RootElement.GetProperty("logicalSize");var pivot=metadata.RootElement.GetProperty("groundPivot");
            var logical=new Vector2(size[0].GetSingle(),size[1].GetSingle());var ground=new Vector2(pivot[0].GetSingle(),pivot[1].GetSingle());
            if(!logical.IsFinite()||!ground.IsFinite()||logical.X<=0||logical.Y<=0)throw new InvalidOperationException($"Invalid shaped building metadata: {folder}");
            var texture=GD.Load<Texture2D>(folder+"/shaped-v1.png");shapedTextures.Add(texture);
            var body=metadata.RootElement.GetProperty("bodyRect");
            shapedBodies[texture]=new Rect2(body[0].GetSingle(),body[1].GetSingle(),body[2].GetSingle(),body[3].GetSingle());
            shapedBuildingArt[(kind,faction)]=(texture,new Rect2(-ground,logical));
            if(metadata.RootElement.TryGetProperty("anchors",out var anchors))
            {
                var points=new Dictionary<string,Vector2>();
                foreach(var anchor in anchors.EnumerateObject())
                {
                    var point=new Vector2(anchor.Value[0].GetSingle(),anchor.Value[1].GetSingle());
                    if(!point.IsFinite())throw new InvalidOperationException($"Invalid building anchor {anchor.Name}: {folder}");
                    points[anchor.Name]=point;
                }
                shapedAnchors[(kind,faction)]=points;
            }
            if(kind==Kind.Turret&&FileAccess.FileExists(folder+"/Head/atlas-v1.json"))
            {
                var head=DirectionalAtlas.Load(folder+"/Head/",$"turret head: {faction}");
                if(head.MuzzleOffsets==null||!shapedAnchors.TryGetValue((kind,faction),out var turretPoints)||!turretPoints.ContainsKey("head"))
                    throw new InvalidOperationException($"Turret head without muzzles or pivot: {folder}");
                turretHeads[faction]=head;
            }
        }
    }
    private void LoadFactionArt()
    {
        LoadShapedBuildingArt();
        foreach(var faction in Factions.Playable)
        foreach(var asset in new[]{(Kind.Base,"command-core-v1"),(Kind.Factory,"vehicle-factory-v1")})
            factionBuildingArt[FactionRoster.Get(faction,asset.Item1).ArtId]=
                GD.Load<Texture2D>($"res://Assets/Factions/{faction}/{asset.Item2}.png");
        // Structure bodies rendered by the offline pipeline. They are addressed the same way as the
        // painted headquarters, so switching a kind from procedural to rendered changes only this list.
        foreach(var faction in Factions.Playable)
        foreach(var asset in new[]{(Kind.Aegis,"Aegis","aegis-v1"),(Kind.Sentinel,"Sentinel","sentinel-v1"),
            (Kind.PhotonArray,"PhotonArray","photonarray-v1"),(Kind.Shipyard,"Shipyard","shipyard-v1"),(Kind.Radar,"Radar","radar-v1")})
            factionBuildingArt[FactionRoster.Get(faction,asset.Item1).ArtId]=
                GD.Load<Texture2D>($"res://Assets/Factions/{faction}/{asset.Item2}/{asset.Item3}.png");
        // Faction-exclusive technology is loaded only for its owner, matching the painted superweapons:
        // Content gates each of these behind Owner, so the other factions never draw them.
        foreach(var asset in new[]{(Faction.Bastion,Kind.StormConduit,"storm-conduit-v1"),
            (Faction.Veil,Kind.MissileSilo,"missile-silo-v1"),(Faction.Resonance,Kind.SignalSpire,"signal-spire-v1")})
            factionBuildingArt[FactionRoster.Get(asset.Item1,asset.Item2).ArtId]=
                GD.Load<Texture2D>($"res://Assets/Factions/{asset.Item1}/{asset.Item3}.png");
        foreach(var asset in new[]{(Faction.Veil,Kind.ChronoChamber,"ChronoChamber","chronochamber-v1"),
            (Faction.Bastion,Kind.FieldEmitter,"FieldEmitter","fieldemitter-v1")})
            factionBuildingArt[FactionRoster.Get(asset.Item1,asset.Item2).ArtId]=
                GD.Load<Texture2D>($"res://Assets/Factions/{asset.Item1}/{asset.Item3}/{asset.Item4}.png");
        // Static Blender crops retain their projected ground origin. Read once on the
        // game thread; drawing and alpha picking both consume BuildingSprite bounds.
        foreach(var faction in Factions.Playable)
        foreach(var kind in new[]{Kind.Aegis,Kind.Sentinel,Kind.PhotonArray,Kind.Shipyard,Kind.ChronoChamber,Kind.FieldEmitter,Kind.Radar})
        {
            string key=FactionRoster.Get(faction,kind).ArtId;
            if(!factionBuildingArt.ContainsKey(key))continue;
            using var metadata=JsonDocument.Parse(FileAccess.GetFileAsString($"res://Assets/Factions/{faction}/{kind}/sprite-v1.json"));
            var pivot=metadata.RootElement.GetProperty("groundPivot");
            var point=new Vector2(pivot[0].GetSingle(),pivot[1].GetSingle());
            if(!point.IsFinite())throw new InvalidOperationException($"Invalid building ground pivot: {key}");
            factionBuildingGroundPivots[key]=point;
            var weapon=metadata.RootElement.GetProperty("weaponPivot");
            var weaponPoint=new Vector2(weapon[0].GetSingle(),weapon[1].GetSingle());
            if(!weaponPoint.IsFinite())throw new InvalidOperationException($"Invalid building weapon pivot: {key}");
            factionBuildingWeaponPivots[key]=weaponPoint;
        }
    }
    // Returns a local drawing-space offset; callers add SurfacePoint exactly once.
    private Vector2 BuildingWeaponOffset(Kind kind,Faction faction,Vector2 fallback)
    {
        if(ShapedAnchor(kind,faction,"weapon") is {} shaped)return shaped;
        if(!factionBuildingWeaponPivots.TryGetValue(FactionRoster.Get(faction,kind).ArtId,out var pivot))return fallback;
        var bounds=BuildingSprite(kind,faction).Bounds;
        return bounds.Position+pivot*bounds.Size;
    }
    private Texture2D? FactionBuildingTexture(Kind kind,Faction faction)=>
        factionBuildingArt.GetValueOrDefault(FactionRoster.Get(faction,kind).ArtId);
    private void DrawSuperweaponCharge(Vector2 origin,float charge,Color owner,Color energy)
    {
        DrawLine(origin+new Vector2(-17,17),origin+new Vector2(17,17),owner,3,true);
        DrawRect(new Rect2(origin+new Vector2(-17,22),new(34,2)),new Color("23303b"));
        DrawRect(new Rect2(origin+new Vector2(-17,22),new(34*Mathf.Clamp(charge,0,1),2)),energy);
    }
}
