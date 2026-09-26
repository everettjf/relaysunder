// OfficeUI.cs — 办公楼选取、可驻军标识、情报提示与进驻/撤离命令。
// 学习顺序：Core/OfficePlot.cs → Application/Queries/BattleQueries.cs → LandscapeRenderer.cs。
// 使用方式：Main 游戏线程；屏幕选取使用图集透明掩码，动态读数只经 Queries，写入只经 Commands。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private Button evacuateOfficeButton=null!;
    private int hoveredOfficeId=-1;
    private OfficeView? SelectedOffice()
    {
        if(selection.OfficeId<0)return null;
        if(selected.Count>0||!sim.OfficeGarrisonsEnabled){selection.OfficeId=-1;return null;}
        var office=battle.Queries.Office(ViewOwner,selection.OfficeId);
        if(office==null||office.Health==0){selection.OfficeId=-1;return null;}
        return office;
    }
    /// <summary>输入为屏幕坐标；不允许穿过前方普通建筑选楼，也不以未知实时健康值判断命中。</summary>
    private OfficeView? PickOffice(Vector2 screen)
    {
        if(!sim.OfficeGarrisonsEnabled||!LabelArea.HasPoint(screen)||MinimapPanel.HasPoint(screen)||TopHudContains(screen))return null;
        var point=drawingBattle?camera.Inverse(screen):screen;
        for(int index=landscape.Length-1;index>=0;index--)
        {
            var item=landscape[index];if(item.Kind<LandscapeObjectKind.Apartment)continue;
            var office=LandscapeOffice(item);
            if(office?.Health==0||office==null&&!ViewerExplored(item.Position))continue;
            if(!LandscapeCoversPoint(LandscapeBuildingFrame(item),LandscapeBuildingBounds(item),point))continue;
            return office;
        }
        return null;
    }
    private void SelectOffice(OfficeView office)
    {
        selection.ClearTargets();selection.OfficeId=office.Plot.Id;
        lastEvent=Loc.T("Office selected. Infantry can garrison; tanks can attack.");
    }
    private string OfficeTitle(OfficeView office)
    {
        string owner=office.Owner==null?Loc.T("Office"):
            office.Owner<0?Loc.T("Garrisonable office"):
            office.Owner==LocalOwner?Loc.T("Your garrison"):
            sim.AreAllied(LocalOwner,office.Owner.Value)?Loc.T("Allied garrison"):Loc.T("Enemy garrison");
        string count=office.Occupants is {} n?Loc.F("{0}/{1} occupants",n,office.Plot.Capacity):Loc.F("Capacity {0}",office.Plot.Capacity);
        return owner+" / "+count+(office.Visible?"":" / "+Loc.T(office.Owner==null?"Unscouted":"Last seen"));
    }
    private void UpdateOfficeControls()
    {
        var office=SelectedOffice();
        evacuateOfficeButton.Visible=office!=null;
        evacuateOfficeButton.Disabled=office==null||!office.Visible||office.Owner!=LocalOwner||office.Occupants is not >0||
            !running||sim.Finished||BattleSuspended||IsParticipantSpectator;
        if(office==null)return;
        selectionCaption.Text=Loc.T("OFFICE GARRISON");
        selectionHelp.Text=OfficeTitle(office)+"\n"+(office.Health is {} hp?
            Loc.F("HP {0:F0}/{1:F0}",hp,office.Plot.MaximumHealth):Loc.T("Condition unknown"))+(office.DisabledUntil>sim.Time?" / "+Loc.T("EMP"):"");
        selectionHelp.TooltipText=selectionHelp.Text;
    }
    private void EvacuateSelectedOffice()
    {
        var office=SelectedOffice();
        if(office==null||!office.Visible||office.Owner!=LocalOwner||!running||sim.Finished||BattleSuspended||IsParticipantSpectator)return;
        if(battle.Commands.Execute(new EvacuateOfficeCommand(LocalOwner,office.Plot.Id),out lastEvent))
            lastEvent=Loc.T("Evacuation ordered. Blocked occupants remain inside.");
        else ShowCommandRejection(lastEvent,GetViewport().GetMousePosition());
    }
    private void IssueOfficeOrder(OfficeView office,InputEventMouseButton button,bool force)
    {
        var troops=battle.Queries.SelectedUnits(LocalOwner,selected,mobileOnly:false)
            .Where(u=>!u.Building||u.Kind is Kind.Turret or Kind.PhotonArray).ToArray();
        if(troops.Length==0){lastEvent=Loc.T("Select units first");ShowCommandRejection(lastEvent,button.Position);return;}
        if(button.ShiftPressed){lastEvent=Loc.T("Office orders cannot be queued.");ShowCommandRejection(lastEvent,button.Position);return;}
        bool attack=force||attackMove||office.Owner is >=0&&sim.AreHostile(LocalOwner,office.Owner.Value)||
            troops.All(u=>u.Kind is not (Kind.Infantry or Kind.Rocket));
        int accepted=0;string error=Loc.T("Office unavailable");
        foreach(var troop in troops.OrderBy(u=>u.Id))
        {
            // A mixed formation entering a neutral office leaves its vehicles outside.
            if(!attack&&troop.Kind is not (Kind.Infantry or Kind.Rocket))continue;
            BattleCommand command=attack?new AttackOfficeCommand(LocalOwner,troop.Id,office.Plot.Id):new EnterOfficeCommand(LocalOwner,troop.Id,office.Plot.Id);
            if(battle.Commands.Execute(command,out var failure))accepted++;else error=failure;
        }
        attackMove=false;
        if(accepted==0){lastEvent=error;ShowCommandRejection(lastEvent,button.Position);PlayUnitAcknowledgement("reject");return;}
        lastEvent=Loc.F(attack?"Office attack orders: {0}":"Office entry orders: {0}",accepted);
        commandFeedbackPosition=office.Plot.Entrance;commandFeedbackAttack=attack;commandFeedbackUntil=sim.Time+1;commandRejectionUntil=-1;
        PlayUnitAcknowledgement(attack?"attack":"move");
    }
    private void DrawOfficeMarker(OfficeView office)
    {
        if(office.Health==0)return;
        var point=SurfacePoint(office.Plot.Entrance);var color=office.Owner is >=0?ParticipantColor(office.Owner.Value):new Color("dfbf79");
        DrawLine(point,point-new Vector2(0,20),new Color("182328"),3,true);
        DrawRect(new Rect2(point+new Vector2(0,-20),new Vector2(18,13)),new Color("182328"));
        DrawRect(new Rect2(point+new Vector2(1,-19),new Vector2(16,11)),color,false,1.5f);
        DrawString(font,point+new Vector2(5,-10),office.Plot.Capacity.ToString(),HorizontalAlignment.Left,-1,9,color);
        if(selection.OfficeId!=office.Plot.Id&&hoveredOfficeId!=office.Plot.Id)return;
        DrawArc(point,12,0,Mathf.Tau,24,color,1.5f,true);
        if(office.Health is {} hp)
        {
            DrawRect(new Rect2(point+new Vector2(-20,15),new Vector2(40,4)),new Color("182328"));
            DrawRect(new Rect2(point+new Vector2(-19,16),new Vector2(38*Math.Clamp(hp/office.Plot.MaximumHealth,0,1),2)),color);
        }
        WorldLabel(point+new Vector2(0,34),OfficeTitle(office),11,color,point);
    }
}
