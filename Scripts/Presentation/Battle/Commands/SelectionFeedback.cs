// SelectionFeedback.cs — 显示选择操作的短暂反馈。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：ShowSelectionFeedback、DrawSelectionFeedback。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：显示选择操作的短暂反馈；与同名 partial 类型共享状态。
public partial class Main
{
    private string selectionFeedback="";
    private Vector2 selectionFeedbackWorldPosition;
    private Simulation? selectionFeedbackWorld;
    private ulong selectionFeedbackUntil;

    private void ShowSelectionFeedback(string message)
    {
        var members=sim.Units.Where(u=>u.Alive&&u.Team==LocalOwner&&selected.Contains(u.Id)).ToArray();
        if(members.Length==0){selectionFeedbackUntil=0;selectionFeedback="";return;}
        selectionFeedback=message;
        selectionFeedbackWorldPosition=members.Aggregate(Vector2.Zero,(sum,u)=>sum+u.Position)/members.Length;
        selectionFeedbackWorld=sim;
        selectionFeedbackUntil=Time.GetTicksMsec()+1200;
    }

    private void DrawSelectionFeedback()
    {
        if(!running||selectionFeedbackWorld!=sim||selectionFeedback.Length==0)return;
        ulong now=Time.GetTicksMsec();
        if(now>=selectionFeedbackUntil)return;
        float alpha=Mathf.Min(1,(selectionFeedbackUntil-now)/250f);
        float width=Mathf.Clamp(font.GetStringSize(selectionFeedback,HorizontalAlignment.Left,-1,12).X+22,82,235);
        var at=Project(selectionFeedbackWorldPosition)+new Vector2(0,-52);
        at.X=Mathf.Clamp(at.X,width/2+8,BattleRight-width/2-8);
        at.Y=Mathf.Clamp(at.Y,28,BattleBottom-25);
        DrawRect(new Rect2(at-new Vector2(width/2,16),new Vector2(width,25)),new Color(UiPalette.Panel,.88f*alpha));
        DrawRect(new Rect2(at-new Vector2(width/2,16),new Vector2(3,25)),new Color(cyan,alpha));
        DrawString(font,at+new Vector2(-width/2+11,2),selectionFeedback,HorizontalAlignment.Left,width-18,12,new Color(Colors.White,alpha));
    }
}
