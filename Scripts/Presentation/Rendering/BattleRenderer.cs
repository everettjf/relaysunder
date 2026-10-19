// BattleRenderer.cs — 按稳定顺序提交单位绘制并处理遮挡与覆盖层。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：OrderUnits、DrawUnits。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;

namespace SignalFront;

// Art adapters provide individual painters; this component owns order, culling and dispatch.
internal interface IBattleUnitArt
{
    bool CanView(Unit unit);
    Vector2 UnitScreen(Unit unit);
    Color ParticipantColor(int owner);
    Rect2 BuildingLabelBounds(Kind kind);
    void DrawMesaBodiesBehind(int depth);
    void DrawSelectionMarker(Unit unit,Vector2 point);
    void DrawContactShadow(Unit unit);
    void DrawBuildingSprite(Kind kind,Vector2 point,Color color,Faction faction);
    void DrawBuildingBody(Unit unit,Vector2 point,Color tint);
    void DrawBuildingActivity(Unit unit,Vector2 point);
    bool DrawRenderedBody(Unit unit,Vector2 point,Color color);
    bool DrawFactionTank(Unit unit,Vector2 point,Color color);
    bool DrawCachedTank(Unit unit,Vector2 point,Color color);
    void DrawFrigate(Unit unit,Vector2 point,Color color);
    void DrawAtlas(Unit unit,Vector2 point,Color color);
    void DrawKestrel(Unit unit,Vector2 point,Color color);
    void DrawBattleTank(Unit unit,Vector2 point,Color color);
    void DrawSiegeCrawler(Unit unit,Vector2 point,Color color);
    void DrawUtilityVehicle(Unit unit,Vector2 point,Color color);
    void DrawWisp(Unit unit,Vector2 point,Color color);
    void DrawStructure(Unit unit,Vector2 point,Color color);
    void DrawInfantry(Unit unit,Vector2 point,Color color);
    void DrawStationaryArmor(Unit unit,Vector2 point,Color color);
    void DrawSignalFocus(Unit unit,Vector2 point,Color color);
    void DrawWreck(Vector2 point);
    bool DrawInfantryCorpse(Unit unit,Vector2 point);
}

/// <summary>按稳定顺序提交单位绘制并处理遮挡与覆盖层。</summary>
internal sealed class BattleRenderer
{
    private readonly List<Unit> ordered=new();
    internal IReadOnlyList<Unit> OrderUnits(IEnumerable<Unit> units)
    {
        ordered.Clear();ordered.AddRange(units);
        ordered.Sort(static (left,right)=>
        {
            int air=left.Airborne.CompareTo(right.Airborne);
            if(air!=0)return air;
            int depth=(left.Position.X+left.Position.Y).CompareTo(right.Position.X+right.Position.Y);
            // List.Sort is unstable and the query it replaces was not, so equal-depth units keep the
            // creation order that the original stable sort preserved.
            return depth!=0?depth:left.Id.CompareTo(right.Id);
        });
        return ordered;
    }

    /// <summary>集中处理单位排序与绘制提交，覆盖层在其既定阶段绘制以维持遮挡关系。</summary>
    public void DrawUnits(IEnumerable<Unit> units,CanvasItem canvas,BattleCameraTransform camera,
        Vector2 screenSize,IReadOnlySet<int> selected,int localOwner,IBattleUnitArt art,FrameMetrics metrics,
        ICollection<Rect2> buildingLabelObstacles,ICollection<(Unit Unit,Vector2 Position,Color Color)> healthOverlays,int hovered=-1)
    {
        // Keep a generous body/shadow/selection margin. Buildings still register label obstacles.
        var mobileDrawViewport=new Rect2(Vector2.Zero,screenSize).Grow(256*camera.Zoom);
        // A structure is culled by its sprite bounds rather than its anchor, since its art reaches well above
        // the anchor, with room for the contact shadow, selection ring and charge arcs that sit around the art.
        // Every structure used to be drawn wherever the camera was: on a large map most of them are off screen.
        var buildingDrawViewport=new Rect2(Vector2.Zero,screenSize);
        const float BuildingDrawMargin=96;
        // Sorted into a reused buffer instead of a fresh LINQ query every frame. The order is
        // identical (aircraft last, then back-to-front by depth), but the previous form allocated a
        // sorted copy and its iterators on every draw: the 90-unit native sample spends about a third
        // of its 3.3 ms draw submission in this pass alone.
        long stepStarted=metrics.measureDrawSubmission?System.Diagnostics.Stopwatch.GetTimestamp():0;
        OrderUnits(units);
        if(metrics.measureDrawSubmission)metrics.RecordEffectDraw("unitsOrder",ref stepStarted);
        foreach(var u in ordered)
        {
            // Plateaus shallower than this unit are already on the canvas, so a plateau behind the
            // unit is drawn while one beside or in front of it still hides what stands behind it.
            var depthCell=Simulation.Cell(u.Position);
            art.DrawMesaBodiesBehind(u.Airborne?int.MaxValue:depthCell.X+depthCell.Y);
            if(metrics.measureDrawSubmission)metrics.RecordEffectDraw("unitsMesa",ref stepStarted);
            if(!art.CanView(u))continue;
            var p=art.UnitScreen(u);
            if(metrics.measureDrawSubmission)metrics.RecordEffectDraw("unitsScreen",ref stepStarted);
            if(!u.Building&&!mobileDrawViewport.HasPoint(camera.Transform(p)))continue;
            if(u.Building)
            {
                // Label routing needs every standing structure's bounds whether or not it is drawn this frame.
                var labelBounds=art.BuildingLabelBounds(u.Kind);
                var screenBounds=labelBounds.HasArea()
                    ?new Rect2(camera.Transform(p+labelBounds.Position),labelBounds.Size*camera.Zoom)
                    :new Rect2(camera.Transform(p),Vector2.Zero);
                if(u.Alive&&labelBounds.HasArea())buildingLabelObstacles.Add(screenBounds);
                if(!buildingDrawViewport.Intersects(screenBounds.Grow((labelBounds.HasArea()?BuildingDrawMargin:256)*camera.Zoom)))continue;
            }
            var color=art.ParticipantColor(u.Team);
            if(!u.Alive&&art.DrawInfantryCorpse(u,p))continue;
            if(!u.Alive){art.DrawWreck(p);canvas.DrawLine(p-new Vector2(4,3),p+new Vector2(5,2),new Color("596164"),2);continue;}
            long unitStarted=metrics.profileUnitDrawing?System.Diagnostics.Stopwatch.GetTimestamp():0;
            long unitAllocatedBefore=metrics.profileUnitDrawing?GC.GetAllocatedBytesForCurrentThread():0;
            if(selected.Contains(u.Id))art.DrawSelectionMarker(u,p);
            art.DrawContactShadow(u);
            if(metrics.measureDrawSubmission)metrics.RecordEffectDraw("unitsShadow",ref stepStarted);
            // Rendered bodies are tried first for every kind that has an atlas, so the procedural
            // drawing below is the fallback rather than a second code path that can drift.
            if(u.Kind==Kind.Tidebreaker&&art.DrawRenderedBody(u,p,color)){ }
            else if(u.Kind==Kind.Tidebreaker)art.DrawFrigate(u,p,color);
            else if(u.Kind==Kind.Atlas&&art.DrawRenderedBody(u,p,color)){ }
            else if(u.Kind==Kind.Atlas)art.DrawAtlas(u,p,color);
            else if(u.Kind==Kind.Kestrel&&art.DrawRenderedBody(u,p,color)){ }
            else if(u.Kind==Kind.Kestrel)art.DrawKestrel(u,p,color);
            else if(u.Kind==Kind.Tank){if(!art.DrawFactionTank(u,p,color)&&!art.DrawCachedTank(u,p,color))art.DrawBattleTank(u,p,color);art.DrawStationaryArmor(u,p,color);art.DrawSignalFocus(u,p,color);}
            else if(u.Kind==Kind.PrismTank)
            {
                if(!art.DrawRenderedBody(u,p,color)){art.DrawBattleTank(u,p,color);canvas.DrawCircle(p+new Vector2(0,-23),5,new Color("9bedff"));}
                if(u.PhotonCharge>0)canvas.DrawCircle(p+new Vector2(0,-23),2+u.PhotonCharge*4,new Color(.7f,.9f,1,.65f));
            }
            else if(u.Kind==Kind.Artillery)art.DrawSiegeCrawler(u,p,color);
            else if(u.Kind is Kind.Harvester or Kind.Medic)art.DrawUtilityVehicle(u,p,color);
            else if(u.Kind is Kind.Wisp or Kind.Hornet or Kind.Skyhammer or Kind.Marauder or Kind.Lifter){art.DrawWisp(u,p,color);if(u.Kind==Kind.Hornet)art.DrawSignalFocus(u,p,color);}
            else if(u.Kind==Kind.Base)
            {art.DrawBuildingBody(u,p,u.Faction==Faction.Legacy&&u.Team!=localOwner?new Color(1,.75f,.68f):Colors.White);canvas.DrawLine(p+new Vector2(-16,18),p+new Vector2(16,18),color,3);}
            else if(u.Building)art.DrawStructure(u,p,color);
            else if(Content.IsInfantry(u.Kind)){if(!art.DrawRenderedBody(u,p,color))art.DrawInfantry(u,p,color);}
            else metrics.missingBodyRenderers?.Add(u.Kind);
            if(metrics.measureDrawSubmission)metrics.RecordEffectDraw("unitsBody",ref stepStarted);

            if(u.Building&&u.Kind!=Kind.Wall)art.DrawBuildingActivity(u,p);
            // Damaged, hovered, or selected (every building, mobile units while the selection stays small).
            // A wall segment shows its bar only once it is standing and has really been hit, so a fresh line stays clean.
            bool damaged=u.Kind==Kind.Wall?u.Ready&&u.Hp<u.MaxHp-1:u.Hp<u.MaxHp;
            if(damaged||u.Id==hovered||selected.Contains(u.Id)&&(u.Building||selected.Count<=8))
                healthOverlays.Add((u,p,color));
            if(metrics.measureDrawSubmission)metrics.RecordEffectDraw("unitsPost",ref stepStarted);
            if(metrics.profileUnitDrawing)
            {
                double elapsed=System.Diagnostics.Stopwatch.GetElapsedTime(unitStarted).TotalMilliseconds;
                metrics.unitDrawTotals.TryGetValue(u.Kind,out var prior);metrics.unitDrawTotals[u.Kind]=(prior.Milliseconds+elapsed,prior.Draws+1);
                metrics.unitAllocTotals.TryGetValue(u.Kind,out var priorAlloc);metrics.unitAllocTotals[u.Kind]=priorAlloc+GC.GetAllocatedBytesForCurrentThread()-unitAllocatedBefore;
            }
        }
    }
}
