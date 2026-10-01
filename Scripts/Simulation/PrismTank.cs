// PrismTank.cs — 执行棱镜坦克开火与关联伤害规则。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：FirePrismTank。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
// 本分文件负责：执行棱镜坦克开火与关联伤害规则；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public bool PrismTechnology=true;
    private void FirePrismTank(Unit source,Unit primary)
    {
        source.PhotonCharge=0;
        QueueDirectDamage(primary,Combat.Damage(source,primary),source.Team,directFire:false,source:source);
        Shots.Add(new(source.Position,primary.Position,false,Time,SourceKind:Kind.PrismTank,SourceFaction:source.Faction));
        if(OfficePrismEnabled){QueueOfficePrismLinks(source,primary.Position,primary.Id,-1);return;}
        foreach(var target in Units.Where(u=>u!=primary&&u.Ready&&u.Kind!=Kind.Wall&&AreHostile(source.Team,u.Team)&&
            Combat.CanTarget(source,u)&&CanSee(source.Team,u)&&u.Position.DistanceSquaredTo(primary.Position)<=6.25f&&
            ClearShot(primary.Position,u.Position)).OrderBy(u=>u.Position.DistanceSquaredTo(primary.Position)).ThenBy(u=>u.Id).Take(2))
        {
            QueueDirectDamage(target,Combat.Damage(source,target)*.5f,source.Team,directFire:false,source:source);
            Shots.Add(new(primary.Position,target.Position,false,Time,SourceKind:Kind.PrismTank,SourceFaction:source.Faction,PhotonLink:true));
        }
    }
    // Game-thread secondary volley: units and hostile occupied offices share one two-link budget.
    // Neutral scenery is never acquired as incidental splash; ties use distance, category then stable ID.
    private void QueueOfficePrismLinks(Unit source,Vector2 origin,int primaryUnit,int primaryOffice)
    {
        var candidates=new List<(Vector2 Point,Unit? Unit,OfficeGarrison? Office,int Category,int Id)>();
        foreach(var target in Units.Where(u=>u.Id!=primaryUnit&&u.Ready&&u.Kind!=Kind.Wall&&AreHostile(source.Team,u.Team)&&
            Combat.CanTarget(source,u)&&CanSee(source.Team,u)&&u.Position.DistanceSquaredTo(origin)<=6.25f&&ClearShot(origin,u.Position)))
            candidates.Add((target.Position,target,null,0,target.Id));
        foreach(var office in offices.Where(o=>o.Plot.Id!=primaryOffice&&o.Alive&&o.Owner>=0&&AreHostile(source.Team,o.Owner)))
        {
            var point=OfficeWindow(office,origin);
            if(point.DistanceSquaredTo(origin)<=6.25f&&IsVisible(source.Team,point)&&OfficeWeaponLine(office,origin,point))
                candidates.Add((point,null,office,1,office.Plot.Id));
        }
        foreach(var target in candidates.OrderBy(t=>t.Point.DistanceSquaredTo(origin)).ThenBy(t=>t.Category).ThenBy(t=>t.Id).Take(2))
        {
            if(target.Unit is {} unit)QueueDirectDamage(unit,Combat.Damage(source,unit)*.5f,source.Team,directFire:false,source:source);
            else if(target.Office is {} office)pendingOfficeDamage.Add((office,source.Variant.Weapon.StructureDamage*.5f,source.Team));
            Shots.Add(new(origin,target.Point,false,Time,SourceKind:Kind.PrismTank,SourceFaction:source.Faction,PhotonLink:true));
        }
    }

}
