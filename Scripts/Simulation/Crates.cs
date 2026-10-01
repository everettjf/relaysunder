// Crates.cs — 规则 revision 27：战场上定时出现的奖励箱，地面单位走上去即可拾取（资金、治疗、晋升、地图揭示）。
// 学习顺序：Scripts/Simulation/TechSites.cs → Scripts/Simulation/Veterancy.cs → 当前文件。
// 使用方式：TickCrates 在世界阶段运行，按固定刻度用确定性散列选择位置与种类，再结算拾取；奖励箱随存档、世界散列与回放保存。拾取记录 CratePickups 只供表现层显示，不进入存档。
// 阅读入口：TickCrates、SpawnCrate、CollectCrate。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

/// <summary>奖励箱内容；数值随存档保存，只能追加。</summary>
public enum CrateKind { Money, Heal, Veteran, Reveal }
/// <summary>地图上等待拾取的奖励箱。</summary>
public sealed class Crate(int id,CrateKind kind,Vector2 position)
{
    public int Id=id;
    public CrateKind Kind=kind;
    public Vector2 Position=position;
}
/// <summary>一次拾取，供表现层播放飘字与音效；At 为模拟时间。</summary>
public readonly record struct CratePickup(CrateKind Kind,Vector2 Position,int Team,float At);

// Crates are the classic skirmish bonus: one drops somewhere open every forty seconds while fewer than the cap
// lie on the map, and the first ground unit to roll over one takes it for its owner. The simulation has no random
// number generator, so the cell and the contents come from a hash of the spawn count and the map - the same match
// always drops the same crates, which keeps replays and saves exact.
public sealed partial class Simulation
{
    public const int CrateIdBase=22000,CrateMoney=500,FirstCrateTick=45*30,CrateIntervalTicks=40*30;
    public const float CratePickupReach=.8f,CrateHealRadius=6;
    public readonly List<Crate> Crates=new();
    public readonly List<CratePickup> CratePickups=new();
    public int CratesSpawned;
    public int NextCrateTick=FirstCrateTick;
    private int MaxCrates=>Math.Clamp(Teams.Length+1,3,6);

    private void TickCrates()
    {
        if(!Rules.BonusCrates)return;
        CratePickups.RemoveAll(p=>Time-p.At>3);
        if(TickIndex>=NextCrateTick)
        {
            NextCrateTick=TickIndex+CrateIntervalTicks;
            if(Crates.Count<MaxCrates)SpawnCrate();
        }
        foreach(var crate in Crates.ToArray())
        {
            Unit? taker=null;float best=float.MaxValue;
            foreach(var unit in Units)
            {
                if(!unit.Alive||unit.Building||unit.Airborne||unit.Team<0||unit.Team>=Teams.Length)continue;
                float d=unit.Position.DistanceSquaredTo(crate.Position);
                if(d<=CratePickupReach*CratePickupReach&&(d<best||d==best&&taker!=null&&unit.Id<taker.Id)){best=d;taker=unit;}
            }
            if(taker!=null)CollectCrate(crate,taker);
        }
    }

    private static ulong CrateHash(ulong value)
    {
        value+=0x9E3779B97F4A7C15UL;
        value=(value^(value>>30))*0xBF58476D1CE4E5B9UL;
        value=(value^(value>>27))*0x94D049BB133111EBUL;
        return value^(value>>31);
    }

    // Up to 48 hashed cells are tried; a crate needs open ground with open neighbours, clear of ore fields,
    // structures, tech sites, other crates and the area around each command core.
    private void SpawnCrate()
    {
        int index=CratesSpawned++;
        var cores=Units.Where(u=>u.Kind==Kind.Base&&u.Alive).Select(u=>u.Position).ToArray();
        for(int attempt=0;attempt<48;attempt++)
        {
            ulong h=CrateHash(((ulong)index<<16)^(ulong)attempt^((ulong)Width<<40)^((ulong)Height<<52));
            var p=new Vector2(2+(int)(h%(ulong)Math.Max(1,Width-4)),2+(int)((h>>24)%(ulong)Math.Max(1,Height-4)));
            var cell=Cell(p);
            if(!Walkable(cell)||new[]{Vector2.Left,Vector2.Right,Vector2.Up,Vector2.Down}.Any(d=>!Walkable(Cell(p+d))))continue;
            if(cores.Any(c=>c.DistanceTo(p)<8)||Ores.Any(o=>p.DistanceTo(o.Position)<o.FieldRadius+1)||
               Units.Any(u=>u.Alive&&u.Building&&u.Position.DistanceTo(p)<3)||TechSites.Any(t=>t.Position.DistanceTo(p)<2.5f)||
               Crates.Any(c=>c.Position.DistanceTo(p)<4)||p.DistanceTo(RelayPosition)<2.5f)continue;
            int roll=(int)((h>>48)%100);
            var kind=roll<40?CrateKind.Money:roll<60?CrateKind.Heal:roll<80?CrateKind.Veteran:CrateKind.Reveal;
            Crates.Add(new(CrateIdBase+index%1000,kind,p));
            return;
        }
    }

    private void CollectCrate(Crate crate,Unit taker)
    {
        Crates.Remove(crate);
        int team=taker.Team;var kind=crate.Kind;
        // A promotion needs a unit that can rank; anything else (a harvester, an elite) takes the money instead.
        if(kind==CrateKind.Veteran&&(!Rules.Veterancy||!taker.Armed||Rank(taker)>=2))kind=CrateKind.Money;
        switch(kind)
        {
            case CrateKind.Money:
                Teams[team].Credits+=CrateMoney;Teams[team].Earned+=CrateMoney;break;
            case CrateKind.Heal:
                foreach(var unit in Units)
                    if(unit.Alive&&unit.Team==team&&!unit.Building&&unit.Position.DistanceTo(crate.Position)<=CrateHealRadius)unit.Hp=unit.MaxHp;
                break;
            case CrateKind.Veteran:
            {
                float cost=Math.Max(1,Content.Get(taker.Kind).Cost);
                taker.Experience=Math.Max(taker.Experience,cost*(Rank(taker)==0?VeteranRatio:EliteRatio));
                break;
            }
            case CrateKind.Reveal:
                for(int x=0;x<Width;x++)for(int y=0;y<Height;y++)Explored[team,x,y]=true;
                break;
        }
        CratePickups.Add(new(kind,crate.Position,team,Time));
        if(team==LocalHumanOwner)Notice=GameText.T(kind switch
        {
            CrateKind.Money=>"Crate: +$500.",CrateKind.Heal=>"Crate: units nearby repaired.",
            CrateKind.Veteran=>"Crate: unit promoted.",_=>"Crate: map revealed."
        });
    }
}
