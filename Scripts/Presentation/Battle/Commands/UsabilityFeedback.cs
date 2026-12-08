// UsabilityFeedback.cs — 选中/框选预览、快捷键提示和经济防误操作。
// 学习顺序：MainInput.cs → BattleOrderController.cs → 当前文件。
// 使用方式：仅在游戏线程读界面/查询状态；屏幕坐标绘制，实际操作经 IBattleCommands。
using Godot;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private int pendingSalvage=-1;
    private Simulation? salvageWorld;
    private ulong salvageUntil;
    private Button cancelQueueButton=null!;
    private const string SelectionShortcuts="Double-click or E: same type (E twice: whole map) | Ctrl/Cmd + 1-0: save group | Shift + 1-0: add to group | Double-tap group: locate | Ctrl/Cmd + F2-F4: save view | Space: latest attack | Alt + right-click: force move | Z / C: sell / repair mode";

    private static string TaskLabel(string task)=>Loc.T(task switch
    {
        "move"=>"Moving", "advance"=>"Attack moving", "attack"=>"Attacking", "hold"=>"Holding",
        "repair"=>"Repairing", "harvest"=>"Harvesting", "retreat"=>"Retreating", "capture"=>"Capturing", _=>task
    });
    // Screen-space candidates are shared by the live drag, occlusion and mouse-up.
    // A mixed group leaves working harvesters behind; a miner-only box can select them.
    private readonly System.Collections.Generic.List<Unit> boxCandidates=new();
    private readonly System.Collections.Generic.HashSet<int> previewBoxIds=new();
    private void CollectBoxCandidates(Rect2 box)
    {
        boxCandidates.Clear();
        bool hasCombatUnit=false;
        foreach(var unit in sim.Units)
        {
            if(!unit.Alive||unit.Team!=LocalOwner||unit.Building||!box.Intersects(UnitSelectionBounds(unit),true))continue;
            boxCandidates.Add(unit);
            hasCombatUnit|=unit.Kind!=Kind.Harvester;
        }
        if(hasCombatUnit)boxCandidates.RemoveAll(u=>u.Kind==Kind.Harvester);
    }

    private bool PreparingBox=>running&&!IsParticipantSpectator&&dragging&&
        (mouse-dragStart).LengthSquared()>64&&groundTarget==GroundTarget.None&&placing==null;

    private void DrawSelectionPreview()
    {
        if(!running||IsParticipantSpectator)return;
        bool preview=PreparingBox;
        int count=0;
        foreach(var unit in sim.Units.Where(u=>u.Alive&&u.Team==LocalOwner))
        {
            bool inside=preview&&previewBoxIds.Contains(unit.Id);
            if(!selected.Contains(unit.Id)&&!inside)continue;
            if(inside)count++;
            var bounds=UnitSelectionBounds(unit).Grow(3);
            if(!bounds.Intersects(new Rect2(Vector2.Zero,new Vector2(BattleRight,BattleBottom))))continue;
            var color=inside?new Color("f1c778"):cyan;
            // Brackets sit above bodies and buildings, keeping occluded selections legible.
            foreach(var corner in new[]{bounds.Position,new Vector2(bounds.End.X,bounds.Position.Y),bounds.End,new Vector2(bounds.Position.X,bounds.End.Y)})
            {
                var h=new Vector2(corner.X==bounds.Position.X?10:-10,0);
                var v=new Vector2(0,corner.Y==bounds.Position.Y?10:-10);
                DrawLine(corner,corner+h,Colors.Black,4,true);DrawLine(corner,corner+v,Colors.Black,4,true);
                DrawLine(corner,corner+h,color,2,true);DrawLine(corner,corner+v,color,2,true);
            }
        }
        int selectedCount=battle.Queries.SelectedUnits(LocalOwner,selected).Length;
        if(selectedCount==0&&!preview)return;
        var text=preview?Loc.F("Box preview: {0}",count):Loc.F("Units selected: {0}",selectedCount);
        DrawRect(new Rect2(14,12,230,28),new Color(UiPalette.Panel,.92f));
        DrawString(font,new Vector2(25,31),text,HorizontalAlignment.Left,210,14,cyan);
    }
    private void CancelLastProduction()
    {
        if(!running||sim.Finished||BattleSuspended||IsParticipantSpectator)return;
        var producer=QueueProducer;
        if(producer!=null&&battle.Commands.Execute(new BuildingCommand(LocalOwner,producer.Id,BuildingOperation.CancelProduction),out lastEvent))
            lastEvent=Loc.T("Last order cancelled. Full refund.");
    }
    private void ConfirmSalvage()
    {
        if(!running||sim.Finished||BattleSuspended||IsParticipantSpectator)return;
        var building=SelectedBuilding();if(building==null)return;
        ulong now=Time.GetTicksMsec();
        if(pendingSalvage==building.Id&&salvageWorld==sim&&now<salvageUntil)
        {
            pendingSalvage=-1;
            if(battle.Commands.Execute(new BuildingCommand(LocalOwner,building.Id,BuildingOperation.Sell),out lastEvent))Announce("structure_sold");
            return;
        }
        pendingSalvage=building.Id;salvageWorld=sim;salvageUntil=now+4000;
        lastEvent=Loc.T("Click Salvage again within 4 seconds to confirm. Esc cancels.");
    }
    private bool CancelSalvage()
    {
        bool active=pendingSalvage>=0&&salvageWorld==sim&&Time.GetTicksMsec()<salvageUntil;
        pendingSalvage=-1;return active;
    }
    private bool PlacementNarrowsPassage(Vector2I site)=>new[]{Vector2I.Left,Vector2I.Right,Vector2I.Up,Vector2I.Down}
        .Count(d=>sim.Walkable(site+d))<=2||sim.Units.Any(u=>u.Ready&&u.Team==LocalOwner&&
            u.Kind is Kind.Factory or Kind.Barracks or Kind.Shipyard&&u.Position.DistanceTo(site)<4.5f);
}
