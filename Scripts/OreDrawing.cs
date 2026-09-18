using Godot;
using System.Linq;
namespace SignalFront;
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
    private static (Vector2[] Centers,float[] Heights,Color[] Faces) OreArt(OreGrade grade)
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
    private void DrawOreDeposit(Vector2 position,bool depleted,OreGrade grade=OreGrade.Standard)
    {
        var (centers,heights,faces)=OreArt(grade);
        Diamond(position+new Vector2(1,5),23,12,new Color(.15f,.14f,.10f,.4f));
        int index=0;
        for(int i=0;i<centers.Length;i++)
        {
            var center=position+centers[i];float height=depleted?3:heights[i];
            var top=center+new Vector2(0,-height);var left=center+new Vector2(-6,-2);
            var bottom=center+new Vector2(0,4);var right=center+new Vector2(6,-2);
            var ridge=center+new Vector2(0,-1);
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
}
