// OrderPathDrawing.cs — 绘制选中单位的排队命令与圆滑路径。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawRoundedRoute、DrawSelectedOrderPaths、DrawOrderStep。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：绘制选中单位的排队命令与圆滑路径；与同名 partial 类型共享状态。
public partial class Main
{
    // A plan is drawn through the centres of the tiles the unit will actually walk, so the corners between two
    // legs are right angles and a route reads as a rectangle even though the legs themselves are already straight.
    // Each interior corner is replaced by a short quadratic fillet: the unit still walks through the corner, the
    // line only cuts across the last fraction of a tile, and the plan stops looking like a grid. Purely a drawing
    // change - the route, the simulation and the balance are untouched.
    private void DrawRoundedRoute(System.Collections.Generic.List<Vector2> points,Color color,float width)
    {
        if(points.Count<2)return;
        if(points.Count==2){DrawLine(points[0],points[1],color,width,true);return;}
        var previous=points[0];
        for(int i=1;i<points.Count-1;i++)
        {
            var corner=points[i];var next=points[i+1];
            float shortest=Mathf.Min(previous.DistanceTo(corner),corner.DistanceTo(next));
            float trim=Mathf.Min(14f,shortest*.45f);
            if(trim<1f){DrawLine(previous,corner,color,width,true);previous=corner;continue;}
            var from=corner+(previous-corner).Normalized()*trim;
            var to=corner+(next-corner).Normalized()*trim;
            DrawLine(previous,from,color,width,true);
            var cursor=from;
            const int steps=6;
            for(int step=1;step<=steps;step++)
            {
                float t=step/(float)steps;
                var point=from.Lerp(corner,t).Lerp(corner.Lerp(to,t),t);
                DrawLine(cursor,point,color,width,true);
                cursor=point;
            }
            previous=to;
        }
        DrawLine(previous,points[^1],color,width,true);
    }
    private void DrawSelectedOrderPaths()
    {
        foreach(var guard in sim.Units.Where(u=>u.Ready&&u.Team==LocalOwner&&u.Guarding&&selected.Contains(u.Id)))
        {
            var ring=Enumerable.Range(0,49).Select(i=>Project(guard.GuardOrigin+Vector2.FromAngle(i*Mathf.Tau/48)*Simulation.CounterattackRadius)).ToArray();
            DrawPolyline(ring,new Color(cyan,.45f),1.5f,true);
        }
        // A friendly plan is known even where terrain is unexplored. Draw it above
        // fog; the fixed HUD, minimap and child UI panels still draw over this pass.
        foreach(var unit in sim.Units.Where(u=>u.Ready&&u.Team==LocalOwner&&selected.Contains(u.Id)&&u.Path.Count>0))
        {
            var route=new System.Collections.Generic.List<Vector2>{UnitScreen(unit)};
            foreach(var waypoint in unit.Path)route.Add(Project(waypoint));
            var orderColor=unit.Action is "attack" or "advance"?red:cyan;
            DrawRoundedRoute(route,new Color(orderColor,.65f),2);
            var last=route[^1];
            DrawArc(last,7,0,Mathf.Tau,20,orderColor,2,true);
            DrawCircle(last,2,orderColor);
            // Shift-queued goals continue the plan as a fainter chain, so the whole route is visible. The chain is
            // rounded with the route it continues, so the plan does not turn from a curve back into a corner.
            var chain=new System.Collections.Generic.List<Vector2>{last};
            foreach(var order in unit.Orders)chain.Add(Project(order.Goal));
            DrawRoundedRoute(chain,new Color(cyan,.3f),2);
            for(int i=1;i<chain.Count;i++)DrawArc(chain[i],4,0,Mathf.Tau,12,new Color(cyan,.5f),1,true);
        }
        // A unit that is standing still can still hold a queued plan.
        foreach(var unit in sim.Units.Where(u=>u.Ready&&u.Team==LocalOwner&&selected.Contains(u.Id)&&u.Path.Count==0&&u.Orders.Count>0))
        {
            var chain=new System.Collections.Generic.List<Vector2>{UnitScreen(unit)};
            foreach(var order in unit.Orders)chain.Add(Project(order.Goal));
            DrawRoundedRoute(chain,new Color(cyan,.22f),1);
            for(int i=1;i<chain.Count;i++)DrawArc(chain[i],4,0,Mathf.Tau,12,new Color(cyan,.5f),1,true);
        }
        // A formation can contain dozens of slightly different destinations. Number only a single
        // selected unit's plan so Shift waypoints are legible without carpeting the battlefield.
        if(selected.Count!=1)return;
        var planned=sim.Units.FirstOrDefault(u=>u.Ready&&u.Team==LocalOwner&&selected.Contains(u.Id)&&u.Orders.Count>0);
        if(planned==null)return;
        int step=1;
        if(planned.Path.Count>0)DrawOrderStep(planned.Goal,step++,planned.Action);
        foreach(var order in planned.Orders)DrawOrderStep(order.Goal,step++,order.Action);
    }
    private void DrawOrderStep(Vector2 goal,int step,string action)
    {
        var point=Project(goal);
        if(point.X<13||point.Y<13||point.X>BattleRight-13||point.Y>BattleBottom-13)return;
        var outline=action is "attack" or "advance"?red:cyan;
        DrawCircle(point,10,new Color(.055f,.085f,.12f,.94f));
        DrawArc(point,9,0,Mathf.Tau,20,outline,1.5f,true);
        DrawString(font,point+new Vector2(-9,4),step.ToString(),HorizontalAlignment.Center,18,12,Colors.White);
    }
}
