// ReplayControl.cs — 把手动锁定单位交还自主控制并记录必要输入。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：ReturnToAutonomy。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

namespace SignalFront;
// 本分文件负责：把手动锁定单位交还自主控制并记录必要输入；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public void ReturnToAutonomy(Unit unit,string reason)
    {
        if(Recording&&Participants!=null)
            Replay.Add(new(TickIndex,unit.Id,"release-control",-1,0,0,reason,false){Owner=unit.Team});
        if(Rules.LocalCounterattack)
        {
            // Releasing an alert-owned move must not leave its temporary destination
            // running after the origin/expiry that bounded it have been discarded.
            if(unit.Source=="Alert")
            {
                unit.CurrentAction=UnitAction.Hold;
                unit.Target=-1;
                unit.Goal=unit.Position;
                RequestPath(unit);
            }
            ClearLocalAlert(unit);
            if(Rules.BattleUsability){unit.Guarding=false;unit.GuardOrigin=Godot.Vector2.Zero;}
        }
        unit.Revision++;unit.LockUntil=0;unit.Orders.Clear();unit.Source="Pending";unit.Reason=reason;
    }
}
