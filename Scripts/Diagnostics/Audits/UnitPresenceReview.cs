// UnitPresenceReview.cs — 检查战斗中单位轮廓与存在感。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditUnitPresence。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：检查战斗中单位轮廓与存在感；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditUnitPresence()
    {
        try
        {
            await WaitForWindowMode(Window.ModeEnum.Windowed);GetWindow().Size=new(1600,1000);
            await ToSignal(GetTree().CreateTimer(.5),SceneTreeTimer.SignalName.Timeout);
            running=true;paused=false;pauseWhenUnfocused=false;terrainComparisonCapture=true;
            menu.Visible=false;sidebar.Visible=true;selected.Clear();placing=null;
            void Reveal(){for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;terrainGeometry.Invalidate();ApplyResponsiveLayout();}
            void Frame(Vector2 point,float zoom){camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(point);}
            sim=new Simulation(1,Faction.Bastion,Faction.Veil){ComputerEnabled=false};sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();
            var center=new Vector2(sim.Width/2-7,sim.Height/2-7);
            for(int row=0;row<3;row++)for(int col=0;col<4;col++)
            {
                var unit=sim.Spawn(0,col%2==0?Kind.Infantry:Kind.Rocket,center+new Vector2(col*2-row*2,col*2+row*2));
                unit.Faction=Factions.Playable[row];unit.Facing=Vector2.FromAngle(col*Mathf.Pi/2);
            }
            Reveal();Frame(center+new Vector2(1,5),2.5f);
            foreach(bool atlas in new[]{false,true})
            {factionAircraftAtlasEnabled=atlas;using var shot=await TerrainShot();SaveTerrainShot(shot,atlas?"infantry-models-near":"infantry-procedural-before");}
            Frame(center+new Vector2(1,5),1);using(var shot=await TerrainShot())SaveTerrainShot(shot,"infantry-models-normal");
            sim=new Simulation(0,Faction.Bastion,Faction.Veil){ComputerEnabled=false};sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();
            center=new(sim.Width/2,sim.Height/2);
            var prism=sim.Spawn(0,Kind.PrismTank,center-Vector2.Right*3);sim.Order(prism,"hold",-1,prism.Position,"Review",true);
            foreach(var offset in new[]{new Vector2(1,0),new Vector2(1,2),new Vector2(1,-2)})
            {var enemy=sim.Spawn(1,Kind.Tank,center+offset);enemy.Cooldown=1000;sim.Order(enemy,"hold",-1,enemy.Position,"Review",true);}
            sim.Spawn(0,Kind.PhotonArray,center+new Vector2(-7,-5));sim.Spawn(0,Kind.Factory,center+new Vector2(-6,-2));
            sim.Teams[0].Credits=2000;sim.RefreshVision();
            for(int tick=0;tick<18;tick++)sim.Tick(1f/30);
            Reveal();Frame(center,2);selected.Add(prism.Id);using(var shot=await TerrainShot())SaveTerrainShot(shot,"prism-charging");
            for(int tick=0;tick<12&&!sim.Shots.Any(s=>s.SourceKind==Kind.PrismTank);tick++)sim.Tick(1f/30);
            if(sim.Shots.Count(s=>s.SourceKind==Kind.PrismTank)!=3)throw new Exception("Prism review lacks primary and branching beams");
            Reveal();using(var shot=await TerrainShot())SaveTerrainShot(shot,"prism-branching");
            selected.Clear();
            int map=Array.FindIndex(Maps.All,m=>m.Style==TerrainStyle.Highland);
            sim=new Simulation(map,Faction.Bastion,Faction.Veil){ComputerEnabled=false};sim.MutableUnits.RemoveAll(u=>!u.Building);
            var high=Enumerable.Range(0,sim.Width).SelectMany(x=>Enumerable.Range(0,sim.Height).Select(y=>new Vector2I(x,y)))
                .First(cell=>sim.ElevationAt(cell)>=2&&!sim.IsRamp(cell)&&sim.Terrain(cell));
            var highTank=sim.Spawn(0,Kind.Tank,high);Reveal();Frame(high,1.5f);selected.Add(highTank.Id);
            using(var shot=await TerrainShot())SaveTerrainShot(shot,"highland-standing");
            float lift=Project(highTank.Position).Y-UnitScreen(highTank).Y;
            if(lift<35*camera.Zoom||SurfaceUnproject(UnitScreen(highTank)).DistanceTo(highTank.Position)>.1f||!BattleHit(highTank,UnitScreen(highTank)))
                throw new Exception($"Raised ground projection failed: lift={lift}, inverseError={SurfaceUnproject(UnitScreen(highTank)).DistanceTo(highTank.Position)}, hit={BattleHit(highTank,UnitScreen(highTank))}");
            int rampJoins=0;
            for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
            {
                var cell=new Vector2I(x,y);if(!sim.IsRamp(cell))continue;
                foreach(var direction in ShoreDirections)
                {
                    var next=cell+direction;
                    if(!sim.IsRamp(next)||sim.ElevationAt(next)!=sim.ElevationAt(cell)+1)continue;
                    var edge=(Vector2)cell+(Vector2)direction*.5f;
                    if(MathF.Abs(SurfaceHeightAtCell(cell,edge)-SurfaceHeightAtCell(next,edge))>.01f)
                        throw new Exception("Ramp surface has a discontinuity at "+cell);
                    rampJoins++;
                }
            }
            if(rampJoins==0)throw new Exception("Missing authored ramp joins");
            GD.Print("UNIT_PRESENCE_REVIEW_OK original infantry atlases, prism charge and two branches, high-ground lift and picking");
            QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr("UNIT_PRESENCE_REVIEW_FAILED "+error);QuitWithAudio(1);}
    }
}
