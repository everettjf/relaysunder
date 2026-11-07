// FactionHarvesterAudit.cs — 检查矿车图集和采矿循环的表现。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditHarvesterAtlas、AuditHarvesterCycle。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：检查矿车图集和采矿循环的表现；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditHarvesterAtlas()
    {
        sim=new Simulation(participants:sim.Participants){ComputerEnabled=false};
        sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();sim.Ores.Clear();selected.Clear();
        for(int owner=0;owner<3;owner++)
        for(int direction=0;direction<16;direction++)
        {
            int column=direction%8,row=owner*2+direction/8;
            var rover=sim.Spawn(owner,Kind.Harvester,new(18+column*2+row*3,36-column*2+row*3));
            rover.Facing=Vector2.FromAngle(direction*Mathf.Tau/16);
        }
        foreach(var unit in sim.Units.Where(u=>u.Kind==Kind.Harvester))unit.Cargo=unit.Id%3*80;
        sim.RefreshVision();terrainGeometry.Invalidate();
        camera.Zoom=1;camera.Offset=Vector2.Zero;var center=Project(new Vector2(32.5f,36.5f));
        int samples=0;
        foreach(float zoom in new[]{.85f,1.4f})
        {
            camera.Zoom=zoom;camera.Offset=battleCenter-center*zoom;
            ulong hash=sim.WorldHash();
            foreach(var rover in sim.Units.Where(u=>u.Kind==Kind.Harvester))
            {
                var atlas=factionHarvesterAtlases[rover.Faction];using var mask=ArtImages.AlphaMask(atlas.Body);
                int frame=TankDirectionIndex(rover.Facing,atlas.Directions);
                for(int y=4;y<atlas.Frame;y+=8)for(int x=4;x<atlas.Frame;x+=8)
                {
                    bool solid=mask.GetPixel(frame%atlas.Columns*atlas.Frame+x,frame/atlas.Columns*atlas.Frame+y).A>=.15f;
                    var point=UnitScreen(rover)+(new Vector2(x+.1f,y+.1f)/atlas.Frame-Vector2.One*.5f)*atlas.LogicalSize*zoom;
                    if(FactionHarvesterHit(rover,point)!=solid)throw new Exception("Harvester atlas alpha mismatch");
                    if(solid&&PickBattleUnit(new[]{rover},point)!=rover)throw new Exception("Harvester atlas visible pixel cannot be selected");
                    samples++;
                }
            }
            using var shot=await TerrainShot();SaveTerrainShot(shot,zoom<1?"harvester-atlas-normal":"harvester-atlas-near");
            if(sim.WorldHash()!=hash)throw new Exception("Harvester atlas rendering mutated simulation");
        }

        await AuditHarvesterCycle();
        GD.Print($"HARVESTER_ATLAS_NATIVE_OK three factions, 16 headings, {samples} alpha samples, selection and simulation isolation");
    }
    private async Task AuditHarvesterCycle()
    {
        sim=new Simulation(participants:sim.Participants,adaptiveParticipantLayout:true){ComputerEnabled=false};
        sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();selected.Clear();
        var miners=new Unit[3];var deposits=new Ore[3];
        for(int owner=0;owner<3;owner++)
        {
            var point=new Vector2(26+owner*5,32-owner*5);
            var miner=sim.Spawn(owner,Kind.Harvester,point);miner.HarvestRadius=100;miners[owner]=miner;
            sim.Spawn(owner,Kind.Refinery,point-new Vector2(4,0));
            var ore=new Ore(sim.Ores.Max(o=>o.Id)+1,point+new Vector2(.6f,0)){Amount=160};sim.Ores.Add(ore);deposits[owner]=ore;
            sim.Order(miner,"harvest",ore.Id,ore.Position,"Player mining cycle",true);
        }
        sim.RefreshVision();var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        int[] earned=sim.Teams.Select(team=>team.Earned).ToArray();var starts=miners.Select(u=>u.Position).ToArray();
        bool[] extracted=new bool[3],delivered=new bool[3];bool miningShot=false,deliveryShot=false;int ticks=0;
        camera.Zoom=1;camera.Offset=Vector2.Zero;var center=Project(new Vector2(30,26));
        camera.Zoom=1.8f;camera.Offset=battleCenter-center*camera.Zoom;terrainGeometry.Invalidate();
        async Task CaptureCycle(string name)
        {
            ulong hash=sim.WorldHash();using var shot=await TerrainShot();SaveTerrainShot(shot,name);
            if(sim.WorldHash()!=hash)throw new Exception("Harvester activity mutated simulation");
        }
        for(;ticks<1500&&!delivered.All(value=>value);ticks++)
        {
            sim.Tick(1f/30);restored.Tick(1f/30);
            if(sim.WorldHash()!=restored.WorldHash())throw new Exception("Mining activity changed save determinism");
            for(int owner=0;owner<3;owner++)
            {
                var miner=miners[owner];
                if(miner.LastVisualHarvestAt==sim.Time)
                {
                    if(miner.Cargo<=0||deposits[owner].Amount>=160)throw new Exception("Mining feedback without extracted ore");
                    extracted[owner]=true;
                }
                if(miner.LastVisualDeliveryAt==sim.Time)
                {
                    if(miner.Cargo!=0||sim.Teams[owner].Earned-earned[owner]!=160||miner.Position.DistanceTo(starts[owner])<1)
                        throw new Exception("Delivery feedback without a complete transported cargo");
                    delivered[owner]=true;
                }
            }
            if(!miningShot&&extracted.All(value=>value)){await CaptureCycle("harvester-extraction");miningShot=true;}
            if(!deliveryShot&&delivered.Any(value=>value)){await CaptureCycle("harvester-delivery");deliveryShot=true;}
        }
        if(!extracted.All(value=>value)||!delivered.All(value=>value))throw new Exception("Three factions failed a natural mining and delivery cycle");
        foreach(var miner in miners)sim.Order(miner,"hold",-1,miner.Position,"End mining audit",true);
        for(int i=0;i<30;i++)sim.Tick(1f/30);
        if(miners.Any(u=>sim.Time-u.LastVisualHarvestAt<.8f||sim.Time-u.LastVisualDeliveryAt<.7f))throw new Exception("Mining feedback failed to expire");
        await CaptureCycle("harvester-cycle-idle");
        GD.Print($"HARVESTER_CYCLE_NATIVE_OK three actual 160-credit deliveries, movement, feedback, expiry and {ticks} saved ticks");
    }
}
