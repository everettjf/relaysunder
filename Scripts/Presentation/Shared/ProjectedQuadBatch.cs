// ProjectedQuadBatch.cs — 复用精确长度的投影面片数组以降低绘制分配。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：ProjectedQuadBatch、Add、Flush。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;

// Reusable exact-sized arrays avoid allocating slices when submitting a small
// ordered group of solid faces. Callers retain separate stages for overlays.
internal sealed class ProjectedQuadBatch
{
    private readonly Vector2[] scratchPoints;
    private readonly Color[] scratchColors;
    private readonly Vector2[][] points;
    private readonly Color[][] colors;
    private readonly int[][] indices;
    private int count;
    public ProjectedQuadBatch(int capacity)
    {
        scratchPoints=new Vector2[capacity*4];scratchColors=new Color[capacity*4];
        points=new Vector2[capacity+1][];colors=new Color[capacity+1][];indices=new int[capacity+1][];
        for(int n=1;n<=capacity;n++)
        {
            points[n]=new Vector2[n*4];colors[n]=new Color[n*4];indices[n]=new int[n*6];
            for(int q=0;q<n;q++)
            {int v=q*4,i=q*6;indices[n][i]=v;indices[n][i+1]=v+1;indices[n][i+2]=v+2;indices[n][i+3]=v;indices[n][i+4]=v+2;indices[n][i+5]=v+3;}
        }
    }
    public void Add(Color color,Vector2 a,Vector2 b,Vector2 c,Vector2 d)
    {
        int offset=count++*4;
        scratchPoints[offset]=a;scratchPoints[offset+1]=b;scratchPoints[offset+2]=c;scratchPoints[offset+3]=d;
        for(int i=0;i<4;i++)scratchColors[offset+i]=color;
    }
    public void Flush(CanvasItem canvas)
    {
        if(count==0)return;
        Array.Copy(scratchPoints,points[count],count*4);Array.Copy(scratchColors,colors[count],count*4);
        RenderingServer.CanvasItemAddTriangleArray(canvas.GetCanvasItem(),indices[count],points[count],colors[count]);count=0;
    }
}
