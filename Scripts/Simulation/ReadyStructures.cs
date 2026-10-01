// ReadyStructures.cs — 红警式侧栏建造：先在侧栏付费建成，就绪后再放置到地图上（规则 revision 24）。
// 学习顺序：Scripts/Simulation/SimulationEconomy.cs（Build、EconomyTick）→ Scripts/Simulation/RuleCapabilities.cs → 当前文件。
// 使用方式：玩家经 PrepareStructureCommand、PlaceStructureCommand、CancelStructureCommand 进入；每个操作都写入回放并随存档保存。
// 阅读入口：StructureLane、PrepareStructure、PlaceStructure、CancelPreparedStructure、AdvanceStructureLanes。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;

// The original flow builds a structure in the sidebar while the player does something else, then drops the
// finished structure where it is needed - a defense can be ready before the attack it answers. On-site
// construction stays available and is still what the computer and model players use. A lane takes the same
// time and money as building on site; placement adds only a short buildup during which the structure is not
// yet operational. Cancelling before placement refunds the full price, because nothing was ever put down.
public sealed partial class Simulation
{
    public const float PlacementBuildup=.8f;
    public static int StructureLane(Kind kind)=>kind is Kind.Turret or Kind.Sentinel or Kind.PhotonArray or Kind.Aegis or Kind.Wall?1:0;
    public bool ReadyStructuresEnabled=>(Participants!=null||ModernControls)&&Rules.ReadyStructures;

    public string PrepareRequirement(int team,Kind kind)
    {
        if(!ReadyStructuresEnabled)return "Sidebar construction is not part of these rules.";
        string requirement=BuildRequirement(team,kind);if(requirement!="")return requirement;
        int lane=StructureLane(kind);var economy=Teams[team];
        if(economy.LaneKind[lane]>=0)
            return economy.LaneRemaining[lane]<=0?"Place the ready structure first.":"Another structure is already being built.";
        return "";
    }

    public bool PrepareStructure(int team,Kind kind,out string message)
    {
        message=PrepareRequirement(team,kind);if(message!="")return false;
        if(Recording)Replay.Add(new ReplayEntry(TickIndex,team,$"prepare:{(int)kind}",0,0,0,"Prepare structure",false){Owner=team});
        var def=Content.Get(kind);var economy=Teams[team];int lane=StructureLane(kind);
        economy.Credits-=def.Cost;economy.Spent+=def.Cost;
        economy.LaneKind[lane]=(int)kind;economy.LaneRemaining[lane]=def.Seconds;
        message=GameText.F("Building {0}.",def.Name);return true;
    }

    public bool CancelPreparedStructure(int team,int lane,out string message)
    {
        message=GameText.T("Nothing is being built in that lane.");
        if(!ReadyStructuresEnabled||Finished||lane is <0 or >1||Teams[team].LaneKind[lane]<0)return false;
        if(Recording)Replay.Add(new ReplayEntry(TickIndex,team,$"cancel-structure:{lane}",0,0,0,"Cancel structure",false){Owner=team});
        var economy=Teams[team];var def=Content.Get((Kind)economy.LaneKind[lane]);
        economy.Credits+=def.Cost;economy.LaneKind[lane]=-1;economy.LaneRemaining[lane]=0;
        message=GameText.T("Construction cancelled. Full refund.");return true;
    }

    public string PlacementRequirement(int team,Kind kind,Vector2 p)
    {
        if(!ReadyStructuresEnabled)return "Sidebar construction is not part of these rules.";
        int lane=StructureLane(kind);var economy=Teams[team];
        if(economy.LaneKind[lane]!=(int)kind||economy.LaneRemaining[lane]>0)return "That structure is not ready.";
        if(Finished||!Base(team).Alive)return "No command core.";
        return BuildSiteRequirement(team,kind,Cell(p));
    }

    public bool PlaceStructure(int team,Kind kind,Vector2 p,out string message)
    {
        p=Cell(p);message=PlacementRequirement(team,kind,p);if(message!="")return false;
        if(Recording)Replay.Add(new ReplayEntry(TickIndex,team,$"place:{(int)kind}",0,p.X,p.Y,"Place structure",false){Owner=team});
        var def=Content.Get(kind);var economy=Teams[team];int lane=StructureLane(kind);
        economy.LaneKind[lane]=-1;economy.LaneRemaining[lane]=0;
        var b=Spawn(team,kind,p);
        // The buildup restores the health that on-site construction would have added over these last moments.
        b.Construction=PlacementBuildup;b.Hp=b.MaxHp*(1-.7f*PlacementBuildup/def.Seconds);
        foreach(var u in Units.Where(u=>u.Alive&&!u.Building))Destination(u,u.Goal);
        message=GameText.F("{0} placed.",def.Name);return true;
    }

    private void AdvanceStructureLanes(float dt)
    {
        if(!ReadyStructuresEnabled)return;
        for(int team=0;team<Teams.Length;team++)
        {
            var economy=Teams[team];
            for(int lane=0;lane<2;lane++)
            {
                if(economy.LaneKind[lane]<0||economy.LaneRemaining[lane]<=0)continue;
                float step=FastProduction&&team==LocalHumanOwner?economy.LaneRemaining[lane]:dt;
                economy.LaneRemaining[lane]=Math.Max(0,economy.LaneRemaining[lane]-step);
                if(economy.LaneRemaining[lane]<=0&&team==LocalHumanOwner)
                    Notice=GameText.F("{0} ready to place.",Content.Get((Kind)economy.LaneKind[lane]).Name);
            }
        }
    }
}
