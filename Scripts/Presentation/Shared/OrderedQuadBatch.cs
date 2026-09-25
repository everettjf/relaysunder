using Godot;
using System;
namespace SignalFront;

// Fixed-size, ordered face submission. Flush at painter boundaries to preserve unit occlusion.
internal sealed class OrderedQuadBatch
{
    private const int Capacity=512;
    private readonly Vector2[] vertices=new Vector2[Capacity*4];
    private readonly Color[] colors=new Color[Capacity*4];
    private readonly int[] triangles=new int[Capacity*6];
    private int count;
    public OrderedQuadBatch()
    {
        for(int q=0;q<Capacity;q++)
        {int v=q*4,t=q*6;triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;triangles[t+3]=v;triangles[t+4]=v+2;triangles[t+5]=v+3;}
    }
    public void Add(CanvasItem canvas,Vector2[] quad,Color color)
    {
        if(count==Capacity)Flush(canvas);
        int first=count++*4;
        for(int i=0;i<4;i++){vertices[first+i]=quad[i];colors[first+i]=color;}
    }
    public void Flush(CanvasItem canvas)
    {
        if(count==0)return;
        RenderingServer.CanvasItemAddTriangleArray(canvas.GetCanvasItem(),new ReadOnlySpan<int>(triangles,0,count*6),
            new ReadOnlySpan<Vector2>(vertices,0,count*4),new ReadOnlySpan<Color>(colors,0,count*4),ReadOnlySpan<Vector2>.Empty,ReadOnlySpan<int>.Empty,ReadOnlySpan<float>.Empty,default,-1);
        count=0;
    }
}
