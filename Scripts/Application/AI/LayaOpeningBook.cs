// LayaOpeningBook.cs — 按阵营选择经过版本固定的 Laya 开局生产计划。
// 学习顺序：Scripts/Application/AI/TacticsRequestOptions.cs → TacticsRequestBuilder.cs → ParticipantModelRuntime.cs。
// 使用方式：在游戏线程捕获和应用状态；只把请求数据交给异步传输，结果须再次校验版本与所属方。
// 阅读入口：For。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Linq;

namespace SignalFront;

/// <summary>Laya 开局的生产偏好值，按阵营从固定开局表取得。</summary>
public sealed record LayaOpeningPlan(string Production,string Evidence);

// Conservative, versioned self-play prior. These two counters changed a loss
// into a win in the matched 5,000-credit, Standard/Balanced control matrix.
// Other settings stay on the full ordinary rules AI until measured.
public static class LayaOpeningBook
{
    public static LayaOpeningPlan? For(Simulation world,int owner,bool enabled)
    {
        var config=world.Participants;
        if(!enabled||config==null||config.Players.Count!=2||!config.Players[owner].RuleBaseline||!world.AdaptiveParticipantLayout||
            world.ParticipantRulesRevision!=20||config.Players[owner].SpawnSlot!=0||
            config.Players.Any(p=>p.Difficulty!=OpponentDifficulty.Standard||p.RuleSet!=RuleSet.Balanced))return null;
        int enemy=owner==0?1:0;
        if(config.Players[enemy].SpawnSlot!=1)return null;
        var own=config.Players[owner].Faction;var foe=config.Players[enemy].Faction;
        return (config.Battlefield,own,foe) switch
        {
            (ParticipantMap.Convergence,Faction.Veil,Faction.Bastion)=>
                new("armor","Matched controls: balanced lost at 333s; anti-vehicle won at 670s"),
            (ParticipantMap.MesaShelf,Faction.Bastion,Faction.Veil)=>
                new("armor","Matched controls: balanced lost at 612s; anti-vehicle won at 506s"),
            _=>null
        };
    }
}
