// OfficePlaytest.cs — 普通血量攻楼矩阵、多席位驻军对照与停滞现场快照。
// 学习顺序：OfficeGarrisonTests.cs → ComputerOffices.cs → 当前诊断。
// 使用方式：开发构建 --office-playtest、--office-counter-playtest 或 --office-long-playtest；无头固定步加速，不声称原生帧率、人工体验或统计平衡通过。
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
public static class OfficePlaytest
{
    private const float Step=1f/30;
    public static void Run(SceneTree tree,bool counters=false,bool longMatches=false)
    {
        try
        {
            var rows=new List<object>();
            string path=ProjectSettings.GlobalizePath(longMatches?"res://.build-cache/office-long-playtest.json":counters?"res://.build-cache/office-counter-playtest.json":"res://.build-cache/office-playtest.json");
            void Record(object result)
            {
                rows.Add(result);GD.Print(JsonSerializer.Serialize(result));
                File.WriteAllText(path,JsonSerializer.Serialize(rows,new JsonSerializerOptions{WriteIndented=true}));
            }
            if(longMatches)
            {
                foreach(int map in new[]{13,31})foreach(bool enabled in new[]{false,true})Record(Match(map,enabled,1800));
            }
            else if(counters)
            {
                foreach(var faction in new[]{Faction.Bastion,Faction.Veil,Faction.Resonance})
                foreach(var kind in new[]{Kind.Infantry,Kind.Rocket})
                foreach(var attacker in new[]{Kind.Artillery,Kind.Atlas,Kind.Hornet,Kind.Skyhammer})Record(Duel(faction,kind,6,attacker));
            }
            else
            {
                foreach(var faction in new[]{Faction.Bastion,Faction.Veil,Faction.Resonance})
                foreach(var kind in new[]{Kind.Infantry,Kind.Rocket})
                foreach(int crew in new[]{0,1,2,4,6})Record(Duel(faction,kind,crew));
                foreach(int map in new[]{13,21,31})foreach(bool enabled in new[]{false,true})Record(Match(map,enabled));
            }
            GD.Print("OFFICE_PLAYTEST_COMPLETE results="+rows.Count+" path="+path);tree.Quit();
        }
        catch(Exception error){GD.PrintErr("OFFICE_PLAYTEST_FAILED "+error);tree.Quit(1);}
    }
    private static object Duel(Faction faction,Kind kind,int count,Kind attackerKind=Kind.Tank)
    {
        var s=new Simulation(21,playerFaction:faction,enemyFaction:faction,officeGarrisons:true){ComputerEnabled=false};
        s.MutableUnits.RemoveAll(u=>!u.Building);
        var office=s.Offices.First(o=>o.Plot.Capacity==6&&s.Units.All(u=>u.Position.DistanceTo(o.Plot.Entrance)>20));
        for(int i=0;i<count;i++)
        {
            var soldier=s.Spawn(1,kind,office.Plot.Entrance);
            if(!office.TryEnter(soldier,s.MutableUnits))throw new Exception("Could not populate duel office");
        }
        // A passive observer fixes scouting across crew sizes, including an empty neutral
        // office. Tank and crew health/weapons are never overridden; only initial placement is controlled.
        var observer=s.Spawn(0,Kind.Wisp,office.Plot.Entrance);
        var tanks=new List<Unit>();
        var cells=from x in Enumerable.Range(0,s.Width) from y in Enumerable.Range(0,s.Height)
            let point=new Vector2(x,y) let d=point.DistanceTo(office.Plot.Entrance)
            where d>=8&&d<=11&&s.Walkable(new(x,y))
            orderby d,y,x select point;
        foreach(var point in cells)
        {
            if(tanks.Any(u=>u.Position.DistanceSquaredTo(point)<2.25f))continue;
            var tank=s.Spawn(0,attackerKind,point);s.RefreshVision();
            if(!s.CanMoveTo(tank,point)||!s.AttackOffice(tank,office.Plot.Id,out _))
            {s.MutableUnits.Remove(tank);continue;}
            tanks.Add(tank);if(tanks.Count==3)break;
        }
        if(tanks.Count!=3)throw new Exception("Could not find three legal tank approaches");
        float firstDamage=-1;float previous=office.Health;
        while(s.Time<180&&office.Alive&&tanks.Any(u=>u.Alive))
        {
            s.Tick(Step);
            if(firstDamage<0&&office.Health<previous)firstDamage=s.Time;
        }
        if(attackerKind!=Kind.Tank)return new{type="counter",s.OfficeRulesRevision,s.AtlasLayoutRevision,faction=faction.ToString(),crewKind=kind.ToString(),crew=count,
            attackerKind=attackerKind.ToString(),attackers=3,attackerMaxHp=tanks[0].MaxHp,range=tanks[0].Range,
            seconds=s.Time,firstOfficeDamage=firstDamage,collapsed=!office.Alive,officeHp=office.Health,
            survivingAttackers=tanks.Count(u=>u.Alive),remainingHp=tanks.Sum(u=>Math.Max(0,u.Hp)),observerAlive=observer.Alive,
            attackerCost=3*Content.Get(attackerKind).Cost,crewCost=count*Content.Get(kind).Cost,
            timedOut=s.Time>=180&&office.Alive&&tanks.Any(u=>u.Alive),
            states=tanks.Select(u=>new{u.Id,u.Alive,u.Action,u.Deployed,path=u.Path.Count,x=u.Position.X,y=u.Position.Y,goalX=u.Goal.X,goalY=u.Goal.Y}).ToArray()};
        return new{type="duel",s.OfficeRulesRevision,s.AtlasLayoutRevision,faction=faction.ToString(),crewKind=kind.ToString(),crew=count,office=office.Plot.Id,
            officeMaxHp=office.Plot.MaximumHealth,tankCount=3,tankMaxHp=tanks[0].MaxHp,
            seconds=s.Time,firstOfficeDamage=firstDamage,collapsed=!office.Alive,officeHp=office.Health,
            survivingTanks=tanks.Count(u=>u.Alive),tankHp=tanks.Sum(u=>Math.Max(0,u.Hp)),
            crewCost=count*Content.Get(kind).Cost,tankCost=3*Content.Get(Kind.Tank).Cost,
            timedOut=s.Time>=180&&office.Alive&&tanks.Any(u=>u.Alive)};
    }
    // Diagnostic-owned trajectory history never changes orders, paths, vision or world RNG.
    // A stationary movement intent is only a candidate: defense, cover and traffic can be valid.
    private sealed record MotionTrace(Vector2 Anchor,Vector2 Goal,string Action,float Since);
    private sealed record MotionCandidate(int Id,int Owner,string Kind,float Start,float End,float Seconds,
        float X,float Y,float GoalX,float GoalY,string Action,string Reason,int Path,float Hp);
    private static object Match(int map,bool enabled,int maximumSeconds=900)
    {
        int owners=WorldAtlas.Briefs[map-WorldAtlas.FirstIndex].Players;
        var config=new MatchParticipants(MatchParticipants.FreeForAll(owners,false).Players.Select(p=>p with
            {Faction=(Faction)(1+p.Id%3)}),battlefield:(ParticipantMap)(map-WorldAtlas.FirstIndex+5));
        var s=new Simulation(participants:config,adaptiveParticipantLayout:true,officeGarrisons:enabled);
        var ever=new HashSet<int>();var peak=new int[owners];float firstGarrison=-1;int damagedOffices=0;
        float nextReport=60;int peakEntries=0,peakAssaults=0;float longestEntry=0;
        var pendingSince=new Dictionary<(int Unit,int Office),float>();
        var motion=new Dictionary<int,MotionTrace>();
        var candidates=new Dictionary<int,MotionCandidate>();
        bool trackMotion=maximumSeconds>900;
        string motionStem=ProjectSettings.GlobalizePath($"res://.build-cache/office-motion-map{map}-{(enabled?"on":"off")}");
        if(trackMotion)
        {
            // A subsequent run may have no long stall; do not leave its predecessor's scene.
            File.Delete(motionStem+"-world.json");File.Delete(motionStem+"-context.json");
        }
        float capturedMotionSeconds=60;
        float capturedEntrySeconds=0;
        string entryStem=ProjectSettings.GlobalizePath($"res://.build-cache/office-entry-map{map}-{(enabled?"on":"off")}");
        if(trackMotion){File.Delete(entryStem+"-world.json");File.Delete(entryStem+"-context.json");}
        ulong? hashAt900=null;
        while(!s.Finished&&s.Time<maximumSeconds)
        {
            s.TickHybridAi();s.Tick(Step);
            if(trackMotion&&hashAt900==null&&s.Time>=900)hashAt900=s.WorldHash();
            if(s.TickIndex%30!=0)continue;
            foreach(var office in s.Offices)
            foreach(var soldier in office.Occupants)
            {
                ever.Add(soldier.Id);if(firstGarrison<0)firstGarrison=s.Time;
            }
            for(int owner=0;owner<owners;owner++)peak[owner]=Math.Max(peak[owner],s.GarrisonCount(owner));
            if(trackMotion)
            {
                var tracked=new HashSet<int>();
                foreach(var unit in s.Units.Where(u=>u.Ready&&!u.Building&&!u.Airborne&&!u.Seaborne&&
                    u.Kind is Kind.Infantry or Kind.Rocket or Kind.Tank or Kind.PrismTank or Kind.Artillery or Kind.Atlas&&
                    u.Action is "move" or "advance" or "attack" or "retreat" or "capture"&&
                    u.Position.DistanceSquaredTo(u.Goal)>2.25f&&s.Time-u.LastVisualShotAt>2))
                {
                    tracked.Add(unit.Id);
                    if(!motion.TryGetValue(unit.Id,out var trace)||trace.Action!=unit.Action||
                        trace.Goal.DistanceSquaredTo(unit.Goal)>1||trace.Anchor.DistanceSquaredTo(unit.Position)>.25f)
                    {motion[unit.Id]=new(unit.Position,unit.Goal,unit.Action,s.Time);continue;}
                    float duration=s.Time-trace.Since;
                    if(duration>=20&&(!candidates.TryGetValue(unit.Id,out var prior)||duration>prior.Seconds))
                        candidates[unit.Id]=new(unit.Id,unit.Team,unit.Kind.ToString(),trace.Since,s.Time,duration,
                            unit.Position.X,unit.Position.Y,unit.Goal.X,unit.Goal.Y,unit.Action,unit.Reason,unit.Path.Count,unit.Hp);
                }
                foreach(int id in motion.Keys.Where(id=>!tracked.Contains(id)).ToArray())motion.Remove(id);
            }
            if(s.Time<nextReport)continue;
            nextReport+=60;
            var snapshot=s.Snapshot();peakEntries=Math.Max(peakEntries,snapshot.OfficeEntries.Count);
            // Preserve the live scene, not just a terminal list containing already dead units.
            // Diagnostic reads and file writes must not change commands, paths or world RNG.
            if(trackMotion)
            {
                var stalled=candidates.Values.Where(c=>c.End>=s.Time-1.1f&&c.Seconds>capturedMotionSeconds)
                    .OrderByDescending(c=>c.Seconds).ThenBy(c=>c.Id).FirstOrDefault();
                if(stalled!=null&&s.Get(stalled.Id) is {Alive:true} unit)
                {
                    string stem=motionStem;
                    File.WriteAllText(stem+"-world.json",SaveGame.Encode(snapshot));
                    File.WriteAllText(stem+"-context.json",JsonSerializer.Serialize(new
                    {
                        candidate=stalled,hash=s.WorldHash(),s.Time,
                        next=unit.Path.Take(4).Select(p=>new{x=p.X,y=p.Y,endpointClear=s.CanMoveTo(unit,p),
                            segmentClear=s.PathStepClear(unit.Position,p,unit.Seaborne)}).ToArray(),
                        neighbors=s.Units.Where(u=>u.Alive&&u.Id!=unit.Id&&u.Position.DistanceSquaredTo(unit.Position)<36)
                            .OrderBy(u=>u.Id).Select(u=>new{u.Id,u.Team,kind=u.Kind.ToString(),u.Building,u.Hp,
                                x=u.Position.X,y=u.Position.Y,u.Action,path=u.Path.Count}).ToArray()
                    },new JsonSerializerOptions{WriteIndented=true}));
                    capturedMotionSeconds=stalled.Seconds;
                }
            }
            peakAssaults=Math.Max(peakAssaults,snapshot.OfficeAttacks.Count);
            foreach(var entry in snapshot.OfficeEntries)
            {
                var key=(entry.UnitId,entry.OfficeId);
                if(!pendingSince.ContainsKey(key))pendingSince[key]=s.Time;
                longestEntry=Math.Max(longestEntry,s.Time-pendingSince[key]);
                float duration=s.Time-pendingSince[key];
                if(trackMotion&&duration>=60&&duration>capturedEntrySeconds&&s.Get(entry.UnitId) is {} entrant)
                {
                    var office=s.Offices.First(o=>o.Plot.Id==entry.OfficeId);
                    File.WriteAllText(entryStem+"-world.json",SaveGame.Encode(snapshot));
                    File.WriteAllText(entryStem+"-context.json",JsonSerializer.Serialize(new
                    {
                        s.Time,duration,hash=s.WorldHash(),entry.UnitId,entry.OfficeId,
                        entrant.Action,entrant.Source,entrant.Reason,entrant.Hp,entrant.LockUntil,
                        x=entrant.Position.X,y=entrant.Position.Y,goalX=entrant.Goal.X,goalY=entrant.Goal.Y,
                        path=entrant.Path.Select(p=>new{x=p.X,y=p.Y}).ToArray(),pending=s.PathPending(entrant),
                        office.Owner,office.Health,capacity=office.Plot.Capacity,occupants=office.Occupants.Count,
                        entranceX=office.Plot.Entrance.X,entranceY=office.Plot.Entrance.Y,
                        distance=entrant.Position.DistanceTo(office.Plot.Entrance),
                        endpointClear=s.CanMoveTo(entrant,office.Plot.Entrance),
                        segmentClear=s.PathStepClear(entrant.Position,office.Plot.Entrance)
                    },new JsonSerializerOptions{WriteIndented=true}));
                    capturedEntrySeconds=duration;
                }
            }
            foreach(var key in pendingSince.Keys.Where(key=>snapshot.OfficeEntries.All(e=>e.UnitId!=key.Unit||e.OfficeId!=key.Office)).ToArray())pendingSince.Remove(key);
            damagedOffices=s.Offices.Count(o=>o.Health<o.Plot.MaximumHealth);
            GD.Print($"OFFICE_MATCH_PROGRESS map={map} enabled={enabled} seconds={s.Time:F0} living={s.Units.Count(u=>u.Alive)} garrisoned={s.Offices.Sum(o=>o.Occupants.Count)} entered={ever.Count} damaged={damagedOffices}");
            if(trackMotion)GD.Print("OFFICE_MOTION_CANDIDATES "+JsonSerializer.Serialize(candidates.Values.OrderByDescending(c=>c.Seconds).ThenBy(c=>c.Id).Take(8)));
            if(enabled)GD.Print("OFFICE_MATCH_OPPORTUNITIES "+JsonSerializer.Serialize(Enumerable.Range(0,owners).Select(owner=>new
            {
                owner,known=s.Offices.Count(o=>s.ObserveOffice(owner,o.Plot.Id)?.Visible==true),
                infantry=s.Units.Where(u=>u.Team==owner&&u.Ready&&u.Kind is Kind.Infantry or Kind.Rocket)
                    .GroupBy(u=>u.Source+":"+u.Action).Select(g=>new{state=g.Key,count=g.Count()}).ToArray(),
                nearest=s.Units.Where(u=>u.Team==owner&&u.Ready&&u.Kind is Kind.Infantry or Kind.Rocket)
                    .SelectMany(u=>s.Offices.Where(o=>s.ObserveOffice(owner,o.Plot.Id)?.Visible==true)
                    .Select(o=>u.Position.DistanceTo(o.Plot.Entrance))).DefaultIfEmpty(-1).Min()
            })));
        }
        var encoded=SaveGame.Encode(s.Snapshot());
        if(enabled)File.WriteAllText(ProjectSettings.GlobalizePath($"res://.build-cache/office-{(trackMotion?"long-":"")}playtest-map{map}-final.json"),encoded);
        var restored=Simulation.Restore(SaveGame.Decode(encoded));
        if(restored.WorldHash()!=s.WorldHash())throw new Exception("Natural office match save/restore hash mismatch");
        return new{type="match",s.OfficeRulesRevision,s.AtlasLayoutRevision,map=s.Map.Name,mapIndex=map,owners,enabled,seconds=s.Time,maximumSeconds,s.Finished,s.Winner,
            firstGarrison,uniqueGarrisoned=ever.Count,peakGarrisonByOwner=peak,peakEntries,peakAssaults,
            longestEntrySampleSeconds=longestEntry,damagedOffices,collapsed=s.Offices.Count(o=>!o.Alive),
            produced=s.Teams.Select(e=>e.Produced).ToArray(),earned=s.Teams.Select(e=>e.Earned).ToArray(),
            survivors=Enumerable.Range(0,owners).Select(s.MobileCount).ToArray(),saveRoundtrip=true,hash=s.WorldHash(),
            hashAt900,motionCandidates=candidates.Values.OrderByDescending(c=>c.Seconds).ThenBy(c=>c.Id).ToArray()};
    }
}
