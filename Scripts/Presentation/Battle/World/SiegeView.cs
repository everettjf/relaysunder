// SiegeView.cs — 连接攻城演练界面并绘制炮击警告。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：UpdateSiegeDrill、StartSiegeDrill、DrawSiegeWarnings。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：连接攻城演练界面并绘制炮击警告；与同名 partial 类型共享状态。
public partial class Main
{
    private bool drillMode;
    private SiegeTrainingScenario? siegeScenario;
    // Immutable angular offsets and game-thread scratch. DrawPolyline copies submitted
    // vertices, so every warning can reuse the buffer without retaining stale terrain/camera data.
    private static readonly Vector2[] siegeWarningOffsets=Enumerable.Range(0,33)
        .Select(i=>Vector2.FromAngle(i*Mathf.Tau/32)*.85f).ToArray();
    private readonly Vector2[] siegeWarningVertices=new Vector2[33];
    private void UpdateSiegeDrill()
    {
        if(drillMode)siegeScenario?.Advance();
    }
    private void StartSiegeDrill()
    {
        if(models.ItemCount==0){connection.Text=Loc.T("Connect a local model before starting a drill.");return;}
        // The drill lays out its own small legacy map, so it forces one the way the naval drill does: using the
        // selected map's index would index past the legacy set and throw on any of the large battlefields.
        int previousMap=mapChoice.Selected;mapChoice.Select(0);StartMatch();mapChoice.Select(previousMap);
        siegeScenario=new SiegeTrainingScenario(sim.Teams[0].Faction,sim.Teams[1].Faction);
        sim=siegeScenario.World;
        RefreshTerrainStyle();ResetBattleCamera();drillMode=true;nextDecision=float.PositiveInfinity;
        selection.ClearTargets();selected.Add(siegeScenario.TankId);
        status="TRAINING / scripted firing exercise";
        lastEvent=Loc.T("DRILL: Right-click to leave an INCOMING ring. Approach within 2.5 tiles to stop siege fire.");
    }
    private void DrawSiegeWarnings()
    {
        DrawCruiseMissiles();
        DrawSiegeProjectiles();
        foreach(var shell in sim.Shells.Where(s=>!s.Warhead&&ViewerVisible(s.To)))
        {
            var p=SurfacePoint(shell.To);float remaining=System.Math.Clamp((shell.Impact-sim.Time)/System.Math.Max(.001f,shell.Impact-shell.Fired),0,1);
            var color=shell.Team==LocalOwner?new Color("f5d68a"):new Color("ff756d");
            for(int i=0;i<siegeWarningVertices.Length;i++)
                siegeWarningVertices[i]=SurfacePoint(shell.To+siegeWarningOffsets[i]);
            DrawPolyline(siegeWarningVertices,new Color(color,.92f),1.8f,true);
            // A small clock keeps timing readable without a second large circle
            // obscuring the troops inside the projected impact perimeter.
            var clock=p+new Vector2(0,-7);
            DrawArc(clock,4f,-Mathf.Pi/2,-Mathf.Pi/2+Mathf.Tau*remaining,24,color,1.8f,true);
            if(shell.CruiseMissile||shell.Team!=LocalOwner)
                WorldLabel(p+new Vector2(0,-42),Loc.T(shell.CruiseMissile?"MISSILE INBOUND":"INCOMING"),14,color,p,true);
        }
    }
}
