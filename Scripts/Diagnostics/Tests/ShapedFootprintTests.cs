// ShapedFootprintTests.cs — 0.11.0 世界规则的回归：成形占地与建筑通道（形状、通道距离、出口、交货、快照、旧世界规则、渲染素材与占地一致），
// 规则 revision 33 的中继加时核心禁修，核心、防御塔与超级武器的按占地素材（锚点与炮头图集），以及压缩图集随包的点击遮罩。
// 学习顺序：Scripts/Core/Content.cs（ShapedFootprint）→ StructureFootprints.cs → SimulationEconomy.cs（BlocksSite、出口）→ Relay.cs（OvertimeBlocksRepair）→ 当前测试。
// 使用：完整自检；固定 30 Hz、游戏线程，不连接模型、不绘制。
using Godot;
using System;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
internal static class ShapedFootprintTests
{
    private static Simulation World(bool shaped)
    {
        var s=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=32,SurfaceMovementRecovery=true,SoftBodySpacing=true,ShapedFootprints=shaped};
        s.MutableUnits.Clear();s.Rocks.Clear();s.Water.Clear();Array.Clear(s.Elevation);
        s.Spawn(0,Kind.Base,new(20,20));s.Spawn(1,Kind.Base,new(80,80));s.RefreshVision();return s;
    }
    internal static void Run(Action<bool,string> check)
    {
        // Shapes: every footprint contains its anchor, and the halls are the advertised rectangles and L.
        foreach(var kind in new[]{Kind.Factory,Kind.Barracks,Kind.Refinery,Kind.PowerPlant,Kind.Radar,Kind.Base})
        {
            var cells=Content.ShapedFootprint(kind);
            check(cells.Count(c=>c==Vector2I.Zero)==1&&cells.Distinct().Count()==cells.Length,$"{kind}: the shaped footprint contains its anchor once and no cell twice");
        }
        check(Content.ShapedFootprint(Kind.Factory).Length==12&&Content.ShapedReach(Kind.Factory,Vector2I.Right)==2&&Content.ShapedReach(Kind.Factory,Vector2I.Left)==1,"the factory is a four-by-three hall reaching two cells east of its anchor");
        check(Content.ShapedFootprint(Kind.Barracks).Length==6&&Content.ShapedFootprint(Kind.PowerPlant).Length==4,"barracks are three by two and power plants two by two");
        check(Content.ShapedFootprint(Kind.Refinery).Length==7&&Content.ShapedFootprint(Kind.Refinery).Contains(new(-1,1)),"the refinery is an L with its silo on the lower-left corner cell");
        check(Content.ShapedFootprintCentre(Kind.Factory)==new Vector2(.5f,0)&&Content.ShapedFootprintCentre(Kind.PowerPlant)==new Vector2(-.5f,-.5f),"art centres on the footprint, not the anchor");

        // Archived and quick worlds without the flag keep square footprints and centre-distance spacing.
        {
            var legacy=World(false);
            check(legacy.StructureCells(Kind.Factory,new(30,20)).Count()==9,"without shaped footprints a factory still blocks a 3x3 block");
            check(legacy.StructureReach(Kind.Factory,Vector2.Right)==1,"without shaped footprints exits keep the symmetric reach");
        }

        // Lanes: two multi-cell structures keep two empty cells between footprints; a defence keeps one.
        {
            var s=World(true);
            s.Spawn(0,Kind.PowerPlant,new(26,20));s.RefreshVision();// cells x 25..26, y 19..20
            // A barracks (x -1..1 around its anchor) whose west edge is one cell from the plant: refused.
            var tooClose=s.BuildSiteRequirement(0,Kind.Barracks,new(29,20));
            check(tooClose=="Leave more space between buildings.",$"a one-cell gap between two buildings is refused ({tooClose})");
            check(s.FootprintGap(Kind.Barracks,new(30,20),Kind.PowerPlant,new(26,20))==2,"the footprint gap counts empty cells between edges");
            check(s.BuildSiteRequirement(0,Kind.Barracks,new(30,20))=="","a two-cell lane between two buildings is accepted");
            check(s.BuildSiteRequirement(0,Kind.Sentinel,new(28,20))=="","a single-cell defence may stand one cell from a building");
            check(s.BuildSiteRequirement(0,Kind.Sentinel,new(27,20))!="","a defence touching a building is refused");
            check(s.BuildSiteRequirement(0,Kind.Turret,new(28,20))!=""&&s.BuildSiteRequirement(0,Kind.Turret,new(29,20))=="","the wide gun turret keeps a two-cell lane");
            // The director's indexed scan answers exactly as the live scan over a block of sites.
            var sites=(from x in Enumerable.Range(14,20) from y in Enumerable.Range(12,18) select new Vector2(x,y)).ToArray();
            var live=sites.Select(p=>s.BuildSiteRequirement(0,Kind.Factory,p)).ToArray();
            s.BeginPlacementScanForTests();
            var indexed=sites.Select(p=>s.BuildSiteRequirement(0,Kind.Factory,p)).ToArray();
            s.EndPlacementScanForTests();
            check(live.SequenceEqual(indexed),"the placement index gives the live scan's answer at every site under shaped footprints");
        }

        // Production exits leave from beyond the long hall's edge, and the vehicle stands on open ground.
        {
            var s=World(true);var factory=s.Spawn(0,Kind.Factory,new(30,20));factory.Rally=new(40,20);
            s.Teams[0].Credits=5000;s.Spawn(0,Kind.PowerPlant,new(24,26));s.Spawn(0,Kind.PowerPlant,new(28,27));
            factory.Queue.Add(new Production(Kind.Tank){Remaining=.01f});
            for(int tick=0;tick<3;tick++)s.Tick(1f/30);
            var tank=s.Units.FirstOrDefault(u=>u.Kind==Kind.Tank);
            check(tank!=null&&!s.StructureCells(Kind.Factory,factory.Position).Contains(Simulation.Cell(tank.Position)),"a tank built in a long factory appears outside its footprint");
            check(tank!=null&&tank.Position.X>=factory.Position.X+3,"the exit toward an eastern rally is past the hall's eastern edge");
        }

        // Harvesters still deliver to the L-shaped refinery.
        {
            var s=World(true);var refinery=s.Spawn(0,Kind.Refinery,new(30,20));var harvester=s.Spawn(0,Kind.Harvester,new(33,21));
            harvester.Cargo=160;s.Ores.Clear();s.RefreshVision();float before=s.Teams[0].Credits;
            s.Order(harvester,"harvest",-1,harvester.Position,"Existing cargo delivery",true);
            for(int tick=0;tick<30*20&&harvester.Cargo>0;tick++)s.Tick(1f/30);
            check(harvester.Cargo==0&&s.Teams[0].Credits>before,"a harvester delivers its cargo to an L-shaped refinery");
        }

        // The flag is part of the world: saved, restored and hashed.
        {
            var s=World(true);s.Spawn(0,Kind.Factory,new(30,20));
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(s.Snapshot())));
            check(restored.ShapedFootprints&&restored.StructureCells(Kind.Factory,new(30,20)).Count()==12,"saves keep shaped footprints");
            check(World(true).WorldHash()!=World(false).WorldHash(),"the world hash distinguishes shaped footprints");
        }

        // Revision 33: relay overtime stops core repairs, so a side with credits can no longer out-repair the bombardment.
        foreach(var (revision,shaped,locks) in new[]{(32,false,false),(33,false,true),(32,true,true)})
        {
            var s=World(shaped);s.ParticipantRulesRevision=revision;
            var core=s.Base(0);core.RepairEnabled=true;s.Teams[0].Credits=5000;core.Hp=core.MaxHp-500;
            s.Time=Simulation.OvertimeSeconds;s.RelayOwner=0;// team 0 holds the relay, so its core takes no overtime damage
            float before=core.Hp;for(int tick=0;tick<30;tick++)s.Tick(1f/30);
            string world=$"revision {revision}{(shaped?" with shaped footprints":"")}";
            check(s.OvertimeLocksCoreRepair==locks,$"{world}: overtime {(locks?"locks":"does not lock")} core repairs");
            check(locks?core.Hp==before:core.Hp>before,$"{world}: a protected core {(locks?"stays at its overtime health":"still self-repairs")}");
            core.RepairEnabled=false;var rover=s.Spawn(0,Kind.Medic,core.Position+new Vector2(3,0));s.RefreshVision();
            s.Order(rover,"repair",core.Id,core.Position,"Overtime repair test",true);
            before=core.Hp;for(int tick=0;tick<30*4;tick++)s.Tick(1f/30);
            check(locks?core.Hp==before:core.Hp>before,$"{world}: a repair vehicle {(locks?"cannot heal":"still heals")} a core during overtime");
        }
        {
            var s=World(true);var core=s.Base(0);core.RepairEnabled=true;core.Hp=core.MaxHp-500;s.Time=Simulation.OvertimeSeconds-1;
            float before=core.Hp;for(int tick=0;tick<15;tick++)s.Tick(1f/30);
            check(core.Hp>before,"cores still repair before the overtime threshold");
        }

        // Compressed atlases pick through their shipped one-bit masks (the exported build cannot read ASTC pixels).
        foreach(var path in new[]{"res://Assets/Factions/Bastion/Tank/hull-atlas-v1.png","res://Assets/Factions/Resonance/Infantry/anim-atlas-v1.png","res://Assets/Factions/Veil/Turret/Head/body-atlas-v1.png"})
        {
            check(FileAccess.FileExists(path+".pick"),$"{path}: a picking mask ships beside the compressed atlas");
            var texture=GD.Load<Texture2D>(path);var mask=ArtImages.AlphaMask(texture);
            int frame=path.Contains("anim-")?192:texture.GetWidth()/(path.Contains("Head")?8:4),solid=0;
            for(int y=0;y<frame;y+=2)for(int x=0;x<frame;x+=2)if(mask.GetPixel(x,y).A>=.15f)solid++;
            check(mask.GetSize()==(Vector2I)texture.GetSize()&&solid>0&&solid<frame*frame/8,$"{path}: the mask matches the atlas and its first frame has art and margin");
        }

        // The rendered art stands on exactly the footprint the rules block: production halls in their new shapes, and
        // the core, defences and superweapons (unchanged footprints) for every faction that can build them.
        var anchored=new System.Collections.Generic.Dictionary<Kind,string>{[Kind.Turret]="head",[Kind.Sentinel]="weapon",[Kind.Aegis]="weapon",
            [Kind.PhotonArray]="weapon",[Kind.Radar]="beacon",[Kind.StormConduit]="electrode",[Kind.MissileSilo]="well",[Kind.SignalSpire]="emitter",
            [Kind.Base]="core",[Kind.ChronoChamber]="core",[Kind.FieldEmitter]="core"};
        foreach(var faction in Factions.Playable)
        foreach(var kind in new[]{Kind.Factory,Kind.Barracks,Kind.Refinery,Kind.PowerPlant,Kind.DroneBay}.Concat(anchored.Keys))
        {
            if(!FactionRoster.Get(faction,kind).Available)continue;
            string path=$"res://Assets/Factions/{faction}/{kind}/shaped-v1.json";
            if(!FileAccess.FileExists(path)){check(false,$"{faction} {kind}: shaped building art metadata exists");continue;}
            using var metadata=JsonDocument.Parse(FileAccess.GetFileAsString(path));
            var cells=metadata.RootElement.GetProperty("footprint").EnumerateArray().Select(c=>new Vector2I(c[0].GetInt32(),c[1].GetInt32())).ToHashSet();
            check(cells.SetEquals(Content.ShapedFootprint(kind)),$"{faction} {kind}: the rendered building covers exactly the rule footprint");
            var size=metadata.RootElement.GetProperty("logicalSize");var body=metadata.RootElement.GetProperty("bodyRect");
            var sprite=new Rect2(0,0,size[0].GetSingle(),size[1].GetSingle());
            var opaque=new Rect2(body[0].GetSingle(),body[1].GetSingle(),body[2].GetSingle(),body[3].GetSingle());
            check(opaque.HasArea()&&sprite.Encloses(opaque),$"{faction} {kind}: the opaque body lies inside the sprite");
            if(!anchored.TryGetValue(kind,out var anchorName))continue;
            // Live state is drawn at the recorded point, which must sit over the sprite rather than at a stale offset.
            var pivot=metadata.RootElement.GetProperty("groundPivot");
            bool hasAnchor=metadata.RootElement.TryGetProperty("anchors",out var anchors)&&anchors.TryGetProperty(anchorName,out _);
            check(hasAnchor,$"{faction} {kind}: the render records its {anchorName} point");
            if(hasAnchor)
            {
                var point=anchors.GetProperty(anchorName);
                var local=new Vector2(pivot[0].GetSingle()+point[0].GetSingle(),pivot[1].GetSingle()+point[1].GetSingle());
                check(sprite.HasPoint(local)&&point[1].GetSingle()<=0,$"{faction} {kind}: the {anchorName} point lies on the sprite, at or above the ground");
            }
            if(kind!=Kind.Turret)continue;
            string head=$"res://Assets/Factions/{faction}/Turret/Head/atlas-v1.json";
            if(!FileAccess.FileExists(head)){check(false,$"{faction}: the turret has a rendered head atlas");continue;}
            using var headMetadata=JsonDocument.Parse(FileAccess.GetFileAsString(head));
            int directions=headMetadata.RootElement.GetProperty("directions").GetInt32();
            var muzzles=headMetadata.RootElement.GetProperty("muzzleOffsets");
            check(directions>=32&&muzzles.GetArrayLength()==directions,$"{faction}: the turret head turns through {directions} headings, each with its muzzle");
            // Heading 0 is world +X (screen down-right), a quarter turn is world +Y (screen down-left).
            check(muzzles[0][0].GetSingle()>0&&muzzles[0][1].GetSingle()>0&&muzzles[directions/4][0].GetSingle()<0&&muzzles[directions/4][1].GetSingle()>0,
                $"{faction}: the turret head's muzzles follow the game heading");
        }
    }
}
