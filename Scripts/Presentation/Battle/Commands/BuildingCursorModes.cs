// BuildingCursorModes.cs — 提供红警式出售与维修光标模式：进入模式后逐个点击己方建筑。
// 学习顺序：Scripts/Presentation/Battle/Commands/UsabilityFeedback.cs → Scripts/Presentation/Input/ContextCursor.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；Z/C 或侧栏头部按钮切换模式，左键执行、右键或 Esc 退出。命令经 IBattleCommands。
// 阅读入口：ToggleBuildingCursorMode、BuildingModeInput、BuildingModeCursor。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;

// The sidebar Salvage button acts on one selected building and asks for confirmation. Red Alert 2 instead
// arms a sell (or repair) pointer that stays active until cancelled, so a player can sell three walls or
// switch repair on across a damaged base with one click each. Entering the mode is the confirmation.
public partial class Main
{
    private enum BuildingCursorMode { None,Sell,Repair }
    private BuildingCursorMode buildingCursorMode;
    private Button sellModeButton=null!,repairModeButton=null!;

    private void SetupBuildingCursorButtons()
    {
        sellModeButton=ButtonAt(sidebar,"Sell [Z]",new(118,9),new(48,22),()=>ToggleBuildingCursorMode(BuildingCursorMode.Sell));
        repairModeButton=ButtonAt(sidebar,"Fix [C]",new(169,9),new(46,22),()=>ToggleBuildingCursorMode(BuildingCursorMode.Repair));
        foreach(var button in new[]{sellModeButton,repairModeButton})
        {button.AddThemeFontSizeOverride("font_size",9);button.ToggleMode=true;button.FocusMode=Control.FocusModeEnum.None;}
        sellModeButton.TooltipText=Loc.T("Sell mode: click your structures to salvage them. Right-click or Esc ends the mode.");
        repairModeButton.TooltipText=Loc.T("Repair mode: click your structures to switch paid repairs on or off. Right-click or Esc ends the mode.");
    }

    private void ToggleBuildingCursorMode(BuildingCursorMode mode)
    {
        if(!running||sim.Finished||BattleSuspended||IsParticipantSpectator){SetBuildingCursorMode(BuildingCursorMode.None);return;}
        SetBuildingCursorMode(buildingCursorMode==mode?BuildingCursorMode.None:mode);
        if(buildingCursorMode!=BuildingCursorMode.None)
        {
            placing=null;attackMove=false;dragging=false;
            lastEvent=Loc.T(mode==BuildingCursorMode.Sell?"SELL / Click a structure. Right-click or Esc ends.":"REPAIR / Click a structure. Right-click or Esc ends.");
        }
    }

    private void SetBuildingCursorMode(BuildingCursorMode mode)
    {
        buildingCursorMode=mode;
        sellModeButton?.SetPressedNoSignal(mode==BuildingCursorMode.Sell);
        repairModeButton?.SetPressedNoSignal(mode==BuildingCursorMode.Repair);
    }

    private Unit? OwnBuildingAt(Vector2 screen)=>PickBattleUnit(sim.Units.Where(u=>u.Alive&&u.Building&&u.Team==LocalOwner),screen);

    private string BuildingModeCursor(Vector2 mouse)
    {
        var building=OwnBuildingAt(mouse);
        if(buildingCursorMode==BuildingCursorMode.Sell)return building is {Ready:true}&&building.Kind!=Kind.Base?"sell":"nosell";
        return building is {Ready:true}&&(building.Hp<building.MaxHp||building.RepairEnabled)?"repair":"norepair";
    }

    /// <summary>Consumes battlefield clicks while a building mode is armed; false when no mode is active.</summary>
    private bool BuildingModeInput(InputEvent e)
    {
        if(buildingCursorMode==BuildingCursorMode.None)return false;
        if(e is InputEventKey{Pressed:true,Keycode:Key.Escape}){SetBuildingCursorMode(BuildingCursorMode.None);lastEvent=Loc.T("Mode cancelled.");return true;}
        if(e is not InputEventMouseButton b||b.Position.X>=BattleRight||b.Position.Y<0||b.Position.Y>=BattleBottom||MinimapPanel.HasPoint(b.Position))return false;
        if(b.ButtonIndex==MouseButton.Right)
        {
            if(b.Pressed){SetBuildingCursorMode(BuildingCursorMode.None);lastEvent=Loc.T("Mode cancelled.");swallowRightRelease=true;rightButtonHeld=false;}
            return true;
        }
        if(b.ButtonIndex!=MouseButton.Left)return false;
        if(!b.Pressed)return true;
        var building=OwnBuildingAt(b.Position);
        if(building==null){ShowCommandRejection("Click one of your structures",b.Position);return true;}
        if(buildingCursorMode==BuildingCursorMode.Sell)
        {
            if(!battle.Commands.Execute(new BuildingCommand(LocalOwner,building.Id,BuildingOperation.Sell),out lastEvent))
                ShowCommandRejection(lastEvent,b.Position);
            else{Announce("structure_sold");selected.Remove(building.Id);}
        }
        else if(!building.Ready)ShowCommandRejection("Structure is still under construction",b.Position);
        else
        {
            bool enable=!building.RepairEnabled;
            if(battle.Commands.Execute(new RepairSettingCommand(LocalOwner,building.Id,enable),out _))
            {PlayCue("repair");lastEvent=Loc.T(enable?"Repairs enabled: $5/sec for 10 HP/sec.":"Repairs disabled.");}
        }
        // The mode stays armed until a right click or Esc, so several structures take one click each.
        return true;
    }
}
