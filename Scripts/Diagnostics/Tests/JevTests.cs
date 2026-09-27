// JevTests.cs — 回归验证外部代理契约的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run、SendAsync。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;
/// <summary>回归验证外部代理契约的正常路径与边界条件。</summary>
public static class JevTests
{
    internal static Simulation World(){var world=new Simulation(participants:new MatchParticipants(new[]{new ParticipantConfig(0,0,ParticipantController.ExternalAgent,Faction.Bastion,0,0),new ParticipantConfig(1,1,ParticipantController.Computer,Faction.Veil,1,1)})){ComputerEnabled=false};world.ResetPathPlanning();return world;}
    /// <summary>回归验证外部代理契约的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static async Task Run(Action<bool,string> check)
    {
        var world=World();var session=new AgentSession(world,0);var packet=session.Decide();
        check(!world.IsComputer(0),"Jev: external owner does not run the computer director");
        var advised=new Simulation(participants:new MatchParticipants(new[]{
            new ParticipantConfig(0,0,ParticipantController.ExternalAgent,Faction.Veil,0,0)
                {RuleBaseline=true},
            new ParticipantConfig(1,1,ParticipantController.Computer,Faction.Bastion,1,1)}),
            adaptiveParticipantLayout:true,startingCredits:5000,wideOreFields:true);
        check(LayaOpeningBook.For(advised,0,true)==null,"Laya: new production rules do not reuse a revision-20 measured opening");
        advised.ParticipantRulesRevision=20; // The evidence-backed opening book is intentionally historical.
        var advisedSession=new AgentSession(advised,0,true);var advisedPacket=advisedSession.Decide();
        check(advised.IsComputer(0)&&advisedPacket.Candidates.Any(c=>c.Id=="strategy_armor")&&
            !advisedPacket.Candidates.Any(c=>c.Id=="strategy_balanced")&&
            !advisedPacket.Candidates.Any(c=>c.Id=="strategy_siege")&&
            advisedPacket.Candidates.All(c=>c.Channel=="strategy"),
            "Laya: full rule AI executes while model receives a measured counter choice");
        var advisedRestore=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(advised.Snapshot())));
        check(advisedRestore.Participants!.Players[0].RuleBaseline&&advisedRestore.IsComputer(0),
            "Laya: saved matches retain the rule baseline for the external seat");
        var unmeasured=new AgentSession(advised,0);
        check(unmeasured.Decide().Candidates.All(c=>c.Action=="wait")&&unmeasured.AdviceStatus.Contains("ordinary rules"),
            "Laya: matches outside the measured opening book keep the ordinary rules");
        check(advisedSession.Submit(new("laya-strategy",advisedPacket.Snapshot,new[]{"strategy_armor"})).Results.Single().Applied&&
            advised.StrategyFor(0)?.Production=="armor"&&advisedSession.Decide().Candidates.All(c=>c.Action=="wait"),
            "Laya: legal production plan applies once and does not interrupt rule orders");
        var planRestore=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(advised.Snapshot())));
        check(planRestore.StrategyFor(0)?.Production=="armor"&&planRestore.IsComputer(0),
            "Laya: external adviser plans survive save and restore without a second model profile");
        advised.Time=38;
        var renewal=advisedSession.Decide();
        check(renewal.Candidates.Any(c=>c.Id=="strategy_armor")&&
            advisedSession.Submit(new("laya-renew",renewal.Snapshot,new[]{"strategy_armor"})).Results.Single().Applied&&
            advised.StrategyFor(0)?.Until==83,
            "Laya: strategic plan renews before expiry without a rules-only production gap");
        var localSupport=World();localSupport.MutableUnits.RemoveAll(u=>!u.Building);
        var rover=localSupport.Spawn(0,Kind.Medic,new(8,8));
        var casualty=localSupport.Spawn(0,Kind.Tank,new(9,8));casualty.Hp-=30;
        localSupport.TickHybridAi();
        check(rover.Source=="Rules"&&rover.Action=="repair"&&rover.Target==casualty.Id,
            "Jev: external owner idle medic uses paid local repair targeting");
        localSupport.Order(rover,"hold",-1,rover.Position,"External explicit hold",true);
        localSupport.TickHybridAi();
        check(rover.Source=="Player"&&rover.Action=="hold",
            "Jev: external owner explicit support order remains authoritative");
        var baseGuard=World();baseGuard.MutableUnits.RemoveAll(u=>!u.Building);
        var guard=baseGuard.Spawn(0,Kind.Tank,baseGuard.Base(0).Position+new Vector2(2,0));
        var raider=baseGuard.Spawn(1,Kind.Infantry,baseGuard.Base(0).Position+new Vector2(4,0));
        baseGuard.RefreshVision();baseGuard.TickHybridAi();
        check(guard.Source=="Rules"&&guard.Action=="attack"&&guard.Target==raider.Id,
            "Jev: external owner's unassigned home guard intercepts visible raiders");
        var opening=World();opening.Teams[0].Credits=5000;
        opening.Spawn(0,Kind.Refinery,opening.Base(0).Position+new Godot.Vector2(2,0));
        opening.Spawn(0,Kind.PowerPlant,opening.Base(0).Position+new Godot.Vector2(3,0));
        var openingSession=new AgentSession(opening,0);var openingPacket=openingSession.Decide();
        check(openingPacket.Candidates.First(c=>c.Id=="economy_wait").Label.Contains("no barracks")&&
            openingPacket.Candidates.Any(c=>c.Id=="build_Barracks"),
            "Jev: idle opening funds explicitly expose the missing barracks prerequisite");
        opening.Spawn(0,Kind.Barracks,opening.Base(0).Position+new Godot.Vector2(2,2));
        openingPacket=openingSession.Decide();
        check(openingPacket.Candidates.First(c=>c.Id=="economy_wait").Label.Contains("no vehicle factory")&&
            openingPacket.Candidates.Any(c=>c.Id=="build_Factory"),
            "Jev: idle funds explicitly expose the missing armor production line");
        var dual=World();dual.Teams[0].Credits=5000;
        var dualBarracks=dual.Spawn(0,Kind.Barracks,dual.Base(0).Position+new Godot.Vector2(3,0));
        var dualSession=new AgentSession(dual,0);var dualPacket=dualSession.Decide();
        check(dualPacket.Candidates.First(c=>c.Id=="build_PowerPlant").Channel=="economy"&&
            dualPacket.Candidates.First(c=>c.Id=="train_Infantry").Channel=="production"&&
            dualSession.Submit(new("build-and-train",dualPacket.Snapshot,new[]{"build_PowerPlant","train_Infantry"})).Results.All(r=>r.Applied)&&
            dualBarracks.Queue.Count==1,
            "Jev: construction and recruitment can proceed in the same decision");
        using(var channelClient=new JevClient("test-only",new FakeHandler()))
        {
            var channelReply=await channelClient.Choose(dualPacket,CancellationToken.None);
            check(channelReply.Error==""&&channelReply.Choices.Any(c=>c.Channel=="production"),
                "Jev: provider receives the independent recruitment channel");
        }
        var enemy=world.Spawn(1,Kind.PrismTank,new(world.Width-2,world.Height-2));world.RefreshVision();
        using(var observation=JsonDocument.Parse(JsonSerializer.Serialize(session.Observe())))
            check(!observation.RootElement.GetProperty("visible").EnumerateArray().Any(u=>u.GetProperty("id").GetInt32()==enemy.Id),"Jev: observation excludes hidden enemies");
        var power=packet.Candidates.First(c=>c.Id=="build_PowerPlant");float credits=world.Teams[0].Credits;
        var input=new AgentSubmission("power",packet.Snapshot,new[]{power.Id});var receipt=session.Submit(input);
        check(receipt.Results.Single().Applied&&world.Teams[0].Credits==credits-150,"Jev: selected legal construction spends real credits");
        check(ReferenceEquals(receipt,session.Submit(input))&&world.Teams[0].Credits==credits-150,"Jev: idempotent retries cannot spend twice");
        bool reused=false;try{session.Submit(input with{Choices=new[]{"economy_wait"}});}catch(ArgumentException){reused=true;}
        check(reused,"Jev: request identity cannot be reused for another action");
        check(!session.Submit(new("forged",packet.Snapshot,new[]{"give_money"})).Results.Single().Applied,"Jev: forged action rejected");
        var managed=world.Spawn(0,Kind.Barracks,world.Base(0).Position+new Godot.Vector2(3,0));managed.Hp=managed.MaxHp*.5f;
        world.Spawn(0,Kind.Barracks,world.Base(0).Position+new Godot.Vector2(-3,0));
        world.Teams[0].Credits=5000;world.Enqueue(0,Kind.Infantry,managed.Id,out _);
        packet=session.Decide();
        check(packet.Candidates.Any(c=>c.Id=="cancel_queue_"+managed.Id)&&packet.Candidates.Any(c=>c.Id=="repair_"+managed.Id)&&
            packet.Candidates.Any(c=>c.Id=="sell_"+managed.Id),"Jev: production cancellation, paid repair and salvage are selectable");
        check(session.Submit(new("cancel-queue",packet.Snapshot,new[]{"cancel_queue_"+managed.Id})).Results.Single().Applied&&managed.Queue.Count==0,
            "Jev: queue cancellation uses player refund rules");
        packet=session.Decide();
        check(session.Submit(new("enable-repair",packet.Snapshot,new[]{"repair_"+managed.Id})).Results.Single().Applied&&managed.RepairEnabled,
            "Jev: building repair uses player control and remains visible in state");
        packet=session.Decide();
        check(session.Submit(new("sell",packet.Snapshot,new[]{"sell_"+managed.Id})).Results.Single().Applied&&!managed.Alive,
            "Jev: salvage follows player building rules");
        var guardedWorld=World();var onlyFactory=guardedWorld.Spawn(0,Kind.Factory,guardedWorld.Base(0).Position+new Godot.Vector2(3,0));
        onlyFactory.Construction=Content.Get(Kind.Factory).Seconds;onlyFactory.Hp=onlyFactory.MaxHp*.3f;
        var guardedSession=new AgentSession(guardedWorld,0);var guardedPacket=guardedSession.Decide();
        check(!guardedPacket.Candidates.Any(c=>c.Id=="cancel_build_"+onlyFactory.Id)&&
            guardedPacket.Candidates.First(c=>c.Id=="economy_wait").Label.Contains("existing Factory"),
            "Jev: funded opening preserves its sole factory and describes active construction");
        onlyFactory.Construction=0;onlyFactory.Hp=onlyFactory.MaxHp;guardedPacket=guardedSession.Decide();
        check(!guardedPacket.Candidates.Any(c=>c.Id=="sell_"+onlyFactory.Id),
            "Jev: the sole completed core factory is not offered for routine sale");
        onlyFactory.Construction=Content.Get(Kind.Factory).Seconds;onlyFactory.Hp=onlyFactory.MaxHp*.3f;
        guardedWorld.Teams[0].Credits=50;
        guardedPacket=guardedSession.Decide();
        check(guardedPacket.Candidates.Any(c=>c.Id=="cancel_build_"+onlyFactory.Id),
            "Jev: cancellation is offered only when its refund can restore a lost refinery");
        guardedWorld.Teams[0].Credits=300;
        check(!guardedSession.Submit(new("cancel-no-longer-needed",guardedPacket.Snapshot,new[]{"cancel_build_"+onlyFactory.Id})).Results.Single().Applied,
            "Jev: stale cash emergency cannot remove the factory after funding recovers");
        guardedWorld.Teams[0].Credits=50;guardedPacket=guardedSession.Decide();
        check(guardedSession.Submit(new("cancel-for-refinery",guardedPacket.Snapshot,new[]{"cancel_build_"+onlyFactory.Id})).Results.Single().Applied&&
            !onlyFactory.Alive&&guardedWorld.Teams[0].Credits>=Content.Get(Kind.Refinery).Cost,
            "Jev: emergency refund can fund a replacement refinery");
        packet=session.Decide();var tactical=packet.Candidates.First(c=>c.Id=="advance");
        world.Get(tactical.Units[0])!.Revision++;
        var partial=session.Submit(new("partial",packet.Snapshot,new[]{tactical.Id})).Results.Single();
        check(tactical.Units.Length>1&&partial.Applied&&partial.Reason.Contains("skipped changed units"),"Jev: one changed squad member does not reject the whole order");
        packet=session.Decide();tactical=packet.Candidates.First(c=>c.Id=="advance");
        foreach(int id in tactical.Units)world.Get(id)!.Revision++;
        check(!session.Submit(new("stale",packet.Snapshot,new[]{tactical.Id})).Results.Single().Applied,"Jev: fully stale unit order rejected");
        packet=session.Decide();world.Time+=16;
        check(!session.Submit(new("expired",packet.Snapshot,new[]{"economy_wait"})).Results.Single().Applied,"Jev: expired snapshot rejected");
        bool malformed=false;try{session.Submit(new("null-choice",packet.Snapshot,new[]{(string)null!}));}catch(ArgumentException){malformed=true;}
        check(malformed,"Jev: null candidate IDs are rejected before entering the event feed");
        var coast=new Simulation(2,participants:new MatchParticipants(new[]{new ParticipantConfig(0,0,ParticipantController.ExternalAgent,Faction.Bastion,0,0),new ParticipantConfig(1,1,ParticipantController.Computer,Faction.Veil,1,1)},battlefield:ParticipantMap.TidalRing)){ComputerEnabled=false};
        var sea=coast.Spawn(0,Kind.Tidebreaker,new(7,3));var air=coast.Spawn(0,Kind.Hornet,coast.Base(0).Position+new Godot.Vector2(1,0));
        var siege=coast.Spawn(0,Kind.Artillery,coast.Base(0).Position+new Godot.Vector2(1,1));
        var coastSession=new AgentSession(coast,0);var coastPacket=coastSession.Decide();
        check(coastPacket.Candidates.Any(c=>c.Id=="advance_air"&&c.Units.Contains(air.Id)&&!c.Units.Contains(sea.Id))&&
            coastPacket.Candidates.Any(c=>c.Id=="advance_sea"&&c.Units.Contains(sea.Id)&&!c.Units.Contains(air.Id)),
            "Jev: ground, air and naval squads receive separate mission candidates: "+string.Join(",",coastPacket.Candidates.Where(c=>c.Id.StartsWith("advance")).Select(c=>c.Id+"="+string.Join("/",c.Units)))+$" ship={sea.Id}/{sea.Alive}/{sea.Ready}/{sea.Armed}/{sea.Seaborne}/{sea.Airborne}");
        check(coastPacket.Candidates.Any(c=>c.Id=="deploy"&&c.Units.Contains(siege.Id))&&
            coastSession.Submit(new("deploy",coastPacket.Snapshot,new[]{"deploy"})).Results.Single().Applied&&siege.Action=="hold",
            "Jev: siege deployment uses the player's hold/deploy order");
        coastPacket=coastSession.Decide();
        check(coastSession.Submit(new("rally",coastPacket.Snapshot,new[]{"rally"})).Results.Single().Applied,
            "Jev: ground squad accepts one defensive mission");
        coastPacket=coastSession.Decide();
        check(!coastPacket.Candidates.Any(c=>c.Id=="rally"),"Jev: stable squad mission is not offered again for the same units");
        var reinforcement=coast.Spawn(0,Kind.Infantry,coast.Base(0).Position+new Godot.Vector2(1,2));coastPacket=coastSession.Decide();
        check(coastPacket.Candidates.First(c=>c.Id=="rally").Units.SequenceEqual(new[]{reinforcement.Id}),
            "Jev: new reinforcement can join an existing mission without regrouping the whole army");
        var bay=coast.Spawn(0,Kind.DroneBay,coast.Base(0).Position+new Godot.Vector2(2,2));air.Hp=air.MaxHp*.4f;
        coastPacket=coastSession.Decide();
        check(coastPacket.Candidates.Any(c=>c.Id=="service_"+air.Id&&c.Target==bay.Id)&&
            coastSession.Submit(new("service-air",coastPacket.Snapshot,new[]{"service_"+air.Id})).Results.Single().Applied&&
            air.Action=="move"&&air.Goal==bay.Position,
            "Jev: damaged aircraft can return to a powered service bay");
        foreach(var battlefield in new[]{ParticipantMap.FrontierExpanse,ParticipantMap.TempestCoast,ParticipantMap.MesaShelf})
        foreach(int swap in new[]{0,1})
        {
            var players=new[]{new ParticipantConfig(0,0,ParticipantController.ExternalAgent,Faction.Bastion,0,swap),
                new ParticipantConfig(1,1,ParticipantController.Computer,Faction.Veil,1,1-swap)};
            var authored=new Simulation(participants:new MatchParticipants(players,battlefield:battlefield),adaptiveParticipantLayout:true){ComputerEnabled=false};
            var expected=swap==0?authored.Map.PlayerStart:authored.Map.EnemyStart;
            var nearestOre=authored.Ores.OrderBy(o=>o.Position.DistanceSquaredTo(authored.Base(0).Position)).First();
            var harvester=authored.Units.First(u=>u.Team==0&&u.Kind==Kind.Harvester);
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(authored.Snapshot())));
            check(authored.Base(0).Position==expected&&harvester.Target==nearestOre.Id&&restored.WorldHash()==authored.WorldHash()&&
                restored.Participants?.Battlefield==battlefield,$"Jev: {battlefield} swapped={swap} starts by authored terrain and saves deterministically");
        }
        world=World();var foot=world.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
        var lifter=world.Spawn(0,Kind.Lifter,foot.Position+new Godot.Vector2(1,0));session=new(world,0);packet=session.Decide();
        check(packet.Candidates.Any(c=>c.Id=="load_"+lifter.Id)&&session.Submit(new("load",packet.Snapshot,new[]{"load_"+lifter.Id})).Results.Single().Applied&&lifter.Passengers.Count>0,
            "Jev: nearby infantry can board a lifter through the recorded player action");
        packet=session.Decide();
        check(packet.Candidates.Any(c=>c.Id=="unload_"+lifter.Id)&&session.Submit(new("unload",packet.Snapshot,new[]{"unload_"+lifter.Id})).Results.Single().Applied&&lifter.Passengers.Count==0,
            "Jev: loaded troops can disembark through the recorded player action");
        world=World();world.Time=100;world.Teams[0].Credits=1000;world.Teams[0].SupportReadyAt=0;
        world.Spawn(0,Kind.PowerPlant,world.Base(0).Position+new Godot.Vector2(2,0));world.Spawn(0,Kind.Factory,world.Base(0).Position+new Godot.Vector2(3,0));
        var hostile=world.Spawn(1,Kind.Infantry,world.Base(0).Position+new Godot.Vector2(3,2));world.RefreshVision();
        session=new(world,0);packet=session.Decide();
        check(packet.Candidates.Any(c=>c.Id=="support_"+hostile.Id)&&session.Submit(new("support",packet.Snapshot,new[]{"support_"+hostile.Id})).Results.Single().Applied&&world.Supports.Count>0,
            "Jev: ready faction support uses the visible target and normal cost/cooldown rules");
        foreach(var (faction,kind,action) in new[]{(Faction.Bastion,Kind.StormConduit,"storm"),(Faction.Veil,Kind.MissileSilo,"warhead"),
                     (Faction.Veil,Kind.ChronoChamber,"chrono"),(Faction.Bastion,Kind.FieldEmitter,"field"),(Faction.Resonance,Kind.SignalSpire,"signal-storm")})
        {
            var abilityWorld=new Simulation(participants:new MatchParticipants(new[]{new ParticipantConfig(0,0,ParticipantController.ExternalAgent,faction,0,0),
                new ParticipantConfig(1,1,ParticipantController.Computer,Factions.DefaultOpponent(faction),1,1)})){ComputerEnabled=false};
            abilityWorld.Time=500;abilityWorld.Teams[0].Credits=5000;
            for(int i=0;i<4;i++)abilityWorld.Spawn(0,Kind.PowerPlant,abilityWorld.Base(0).Position+new Godot.Vector2(2+i,0));
            var caster=abilityWorld.Spawn(0,kind,abilityWorld.Base(0).Position+new Godot.Vector2(2,2));
            var victim=abilityWorld.Spawn(1,Kind.Infantry,abilityWorld.Base(0).Position+new Godot.Vector2(3,3));abilityWorld.RefreshVision();
            if(action=="storm")abilityWorld.Teams[0].StormCharge=Simulation.StormChargeSeconds;
            if(action=="warhead")abilityWorld.Teams[0].NukeCharge=Simulation.NukeChargeSeconds;
            if(action=="chrono")abilityWorld.Teams[0].ChronoCharge=Simulation.ChronoChargeSeconds;
            if(action=="field")abilityWorld.Teams[0].FieldCharge=Simulation.FieldChargeSeconds;
            if(action=="signal-storm")caster.SignalCharge=Simulation.SignalChargeSeconds;
            var abilitySession=new AgentSession(abilityWorld,0);var decision=abilitySession.Decide();
            var choice=decision.Candidates.FirstOrDefault(c=>c.Action==action);
            check(choice!=null&&abilitySession.Submit(new("cast-"+action,decision.Snapshot,new[]{choice.Id})).Results.Single().Applied,
                $"Jev: {faction} {action} selects a valid visible target and casts through player rules");
        }
        var recorder=(Session:(AgentSession?)null,World:(Simulation?)null);
        var (log,report)=ReplayRunner.RecordAndVerify("external-agent",()=>World(),180,(s,tick)=>
        {
            recorder.World=s;recorder.Session??=new(s,0);
            if(tick==0){var decision=recorder.Session.Decide();recorder.Session.Submit(new("record",decision.Snapshot,new[]{"build_PowerPlant","advance"}));}
        },s=>s.TickHybridAi());
        check(report.Contains("REPLAY_MATCH_OK")&&log.Entries.Count>=2,"Jev: external construction and army orders replay deterministically: "+report);
        var supportReplay=ReplayRunner.RecordAndVerify("fractional-support",()=>
        {
            var s=World();s.Time=100;s.Teams[0].Credits=2000;s.Teams[0].SupportReadyAt=0;
            s.Spawn(0,Kind.PowerPlant,s.Base(0).Position+new Godot.Vector2(2,0));
            s.Spawn(0,Kind.Factory,s.Base(0).Position+new Godot.Vector2(3,0));
            s.Spawn(1,Kind.Infantry,s.Base(0).Position+new Godot.Vector2(3,2));s.RefreshVision();return s;
        },150,(s,tick)=>{if(tick==0)s.CastSupport(0,s.Base(0).Position+new Godot.Vector2(3.4f,2.2f),out _);},s=>s.TickHybridAi());
        check(supportReplay.Report.Contains("REPLAY_MATCH_OK")&&supportReplay.Log.Entries.Any(e=>e.Action=="support:0"&&e.GoalX%1!=0),
            "Jev: faction support keeps fractional target coordinates in replay: "+supportReplay.Report);
        world=World();session=new(world,0);packet=session.Decide();
        using(var client=new JevClient("test-only",new FakeHandler()))
        {
            var reply=await client.Choose(packet,CancellationToken.None);
            check(reply.Error==""&&reply.Choices.Any(c=>c.Id=="build_PowerPlant")&&reply.Tokens==100,"Jev: typed provider answers parse with usage");
        }
        using(var client=new JevClient("test-only",new FakeHandler(true)))
            check((await client.Choose(packet,CancellationToken.None)).Error!="","Jev: unknown provider choices cannot reach the game");
        var localHandler=new FakeHandler(lowConfidence:true);
        using(var client=new JevClient("",localHandler,AgentProvider.Laya))
        {
            var reply=await client.Choose(packet,CancellationToken.None);
            check(reply.Error==""&&localHandler.LastUri?.ToString()=="http://127.0.0.1:18772/v1/systemone"&&!localHandler.HadAuthorization,
                "Laya: local endpoint uses the typed decision wire format without a cloud key");
        }
        world=World();session=new(world,0);
        using(var localDriver=JevDriverFactory.Create(session,"",handler:new FakeHandler(lowConfidence:true),provider:AgentProvider.Laya))
        {
            localDriver.Tick();await Task.Delay(30);localDriver.Tick();
            check(localDriver.Applied>0,"Laya: legal low-confidence choice still reaches the game");
        }
        var duel=new Simulation(participants:new MatchParticipants(new[]{
            new ParticipantConfig(0,0,ParticipantController.ExternalAgent,Faction.Bastion,0,0){ExternalProvider=AgentProvider.Jev},
            new ParticipantConfig(1,1,ParticipantController.ExternalAgent,Faction.Veil,1,1){ExternalProvider=AgentProvider.Laya}})) {ComputerEnabled=false};
        var restoredDuel=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(duel.Snapshot())));
        check(restoredDuel.Participants!.Players[0].ExternalProvider==AgentProvider.Jev&&
            restoredDuel.Participants.Players[1].ExternalProvider==AgentProvider.Laya,
            "Jev versus Laya: saved match keeps each provider without storing a credential");
        using(var jevSeat=JevDriverFactory.Create(new AgentSession(duel,0),"test-only",handler:new FakeHandler()))
        using(var layaSeat=JevDriverFactory.Create(new AgentSession(duel,1),"",handler:new FakeHandler(lowConfidence:true),provider:AgentProvider.Laya))
        {
            jevSeat.Tick(allowRequest:false);layaSeat.Tick(allowRequest:false);
            check(jevSeat.Calls==0&&layaSeat.Calls==0,"Multi-seat scheduler can defer a provider without losing its session");
            jevSeat.Tick();layaSeat.Tick();await Task.Delay(30);jevSeat.Tick();layaSeat.Tick();
            check(jevSeat.Applied>0&&layaSeat.Applied>0&&duel.Units.Any(u=>u.Team==0&&u.Kind==Kind.PowerPlant)&&
                duel.Units.Any(u=>u.Team==1&&u.Kind==Kind.PowerPlant),
                "Jev versus Laya: independent external seats apply their own legal decisions");
        }
        double clock=0;
        world=World();session=new(world,0);
        using(var driver=JevDriverFactory.Create(session,"test-only",()=>clock,new FakeHandler()))
        {
            driver.Tick();driver.Paused=true;driver.Paused=false;
            await Task.Delay(30);driver.Tick();
            check(driver.Late==1&&driver.Applied==0,"Jev: pausing invalidates a pending decision even after resuming");
            clock=3;driver.Tick();await Task.Delay(30);driver.Tick();
            check(driver.Applied>0,"Jev: a fresh decision after resume executes");
            driver.Calls=JevDriver.MaxCalls;clock=6;driver.Tick();
            check(driver.State=="Budget reached","Jev: request budget stops paid calls");
        }
        world=World();session=new(world,0);packet=session.Decide();
        double cadenceClock=0;
        using(var fast=JevDriverFactory.Create(session,"test-only",()=>cadenceClock,new FakeHandler()))
        {
            fast.Tick();await Task.Delay(30);fast.Tick();cadenceClock=.999;fast.Tick();
            check(fast.Calls==1,"Jev: human-paced cadence does not issue early requests");
            cadenceClock=1;fast.Tick();
            check(fast.Calls==2&&fast.IntervalSeconds==1,"Jev: changed state can trigger a decision after one second");
            fast.Tick();check(fast.Calls==2,"Jev: high-frequency loop never queues duplicate in-flight calls");
        }
        cadenceClock=0;world=World();session=new(world,0);
        using(var quiet=JevDriverFactory.Create(session,"test-only",()=>cadenceClock,new FakeHandler(chooseWait:true)))
        {
            quiet.Tick();await Task.Delay(30);quiet.Tick();cadenceClock=1;quiet.Tick();
            check(quiet.Calls==1,"Jev: unchanged state does not repeat a paid request at the minimum cadence");
            cadenceClock=4;quiet.Tick();check(quiet.Calls==2,"Jev: stable state receives a periodic review");
        }
        world=World();session=new(world,0);packet=session.Decide();
        var portProbe=new System.Net.Sockets.TcpListener(IPAddress.Loopback,0);portProbe.Start();int port=((IPEndPoint)portProbe.LocalEndpoint).Port;portProbe.Stop();
        using var server=new AgentHttpServer(port);using var http=new System.Net.Http.HttpClient{BaseAddress=new Uri(server.Address),Timeout=TimeSpan.FromSeconds(5)};
        var unauthorized=await http.GetAsync("/v1/observation");check(unauthorized.StatusCode==HttpStatusCode.Unauthorized,"Jev API: unauthenticated requests rejected");
        http.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",server.Token);
        async Task<HttpResponseMessage> Request(HttpRequestMessage message,bool paused=false)
        {
            var task=http.SendAsync(message);
            for(int i=0;i<500&&!task.IsCompleted;i++){server.Pump(session,new{state="test"},paused);await Task.Delay(2);}
            return await task;
        }
        using(var response=await Request(new(HttpMethod.Get,"/v1/observation")))
            check(response.IsSuccessStatusCode&&(await response.Content.ReadAsStringAsync()).Contains(session.Id),"Jev API: authenticated observer reads the bound session");
        using(var response=await Request(new(HttpMethod.Post,"/v1/actions"){Content=new StringContent(JsonSerializer.Serialize(new AgentSubmission("http",packet.Snapshot,new[]{"build_PowerPlant"})),Encoding.UTF8,"application/json")},true))
            check(response.StatusCode==HttpStatusCode.Conflict,"Jev API: paused games reject action execution");
        using(var response=await Request(new(HttpMethod.Post,"/v1/actions"){Content=new StringContent(JsonSerializer.Serialize(new AgentSubmission("http",packet.Snapshot,new[]{"build_PowerPlant"})),Encoding.UTF8,"application/json")}))
            check(response.IsSuccessStatusCode&&world.Units.Any(u=>u.Team==0&&u.Kind==Kind.PowerPlant),"Jev API: HTTP action mutates the simulation on its owner thread");
    }
    /// <summary>外部代理测试的 HTTP 替身，提供可重复响应。</summary>
    private sealed class FakeHandler(bool invalid=false,bool chooseWait=false,bool lowConfidence=false):HttpMessageHandler
    {
        public Uri? LastUri;
        public bool HadAuthorization;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellation)
        {
            LastUri=request.RequestUri;HadAuthorization=request.Headers.Authorization!=null;
            using var doc=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellation));
            var answers=doc.RootElement.GetProperty("questions").EnumerateObject().ToDictionary(q=>q.Name,q=>
            {string id=invalid?"invalid_action":chooseWait?q.Value.GetProperty("criteria").EnumerateObject().Select(v=>v.Name).FirstOrDefault(v=>v.EndsWith("_wait"))??q.Value.GetProperty("criteria").EnumerateObject().First().Name:
                q.Value.GetProperty("criteria").EnumerateObject().Select(v=>v.Name).FirstOrDefault(v=>v=="build_PowerPlant")??q.Value.GetProperty("criteria").EnumerateObject().First().Name;
                return new{type="choice",choice=id,confidence=lowConfidence?.05:.9,probabilities=new System.Collections.Generic.Dictionary<string,double>{{id,1}}};});
            return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new{model="jev-test",answers,usage=new{input_tokens=100,output_tokens=10}}))};
        }
    }
}
