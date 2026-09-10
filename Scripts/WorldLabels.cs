using Godot;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private readonly System.Collections.Generic.List<(Vector2 Anchor,string Text,int Size,Color Color,Vector2? Owner)> worldLabels=new();
    private readonly System.Collections.Generic.List<Rect2> buildingLabelObstacles=new();
    private readonly System.Collections.Generic.List<Rect2> placedWorldLabels=new();
    private readonly System.Collections.Generic.List<(Vector2 From,Vector2 To)> labelLeaders=new();
    private static readonly Vector2[] LabelDirections={Vector2.Left,Vector2.Right,Vector2.Down,Vector2.Up,new(-1,-1),new(1,-1),new(-1,1),new(1,1)};
    private Rect2 LabelArea=>new(8,90,BattleRight-18,BattleBottom-96);
    private int hoveredBuildingLabel=-1;
    private bool TopHudContains(Vector2 point)=>coreAlertButton?.Visible==true&&coreAlertButton.GetGlobalRect().HasPoint(point)||fieldManualButton!=null&&fieldManualButton.GetGlobalRect().HasPoint(point)||aiStatusButton!=null&&aiStatusButton.GetGlobalRect().HasPoint(point);
    private bool TopHudIntersects(Rect2 box)=>coreAlertButton?.Visible==true&&coreAlertButton.GetGlobalRect().Intersects(box)||fieldManualButton!=null&&fieldManualButton.GetGlobalRect().Intersects(box)||aiStatusButton!=null&&aiStatusButton.GetGlobalRect().Intersects(box);
    private int HoveredBuildingLabel(Vector2 point)
    {
        if(!LabelArea.HasPoint(point)||MinimapPanel.HasPoint(point)||
            TopHudContains(point))return -1;
        return PickBattleUnit(sim.Units.Where(u=>sim.CanSee(0,u)),point) is { Building:true } unit?unit.Id:-1;
    }
    private bool ShowBuildingLabel(Unit unit)=>unit.Construction>0||selected.Contains(unit.Id)||unit.Id==hoveredBuildingLabel;
    private Rect2 BuildingLabelBounds(Kind kind)=>kind==Kind.Sentinel?new Rect2(-35,-54,70,74):BuildingSprite(kind).Bounds;
    // Geometry scales with the camera; labels keep a readable screen-space font.
    private void WorldLabel(Vector2 anchor,string text,int size,Color color,Vector2? owner=null)
    {
        worldLabels.Add((anchor,text,size,color,owner));
    }
    private static Vector2 LeaderEnd(Vector2 from,Rect2 label)
    {
        return new Vector2(Mathf.Clamp(from.X,label.Position.X,label.End.X),Mathf.Clamp(from.Y,label.Position.Y,label.End.Y));
    }
    private static bool LeadersCross(Vector2 a,Vector2 b,Vector2 c,Vector2 d)
    {
        var r=b-a;var s=d-c;float cross=r.Cross(s);
        if(Mathf.Abs(cross)<.001f)
        {
            if(r.LengthSquared()<1||Mathf.Abs((c-a).Cross(r))/r.Length()>2)return false;
            float start=(c-a).Dot(r)/r.LengthSquared(),end=(d-a).Dot(r)/r.LengthSquared();
            return Mathf.Max(0,Mathf.Min(start,end))<Mathf.Min(1,Mathf.Max(start,end));
        }
        float t=(c-a).Cross(s)/cross,u=(c-a).Cross(r)/cross;
        return t>0&&t<1&&u>0&&u<1;
    }
    private static bool LeaderCrossesBox(Vector2 from,Vector2 to,Rect2 box)
    {
        var topRight=new Vector2(box.End.X,box.Position.Y);var bottomLeft=new Vector2(box.Position.X,box.End.Y);
        return LeadersCross(from,to,box.Position,topRight)||LeadersCross(from,to,topRight,box.End)||
            LeadersCross(from,to,box.End,bottomLeft)||LeadersCross(from,to,bottomLeft,box.Position);
    }
    private void DrawWorldLabels()
    {
        DrawSetTransform(Vector2.Zero);
        placedWorldLabels.Clear();labelLeaders.Clear();
        foreach(var label in worldLabels)
        {
            var (anchor,text,size,color,owner)=label;
            var point=CameraPoint(anchor);
            var extent=font.GetStringSize(text,HorizontalAlignment.Left,-1,size);
            point.X-=extent.X/2;
            var bounds=new Rect2(point-new Vector2(3,size+3),new Vector2(extent.X+6,size+8));
            var initial=bounds;
            var originalPoint=point;
            if(owner.HasValue)
            {
                var from=CameraPoint(owner.Value);
                bool Clear(Rect2 candidate)
                {
                    if(!LabelArea.Encloses(candidate)||MinimapPanel.Intersects(candidate))return false;
                    if(TopHudIntersects(candidate))return false;
                    foreach(var obstacle in buildingLabelObstacles)if(candidate.Intersects(obstacle))return false;
                    foreach(var placed in placedWorldLabels)if(candidate.Intersects(placed))return false;
                    return true;
                }
                float best=float.PositiveInfinity;
                void Consider(Rect2 candidate)
                {
                    if(!Clear(candidate))return;
                    float score=candidate.Position.DistanceSquaredTo(initial.Position)*.2f;
                    if(score>=best)return;
                    if(candidate.Position.DistanceSquaredTo(initial.Position)>1)
                    {
                        var end=LeaderEnd(from,candidate);
                        foreach(var leader in labelLeaders)if(LeadersCross(from,end,leader.From,leader.To))score+=20000;
                        foreach(var obstacle in buildingLabelObstacles)
                            if(from.DistanceSquaredTo(obstacle.Position+obstacle.Size*new Vector2(.5f,.4f))>.01f&&LeaderCrossesBox(from,end,obstacle))score+=20000;
                        foreach(var placed in placedWorldLabels)if(LeaderCrossesBox(from,end,placed))score+=20000;
                        score+=from.DistanceSquaredTo(end);
                    }
                    if(score>=best)return;
                    best=score;bounds=candidate;
                }
                Consider(initial);
                if(best!=0)
                    for(int ring=1;ring<=10;ring++)foreach(var direction in LabelDirections)
                        Consider(new Rect2(initial.Position+direction*ring*(size+8),initial.Size));
                // Never push a failed placement through another sprite or into the HUD.
                // Selected-building details remain available when a very dense view has no slot.
                if(float.IsPositiveInfinity(best))continue;
                point=originalPoint+(bounds.Position-initial.Position);
            }
            else
            {
                for(int attempt=0;attempt<worldLabels.Count;attempt++)
                {
                    bool overlap=false;
                    foreach(var placed in placedWorldLabels)if(bounds.Intersects(placed)){overlap=true;break;}
                    if(!overlap)break;
                    point.Y-=size+8;bounds.Position-=new Vector2(0,size+8);
                }
            }
            placedWorldLabels.Add(bounds);
            if(owner.HasValue&&point.DistanceSquaredTo(originalPoint)>1)
            {
                var from=CameraPoint(owner.Value);var to=LeaderEnd(from,bounds);
                labelLeaders.Add((from,to));
                DrawLine(from,to,new Color(color,.5f),1,true);
                DrawCircle(from,2,color);DrawRect(bounds,new Color("0b141c"));
            }
            DrawStringOutline(font,point,text,HorizontalAlignment.Left,-1,size,3,new Color("0b141c"));
            DrawString(font,point,text,HorizontalAlignment.Left,-1,size,color);
        }
        DrawSetTransform(battleOffset,0,Vector2.One*battleZoom);
    }
}
