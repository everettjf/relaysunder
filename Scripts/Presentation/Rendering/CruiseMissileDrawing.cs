// CruiseMissileDrawing.cs — 绘制巡航导弹与对应载具表现。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawAtlas、DrawCruiseMissiles。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：绘制巡航导弹与对应载具表现；与同名 partial 类型共享状态。
public partial class Main
{
    private void DrawAtlas(Unit unit,Vector2 p,Color color)
    {
        Diamond(p,20,11,new Color("26363d"));Diamond(p+new Vector2(0,-7),18,10,new Color("879596"));
        for(int i=-1;i<=1;i+=2)
        {
            var a=p+new Vector2(-14,i*4-12);var b=a+new Vector2(27,-3);
            DrawLine(a,b,new Color("283c46"),7,true);DrawLine(a+new Vector2(2,-2),b+new Vector2(-3,-2),color,2,true);
        }
        DrawCircle(p+new Vector2(14,-14),3,new Color("e7b967"));
    }
    private void DrawCruiseMissiles()
    {
        foreach(var missile in sim.Shells.Where(s=>s.CruiseMissile))
        {
            float progress=Mathf.Clamp((sim.Time-missile.Fired)/Mathf.Max(.001f,missile.Impact-missile.Fired),0,1);
            var world=missile.From.Lerp(missile.To,progress);
            if(missile.Team!=LocalOwner&&!ViewerVisible(world))continue;
            var p=Project(world)+new Vector2(0,-18-Mathf.Sin(progress*Mathf.Pi)*28);
            var direction=(Project(missile.To)-Project(missile.From)).Normalized();
            DrawLine(p-direction*20,p,new Color(1,.65f,.22f,.5f),5,true);
            DrawLine(p-direction*8,p+direction*5,new Color("e7ede8"),3,true);
        }
    }
}
