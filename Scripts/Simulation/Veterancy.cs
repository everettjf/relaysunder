// Veterancy.cs — 规则 revision 24 的单位军衔：按击毁目标造价累积经验，老兵与精英提高伤害、降低受伤，精英缓慢自修。
// 学习顺序：Scripts/Simulation.cs（ResolvePendingDirectDamage）→ Scripts/Simulation/DestructionFeedback.cs（ApplyDamage）→ 当前文件。
// 使用方式：由伤害结算与每步单位更新调用；经验随存档保存并进入 revision 24 世界哈希，界面只读 Rank。
// 阅读入口：Rank、CreditKill、RankDamage、RankArmor、EliteRepair。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;

namespace SignalFront;

// Rank is earned, not bought: the value of what a unit has destroyed, measured against its own price, so a
// rifle squad that kills a tank is promoted sooner than a tank that kills a rifle squad. Only the unit that lands
// a direct-fire kill is credited; splash, siege shells, storms and warheads promote no one.
public sealed partial class Simulation
{
    public const float VeteranRatio=1.5f,EliteRatio=3.5f;
    public const float EliteRepairFraction=.005f;

    /// <summary>0 rookie, 1 veteran, 2 elite. Always 0 before revision 24 or for units that cannot rank.</summary>
    public int Rank(Unit unit)
    {
        if(!Rules.Veterancy||unit.Building||!unit.Armed||unit.Experience<=0)return 0;
        float cost=Math.Max(1,Content.Get(unit.Kind).Cost);
        return unit.Experience>=cost*EliteRatio?2:unit.Experience>=cost*VeteranRatio?1:0;
    }
    private float RankDamage(Unit? source)=>source==null?1:Rank(source) switch{2=>1.2f,1=>1.1f,_=>1f};
    private float RankArmor(Unit unit)=>Rank(unit) switch{2=>.8f,1=>.9f,_=>1f};

    private void CreditKill(Unit killer,Unit victim)
    {
        if(!Rules.Veterancy||!killer.Alive||killer.Building||!killer.Armed||!AreHostile(killer.Team,victim.Team))return;
        int before=Rank(killer);
        killer.Experience+=Content.Get(victim.Kind).Cost;
        int after=Rank(killer);
        if(after>before&&killer.Team==LocalHumanOwner)Notice=GameText.T(after==2?"Unit promoted to elite.":"Unit promoted to veteran.");
    }

    // Elite units patch themselves up slowly between fights: half a percent of full health per second.
    private void EliteRepair(Unit unit,float dt)
    {
        if(Rank(unit)==2&&unit.Alive&&unit.Hp<unit.MaxHp)unit.Hp=MathF.Min(unit.MaxHp,unit.Hp+unit.MaxHp*EliteRepairFraction*dt);
    }
}
