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
    private void DrawOreDeposit(Vector2 position,bool depleted)
    {
        Diamond(position+new Vector2(1,5),23,12,new Color(.15f,.14f,.10f,.4f));
        int index=0;
        for(int i=0;i<OreCenters.Length;i++)
        {
            var center=position+OreCenters[i];float height=depleted?3:OreHeights[i];
            var top=center+new Vector2(0,-height);var left=center+new Vector2(-6,-2);
            var bottom=center+new Vector2(0,4);var right=center+new Vector2(6,-2);
            var ridge=center+new Vector2(0,-1);
            void Face(Vector2 a,Vector2 b,Vector2 c,int face)
            {
                var color=(depleted?DepletedOreFaces:OreFaces)[face];
                oreFacetVertices[index]=a;oreFacetColors[index++]=color;
                oreFacetVertices[index]=b;oreFacetColors[index++]=color;
                oreFacetVertices[index]=c;oreFacetColors[index++]=color;
            }
            Face(top,left,ridge,0);Face(top,ridge,right,1);Face(left,bottom,ridge,2);Face(bottom,right,ridge,3);
        }
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),OreFacetIndices,oreFacetVertices,oreFacetColors);
    }
}
