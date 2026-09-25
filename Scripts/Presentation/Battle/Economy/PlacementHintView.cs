using Godot;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private (Rect2 Bounds,string Text,bool Valid,bool Exposed,Vector2I Site)? PlacementHint()
    {
        bool SupportContains(Vector2 point)=>supportButton?.Visible==true&&supportButton.GetGlobalRect().HasPoint(point);
        if(placing==null||!running||sim.Finished||BattleSuspended||!LabelArea.HasPoint(mouse)||
            MinimapPanel.HasPoint(mouse)||TopHudContains(mouse)||SupportContains(mouse))return null;
        var site=Simulation.Cell(SurfaceUnproject(mouse));
        var reason=sim.CanBuild(LocalOwner,placing.Value,site);
        var definition=Content.Get(placing.Value);
        bool exposed=reason.Length==0&&sim.KnownGroundThreatAt(LocalOwner,site);
        var name=Content.DisplayName(placing.Value);
        var text=reason.Length==0?Loc.F("{0} / ${1} / Click to build",name,definition.Cost):Loc.T(reason);
        if(exposed)text=Loc.F("{0} / ${1} / Exposed to enemy fire",name,definition.Cost);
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
            return (bounds,text,reason.Length==0,exposed,site);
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
