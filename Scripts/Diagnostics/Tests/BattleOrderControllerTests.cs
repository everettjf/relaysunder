using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

public static class BattleOrderControllerTests
{
    public static void Run(Action<bool,string> check)
    {
        var world=new Simulation { ComputerEnabled=false };
        var session=new BattleSession { World=world };
        var soldier=world.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
        var enemy=world.Units.First(u=>u.Team==1&&!u.Building);
        var artillery=world.Spawn(0,Kind.Artillery,soldier.Position+new Vector2(2,0));
        var selected=new HashSet<int>{soldier.Id,enemy.Id,artillery.Id,world.Base(0).Id};
        int enemyRevision=enemy.Revision;
        check(session.Orders.ControlSelection(0,selected,SelectionCommand.Stop)==2&&enemy.Revision==enemyRevision&&
            float.IsPositiveInfinity(soldier.LockUntil),"selection controller stops only owned mobile units");
        int revision=soldier.Revision;
        check(session.Orders.ControlSelection(0,selected,SelectionCommand.Deploy)==1&&soldier.Revision==revision&&
            artillery.Reason=="Deploying","selection controller deploys only eligible units");
        check(session.Orders.ControlSelection(0,selected,SelectionCommand.Guard)==2&&soldier.LockUntil==0&&artillery.LockUntil==0,
            "selection controller guard restores reactions for the group");
        var issued=session.Orders.Issue(0,selected,world.RelayPosition,-1,-1,true,false,false);
        check(issued.Selected==2&&soldier.Action=="capture"&&soldier.Target==20000&&enemy.Revision==enemyRevision,
            "order controller separates relay capture from formation movement and foreign selection");
        var previous=session.Orders;
        session.World=new Simulation();
        check(!ReferenceEquals(previous,session.Orders),"world replacement refreshes the tactical controller");
        var (log,report)=ReplayRunner.RecordAndVerify("tactical-controller",()=>new Simulation{ComputerEnabled=false},90,(live,tick)=>
        {
            if(tick!=0)return;
            var battle=new BattleSession{World=live};
            var squad=live.Units.Where(u=>u.Team==0&&u.Kind==Kind.Infantry).Select(u=>u.Id).ToHashSet();
            var unit=live.Get(squad.First())!;
            battle.Orders.Issue(0,squad,unit.Position+new Vector2(2,0),-1,-1,false,false,false);
            battle.Orders.ControlSelection(0,squad,SelectionCommand.Stop);
        },_=>{},hybridRuleLayer:false);
        check(log.Entries.Count>0&&report.Contains("REPLAY_MATCH_OK"),"controller-produced formation and stop commands replay exactly: "+report);
    }
}
