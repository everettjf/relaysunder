using System;
using System.Linq;
using System.IO;
using System.Text.Json.Nodes;
using Godot;
namespace SignalFront;
internal static class LargeMapTests
{
    internal static void Run(Action<bool,string> check)
    {
        check(Maps.All.Length>=6&&Maps.All[Maps.DefaultIndex].Width>=80,"Large map catalog offers six choices and defaults to a large battlefield");
        for(int index=Maps.LegacyCount;index<Maps.All.Length;index++)
        {
            var sim=new Simulation(index){ComputerEnabled=false};
            check(sim.Width*sim.Height>=4800&&sim.Base(0).Position.DistanceTo(sim.Base(1).Position)>=60,$"Large map {index}: at least 4800 cells and 60-tile base separation");
            check(sim.Units.All(u=>sim.Terrain(Simulation.Cell(u.Position)))&&sim.Ores.All(o=>sim.Walkable(Simulation.Cell(o.Position))),$"Large map {index}: starts and ore on usable land");
            foreach(int team in new[]{0,1})
            {
                var guard=sim.Units.First(u=>u.Team==team&&u.Kind==Kind.Infantry);
                check(sim.FindPath(guard.Position,sim.RelayPosition).Count>0&&sim.FindPath(guard.Position,sim.Approach(sim.Base(1-team).Position,guard.Position)).Count>=50&&sim.Ores.All(o=>sim.FindPath(guard.Position,o.Position).Count>0),$"Large map {index}/{team}: long enemy approach, relay and resource routes exist");
                check(!sim.CanSee(team,sim.Base(1-team))&&sim.KnownOreAmount(team,sim.Ores[team])==8000,$"Large map {index}/{team}: own ore known, enemy start concealed");
                sim.RelayOwner=team;sim.RefreshVision();
                check(sim.Ores.Skip(2).All(o=>sim.InBuildArea(team,o.Position)),$"Large map {index}/{team}: central resources support actual relay expansion");
            }
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
            check(restored.Width==sim.Width&&restored.Height==sim.Height&&restored.Water.SetEquals(sim.Water)&&restored.RelayPosition==sim.RelayPosition,$"Large map {index}: geometry survives save/load");
            if(sim.Water.Count>0)
                check(sim.FindPath(new Vector2(10,10),new Vector2(sim.Width-11,10),true).Count>60,$"Large coast {index}: ships can traverse the ocean");
            var invalid=JsonNode.Parse(SaveGame.Encode(sim.Snapshot()))!;invalid["Version"]=2;
            bool rejected=false;try{SaveGame.Decode(invalid.ToJsonString());}catch(InvalidDataException){rejected=true;}
            check(rejected,$"Large map {index}: invalid legacy geometry rejected explicitly");
            var before=sim.Units.Where(u=>u.Kind==Kind.Harvester).ToDictionary(u=>u.Id,u=>u.Cargo);
            for(int tick=0;tick<900;tick++)sim.Tick(1f/30);
            check(sim.Units.Where(u=>u.Kind==Kind.Harvester).All(u=>u.Cargo>before[u.Id]),$"Large map {index}: both starting harvesters actually reach and collect ore");
        }
    }
}
