// OfficeCombat.cs — 办公楼窗户射击、攻楼射位、炮弹命中与延迟坍塌结算。
// 学习顺序：OfficeSimulation.cs → Combat.cs → 当前文件 → Simulation.Tick。
// 使用方式：游戏线程；revision 2 开启直射，revision 4 增加攻城弹药，revision 5 增加空地攻击，revision 6 增加舰炮，revision 7 增加棱镜蓄能与连锁。直射统一结算，弹药沿既有命中阶段处理，不复用中立单位 ID。
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    public int OfficeRulesRevision {get;}
    private bool OfficeCombatEnabled=>OfficeGarrisonsEnabled&&OfficeRulesRevision>=2;
    private readonly Dictionary<int,int> officeAttacks=new();
    private readonly List<(OfficeGarrison Office,float Damage,int Owner)> pendingOfficeDamage=new();
    private bool OfficeSiegeEnabled=>OfficeGarrisonsEnabled&&OfficeRulesRevision>=4;
    private bool OfficeAirEnabled=>OfficeGarrisonsEnabled&&OfficeRulesRevision>=5;
    private bool OfficeNavalEnabled=>OfficeGarrisonsEnabled&&OfficeRulesRevision>=6;
    private bool OfficePrismEnabled=>OfficeGarrisonsEnabled&&OfficeRulesRevision>=7;
    private bool OfficePowersEnabled=>OfficeGarrisonsEnabled&&OfficeRulesRevision>=8;
    private bool OfficeSignalEnabled=>OfficeGarrisonsEnabled&&OfficeRulesRevision>=9;
    private bool OfficeEmpEnabled=>OfficeGarrisonsEnabled&&OfficeRulesRevision>=10;
    private bool OfficeDefenseEnabled=>OfficeGarrisonsEnabled&&OfficeRulesRevision>=11;
    internal bool CanAttackOffice(Unit unit)=>OfficeCombatEnabled&&(unit.Kind is Kind.Infantry or Kind.Rocket or Kind.Tank||
        OfficeSiegeEnabled&&unit.Kind is Kind.Artillery or Kind.Atlas||
        OfficeAirEnabled&&unit.Kind is Kind.Hornet or Kind.Marauder or Kind.Skyhammer||
        OfficeNavalEnabled&&Content.IsShip(unit.Kind)||
        OfficePrismEnabled&&unit.Kind==Kind.PrismTank||
        OfficeDefenseEnabled&&unit.Kind is Kind.Turret or Kind.PhotonArray);
    private IEnumerable<Vector2I> OfficeFiringPositions(Unit unit,OfficeGarrison office)
    {
        int radius=(int)MathF.Ceiling(unit.Range)+1;
        var origin=Cell(office.Plot.Position);
        for(int y=origin.Y-radius;y<=origin.Y+office.Plot.Footprint.Y+radius;y++)
        for(int x=origin.X-radius;x<=origin.X+office.Plot.Footprint.X+radius;x++)
        {
            var position=new Vector2(x,y);var window=OfficeWindow(office,position);
            float distance=position.DistanceTo(window);
            if(distance>=unit.MinRange+.2f&&distance<=unit.Range-.2f&&
                (unit.Airborne||unit.Kind==Kind.Atlas||OfficeWeaponLine(office,position,window)))yield return new(x,y);
        }
    }
    internal bool AttackOffice(Unit unit,int officeId,out string message,bool autonomous=false)
    {
        message=GameText.T("Office unavailable");
        var office=offices.FirstOrDefault(o=>o.Plot.Id==officeId);
        if(!OfficeCombatEnabled||Finished||!unit.Ready||!CanAttackOffice(unit)||office==null||!Base(unit.Team).Alive)return false;
        if(OfficeMemoryEnabled)
        {
            var known=ObserveOffice(unit.Team,officeId);
            if(known==null||known.Health==0||known.Owner is >=0&&AreAllied(unit.Team,known.Owner.Value))return false;
        }
        else if(!office.Alive||office.Owner>=0&&AreAllied(unit.Team,office.Owner)||!IsExplored(unit.Team,office.Plot.Entrance))return false;
        var positions=(OfficeNavalEnabled&&unit.Seaborne||OfficeAirEnabled&&unit.Airborne||OfficeSiegeEnabled&&unit.Kind is Kind.Artillery or Kind.Atlas)?OfficeFiringPositions(unit,office):
            WorldAtlas.BuildingPerimeter(Cell(office.Plot.Position),office.Plot.Footprint);
        var goals=positions
            .OrderBy(p=>((Vector2)p).DistanceSquaredTo(unit.Position)).ThenBy(p=>p.Y).ThenBy(p=>p.X);
        if(unit.Building&&!OfficeInWeaponRange(unit,office))return false;
        Vector2? goal=unit.Building?unit.Position:null;
        foreach(var p in unit.Building?Array.Empty<Vector2I>():goals.AsEnumerable())
            if(CanMoveTo(unit,p)&&(unit.Airborne||unit.Position.DistanceSquaredTo(p)<.36f||FindPath(unit.Position,p,unit.Seaborne).Count>0)){goal=p;break;}
        if(goal==null){message=GameText.T("Office entrance unreachable");return false;}
        Order(unit,unit.Building?"hold":"move",-1,goal.Value,"Attack office",!autonomous,record:false);
        if(autonomous){unit.Source="Rules";unit.Reason=OfficeAssaultReason;}
        officeAttacks[unit.Id]=officeId;
        if(Recording&&!autonomous)Replay.Add(new(TickIndex,unit.Id,"office-attack",officeId,0,0,"Attack office",false){Owner=unit.Team});
        message="";return true;
    }
    internal static Vector2 OfficeWindow(OfficeGarrison office,Vector2 toward)
    {
        var half=(Vector2)office.Plot.Footprint*.5f;
        var center=office.Plot.Position+half-Vector2.One*.5f;
        var direction=toward-center;if(direction.LengthSquared()<.0001f)direction=Vector2.Right;
        float edge=MathF.Min(half.X/MathF.Max(.0001f,MathF.Abs(direction.X)),half.Y/MathF.Max(.0001f,MathF.Abs(direction.Y)));
        return center+direction*edge+direction.Normalized()*.02f;
    }
    private bool OfficeWeaponLine(OfficeGarrison office,Vector2 from,Vector2 to)
    {
        var origin=Cell(office.Plot.Position);
        int steps=Math.Max(1,(int)(from.DistanceTo(to)*5));
        for(int i=1;i<steps;i++)
        {
            var cell=Cell(from.Lerp(to,(float)i/steps));
            if(cell.X>=origin.X&&cell.Y>=origin.Y&&cell.X<origin.X+office.Plot.Footprint.X&&cell.Y<origin.Y+office.Plot.Footprint.Y)continue;
            if(Rocks.Contains(cell))return false;
        }
        return true;
    }
    private void TickGarrisonWeapons(float dt)
    {
        if(!OfficeCombatEnabled)return;
        foreach(var office in offices.Where(o=>o.Alive&&o.Owner>=0).OrderBy(o=>o.Plot.Id))
        foreach(var (soldier,slot) in office.Occupants.OrderBy(u=>u.Id).Select((unit,index)=>(unit,index)))
        {
            soldier.Cooldown-=dt*(OfficeSignalEnabled?WeaponRecoveryRate(soldier,office.Plot.Position+((Vector2)office.Plot.Footprint-Vector2.One)*.5f,false):WeaponRecoveryRate(soldier));
            if(!soldier.Ready||soldier.DisabledUntil>Time||soldier.Cooldown>0||OfficeEmpEnabled&&office.DisabledUntil>Time)continue;
            // Nearest to its firing window, then lowest id: one pass instead of a projected, sorted copy per soldier.
            (Unit? Unit,Vector2 Window) target=(null,default);float targetDistance=0;
            foreach(var u in Units)
            {
                if(!(u.Alive&&u.Kind!=Kind.Wall&&AreHostile(soldier.Team,u.Team)&&Combat.CanTarget(soldier,u)&&CanSee(soldier.Team,u)))continue;
                var window=OfficeWindow(office,u.Position);
                if(!(window.DistanceTo(u.Position)<=soldier.Range+1&&window.DistanceTo(u.Position)>=soldier.MinRange&&(u.Airborne||OfficeWeaponLine(office,window,u.Position))))continue;
                float distance=window.DistanceSquaredTo(u.Position);
                if(target.Unit==null||distance<targetDistance||distance==targetDistance&&u.Id<target.Unit.Id){target=(u,window);targetDistance=distance;}
            }
            if(target.Unit==null)continue;
            soldier.Facing=(target.Unit.Position-target.Window).Normalized();soldier.LastVisualShotAt=Time;
            QueueDirectDamage(target.Unit,DirectFireDamage(soldier,target.Unit)*1.25f,soldier.Team,source:soldier);
            Shots.Add(new(target.Window,target.Unit.Position,false,Time,ToAir:target.Unit.Airborne,SourceKind:soldier.Kind,SourceFaction:soldier.Faction,SourceOfficeId:office.Plot.Id,SourceOfficeSlot:slot));
            soldier.Cooldown=Combat.Reload(soldier);
        }
    }
    private bool OfficeInWeaponRange(Unit unit,OfficeGarrison office)
    {
        var window=OfficeWindow(office,unit.Position);float distance=unit.Position.DistanceTo(window);
        return distance<=unit.Range&&distance>=unit.MinRange&&IsVisible(unit.Team,window)&&
            (OfficeAirEnabled&&unit.Airborne||OfficeSiegeEnabled&&unit.Kind==Kind.Atlas||OfficeWeaponLine(office,unit.Position,window));
    }
    private void FireAtOffice(Unit unit,OfficeGarrison office)
    {
        if(unit.Cooldown>0||unit.DisabledUntil>Time||OfficeAirEnabled&&
            (servicedUnits.Contains(unit.Id)||unit.Kind==Kind.Skyhammer&&unit.PassUntil>Time))return;
        if(OfficeSiegeEnabled&&unit.Kind is Kind.Artillery or Kind.Atlas&&unit.Deployed<(unit.Kind==Kind.Atlas?2:1.25f))return;
        if(OfficePrismEnabled&&unit.Kind==Kind.PrismTank&&unit.PhotonCharge<.85f)return;
        if(OfficeDefenseEnabled&&unit.Kind==Kind.PhotonArray&&(unit.PhotonCharge<1||Supply(unit.Team)<Demand(unit.Team)))return;
        var window=OfficeWindow(office,unit.Position);unit.Facing=(window-unit.Position).Normalized();unit.LastVisualShotAt=Time;
        if(OfficeDefenseEnabled&&unit.Kind==Kind.PhotonArray)
        {
            FirePhotonVolley(unit,window,null,office);return;
        }
        if(OfficeSiegeEnabled&&(unit.Kind==Kind.Atlas||unit.Kind==Kind.Artillery&&!(Rules.PrecisionSiege&&unit.Faction==Faction.Veil)))
            Shells.Add(new(unit.Team,unit.Position,window,Time,Time+(unit.Kind==Kind.Atlas?3:1.2f),unit.Kind==Kind.Atlas,
                SourceFaction:Rules.FactionShells?unit.Faction:null,
                SourceUnitId:Rules.ArtilleryPulse&&unit.Kind==Kind.Artillery&&unit.Faction==Faction.Resonance?unit.Id:-1));
        else
        {
            pendingOfficeDamage.Add((office,unit.Variant.Weapon.StructureDamage,unit.Team));
            Shots.Add(new(unit.Position,window,false,Time,FromAir:unit.Airborne,SourceKind:unit.Kind,SourceFaction:unit.Faction));
        }
        if(OfficePrismEnabled&&unit.Kind==Kind.PrismTank)
        {
            unit.PhotonCharge=0;
            QueueOfficePrismLinks(unit,window,-1,office.Plot.Id);
        }
        if(OfficeAirEnabled&&unit.Airborne)
        {
            QueueFragmentation(unit,window,-1);
            if(unit.Kind==Kind.Skyhammer)
            {
                var heading=window-unit.Position;
                unit.PassHeading=heading.LengthSquared()>.01f?heading.Normalized():unit.Facing;
                unit.PassUntil=Time+1.6f;
                // A bombing pass needs a movement action even when acquired from hold.
                // Keep the original goal so the explicit office mission can return for another run.
                if(unit.CurrentAction==UnitAction.Hold){unit.Goal=unit.Position;unit.CurrentAction=UnitAction.Move;}
            }
        }
        unit.Cooldown=Combat.Reload(unit)/(OfficeDefenseEnabled&&unit.Building?Efficiency(unit.Team):1);
    }
    // First office on the plot, as offices.FirstOrDefault(o=>o.Plot.Id==id) found it. That lambda captured the
    // out variable of TickOfficeAttack, so every unit allocated the capture on every tick even with no order.
    private OfficeGarrison? OfficeByPlot(int id)
    {
        foreach(var office in offices)if(office.Plot.Id==id)return office;
        return null;
    }
    private bool TickOfficeAttack(Unit unit,float dt)
    {
        if(!OfficeCombatEnabled||!officeAttacks.TryGetValue(unit.Id,out int id))return false;
        if(OfficeAirEnabled&&unit.Kind==Kind.Skyhammer&&unit.PassUntil>Time)
        {TickUnitMovement(unit,null,dt);return true;}
        var office=OfficeByPlot(id);
        if(office!=null&&OfficeMemoryEnabled&&!OfficeRevealed(office,unit.Team))
        {ResetOfficePrism(unit);TickUnitMovement(unit,null,dt);return true;}
        if(office==null||!office.Alive||office.Owner>=0&&AreAllied(unit.Team,office.Owner))
        {ResetOfficePrism(unit);officeAttacks.Remove(unit.Id);return false;}
        if(OfficeInWeaponRange(unit,office))
        {
            if(OfficeAirEnabled&&unit.Airborne)
            {
                // Finish expired pass steering before settling, without replacing the mission goal.
                if(unit.Kind==Kind.Skyhammer&&unit.PassUntil>0)TickUnitMovement(unit,null,dt);
                unit.Path.Clear();
                FireAtOffice(unit,office);
                if(unit.Kind==Kind.Skyhammer&&unit.PassUntil>Time)TickUnitMovement(unit,null,dt);
                else TryOfficeOrbit(unit,office,dt);
                return true;
            }
            unit.Path.Clear();unit.Goal=unit.Position;unit.CurrentAction=UnitAction.Hold;
            if(OfficeSiegeEnabled&&unit.Kind is Kind.Artillery or Kind.Atlas)unit.Deployed+=dt;
            ChargeOfficePrism(unit,office,dt);
            FireAtOffice(unit,office);return true;
        }
        ResetOfficePrism(unit);TickUnitMovement(unit,null,dt);return true;
    }
    private bool AutoAttackOffice(Unit unit,float dt)
    {
        if(!OfficeCombatEnabled||!CanAttackOffice(unit)||unit.CurrentAction is UnitAction.Move or UnitAction.Retreat)return false;
        var office=offices.Where(o=>o.Alive&&o.Owner>=0&&AreHostile(unit.Team,o.Owner)&&OfficeInWeaponRange(unit,o))
            .OrderBy(o=>OfficeWindow(o,unit.Position).DistanceSquaredTo(unit.Position)).ThenBy(o=>o.Plot.Id).FirstOrDefault();
        if(office==null){ResetOfficePrism(unit);return false;}
        ChargeOfficePrism(unit,office,dt);
        FireAtOffice(unit,office);
        if(OfficeAirEnabled&&unit.Airborne)
        {
            if(unit.Kind==Kind.Skyhammer&&unit.PassUntil>Time)return false;
            if(unit.CurrentAction is UnitAction.Attack or UnitAction.Advance)TryOfficeOrbit(unit,office,dt);
        }
        return true;
    }
    private void ResetOfficePrism(Unit unit)
    {
        if((OfficePrismEnabled&&unit.Kind==Kind.PrismTank||OfficeDefenseEnabled&&unit.Kind==Kind.PhotonArray)&&unit.PrismTarget < -1)
        {unit.PhotonCharge=0;unit.PrismTarget=-1;}
    }
    // Negative IDs below -1 distinguish scenery targets from ordinary unit IDs.
    // The existing charge/target snapshot fields persist the 0.85-second tank or one-second tower wind-up.
    private void ChargeOfficePrism(Unit unit,OfficeGarrison office,float dt)
    {
        if(!(OfficePrismEnabled&&unit.Kind==Kind.PrismTank||OfficeDefenseEnabled&&unit.Kind==Kind.PhotonArray))return;
        int target=-office.Plot.Id-1;
        bool powered=unit.Kind!=Kind.PhotonArray||Supply(unit.Team)>=Demand(unit.Team);
        if(unit.PrismTarget!=target||unit.Cooldown>0||unit.DisabledUntil>Time||!powered)unit.PhotonCharge=0;
        unit.PrismTarget=target;
        if(unit.Cooldown<=0&&unit.DisabledUntil<=Time&&powered)unit.PhotonCharge=MathF.Min(unit.Kind==Kind.PhotonArray?1:.85f,unit.PhotonCharge+dt);
    }
    private void TryOfficeOrbit(Unit unit,OfficeGarrison office,float dt)
    {
        if(servicedUnits.Contains(unit.Id)||unit.DisabledUntil>Time)return;
        // Office intent has its own target ID, so eligibility cannot use Unit.Target.
        TryOrbitAround(unit,OfficeWindow(office,unit.Position),dt);
    }
    // Office geometry is immutable; area effects measure to the footprint, while the
    // protection field covers an occupied building by its centre and actual owner.
    private static float OfficeDistance(OfficeGarrison office,Vector2 point)
    {
        var min=office.Plot.Position-Vector2.One*.5f;var max=min+(Vector2)office.Plot.Footprint;
        return point.DistanceTo(new Vector2(Math.Clamp(point.X,min.X,max.X),Math.Clamp(point.Y,min.Y,max.Y)));
    }
    // Public target legality depends on current vision and authored footprint, never hidden ownership.
    private bool VisiblePowerGround(int owner,Vector2 point)=>IsVisible(owner,point)&&Terrain(Cell(point))||
        OfficePowersEnabled&&offices.Any(o=>OfficeDistance(o,point)==0&&OfficeRevealed(o,owner));
    private bool OfficeFielded(OfficeGarrison office)
    {
        var center=office.Plot.Position+((Vector2)office.Plot.Footprint-Vector2.One)*.5f;
        return office.Owner>=0&&Fields.Any(f=>f.Team==office.Owner&&Time>=f.From&&Time<f.Until&&center.DistanceTo(f.Center)<=FieldRadius);
    }
    private void DamageOfficesByPower(Vector2 center,float radius,int owner,bool warhead)
    {
        if(!OfficePowersEnabled)return;
        foreach(var office in offices.Where(o=>o.Alive&&(warhead||o.Owner<0||AreHostile(owner,o.Owner))))
        {
            float distance=OfficeDistance(office,center);if(distance>radius)continue;
            float damage=warhead?NukeEdgeDamage+(NukeCenterDamage-NukeEdgeDamage)*(1-distance/radius):StormBuildingDamage;
            pendingOfficeDamage.Add((office,damage,owner));
        }
        // Powers run before the unit volley clears its queues, so settle this event here.
        ResolveOfficeDamage();
    }
    private void ResolveOfficeDamage()
    {
        foreach(var hit in pendingOfficeDamage)
        {
            if(!hit.Office.Alive||OfficePowersEnabled&&OfficeFielded(hit.Office))continue;
            var losses=hit.Office.ResolveDamage(hit.Damage);
            if(hit.Office.Alive)continue;
            // The building's collision belongs to the map's rock set. Its removal invalidates
            // terrain-count caches and the hierarchical route graph; no invisible wall remains.
            var origin=Cell(hit.Office.Plot.Position);
            for(int y=0;y<hit.Office.Plot.Footprint.Y;y++)for(int x=0;x<hit.Office.Plot.Footprint.X;x++)Rocks.Remove(origin+new Vector2I(x,y));
            // Revision 3 retains remote intents until the marching unit observes the ruin.
            // Removing them globally would expose a hidden collapse through command state.
            bool CanKnow(int id)=>!OfficeMemoryEnabled||Get(id) is not {} unit||OfficeRevealed(hit.Office,unit.Team);
            foreach(var id in officeEntries.Where(e=>e.Value==hit.Office.Plot.Id&&CanKnow(e.Key)).Select(e=>e.Key).ToArray())officeEntries.Remove(id);
            foreach(var id in officeAttacks.Where(e=>e.Value==hit.Office.Plot.Id&&CanKnow(e.Key)).Select(e=>e.Key).ToArray())officeAttacks.Remove(id);
            foreach(var loss in losses)MutableUnits.Add(loss); // Dead roster entries preserve ordinary casualty accounting.
            RefreshVision();
        }
        pendingOfficeDamage.Clear();
    }
    // Shells resolve in the existing world-system phase, before direct-fire queues
    // are cleared. Queue their office damage there and flush once after all impacts.
    private void QueueOfficeShellDamage(Shell shell)
    {
        if(!OfficeSiegeEnabled)return;
        float damage=FactionRoster.Get(shell.SourceFaction??Faction.Legacy,shell.CruiseMissile?Kind.Atlas:Kind.Artillery,Rules.BalanceEra).Weapon.StructureDamage;
        foreach(var office in offices.Where(o=>o.Alive&&(o.Owner<0||AreHostile(shell.Team,o.Owner))))
        {
            var min=office.Plot.Position-Vector2.One*.5f;var max=min+(Vector2)office.Plot.Footprint;
            var nearest=new Vector2(Math.Clamp(shell.To.X,min.X,max.X),Math.Clamp(shell.To.Y,min.Y,max.Y));
            if(nearest.DistanceSquaredTo(shell.To)<=.85f*.85f)pendingOfficeDamage.Add((office,damage,shell.Team));
        }
    }
}
