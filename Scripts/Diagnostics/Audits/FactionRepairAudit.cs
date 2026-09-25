// FactionRepairAudit.cs — 检查维修车素材与实际维修活动。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditRepairAtlas、AuditRepairActivity。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：检查维修车素材与实际维修活动；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditRepairAtlas()
    {
        sim=new Simulation(participants:sim.Participants){ComputerEnabled=false};
        sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();sim.Ores.Clear();selected.Clear();
        for(int owner=0;owner<3;owner++)
        for(int direction=0;direction<16;direction++)
        {
            int column=direction%8,row=owner*2+direction/8;
            var rover=sim.Spawn(owner,Kind.Medic,new(18+column*2+row*3,36-column*2+row*3));
            rover.Facing=Vector2.FromAngle(direction*Mathf.Tau/16);
        }
        sim.RefreshVision();terrainGeometry.Invalidate();
        camera.Zoom=1;camera.Offset=Vector2.Zero;var center=Project(new Vector2(32.5f,36.5f));
        int samples=0;
        foreach(float zoom in new[]{.85f,1.4f})
        {
            camera.Zoom=zoom;camera.Offset=battleCenter-center*zoom;
            ulong hash=sim.WorldHash();
            foreach(var rover in sim.Units.Where(u=>u.Kind==Kind.Medic))
            {
                var atlas=factionRepairAtlases[rover.Faction];using var mask=atlas.Body.GetImage();
                int frame=TankDirectionIndex(rover.Facing,atlas.Directions);
                for(int y=4;y<atlas.Frame;y+=8)for(int x=4;x<atlas.Frame;x+=8)
                {
                    bool solid=mask.GetPixel(frame%atlas.Columns*atlas.Frame+x,frame/atlas.Columns*atlas.Frame+y).A>=.15f;
                    var point=UnitScreen(rover)+(new Vector2(x+.1f,y+.1f)/atlas.Frame-Vector2.One*.5f)*atlas.LogicalSize*zoom;
                    if(FactionRepairHit(rover,point)!=solid)throw new Exception("Repair atlas alpha mismatch");
                    if(solid&&PickBattleUnit(new[]{rover},point)!=rover)throw new Exception("Repair atlas visible pixel cannot be selected");
                    samples++;
                }
            }
            using var shot=await TerrainShot();SaveTerrainShot(shot,zoom<1?"repair-atlas-normal":"repair-atlas-near");
            if(sim.WorldHash()!=hash)throw new Exception("Repair atlas rendering mutated simulation");
        }
        await AuditRepairActivity();
        GD.Print($"REPAIR_ATLAS_NATIVE_OK three factions, 16 headings, {samples} alpha samples, selection and simulation isolation");
    }
    private async Task AuditRepairActivity()
    {
        sim=new Simulation(participants:sim.Participants){ComputerEnabled=false,ParticipantRulesRevision=19};
        sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();selected.Clear();
        for(int owner=0;owner<3;owner++)
        {
            var location=new Vector2(20+owner*4,24-owner*4);
            var rover=sim.Spawn(owner,Kind.Medic,location);
            var patient=sim.Spawn(owner,Kind.Tank,location+new Vector2(1.7f,0));patient.Hp-=60;
            sim.Teams[owner].Credits=100;
            sim.Order(rover,"repair",patient.Id,patient.Position,"Repair visual audit",true);
        }
        foreach(var unit in sim.Units)unit.Cooldown=unit.Kind==Kind.Medic?0:100;
        sim.RefreshVision();var saved=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        camera.Zoom=1;camera.Offset=Vector2.Zero;var center=Project(new Vector2(24.5f,20));
        camera.Zoom=1.8f;camera.Offset=battleCenter-center*camera.Zoom;terrainGeometry.Invalidate();
        for(int tick=0;tick<18;tick++)
        {
            sim.Tick(1f/30);saved.Tick(1f/30);
            if(sim.WorldHash()!=saved.WorldHash())throw new Exception("Repair activity changed saved simulation");
            if(tick==0&&sim.Units.Where(u=>u.Kind==Kind.Medic).Any(u=>u.LastVisualRepairAt!=sim.Time))
                throw new Exception("Paid repair failed to trigger activity timestamp");
            if(tick is 0 or 7 or 17)
            {
                ulong hash=sim.WorldHash();using var shot=await TerrainShot();SaveTerrainShot(shot,$"repair-activity-{tick}");
                if(sim.WorldHash()!=hash)throw new Exception("Repair activity drawing modified simulation");
            }
        }
        if(sim.Units.Where(u=>u.Kind==Kind.Medic).Any(u=>sim.Time-u.LastVisualRepairAt<.5f))
            throw new Exception("Repair activity did not expire between paid cycles");
        GD.Print("REPAIR_ACTIVITY_NATIVE_OK three paid repairs, flash/sweep/ring, 18 saved ticks and expiry");
    }

}
