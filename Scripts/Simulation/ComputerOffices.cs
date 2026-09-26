// ComputerOffices.cs — 电脑依据可见街区选择驻军、恢复机动兵力、撤离危楼和攻击敌方驻点。
// 学习顺序：OfficeSimulation.cs → SimulationDirector.cs → 当前文件。
// 使用方式：模拟线程在既有 director 节奏执行；revision 12 启用，不新增时钟或外部回放输入。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    private bool OfficeComputerEnabled=>OfficeGarrisonsEnabled&&OfficeRulesRevision>=12;
    private const string OfficeGuardReason="Office defense: occupy visible strongpoint";
    private const float OfficeGuardRouteLimit=24;
    private const string OfficeAssaultReason="Office assault: clear visible hostile garrison";
    private bool ManagedOfficeGuard(Unit unit)=>unit.Source=="Rules"&&unit.Reason==OfficeGuardReason&&
        Time>=unit.LockUntil&&Time>=unit.DisabledUntil;
    // Enemy crew identities, count and cooldown are private. Use the immutable catalogue's
    // maximum possible garrison range for every currently visible hostile occupied office.
    private static readonly float OfficeExitThreatRange=Enum.GetValues<Faction>().Max(faction=>
        MathF.Max(FactionRoster.Get(faction,Kind.Infantry).Range,FactionRoster.Get(faction,Kind.Rocket).Range))+1;
    /// <summary>模拟线程只读出口评估；仅使用可见威胁与静态墙体，不观察敌方楼内乘员。</summary>
    internal bool SafeOfficeExit(Unit soldier,Vector2 point)
    {
        if(Units.Any(enemy=>enemy.Ready&&AreHostile(soldier.Team,enemy.Team)&&CanSee(soldier.Team,enemy)&&
            Combat.CanTarget(enemy,soldier)&&enemy.Position.DistanceTo(point)<=enemy.Range&&ClearShot(enemy.Position,point)))return false;
        foreach(var office in offices)
        {
            var window=OfficeWindow(office,point);
            if(window.DistanceSquaredTo(point)>OfficeExitThreatRange*OfficeExitThreatRange)continue;
            var known=ObserveOffice(soldier.Team,office.Plot.Id);
            if(known is not {Visible:true,Health:>0,Owner:>=0}||!AreHostile(soldier.Team,known.Owner.Value))continue;
            if(OfficeWeaponLine(office,window,point))return false;
        }
        return true;
    }
    // Only free local-rule troops are assignable. Active model/player missions, recovery,
    // transport, queued orders and already reserved office slots retain their ownership.
    private bool AvailableForOffice(Unit unit,int team)=>unit.Team==team&&unit.Ready&&!unit.Building&&
        Time>=unit.LockUntil&&Time>=unit.DisabledUntil&&unit.Hp>=unit.MaxHp*unit.RetreatThreshold&&
        unit.ServiceBay<0&&unit.Orders.Count==0&&!officeEntries.ContainsKey(unit.Id)&&!officeAttacks.ContainsKey(unit.Id)&&
        (unit.Source=="Pending"&&unit.Action=="hold"||unit.Source=="Rally"&&unit.Action=="move"&&
        unit.Position.DistanceSquaredTo(unit.Goal)<=2.25f||unit.Source=="Rules"&&unit.Action=="advance");
    private int OfficeInfantryLimit(int team)
    {
        int infantry=Units.Count(u=>u.Team==team&&u.Ready&&u.Kind is Kind.Infantry or Kind.Rocket)+GarrisonCount(team);
        return Math.Max(0,Math.Min(infantry/3,infantry-2));
    }
    // Re-evaluate after casualties using current owned troops only. Cancel incoming rule
    // assignments first, then evacuate just enough managed crew through safe legal exits.
    // Manual/model occupants and unsafe exits may keep the total above this soft limit.
    private void RestoreOfficeMobileReserve(int team)
    {
        int excess=GarrisonCount(team)+officeEntries.Count(e=>Get(e.Key)?.Team==team)-OfficeInfantryLimit(team);
        if(excess<=0)return;
        foreach(var soldier in officeEntries.Keys.Select(Get).Where(u=>u!=null&&u.Team==team&&ManagedOfficeGuard(u))
            .Select(u=>u!).OrderByDescending(u=>u.Id).ToArray())
        {
            if(excess<=0)break;
            RuleOrder(soldier,"advance",EnemyBase(team).Position,"Office defense: restore mobile reserve");
            excess--;
        }
        foreach(var office in offices.Where(o=>o.Owner==team).OrderBy(o=>o.Plot.Id))
        {
            if(excess<=0)break;
            var crew=office.Occupants.Where(ManagedOfficeGuard).ToArray();
            if(crew.Length==0||!EvacuateOffice(team,office.Plot.Id,out _,autonomous:true,maximumCrew:excess))continue;
            foreach(var soldier in crew.Where(Units.Contains))
            {
                RuleOrder(soldier,"advance",EnemyBase(team).Position,"Office defense: restore mobile reserve");
                excess--;
            }
        }
    }
    /// <summary>只使用本方驻军和当前可见的外部状态；稳定 ID 打破平局，入楼意图立即占用规划容量。</summary>
    internal void TickComputerOffices(int team)
    {
        if(!OfficeComputerEnabled||Finished||!IsComputer(team)||!Base(team).Alive)return;
        // Construction or later replanning can turn an initially local assignment into
        // a distant detour. Check the route actually being walked as well as admission.
        // Only our own unlocked rule assignments are released; explicit orders remain.
        foreach(var unit in officeEntries.Keys.Select(Get).Where(u=>u!=null&&u.Team==team&&
            ManagedOfficeGuard(u)&&!PathPending(u)&&PathLength(u.Position,u.Path)>OfficeGuardRouteLimit)
            .Select(u=>u!).OrderBy(u=>u.Id).ToArray())
            RuleOrder(unit,"advance",EnemyBase(team).Position,"Office defense: release distant detour");
        foreach(var unit in Units.Where(u=>u.Team==team&&u.Ready&&u.Source=="Rules"&&
            u.Reason is OfficeGuardReason or OfficeAssaultReason&&Time>=u.LockUntil&&
            !officeEntries.ContainsKey(u.Id)&&!officeAttacks.ContainsKey(u.Id)).ToArray())
        {
            RuleOrder(unit,"hold",unit.Position,"Office mission ended: await ground orders");
            unit.Source="Pending";
        }
        foreach(var office in offices.Where(o=>o.Owner==team&&o.Health<=o.Plot.MaximumHealth*.3f).OrderBy(o=>o.Plot.Id))
        {
            var crew=office.Occupants.Where(ManagedOfficeGuard).ToArray();
            if(crew.Length==0||!EvacuateOffice(team,office.Plot.Id,out _,autonomous:true))continue;
            foreach(var soldier in crew.Where(Units.Contains))
                RuleOrder(soldier,"retreat",Base(team).Position,"Office defense: evacuate damaged strongpoint");
        }
        RestoreOfficeMobileReserve(team);
        var visible=offices.Select(o=>ObserveOffice(team,o.Plot.Id)).Where(v=>v is {Visible:true,Health:>0}).Select(v=>v!).ToArray();
        var free=Units.Where(u=>AvailableForOffice(u,team)).OrderBy(u=>u.Id).ToArray();
        // Keep at least two infantry mobile and at most a third of the total infantry in
        // offices, including orders still walking to doors. Manual occupants count too.
        int reserved=GarrisonCount(team)+officeEntries.Count(e=>Get(e.Key)?.Team==team);
        int budget=Math.Max(0,OfficeInfantryLimit(team)-reserved);
        foreach(var soldier in free.Where(u=>u.Kind is Kind.Infantry or Kind.Rocket))
        {
            if(budget==0)break;
            foreach(var view in visible.Where(v=>(v.Owner==-1||v.Owner==team)&&v.Health>v.Plot.MaximumHealth*.5f&&
                v.DisabledUntil<=Time&&soldier.Position.DistanceSquaredTo(v.Plot.Entrance)<=144)
                .OrderBy(v=>soldier.Position.DistanceSquaredTo(v.Plot.Entrance)).ThenBy(v=>v.Plot.Id))
            {
                int inbound=officeEntries.Count(e=>e.Value==view.Plot.Id&&Get(e.Key)?.Team==team);
                if((view.Occupants??view.Plot.Capacity)+inbound>=view.Plot.Capacity)continue;
                if(!EnterOffice(soldier,view.Plot.Id,out _,autonomous:true))continue;
                budget--;break;
            }
        }
        // Heavy ground weapons clear nearby enemy strongpoints; existing attack missions
        // finish independently and neutral scenery is never selected as an AI target.
        int committed=officeAttacks.Count(e=>Get(e.Key)?.Team==team);
        foreach(var attacker in free.Where(u=>u.Kind is Kind.Tank or Kind.PrismTank or Kind.Artillery or Kind.Atlas))
        {
            if(committed>=2)break;
            foreach(var target in visible.Where(v=>v.Owner is >=0&&AreHostile(team,v.Owner.Value)&&
                attacker.Position.DistanceSquaredTo(v.Plot.Entrance)<=324)
                .OrderBy(v=>attacker.Position.DistanceSquaredTo(v.Plot.Entrance)).ThenBy(v=>v.Plot.Id))
                if(AttackOffice(attacker,target.Plot.Id,out _,autonomous:true)){committed++;break;}
        }
    }
}
