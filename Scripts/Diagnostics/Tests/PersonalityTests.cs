// PersonalityTests.cs — 回归验证 revision 35 的电脑性格（空军、海军、要塞）与席位收入让分。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → Scripts/Simulation/RuleSets.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
// The profile table is checked directly; the behaviour is checked in natural computer-versus-computer matches on the
// default two-seat battlefield, comparing each personality with Balanced under the same seed-free deterministic rules.
public static class PersonalityTests
{
    /// <summary>回归验证电脑性格与让分；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        check((int)RuleSet.Balanced==0&&(int)RuleSet.Rush==1&&(int)RuleSet.Counterattack==2&&(int)RuleSet.Expansion==3&&(int)RuleSet.Air==4&&(int)RuleSet.Naval==5&&(int)RuleSet.Fortress==6,
            "personality: stored rule-set values are stable and the new ones are appended");
        check(RuleSets.Get(RuleSet.Air).AirWing==2&&RuleSets.Get(RuleSet.Naval).Fleet==3&&RuleSets.Get(RuleSet.Fortress).Turrets==3&&
            new[]{RuleSet.Balanced,RuleSet.Rush,RuleSet.Counterattack,RuleSet.Expansion}.All(s=>RuleSets.Get(s) is {AirWing:0,Fleet:0,Turrets:0}),
            "personality: only the new personalities carry air, fleet or turret emphasis");
        // Natural matches: seat 1 takes the personality, seat 0 stays Balanced, both computers, eight minutes.
        (int Aircraft,int Turrets,int Ships) Peak(RuleSet style,ParticipantMap map=ParticipantMap.Convergence)
        {
            var players=MatchParticipants.FreeForAll(2,false).Players.Select(p=>p with{Controller=ParticipantController.Computer,Difficulty=OpponentDifficulty.Veteran,RuleSet=p.Id==1?style:RuleSet.Balanced}).ToArray();
            var world=new Simulation(participants:new MatchParticipants(players,battlefield:map),adaptiveParticipantLayout:true,startingCredits:10000);
            // Keep both cores alive so the build-up is observed rather than who wins.
            int turrets=0,ships=0;var aircraftSeen=new System.Collections.Generic.HashSet<int>();
            for(int tick=0;tick<30*480&&!world.Finished;tick++)
            {
                world.TickHybridAi();world.Tick(1f/30);
                if(tick%30!=0)continue;
                foreach(var core in world.Units.Where(u=>u.Alive&&u.Kind==Kind.Base))core.Hp=core.MaxHp;
                // Strike aircraft built over the match: raids lose them, so the standing count understates the wing.
                foreach(var plane in world.Units)if(plane.Alive&&plane.Team==1&&plane.Kind is Kind.Hornet or Kind.Skyhammer or Kind.Marauder)aircraftSeen.Add(plane.Id);
                turrets=Math.Max(turrets,world.Units.Count(u=>u.Alive&&u.Team==1&&u.Kind==Kind.Turret));
                ships=Math.Max(ships,world.Units.Count(u=>u.Alive&&u.Team==1&&u.Kind==Kind.Tidebreaker));
            }
            return (aircraftSeen.Count,turrets,ships);
        }
        var balanced=Peak(RuleSet.Balanced);var air=Peak(RuleSet.Air);var fortress=Peak(RuleSet.Fortress);
        GD.Print($"PERSONALITY balanced={balanced} air={air} fortress={fortress}");
        check(air.Aircraft>=balanced.Aircraft+3,$"personality: Air fields a strike wing ({air.Aircraft} aircraft against Balanced's {balanced.Aircraft})");
        check(fortress.Turrets>=balanced.Turrets+2,$"personality: Fortress builds extra turrets ({fortress.Turrets} against Balanced's {balanced.Turrets})");
        var seaBalanced=Peak(RuleSet.Balanced,ParticipantMap.TidalRing);var sea=Peak(RuleSet.Naval,ParticipantMap.TidalRing);
        GD.Print($"PERSONALITY sea balanced={seaBalanced} naval={sea}");
        check(sea.Ships>seaBalanced.Ships,$"personality: Naval builds a larger fleet on a coastal map ({sea.Ships} against Balanced's {seaBalanced.Ships})");
        // Revision 35 base layout: two computers of one faction facing each other across a two-player atlas map place
        // their opening structures as reflections (earlier rules produced half-turns, which starved the eastern start).
        int Layout(int revision)
        {
            var seats=MatchParticipants.FreeForAll(2,false).Players.Select(p=>p with{Controller=ParticipantController.Computer,Difficulty=OpponentDifficulty.Veteran,Faction=Faction.Bastion}).ToArray();
            var world=new Simulation(participants:new MatchParticipants(seats,battlefield:(ParticipantMap)5),adaptiveParticipantLayout:true,startingCredits:5000);
            if(revision<35){world.ParticipantRulesRevision=revision;world.CombinedArms=false;}
            for(int tick=0;tick<30*100;tick++){world.TickHybridAi();world.Tick(1f/30);}
            // Offsets from each core with x measured towards the relay, so a reflected pair reads the same.
            string Side(int team)
            {
                var home=world.Base(team).Position;float towards=MathF.Sign(world.RelayPosition.X-home.X);
                return string.Join(" ",world.Units.Where(u=>u.Alive&&u.Team==team&&u.Building&&u.Kind!=Kind.Base&&u.Kind!=Kind.Wall)
                    .Select(u=>$"{u.Kind}:{(int)MathF.Round((u.Position.X-home.X)*towards)},{(int)MathF.Round(u.Position.Y-home.Y)}").OrderBy(text=>text,StringComparer.Ordinal));
            }
            var west=Side(0).Split(' ');var east=Side(1).Split(' ');
            int shared=west.Intersect(east).Count();
            GD.Print($"LAYOUT r{revision} shared={shared} west={string.Join(" ",west)} | east={string.Join(" ",east)}");
            return shared;
        }
        // Footprints and exit order are not reflected, so later structures still differ; the opening structures match.
        int reflected=Layout(35),turned=Layout(34);
        check(reflected>=3&&reflected>turned,$"layout: facing computer bases share their opening structure sites under revision 35 ({reflected} shared against {turned} under 34)");
        // Handicap: income scales, zero is absent from the save, and out-of-range values are refused.
        MatchParticipants Seats(int shift)=>new(MatchParticipants.FreeForAll(2,false).Players.Select(p=>p.Id==1?p with{IncomeShift=shift}:p));
        var boosted=new Simulation(participants:Seats(50),adaptiveParticipantLayout:true){ComputerEnabled=false};
        check(boosted.IncomeScale(0)==1&&boosted.IncomeScale(1)==1.5f&&new Simulation(expandedMap:false).IncomeScale(1)==1,"handicap: income scale follows the seat and is 1 without participants");
        // The first unload of a full harvester parked at its own refinery: only that one credit change is measured.
        float Delivered(Simulation world,int team)
        {
            var refinery=world.Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.Refinery&&u.Ready)??world.Spawn(team,Kind.Refinery,world.Base(team).Position+new Vector2(6,0));
            var harvester=world.Spawn(team,Kind.Harvester,refinery.Position+new Vector2(0,1.5f));
            harvester.Cargo=160;
            float before=world.Teams[team].Credits;
            for(int i=0;i<900&&world.Teams[team].Credits==before;i++)world.Tick(1f/30);
            return world.Teams[team].Credits-before;
        }
        float normal=Delivered(boosted,0),raised=Delivered(boosted,1);
        check(normal==160&&raised==240,$"handicap: a 160 load pays {normal} normally and {raised} at +50%");
        string json=SaveGame.Encode(boosted.Snapshot());
        check(json.Replace(" ","").Contains("\"IncomeShift\":50")&&!SaveGame.Encode(new Simulation(participants:Seats(0),adaptiveParticipantLayout:true).Snapshot()).Contains("IncomeShift"),"handicap: saved with the seat and omitted when zero");
        check(Simulation.Restore(SaveGame.Decode(json)).IncomeScale(1)==1.5f,"handicap: restored from a save");
        // Quick skirmish: the opponent's style is stored with the world, part of its hash, and never applies to seat 0.
        var styled=new Simulation(expandedMap:false){ComputerEnabled=false,OpponentStyle=RuleSet.Air};var unstyled=new Simulation(expandedMap:false){ComputerEnabled=false};
        check(styled.RuleSetFor(1)==RuleSet.Air&&styled.RuleSetFor(0)==RuleSet.Balanced&&unstyled.RuleSetFor(1)==RuleSet.Balanced,"style: a quick skirmish opponent takes the stored personality");
        check(styled.WorldHash()!=unstyled.WorldHash()&&Simulation.Restore(SaveGame.Decode(SaveGame.Encode(styled.Snapshot()))).OpponentStyle==RuleSet.Air&&
            !SaveGame.Encode(unstyled.Snapshot()).Contains("OpponentStyle"),"style: hashed, saved, restored and absent when Balanced");
        bool refused=false;try{Seats(150);}catch(ArgumentException){refused=true;}
        check(refused,"handicap: out-of-range income is refused");
    }
}
