// HybridAi.cs — 在外部指挥之间运行本地反应，并释放过期模型待命。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickHybridAi、ReleaseExpiredModelStandby、RuleOrder。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;

// 本分文件负责：在外部指挥之间运行本地反应，并释放过期模型待命；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public static bool RuleRetreatInProgress(Unit unit)=>unit.Source=="Rules"&&(unit.ServiceBay>=0||unit.Action=="retreat"&&unit.Path.Count>0);
    // Called before simulation movement in autonomous matches, never in manual drills.
    public void TickHybridAi()
    {
        if(Finished)return;
#if DIAGNOSTICS
        // Nested timings share the existing game-thread observer; they never
        // alter the rule cadence and are absent from production builds.
        long phaseStarted=StepMeasured==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        ReleaseExpiredModelStandby();
#if DIAGNOSTICS
        MeasureStepPhase("hybridStandby",ref phaseStarted);
#endif
        if(Participants==null||Participants.Players[0].Controller==ParticipantController.LocalHuman||
            Participants.Players[0] is { Controller:ParticipantController.ExternalAgent, RuleBaseline:false })TickPlayerBaseDefense();
        TickComputerBaseDefense();
#if DIAGNOSTICS
        MeasureStepPhase("hybridBaseDefense",ref phaseStarted);
#endif
        TickGroundStandingOrders();
#if DIAGNOSTICS
        MeasureStepPhase("hybridGroundOrders",ref phaseStarted);
#endif
        foreach(var u in Units.Where(u=>u.Ready&&!u.Building&&Time>=u.LockUntil&&Time>=u.DisabledUntil))
        {
            if(Participants?.Players[u.Team] is { Controller:ParticipantController.ExternalAgent, RuleBaseline:false })
            {
                // An external commander picks the mission, but idle support units
                // still need the same local repair/recovery behavior as every
                // other owner. Explicit agent orders remain locked and untouched.
                if(u.Source!="Player")
                {
                    if(TryEvadeShell(u))continue;
                    bool emergency=u.AiLevel>0&&u.Hp<u.MaxHp*u.RetreatThreshold&&
                        BattleObservation.HasIncomingThreat(this,u);
                    if(emergency)
                    {
                        if(u.Action!="retreat")RuleOrder(u,"retreat",Base(u.Team).Position-HomeForward(u.Team)*2,
                            "Emergency: critical health under threat");
                        continue;
                    }
                    TickRepairStandingOrder(u);
                    FinishGroundRecovery(u);
                }
                continue;
            }
            if(TryEvadeShell(u))continue;
            if(ContinueDroneService(u))continue;
            bool critical=u.Hp<u.MaxHp*u.RetreatThreshold;
            if((u.Airborne||u.Seaborne)&&u.AiLevel>0&&critical&&FindDroneService(u) is { } bay)
            {
                u.ServiceBay=bay.Id;
                RuleOrder(u,"retreat",bay.Position,u.Seaborne?"Returning to shipyard for repairs":"Returning to drone bay for repairs");
                continue;
            }
            if(u.AiLevel>0&&critical&&BattleObservation.HasIncomingThreat(this,u))
            {
                if(u.Action!="retreat")RuleOrder(u,"retreat",Base(u.Team).Position-HomeForward(u.Team)*2,"Emergency: critical health under threat");
                continue;
            }
            // A model retreat is temporary too: after reaching safety it must not
            // strand the economy if the provider stops responding. Fresh model
            // intentions keep their grace period; manual locks are filtered above.
            bool expiredModelRetreat=u.Source=="Ollama"&&u.LastDecisionAt>=0&&Time-u.LastDecisionAt>=20;
            bool idleMiner=u.Action=="hold"&&u.Source=="Pending";
            if(u.Kind==Kind.Harvester&&((u.Source=="Rules"||expiredModelRetreat)&&u.Action=="retreat"||idleMiner)&&u.Path.Count==0&&!PathPending(u)&&
               !BattleObservation.HasIncomingThreat(this,u))
            {
                var ore=PreferredOre(u);
                if(ore!=null||u.Cargo>0)
                {
                    Order(u,"harvest",ore?.Id??-1,ore?.Position??u.Position,"Resume mining after reaching safety");
                    u.Source="Economy";
                }
                continue;
            }
            // Continue the standing raid mission; preserve explicit model targets and recovery.
            TickRepairStandingOrder(u);
            TickInterceptorStandingOrder(u,critical);
            TickScoutStandingOrder(u,critical);
            TickMissileStandingOrder(u,critical);
            TickNavalStandingOrder(u,critical);
            if(IsComputer(u.Team)&&u.ResumeGroundAdvance&&u.Source=="Rules"&&u.Action=="retreat"&&
               u.Path.Count==0&&!critical&&!Shells.Any(s=>AreHostile(s.Team,u.Team)&&s.Impact>Time&&IsVisible(u.Team,s.To)&&u.Position.DistanceTo(s.To)<2.5f))
                RuleOrder(u,"advance",EnemyBase(u.Team).Position,"Resume ground strike after artillery evasion");
            FinishGroundRecovery(u);
            // Computer strike aircraft need an offline mission after production too.
            // Rally clearance can stop an aircraft just outside the exact rally point.
            bool strikeReady=IsComputer(u.Team)&&u.Kind is Kind.Skyhammer or Kind.Marauder&&
                (u.Source=="Pending"&&u.Action=="hold"||u.Source=="Rally"&&u.Action=="move"&&
                 u.Path.Count==0&&u.Position.DistanceTo(u.Goal)<=1.5f);
            if(strikeReady&&Time>=150&&!critical&&!BattleObservation.HasTargetInRange(this,u))
                RuleOrder(u,"advance",EnemyBase(u.Team).Position,"Standing mission: strike enemy sector");
            bool rallyComplete=u.Source=="Rally"&&u.Action=="move"&&u.Path.Count==0&&u.Position.DistanceTo(u.Goal)<.5f;
            if(u.Kind==Kind.Hornet&&Time>=150&&!critical&&(u.Action=="hold"||rallyComplete)&&!BattleObservation.HasTargetInRange(this,u))
                RuleOrder(u,"advance",EnemyBase(u.Team).Position,"Standing mission: raid enemy sector");
        }
#if DIAGNOSTICS
        MeasureStepPhase("hybridUnitReactions",ref phaseStarted);
#endif
    }
    // Model standby is a short-lived suggestion, not a permanent commander lock.
    // Useful firing positions and explicit player orders remain authoritative.
    internal void ReleaseExpiredModelStandby()
    {
        foreach(var u in Units.Where(u=>u.Ready&&!u.Building&&u.Source=="Ollama"&&u.Action=="hold"&&
            Time>=u.LockUntil&&Time>=u.DisabledUntil&&u.LastDecisionAt>=0&&Time-u.LastDecisionAt>=20&&
            u.Hp>=u.MaxHp*u.RetreatThreshold))
        {
            if(BattleObservation.HasTargetInRange(this,u)||BattleObservation.HasIncomingThreat(this,u))continue;
            u.Revision++;u.Source="Pending";u.Reason="Local rules resumed after model standby";
        }
    }
    private void RuleOrder(Unit unit,string action,Vector2 goal,string reason)
    {
        Order(unit,action,-1,goal,reason);
        unit.Source="Rules";
        // Order increments revision: an older in-flight model reply cannot undo this reaction.
    }
}
