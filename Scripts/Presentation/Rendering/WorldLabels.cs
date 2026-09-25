// WorldLabels.cs — 从当前战场收集建筑标签并与 HUD 遮挡区域协调。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：HoveredBuildingLabel、WorldLabel。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：从当前战场收集建筑标签并与 HUD 遮挡区域协调；与同名 partial 类型共享状态。
public partial class Main
{
    private System.Collections.Generic.IReadOnlyList<(Vector2 Anchor,string Text,int Size,Color Color,Vector2? Owner,bool Critical)> worldLabels=>battleHud.Labels.Items;
    private System.Collections.Generic.ICollection<Rect2> buildingLabelObstacles=>battleHud.Labels.buildingLabelObstacles;
    private System.Func<Rect2,bool> labelHudIntersects=null!;
    private Rect2 LabelArea=>new(8,8,BattleRight-18,BattleBottom-16);
    private int hoveredBuildingLabel=-1;
    private bool TopHudContains(Vector2 point)=>coreAlertButton?.Visible==true&&coreAlertButton.GetGlobalRect().HasPoint(point)||fieldManualButton?.Visible==true&&fieldManualButton.GetGlobalRect().HasPoint(point)||aiStatusButton?.Visible==true&&aiStatusButton.GetGlobalRect().HasPoint(point);
    private bool TopHudIntersects(Rect2 box)=>coreAlertButton?.Visible==true&&coreAlertButton.GetGlobalRect().Intersects(box)||fieldManualButton?.Visible==true&&fieldManualButton.GetGlobalRect().Intersects(box)||aiStatusButton?.Visible==true&&aiStatusButton.GetGlobalRect().Intersects(box);
    private int HoveredBuildingLabel(Vector2 point)
    {
        if(!LabelArea.HasPoint(point)||MinimapPanel.HasPoint(point)||
            TopHudContains(point))return -1;
        return PickBattleUnit(sim.Units.Where(u=>CanView(u)),point) is { Building:true } unit?unit.Id:-1;
    }
    private bool ShowBuildingLabel(Unit unit)=>unit.Construction>0||selected.Contains(unit.Id)||unit.Id==hoveredBuildingLabel;
    private Rect2 BuildingLabelBounds(Kind kind)=>kind==Kind.Sentinel?new Rect2(-35,-54,70,74):BuildingSprite(kind).Bounds;
    // Geometry scales with the camera; labels keep a readable screen-space font.
    private void WorldLabel(Vector2 anchor,string text,int size,Color color,Vector2? owner=null,bool critical=false)
    {
        battleHud.Labels.Add(anchor,text,size,color,owner,critical);
    }
    private void DrawWorldLabels()=>battleHud.Labels.Draw(this,camera,font,LabelArea,MinimapPanel,labelHudIntersects);
}
