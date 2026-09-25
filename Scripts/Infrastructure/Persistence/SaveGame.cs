using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace SignalFront;
public sealed class VectorSaveConverter:JsonConverter<Vector2>
{
    public override Vector2 Read(ref Utf8JsonReader r,Type t,JsonSerializerOptions o)
    {if(r.TokenType!=JsonTokenType.StartArray)throw new JsonException();r.Read();float x=r.GetSingle();r.Read();float y=r.GetSingle();r.Read();if(r.TokenType!=JsonTokenType.EndArray)throw new JsonException();return new(x,y);}
    public override void Write(Utf8JsonWriter w,Vector2 v,JsonSerializerOptions o){w.WriteStartArray();w.WriteNumberValue(v.X);w.WriteNumberValue(v.Y);w.WriteEndArray();}
}
public static class SaveGame
{
    // Six-owner 320x240 exploration grids exceed the former 4 MB text limit.
    public const int MaximumBytes=16_000_000;
    public static readonly JsonSerializerOptions Options=new(){IncludeFields=true,IgnoreReadOnlyProperties=true,WriteIndented=true,NumberHandling=JsonNumberHandling.AllowNamedFloatingPointLiterals,Converters={new VectorSaveConverter()}};
    public static string Encode(SavedGame save)=>JsonSerializer.Serialize(save,Options);
    public static SavedGame Decode(string json)
    {
        if(json.Length>MaximumBytes)throw new InvalidDataException("Save file is too large.");
        var s=JsonSerializer.Deserialize<SavedGame>(json,Options)??throw new InvalidDataException("Empty save file.");
        if(s.ParticipantRulesRevision is <0 or >20)throw new InvalidDataException("Unsupported participant rules revision.");
        if(!Enum.IsDefined(s.Difficulty))throw new InvalidDataException("Unsupported difficulty.");
        if(s.MapIndex<0||s.MapIndex>=Maps.All.Length)throw new InvalidDataException("Unsupported map.");
        if(s.Version is not (1 or 2 or 3 or 4 or 5 or 6 or 7))throw new InvalidDataException("Unsupported save version.");
        if((s.Version<3||!s.ExpandedMap)&&s.MapIndex>=Maps.LegacyCount)throw new InvalidDataException("Large maps require expanded geometry.");
        MatchParticipants? participants=null;
        if(s.Participants!=null)
        {
            if(s.Version is not (5 or 6 or 7)||!s.ExpandedMap)throw new InvalidDataException("Participant match requires an expanded participant save.");
            try{participants=new MatchParticipants(s.Participants,s.SharedAllianceVision,s.Battlefield);}
            catch(ArgumentException e){throw new InvalidDataException("Invalid participant configuration.",e);}
        }
        if(s.AdaptiveParticipantLayout&&(s.Version<7||participants==null))throw new InvalidDataException("Adaptive participant layout requires version 7 and participants.");
        int ownerCount=participants?.Players.Count??2;
        bool Owner(int id)=>id>=0&&id<ownerCount;
        if(participants!=null&&(s.ParticipantDirectorTimes?.Length!=ownerCount||s.ParticipantDirectorTimes.Any(t=>!float.IsFinite(t)||t<0)))
            throw new InvalidDataException("Invalid participant director state.");
        var map=participants==null?Maps.Get(s.MapIndex,s.Version>=3&&s.ExpandedMap):ParticipantBattlefield.Create(ownerCount,participants!.Battlefield,s.AdaptiveParticipantLayout);
        bool AirPoint(Vector2 p)=>float.IsFinite(p.X)&&float.IsFinite(p.Y)&&p.X>=0&&p.Y>=0&&p.X<map.Width&&p.Y<map.Height;
        bool Fin(float n)=>float.IsFinite(n);
        bool Point(Vector2 p)=>Fin(p.X)&&Fin(p.Y)&&Math.Abs(p.X)<Math.Max(100,map.Width+16)&&Math.Abs(p.Y)<Math.Max(100,map.Height+16);
        if(s.Units==null||s.Units.Count is <2 or >2048||s.Teams?.Length!=ownerCount||s.Ores==null||s.Ores.Count>64||s.Shells==null||s.Shells.Count>1024||s.Supports==null||s.Supports.Count>32||s.Storms==null||s.Storms.Count>8||s.Radiation==null||s.Radiation.Count>8||s.ChronoShifts==null||s.ChronoShifts.Count>4||s.Fields==null||s.Fields.Count>4||s.Rocks==null||s.Rocks.Count>map.Width*map.Height||s.Explored?.Length!=ownerCount*map.Width*map.Height||s.Memory==null||s.Memory.Count>128||!Fin(s.Time)||s.Time<0||!Fin(s.DirectorAt)||!Fin(s.Gap)||s.Gap<.5||s.Gap>5||s.Model==null||s.Model.Length>200||(s.RelayOwner!=-1&&!Owner(s.RelayOwner))||(s.RelayCapturing!=-1&&!Owner(s.RelayCapturing))||!Fin(s.RelayProgress)||s.RelayProgress<0||s.RelayProgress>8)throw new InvalidDataException("Invalid save metadata.");
        if(s.Units.Any(u=>u==null)||s.Shells.Any(s=>s==null)||s.Memory.Any(m=>m==null))throw new InvalidDataException("Missing save entries.");
        if(s.Units.Select(u=>u.Id).Distinct().Count()!=s.Units.Count)throw new InvalidDataException("Duplicate unit IDs.");
        foreach(var u in s.Units)
        {
            if(u.MiningRally!=-1&&(u.Kind!=Kind.Refinery||!s.Ores.Any(o=>o!=null&&o.Id==u.MiningRally)))throw new InvalidDataException("Invalid refinery ore assignment.");
            if(u.PrismTarget is < -1 or >1_000_000||!Fin(u.PulseUntil)||u.PulseUntil<0||u.PulseSource is < -1 or >1_000_000||!Point(u.PulseCenter)||u.Id<0||u.Id>1_000_000||!Owner(u.Team)||!Enum.IsDefined(u.Kind)||!Enum.IsDefined(u.RetreatPolicy)||!Enum.IsDefined(u.Faction)||!Fin(u.PassUntil)||!Point(u.PassHeading)||!Fin(u.LastDecisionAt)||!Fin(u.DisabledUntil)||!Fin(u.RetreatUntil)||u.RetreatUntil<0||!Point(u.Position)||!Point(u.Goal)||!Point(u.Rally)||!Point(u.Facing)||!Fin(u.Hp)||!Fin(u.Cooldown)||!Fin(u.Construction)||!Fin(u.Deployed)||!Fin(u.SignalCharge)||u.SignalCharge<0||u.SignalCharge>Simulation.SignalChargeSeconds||!Fin(u.PhotonCharge)||u.PhotonCharge<0||u.PhotonCharge>1||!Fin(u.RepathAt)||!Fin(u.LastRequest)||!Fin(u.HarvestRadius)||u.HarvestRadius<0||u.Cargo is <0 or >200||u.AiLevel is <0 or >1||(!Fin(u.LockUntil)&&!float.IsPositiveInfinity(u.LockUntil))||u.Path==null||u.Path.Count>map.Width*map.Height||u.Path.Any(p=>!Point(p))||u.Queue==null||u.Queue.Count>5||u.Action==null||!new[]{"hold","move","attack","advance","repair","retreat","harvest","capture","scout"}.Contains(u.Action)||u.Reason==null||u.Reason.Length>2000||u.Source==null||u.Source.Length>100)throw new InvalidDataException("Invalid unit state.");
            if(u.Airborne&&(!AirPoint(u.Position)||!AirPoint(u.Goal)||u.Path.Any(p=>!AirPoint(p))))throw new InvalidDataException("Invalid airborne position.");
            if(u.Seaborne)
            {
                var water=map.Water;
                bool Sea(Vector2 p)=>water!=null&&water.Contains(Simulation.Cell(p))&&!s.Rocks.Any(r=>Simulation.Cell(r)==Simulation.Cell(p));
                if(!Sea(u.Position)||!Sea(u.Goal)||u.Path.Any(p=>!Sea(p)))throw new InvalidDataException("Invalid naval position.");
            }
            if(u.Action=="scout"&&(u.Kind!=Kind.Wisp||u.Target<30000||u.Target>30004))throw new InvalidDataException("Invalid scout mission.");
            if(u.ServiceBay < -1 || u.ServiceBay>=0&&(!(u.Airborne||u.Seaborne)||!s.Units.Any(b=>b.Id==u.ServiceBay&&b.Kind==(u.Seaborne?Kind.Shipyard:Kind.DroneBay)&&b.Team==u.Team)))throw new InvalidDataException("Invalid drone service assignment.");
            if(u.Passengers.Any(rider=>rider==null||rider.Id<0||rider.Id>1_000_000||rider.Team!=u.Team||!Fin(rider.Hp)||rider.Hp<=0))
                throw new InvalidDataException("Invalid transport cargo.");
            foreach(var q in u.Queue)if(q==null||!Enum.IsDefined(q.Kind)||Content.Get(q.Kind).Producer!=u.Kind||!Fin(q.Remaining))throw new InvalidDataException("Invalid production queue.");
        }
        for(int team=0;team<ownerCount;team++)if(s.Units.Count(u=>u.Team==team&&u.Kind==Kind.Base)!=1||(participants==null&&!s.Units.Any(u=>u.Team==team&&u.Kind==Kind.Base&&u.Alive)))throw new InvalidDataException("Save has no active command core.");
        if(s.ModelUsage==null||s.ModelUsage.Count>ownerCount||s.ModelUsage.Any(u=>u==null||participants==null||!Owner(u.Owner)||u.Requests<0||u.Requests>100000||u.Tokens<0||u.Failures<0)||
            s.ModelUsage.Select(u=>u.Owner).Distinct().Count()!=s.ModelUsage.Count)throw new InvalidDataException("Invalid model usage state.");
        if(s.ModelStrategies==null||s.ModelStrategies.Count>ownerCount||s.ModelStrategies.Any(p=>p==null||!Owner(p.Owner)||!Owner(p.Enemy)||
            !float.IsFinite(p.Until)||p.Until<0||p.Until>s.Time+45.1f||!new[]{"balanced","armor","siege"}.Contains(p.Production))||
            s.ModelStrategies.Select(p=>p.Owner).Distinct().Count()!=s.ModelStrategies.Count||
            s.ModelStrategies.Any(p=>participants==null||!participants.AreHostile(p.Owner,p.Enemy)||
                !(participants.Players[p.Owner].Model.Roles.HasFlag(ModelRole.Strategy)||participants.Players[p.Owner].RuleBaseline)))
            throw new InvalidDataException("Invalid model strategy state.");
        if(participants!=null)
        {
            foreach(var player in participants.Players)
            {
                if(s.Teams[player.Id]==null||s.Teams[player.Id].Faction!=player.Faction)throw new InvalidDataException("Participant faction does not match economy.");
                if(!s.Units.Single(u=>u.Team==player.Id&&u.Kind==Kind.Base).Alive&&
                    s.Units.Any(u=>u.Team==player.Id&&(u.Alive||u.Queue.Count>0||u.Passengers.Count>0)))
                    throw new InvalidDataException("Eliminated owner retains active assets.");
            }
        }
        if(s.Teams.Any(e=>e==null||!Fin(e.Credits)||e.Credits<0||!Enum.IsDefined(e.Faction)||!Fin(e.SupportReadyAt)||!Fin(e.MissileThreatUntil)||e.MissileThreatUntil<0||e.MissileThreatUntil>s.Time+60.1f||e.DefaultAi is <0 or >1||!Fin(e.StormCharge)||e.StormCharge<0||e.StormCharge>Simulation.StormChargeSeconds+.01f||!Fin(e.StormChargedAt)||e.StormChargedAt<-1||e.StormConduit<-1||e.StormConduit>1_000_000||!Fin(e.NukeCharge)||e.NukeCharge<0||e.NukeCharge>Simulation.NukeChargeSeconds+.01f||!Fin(e.NukeChargedAt)||e.NukeChargedAt<-1||e.NukeSilo<-1||e.NukeSilo>1_000_000||!Fin(e.ChronoCharge)||e.ChronoCharge<0||e.ChronoCharge>Simulation.ChronoChargeSeconds+.01f||!Fin(e.ChronoChargedAt)||e.ChronoChargedAt<-1||e.ChronoChamber<-1||e.ChronoChamber>1_000_000||!Fin(e.FieldCharge)||e.FieldCharge<0||e.FieldCharge>Simulation.FieldChargeSeconds+.01f||!Fin(e.FieldChargedAt)||e.FieldChargedAt<-1||e.FieldEmitter<-1||e.FieldEmitter>1_000_000)||s.Ores.Any(o=>o==null||!Point(o.Position)||o.Amount<0||!Fin(o.FieldRadius)||o.FieldRadius<0||o.FieldRadius>5||!Enum.IsDefined(o.Grade))||s.Ores.Select(o=>o.Id).Distinct().Count()!=s.Ores.Count||s.Rocks.Any(p=>!Point(p))||s.Memory.Any(m=>!Owner(m.Team)||m.Amount<0||!s.Ores.Any(o=>o.Id==m.Id))||s.Shells.Any(s=>s.SourceUnitId is < -1 or >1_000_000||s.SourceFaction.HasValue&&!Enum.IsDefined(s.SourceFaction.Value)||!Owner(s.Team)||!Point(s.From)||!Point(s.To)||!Fin(s.Fired)||!Fin(s.Impact)||s.Impact<s.Fired))throw new InvalidDataException("Invalid world state.");
        if(s.Version<6&&(s.Teams.Any(t=>t.Faction==Faction.Resonance)||s.Units.Any(u=>u.Kind==Kind.SignalSpire)||s.Supports.Any(v=>v!=null&&v.Superweapon)))
            throw new InvalidDataException("Resonance state requires save version 6.");
        if(s.Supports.Any(v=>v==null||!Owner(v.Team)||!Enum.IsDefined(v.Faction)||(v.Superweapon&&v.Faction!=Faction.Resonance)||!Point(v.Target)||!Fin(v.Activates)))throw new InvalidDataException("Invalid support state.");
        if(s.Storms.Any(v=>v==null||!Owner(v.Team)||!Point(v.Target)||!Fin(v.Activates)||!Fin(v.Ends)||v.Ends<v.Activates||v.Pulses<0))
            throw new InvalidDataException("Invalid storm state.");
        if(s.Radiation.Any(v=>v==null||!Point(v.Center)||!Fin(v.Until)||!Fin(v.NextTick)))
            throw new InvalidDataException("Invalid radiation state.");
        if(s.ChronoShifts.Any(v=>v==null||!Owner(v.Team)||!Point(v.Target)||!Fin(v.Activates)))
            throw new InvalidDataException("Invalid chrono state.");
        if(s.Fields.Any(v=>v==null||!Owner(v.Team)||!Point(v.Center)||!Fin(v.From)||!Fin(v.Until)||v.Until<v.From))
            throw new InvalidDataException("Invalid field state.");
        if(s.PathRequests!=null&&(s.PathBudget<0||s.PathBudget>Simulation.MaxRepathsPerTick||s.PathRequests.Count>10000||
            s.PathRequests.Any(p=>p.Id<0||p.X.HasValue!=p.Y.HasValue)))throw new InvalidDataException("Invalid path planning snapshot.");
        return s;
    }
    public static void WriteAtomic(string path,SavedGame save)
    {
        string json=Encode(save);Decode(json);
        // Rotate only a validated primary save; a damaged file must not replace a good backup.
        if(File.Exists(path))
        {
            string? previous=null;
            try{previous=Encode(Read(path));}
            catch(Exception e) when(e is InvalidDataException or System.Text.Json.JsonException){ }
            if(previous!=null)WriteJsonAtomic(path+".bak",previous);
        }
        WriteJsonAtomic(path,json);
    }
    private static void WriteJsonAtomic(string path,string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp=path+".tmp";
        try{using(var f=new FileStream(temp,FileMode.Create,System.IO.FileAccess.Write,FileShare.None)){var bytes=System.Text.Encoding.UTF8.GetBytes(json);f.Write(bytes);f.Flush(true);}File.Move(temp,path,true);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public static SavedGame Read(string path)
    {if(new FileInfo(path).Length>MaximumBytes)throw new InvalidDataException("Save file is too large.");return Decode(File.ReadAllText(path));}
    public static SavedGame ReadWithBackup(string path,out bool recovered)
    {
        recovered=false;
        try{return Read(path);}
        catch(Exception error) when(error is FileNotFoundException or DirectoryNotFoundException or InvalidDataException or System.Text.Json.JsonException)
        {
            try{var backup=Read(path+".bak");recovered=true;return backup;}
            catch(Exception backupError) when(backupError is IOException or UnauthorizedAccessException or System.Text.Json.JsonException){ }
            throw;
        }
    }
}
