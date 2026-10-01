// BattleRenderAdapter.cs — 定义战斗渲染器与场景绘制函数之间的接口。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：Main。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;

// Godot composition adapter. State and dispatch are owned by BattleRenderer.
public partial class Main
{
    bool IBattleUnitArt.CanView(Unit unit)=>CanView(unit);
    Vector2 IBattleUnitArt.UnitScreen(Unit unit)=>UnitScreen(unit);
    Color IBattleUnitArt.ParticipantColor(int owner)=>ParticipantColor(owner);
    Rect2 IBattleUnitArt.BuildingLabelBounds(Kind kind)=>BuildingLabelBounds(kind);
    void IBattleUnitArt.DrawMesaBodiesBehind(int depth)=>DrawMesaBodiesBehind(depth);
    void IBattleUnitArt.DrawSelectionMarker(Unit unit,Vector2 point)=>DrawSelectionMarker(unit,point);
    void IBattleUnitArt.DrawContactShadow(Unit unit)=>DrawContactShadow(unit);
    void IBattleUnitArt.DrawBuildingSprite(Kind kind,Vector2 point,Color color,Faction faction)=>DrawBuildingSprite(kind,point,color,faction);
    void IBattleUnitArt.DrawBuildingBody(Unit unit,Vector2 point,Color tint)=>DrawBuildingBody(unit,point,tint);
    void IBattleUnitArt.DrawBuildingActivity(Unit unit,Vector2 point)=>DrawBuildingActivity(unit,point);
    bool IBattleUnitArt.DrawRenderedBody(Unit unit,Vector2 point,Color color)=>DrawRenderedBody(unit,point,color);
    bool IBattleUnitArt.DrawInfantryCorpse(Unit unit,Vector2 point)=>DrawInfantryCorpse(unit,point);
    bool IBattleUnitArt.DrawFactionTank(Unit unit,Vector2 point,Color color)=>DrawFactionTank(unit,point,color);
    bool IBattleUnitArt.DrawCachedTank(Unit unit,Vector2 point,Color color)=>DrawCachedTank(unit,point,color);
    void IBattleUnitArt.DrawFrigate(Unit unit,Vector2 point,Color color)=>DrawFrigate(unit,point,color);
    void IBattleUnitArt.DrawAtlas(Unit unit,Vector2 point,Color color)=>DrawAtlas(unit,point,color);
    void IBattleUnitArt.DrawKestrel(Unit unit,Vector2 point,Color color)=>DrawKestrel(unit,point,color);
    void IBattleUnitArt.DrawBattleTank(Unit unit,Vector2 point,Color color)=>DrawBattleTank(unit,point,color);
    void IBattleUnitArt.DrawSiegeCrawler(Unit unit,Vector2 point,Color color)=>DrawSiegeCrawler(unit,point,color);
    void IBattleUnitArt.DrawUtilityVehicle(Unit unit,Vector2 point,Color color)=>DrawUtilityVehicle(unit,point,color);
    void IBattleUnitArt.DrawWisp(Unit unit,Vector2 point,Color color)=>DrawWisp(unit,point,color);
    void IBattleUnitArt.DrawStructure(Unit unit,Vector2 point,Color color)=>DrawStructure(unit,point,color);
    void IBattleUnitArt.DrawInfantry(Unit unit,Vector2 point,Color color)=>DrawInfantry(unit,point,color);
    void IBattleUnitArt.DrawStationaryArmor(Unit unit,Vector2 point,Color color)=>DrawStationaryArmor(unit,point,color);
    void IBattleUnitArt.DrawSignalFocus(Unit unit,Vector2 point,Color color)=>DrawSignalFocus(unit,point,color);
    void IBattleUnitArt.DrawWreck(Vector2 point)=>Diamond(point,9,5,new Color("192b30"));
}
