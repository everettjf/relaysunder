// PlacementHint.cs — 根据已知威胁生成建造位置提示。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：KnownGroundThreatAt。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：根据已知威胁生成建造位置提示；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    internal bool KnownGroundThreatAt(int team,Vector2 point)=>Units.Any(u=>AreHostile(u.Team,team)&&u.Ready&&u.Armed&&
        CanSee(team,u)&&(Content.Get(u.Kind).Targets&CombatLayer.Ground)!=0&&
        u.Position.DistanceTo(point)<=u.Range&&u.Position.DistanceTo(point)>=u.MinRange&&
        (u.Kind==Kind.Atlas||ClearShot(u.Position,point)));
}
