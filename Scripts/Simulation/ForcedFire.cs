// ForcedFire.cs — 规则 revision 30 的专一攻击与强制攻击：玩家显式攻击命令只认指定目标，Ctrl/Cmd 可向己方或盟友单位开火，攻城单位可炮击地面点。
// 学习顺序：Scripts/Simulation.cs（TickUnit、Order）→ Scripts/Simulation/RuleCapabilities.cs → 当前文件。
// 使用方式：FocusedPlayerAttack 由 TickUnit 的目标选择读取；attack-ground 命令经 IBattleCommands 进入 Order 并写入回放，TickGroundAttack 在单位阶段运行。
// 阅读入口：FocusedPlayerAttack、CanAttackGround、TickGroundAttack。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;

namespace SignalFront;

// The classic games let the player decide what a unit shoots. Before revision 30 an attack order was a suggestion:
// the unit shot whatever was closest once anything was in range and never chased the target it was given, and
// nothing could be fired at that was not hostile. Three rules fix that for player orders only; the computer's own
// targeting, model orders (Apply still rejects friendly targets) and every archived recording keep the old reading.
public sealed partial class Simulation
{
    /// <summary>True while a player's explicit attack order names a unit this one can shoot: the order stays on that
    /// target until it dies or is replaced. Own and allied targets count (force fire); a unit never targets itself.</summary>
    private bool FocusedPlayerAttack(Unit u,Unit? target)=>
        Rules.FocusedAttack&&u.Source=="Player"&&u.CurrentAction==UnitAction.Attack&&target!=null&&target.Id!=u.Id&&Combat.CanTarget(u,target);

    /// <summary>Only units that fire shells can shoot at a point on the ground: the shell's blast is what makes the
    /// order mean anything. Everyone else is refused with a reason the interface shows.</summary>
    public bool CanAttackGround(Unit unit)=>Rules.FocusedAttack&&unit.Alive&&unit.Ready&&!unit.Building&&unit.Armed&&unit.Kind is Kind.Artillery or Kind.Atlas;

    /// <summary>A ground attack also needs an explored point inside the battlefield and outside the weapon's minimum
    /// range; a unit that is already too close would otherwise stand without firing.</summary>
    public bool CanAttackGround(Unit unit,Vector2 point)=>
        CanAttackGround(unit)&&InAirBounds(point)&&IsExplored(unit.Team,point)&&unit.Position.DistanceTo(point)>=unit.MinRange;

    /// <summary>Game-thread unit phase for an attack-ground order: close to weapon range of the point, deploy, then
    /// shell it until the order is replaced. The shell resolves like any other (ResolveShells: hostile ground units,
    /// offices and bridges in the blast). Returns true when it handled the unit's turn.</summary>
    private bool TickGroundAttack(Unit u,float dt)
    {
        if(u.CurrentAction!=UnitAction.AttackGround)return false;
        if(!CanAttackGround(u))
        {
            // A restored record can only hold this action for a siege unit under these rules; anything else stops.
            u.CurrentAction=UnitAction.Hold;u.Goal=u.Position;u.Path.Clear();pendingRepathGoals.Remove(u.Id);
            u.Reason="Cannot fire at the ground";u.Revision++;return true;
        }
        float distance=u.Position.DistanceTo(u.Goal);
        if(distance<u.MinRange)
        {
            // Too close to lob a shell: hold here rather than drive onto the point.
            u.Path.Clear();pendingRepathGoals.Remove(u.Id);retainedRouteRefresh.Remove(u.Id);
            return true;
        }
        if(distance<=u.Range&&(u.Kind==Kind.Atlas||ClearShot(u.Position,u.Goal)))
        {
            if(u.Path.Count>0||PathPending(u)){u.Path.Clear();pendingRepathGoals.Remove(u.Id);retainedRouteRefresh.Remove(u.Id);}
            if(distance>.01f)u.Facing=(u.Goal-u.Position).Normalized();
            float deploy=u.Kind==Kind.Atlas?2:1.25f;
            if(u.Cooldown<=0&&u.Deployed>=deploy&&u.DisabledUntil<=Time)
            {
                u.LastVisualShotAt=Time;
                Shells.Add(new(u.Team,u.Position,u.Goal,Time,Time+(u.Kind==Kind.Atlas?3:1.2f),u.Kind==Kind.Atlas,
                    SourceFaction:Rules.FactionShells?u.Faction:null,
                    SourceUnitId:Rules.ArtilleryPulse&&u.Kind==Kind.Artillery&&u.Faction==Faction.Resonance?u.Id:-1));
                u.Cooldown=Combat.Reload(u);
            }
            return true;
        }
        TickUnitMovement(u,null,dt);
        return true;
    }
}
