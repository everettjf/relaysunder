// ParticipantLayoutTests.cs — 回归验证参与者出生布局的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
/// <summary>回归验证参与者出生布局的正常路径与边界条件。</summary>
public static class ParticipantLayoutTests
{
    /// <summary>回归验证参与者出生布局的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        // Procedural layouts support 2–6 seats; authored campaign battlefields use two fixed starts.
        foreach(var terrain in new[]{ParticipantMap.Convergence,ParticipantMap.TidalRing})
        for(int count=2;count<=6;count++)
        {
            var config=new MatchParticipants(MatchParticipants.FreeForAll(count,false).Players,battlefield:terrain);
            var world=new Simulation(participants:config,adaptiveParticipantLayout:true){ComputerEnabled=false};
            var starts=Enumerable.Range(0,count).Select(i=>world.Base(i).Position).ToArray();
            float closest=starts.SelectMany((a,i)=>starts.Where((_,j)=>j!=i).Select(a.DistanceTo)).Min();
            check(Math.Abs(closest-30)<.01f,$"adaptive {terrain}/{count}: nearest cores are thirty tiles apart");
            check(world.Ores.All(o=>o.Position.X>=0&&o.Position.Y>=0&&o.Position.X<world.Width&&o.Position.Y<world.Height&&!world.Water.Contains(Simulation.Cell(o.Position))),$"adaptive {terrain}/{count}: starting and expansion ore remains on land");
            for(int owner=0;owner<count;owner++)
            {
                var path=world.FindPath(starts[owner]+new Vector2(0,2),starts[(owner+1)%count]+new Vector2(0,2));
                check(path.Count>0,$"adaptive {terrain}/{count}/{owner}: neighbouring sectors connected");
            }
            var saved=SaveGame.Decode(SaveGame.Encode(world.Snapshot()));var restored=Simulation.Restore(saved);
            check(saved.Version==7&&restored.AdaptiveParticipantLayout&&restored.Width==world.Width&&world.WorldHash()==restored.WorldHash(),$"adaptive {terrain}/{count}: version seven preserves map and state");
            saved.Version=6;bool rejected=false;try{SaveGame.Decode(SaveGame.Encode(saved));}catch(System.IO.InvalidDataException){rejected=true;}
            check(rejected,$"adaptive {terrain}/{count}: older version cannot reinterpret new map");
            var archived=new Simulation(participants:config);var old=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(archived.Snapshot())));
            check(!old.AdaptiveParticipantLayout&&old.Width==64&&old.Base(0).Position==ParticipantBattlefield.Start(count,0)&&old.WorldHash()==archived.WorldHash(),$"archived {terrain}/{count}: original map unchanged");
        }
        foreach(bool adaptive in new[]{false,true})
        foreach(int revision in new[]{3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20})
        {
            var config=new MatchParticipants(MatchParticipants.FreeForAll(3,false).Players,battlefield:ParticipantMap.TidalRing);
            var world=new Simulation(participants:config,adaptiveParticipantLayout:adaptive){ComputerEnabled=false,ParticipantRulesRevision=revision};
            var home=world.Base(0).Position;
            world.Spawn(0,Kind.Factory,home+new Vector2(2,3));
            world.Spawn(0,Kind.Refinery,home+new Vector2(3,0));
            world.Spawn(0,Kind.Harvester,home+new Vector2(2,1));
            world.Spawn(0,Kind.Shipyard,home+new Vector2(-5,0));
            float threshold=adaptive?(revision>=5?90:revision==4?120:180):180;
            world.Time=threshold-.1f;
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(world.Snapshot())));
            check(restored.ParticipantRulesRevision==revision&&!restored.NavalEconomyReady(0)&&restored.ComputerTechnologyReserve(0)==0,
                $"naval revision {revision} adaptive={adaptive}: saved pre-opening state preserves both gates");
            restored.Time=threshold;
            check(restored.NavalEconomyReady(0)&&restored.ComputerTechnologyReserve(0)==Content.Get(Kind.Tidebreaker).Cost+350,
                $"naval revision {revision} adaptive={adaptive}: planning and savings start together");
            restored.Units.Single(u=>u.Team==0&&u.Kind==Kind.Factory).Hp=0;
            check(!restored.NavalEconomyReady(0)&&restored.ComputerTechnologyReserve(0)==0,
                $"naval revision {revision} adaptive={adaptive}: lost factory removes opening eligibility");
        }
    }
}
