// OrderedQuadBatch.cs — 按遮挡边界批量提交固定容量的有序面片与线段。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：渲染器持有独立实例，仅游戏线程调用；层切换前 Flush，不读取或修改模拟状态。
// 阅读入口：OrderedQuadBatch、OrderedLineBatch、Add、Flush。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;

// Fixed-size, ordered face submission. Flush at painter boundaries to preserve unit occlusion.
internal sealed class OrderedQuadBatch
{
    private const int Capacity=512;
    private readonly Vector2[] vertices=new Vector2[Capacity*4];
    private readonly Color[] colors=new Color[Capacity*4];
    private readonly Vector2[] uvs=new Vector2[Capacity*4];
    private readonly int[] triangles=new int[Capacity*6];
    private int count;
    private Texture2D? texture;
    public OrderedQuadBatch()
    {
        for(int q=0;q<Capacity;q++)
        {int v=q*4,t=q*6;triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;triangles[t+3]=v;triangles[t+4]=v+2;triangles[t+5]=v+3;}
    }
    public void Add(CanvasItem canvas,Vector2[] quad,Color color)
    {
        if(texture!=null)Flush(canvas);
        if(count==Capacity)Flush(canvas);
        int first=count++*4;
        for(int i=0;i<4;i++){vertices[first+i]=quad[i];colors[first+i]=color;}
    }
    /// <summary>按世界 UV 和共享顶点颜色提交纹理面片；材质切换先刷新，保留画家顺序。</summary>
    public void AddTextured(CanvasItem canvas,Vector2[] quad,Vector2[] world,Color[] tint,Texture2D material,float repeatScale=12)
    {
        if(texture!=material||count==Capacity)Flush(canvas);
        texture=material;
        int first=count++*4;
        for(int i=0;i<4;i++)
        {
            vertices[first+i]=quad[i];colors[first+i]=tint[i];
            uvs[first+i]=(world[i]+Vector2.One*.5f)/repeatScale;
        }
    }
    /// <summary>与 AddTextured 相同，但 UV 已由调用者按同一公式预先算好（静态地形每帧重复使用）。</summary>
    public void AddTexturedPrepared(CanvasItem canvas,Vector2[] quad,Vector2[] uv,Color[] tint,Texture2D material)
    {
        if(texture!=material||count==Capacity)Flush(canvas);
        texture=material;
        int first=count++*4;
        for(int i=0;i<4;i++){vertices[first+i]=quad[i];colors[first+i]=tint[i];uvs[first+i]=uv[i];}
    }
    /// <summary>提交当前有序面片并清空批次；调用者必须在遮挡层切换前刷新。</summary>
    public void Flush(CanvasItem canvas)
    {
        if(count==0)return;
        RenderingServer.CanvasItemAddTriangleArray(canvas.GetCanvasItem(),new ReadOnlySpan<int>(triangles,0,count*6),
            new ReadOnlySpan<Vector2>(vertices,0,count*4),new ReadOnlySpan<Color>(colors,0,count*4),
            texture==null?ReadOnlySpan<Vector2>.Empty:new ReadOnlySpan<Vector2>(uvs,0,count*4),
            ReadOnlySpan<int>.Empty,ReadOnlySpan<float>.Empty,texture?.GetRid()??default,-1);
        count=0;texture=null;
    }
}

/// <summary>Game-thread line batch in canvas-local coordinates. Style changes
/// flush in order; callers flush before any other drawing layer. Fixed buffers
/// and span submission avoid frame allocations and never retain scene objects.</summary>
internal sealed class OrderedLineBatch
{
    private const int Capacity=512;
    private readonly Vector2[] points=new Vector2[Capacity*2];
    private int count;
    private Color color;
    private float width;
    public int SegmentsSubmitted {get;private set;}
    public int Submissions {get;private set;}
    public int PendingSegments=>count;
#if DIAGNOSTICS
    // In-frame visual reference only; absent from production builds.
    public bool DrawIndividually {get;set;}
#endif

    public void BeginFrame()
    {
        count=0;SegmentsSubmitted=0;Submissions=0;
    }
    public void Add(CanvasItem canvas,Vector2 a,Vector2 b,Color tint,float thickness)
    {
#if DIAGNOSTICS
        if(DrawIndividually)
        {
            Flush(canvas);canvas.DrawLine(a,b,tint,thickness,true);
            SegmentsSubmitted++;Submissions++;return;
        }
#endif
        if(count>0&&(color!=tint||width!=thickness||count==Capacity))Flush(canvas);
        color=tint;width=thickness;
        points[count*2]=a;points[count*2+1]=b;count++;
    }
    public void Flush(CanvasItem canvas)
    {
        if(count==0)return;
        canvas.DrawMultiline(new ReadOnlySpan<Vector2>(points,0,count*2),color,width,true);
        SegmentsSubmitted+=count;Submissions++;count=0;
    }
}
