// RotationRenderAudit.cs — 在旋转视角下检查单位和地形表现。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditRotationRendering。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：在旋转视角下检查单位和地形表现；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditRotationRendering(Func<string,Task> capture)
    {
        metrics.missingBodyRenderers=new();
        sim=new Simulation(2){ComputerEnabled=false,Time=100};
        sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();selected.Clear();model=RulesOnlyModel;
        var roster=Content.Troops.Concat(new[]{Kind.Turret,Kind.Sentinel,Kind.PhotonArray,Kind.Aegis}).ToArray();
        var actors=new System.Collections.Generic.List<Unit>();int index=0;
        foreach(int team in new[]{0,1})foreach(var kind in roster)
        {
            var unit=sim.Spawn(team,kind,new Vector2(6+index%6*4,5+index/6*4));index++;
            if(kind==Kind.Harvester)unit.Cargo=160;
            actors.Add(unit);
        }
        for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
        camera.Zoom=1.5f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new(17,13));
        lastEvent="ROTATION REVIEW / all mobile roles and procedural defenses / both teams";
        async Task Heading(float angle)
        {
            foreach(var unit in actors)unit.Facing=Vector2.FromAngle(angle);
            QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            if(metrics.missingBodyRenderers.Count>0)
                throw new Exception("Missing unit body render dispatch: "+string.Join(", ",metrics.missingBodyRenderers));
        }
        await Heading(0);await capture("rotation-zero");
        for(int degree=0;degree<360;degree++)await Heading(Mathf.DegToRad(degree));
        // Exact edge-on turret walls plus small neighborhoods. Integer-degree
        // sweeps alone miss most of these six-sided prism alignments.
        Vector2[] rim={new(-9,-6),new(7,-6),new(12,0),new(7,6),new(-9,6),new(-12,0)};
        int critical=0;
        foreach(float zoom in new[]{.4f,.8f,1.6f,2.5f})
        {
            camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new(17,13));
            for(int i=0;i<rim.Length;i++)
            {
                var edge=rim[(i+1)%rim.Length]-rim[i];
                float angle=Mathf.Atan2(edge.X-edge.Y,edge.X+edge.Y);
                foreach(float turn in new[]{0f,Mathf.Pi})foreach(float epsilon in new[]{-.0001f,-.00001f,0f,.00001f,.0001f})
                {await Heading(angle+turn+epsilon);critical++;}
            }
        }
        camera.Zoom=1.5f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new(17,13));
        await Heading(Mathf.Pi/4);await capture("rotation-diagonal");
        // The full roster extends beyond a small window. Isolate strike aircraft
        // so their appearance is inspectable, not just present in the actor list.
        sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base&&!new[]{Kind.Skyhammer,Kind.Marauder,Kind.Lifter}.Contains(u.Kind));
        var aircraft=sim.Units.Where(u=>!u.Building).ToArray();
        for(int i=0;i<aircraft.Length;i++)
        {
            aircraft[i].Position=new Vector2(13+i%3*3,11+i/3*4);
            aircraft[i].PassUntil=sim.Time+10;
        }
        camera.Zoom=2.5f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new(16,13));
        for(int turn=0;turn<4;turn++)
        {await Heading(turn*Mathf.Pi/2);await capture($"strike-air-heading-{turn}");}
        foreach(var transport in aircraft.Where(u=>u.Kind==Kind.Lifter))
        {
            var troops=Enumerable.Range(0,4).Select(_=>sim.Spawn(transport.Team,Kind.Infantry,transport.Position)).ToArray();
            if(!sim.LoadTransport(transport.Team,transport,troops,out var reason))
                throw new Exception("Loaded transport render setup failed: "+reason);
        }
        for(int turn=0;turn<4;turn++)
        {await Heading(turn*Mathf.Pi/2);await capture($"strike-air-loaded-{turn}");}
        // Isolated support/defense sheet keeps both teams visible in small windows.
        sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);actors.Clear();
        var reviewKinds=new[]{Kind.Infantry,Kind.Rocket,Kind.Turret,Kind.Sentinel,Kind.PhotonArray,Kind.Aegis};
        for(int team=0;team<2;team++)for(int role=0;role<reviewKinds.Length;role++)
        {
            var actor=sim.Spawn(team,reviewKinds[role],new Vector2(12+role*2,9+team*4));
            actors.Add(actor);
        }
        camera.Zoom=1.8f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new(17,11));
        for(int turn=0;turn<4;turn++)
        {await Heading(turn*Mathf.Pi/2);await capture($"infantry-defense-heading-{turn}");}
        sim=new Simulation(3,expandedMap:true){ComputerEnabled=false};
        sim.MutableUnits.RemoveAll(u=>!u.Building);selected.Clear();
        var airKinds=new[]{Kind.Wisp,Kind.Hornet,Kind.Kestrel,Kind.Skyhammer,Kind.Marauder,Kind.Lifter};
        var formation=Enumerable.Range(0,64).Select(i=>sim.Spawn(0,airKinds[i%6],new Vector2(35+i%8*1.25f,20+i/8*1.25f))).ToArray();
        var slots=sim.FormationSlots(formation,new Vector2(48,30));
        foreach(var actor in formation)sim.Order(actor,"move",-1,slots[actor.Id],"Player formation review",true);
        for(int tick=0;tick<1200;tick++)sim.Tick(1f/30);
        if(formation.Any(u=>u.Path.Count>0||u.Position.DistanceTo(slots[u.Id])>=.35f))
            throw new Exception("Native formation review did not arrive through actual movement");
        foreach(var actor in formation)selected.Add(actor.Id);
        foreach(float zoom in new[]{1f,1.8f})
        {
            camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new(48,30));
            await capture($"air-formation-{zoom:F1}");
        }
        GD.Print("AIR_FORMATION_RENDER_OK 64 aircraft, six roles, actual formation movement, selected at two zooms");
        GD.Print($"ROTATION_RENDER_OK roles={roster.Length} teams=2 headings=360 criticalViews={critical}; actual rendered coverage, check engine log for errors");
    }
}
