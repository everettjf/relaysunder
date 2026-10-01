// WallView.cs — 以程序化的立体块绘制围墙段，与同一所属方的相邻墙段自动相连；并绘制拖拽铺墙的预览。
// 学习顺序：Scripts/Simulation/Walls.cs → Scripts/Presentation/Battle/Economy/EconomyUI.cs（DrawStructure、放置）→ 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；DrawWall 由 DrawStructure 调用，DrawWallLineGhost 在放置围墙时由 DrawEconomy 调用。只读取模拟状态。
// 阅读入口：DrawWall、DrawWallLineGhost、WallBox。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
namespace SignalFront;

public partial class Main
{
    // Wall cells per owner, rebuilt once per drawn frame so each segment can see its neighbours.
    private readonly Dictionary<Vector2I,int> wallCells=new();
    private long wallCellsFrame=-1;
    private static readonly Color WallStone=new("9a9b94");
    private const float WallPostHeight=24,WallSpanHeight=20;

    private void RefreshWallCells()
    {
        long frame=Engine.GetFramesDrawn();
        if(frame==wallCellsFrame)return;
        wallCellsFrame=frame;wallCells.Clear();
        foreach(var u in sim.Units)if(u.Alive&&u.Kind==Kind.Wall)wallCells[Simulation.Cell(u.Position)]=u.Team;
    }

    // An axis-aligned block on the ground between two world corners, raised by a screen height: the two faces that
    // look toward the camera (+X and +Y) and the lid.
    private void WallBox(Vector2 min,Vector2 max,float height,Color stone,Color? trim)
    {
        Vector2 P(float x,float y)=>Project(new Vector2(x,y));
        var up=new Vector2(0,-height*(drawingBattle?1:camera.Zoom));
        Vector2 a=P(max.X,min.Y),b=P(max.X,max.Y),c=P(min.X,max.Y),d=P(min.X,min.Y);
        DrawColoredPolygon(new[]{a,b,b+up,a+up},stone.Darkened(.32f));
        DrawColoredPolygon(new[]{b,c,c+up,b+up},stone.Darkened(.18f));
        DrawColoredPolygon(new[]{a+up,b+up,c+up,d+up},stone.Lightened(.12f));
        DrawPolyline(new[]{d+up,a+up,b+up,c+up,d+up},trim??stone.Darkened(.4f),trim==null?1:1.4f,true);
        DrawLine(b,b+up,stone.Darkened(.45f),1);
    }

    private void DrawWallPiece(Vector2 center,int team,Color trim,Color stone,System.Func<Vector2I,bool> joined)
    {
        var cell=Simulation.Cell(center);
        const float post=.26f,span=.2f;
        // Painter's order: spans toward -X and -Y sit behind the post, spans toward +X and +Y in front of it.
        if(joined(cell+Vector2I.Left))WallBox(center+new Vector2(-.5f,-span),center+new Vector2(-post,span),WallSpanHeight,stone,null);
        if(joined(cell+Vector2I.Up))WallBox(center+new Vector2(-span,-.5f),center+new Vector2(span,-post),WallSpanHeight,stone,null);
        WallBox(center-new Vector2(post,post),center+new Vector2(post,post),WallPostHeight,stone,trim);
        if(joined(cell+Vector2I.Right))WallBox(center+new Vector2(post,-span),center+new Vector2(.5f,span),WallSpanHeight,stone,null);
        if(joined(cell+Vector2I.Down))WallBox(center+new Vector2(-span,post),center+new Vector2(span,.5f),WallSpanHeight,stone,null);
    }

    private void DrawWall(Unit u,Color color)
    {
        RefreshWallCells();
        float health=Mathf.Clamp(u.Hp/u.MaxHp,0,1);
        var stone=WallStone.Darkened((1-health)*.45f)*NightUnitLight;
        if(u.Construction>0)stone=stone.Lightened(.25f);
        DrawWallPiece(u.Position,u.Team,color,stone,cell=>wallCells.TryGetValue(cell,out int team)&&team==u.Team);
    }

    /// <summary>Ghost of the line a drag would lay, green where a segment fits and red where the line stops.</summary>
    private void DrawWallLineGhost(Vector2 from,Vector2 to)
    {
        var cells=Simulation.WallLineCells(from,to);
        bool blocked=false;int affordable=(int)(sim.Teams[LocalOwner].Credits/Content.Get(Kind.Wall).Cost);
        var planned=new HashSet<Vector2I>();
        for(int i=0;i<cells.Count;i++)
        {
            string reason=i==0?PlacementCheck(Kind.Wall,cells[i]):i>affordable?"Insufficient credits.":sim.BuildSiteRequirement(LocalOwner,Kind.Wall,cells[i]);
            blocked|=reason!="";
            var tint=blocked?new Color(red,.45f):new Color(.55f,.95f,.7f,.55f);
            if(!blocked)planned.Add(Simulation.Cell(cells[i]));
            Diamond(SurfacePoint(cells[i]),27,16,new Color(tint,.35f));
            if(!blocked)DrawWallPiece(cells[i],LocalOwner,new Color(cyan,.8f),new Color(WallStone,.55f),cell=>planned.Contains(cell)||cell==Simulation.Cell(cells[i])+(cells.Count>i+1?Simulation.Cell(cells[i+1])-Simulation.Cell(cells[i]):Vector2I.Zero));
        }
        int segments=planned.Count;
        if(segments>0)WorldLabel(SurfacePoint(cells[0])+new Vector2(0,-46),Loc.F("{0} segments / ${1}",segments,(segments-1)*Content.Get(Kind.Wall).Cost),11,new Color(.85f,.95f,.9f));
    }
}
