// OfficeGarrisonTests.cs — 验证办公楼候选、容量与乘员转移的原子边界。
// 学习顺序：Core/OfficePlot.cs → Simulation/OfficeGarrison.cs → 当前测试。
// 使用方式：由 Tests 登记执行；覆盖领域、命令、战斗、迷雾与回放，不代替原生 UI 和平衡验收。
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
internal static class OfficeGarrisonTests
{
    internal static void Run(Action<bool,string> check)
    {
        RunPreciseEntry(check);
        RunWindowVision(check);
        RunAgent(check);
        RunComputer(check);
        RunExitThreats(check);
        RunDefense(check);
        RunEmp(check);
        RunSignal(check);
        RunPowers(check);
        RunPrism(check);
        RunNaval(check);
        RunAir(check);
        RunSiege(check);
        RunMemory(check);
        RunCombat(check);
        RunWorld(check);
        var capacities=new HashSet<int>();
        foreach(var map in Maps.All.Skip(WorldAtlas.FirstIndex))
        {
            var sites=OfficePlot.FromMap(map);
            check(sites.Select(s=>s.Id).Distinct().Count()==sites.Length,map.Name+": stable office IDs");
            check(map.Style==TerrainStyle.Oil?sites.Length==0:sites.Length>0,map.Name+": industrial storage tanks do not become windowed offices");
            foreach(var site in sites)
            {
                capacities.Add(site.Capacity);
                var item=map.Landscape![site.Id-1];
                check(item.Kind is LandscapeObjectKind.Apartment or LandscapeObjectKind.Tower&&
                    !map.Rocks.Contains(Simulation.Cell(site.Entrance))&&!map.Water!.Contains(Simulation.Cell(site.Entrance)),
                    map.Name+": windowed office has walkable entrance");
            }
        }
        GD.Print("OFFICE_FOOTPRINTS "+string.Join(";",Maps.All.Skip(WorldAtlas.FirstIndex).SelectMany(m=>m.Landscape!).Where(o=>o.Kind is LandscapeObjectKind.Apartment or LandscapeObjectKind.Tower).GroupBy(o=>(o.Footprint,o.Variant)).Select(g=>$"{g.Key}={g.Count()}")));
        check(capacities.SetEquals(new[]{2,4,6}),"office plots include all three capacity classes: "+string.Join(",",capacities.OrderBy(c=>c)));
        check(OfficePlot.FromMap(Maps.Get(13,true,1)).Length==0,"archived city has no implicit garrison targets");
        Unit Soldier(int id,int owner=0,Kind kind=Kind.Infantry)=>new(){Id=id,Team=owner,Kind=kind,Hp=100,Position=new(9,9)};
        foreach(int capacity in new[]{2,4,6})
        {
            var office=new OfficeGarrison(new(1,new(10,10),new(2,2),new(9,9),capacity,600));
            var ground=new List<Unit>();
            var remote=Soldier(99);remote.Position=new(4,4);ground.Add(remote);
            check(!office.TryEnter(remote,ground)&&ground.Contains(remote)&&office.Owner==-1,"distant infantry cannot teleport into office");
            var tank=Soldier(98,kind:Kind.Tank);ground.Add(tank);
            check(!office.TryEnter(tank,ground),"vehicles cannot enter office");
            var missing=Soldier(97);
            check(!office.TryEnter(missing,ground)&&office.Occupants.Count==0,"unit absent from ground cannot be duplicated inside office");
            for(int i=0;i<capacity;i++)
            {
                var soldier=Soldier(i,kind:i%2==0?Kind.Infantry:Kind.Rocket);ground.Add(soldier);
                check(office.TryEnter(soldier,ground)&&!ground.Contains(soldier)&&soldier.Revision==1,"eligible infantry transfers exactly once");
                if(i==0)
                {
                    var foreign=Soldier(96,1);ground.Add(foreign);
                    check(!office.TryEnter(foreign,ground)&&office.Owner==0,"occupied office rejects other owner before capacity limit");
                }
            }
            var excess=Soldier(95);ground.Add(excess);
            check(!office.TryEnter(excess,ground)&&office.Occupants.Count==capacity,"office enforces configured capacity");
            check(office.Evacuate(1,ground,_=>new(8,9))==0,"foreign owner cannot evacuate garrison");
            int before=ground.Count;
            check(office.Evacuate(0,ground,_=>null)==0&&ground.Count==before&&office.Occupants.Count==capacity,"blocked exits preserve every occupant");
            int attempts=0;
            int departed=office.Evacuate(0,ground,_=>++attempts==1?new Vector2(8,9):null);
            check(departed==1&&office.Occupants.Count==capacity-1&&ground.Any(u=>u.Id==0&&u.Position==new Vector2(8,9)),"partial evacuation is stable and conserves units");
            check(office.ResolveDamage(599).Length==0&&office.Health==1&&office.Occupants.All(u=>u.Alive),"building absorbs nonlethal damage without hurting occupants");
            var losses=office.ResolveDamage(1);
            check(!office.Alive&&office.Owner==-1&&losses.Length==capacity-1&&losses.All(u=>!u.Alive),"collapse returns all remaining casualties exactly once");
            check(office.ResolveDamage(100).Length==0&&!office.TryEnter(excess,ground),"ruin cannot accept occupants or duplicate casualties");
        }
        var emptying=new OfficeGarrison(new(1,new(10,10),new(2,2),new(9,9),2,600));
        var last=Soldier(1);var lastGround=new List<Unit>{last};emptying.TryEnter(last,lastGround);
        check(emptying.Evacuate(0,lastGround,_=>new(8,9))==1&&emptying.Owner==-1&&lastGround.Count==1,"last evacuation restores neutral ownership without loss");
    }
    private static void RunPreciseEntry(Action<bool,string> check)
    {
        foreach(int revision in new[]{13,14})
        {
            var (s,office,_)=PrismFixture(revision);s.MutableUnits.RemoveAll(u=>!u.Building);
            var walker=s.Spawn(1,Kind.Infantry,office.Plot.Entrance);
            var directions=new[]{Vector2.Left,Vector2.Right,Vector2.Up,Vector2.Down};
            var approach=directions.Select(d=>office.Plot.Entrance+d*2).First(p=>s.CanMoveTo(walker,p)&&s.FindPath(p,office.Plot.Entrance).Count>0);
            var parking=directions.Select(d=>office.Plot.Entrance+d*.9f).First(p=>s.CanMoveTo(walker,p)&&p.DistanceTo(approach)>1.8f);
            var guard=s.Spawn(1,Kind.Infantry,parking);guard.Action="hold";
            walker.Position=approach;s.RefreshVision();
            check(s.EnterOffice(walker,office.Plot.Id,out _,autonomous:true),"office precise-entry fixture accepts a real two-cell route");
            s.Tick(1f/30);
            check(revision==13?walker.Goal!=office.Plot.Entrance:walker.Goal==office.Plot.Entrance,
                "office revision "+revision+": area-rally settling obeys historical entry boundary");
            for(int i=0;i<180;i++)s.Tick(1f/30);
            check(revision==13?office.Occupants.Count==0:office.Occupants.Contains(walker),
                "office revision "+revision+": parked ally cannot silently replace the new entry destination");
        }
    }
    private static void RunWindowVision(Action<bool,string> check)
    {
        foreach(int revision in new[]{12,13})
        {
            var (s,office,prism)=PrismFixture(revision);s.MutableUnits.RemoveAll(u=>!u.Building);
            var soldier=s.Spawn(1,Kind.Infantry,office.Plot.Entrance);office.TryEnter(soldier,s.MutableUnits);
            var center=office.Plot.Position+((Vector2)office.Plot.Footprint-Vector2.One)*.5f;
            var points=new[]{Vector2.Left,Vector2.Right,Vector2.Up,Vector2.Down}.Select(d=>center+d*
                ((d.X!=0?office.Plot.Footprint.X:office.Plot.Footprint.Y)*.5f+.5f)).ToArray();
            var tanks=points.Select(p=>s.Spawn(0,Kind.Tank,p)).ToArray();
            foreach(var tank in tanks)tank.Cooldown=100;
            s.RefreshVision();
            if(revision==12)
            {
                check(tanks.Any(t=>!s.CanSee(1,t)),"old office revision retains entrance-only blind sides");
                continue;
            }
            check(tanks.All(t=>s.CanSee(1,t)),"office windows reveal attackers on all four facades without an outside scout");
            foreach(var tank in tanks)
            {
                foreach(var other in tanks)other.Position=other==tank?points[Array.IndexOf(tanks,tank)]:s.Base(0).Position;
                soldier.Cooldown=0;s.RefreshVision();float hp=tank.Hp;s.Tick(1f/30);
                check(tank.Hp<hp,"office garrison independently fires through facade towards "+tank.Position);
                check(s.Shots.Any(shot=>shot.SourceOfficeId==office.Plot.Id&&shot.SourceOfficeSlot==0&&shot.SourceKind==soldier.Kind&&shot.To==tank.Position),
                    "actual garrison shot retains office and slot launch facts");
            }
            var saved=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(s.Snapshot())));
            check(saved.WorldHash()==s.WorldHash(),"office window vision and memories survive save roundtrip");
            // A separate solid wall beyond a window still blocks the ground observation ray.
            var probe=points[0]+Vector2.Left*2;var blocker=Simulation.Cell(points[0]+Vector2.Left);
            bool added=s.Rocks.Add(blocker);s.RefreshVision();
            check(!s.IsVisible(1,probe),"office window vision does not see through an external rock wall");
            if(added)s.Rocks.Remove(blocker);
        }
    }
    private static void RunAgent(Action<bool,string> check)
    {
        (Simulation World,OfficeGarrison Office,AgentSession Agent) Fixture()
        {
            var seats=MatchParticipants.FreeForAll(2,true).Players.Select(p=>p with{Controller=p.Id==0?ParticipantController.ExternalAgent:ParticipantController.Computer});
            var config=new MatchParticipants(seats,battlefield:(ParticipantMap)5);
            var world=new Simulation(participants:config,adaptiveParticipantLayout:true,officeGarrisons:true){ComputerEnabled=false};
            world.MutableUnits.RemoveAll(u=>!u.Building);world.Teams[0].Credits=0;
            var office=world.Offices.First(o=>world.Units.All(u=>u.Position.DistanceTo(o.Plot.Entrance)>15));
            world.Spawn(0,Kind.Infantry,office.Plot.Entrance);world.Spawn(0,Kind.Infantry,office.Plot.Entrance);
            world.RefreshVision();return(world,office,new AgentSession(world,0));
        }
        bool Submit(AgentSession agent,AgentDecision packet,AgentCandidate c,string request)=>agent.Submit(new(request,packet.Snapshot,new[]{c.Id})).Results.Single().Applied;
        var (world,office,agent)=Fixture();var packet=agent.Decide();
        var enter=packet.Candidates.Single(c=>c.Action=="office-enter"&&c.Target==office.Plot.Id);
        check(enter.Units.Length==2&&Submit(agent,packet,enter,"enter"),"office agent issues bounded infantry entry candidate");
        check(world.Snapshot().OfficeEntries.Count==2,"office agent command uses typed entry intents");
        check(!agent.Decide().Candidates.Any(c=>c.Id==enter.Id&&c.Units.Intersect(enter.Units).Any()),"office agent avoids repeating in-flight entry missions");
        world.Tick(1f/30);
        check(office.Occupants.Count==2,"office agent selected infantry actually enter building");
        using(var observed=System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(agent.Observe())))
        {
            var ownOffice=observed.RootElement.GetProperty("offices").EnumerateArray().Single(v=>v.GetProperty("id").GetInt32()==office.Plot.Id);
            check(ownOffice.GetProperty("crew").GetArrayLength()==2,"office agent sees own indoor crew identities and revisions");
        }
        packet=agent.Decide();var exit=packet.Candidates.Single(c=>c.Action=="office-exit"&&c.Target==office.Plot.Id);
        office.Occupants[0].Revision++;
        check(!Submit(agent,packet,exit,"stale-exit")&&office.Occupants.Count==2,"office agent rejects evacuation after crew revision changes");
        packet=agent.Decide();exit=packet.Candidates.Single(c=>c.Action=="office-exit"&&c.Target==office.Plot.Id);
        int departed=office.Occupants[0].Id;
        office.Evacuate(0,world.MutableUnits,u=>u.Id==departed?office.Plot.Entrance+Vector2.Right:null);
        var newcomer=world.Spawn(0,Kind.Infantry,office.Plot.Entrance);office.TryEnter(newcomer,world.MutableUnits);world.RefreshVision();
        check(!Submit(agent,packet,exit,"changed-crew")&&office.Occupants.Contains(newcomer),
            "office agent rejects old evacuation when a different soldier replaces a crew member");
        packet=agent.Decide();exit=packet.Candidates.Single(c=>c.Action=="office-exit"&&c.Target==office.Plot.Id);
        check(Submit(agent,packet,exit,"exit")&&office.Occupants.Count==0,"fresh office agent evacuation returns crew to ground");

        var (stale,staleOffice,staleAgent)=Fixture();var stalePacket=staleAgent.Decide();
        var staleEntry=stalePacket.Candidates.Single(c=>c.Action=="office-enter"&&c.Target==staleOffice.Plot.Id);
        foreach(var id in staleEntry.Units){var soldier=stale.Get(id)!;stale.Order(soldier,"hold",-1,soldier.Position,"new manual order",manual:true);}
        check(!Submit(staleAgent,stalePacket,staleEntry,"stale-entry")&&stale.Snapshot().OfficeEntries.Count==0,
            "office agent stale reply cannot override newer manual orders");
        var (captured,capturedOffice,capturedAgent)=Fixture();var capturedPacket=capturedAgent.Decide();
        var capturedEntry=capturedPacket.Candidates.Single(c=>c.Action=="office-enter"&&c.Target==capturedOffice.Plot.Id);
        var newEnemy=captured.Spawn(1,Kind.Infantry,capturedOffice.Plot.Entrance);capturedOffice.TryEnter(newEnemy,captured.MutableUnits);captured.RefreshVision();
        check(!Submit(capturedAgent,capturedPacket,capturedEntry,"captured-office")&&captured.Snapshot().OfficeEntries.Count==0,
            "office agent rejects entry after office changes to hostile ownership");

        var (hostile,enemyOffice,enemyAgent)=Fixture();
        var enemy=hostile.Spawn(1,Kind.Infantry,enemyOffice.Plot.Entrance);enemyOffice.TryEnter(enemy,hostile.MutableUnits);hostile.RefreshVision();
        var attackPacket=enemyAgent.Decide();var attack=attackPacket.Candidates.Single(c=>c.Action=="office-attack"&&c.Target==enemyOffice.Plot.Id);
        check(enemyAgent.HasVisibleThreat(),"office agent recognizes a visible hostile garrison as nearby danger");
        using(var observed=System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(enemyAgent.Observe())))
        {
            var enemyFact=observed.RootElement.GetProperty("offices").EnumerateArray().Single(v=>v.GetProperty("id").GetInt32()==enemyOffice.Plot.Id);
            check(enemyFact.GetProperty("occupants").ValueKind==System.Text.Json.JsonValueKind.Null&&enemyFact.GetProperty("crew").GetArrayLength()==0,
                "office agent never receives enemy garrison count or identities");
        }
        Array.Clear(hostile.Visible);
        var before=System.Text.Json.JsonSerializer.Serialize(enemyAgent.Observe());var key=enemyAgent.DecisionStateKey();
        enemyOffice.ResolveDamage(100);
        check(before==System.Text.Json.JsonSerializer.Serialize(enemyAgent.Observe())&&key==enemyAgent.DecisionStateKey(),
            "hidden office damage changes neither agent observation nor decision key");
        check(!Submit(enemyAgent,attackPacket,attack,"hidden-attack"),"office agent rejects attack when visibility is lost during request");
        hostile.RefreshVision();attackPacket=enemyAgent.Decide();attack=attackPacket.Candidates.Single(c=>c.Action=="office-attack"&&c.Target==enemyOffice.Plot.Id);
        check(Submit(enemyAgent,attackPacket,attack,"attack")&&hostile.Snapshot().OfficeAttacks.Count==2,"office agent applies refreshed visible hostile attack candidate");

        AgentSession? replayAgent=null;int officeId=-1;
        Simulation ReplayWorld(){var fixture=Fixture();replayAgent=fixture.Agent;officeId=fixture.Office.Plot.Id;return fixture.World;}
        var (_,report)=ReplayRunner.RecordAndVerify("office external agent",ReplayWorld,120,(_,tick)=>
        {
            if(tick is not (0 or 60))return;
            var decision=replayAgent!.Decide();var action=tick==0?"office-enter":"office-exit";
            var candidate=decision.Candidates.Single(c=>c.Action==action&&c.Target==officeId);
            if(!Submit(replayAgent,decision,candidate,"replay-"+tick))throw new Exception("Agent replay office command rejected");
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"office external candidate commands replay deterministically: "+report);
    }
    private static void RunComputer(Action<bool,string> check)
    {
        var detour=new Simulation(21,officeGarrisons:true){ComputerEnabled=false};
        detour.MutableUnits.RemoveAll(u=>!u.Building);detour.Rocks.Clear();detour.Water.Clear();
        Array.Clear(detour.Elevation);Array.Clear(detour.RampCell);
        var nearOffice=detour.Offices.First(o=>o.Plot.Entrance.X>30&&o.Plot.Entrance.Y>30&&o.Plot.Entrance.Y<detour.Height-30&&
            detour.Units.All(u=>u.Position.DistanceTo(o.Plot.Entrance)>25));
        var door=nearOffice.Plot.Entrance;int barrierX=(int)door.X-1;
        for(int y=0;y<detour.Height;y++)if(y!=(int)door.Y+20)detour.Rocks.Add(new(barrierX,y));
        var distantGuard=detour.Spawn(1,Kind.Infantry,door+Vector2.Left*2);
        detour.Spawn(1,Kind.Wisp,door);detour.RefreshVision();
        var longRoute=detour.FindPath(distantGuard.Position,door);
        check(longRoute.Count>0&&Simulation.PathLength(distantGuard.Position,longRoute)>40,
            "office AI route fixture: a nearby office requires a long shoreline detour");
        ulong untouched=detour.WorldHash();
        check(!detour.EnterOffice(distantGuard,nearOffice.Plot.Id,out _,autonomous:true),
            "office AI rejects a long actual route to a geometrically nearby office");
        check(detour.WorldHash()==untouched&&detour.Snapshot().OfficeEntries.Count==0,
            "office AI detour rejection reserves no slot and leaves existing orders intact");
        check(detour.EnterOffice(distantGuard,nearOffice.Plot.Id,out _)&&distantGuard.Source=="Player",
            "manual office orders retain the ability to take a long detour");
        detour.Order(distantGuard,"hold",-1,distantGuard.Position,"Cancel detour",true);
        detour.Rocks.Remove(new(barrierX,(int)door.Y));
        check(detour.EnterOffice(distantGuard,nearOffice.Plot.Id,out _,autonomous:true),
            "office AI accepts the same nearby office once a short route opens");
        // Reproduce a later replan around a newly blocked crossing, after admission.
        detour.Rocks.Add(new(barrierX,(int)door.Y));
        distantGuard.Path=detour.FindPath(distantGuard.Position,door);
        distantGuard.LockUntil=0;detour.ComputerEnabled=true;detour.TickComputerOffices(1);
        check(detour.Snapshot().OfficeEntries.All(e=>e.UnitId!=distantGuard.Id||e.OfficeId!=nearOffice.Plot.Id),
            "office AI releases an accepted entry when its actual route later becomes a long detour");
        check(detour.EnterOffice(distantGuard,nearOffice.Plot.Id,out _),"explicit long entry remains available after automatic release");
        detour.TickComputerOffices(1);
        check(detour.Snapshot().OfficeEntries.Any(e=>e.UnitId==distantGuard.Id)&&distantGuard.Source=="Player",
            "office AI route review never cancels an explicit player's long entry");
        (Simulation World,OfficeGarrison Office,Unit[] Soldiers) Fixture(int revision=12)
        {
            var (world,_,_)=PrismFixture(revision);
            world.MutableUnits.RemoveAll(u=>!u.Building);
            var office=world.Offices.First(o=>o.Plot.Capacity==6&&world.Units.All(u=>u.Position.DistanceTo(o.Plot.Entrance)>20));
            var soldiers=Enumerable.Range(0,6).Select(_=>world.Spawn(1,Kind.Infantry,office.Plot.Entrance)).ToArray();
            foreach(var soldier in soldiers){soldier.Source="Pending";soldier.Action="hold";}
            world.ComputerEnabled=true;world.RefreshVision();return(world,office,soldiers);
        }
        var (sim,site,troops)=Fixture();sim.Recording=true;
        sim.TickComputerOffices(1);
        var entries=sim.Snapshot().OfficeEntries;
        check(entries.Count==2&&entries.All(e=>e.OfficeId==site.Plot.Id),"office AI reserves one third of infantry and chooses nearest visible office");
        check(troops.Take(2).All(u=>u.Source=="Rules"&&!float.IsPositiveInfinity(u.LockUntil))&&sim.Replay.Count==0,
            "office AI intent does not acquire player locks or duplicate external replay inputs");
        sim.TickComputerOffices(1);
        check(sim.Snapshot().OfficeEntries.Count==2,"office AI counts inbound troops before assigning more slots");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(restored.WorldHash()==sim.WorldHash(),"office AI in-flight orders save exactly");
        for(int i=0;i<30;i++){sim.Tick(1f/30);restored.Tick(1f/30);}
        check(restored.WorldHash()==sim.WorldHash()&&site.Occupants.Count==2,"office AI ingress continues deterministically after restore");
        var manual=troops.First(u=>sim.Units.Contains(u));manual.Position=site.Plot.Entrance;
        check(new BattleCommands(sim).Execute(new EnterOfficeCommand(1,manual.Id,site.Plot.Id),out _),"manual crew can join computer-held office");
        sim.Tick(1f/30);
        check(site.Occupants.Contains(manual),"manual crew reaches shared office");
        site.ResolveDamage(site.Health-site.Plot.MaximumHealth*.25f);sim.RefreshVision();sim.Replay.Clear();
        sim.TickComputerOffices(1);
        check(site.Occupants.Count==1&&site.Occupants.Contains(manual)&&troops.Take(2).All(u=>sim.Units.Contains(u)&&u.Action=="retreat"),
            "office AI evacuates its own endangered crew without overriding manual occupants");
        check(sim.Replay.Count==0,"autonomous evacuation adds no external replay input");

        var (reserve,reserveSite,reserveTroops)=Fixture();
        reserve.TickComputerOffices(1);
        for(int i=0;i<30;i++)reserve.Tick(1f/30);
        reserve.MutableUnits.RemoveAll(u=>reserveTroops.Skip(3).Contains(u));
        reserve.TickComputerOffices(1);
        check(reserveSite.Occupants.Count==1&&reserveTroops.Count(reserve.Units.Contains)==2,
            "office AI restores two mobile infantry after ground casualties without emptying the strongpoint");
        check(reserveTroops.Take(2).Single(reserve.Units.Contains).Action=="advance",
            "released office guard resumes the ground offensive instead of immediately reentering");
        var reserveCopy=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(reserve.Snapshot())));
        for(int i=0;i<90;i++){reserve.TickHybridAi();reserve.Tick(1f/30);reserveCopy.TickHybridAi();reserveCopy.Tick(1f/30);}
        check(reserve.WorldHash()==reserveCopy.WorldHash(),"office reserve rebalance survives save/load without new hidden state");

        var (incoming,_,incomingTroops)=Fixture();
        incoming.TickComputerOffices(1);
        incoming.MutableUnits.RemoveAll(u=>incomingTroops.Skip(3).Contains(u));
        incoming.TickComputerOffices(1);
        check(incoming.Snapshot().OfficeEntries.Count==1&&incomingTroops[1].Action=="advance",
            "office AI cancels excess inbound assignments before displacing existing defenders");
        var (manualReserve,manualSite,manualTroops)=Fixture();
        manualReserve.TickComputerOffices(1);
        for(int i=0;i<30;i++)manualReserve.Tick(1f/30);
        manualReserve.MutableUnits.RemoveAll(u=>manualTroops.Skip(2).Contains(u));
        var retained=manualSite.Occupants[0];retained.Source="Player";retained.LockUntil=float.PositiveInfinity;
        manualReserve.TickComputerOffices(1);
        check(manualSite.Occupants.Count==1&&manualSite.Occupants[0]==retained,
            "office reserve rebalance leaves manual occupants even when they exceed the AI budget");
        var (blockedReserve,blockedSite,blockedTroops)=Fixture();
        blockedReserve.TickComputerOffices(1);
        for(int i=0;i<30;i++)blockedReserve.Tick(1f/30);
        blockedReserve.MutableUnits.RemoveAll(u=>blockedTroops.Skip(2).Contains(u));
        foreach(var cell in WorldAtlas.BuildingPerimeter(Simulation.Cell(blockedSite.Plot.Position),blockedSite.Plot.Footprint))
            blockedReserve.Rocks.Add(cell);
        blockedReserve.TickComputerOffices(1);
        check(blockedSite.Occupants.Count==2,"office reserve rebalance never teleports crew through blocked exits");

        var (hidden,hiddenOffice,_)=Fixture();Array.Clear(hidden.Visible);hidden.TickComputerOffices(1);
        check(hidden.Snapshot().OfficeEntries.Count==0,"office AI cannot select hidden offices from live world state");
        var (locked,_,lockedTroops)=Fixture();
        foreach(var soldier in lockedTroops){soldier.Source="Player";soldier.LockUntil=float.PositiveInfinity;}
        locked.TickComputerOffices(1);
        check(locked.Snapshot().OfficeEntries.Count==0,"office AI preserves manually locked infantry");
        foreach(var soldier in lockedTroops){soldier.Source="Ollama";soldier.LockUntil=0;}
        locked.TickComputerOffices(1);
        check(locked.Snapshot().OfficeEntries.Count==0,"office AI preserves model missions after lock expiry");
        var (old,_,_)=Fixture(11);old.TickComputerOffices(1);
        check(old.Snapshot().OfficeEntries.Count==0,"revision eleven retains historical director behavior");

        var (assault,target,defenders)=Fixture();
        assault.MutableUnits.RemoveAll(u=>!u.Building);
        var defender=assault.Spawn(0,Kind.Infantry,target.Plot.Entrance);defender.Cooldown=1000;
        target.TryEnter(defender,assault.MutableUnits);
        var tank=assault.Spawn(1,Kind.Tank,target.Plot.Entrance);tank.Source="Pending";
        assault.RefreshVision();assault.TickComputerOffices(1);
        check(assault.Snapshot().OfficeAttacks.Any(e=>e.UnitId==tank.Id&&e.OfficeId==target.Plot.Id)&&tank.Source=="Rules",
            "office AI assigns a heavy weapon against visible hostile occupants");
        var before=target.Health;
        for(int i=0;i<60;i++)assault.Tick(1f/30);
        check(target.Health<before,"computer-directed tank reaches a firing position and damages the office");
        target.ResolveDamage(target.Health-1); // Let normal combat perform the final collapse and task cleanup.
        for(int i=0;i<180;i++)assault.Tick(1f/30);
        assault.TickComputerOffices(1);
        check(!target.Alive&&tank.Source=="Pending","office AI returns completed assault troops to standing-order pool");

        Simulation ReplayWorld()=>Fixture().World;
        var (_,report)=ReplayRunner.RecordAndVerify("office computer garrison",ReplayWorld,300,(_,_)=>{},s=>s.TickHybridAi());
        check(report.Contains("REPLAY_MATCH_OK"),"office AI with hybrid layer replays without duplicate commands: "+report);
    }
    private static void RunExitThreats(Action<bool,string> check)
    {
        var (world,office,_)=PrismFixture(14);
        world.MutableUnits.RemoveAll(u=>!u.Building);
        var defender=world.Spawn(0,Kind.Rocket,office.Plot.Entrance);
        check(office.TryEnter(defender,world.MutableUnits),"exit safety fixture has an occupied hostile office");
        var soldier=world.Spawn(1,Kind.Infantry,office.Plot.Entrance);
        var point=(from x in Enumerable.Range(0,world.Width) from y in Enumerable.Range(0,world.Height)
            let p=new Vector2(x,y) let window=Simulation.OfficeWindow(office,p)
            where p.DistanceTo(window)>=3&&p.DistanceTo(window)<=4&&world.CanMoveTo(soldier,p)&&world.ClearShot(window,p)
            orderby p.DistanceSquaredTo(office.Plot.Entrance),y,x select p).First();
        soldier.Position=point;soldier.Goal=point;world.RefreshVision();
        float hp=soldier.Hp;world.Tick(1f/30);
        check(soldier.Hp<hp,"exit safety candidate is actually covered by hostile window fire");
        check(!world.SafeOfficeExit(soldier,point),"automatic evacuation rejects visible hostile office fire coverage");
        var known=world.ObserveOffice(1,office.Plot.Id);defender.Kind=Kind.Infantry;defender.Cooldown=100;
        check(known==world.ObserveOffice(1,office.Plot.Id)&&!world.SafeOfficeExit(soldier,point),
            "exit safety does not infer hidden crew weapons or cooldown from a visible office");

        var wall=Simulation.Cell(Simulation.OfficeWindow(office,point).Lerp(point,.5f));
        world.Rocks.Add(wall);
        check(world.SafeOfficeExit(soldier,point),"solid cover allows an exit outside hostile office line of fire");
        world.Rocks.Remove(wall);
        soldier.Team=0;
        check(world.SafeOfficeExit(soldier,point),"friendly office fire never blocks an automatic exit");
        soldier.Team=1;Array.Clear(world.Visible);
        check(world.SafeOfficeExit(soldier,point),"unseen hostile office state cannot influence automatic exit choice");
        office.ResolveDamage(office.Health);
        check(world.SafeOfficeExit(soldier,point),"hidden office collapse does not change the exit decision");
    }
    internal static (Simulation World,OfficeGarrison Office,Unit Tower) DefenseFixture(Kind kind,int revision=11)
    {
        var (sim,office,prism)=PrismFixture(revision);sim.MutableUnits.Remove(prism);
        var tower=sim.Spawn(0,kind,office.Plot.Entrance);
        for(int i=0;i<6;i++)sim.Spawn(0,Kind.PowerPlant,sim.Base(0).Position+new Vector2(6+i,0));
        var soldier=sim.Spawn(1,Kind.Infantry,office.Plot.Entrance);soldier.Cooldown=1000;
        if(!office.TryEnter(soldier,sim.MutableUnits))throw new Exception("Defense fixture ingress failed");
        sim.RefreshVision();return(sim,office,tower);
    }
    private static void RunDefense(Action<bool,string> check)
    {
        foreach(var kind in new[]{Kind.Turret,Kind.PhotonArray})
        {
            var (sim,office,tower)=DefenseFixture(kind);var start=tower.Position;
            check(new BattleCommands(sim).Execute(new AttackOfficeCommand(0,tower.Id,office.Plot.Id),out _),kind+": tower accepts in-range office attack");
            for(int i=0;i<60&&office.Health==office.Plot.MaximumHealth;i++)sim.Tick(1f/30);
            check(office.Health<office.Plot.MaximumHealth&&tower.Position==start&&tower.Path.Count==0,kind+": tower damages office without moving");
            var far=sim.Offices.First(o=>o.Plot.Entrance.DistanceTo(start)>30);
            sim.Spawn(0,Kind.Wisp,far.Plot.Entrance);sim.RefreshVision();
            check(!new BattleCommands(sim).Execute(new AttackOfficeCommand(0,tower.Id,far.Plot.Id),out _)&&tower.Position==start,
                kind+": out-of-range office command never creates a tower movement mission");
            var (automatic,autoOffice,autoTower)=DefenseFixture(kind);
            for(int i=0;i<60&&autoOffice.Health==autoOffice.Plot.MaximumHealth;i++)automatic.Tick(1f/30);
            check(autoOffice.Health<autoOffice.Plot.MaximumHealth,kind+": automatically attacks visible hostile garrison");
            var (disabled,disabledOffice,disabledTower)=DefenseFixture(kind);disabledTower.DisabledUntil=10;
            new BattleCommands(disabled).Execute(new AttackOfficeCommand(0,disabledTower.Id,disabledOffice.Plot.Id),out _);
            for(int i=0;i<40;i++)disabled.Tick(1f/30);
            check(disabledOffice.Health==disabledOffice.Plot.MaximumHealth,kind+": disabled tower cannot bypass EMP through office command");
        }
        foreach(var kind in new[]{Kind.Sentinel,Kind.Aegis})
        {
            var (sim,office,tower)=DefenseFixture(kind);
            check(!new BattleCommands(sim).Execute(new AttackOfficeCommand(0,tower.Id,office.Plot.Id),out _),kind+": air/missile-only defense cannot attack office");
            for(int i=0;i<40;i++)sim.Tick(1f/30);
            check(office.Health==office.Plot.MaximumHealth,kind+": no automatic ground damage");
        }
        var (charged,chargedOffice,chargedTower)=DefenseFixture(Kind.PhotonArray);
        new BattleCommands(charged).Execute(new AttackOfficeCommand(0,chargedTower.Id,chargedOffice.Plot.Id),out _);
        for(int i=0;i<15;i++)charged.Tick(1f/30);
        check(chargedOffice.Health==chargedOffice.Plot.MaximumHealth&&chargedTower.PhotonCharge>.4f&&charged.Shots.All(s=>!s.Photon),
            "office photon array needs a full second and emits no premature beam");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(charged.Snapshot())));
        check(restored.WorldHash()==charged.WorldHash(),"photon office target and partial charge save exactly");
        for(int i=0;i<30;i++){charged.Tick(1f/30);restored.Tick(1f/30);}
        check(restored.WorldHash()==charged.WorldHash()&&chargedOffice.Health<chargedOffice.Plot.MaximumHealth,"photon office charge continuation fires deterministically");
        var (linked,linkedOffice,lead)=DefenseFixture(Kind.PhotonArray);
        var helpers=new[]{linked.Spawn(0,Kind.PhotonArray,lead.Position),linked.Spawn(0,Kind.PhotonArray,lead.Position)};
        for(int i=0;i<60&&linkedOffice.Health==linkedOffice.Plot.MaximumHealth;i++)linked.Tick(1f/30);
        check(MathF.Abs(linkedOffice.Plot.MaximumHealth-linkedOffice.Health-lead.Variant.Weapon.StructureDamage*2)<.001f&&
            linked.Shots.Count(s=>s.Photon&&s.PhotonLink)==2&&helpers.All(u=>u.Cooldown>0),
            "office photon volley consumes two helpers and deals one double-strength structure hit");
        var (low,lowOffice,lowTower)=DefenseFixture(Kind.PhotonArray);
        low.MutableUnits.RemoveAll(u=>u.Team==0&&u.Kind==Kind.PowerPlant);
        new BattleCommands(low).Execute(new AttackOfficeCommand(0,lowTower.Id,lowOffice.Plot.Id),out _);
        for(int i=0;i<60;i++)low.Tick(1f/30);
        check(lowOffice.Health==lowOffice.Plot.MaximumHealth&&lowTower.PhotonCharge==0,"low power blocks office photon charge and fire");
        var (turret,site,battery)=DefenseFixture(Kind.Turret);turret.MutableUnits.RemoveAll(u=>u.Team==0&&u.Kind==Kind.PowerPlant);
        turret.Tick(1f/30);
        check(site.Health<site.Plot.MaximumHealth&&MathF.Abs(battery.Cooldown-Combat.Reload(battery)/turret.Efficiency(0))<.001f,
            "ordinary defense turret retains low-power reload penalty against offices");
        var legacy=DefenseFixture(Kind.PhotonArray,10);
        check(!new BattleCommands(legacy.World).Execute(new AttackOfficeCommand(0,legacy.Tower.Id,legacy.Office.Plot.Id),out _),"revision ten retains old defensive attacker roster");
        int id=-1,officeId=-1;
        Simulation ReplayWorld(){var f=DefenseFixture(Kind.PhotonArray);id=f.Tower.Id;officeId=f.Office.Plot.Id;return f.World;}
        var (_,report)=ReplayRunner.RecordAndVerify("office photon defense",ReplayWorld,300,(world,tick)=>
        {
            if(tick==0&&!new BattleCommands(world).Execute(new AttackOfficeCommand(0,id,officeId),out var error))throw new Exception(error);
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"office defensive tower replay: "+report);
    }
    internal static (Simulation World,OfficeGarrison Office,Unit Soldier,Unit Target) EmpFixture(int revision=10)
    {
        var (sim,office,prism)=PrismFixture(revision);sim.MutableUnits.Remove(prism);
        sim.Teams[0].Faction=Faction.Veil;sim.Teams[0].SupportReadyAt=0;
        sim.Spawn(0,Kind.Factory,sim.Base(0).Position+new Vector2(4,0));
        for(int i=0;i<4;i++)sim.Spawn(0,Kind.PowerPlant,sim.Base(0).Position+new Vector2(6+i,0));
        var soldier=sim.Spawn(1,Kind.Infantry,office.Plot.Entrance);soldier.Cooldown=100;
        if(!office.TryEnter(soldier,sim.MutableUnits))throw new Exception("EMP fixture ingress failed");
        var target=sim.Spawn(0,Kind.Tank,office.Plot.Entrance);target.Hp=10000;target.Cooldown=100;
        sim.RefreshVision();return(sim,office,soldier,target);
    }
    private static void RunEmp(Action<bool,string> check)
    {
        var (sim,office,soldier,target)=EmpFixture();
        var center=office.Plot.Position+((Vector2)office.Plot.Footprint-Vector2.One)*.5f;
        check(new BattleCommands(sim).Execute(new PowerCommand(0,BattlePower.Support,center),out _),"Veil EMP command accepts visible occupied office");
        sim.Tick(1f/30);check(office.DisabledUntil==0,"EMP telegraph does not disable office early");
        for(int i=0;i<90&&office.DisabledUntil==0;i++)sim.Tick(1f/30);
        check(office.DisabledUntil>sim.Time&&MathF.Abs(office.DisabledUntil-sim.Time-10)<.05f,"EMP activates for ten seconds on the building");
        soldier.Cooldown=0;float hp=target.Hp;sim.Tick(1f/30);
        check(target.Hp==hp,"disabled office cannot fire even with a ready occupant");
        var snapshot=SaveGame.Encode(sim.Snapshot());var restored=Simulation.Restore(SaveGame.Decode(snapshot));
        check(restored.WorldHash()==sim.WorldHash(),"office EMP and observed expiry save exactly");
        for(int i=0;i<30;i++){sim.Tick(1f/30);restored.Tick(1f/30);}
        check(restored.WorldHash()==sim.WorldHash()&&target.Hp==hp,"EMP continuation remains deterministic without shots");
        for(int i=0;i<360&&target.Hp==hp;i++)sim.Tick(1f/30);
        check(sim.Time>=office.DisabledUntil&&target.Hp<hp,"garrison resumes actual fire after EMP expires");
        foreach(float? bad in new float?[]{null,-1,float.PositiveInfinity,10000})
        {
            var invalid=SaveGame.Decode(snapshot);invalid.Offices.First(o=>o.Id==office.Plot.Id).DisabledUntil=bad;bool rejected=false;
            try{SaveGame.Decode(SaveGame.Encode(invalid));}catch(System.IO.InvalidDataException){rejected=true;}catch(System.ArgumentException){rejected=true;}
            check(rejected,"invalid office EMP timer rejected: "+bad);
        }
        var (leave,leaveOffice,leaveSoldier,leaveTarget)=EmpFixture();leaveOffice.DisableWeaponsUntil(10);
        check(new BattleCommands(leave).Execute(new EvacuateOfficeCommand(1,leaveOffice.Plot.Id),out _),"EMP does not trap occupants inside office");
        check(leaveSoldier.DisabledUntil==0&&leave.Units.Any(u=>u.Id==leaveSoldier.Id),"evacuated infantry does not carry building EMP timer");
        leaveSoldier.Position=leaveOffice.Plot.Entrance;
        check(new BattleCommands(leave).Execute(new EnterOfficeCommand(1,leaveSoldier.Id,leaveOffice.Plot.Id),out _),"disabled office still accepts eligible infantry");
        leave.Tick(1f/30);leaveSoldier.Cooldown=0;hp=leaveTarget.Hp;leave.Tick(1f/30);
        check(leaveOffice.Occupants.Count==1&&leaveTarget.Hp==hp,"exit and re-entry cannot bypass building EMP");
        var (hidden,hiddenOffice,hiddenSoldier,hiddenTarget)=EmpFixture();
        var seen=new BattleQueries(hidden).Office(0,hiddenOffice.Plot.Id);check(seen?.DisabledUntil==0,"visible office query includes observed EMP state");
        foreach(var unit in hidden.Units.Where(u=>u.Team==0&&!u.Building))unit.Position=hidden.Base(0).Position;
        hidden.RefreshVision();hiddenOffice.DisableWeaponsUntil(10);
        check(new BattleQueries(hidden).Office(0,hiddenOffice.Plot.Id)?.DisabledUntil==0,"hidden EMP expiry does not leak through remembered query");
        var old=EmpFixture(9);var caster=old.World.Units.First(u=>u.Team==0&&u.Kind==Kind.Factory);
        old.World.Supports.Add(new(0,caster.Id,old.Office.Plot.Entrance,Faction.Veil,0));old.World.Tick(1f/30);
        check(old.Office.DisabledUntil==0&&old.World.Snapshot().Offices.All(o=>o.DisabledUntil==null),"revision nine keeps old immunity and omits EMP snapshot field");
        Vector2 point=Vector2.Zero;
        Simulation ReplayWorld(){var f=EmpFixture();point=f.Office.Plot.Entrance;return f.World;}
        var (_,report)=ReplayRunner.RecordAndVerify("office EMP",ReplayWorld,450,(world,tick)=>
        {
            if(tick==0&&!new BattleCommands(world).Execute(new PowerCommand(0,BattlePower.Support,point),out var error))throw new Exception(error);
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"office EMP activation and expiry replay: "+report);
    }
    private static void RunSignal(Action<bool,string> check)
    {
        (Simulation World,OfficeGarrison Office,Unit Soldier,Unit Source,Vector2 Center) Fixture(int revision=9)
        {
            var sim=new Simulation(21,playerFaction:Faction.Resonance,officeGarrisons:true,officeRulesRevision:revision){ComputerEnabled=false};
            sim.Teams[0].SupportReadyAt=0;
            sim.MutableUnits.RemoveAll(u=>!u.Building);
            var office=sim.Offices.First(o=>o.Plot.Capacity==6&&sim.Units.All(u=>u.Position.DistanceTo(o.Plot.Entrance)>20));
            var source=sim.Spawn(0,Kind.Factory,sim.Base(0).Position+new Vector2(4,0));
            for(int i=0;i<4;i++)sim.Spawn(0,Kind.PowerPlant,sim.Base(0).Position+new Vector2(6+i,0));
            var soldier=sim.Spawn(1,Kind.Infantry,office.Plot.Entrance);soldier.Cooldown=10;
            if(!office.TryEnter(soldier,sim.MutableUnits))throw new Exception("Signal fixture ingress failed");
            var center=office.Plot.Position+((Vector2)office.Plot.Footprint-Vector2.One)*.5f;
            sim.Spawn(0,Kind.Wisp,center);sim.RefreshVision();return(sim,office,soldier,source,center);
        }
        foreach(bool superweapon in new[]{false,true})
        {
            var (sim,office,soldier,source,center)=Fixture();
            sim.Supports.Add(new(0,source.Id,center,Faction.Resonance,0,superweapon));
            float before=soldier.Cooldown;sim.Tick(1f/30);
            float rate=superweapon?.25f:.5f;
            check(MathF.Abs(before-soldier.Cooldown-rate/30)<.00001f,"garrison recovery uses "+(superweapon?"signal storm quarter":"suppression half")+" rate");
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
            for(int i=0;i<30;i++){sim.Tick(1f/30);restored.Tick(1f/30);}
            check(sim.WorldHash()==restored.WorldHash(),"garrison signal effect saves without a hidden timer");
            source.DisabledUntil=100;before=soldier.Cooldown;sim.Tick(1f/30);
            check(MathF.Abs(before-soldier.Cooldown-1f/30)<.00001f,"disabled signal source restores garrison recovery");
        }
        foreach(int revision in new[]{8,9})
        {
            var (sim,office,soldier,source,center)=Fixture(revision);
            var field=center+(center-office.Plot.Entrance).Normalized()*2.5f;
            check(field.DistanceTo(office.Plot.Entrance)>Simulation.SignalSuppressionRadius,"signal geometry fixture separates office centre from old doorway position");
            sim.Supports.Add(new(0,source.Id,field,Faction.Resonance,0));
            float before=soldier.Cooldown;sim.Tick(1f/30);
            check(MathF.Abs(before-soldier.Cooldown-(revision==9?.5f:1f)/30)<.00001f,"office signal uses versioned centre geometry, revision "+revision);
        }
        var (leave,leaveOffice,leaveSoldier,leaveSource,leaveCenter)=Fixture();
        leave.Supports.Add(new(0,leaveSource.Id,leaveCenter,Faction.Resonance,0));
        check(new BattleCommands(leave).Execute(new EvacuateOfficeCommand(1,leaveOffice.Plot.Id),out _),"suppressed garrison can evacuate normally");
        leaveSoldier.Position=leaveCenter+new Vector2(15,0);float prior=leaveSoldier.Cooldown;leave.Tick(1f/30);
        check(MathF.Abs(prior-leaveSoldier.Cooldown-1f/30)<.00001f,"evacuated infantry outside field uses ordinary ground recovery");
        var (friendly,friendlyOffice,friendlySoldier,friendlySource,friendlyCenter)=Fixture();
        friendlySource.Team=1;friendly.Supports.Add(new(1,friendlySource.Id,friendlyCenter,Faction.Resonance,0));
        for(int i=0;i<4;i++)friendly.Spawn(1,Kind.PowerPlant,friendly.Base(1).Position+new Vector2(6+i,0));
        prior=friendlySoldier.Cooldown;friendly.Tick(1f/30);
        check(MathF.Abs(prior-friendlySoldier.Cooldown-1f/30)<.00001f,"friendly signal field does not suppress own garrison");
        var (command,commandOffice,commandSoldier,commandSource,commandCenter)=Fixture();
        check(new BattleCommands(command).Execute(new PowerCommand(0,BattlePower.Support,commandCenter),out var supportError),"resonance support can target currently visible office centre: "+supportError);
        prior=commandSoldier.Cooldown;command.Tick(1f/30);
        check(MathF.Abs(prior-commandSoldier.Cooldown-1f/30)<.00001f,"support telegraph does not suppress garrison early");
        Vector2 point=Vector2.Zero;
        Simulation ReplayWorld(){var f=Fixture();point=f.Center;return f.World;}
        var (_,report)=ReplayRunner.RecordAndVerify("office signal suppression",ReplayWorld,360,(world,tick)=>
        {
            if(tick==0&&!new BattleCommands(world).Execute(new PowerCommand(0,BattlePower.Support,point),out var error))throw new Exception(error);
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"office suppression activation and expiry replay: "+report);
    }
    private static void RunPowers(Action<bool,string> check)
    {
        (Simulation World,OfficeGarrison Office) Fixture(int revision=8,int owner=1)
        {
            var (sim,office,prism)=PrismFixture(revision);sim.MutableUnits.Remove(prism);
            var soldier=sim.Spawn(owner,Kind.Infantry,office.Plot.Entrance);soldier.Cooldown=100;
            if(!office.TryEnter(soldier,sim.MutableUnits))throw new Exception("Power fixture could not garrison office");
            sim.RefreshVision();return(sim,office);
        }
        Vector2 Center(OfficeGarrison office)=>office.Plot.Position+((Vector2)office.Plot.Footprint-Vector2.One)*.5f;
        foreach(int owner in new[]{0,1})
        {
            var (sim,office)=Fixture(owner:owner);float hp=office.Health;
            sim.DetonateWarhead(new(0,Vector2.Zero,Center(office),0,0,true,true));
            check(hp-office.Health==Simulation.NukeCenterDamage,"warhead damages office at centre, including friendly owner "+owner);
        }
        var (protectedWorld,protectedOffice)=Fixture();
        var emitter=protectedWorld.Spawn(1,Kind.FieldEmitter,protectedWorld.Base(1).Position+new Vector2(4,0));
        protectedWorld.Fields.Add(new(1,emitter.Id,Center(protectedOffice),0,10));
        protectedWorld.Fields.Clear();
        for(int i=0;i<4;i++)protectedWorld.Spawn(1,Kind.PowerPlant,protectedWorld.Base(1).Position+new Vector2(6+i,0));
        protectedWorld.Teams[1].FieldEmitter=emitter.Id;protectedWorld.Teams[1].FieldCharge=Simulation.FieldChargeSeconds;protectedWorld.Teams[1].FieldChargedAt=0;
        protectedWorld.RefreshVision();
        check(new BattleCommands(protectedWorld).Execute(new PowerCommand(1,BattlePower.Field,Center(protectedOffice)),out _),"field command accepts visible office footprint rather than requiring adjacent bare ground");
        float protectedHp=protectedOffice.Health;
        protectedWorld.DetonateWarhead(new(0,Vector2.Zero,Center(protectedOffice),0,0,true,true));
        check(protectedOffice.Health==protectedHp,"owner field protects office against warhead");
        var tank=protectedWorld.Spawn(0,Kind.Tank,protectedOffice.Plot.Entrance);tank.Hp=10000;
        new BattleCommands(protectedWorld).Execute(new AttackOfficeCommand(0,tank.Id,protectedOffice.Plot.Id),out _);
        protectedWorld.Tick(1f/30);
        check(protectedOffice.Health==protectedHp,"same field protects office against direct tank volley");
        var saved=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(protectedWorld.Snapshot())));
        check(saved.WorldHash()==protectedWorld.WorldHash(),"protected office and radiation state save exactly");
        for(int i=0;i<20;i++){protectedWorld.Tick(1f/30);saved.Tick(1f/30);}
        check(saved.WorldHash()==protectedWorld.WorldHash()&&protectedOffice.Health==protectedHp,"protected office continuation preserves field and radiation timing");
        protectedWorld.Fields.Clear();tank.Cooldown=0;protectedWorld.Tick(1f/30);
        check(protectedOffice.Health<protectedHp,"office takes damage again after field removal");
        foreach(int owner in new[]{0,1})
        {
            var (sim,office)=Fixture(owner:owner);float hp=office.Health;
            var caster=sim.Spawn(0,Kind.StormConduit,sim.Base(0).Position+new Vector2(4,0));
            sim.Storms.Add(new(0,caster.Id,Center(office),0,6,0,0));sim.Tick(1f/30);
            check(hp-office.Health==(owner==0?0:Simulation.StormBuildingDamage),"storm preserves allied office and damages hostile building once per pulse, owner "+owner);
        }
        var (radiation,refuge)=Fixture();float crewHp=refuge.Occupants[0].Hp;
        radiation.Radiation.Add(new(Center(refuge),15,0));
        for(int i=0;i<35;i++)radiation.Tick(1f/30);
        check(refuge.Health==refuge.Plot.MaximumHealth&&refuge.Occupants[0].Hp==crewHp,"intact office shelters garrison from ground radiation without taking structural radiation damage");
        var (old,oldOffice)=Fixture(7);float oldHp=oldOffice.Health;
        old.DetonateWarhead(new(0,Vector2.Zero,Center(oldOffice),0,0,true,true));
        check(oldOffice.Health==oldHp,"revision seven warhead retains old office immunity");
        Vector2 replayPoint=Vector2.Zero;
        Simulation ReplayWorld()
        {
            var (sim,office)=Fixture();replayPoint=Center(office);
            var silo=sim.Spawn(0,Kind.MissileSilo,sim.Base(0).Position+new Vector2(4,0));
            for(int i=0;i<4;i++)sim.Spawn(0,Kind.PowerPlant,sim.Base(0).Position+new Vector2(6+i,0));
            sim.Teams[0].NukeSilo=silo.Id;sim.Teams[0].NukeCharge=Simulation.NukeChargeSeconds;sim.Teams[0].NukeChargedAt=0;
            sim.RefreshVision();return sim;
        }
        var (_,report)=ReplayRunner.RecordAndVerify("office warhead",ReplayWorld,360,(world,tick)=>
        {
            if(tick==0&&!new BattleCommands(world).Execute(new PowerCommand(0,BattlePower.Warhead,replayPoint),out var error))throw new Exception(error);
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"office power launch, impact and radiation replay: "+report);
    }
    internal static (Simulation World,OfficeGarrison Office,Unit Prism) PrismFixture(int revision=7)
    {
        var sim=new Simulation(21,officeGarrisons:true,officeRulesRevision:revision){ComputerEnabled=false};
        sim.MutableUnits.RemoveAll(u=>!u.Building);
        var office=sim.Offices.First(o=>sim.Units.All(u=>u.Position.DistanceTo(o.Plot.Entrance)>20));
        sim.Spawn(0,Kind.Wisp,office.Plot.Entrance);
        var prism=sim.Spawn(0,Kind.PrismTank,office.Plot.Entrance);sim.RefreshVision();
        return(sim,office,prism);
    }
    private static void RunPrism(Action<bool,string> check)
    {
        var (sim,office,prism)=PrismFixture();
        check(new BattleCommands(sim).Execute(new AttackOfficeCommand(0,prism.Id,office.Plot.Id),out _),"prism accepts explicit office attack");
        float hp=office.Health;
        for(int i=0;i<12;i++)sim.Tick(1f/30);
        check(office.Health==hp&&prism.PhotonCharge>.3f&&prism.PrismTarget==-office.Plot.Id-1,"office prism charge has a separate target identity and no early damage");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(restored.WorldHash()==sim.WorldHash(),"partially charged office prism saves exact target and charge");
        for(int i=0;i<30&&office.Health==hp;i++){sim.Tick(1f/30);restored.Tick(1f/30);}
        check(MathF.Abs(hp-office.Health-prism.Variant.Weapon.StructureDamage)<.001f&&sim.Time>=.85f,"office prism fires one structure hit after full wind-up");
        check(restored.WorldHash()==sim.WorldHash()&&prism.PhotonCharge==0,"charged office strike restores deterministically and discharges");
        float damaged=office.Health;sim.Tick(1f/30);
        check(office.Health==damaged&&prism.PhotonCharge==0,"office prism reload prevents immediate recharge or repeated hit");
        var (moving,movingOffice,movingPrism)=PrismFixture();
        new BattleCommands(moving).Execute(new AttackOfficeCommand(0,movingPrism.Id,movingOffice.Plot.Id),out _);
        for(int i=0;i<12;i++)moving.Tick(1f/30);
        moving.Order(movingPrism,"move",-1,movingOffice.Plot.Entrance,"cancel charge",true,record:false);
        check(movingPrism.PhotonCharge==0&&movingPrism.PrismTarget==-1,"new movement order immediately clears office prism charge");
        var (auto,autoOffice,autoPrism)=PrismFixture();
        var resident=auto.Spawn(1,Kind.Infantry,autoOffice.Plot.Entrance);resident.Cooldown=100;
        check(autoOffice.TryEnter(resident,auto.MutableUnits),"automatic prism fixture has hostile garrison");auto.RefreshVision();
        for(int i=0;i<35;i++)auto.Tick(1f/30);
        check(autoOffice.Health<autoOffice.Plot.MaximumHealth,"automatic office prism charge survives ordinary no-unit-target handling");
        var (linked,linkedOffice,linkedPrism)=PrismFixture();
        // Coincident stationary targets isolate the shared link budget and stable ID tie-break.
        var victims=Enumerable.Range(0,3).Select(_=>linked.Spawn(1,Kind.PowerPlant,linkedOffice.Plot.Entrance)).ToArray();
        foreach(var unit in victims)unit.Cooldown=100;
        var friend=linked.Spawn(0,Kind.PowerPlant,linkedOffice.Plot.Entrance);friend.Cooldown=100;
        new BattleCommands(linked).Execute(new AttackOfficeCommand(0,linkedPrism.Id,linkedOffice.Plot.Id),out _);
        Unit[] expectedLinks=Array.Empty<Unit>();
        for(int i=0;i<40&&linkedOffice.Health==linkedOffice.Plot.MaximumHealth;i++)
        {
            var origin=Simulation.OfficeWindow(linkedOffice,linkedPrism.Position);
            expectedLinks=victims.Where(u=>u.Position.DistanceSquaredTo(origin)<=6.25f&&linked.CanSee(0,u)&&linked.ClearShot(origin,u.Position))
                .OrderBy(u=>u.Position.DistanceSquaredTo(origin)).ThenBy(u=>u.Id).Take(2).ToArray();
            linked.Tick(1f/30);
        }
        check(expectedLinks.Length==2&&expectedLinks.All(u=>MathF.Abs(u.MaxHp-u.Hp-Combat.Damage(linkedPrism,u)*.5f)<.001f)&&
            victims.Except(expectedLinks).All(u=>u.Hp==u.MaxHp)&&friend.Hp==friend.MaxHp,
            "office prism links hit only two stable hostile targets at half damage: "+string.Join(",",victims.Select(u=>$"{u.Id}:{u.MaxHp-u.Hp}")));
        check(linked.Shots.Count(s=>s.PhotonLink)==2,"office prism links emit exactly two beam events");
        var (reverse,reverseOffice,reversePrism)=PrismFixture();
        var guard=reverse.Spawn(1,Kind.Infantry,reverseOffice.Plot.Entrance);guard.Cooldown=100;
        reverseOffice.TryEnter(guard,reverse.MutableUnits);
        var primary=reverse.Spawn(1,Kind.Tank,reverseOffice.Plot.Entrance);primary.Cooldown=100;reverse.RefreshVision();
        for(int i=0;i<40&&reverseOffice.Health==reverseOffice.Plot.MaximumHealth;i++)reverse.Tick(1f/30);
        check(MathF.Abs(reverseOffice.Plot.MaximumHealth-reverseOffice.Health-reversePrism.Variant.Weapon.StructureDamage*.5f)<.001f,
            "ordinary prism primary hit can chain into nearby hostile occupied office");
        var (legacy,legacyOffice,legacyPrism)=PrismFixture(6);
        check(!new BattleCommands(legacy).Execute(new AttackOfficeCommand(0,legacyPrism.Id,legacyOffice.Plot.Id),out _),"office revision six rejects prism attacks");
        int replayUnit=-1,replayOffice=-1;
        Simulation ReplayWorld(){var (world,site,unit)=PrismFixture();replayUnit=unit.Id;replayOffice=site.Plot.Id;return world;}
        var (_,report)=ReplayRunner.RecordAndVerify("office prism siege",ReplayWorld,300,(world,tick)=>
        {
            if(tick==0&&!new BattleCommands(world).Execute(new AttackOfficeCommand(0,replayUnit,replayOffice),out var error))throw new Exception(error);
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"office prism charge and fire replay: "+report);
    }
    // Natural authored coast fixture shared by simulation checks and native capture.
    // Search only static office geometry and navigable water; issue the actual command to prove reachability.
    internal static (Simulation World,OfficeGarrison Office,Unit Ship) NavalFixture(Faction faction=Faction.Legacy)
    {
        var sim=new Simulation(21,officeGarrisons:true,officeRulesRevision:6){ComputerEnabled=false};
        sim.MutableUnits.RemoveAll(u=>!u.Building);
        var ship=sim.Spawn(0,Kind.Tidebreaker,Vector2.Zero);ship.Faction=faction;
        foreach(var office in sim.Offices.Where(o=>sim.Units.Where(u=>u.Building).All(u=>u.Position.DistanceTo(o.Plot.Entrance)>20)))
        {
            var water=sim.Water.Where(sim.SeaWalkable).Select(p=>(Vector2)p)
                .Where(p=>p.DistanceSquaredTo(office.Plot.Position)<400)
                .Where(p=>p.DistanceTo(Simulation.OfficeWindow(office,p))>ship.Range+1&&p.DistanceTo(Simulation.OfficeWindow(office,p))<ship.Range+4)
                .OrderBy(p=>p.DistanceSquaredTo(office.Plot.Entrance)).ThenBy(p=>p.Y).ThenBy(p=>p.X);
            var scout=sim.Spawn(0,Kind.Wisp,office.Plot.Entrance);sim.RefreshVision();
            foreach(var position in water.Take(30))
            {
                ship.Position=position;
                if(new BattleCommands(sim).Execute(new AttackOfficeCommand(0,ship.Id,office.Plot.Id),out _))return(sim,office,ship);
            }
            sim.MutableUnits.Remove(scout);
        }
        throw new Exception("No natural reachable offshore office firing fixture on map 21");
    }
    private static void RunNaval(Action<bool,string> check)
    {
        foreach(var faction in new[]{Faction.Bastion,Faction.Veil,Faction.Resonance})
        {
            var (sim,office,ship)=NavalFixture(faction);var start=ship.Position;float hp=office.Health;
            check(sim.SeaWalkable(Simulation.Cell(ship.Goal))&&ship.Position.DistanceTo(Simulation.OfficeWindow(office,ship.Position))>ship.Range,
                faction+": naval office command selects a water firing position from beyond range");
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
            bool stayedAtSea=true;
            for(int i=0;i<900&&office.Health==hp;i++)
            {
                sim.Tick(1f/30);restored.Tick(1f/30);
                stayedAtSea&=sim.SeaWalkable(Simulation.Cell(ship.Position));
            }
            check(stayedAtSea&&ship.Position.DistanceTo(start)>.5f&&office.Health<hp,faction+": frigate reaches the coast and fires without crossing land");
            check(MathF.Abs(hp-office.Health-ship.Variant.Weapon.StructureDamage)<.001f,faction+": naval hit uses faction structure damage");
            check(sim.WorldHash()==restored.WorldHash(),"naval office voyage and attack survive snapshot continuation");
            float distance=ship.Position.DistanceTo(Simulation.OfficeWindow(office,ship.Position));
            check(distance<=ship.Range&&distance>=ship.MinRange,"naval office hit stays inside weapon range");
            var old=sim.Snapshot();old.OfficeRulesRevision=5;old.OfficeAttacks.Clear();
            var legacy=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(old)));
            check(!new BattleCommands(legacy).Execute(new AttackOfficeCommand(0,ship.Id,office.Plot.Id),out _),"office revision five still rejects naval attacks");
        }
        var (inland,inlandOffice,inlandShip)=NavalFixture();
        var remote=inland.Offices.First(o=>inland.Water.All(p=>((Vector2)p).DistanceTo(Simulation.OfficeWindow(o,p))>inlandShip.Range+1));
        inland.Spawn(0,Kind.Wisp,remote.Plot.Entrance);inland.RefreshVision();
        var goal=inlandShip.Goal;
        check(!new BattleCommands(inland).Execute(new AttackOfficeCommand(0,inlandShip.Id,remote.Plot.Id),out _)&&inlandShip.Goal==goal,
            "inland office with no water firing position rejects command without replacing prior mission");
        int shipId=-1,officeId=-1;
        Simulation ReplayWorld()
        {
            var (sim,office,ship)=NavalFixture();shipId=ship.Id;officeId=office.Plot.Id;
            sim.Order(ship,"hold",-1,ship.Position,"fixture",true,record:false);
            return sim;
        }
        var (_,report)=ReplayRunner.RecordAndVerify("office coastal bombardment",ReplayWorld,600,(sim,tick)=>
        {
            if(tick==0&&!new BattleCommands(sim).Execute(new AttackOfficeCommand(0,shipId,officeId),out var error))throw new Exception(error);
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"naval office replay: "+report);
    }
    private static void RunAir(Action<bool,string> check)
    {
        (Simulation World,OfficeGarrison Office,Unit Aircraft) Fixture(Kind kind,Faction faction=Faction.Bastion,int revision=5)
        {
            var config=new MatchParticipants(MatchParticipants.FreeForAll(2,true).Players,battlefield:(ParticipantMap)5);
            var sim=new Simulation(participants:config,adaptiveParticipantLayout:true,officeGarrisons:true,officeRulesRevision:revision){ComputerEnabled=false};
            sim.MutableUnits.RemoveAll(u=>!u.Building);
            var office=sim.Offices.Where(o=>sim.Units.All(u=>u.Position.DistanceTo(o.Plot.Entrance)>15))
                .OrderBy(o=>o.Plot.Position.DistanceSquaredTo(sim.RelayPosition)).First();
            sim.Spawn(0,Kind.Infantry,office.Plot.Entrance);
            var aircraft=sim.Spawn(0,kind,office.Plot.Entrance);aircraft.Faction=faction;
            sim.RefreshVision();return (sim,office,aircraft);
        }
        foreach(var faction in new[]{Faction.Bastion,Faction.Veil,Faction.Resonance})
        foreach(var kind in new[]{Kind.Hornet,Kind.Marauder,Kind.Skyhammer})
        {
            var (sim,office,aircraft)=Fixture(kind,faction);
            check(new BattleCommands(sim).Execute(new AttackOfficeCommand(0,aircraft.Id,office.Plot.Id),out _),kind+": armed air-to-ground office command accepted");
            float hp=office.Health;var before=aircraft.Position;
            for(int i=0;i<300&&office.Health==hp;i++){before=aircraft.Position;sim.Tick(1f/30);}
            check(MathF.Abs(hp-office.Health-aircraft.Variant.Weapon.StructureDamage)<.001f,
                faction+" "+kind+": office receives the real structure weapon damage");
            check(sim.Shots.Any(s=>s.SourceKind==kind&&s.FromAir&&!s.ToAir),kind+": office shot retains air-to-ground visual layers");
            if(kind==Kind.Hornet&&faction==Faction.Veil)
                check(aircraft.Position.DistanceTo(before)>.001f,"Veil office raider keeps its orbit movement");
            if(kind==Kind.Skyhammer)
            {
                check(aircraft.PassUntil>sim.Time&&aircraft.Position.DistanceTo(before)>.001f,"bomber flies away on the same tick as its office strike");
                var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
                check(restored.WorldHash()==sim.WorldHash(),"office bombing pass save restores exact state");
                var released=aircraft.Position;float damaged=office.Health;
                for(int i=0;i<20;i++){sim.Tick(1f/30);restored.Tick(1f/30);}
                check(aircraft.Position.DistanceTo(released)>.5f&&office.Health==damaged,"bomber keeps flying without repeated office damage during pass");
                check(restored.WorldHash()==sim.WorldHash(),"office bombing pass continuation remains deterministic");
                for(int i=0;i<600&&office.Health==damaged;i++)sim.Tick(1f/30);
                check(office.Health<damaged,"explicit bombing mission returns for a second office strike");
            }
        }
        foreach(var kind in new[]{Kind.Wisp,Kind.Kestrel,Kind.Lifter})
        {
            var (sim,office,aircraft)=Fixture(kind);
            check(!new BattleCommands(sim).Execute(new AttackOfficeCommand(0,aircraft.Id,office.Plot.Id),out _),kind+": unarmed or air-only aircraft cannot attack offices");
        }
        var (legacy,legacyOffice,legacyAir)=Fixture(Kind.Skyhammer,revision:4);
        check(!new BattleCommands(legacy).Execute(new AttackOfficeCommand(0,legacyAir.Id,legacyOffice.Plot.Id),out _),"office revision four retains the surface-only attacker roster");
        var (blocked,blockedOffice,blockedAir)=Fixture(Kind.Marauder);
        blockedAir.Position=blockedOffice.Plot.Entrance+new Vector2(12,0);
        // Enclose the departure cell: aircraft must not ask the ground route finder for permission.
        var cell=Simulation.Cell(blockedAir.Position);
        foreach(var d in new[]{Vector2I.Right,Vector2I.Left,Vector2I.Up,Vector2I.Down})blocked.Rocks.Add(cell+d);
        check(new BattleCommands(blocked).Execute(new AttackOfficeCommand(0,blockedAir.Id,blockedOffice.Plot.Id),out _),"office aircraft accepts a route from a ground-enclosed departure");
        for(int i=0;i<450&&blockedOffice.Health==blockedOffice.Plot.MaximumHealth;i++)blocked.Tick(1f/30);
        check(blockedOffice.Health<blockedOffice.Plot.MaximumHealth,"office aircraft crosses ground obstacles and reaches firing range");
        var (disabled,disabledOffice,disabledAir)=Fixture(Kind.Hornet);
        new BattleCommands(disabled).Execute(new AttackOfficeCommand(0,disabledAir.Id,disabledOffice.Plot.Id),out _);
        disabledAir.DisabledUntil=10;disabled.Tick(1f/30);
        check(disabledOffice.Health==disabledOffice.Plot.MaximumHealth,"disabled aircraft cannot attack office");
        var (service,serviceOffice,serviceAir)=Fixture(Kind.Hornet);
        service.Spawn(0,Kind.DroneBay,serviceAir.Position);service.Spawn(0,Kind.PowerPlant,serviceAir.Position+new Vector2(4,4));
        serviceAir.Hp=serviceAir.MaxHp*.5f;
        new BattleCommands(service).Execute(new AttackOfficeCommand(0,serviceAir.Id,serviceOffice.Plot.Id),out _);
        float serviceHp=serviceAir.Hp;service.Tick(1f/30);
        check(serviceAir.Hp>serviceHp&&serviceOffice.Health==serviceOffice.Plot.MaximumHealth,"actively serviced aircraft heals without firing at office");
        var (fragment,fragmentOffice,fragmentAir)=Fixture(Kind.Hornet);
        var impact=Simulation.OfficeWindow(fragmentOffice,fragmentAir.Position);
        var victim=fragment.Spawn(1,Kind.Infantry,impact);victim.DisabledUntil=10;
        var ally=fragment.Spawn(0,Kind.Infantry,impact);ally.DisabledUntil=10;
        foreach(var unit in fragment.Units.Where(u=>!u.Building&&!u.Airborne))unit.Cooldown=100;
        float victimHp=victim.Hp,allyHp=ally.Hp;
        new BattleCommands(fragment).Execute(new AttackOfficeCommand(0,fragmentAir.Id,fragmentOffice.Plot.Id),out _);fragment.Tick(1f/30);
        check(MathF.Abs(victimHp-victim.Hp-Combat.Damage(fragmentAir,victim)*.5f)<.001f&&ally.Hp==allyHp,
            $"Bastion window fragmentation uses simultaneous half damage and preserves allies: damage={victimHp-victim.Hp}, expected={Combat.Damage(fragmentAir,victim)*.5f}, ally={ally.Hp}/{allyHp}");
        var (automatic,automaticOffice,automaticAir)=Fixture(Kind.Marauder);
        var defender=automatic.Spawn(1,Kind.Infantry,automaticOffice.Plot.Entrance);defender.DisabledUntil=10;
        check(automaticOffice.TryEnter(defender,automatic.MutableUnits),"automatic air attack fixture contains a hostile garrison");
        automatic.RefreshVision();automatic.Tick(1f/30);
        check(automaticOffice.Health<automaticOffice.Plot.MaximumHealth,"armed aircraft automatically fires on a visible hostile office");
        var (friendly,friendlyOffice,friendlyAir)=Fixture(Kind.Marauder);
        var resident=friendly.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
        check(friendlyOffice.TryEnter(resident,friendly.MutableUnits),"friendly office fixture contains a resident");
        friendly.RefreshVision();
        check(!new BattleCommands(friendly).Execute(new AttackOfficeCommand(0,friendlyAir.Id,friendlyOffice.Plot.Id),out _),"aircraft cannot explicitly attack allied garrison");
        friendly.Tick(1f/30);
        check(friendlyOffice.Health==friendlyOffice.Plot.MaximumHealth,"aircraft never automatically attacks allied garrison");
        int replayUnit=-1,replayOffice=-1;
        Simulation ReplayWorld(){var (sim,office,aircraft)=Fixture(Kind.Skyhammer);replayUnit=aircraft.Id;replayOffice=office.Plot.Id;return sim;}
        var (_,report)=ReplayRunner.RecordAndVerify("office bombing runs",ReplayWorld,600,(sim,tick)=>
        {
            if(tick==0&&!new BattleCommands(sim).Execute(new AttackOfficeCommand(0,replayUnit,replayOffice),out var error))throw new Exception(error);
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"office bombing runs replay: "+report);
    }
    private static void RunSiege(Action<bool,string> check)
    {
        (Simulation World,OfficeGarrison Office,Unit Weapon) Fixture(Kind kind,Faction faction=Faction.Bastion,int revision=4)
        {
            var config=new MatchParticipants(MatchParticipants.FreeForAll(2,true).Players,battlefield:(ParticipantMap)5);
            var sim=new Simulation(participants:config,adaptiveParticipantLayout:true,officeGarrisons:true,officeRulesRevision:revision){ComputerEnabled=false};
            sim.MutableUnits.RemoveAll(u=>!u.Building);
            var office=sim.Offices.Where(o=>sim.Units.All(u=>u.Position.DistanceTo(o.Plot.Entrance)>15))
                .OrderBy(o=>o.Plot.Position.DistanceSquaredTo(sim.RelayPosition)).First();
            sim.Spawn(0,Kind.Infantry,office.Plot.Entrance);
            var weapon=sim.Spawn(0,kind,office.Plot.Entrance);weapon.Faction=faction;
            sim.RefreshVision();return (sim,office,weapon);
        }
        foreach(var kind in new[]{Kind.Artillery,Kind.Atlas})
        {
            var (sim,office,weapon)=Fixture(kind);
            check(new BattleCommands(sim).Execute(new AttackOfficeCommand(0,weapon.Id,office.Plot.Id),out _),kind+": office attack accepts siege unit");
            float hp=office.Health;
            sim.Tick(1f/30);
            check(sim.Shells.Count==0&&office.Health==hp,kind+": no instant damage before deployment");
            for(int i=0;i<900&&sim.Shells.Count==0;i++)sim.Tick(1f/30);
            var shell=sim.Shells.FirstOrDefault();
            check(shell!=null,kind+": reaches a firing position and launches a real projectile");
            if(shell==null)continue;
            float distance=weapon.Position.DistanceTo(Simulation.OfficeWindow(office,weapon.Position));
            check(distance>=weapon.MinRange&&distance<=weapon.Range&&weapon.Deployed>=(kind==Kind.Atlas?2:1.25f),
                kind+": office attack respects minimum range and deployment");
            check(office.Health==hp&&MathF.Abs(shell.Impact-shell.Fired-(kind==Kind.Atlas?3:1.2f))<.001f,
                kind+": launch does not apply damage and retains flight time");
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
            check(restored.WorldHash()==sim.WorldHash(),kind+": in-flight office siege survives validated save");
            while(sim.Time<shell.Impact){sim.Tick(1f/30);restored.Tick(1f/30);}
            check(MathF.Abs(office.Health-(hp-weapon.Variant.Weapon.StructureDamage))<.01f&&sim.WorldHash()==restored.WorldHash(),
                kind+": actual impact applies one structural hit and resumes deterministically");
        }
        var (precision,precisionOffice,rail)=Fixture(Kind.Artillery,Faction.Veil);
        new BattleCommands(precision).Execute(new AttackOfficeCommand(0,rail.Id,precisionOffice.Plot.Id),out _);
        float precisionHp=precisionOffice.Health;
        for(int i=0;i<900&&precisionOffice.Health==precisionHp;i++)precision.Tick(1f/30);
        check(precisionOffice.Health<precisionHp&&precision.Shells.Count==0&&rail.Deployed>=1.25f,
            "Veil precision office siege remains a deployed direct shot, not a blast projectile");
        var (intercept,protectedOffice,launcher)=Fixture(Kind.Atlas);
        check(new BattleCommands(intercept).Execute(new AttackOfficeCommand(0,launcher.Id,protectedOffice.Plot.Id),out _),
            "interception fixture accepts office-bound missile order");
        for(int i=0;i<900&&intercept.Shells.Count==0;i++)intercept.Tick(1f/30);
        check(intercept.Shells.Count>0,"interception fixture launches before placing its defensive test objects");
        // Spawn the counter only after deployment: placing a building on the
        // launcher's starting entrance blocks its movement instead of testing interception.
        var defense=intercept.Spawn(1,Kind.Aegis,launcher.Position+Vector2.Right);
        intercept.Spawn(1,Kind.Wisp,launcher.Position);
        for(int i=0;i<3;i++)intercept.Spawn(1,Kind.PowerPlant,intercept.Base(1).Position+new Vector2(3+i,3));
        intercept.RefreshVision();
        bool intercepted=false;float protectedHp=protectedOffice.Health;
        for(int i=0;i<120&&!intercepted;i++){intercept.Tick(1f/30);intercepted=intercept.Interceptions.Count>0;}
        check(intercepted&&protectedOffice.Health==protectedHp,$"Aegis with missile vision intercepts before structural damage: intercepted={intercepted} hp={protectedOffice.Health}/{protectedHp} power={intercept.Supply(1)}/{intercept.Demand(1)} range={defense.Range}");
        var (old,oldOffice,oldWeapon)=Fixture(Kind.Artillery,revision:3);
        check(!new BattleCommands(old).Execute(new AttackOfficeCommand(0,oldWeapon.Id,oldOffice.Plot.Id),out _),
            "revision three retains its original office attacker roster");
        old.Shells.Add(new(0,oldWeapon.Position,oldOffice.Plot.Position,old.Time,old.Time+.02f));old.Tick(1f/30);
        check(oldOffice.Health==oldOffice.Plot.MaximumHealth,"revision three shell impacts do not acquire new office damage");
        var (allied,alliedOffice,alliedWeapon)=Fixture(Kind.Artillery);
        var guard=allied.Units.First(u=>u.Kind==Kind.Infantry&&u.Team==0);
        check(alliedOffice.TryEnter(guard,allied.MutableUnits),"allied shell fixture has an occupied office");
        allied.Shells.Add(new(0,alliedWeapon.Position,alliedOffice.Plot.Position,allied.Time,allied.Time+.02f));allied.Tick(1f/30);
        check(alliedOffice.Health==alliedOffice.Plot.MaximumHealth,"shell area damage preserves allied garrison protection");
        int replayUnit=-1,replayOffice=-1;
        Simulation ReplayWorld()
        {
            var (sim,office,weapon)=Fixture(Kind.Atlas);replayUnit=weapon.Id;replayOffice=office.Plot.Id;return sim;
        }
        var (_,report)=ReplayRunner.RecordAndVerify("office missile siege",ReplayWorld,900,(sim,tick)=>
        {
            if(tick==0&&!new BattleCommands(sim).Execute(new AttackOfficeCommand(0,replayUnit,replayOffice),out var error))throw new Exception(error);
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"office missile deployment, flight and damage replay: "+report);
    }
    private static void RunMemory(Action<bool,string> check)
    {
        var sim=new Simulation(13,officeGarrisons:true,officeRulesRevision:3){ComputerEnabled=false};
        var office=sim.Offices.First(o=>sim.Units.All(u=>u.Position.DistanceTo(o.Plot.Entrance)>15));
        int id=office.Plot.Id;
        IBattleQueries query=new BattleQueries(sim);
        check(query.Office(0,id)==null&&query.Office(-2,id)==null&&query.Office(sim.Teams.Length,id)==null,
            "unexplored office and invalid viewers disclose no state");
        var scout=sim.Spawn(0,Kind.Infantry,office.Plot.Entrance);sim.RefreshVision();
        var seen=query.Office(0,id);
        check(seen is {Visible:true,Owner:-1,Occupants:0}&&seen.Health==office.Health,"scout identifies visible neutral office");
        scout.Position=sim.Base(0).Position;sim.RefreshVision();
        var enemy=sim.Spawn(1,Kind.Infantry,office.Plot.Entrance);
        check(office.TryEnter(enemy,sim.MutableUnits),"memory fixture transfers enemy into hidden office");
        office.ResolveDamage(100);sim.RefreshVision();
        var hidden=query.Office(0,id);
        check(hidden is {Visible:false,Owner:-1,Occupants:0}&&hidden.Health==office.Plot.MaximumHealth,
            "hidden occupation and damage preserve last-seen neutral office");
        check(query.Office(1,id) is {Visible:true,Owner:1,Occupants:1},"owner sees actual garrison headcount");
        check(query.Office(-1,id) is {Visible:true,Owner:1,Occupants:1},"explicit full observer sees current office state");
        sim.Tick(1f/30); // Save between scheduled vision updates, not exactly on a refresh.
        var saved=sim.Snapshot();var encoded=SaveGame.Encode(saved);
        var restored=Simulation.Restore(SaveGame.Decode(encoded));
        check(saved.OfficeRulesRevision==3&&saved.OfficeVision!=null&&restored.WorldHash()==sim.WorldHash(),
            "revision-three restore preserves visibility interval and office memories");
        check(new BattleQueries(restored).Office(0,id)==query.Office(0,id),"save cannot reveal hidden owner or damage");
        // Same player knowledge must produce the same immediate command result, even
        // when one hidden target has already collapsed. Its march remains pending.
        foreach(bool collapsed in new[]{false,true})
        {
            var remote=Simulation.Restore(SaveGame.Decode(encoded));var site=remote.Offices.Single(o=>o.Plot.Id==id);
            if(collapsed)
            {
                foreach(var dead in site.ResolveDamage(site.Health))remote.MutableUnits.Add(dead);
                for(int x=0;x<site.Plot.Footprint.X;x++)for(int y=0;y<site.Plot.Footprint.Y;y++)
                    remote.Rocks.Remove(Simulation.Cell(site.Plot.Position)+new Vector2I(x,y));
            }
            var gateway=new BattleCommands(remote);
            var remoteScout=remote.Get(scout.Id)!;
            var remoteTank=remote.Spawn(0,Kind.Tank,remoteScout.Position);
            check(gateway.Execute(new EnterOfficeCommand(0,remoteScout.Id,id),out _),$"hidden target accepts scout march, collapsed={collapsed}");
            check(gateway.Execute(new AttackOfficeCommand(0,remoteTank.Id,id),out _),$"hidden target accepts tank march, collapsed={collapsed}");
            remote.Tick(1f/30);var pending=remote.Snapshot();
            check(pending.OfficeEntries.Any(e=>e.UnitId==remoteScout.Id)&&pending.OfficeAttacks.Any(e=>e.UnitId==remoteTank.Id),
                $"hidden actual state cannot cancel remote office intents, collapsed={collapsed}");
            SaveGame.Decode(SaveGame.Encode(pending));
        }
        var hash=sim.WorldHash();for(int i=0;i<20;i++){query.Office(0,id);query.Office(1,id);query.Office(-1,id);}
        check(hash==sim.WorldHash(),"office value queries never change observations or simulation state");
        for(int i=0;i<45;i++){sim.Tick(1f/30);restored.Tick(1f/30);}
        check(sim.WorldHash()==restored.WorldHash(),"restored office vision schedule continues deterministically");
        scout.Position=office.Plot.Entrance;sim.RefreshVision();
        check(query.Office(0,id) is {Visible:true,Owner:1,Occupants:null}&&query.Office(0,id)!.Health==office.Health,
            "new scouting updates owner and health while hiding exact enemy count");
        scout.Position=sim.Base(0).Position;sim.RefreshVision();
        float lastHealth=office.Health;
        foreach(var dead in office.ResolveDamage(office.Health))sim.MutableUnits.Add(dead);
        for(int x=0;x<office.Plot.Footprint.X;x++)for(int y=0;y<office.Plot.Footprint.Y;y++)
            sim.Rocks.Remove(Simulation.Cell(office.Plot.Position)+new Vector2I(x,y));
        sim.RefreshVision();
        check(query.Office(0,id) is {Visible:false,Owner:1,Occupants:null}&&query.Office(0,id)!.Health==lastHealth,
            "hidden collapse retains the last observed enemy building");
        check(saved.Offices.Single(o=>o.Id==id).Observations!.Single(o=>o.Viewer==0).Owner==-1,
            "captured office observation list is independent from subsequent scouting");
        scout.Position=office.Plot.Entrance;sim.RefreshVision();
        check(query.Office(0,id) is {Visible:true,Owner:-1,Health:0,Occupants:0},"scout must return before rubble becomes known");
        var ruin=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(new BattleQueries(ruin).Office(0,id)==query.Office(0,id),"known rubble and visibility survive persistence");
        void Reject(Action<SavedGame> corrupt,string label)
        {
            var broken=SaveGame.Decode(encoded);corrupt(broken);bool rejected=false;
            try{SaveGame.Decode(SaveGame.Encode(broken));}catch(System.IO.InvalidDataException){rejected=true;}
            check(rejected,label);
        }
        Reject(s=>s.OfficeVision=null,"revision three rejects missing visibility cache");
        Reject(s=>s.OfficeVision!.Visible=Array.Empty<byte>(),"office visibility cache rejects wrong dimensions");
        Reject(s=>s.OfficeVision!.NextRefresh=float.NaN,"office visibility schedule rejects nonfinite time");
        Reject(s=>s.Offices.Single(o=>o.Id==id).Observations!.Add(new(0,-1,100,0)),"office memories reject duplicate viewer");
        Reject(s=>s.Offices.Single(o=>o.Id==id).Observations![0]=new(0,1,100,1),"office memories cannot store exact enemy headcount");
        Reject(s=>s.Offices.Single(o=>o.Id==id).Observations![0]=new(0,-1,float.NaN,0),"office memory rejects invalid health");
        Reject(s=>{Array.Clear(s.Explored);Array.Clear(s.OfficeVision!.Visible);},"office memories require previously explored building cells");
        Reject(s=>{int index=Array.FindIndex(s.Explored,v=>!v);s.OfficeVision!.Visible[index>>3]|=(byte)(1<<(index&7));},
            "office visibility cache cannot expose unexplored cells");
        var old=new Simulation(13,officeGarrisons:true,officeRulesRevision:2);
        var oldText=SaveGame.Encode(old.Snapshot());
        check(!oldText.Contains("OfficeVision")&&!oldText.Contains("Observations")&&
            Simulation.Restore(SaveGame.Decode(oldText)).WorldHash()==old.WorldHash(),
            "revision-two persistence and hash input omit new memory fields");
        var edge=new Simulation(13,officeGarrisons:true){ComputerEnabled=false};
        var edgeOffice=edge.Offices.First(o=>new BattleQueries(edge).Office(0,o.Plot.Id)==null);
        var edgeCell=Simulation.Cell(edgeOffice.Plot.Position)+edgeOffice.Plot.Footprint-Vector2I.One;
        edge.Explored[0,edgeCell.X,edgeCell.Y]=true;
        check(new BattleQueries(edge).Office(0,edgeOffice.Plot.Id) is {Visible:false,Owner:null,Health:null,Occupants:null},
            "explored scenery without an observation exposes no current dynamic state");
        edge.Visible[0,edgeCell.X,edgeCell.Y]=true;
        check(new BattleQueries(edge).Office(0,edgeOffice.Plot.Id) is {Visible:true,Owner:-1},
            "visible facade identifies office even when origin and entrance remain hidden");
    }
    private static void RunCombat(Action<bool,string> check)
    {
        (Simulation World,OfficeGarrison Office) Fixture(int count,int revision=2)
        {
            var sim=new Simulation(13,officeGarrisons:true,officeRulesRevision:revision){ComputerEnabled=false};
            sim.MutableUnits.RemoveAll(u=>!u.Building);
            var office=sim.Offices.First(o=>o.Plot.Capacity>=4);
            var gateway=new BattleCommands(sim);
            for(int i=0;i<count;i++)
            {
                var soldier=sim.Spawn(0,Kind.Infantry,office.Plot.Entrance);sim.RefreshVision();
                if(!gateway.Execute(new EnterOfficeCommand(0,soldier.Id,office.Plot.Id),out var error))throw new Exception(error);
                sim.Tick(1f/30);
            }
            return (sim,office);
        }
        float Volley(int count)
        {
            var (sim,office)=Fixture(count);
            var target=sim.Spawn(1,Kind.Tank,office.Plot.Entrance);target.Cooldown=1000;sim.RefreshVision();
            float before=target.Hp;sim.Tick(1f/30);
            float damage=before-target.Hp,expected=count*Combat.Damage(office.Occupants[0],target)*1.25f;
            check(damage>0&&MathF.Abs(damage-expected)<.001f,$"office {count} occupants produce actual boosted damage {damage}");
            check(sim.Shots.Count(s=>!s.Heal&&s.SourceKind==Kind.Infantry)==count,"each occupant contributes an independent shot");
            return damage;
        }
        float one=Volley(1),two=Volley(2),four=Volley(4);
        check(MathF.Abs(two-2*one)<.001f&&MathF.Abs(four-4*one)<.001f,"garrison firepower scales with actual soldier count");
        var (layers,layerOffice)=Fixture(2);var aircraft=layers.Spawn(1,Kind.Wisp,layerOffice.Plot.Entrance);
        float airHp=aircraft.Hp;layers.Tick(1f/30);
        check(aircraft.Hp==airHp,"garrison rifle keeps its original ground-only target layer");
        var (legacy,legacyOffice)=Fixture(1,1);var legacyTarget=legacy.Spawn(1,Kind.Tank,legacyOffice.Plot.Entrance);legacyTarget.Cooldown=1000;
        legacy.Tick(1f/30);check(legacyTarget.Hp==legacyTarget.MaxHp,"office rules revision one preserves noncombat history");
        var (demolition,fort)=Fixture(2);var crew=fort.Occupants.Select(u=>u.Id).ToArray();
        int rocks=demolition.Rocks.Count;var tank=demolition.Spawn(1,Kind.Tank,fort.Plot.Entrance);tank.Hp=100000;demolition.RefreshVision();
        IBattleCommands orders=new BattleCommands(demolition);
        check(orders.Execute(new AttackOfficeCommand(1,tank.Id,fort.Plot.Id),out _),"tank accepts independent office target");
        IBattleQueries attackQueries=new BattleQueries(demolition);
        ulong queryHash=demolition.WorldHash();
        check(attackQueries.UnitTask(1,tank.Id)=="Attack office"&&attackQueries.UnitTask(0,tank.Id)==null&&
            attackQueries.UnitTask(1,int.MaxValue)==null,"office task query reports intent only for a valid owned unit");
        check(demolition.WorldHash()==queryHash,"task query leaves simulation state unchanged");
        int siegeTicks=(int)MathF.Ceiling(fort.Health/tank.Variant.Weapon.StructureDamage)*(int)MathF.Ceiling(Combat.Reload(tank)*30)+300;
        for(int i=0;i<siegeTicks&&fort.Alive;i++)demolition.Tick(1f/30);
        check(!fort.Alive&&demolition.Rocks.Count==rocks-fort.Plot.Footprint.X*fort.Plot.Footprint.Y,$"tank destroys office and releases exact footprint: hp={fort.Health}/{fort.Plot.MaximumHealth} rocks={demolition.Rocks.Count}/{rocks} time={demolition.Time}");
        check(attackQueries.UnitTask(1,tank.Id)==tank.Action,"destroyed office clears displayed attack intent");
        check(crew.All(id=>demolition.Units.Any(u=>u.Id==id&&!u.Alive))&&fort.Occupants.Count==0,"collapse retains dead roster entries without duplicate occupants");
        check(demolition.FindPath(fort.Plot.Entrance,fort.Plot.Position).Count>0&&demolition.Terrain(Simulation.Cell(fort.Plot.Position)),"collapsed office footprint becomes navigable");
        var saved=demolition.Snapshot();var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(saved)));
        check(restored.WorldHash()==demolition.WorldHash()&&!restored.Offices.Single(o=>o.Plot.Id==fort.Plot.Id).Alive,"destroyed office survives save without resurrecting collision");
        saved.Rocks.Add(fort.Plot.Position);bool badRubble=false;
        try{SaveGame.Decode(SaveGame.Encode(saved));}catch(System.IO.InvalidDataException){badRubble=true;}
        check(badRubble,"save rejects destroyed office with ghost collision");
        var (duel,bunker)=Fixture(1);var opponent=duel.Spawn(1,Kind.Tank,bunker.Plot.Entrance);opponent.Hp=1;duel.RefreshVision();
        bunker.ResolveDamage(bunker.Health-opponent.Variant.Weapon.StructureDamage);
        new BattleCommands(duel).Execute(new AttackOfficeCommand(1,opponent.Id,bunker.Plot.Id),out _);duel.Tick(1f/30);
        check(!opponent.Alive&&!bunker.Alive,"same-tick tank and garrison volley can destroy each other");
        int siegeUnit=-1,siegeOffice=-1;
        Simulation SiegeWorld()
        {
            var (sim,office)=Fixture(1);var attacker=sim.Spawn(1,Kind.Tank,office.Plot.Entrance);attacker.Hp=100000;
            siegeUnit=attacker.Id;siegeOffice=office.Plot.Id;sim.RefreshVision();return sim;
        }
        var (_,siegeReport)=ReplayRunner.RecordAndVerify("office demolition",SiegeWorld,2700,(sim,tick)=>
        {
            if(tick==0&&!new BattleCommands(sim).Execute(new AttackOfficeCommand(1,siegeUnit,siegeOffice),out var message))throw new Exception(message);
        },_=>{},hybridRuleLayer:false);
        check(siegeReport.Contains("REPLAY_MATCH_OK"),"office attack and collapse replay: "+siegeReport);
        var (neutral,empty)=Fixture(0);var patrol=neutral.Spawn(1,Kind.Tank,empty.Plot.Entrance);neutral.RefreshVision();neutral.Tick(1f/30);
        check(empty.Health==empty.Plot.MaximumHealth,"automatic tank fire does not attack neutral offices");
    }
    private static void RunWorld(Action<bool,string> check)
    {
        Simulation Create()
        {
            var world=new Simulation(13,officeGarrisons:true){ComputerEnabled=false};
            foreach(var office in world.Offices)world.Explored[0,Simulation.Cell(office.Plot.Entrance).X,Simulation.Cell(office.Plot.Entrance).Y]=true;
            return world;
        }
        var world=Create();var office=world.Offices.First();
        var start=WorldAtlas.BuildingPerimeter(Simulation.Cell(office.Plot.Position),office.Plot.Footprint)
            .First(p=>((Vector2)p).DistanceSquaredTo(office.Plot.Entrance)>=4);
        var soldier=world.Spawn(0,Kind.Infantry,start);int id=soldier.Id;
        IBattleCommands commands=new BattleCommands(world);int population=world.MobileCount(0);
        check(commands.Execute(new EnterOfficeCommand(0,id,office.Plot.Id),out _)&&world.Get(id)!=null,
            "office command begins movement without teleporting");
        check(new BattleQueries(world).UnitTask(0,id)=="Enter office","incoming infantry task describes entering the office");
        var pending=world.Snapshot();
        var restoredPending=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(pending)));
        check(pending.Version==9&&pending.OfficeEntries.Count==1&&world.WorldHash()==restoredPending.WorldHash(),"pending office entry survives version-nine save");
        for(int i=0;i<600;i++){world.Tick(1f/30);restoredPending.Tick(1f/30);}
        check(world.Get(id)==null&&office.Occupants.Any(u=>u.Id==id)&&world.MobileCount(0)==population,"arrival transfers infantry exactly once and keeps population");
        check(world.WorldHash()==restoredPending.WorldHash(),"restored pending entry continues deterministically");
        var snapshot=world.Snapshot();var saved= snapshot.Offices.Single(o=>o.Id==office.Plot.Id).Occupants.Single();
        soldier.Hp-=1;check(saved.Hp!=soldier.Hp,"office snapshot owns independent occupant state");soldier.Hp=saved.Hp;
        var loaded=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(snapshot)));
        check(world.WorldHash()==loaded.WorldHash()&&loaded.MobileCount(0)==population,"occupied office roundtrip preserves world and population");
        var spawned=loaded.Spawn(0,Kind.Infantry,start);check(spawned.Id>id,"restored allocator includes garrison IDs");
        var ring=WorldAtlas.BuildingPerimeter(Simulation.Cell(office.Plot.Position),office.Plot.Footprint).ToArray();
        world.Rocks.UnionWith(ring);
        check(!commands.Execute(new EvacuateOfficeCommand(0,office.Plot.Id),out _)&&office.Occupants.Count==1,"blocked world exits cannot swallow garrison");
        world.Rocks.ExceptWith(ring);
        check(commands.Execute(new EvacuateOfficeCommand(0,office.Plot.Id),out _)&&world.Get(id)!=null&&office.Owner==-1,"evacuation returns existing soldier and neutralizes office");
        snapshot.Offices.Single(o=>o.Id==office.Plot.Id).Occupants.Add(UnitSnapshot.Capture(world.Get(id)!));
        bool duplicateRejected=false;
        try{SaveGame.Decode(SaveGame.Encode(snapshot));}catch(System.IO.InvalidDataException){duplicateRejected=true;}
        check(duplicateRejected,"duplicate garrison identity rejected before restore");
        // Replacing a march, boarding transport and death cancel the intent before a save.
        foreach(int mode in new[]{0,1,2})
        {
            var cancel=Create();var site=cancel.Offices.First();
            var walker=cancel.Spawn(0,Kind.Infantry,start);var gateway=new BattleCommands(cancel);
            gateway.Execute(new EnterOfficeCommand(0,walker.Id,site.Plot.Id),out _);
            if(mode==0)gateway.Execute(new PlayerUnitOrder(0,walker.Id,UnitAction.Hold,-1,walker.Position,"Cancel entry"),out _);
            if(mode==1){var lifter=cancel.Spawn(0,Kind.Lifter,start);gateway.Execute(new LoadTransportCommand(0,lifter.Id,new[]{walker.Id}),out _);}
            if(mode==2)cancel.ApplyDamage(walker,walker.MaxHp+1);
            var clean=SaveGame.Decode(SaveGame.Encode(cancel.Snapshot()));
            check(clean.OfficeEntries.Count==0,$"cancelled office intent does not survive save, mode={mode}");
        }
        foreach(bool initiallyOccupied in new[]{false,true})
        {
            int member=-1,siteId=-1;
            Simulation ParticipantWorld()
            {
                var config=new MatchParticipants(MatchParticipants.FreeForAll(2,true).Players,battlefield:(ParticipantMap)5);
                var sim=new Simulation(participants:config,adaptiveParticipantLayout:true,officeGarrisons:true){ComputerEnabled=false};
                var site=sim.Offices.First();siteId=site.Plot.Id;
                member=sim.Spawn(0,Kind.Rocket,site.Plot.Entrance).Id;sim.RefreshVision();
                if(initiallyOccupied){new BattleCommands(sim).Execute(new EnterOfficeCommand(0,member,siteId),out _);sim.Tick(1f/30);}
                return sim;
            }
            var (_,participantReport)=ReplayRunner.RecordAndVerify("participant offices",ParticipantWorld,120,(sim,tick)=>
            {
                var gateway=new BattleCommands(sim);
                if(tick==0&&!initiallyOccupied)gateway.Execute(new EnterOfficeCommand(0,member,siteId),out _);
                if(tick==60)gateway.Execute(new EvacuateOfficeCommand(0,siteId),out _);
            },_=>{},hybridRuleLayer:false);
            check(participantReport.Contains("REPLAY_MATCH_OK"),$"participant garrison replay incl occupied start={initiallyOccupied}: {participantReport}");
            var eliminated=ParticipantWorld();var building=eliminated.Offices.First();
            if(!initiallyOccupied){new BattleCommands(eliminated).Execute(new EnterOfficeCommand(0,member,siteId),out _);eliminated.Tick(1f/30);}
            new BattleCommands(eliminated).Execute(new SurrenderCommand(0),out _);
            check(building.Owner==-1&&building.Occupants.Count==0&&building.Alive,"elimination removes garrison but preserves neutral office");
            SaveGame.Decode(SaveGame.Encode(eliminated.Snapshot()));
        }
        // Replay both ingress and egress through exactly the same command gateway.
        int replaySoldier=-1,replayOffice=-1;
        Simulation ReplayCreate()
        {
            var sim=Create();var site=sim.Offices.First();replayOffice=site.Plot.Id;
            replaySoldier=sim.Spawn(0,Kind.Infantry,site.Plot.Entrance).Id;return sim;
        }
        var (_,report)=ReplayRunner.RecordAndVerify("office ingress/egress",ReplayCreate,120,(sim,tick)=>
        {
            var gateway=new BattleCommands(sim);
            if(tick==0)check(gateway.Execute(new EnterOfficeCommand(0,replaySoldier,replayOffice),out _),"record office ingress");
            if(tick==60)check(gateway.Execute(new EvacuateOfficeCommand(0,replayOffice),out _),"record office egress");
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"office commands reproduce recorded hashes: "+report);
    }

}
