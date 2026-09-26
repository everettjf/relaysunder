// SiegeProjectileDrawing.cs — 绘制攻城弹道中的飞行炮弹。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawSiegeProjectiles。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
// 本分文件负责：绘制攻城弹道中的飞行炮弹；与同名 partial 类型共享状态。
public partial class Main
{
    // Ballistic endpoints follow the ground at launch/impact. Interpolate their
    // heights through flight rather than snapping the projectile to intervening hills.
    private Vector2 SiegeProjectilePoint(Shell shell,float progress)
    {
        var muzzle=FactionSiegeMuzzle(shell.To-shell.From,shell.SourceFaction??sim.Teams[shell.Team].Faction);
        return SurfacePoint(shell.From).Lerp(SurfacePoint(shell.To),progress)+muzzle*(1-progress)-new Vector2(0,Mathf.Sin(progress*Mathf.Pi)*48);
    }
    private void DrawSiegeProjectiles()
    {
        foreach(var shell in sim.Shells)
        {
            if(shell.CruiseMissile||sim.Time<shell.Fired||sim.Time>=shell.Impact)continue;
            float duration=Mathf.Max(.001f,shell.Impact-shell.Fired);
            float progress=Mathf.Clamp((sim.Time-shell.Fired)/duration,0,1);
            var world=shell.From.Lerp(shell.To,progress);
            // Clip projectile and trail to current player knowledge independently.
            if(!ViewerVisible(world))continue;
            Vector2 At(float t)=>SiegeProjectilePoint(shell,t);
            var tip=At(progress);
            float previous=Mathf.Max(0,progress-.035f);
            if(ViewerVisible(shell.From.Lerp(shell.To,previous)))
                DrawLine(At(previous),tip,new Color(1,.72f,.3f,.65f),2,true);
            DrawCircle(tip,2.2f,new Color("fff1cf"));
            float age=sim.Time-shell.Fired;
            if(age<.12f&&ViewerVisible(shell.From))
            {
                var origin=At(0);float fade=1-age/.12f;
                DrawCircle(origin,7*fade,new Color(1,.65f,.22f,.22f*fade));
                DrawCircle(origin,3*fade,new Color(1,.94f,.8f,fade));
            }
        }
    }
}
