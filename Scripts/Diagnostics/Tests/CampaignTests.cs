// CampaignTests.cs — 验证战役任务：内置任务读取与校验、开局部署与标签、各类目标与触发器、隐藏目标、胜负判定、存档与回放、自定义任务保存与解锁顺序。
// 学习顺序：Scripts/Core/Campaign/MissionDefinition.cs → Scripts/Simulation/Missions.cs → 当前测试。
// 使用方式：自检入口以固定模拟步运行，不连接模型；自定义任务写入 user://missions 后删除。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class CampaignTests
{
    private static void Step(Simulation s,int ticks){for(int i=0;i<ticks;i++)s.Tick(1f/30);}
    private static void Destroy(Simulation s,string tag){foreach(var id in s.Mission!.Tags[tag])if(s.Get(id) is {} unit)unit.Hp=0;}

    // A small mission written in code, for the objective kinds the shipped missions do not reach quickly.
    private static MissionDefinition Probe(params MissionObjective[] objectives)=>new(1,"probe","Probe","",
        "Iron Corridor",null,"Bastion","Veil",1000,false,0,
        new[]{new MissionSpawn(1,"Tank",new MissionPoint("relay",0,0),"target",true)},objectives,Array.Empty<MissionTrigger>());

    internal static void Run(Action<bool,string> check)
    {
        var campaign=MissionCatalog.BuiltIn();
        check(campaign.Count==6&&MissionCatalog.Problems.Count==0,$"campaign: six shipped missions load and validate ({campaign.Count}; {string.Join("; ",MissionCatalog.Problems)})");
        foreach(var definition in campaign)
        {
            var world=Simulation.ForMission(definition);Step(world,32);
            bool tagsPlaced=definition.Spawns.Where(s=>s.Tag!=null).GroupBy(s=>s.Tag!).All(g=>world.Mission!.Tags[g.Key].Count==g.Count());
            check(world.Mission!=null&&tagsPlaced&&!world.Finished&&world.Mission.Messages.Count>0,$"campaign: {definition.Id} starts with its deployment, tags and opening message");
        }

        // Mission 1: the area trigger brings a counterattack; destroying the outpost wins.
        var beachhead=Simulation.ForMission(campaign[0]);Step(beachhead,3);
        int enemyTanks=beachhead.Units.Count(u=>u.Team==1&&u.Kind==Kind.Tank);
        beachhead.Spawn(0,Kind.Tank,beachhead.RelayPosition+new Vector2(-3,0));Step(beachhead,20);
        check(beachhead.Units.Count(u=>u.Team==1&&u.Kind==Kind.Tank)==enemyTanks+2&&beachhead.Mission!.Fired.Contains("counter"),"campaign: entering the relay area brings the counterattack");
        int rockets=beachhead.Units.Count(u=>u.Team==0&&u.Kind==Kind.Rocket);
        Step(beachhead,30*60);
        check(beachhead.Units.Count(u=>u.Team==0&&u.Kind==Kind.Rocket)>=rockets+3||beachhead.Finished,"campaign: timed reinforcements arrive");
        ulong hash=beachhead.WorldHash();
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(beachhead.Snapshot())));
        check(restored.WorldHash()==hash&&restored.Mission!.Fired.SetEquals(beachhead.Mission!.Fired)&&restored.Mission.Tags["outpost"].SequenceEqual(beachhead.Mission.Tags["outpost"]),
            "campaign: mission progress survives save and load");
        if(!beachhead.Finished)
        {
            Destroy(beachhead,"outpost");Step(beachhead,30);
            check(beachhead.Finished&&beachhead.Winner==0&&beachhead.Mission!.States["outpost"]==ObjectiveState.Complete,"campaign: destroying the outpost wins the mission");
        }

        // Mission 2: losing the protected radar station loses the mission.
        var hold=Simulation.ForMission(campaign[1]);Step(hold,3);
        Destroy(hold,"radar");Step(hold,30);
        check(hold.Finished&&hold.Winner==1&&hold.Mission!.States["radar"]==ObjectiveState.Failed,"campaign: losing a protected structure fails the mission");

        // Mission 3: the hidden objective appears when its trigger fires.
        var strike=Simulation.ForMission(campaign[2]);Step(strike,3);
        check(!strike.Mission!.Revealed.Contains("ring"),"campaign: a hidden objective starts hidden");
        strike.Spawn(0,Kind.Tank,strike.Base(1).Position+new Vector2(-10,0));Step(strike,20);
        check(strike.Mission.Revealed.Contains("ring"),"campaign: approaching the enemy base reveals the turret-ring objective");

        // Mission 4: the carrier must arrive, and losing it loses the mission.
        var convoy=Simulation.ForMission(campaign[3]);Step(convoy,3);
        var carrier=convoy.Units.Single(u=>u.Alive&&u.Team==0&&u.Kind==Kind.Atlas);
        check(convoy.Mission!.Tags["carrier"].SequenceEqual(new[]{carrier.Id})&&!convoy.Finished,"campaign: the convoy starts with one tagged Atlas carrier");
        var lost=Simulation.ForMission(campaign[3]);Step(lost,3);
        Destroy(lost,"carrier");Step(lost,30);
        check(lost.Finished&&lost.Winner==1&&lost.Mission!.States["carrier"]==ObjectiveState.Failed,"campaign: losing the carrier fails the convoy mission");
        int hunters=convoy.Units.Count(u=>u.Alive&&u.Team==1&&u.Kind==Kind.Tank);
        convoy.Spawn(0,Kind.Tank,convoy.RelayPosition+new Vector2(-12,0));Step(convoy,30);
        check(convoy.Mission.Fired.Contains("ambush")&&convoy.Units.Count(u=>u.Alive&&u.Team==1&&u.Kind==Kind.Tank)==hunters+3&&!convoy.Finished,
            "campaign: the escort nearing the relay springs the ambush");
        carrier.Position=convoy.RelayPosition+new Vector2(-2,0);carrier.Path.Clear();carrier.Goal=carrier.Position;Step(convoy,30);
        check(convoy.Finished&&convoy.Winner==0&&convoy.Mission.States["arrive"]==ObjectiveState.Complete,"campaign: the carrier reaching the relay wins the convoy mission");

        // Mission 5: the grid is one of two primary objectives; destroying it reveals the base and the core still has to fall.
        var blackout=Simulation.ForMission(campaign[4]);Step(blackout,3);
        check(blackout.Mission!.Tags["grid"].Count==4,"campaign: blackout places four tagged fusion plants");
        Destroy(blackout,"grid");Step(blackout,30);
        check(!blackout.Finished&&blackout.Mission.States["grid"]==ObjectiveState.Complete&&blackout.Mission.Fired.Contains("dark"),"campaign: cutting the grid completes its objective without ending the mission");
        blackout.ApplyDamage(blackout.Base(1),100000,0);Step(blackout,30);
        check(blackout.Finished&&blackout.Winner==0,"campaign: blackout is won when the core falls after the grid");

        // Mission 6: eight minutes, five scripted waves including aircraft; a base that survives wins.
        var stand=Simulation.ForMission(campaign[5]);
        int airborne=0;
        for(int second=0;second<485&&!stand.Finished;second++)
        {
            Step(stand,30);
            // The fixture does not defend: keep the player's structures standing so the clock, not the waves, decides.
            foreach(var own in stand.Units.Where(u=>u.Alive&&u.Team==0&&u.Building))own.Hp=own.MaxHp;
            airborne=Math.Max(airborne,stand.Units.Count(u=>u.Alive&&u.Team==1&&u.Airborne));
        }
        check(stand.Finished&&stand.Winner==0&&stand.Mission!.States["hold"]==ObjectiveState.Complete,"campaign: last stand is won by holding for eight minutes");
        check(new[]{"wave1","wave2","wave3","wave4","wave5","supply","relief"}.All(stand.Mission.Fired.Contains)&&airborne>=4,"campaign: last stand fires every wave and brings aircraft");

        // Objective kinds checked on a probe mission.
        var survive=Simulation.ForMission(Probe(new MissionObjective("hold","Hold","survive",Seconds:3)));Step(survive,30*4);
        check(survive.Finished&&survive.Winner==0,"campaign: a survive objective completes on time");
        var reach=Simulation.ForMission(Probe(new MissionObjective("go","Go","reach",At:new MissionPoint("relay",-4,0),Radius:2)));Step(reach,3);
        reach.Spawn(0,Kind.Infantry,reach.RelayPosition+new Vector2(-4,0));Step(reach,20);
        check(reach.Finished&&reach.Winner==0,"campaign: a reach objective completes when a unit arrives");
        var escort=Probe(new MissionObjective("escort","Escort","reach",Tag:"cargo",At:new MissionPoint("relay",-4,0),Radius:2)) with
        {Spawns=new[]{new MissionSpawn(0,"Harvester",new MissionPoint("player",4,-4),"cargo")}};
        var escortWorld=Simulation.ForMission(escort);
        escortWorld.Spawn(0,Kind.Harvester,escortWorld.RelayPosition+new Vector2(-4,0));
        Step(escortWorld,20);
        check(!escortWorld.Finished,"campaign: an untagged vehicle of the same kind cannot deliver the cargo");
        Destroy(escortWorld,"cargo");Step(escortWorld,20);
        check(escortWorld.Finished&&escortWorld.Winner==1,"campaign: losing the tagged cargo fails the escort");
        check((escort with {Spawns=Array.Empty<MissionSpawn>()}).Validate()!="","campaign: escort requires a tagged player spawn");
        var build=Simulation.ForMission(Probe(new MissionObjective("plant","Build","build",Kind:"PowerPlant",Count:2)));Step(build,3);
        int plants=build.Units.Count(u=>u.Team==0&&u.Kind==Kind.PowerPlant);
        for(int i=plants;i<2;i++)build.Spawn(0,Kind.PowerPlant,build.Base(0).Position+new Vector2(-5,-5+i*3));
        Step(build,20);
        check(build.Finished&&build.Winner==0,"campaign: a build objective counts ready structures");

        // Validation refuses broken missions.
        check(Probe().Validate()!=""&&(Probe(new MissionObjective("x","X","survive",Primary:false))).Validate()!=""&&
              (Probe(new MissionObjective("x","X","destroy-tag"))).Validate()!=""&&(campaign[0] with{MapName="Nowhere"}).Validate()!="",
            "campaign: missions without a primary objective, a tag or a known map are refused");
        check(MissionCatalog.Parse("{\"formatVersion\":1}",out var problem)==null&&problem!="","campaign: an incomplete mission file is rejected with a reason");

        // Unlocking follows the campaign order.
        var done=new System.Collections.Generic.HashSet<string>();
        check(MissionCatalog.Unlocked(campaign,0,done)&&!MissionCatalog.Unlocked(campaign,1,done),"campaign: only the first mission starts unlocked");
        done.Add(campaign[0].Id);
        check(MissionCatalog.Unlocked(campaign,1,done)&&!MissionCatalog.Unlocked(campaign,2,done),"campaign: finishing a mission unlocks the next");

        // A custom mission round-trips through the user folder.
        var custom=Probe(new MissionObjective("hold","Hold","survive",Seconds:60)) with{Id="selftest-custom"};
        check(MissionCatalog.SaveCustom(custom,out var saveMessage)&&MissionCatalog.Custom().Any(m=>m.Id=="selftest-custom"&&m.Objectives[0].Seconds==60),"campaign: a custom mission saves and lists: "+saveMessage);
        DirAccess.RemoveAbsolute(MissionCatalog.CustomDirectory+"selftest-custom.json");

        // The map editor's template turns a two-player custom map into a hold-out mission with escalating waves.
        var customMap=CustomMap.FromTemplate(Maps.All[Array.FindIndex(Maps.All,m=>m.Name=="Iron Corridor")]);
        var template=MissionTemplate.Build(customMap,"Editor test","Hold.",MissionGoal.HoldOut,3,false,Faction.Bastion,Faction.Veil,out var templateProblem);
        check(template!=null&&template.Triggers.Count(t=>t.Id.StartsWith("wave",StringComparison.Ordinal))==3&&template.CustomMapId==customMap.Id,"campaign: the editor template builds a hold-out mission with one wave a minute: "+templateProblem);
        if(template!=null)
        {
            var onCustom=Simulation.ForMission(template,customMap);Step(onCustom,30*45);
            check(onCustom.Units.Count(u=>u.Team==1&&u.Kind==Kind.Tank)>=2&&onCustom.Mission!.Fired.Contains("wave1"),"campaign: a template mission plays on its custom map and sends its first wave");
        }
        var wide=CustomMap.FromTemplate(Maps.All.First(m=>m.Players>2));
        check(MissionTemplate.Build(wide,"","",MissionGoal.DestroyCore,5,true,Faction.Bastion,Faction.Veil,out _)==null,"campaign: missions refuse maps for more than two players");

        var (log,report)=ReplayRunner.RecordAndVerify("mission-beachhead",()=>Simulation.ForMission(campaign[0]),30*75,(world,tick)=>
        {
            if(tick!=10)return;
            var commands=new BattleCommands(world);
            foreach(var tank in world.Units.Where(u=>u.Team==0&&u.Kind==Kind.Tank).ToArray())
                commands.Execute(new PlayerUnitOrder(0,tank.Id,UnitAction.Advance,-1,world.RelayPosition,"Assault"),out _);
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"campaign: a mission with triggers replays exactly: "+report);
    }
}
