using Godot;
namespace SignalFront;
public partial class Main
{
    private static readonly int[] ProjectedQuadIndices={0,1,2,0,2,3};
    // Convex prism faces can project edge-on to zero width. Their known triangle
    // topology remains valid there; screen-space polygon triangulation does not.
    private static void DrawProjectedQuad(CanvasItem canvas,Color color,Vector2 a,Vector2 b,Vector2 c,Vector2 d)
        =>RenderingServer.CanvasItemAddTriangleArray(canvas.GetCanvasItem(),ProjectedQuadIndices,
            new[]{a,b,c,d},new[]{color,color,color,color});
}
