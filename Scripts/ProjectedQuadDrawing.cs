using Godot;
namespace SignalFront;
public partial class Main
{
    private static readonly int[] ProjectedQuadIndices={0,1,2,0,2,3};
    // Reused per-call scratch: the rendering server copies these arrays during the call, so one
    // set is enough and this removes two allocations from every projected face. Tanks alone draw
    // about fourteen faces per frame, which made this the largest remaining drawing allocation.
    private static readonly Vector2[] ProjectedQuadPoints=new Vector2[4];
    private static readonly Color[] ProjectedQuadColors=new Color[4];
    // Convex prism faces can project edge-on to zero width. Their known triangle
    // topology remains valid there; screen-space polygon triangulation does not.
    private static void DrawProjectedQuad(CanvasItem canvas,Color color,Vector2 a,Vector2 b,Vector2 c,Vector2 d)
    {
        ProjectedQuadPoints[0]=a;ProjectedQuadPoints[1]=b;ProjectedQuadPoints[2]=c;ProjectedQuadPoints[3]=d;
        ProjectedQuadColors[0]=color;ProjectedQuadColors[1]=color;ProjectedQuadColors[2]=color;ProjectedQuadColors[3]=color;
        RenderingServer.CanvasItemAddTriangleArray(canvas.GetCanvasItem(),ProjectedQuadIndices,ProjectedQuadPoints,ProjectedQuadColors);
    }
}
