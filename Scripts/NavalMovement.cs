using Godot;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    public readonly System.Collections.Generic.HashSet<Vector2I> Water=new();
    public bool SeaWalkable(Vector2I point)=>Water.Contains(point)&&!Rocks.Contains(point);
    public bool Shoreline(Vector2I point)=>Terrain(point)&&new[]{Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right}.Any(d=>SeaWalkable(point+d));
    public bool CanMoveTo(Unit unit,Vector2 point)=>unit.Airborne?InAirBounds(point):unit.Seaborne?SeaWalkable(Cell(point)):Walkable(Cell(point));
    public Vector2 SeaApproach(Vector2 goal,Vector2 from)=>Water.Where(SeaWalkable).OrderBy(p=>((Vector2)p).DistanceSquaredTo(goal)).ThenBy(p=>((Vector2)p).DistanceSquaredTo(from)).ThenBy(p=>p.X).ThenBy(p=>p.Y).Select(p=>(Vector2)p).FirstOrDefault(from);
}
public partial class Main
{
    private Vector2[] waterVertices=System.Array.Empty<Vector2>();
    private Color[] waterColors=System.Array.Empty<Color>();
    private int[] waterIndices=System.Array.Empty<int>();
    private static readonly Vector2[] WaterCorners={new(-.5f,-.5f),new(.5f,-.5f),new(.5f,.5f),new(-.5f,.5f)};
    private void DrawWater()
    {
        if(sim.Water.Count==0)return;
        if(waterVertices.Length!=sim.Water.Count*4)
        {
            waterVertices=new Vector2[sim.Water.Count*4];waterColors=new Color[waterVertices.Length];
            waterIndices=new int[sim.Water.Count*6];
            for(int i=0;i<sim.Water.Count;i++)
            {
                int v=i*4,t=i*6;
                waterIndices[t]=v;waterIndices[t+1]=v+1;waterIndices[t+2]=v+2;
                waterIndices[t+3]=v;waterIndices[t+4]=v+2;waterIndices[t+5]=v+3;
            }
        }
        var deep=new Color("153a50");var shelf=new Color("2b6971");
        Color WaterColor(Vector2 position)
        {
            // Evaluate at shared world-space corners so neighboring tiles do not form a checkerboard.
            float coast=0;
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)
            {
                var cell=new Vector2I(Mathf.RoundToInt(position.X)+x,Mathf.RoundToInt(position.Y)+y);
                if(sim.Terrain(cell))coast=Mathf.Max(coast,Mathf.Clamp(1-position.DistanceTo(cell)/2.2f,0,1));
            }
            float swell=Mathf.Sin(position.X*1.7f+position.Y*.8f-sim.Time*.35f)*.035f
                +Mathf.Sin(position.X*.6f-position.Y*2.1f+sim.Time*.23f)*.025f;
            return deep.Lerp(shelf,coast).Lightened(swell);
        }
        int vertex=0;
        foreach(var tile in sim.Water)
        {
            foreach(var corner in WaterCorners)
            {
                var world=(Vector2)tile+corner;
                waterVertices[vertex]=Project(world);waterColors[vertex]=WaterColor(world);vertex++;
            }
        }
        // One indexed submission avoids per-tile polygon triangulation and native calls.
        // Positions/colors are refreshed even when a new map has the same water tile count.
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),waterIndices,waterVertices,waterColors);
        foreach(var tile in sim.Water)
        {
            var p=Project(tile);
            foreach(var d in new[]{Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right})
            {
                if(!sim.Terrain(tile+d))continue;
                var midpoint=(p+Project(tile+d))*.5f;
                var edge=d.X!=0?new Vector2(10.5f,-6):new Vector2(10.5f,6);
                DrawLine(midpoint-edge,midpoint+edge,new Color("456b69"),2,true);
                float foam=.16f+.1f*Mathf.Sin(sim.Time*.7f+tile.X*.9f+tile.Y);
                DrawLine(midpoint-edge+new Vector2(0,1),midpoint+edge+new Vector2(0,1),new Color(.65f,.87f,.82f,foam),1,true);
            }
            float phase=tile.X*2.39f+tile.Y*5.17f;
            float shimmer=Mathf.Pow(Mathf.Max(0,Mathf.Sin(phase+sim.Time*.55f)),3);
            if(shimmer>.08f)
            {
                var ripple=new Vector2[5];
                for(int i=0;i<ripple.Length;i++)
                {
                    float offset=(i-2)*.11f;
                    ripple[i]=Project((Vector2)tile+new Vector2(offset,-offset+.06f*Mathf.Sin(phase+i*.8f+sim.Time*.4f)));
                }
                DrawPolyline(ripple,new Color(.42f,.73f,.79f,.22f*shimmer),.7f,true);
            }
        }
    }
    private readonly Vector2[] frigateHullVertices=new Vector2[27];
    private readonly Color[] frigateHullColors=new Color[27];
    private static readonly int[] FrigateHullIndices=FrigateHullTriangles();
    private static int[] FrigateHullTriangles()
    {
        var indices=new System.Collections.Generic.List<int>();int offset=0;
        foreach(int count in new[]{7,7,7,6})
        {for(int i=1;i<count-1;i++){indices.Add(offset);indices.Add(offset+i);indices.Add(offset+i+1);}offset+=count;}
        return indices.ToArray();
    }
    private void DrawFrigate(Unit ship,Vector2 p,Color color)
    {
        var heading=ship.Path.Count>0&&(ship.Action is "move" or "retreat")?ship.Path[0]-ship.Position:ship.Facing;
        if(heading.LengthSquared()<.001f)heading=Vector2.Right;
        heading=heading.Normalized();var lateral=new Vector2(-heading.Y,heading.X);
        Vector2 Screen(Vector2 v)=>new(v.X-v.Y,(v.X+v.Y)*.57f);
        Vector2 P(float x,float y,float z=0)=>p+Screen(heading*x+lateral*y)-new Vector2(0,z);
        var dark=new Color("263941");var armor=new Color("b2c1bd");var trim=new Color("789395");
        void Face(int offset,Color fill,params Vector2[] points)
        {for(int i=0;i<points.Length;i++){frigateHullVertices[offset+i]=points[i];frigateHullColors[offset+i]=fill;}}
        Face(7,dark,P(23,0),P(12,-8),P(-19,-8),P(-24,-5),P(-24,5),P(-19,8),P(12,8));
        for(int i=0;i<7;i++){frigateHullVertices[i]=frigateHullVertices[i+7]+new Vector2(0,3);frigateHullColors[i]=new Color(0,.04f,.06f,.55f);}
        Face(14,armor,P(23,0,3),P(11,-7,3),P(-19,-7,3),P(-23,-4,3),P(-23,4,3),P(-19,7,3),P(11,7,3));
        Face(21,dark,P(14,0,3.2f),P(8,-5,3.2f),P(-19,-5,3.2f),P(-21,0,3.2f),P(-19,5,3.2f),P(8,5,3.2f));
        // Four convex planar faces, retaining shadow/hull/deck order in one submission.
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),FrigateHullIndices,frigateHullVertices,frigateHullColors);
        DrawLine(P(11,-7,3),P(-19,-7,3),trim,1,true);
        DrawLine(P(11,7,3),P(-19,7,3),color,1.5f,true);
        // Raised armored bridge, with glazed forward face and radar mast.
        DrawColoredPolygon(new[]{P(-10,-4,3),P(-2,-4,3),P(-2,-4,10),P(-10,-4,10)},trim);
        DrawColoredPolygon(new[]{P(-2,-4,3),P(-2,4,3),P(-2,4,10),P(-2,-4,10)},new Color("536e76"));
        DrawColoredPolygon(new[]{P(-10,-4,10),P(-2,-4,10),P(-2,4,10),P(-10,4,10)},armor);
        DrawLine(P(-1.8f,-3,8),P(-1.8f,3,8),new Color("77dfe5"),2,true);
        DrawLine(P(-8,0,10),P(-8,0,18),dark,2,true);
        DrawLine(P(-8,-4,17),P(-8,4,17),trim,2,true);
        DrawCircle(P(-8,0,18),1.3f,color);
        // Recessed launch cells and aft propulsion strips.
        foreach(float x in new[]{-17f,-14f})foreach(float y in new[]{-2f,2f})
            DrawLine(P(x,y-1,4),P(x,y+1,4),trim,2,true);
        DrawLine(P(-23,-3,3),P(-23,3,3),new Color("80eaff"),2,true);
        var turret=P(7,0,6);DrawCircle(turret+new Vector2(0,1),4.7f,dark);DrawCircle(turret,3.7f,armor);
        var aim=Screen(ship.Facing.Normalized()).Normalized();
        DrawLine(turret,turret+aim*13,dark,3.5f,true);DrawLine(turret,turret+aim*12,trim,1.5f,true);
        if(ship.Path.Count>0&&(ship.Action is "move" or "retreat"))
        {
            DrawLine(P(-24,-5),P(-34,-9),new Color(.5f,.9f,1,.4f),2,true);
            DrawLine(P(-24,5),P(-34,9),new Color(.5f,.9f,1,.4f),2,true);
        }
    }
}
