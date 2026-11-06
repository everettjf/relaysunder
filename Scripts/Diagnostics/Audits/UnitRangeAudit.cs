// UnitRangeAudit.cs — 兵种靶场：每个作战单位对各类目标在多种地表上实际开火，截取命中三相并检查开火、伤害与命中材质。
// 学习顺序：Scripts/Presentation/Rendering/ImpactMaterials.cs → WeaponFeedback.cs → 当前审计。
// 使用：--unit-range-audit [--capture-dir=<目录>] [--unit-range-quick]；需要原生窗口（不能无头），游戏线程手动按 30 Hz 步进，不连接外部模型。
// 输出：每个地表与阵营一张阵容图、一张"案例 × 三相"拼图（行序见同目录 index.md）和逐帧裁剪；失败时列出没有开火、没有伤害或命中材质不符的案例。
// 自动截图只证明画面产出与规则事件发生，观感仍需人工看图验收。
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace SignalFront;
public partial class Main
{
    /// <summary>One range case: who fires, at what, from how far, and what the impact must be classified as.</summary>
    private sealed record RangeCase(Kind Shooter,Kind Target,float Distance,ImpactMaterial? Expect,bool Heal=false,bool Naval=false,bool GroundFire=false);
    // Every armed unit and defence against each class of target it is meant to fight. Unarmed units (Engineer,
    // Harvester, Wisp, Lifter) appear in the roster capture only; Aegis intercepts missiles and is covered by the
    // superweapon and missile audits.
    private static readonly RangeCase[] RangeCases=
    {
        new(Kind.Infantry,Kind.Infantry,3,ImpactMaterial.Infantry),
        new(Kind.Infantry,Kind.Tank,3,ImpactMaterial.Armor),
        new(Kind.Infantry,Kind.Barracks,3.5f,ImpactMaterial.Structure),
        new(Kind.Rocket,Kind.Tank,3.5f,ImpactMaterial.Armor),
        new(Kind.Rocket,Kind.Barracks,4,ImpactMaterial.Structure),
        new(Kind.Tank,Kind.Tank,3.5f,ImpactMaterial.Armor),
        new(Kind.Tank,Kind.Infantry,3.5f,ImpactMaterial.Infantry),
        new(Kind.Tank,Kind.PowerPlant,4,ImpactMaterial.Structure),
        new(Kind.PrismTank,Kind.Tank,4,ImpactMaterial.Armor),
        new(Kind.Artillery,Kind.Barracks,7,ImpactMaterial.Structure),
        new(Kind.Artillery,Kind.Tank,7,ImpactMaterial.Armor),
        // Force-fire at open ground (only siege units may): dust in the map's colour, the shell fireball and a
        // scorch mark. The target
        // kind is only a bystander parked out of the blast so the case still has something to hold.
        new(Kind.Artillery,Kind.Infantry,7,ImpactMaterial.Ground,GroundFire:true),
        new(Kind.Atlas,Kind.Factory,7,ImpactMaterial.Structure),
        new(Kind.Medic,Kind.Tank,2,null,Heal:true),
        new(Kind.Hornet,Kind.Tank,3,ImpactMaterial.Armor),
        new(Kind.Hornet,Kind.Infantry,3,ImpactMaterial.Infantry),
        new(Kind.Marauder,Kind.Tank,4,ImpactMaterial.Armor),
        new(Kind.Skyhammer,Kind.Barracks,6,ImpactMaterial.Structure),
        new(Kind.Kestrel,Kind.Hornet,4,ImpactMaterial.Air),
        new(Kind.Tidebreaker,Kind.PowerPlant,4,ImpactMaterial.Structure,Naval:true),
        new(Kind.Turret,Kind.Tank,3.5f,ImpactMaterial.Armor),
        new(Kind.Sentinel,Kind.Hornet,3.5f,ImpactMaterial.Air),
        new(Kind.PhotonArray,Kind.Tank,4,ImpactMaterial.Armor),
    };
    private static readonly float[] RangePhases={.05f,.22f,.55f};
    private const int RangeCropWidth=560,RangeCropHeight=340,RangeCellWidth=280,RangeCellHeight=170;
    private async Task AuditUnitRange()
    {
        try
        {
            if(DisplayServer.GetName()=="headless")throw new Exception("Unit range audit needs a native renderer");
            var args=OS.GetCmdlineUserArgs();bool quick=args.Contains("--unit-range-quick");
            string folder=ProjectSettings.GlobalizePath(args.FirstOrDefault(a=>a.StartsWith("--capture-dir="))?["--capture-dir=".Length..]??"res://.build-cache/unit-range");
            Directory.CreateDirectory(folder);
            SetProcess(false);running=true;paused=false;pauseWhenUnfocused=false;terrainComparisonCapture=true;reduceEnvironmentMotion=false;
            menu.Visible=false;sidebar.Visible=true;selected.Clear();placing=null;
            await WaitForWindowMode(Window.ModeEnum.Windowed);
            GetWindow().ContentScaleSize=new(1280,800);GetWindow().ContentScaleFactor=1;
            await SettleWindowSize(new(1280,800));
            var surfaces=quick?new[]{TerrainStyle.Basin}:new[]{TerrainStyle.Basin,TerrainStyle.Snow,TerrainStyle.Desert,TerrainStyle.Volcanic};
            var failures=new List<string>();var index=new StringBuilder("# Unit range captures\n\nEach sheet row is one case; columns are 0.05 s, 0.22 s and 0.55 s after the first shot.\n");
            int cases=0,frames=0;
            foreach(var style in surfaces)
            {
                int map=Enumerable.Range(0,WorldAtlas.FirstIndex).Where(i=>Maps.All[i].Style==style).DefaultIfEmpty(Array.FindIndex(Maps.All,m=>m.Style==style)).First();
                if(map<0)throw new Exception("No map with style "+style);
                // Every faction on the grass baseline; the other surfaces repeat one faction so the material and
                // dust colours can be compared without tripling the run.
                var factions=style==TerrainStyle.Basin&&!quick?Factions.Playable.ToArray():new[]{Faction.Bastion};
                foreach(var faction in factions)
                {
                    string label=$"{style}-{faction}".ToLowerInvariant();
                    await CaptureRoster(map,faction,Path.Combine(folder,$"roster-{label}.png"));frames++;
                    var rows=new List<Image>();
                    index.Append($"\n## sheet-{label}.png\n\n");
                    foreach(var rangeCase in RangeCases)
                    {
                        if(Content.Get(rangeCase.Shooter).Owner is {} owner&&owner!=faction)continue;
                        var (row,failure)=await RunRangeCase(map,faction,rangeCase,folder,label);
                        cases++;frames+=RangePhases.Length;
                        index.Append($"{rows.Count+1}. {rangeCase.Shooter} → {(rangeCase.GroundFire?"ground":rangeCase.Target.ToString())}{(failure==null?"":" — FAILED: "+failure)}\n");
                        if(failure!=null)failures.Add($"{label} {rangeCase.Shooter}->{rangeCase.Target}: {failure}");
                        rows.Add(row);
                    }
                    var sheet=Image.CreateEmpty(RangeCellWidth*RangePhases.Length,RangeCellHeight*rows.Count,false,Image.Format.Rgba8);
                    for(int r=0;r<rows.Count;r++)sheet.BlitRect(rows[r],new Rect2I(0,0,rows[r].GetWidth(),rows[r].GetHeight()),new Vector2I(0,r*RangeCellHeight));
                    if(sheet.SavePng(Path.Combine(folder,$"sheet-{label}.png"))!=Error.Ok)throw new Exception("Could not save sheet "+label);
                    foreach(var row in rows)row.Dispose();
                }
            }
            File.WriteAllText(Path.Combine(folder,"index.md"),index.ToString());
            GD.Print($"UNIT_RANGE_SUMMARY cases={cases} frames={frames} failures={failures.Count} folder={folder}");
            if(failures.Count>0)throw new Exception("Unit range failures:\n"+string.Join("\n",failures));
            GD.Print($"UNIT_RANGE_OK {cases} cases fired, damaged or healed, and classified their impact on {surfaces.Length} surfaces");
            QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr("UNIT_RANGE_FAILED "+error);QuitWithAudio(1);}
    }
    private Simulation RangeWorld(int map,Faction faction)
    {
        var enemy=faction==Faction.Veil?Faction.Bastion:Faction.Veil;
        var world=new Simulation(map,faction,enemy){ComputerEnabled=false,ModernControls=true};
        world.MutableUnits.Clear();world.Rocks.Clear();world.Water.Clear();Array.Clear(world.Elevation);
        world.Spawn(0,Kind.Base,new(3,3));world.Spawn(1,Kind.Base,new(world.Width-4,world.Height-4));
        for(int i=0;i<3;i++){world.Spawn(0,Kind.PowerPlant,new(7+i*3,3));world.Spawn(1,Kind.PowerPlant,new(world.Width-8-i*3,world.Height-4));}
        return world;
    }
    private void RangeReveal()
    {
        for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
        terrainGeometry.Invalidate();ApplyResponsiveLayout();
    }
    // The simulation recomputes vision every tick; a siege shell lands beyond its own sight and would be hidden by
    // fog exactly as in play. The range shows every impact, so team 0 keeps full sight between ticks.
    private void RangeKeepVisible(){for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[0,x,y]=true;}
    private void RangeFrame(Vector2 point,float zoom){camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(point);}
    private async Task<Image> RangeCapture()
    {
        UpdateEconomyUI();QueueRedraw();
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        var image=GetViewport().GetTexture().GetImage();image.Convert(Image.Format.Rgba8);return image;
    }
    // Every unit of one faction standing on one surface, for an appearance check at playing zoom.
    private async Task CaptureRoster(int map,Faction faction,string path)
    {
        sim=RangeWorld(map,faction);
        var center=new Vector2(sim.Width/2f,sim.Height/2f);
        var troops=Content.Troops.Where(k=>Content.Get(k).Owner is not {} owner||owner==faction).ToArray();
        for(int i=0;i<troops.Length;i++)
        {
            var at=center+new Vector2(i%6*3-7.5f,i/6*3-4);
            if(troops[i]==Kind.Tidebreaker)
            {
                at=center+new Vector2(11,-3);
                for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++)sim.Water.Add(new Vector2I((int)at.X+x,(int)at.Y+y));
            }
            var unit=sim.Spawn(0,troops[i],at);unit.Facing=Vector2.FromAngle(.6f);
            sim.Order(unit,"hold",-1,unit.Position,"Unit range roster",true);
        }
        var defences=new[]{Kind.Turret,Kind.Sentinel,Kind.PhotonArray,Kind.Aegis};
        for(int i=0;i<defences.Length;i++)sim.Spawn(0,defences[i],center+new Vector2(-12,-5+i*3f));
        sim.RefreshVision();RangeReveal();RangeFrame(center+new Vector2(0,1),1f);
        for(int i=0;i<3;i++)await RangeCapture();
        using var image=await RangeCapture();
        if(image.SavePng(path)!=Error.Ok)throw new Exception("Could not save roster "+path);
        GD.Print($"UNIT_RANGE_ROSTER {Path.GetFileName(path)} units={troops.Length} defences={defences.Length}");
    }
    private async Task<(Image Row,string? Failure)> RunRangeCase(int map,Faction faction,RangeCase rangeCase,string folder,string label)
    {
        sim=RangeWorld(map,faction);weaponFeedbackWorld=null;
        var center=new Vector2(MathF.Floor(sim.Width/2f)+.5f,MathF.Floor(sim.Height/2f)+.5f);
        var shooterAt=center-new Vector2(rangeCase.Distance/2,0);var targetAt=center+new Vector2(rangeCase.Distance/2,0);
        if(rangeCase.Naval)
            for(int x=-3;x<=1;x++)for(int y=-3;y<=3;y++)sim.Water.Add(new Vector2I((int)shooterAt.X+x,(int)shooterAt.Y+y));
        var shooter=sim.Spawn(0,rangeCase.Shooter,shooterAt);
        var target=sim.Spawn(rangeCase.Heal?0:1,rangeCase.Target,rangeCase.GroundFire?targetAt+new Vector2(0,6):targetAt);
        target.Cooldown=1000;
        if(!target.Building)sim.Order(target,"hold",-1,target.Position,"Unit range target",true);
        // Repairs cost credits; the generic repair shot carries no source kind, the faction variants do.
        if(rangeCase.Heal){target.Hp=target.MaxHp*.4f;sim.Teams[0].Credits=5000;}
        sim.RefreshVision();RangeReveal();
        if(rangeCase.Heal)sim.Order(shooter,"repair",target.Id,target.Position,"Unit range repair",true);
        else if(rangeCase.GroundFire)
            new BattleSession{World=sim}.Orders.Issue(0,new HashSet<int>{shooter.Id},targetAt,-1,-1,false,false,false,forceFire:true);
        else if(!shooter.Building)
            new BattleSession{World=sim}.Orders.Issue(0,new HashSet<int>{shooter.Id},target.Position,target.Id,-1,false,false,false);
        RangeReveal();RangeFrame(center,2);
        float hpBefore=target.Hp,lastHp=target.Hp;bool affected=false;Shot? first=null;
        // Damage or repair seen on any tick; a struck target is topped up so it survives every phase.
        void Track()
        {
            RangeKeepVisible();
            if(rangeCase.Heal?target.Hp>lastHp+1e-3f:target.Hp<lastHp-1e-3f)affected=true;
            if(!rangeCase.Heal&&target.Hp<target.MaxHp*.35f)target.Hp=target.MaxHp*.8f;
            lastHp=target.Hp;
        }
        // Up to 30 seconds for the shooter to close, turn, charge and fire; the target never dies, so a long
        // approach (strike fighter passes, artillery set-up) still ends in a visible hit.
        for(int tick=0;tick<900&&first==null;tick++)
        {
            sim.Tick(1f/30);Track();
            first=sim.Shots.FirstOrDefault(s=>rangeCase.Heal?s.Heal&&s.SourceKind is null or Kind.Medic:s.SourceKind==rangeCase.Shooter&&!s.Heal);
        }
        var row=Image.CreateEmpty(RangeCellWidth*RangePhases.Length,RangeCellHeight,false,Image.Format.Rgba8);
        if(first==null)return (row,$"no {(rangeCase.Heal?"repair":"shot")} within 30 s (shooter at {shooter.Position}, target hp {target.Hp:F0}/{target.MaxHp:F0})");
        string? failure=null;
        if(!rangeCase.Heal&&rangeCase.Expect is {} expect&&ClassifyImpact(sim,first) is var material&&material!=expect)
            failure=$"impact classified {material}, expected {expect}";
        int phase=0;
        var focus=(first.From+first.To)/2;RangeFrame(focus,2);
        // Draw every tick from here on, so the visual cache sees each shot while the simulation still lists it.
        for(int tick=0;tick<60&&phase<RangePhases.Length;tick++)
        {
            using var image=await RangeCapture();
            if(sim.Time-first.At>=RangePhases[phase])
            {
                var origin=(Vector2I)Project(focus)-new Vector2I(RangeCropWidth/2,RangeCropHeight/2);
                origin=new Vector2I(Math.Clamp(origin.X,0,image.GetWidth()-RangeCropWidth),Math.Clamp(origin.Y,0,image.GetHeight()-RangeCropHeight));
                using var crop=image.GetRegion(new Rect2I(origin,new Vector2I(RangeCropWidth,RangeCropHeight)));
                crop.SavePng(Path.Combine(folder,$"{label}-{rangeCase.Shooter}-{(rangeCase.GroundFire?"ground":rangeCase.Target.ToString())}-{(int)(RangePhases[phase]*1000)}.png".ToLowerInvariant()));
                crop.Resize(RangeCellWidth,RangeCellHeight,Image.Interpolation.Bilinear);
                row.BlitRect(crop,new Rect2I(0,0,RangeCellWidth,RangeCellHeight),new Vector2I(phase*RangeCellWidth,0));
                phase++;
            }
            sim.Tick(1f/30);Track();
        }
        if(phase<RangePhases.Length)failure??="phases not captured";
        if(!affected&&!rangeCase.GroundFire)failure??=rangeCase.Heal?"repair did not raise target health":"target took no damage";
        GD.Print($"UNIT_RANGE_CASE {label} {rangeCase.Shooter}->{rangeCase.Target} firstShot={first.At:F2}s material={(rangeCase.Heal?"heal":ClassifyImpact(sim,first).ToString())} hp={hpBefore:F0}->{target.Hp:F0} {(failure==null?"ok":"FAILED "+failure)}");
        return (row,failure);
    }
}
