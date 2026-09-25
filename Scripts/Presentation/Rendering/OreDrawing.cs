// OreDrawing.cs — 绘制矿点、矿田范围与资源外观。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：BuildOreArt、DrawOreDeposit、DrawOreField。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：绘制矿点、矿田范围与资源外观；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly Vector2[] oreFacetVertices=new Vector2[60];
    private readonly Color[] oreFacetColors=new Color[60];
    private static readonly int[] OreFacetIndices=System.Linq.Enumerable.Range(0,60).ToArray();
    private static readonly Vector2[] OreCenters={new(-9,-3),new(3,-5),new(12,0),new(-6,5),new(5,6)};
    private static readonly float[] OreHeights={10,15,11,8,10};
    private static readonly Color[] OreFaces={new("c59850"),new("f1cd83"),new("6c533a"),new("a67c43")};
    private static readonly Color[] DepletedOreFaces={new("51565a"),new("697076"),new("333b43"),new("454e55")};
    // A grade has to be readable before a player commits a refinery to it, so the crystal cluster itself carries
    // it: a rich seam is a taller, wider, brighter cluster than a poor one. The amount label still reports the
    // exact figure once the field is visible.
    private static readonly (Vector2[] Centers,float[] Heights,Color[] Faces)[] OreVariants={BuildOreArt(OreGrade.Poor),BuildOreArt(OreGrade.Standard),BuildOreArt(OreGrade.Rich)};
    private static (Vector2[] Centers,float[] Heights,Color[] Faces) OreArt(OreGrade grade)=>OreVariants[(int)grade];
    private static (Vector2[] Centers,float[] Heights,Color[] Faces) BuildOreArt(OreGrade grade)
    {
        if(grade==OreGrade.Standard)return (OreCenters,OreHeights,OreFaces);
        bool rich=grade==OreGrade.Rich;
        float spread=rich?1.18f:.86f;
        var centers=new Vector2[OreCenters.Length];
        for(int i=0;i<centers.Length;i++)centers[i]=new Vector2(OreCenters[i].X*spread,OreCenters[i].Y*spread);
        var heights=new float[OreHeights.Length];
        for(int i=0;i<heights.Length;i++)heights[i]=OreHeights[i]*(rich?1.25f:.72f);
        var faces=new Color[OreFaces.Length];
        for(int i=0;i<faces.Length;i++)faces[i]=rich?OreFaces[i].Lightened(.12f):OreFaces[i].Darkened(.22f);
        return (centers,heights,faces);
    }
    private void DrawOreDeposit(Vector2 position,bool depleted,OreGrade grade=OreGrade.Standard,float size=1)
    {
        var (centers,heights,faces)=OreArt(grade);
        Diamond(position+new Vector2(1,5),23*size,12*size,new Color(.15f,.14f,.10f,.4f));
        int index=0;
        for(int i=0;i<centers.Length;i++)
        {
            var center=position+centers[i]*size;float height=(depleted?3:heights[i])*size;
            var top=center+new Vector2(0,-height);var left=center+new Vector2(-6,-2)*size;
            var bottom=center+new Vector2(0,4)*size;var right=center+new Vector2(6,-2)*size;
            var ridge=center+new Vector2(0,-1)*size;
            void Face(Vector2 a,Vector2 b,Vector2 c,int face)
            {
                var color=(depleted?DepletedOreFaces:faces)[face];
                oreFacetVertices[index]=a;oreFacetColors[index++]=color;
                oreFacetVertices[index]=b;oreFacetColors[index++]=color;
                oreFacetVertices[index]=c;oreFacetColors[index++]=color;
            }
            Face(top,left,ridge,0);Face(top,ridge,right,1);Face(left,bottom,ridge,2);Face(bottom,right,ridge,3);
        }
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),OreFacetIndices,oreFacetVertices,oreFacetColors);
    }
    private void DrawOreField(Ore ore,int known)
    {
        // A continuous mineral bed, with irregular clusters rather than a single icon.
        // Clip each cell against terrain and exploration; no ore is drawn over water or unseen ground.
        for(int y=-3;y<=3;y++)for(int x=-3;x<=3;x++)
        {
            float noise=((x*31+y*17+ore.Id)%13+13)%13/13f;
            var offset=new Vector2(x*.9f,y*.9f);
            if(offset.Length()>ore.FieldRadius-.25f-noise*.35f)continue;
            var world=ore.Position+offset;
            if(!sim.Terrain(Simulation.Cell(world))||!ViewerExplored(world))continue;
            var point=SurfacePoint(world);
            Diamond(point,22,12,new Color(new Color(known==0?"57544d":"a48045"),.34f));
            DrawOreDeposit(point+new Vector2((noise-.5f)*7,noise*3),known==0,ore.Grade,.42f+noise*.27f);
        }
        // A low stone cut and timber mine entrance anchor the field; units still
        // navigate the shared harvest point normally, with no invisible blocker.
        var gateWorld=ore.Position+new Vector2(-1.4f,-1.4f);
        if(!sim.Terrain(Simulation.Cell(gateWorld))||!ViewerExplored(gateWorld))gateWorld=ore.Position;
        var gate=SurfacePoint(gateWorld);
        DrawColoredPolygon(new[]{gate+new Vector2(-32,8),gate+new Vector2(-26,-16),gate+new Vector2(-9,-26),gate+new Vector2(20,-18),gate+new Vector2(34,8)},new Color("61594c"));
        DrawColoredPolygon(new[]{gate+new Vector2(-23,-15),gate+new Vector2(-9,-26),gate+new Vector2(20,-18),gate+new Vector2(7,-10)},new Color("91816a"));
        DrawRect(new Rect2(gate+new Vector2(-11,-12),new Vector2(22,21)),new Color("202729"));
        DrawLine(gate+new Vector2(-14,9),gate+new Vector2(-14,-15),new Color("b19567"),4);
        DrawLine(gate+new Vector2(14,9),gate+new Vector2(14,-15),new Color("b19567"),4);
        DrawLine(gate+new Vector2(-16,-15),gate+new Vector2(16,-15),new Color("c1a87b"),5);
        DrawLine(gate+new Vector2(-7,3),gate+new Vector2(-16,23),new Color("787c76"),2);
        DrawLine(gate+new Vector2(7,3),gate+new Vector2(0,23),new Color("787c76"),2);
    }

}
