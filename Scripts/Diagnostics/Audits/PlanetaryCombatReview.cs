// PlanetaryCombatReview.cs — 构造行星地形中的战斗视觉审阅场景。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditPlanetaryCombatReview。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：构造行星地形中的战斗视觉审阅场景；与同名 partial 类型共享状态。
public partial class Main
{
    // A continuous native visual workload on the actual battle map. Its orders and weapons use Simulation;
    // the paired reinforcements merely keep a thirty-second review from ending before the camera sees combat.
    private async Task AuditPlanetaryCombatReview(int mapIndex,bool shortReview,Func<string,Task> capture)
    {
        sim=new Simulation(mapIndex,Faction.Bastion,mapIndex==5?Faction.Veil:Faction.Resonance){ComputerEnabled=false};
        sim.MutableUnits.RemoveAll(u=>!u.Building);selected.Clear();
        terrainGeometry.Invalidate();RefreshTerrainStyle();
        var center=mapIndex==5?new Vector2(47.5f,28):new Vector2(47.5f,35.5f);
        camera.Zoom=mapIndex==5?1f:1.15f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(center);
        Vector2 Open(Vector2 preferred)
        {
            var cells=from x in Enumerable.Range(Math.Max(0,(int)preferred.X-6),Math.Min(sim.Width,(int)preferred.X+7)-Math.Max(0,(int)preferred.X-6))
                      from y in Enumerable.Range(Math.Max(0,(int)preferred.Y-6),Math.Min(sim.Height,(int)preferred.Y+7)-Math.Max(0,(int)preferred.Y-6))
                      let point=new Vector2(x,y)
                      where sim.Terrain(new Vector2I(x,y))&&sim.Units.All(u=>!u.Alive||u.Building||u.Airborne||u.Position.DistanceSquaredTo(point)>1.5f)
                      orderby point.DistanceSquaredTo(preferred) select point;
            return cells.First();
        }
        void Reveal()
        {
            for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)
                sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
        }
        void Reinforce(int wave)
        {
            for(int team=0;team<2;team++)
            {
                float x=center.X+(team==0?-4.5f:4.5f),y=center.Y+(wave%2==0?-2:2);
                int ground=wave==0?6:3;
                for(int i=0;i<ground;i++)
                {
                    var kind=i< (wave==0?4:2)?Kind.Tank:Kind.Infantry;
                    var unit=sim.Spawn(team,kind,Open(new Vector2(x+(team==0?-i%2:i%2),y+i/2)));
                    sim.Order(unit,"advance",-1,center+new Vector2(team==0?6:-6,0),"Planetary battle review",true);
                }
                if(wave==0)
                {
                    var air=sim.Spawn(team,Kind.Hornet,new Vector2(x,y-3));
                    sim.Order(air,"advance",-1,center+new Vector2(team==0?6:-6,0),"Planetary battle review",true);
                }
            }
            sim.RefreshVision();Reveal();
        }
        Reinforce(0);
        string slug=mapIndex==5?"tempest":"ashfall";
        await capture($"{slug}-combat-opening");
        int frames=shortReview?300:1800,shotFrames=0,maxShots=0;
        for(int frame=0;frame<frames;frame++)
        {
            if(frame is 600 or 1200)Reinforce(frame/600);
            if(frame%2==0)
            {
                sim.Tick(1f/30);Reveal();
                if(sim.Shots.Count>0){shotFrames++;maxShots=Math.Max(maxShots,sim.Shots.Count);}
            }
            QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            if(frame is 299 or 899 or 1499 or 1799)await capture($"{slug}-combat-{(frame+1)/60}s");
        }
        if(shotFrames==0)throw new Exception("Planetary review showed no actual weapon fire");
        GD.Print($"PLANETARY_COMBAT_REVIEW_OK map={sim.Map.Name} frames={frames} shotTicks={shotFrames} maxSimultaneousShots={maxShots} alive={sim.Units.Count(u=>u.Alive&&!u.Building)} zoom={camera.Zoom:F2}");
    }
}
