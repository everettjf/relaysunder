using Godot;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    internal bool KnownGroundThreatAt(int team,Vector2 point)=>Units.Any(u=>AreHostile(u.Team,team)&&u.Ready&&u.Armed&&
        CanSee(team,u)&&(Content.Get(u.Kind).Targets&CombatLayer.Ground)!=0&&
        u.Position.DistanceTo(point)<=u.Range&&u.Position.DistanceTo(point)>=u.MinRange&&
        (u.Kind==Kind.Atlas||ClearShot(u.Position,point)));
}
public partial class Main
{
    private (Rect2 Bounds,string Text,bool Valid,bool Exposed)? PlacementHint()
    {
        bool SupportContains(Vector2 point)=>supportButton?.Visible==true&&supportButton.GetGlobalRect().HasPoint(point);
        if(placing==null||!running||sim.Finished||BattleSuspended||!LabelArea.HasPoint(mouse)||
            MinimapPanel.HasPoint(mouse)||TopHudContains(mouse)||SupportContains(mouse))return null;
        var reason=sim.CanBuild(0,placing.Value,Simulation.Cell(Unproject(mouse)));
        var definition=Content.Get(placing.Value);
        bool exposed=reason.Length==0&&sim.KnownGroundThreatAt(0,Simulation.Cell(Unproject(mouse)));
        var text=reason.Length==0?$"{definition.Name} / ${definition.Cost} / Click to build":reason;
        if(exposed)text=$"{definition.Name} / ${definition.Cost} / Exposed to enemy fire";
        var size=new Vector2(font.GetStringSize(text,HorizontalAlignment.Left,-1,12).X+24,28);
        var area=LabelArea;
        if(size.X>area.Size.X||size.Y>area.Size.Y)return null;
        foreach(var offset in new[]{new Vector2(18,24),new Vector2(18,-42),new Vector2(-size.X-18,24),new Vector2(-size.X-18,-42)})
        {
            var position=mouse+offset;
            position.X=Mathf.Clamp(position.X,area.Position.X,area.End.X-size.X);
            position.Y=Mathf.Clamp(position.Y,area.Position.Y,area.End.Y-size.Y);
            var bounds=new Rect2(position,size);
            if(bounds.Grow(8).HasPoint(mouse)||MinimapPanel.Intersects(bounds)||TopHudIntersects(bounds)||
                supportButton?.Visible==true&&supportButton.GetGlobalRect().Intersects(bounds))continue;
            return (bounds,text,reason.Length==0,exposed);
        }
        return null;
    }
    private void DrawPlacementHint()
    {
        if(PlacementHint() is not {} hint)return;
        var color=!hint.Valid?red:hint.Exposed?new Color("e7b967"):cyan;
        DrawRect(hint.Bounds,new Color(.035f,.05f,.075f,.96f));
        DrawRect(hint.Bounds,new Color(color,.55f),false,1);
        DrawString(font,hint.Bounds.Position+new Vector2(12,19),hint.Text,HorizontalAlignment.Left,-1,12,color);
    }
}
