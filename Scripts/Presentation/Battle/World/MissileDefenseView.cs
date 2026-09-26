// MissileDefenseView.cs — 绘制反导拦截事件。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawInterceptions。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：绘制反导拦截事件；与同名 partial 类型共享状态。
public partial class Main
{
    // Reuse the flight renderer at the captured impact time, not the current frame time.
    private Vector2 InterceptionImpact(Interception hit)=>CruiseProjectilePoint(hit.Missile,hit.Progress);
    private void DrawInterceptions()
    {
        foreach(var hit in sim.Interceptions.Where(h=>ViewerVisible(h.From)&&ViewerVisible(h.To)))
        {
            float fade=1-(sim.Time-hit.At)/.3f;var a=SurfacePoint(hit.From)+BuildingWeaponOffset(Kind.Aegis,hit.SourceFaction,new Vector2(0,-40));var b=InterceptionImpact(hit);
            DrawLine(a,b,new Color(.4f,.9f,1,.35f*fade),7,true);DrawLine(a,b,new Color(.8f,1,1,fade),2,true);
            DrawArc(b,5+(1-fade)*16,0,Mathf.Tau,24,new Color(.7f,1,1,fade),2,true);
        }
    }
}
