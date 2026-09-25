// WorldLabelRenderer.cs — 为世界标签安排位置和引线，避免碰撞与交叉。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：LeaderEnd、LeadersCross、LeaderCrossesBox、Draw。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
namespace SignalFront;

// Screen-space label placement owns its collision and leader-line state.
internal sealed class WorldLabelRenderer
{
    private readonly System.Collections.Generic.List<(Vector2 Anchor,string Text,int Size,Color Color,Vector2? Owner,bool Critical)> worldLabels=new();
    public readonly System.Collections.Generic.List<Rect2> buildingLabelObstacles=new();
    private readonly System.Collections.Generic.List<Rect2> placedWorldLabels=new();
    private readonly System.Collections.Generic.List<(Vector2 From,Vector2 To)> labelLeaders=new();
    private static readonly Vector2[] LabelDirections={Vector2.Left,Vector2.Right,Vector2.Down,Vector2.Up,new(-1,-1),new(1,-1),new(-1,1),new(1,1)};
    public IReadOnlyList<(Vector2 Anchor,string Text,int Size,Color Color,Vector2? Owner,bool Critical)> Items=>worldLabels;
    public void Add(Vector2 anchor,string text,int size,Color color,Vector2? owner,bool critical)
        =>worldLabels.Add((anchor,text,size,color,owner,critical));
    public void Clear(){worldLabels.Clear();buildingLabelObstacles.Clear();}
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
    public void Draw(CanvasItem canvas,BattleCameraTransform camera,Font font,Rect2 labelArea,Rect2 minimapPanel,System.Func<Rect2,bool> intersectsHud)
    {
        canvas.DrawSetTransform(Vector2.Zero);
        placedWorldLabels.Clear();labelLeaders.Clear();
        foreach(var label in worldLabels)
        {
            var (anchor,text,size,color,owner,critical)=label;
            var point=camera.Transform(anchor);
            var extent=font.GetStringSize(text,HorizontalAlignment.Left,-1,size);
            point.X-=extent.X/2;
            var bounds=new Rect2(point-new Vector2(3,size+3),new Vector2(extent.X+6,size+8));
            var initial=bounds;
            var originalPoint=point;
            if(owner.HasValue)
            {
                var from=camera.Transform(owner.Value);
                bool Clear(Rect2 candidate)
                {
                    if(!labelArea.Encloses(candidate)||minimapPanel.Intersects(candidate))return false;
                    if(intersectsHud(candidate))return false;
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
                // A threat must remain visible even if a very dense battlefield has no free
                // label slot. Ordinary detail labels can still yield to nearby sprites.
                if(float.IsPositiveInfinity(best))
                {
                    if(!critical)continue;
                    bounds.Position=new Vector2(Mathf.Clamp(initial.Position.X,labelArea.Position.X,labelArea.End.X-bounds.Size.X),
                        Mathf.Clamp(initial.Position.Y,labelArea.Position.Y,labelArea.End.Y-bounds.Size.Y));
                }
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
                var from=camera.Transform(owner.Value);var to=LeaderEnd(from,bounds);
                labelLeaders.Add((from,to));
                canvas.DrawLine(from,to,new Color(color,.5f),1,true);
                canvas.DrawCircle(from,2,color);if(!critical)canvas.DrawRect(bounds,new Color("0b141c"));
            }
            if(critical)
            {
                canvas.DrawRect(bounds,new Color("09131c",.92f));
                canvas.DrawRect(new Rect2(bounds.Position,new Vector2(3,bounds.Size.Y)),color);
            }
            canvas.DrawStringOutline(font,point,text,HorizontalAlignment.Left,-1,size,3,new Color("0b141c"));
            canvas.DrawString(font,point,text,HorizontalAlignment.Left,-1,size,color);
        }
        canvas.DrawSetTransform(camera.Offset,0,Vector2.One*camera.Zoom);
    }
}
