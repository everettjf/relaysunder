using Godot;
using System;
using System.Linq;
using System.Text.Json;
namespace SignalFront;

// Engagement measurements, not assertions about human balance or production timing.
public static class CounterBenchmark
{
    public static void Run(SceneTree tree)
    {
        try
        {
            int cases=0;
            foreach(var pair in new[]{(Kind.Infantry,Kind.Rocket),(Kind.Rocket,Kind.Tank),(Kind.Tank,Kind.Infantry),(Kind.Kestrel,Kind.Hornet)})
            foreach(bool reverse in new[]{false,true})
            foreach(var faction in new[]{Faction.Bastion,Faction.Veil})
            {
                var sim=new Simulation(0,faction,faction,expandedMap:false){ComputerEnabled=false};
                sim.Rocks.Clear();sim.Units.RemoveAll(u=>u.Kind!=Kind.Base);
                sim.Base(0).Position=new(1,1);sim.Base(1).Position=new(23,19);
                Kind left=reverse?pair.Item2:pair.Item1,right=reverse?pair.Item1:pair.Item2;
                var kinds=new[]{left,right};
                var fighters=new System.Collections.Generic.List<Unit>();
                for(int team=0;team<2;team++)
                {
                    int count=1320/Content.Get(kinds[team]).Cost;
                    for(int i=0;i<count;i++)
                    {
                        var unit=sim.Spawn(team,kinds[team],new Vector2(team==0?8-i/5*.7f:14+i/5*.7f,8+i%5*.8f));
                        unit.AiLevel=0;fighters.Add(unit);
                    }
                }
                sim.RefreshVision();
                int tick=0;
                for(;tick<3600&&fighters.Any(u=>u.Alive&&u.Team==0)&&fighters.Any(u=>u.Alive&&u.Team==1);tick++)
                {
                    if(tick%90==0)
                        foreach(var unit in fighters.Where(u=>u.Alive))
                        {
                            var target=fighters.Where(u=>u.Alive&&u.Team!=unit.Team&&Combat.CanTarget(unit,u)&&sim.CanSee(unit.Team,u))
                                .OrderBy(u=>unit.Position.DistanceSquaredTo(u.Position)).FirstOrDefault();
                            if(target!=null)sim.Order(unit,"attack",target.Id,target.Position,"Engagement benchmark",true);
                            else sim.Order(unit,"advance",-1,new Vector2(11,10),"Engagement benchmark",true);
                        }
                    sim.Tick(1f/30);
                }
                GD.Print(JsonSerializer.Serialize(new{type="counter",faction=faction.ToString(),reverse,seconds=tick/30f,
                    sides=Enumerable.Range(0,2).Select(team=>new{team,kind=kinds[team].ToString(),
                        count=fighters.Count(u=>u.Team==team),spent=fighters.Count(u=>u.Team==team)*Content.Get(kinds[team]).Cost,
                        survivors=fighters.Count(u=>u.Team==team&&u.Alive),hp=fighters.Where(u=>u.Team==team&&u.Alive).Sum(u=>u.Hp)})}));cases++;
            }
            GD.Print($"COUNTER_BENCHMARK_OK cases={cases} budget=1320 per side; basic direct orders, no production or model");tree.Quit();
        }
        catch(Exception e){GD.PrintErr(e);tree.Quit(1);}
    }
}
