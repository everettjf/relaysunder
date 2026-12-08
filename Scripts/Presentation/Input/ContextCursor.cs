// ContextCursor.cs — 按悬停目标、选中单位与输入模式切换战场鼠标光标。
// 学习顺序：Scripts/Presentation/Input/MainInput.cs → Scripts/Presentation/Battle/Commands/BattleOrders.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；每帧由 _Process 调用 UpdateContextCursor，只读世界与选择，不下达命令。
// 阅读入口：UpdateContextCursor、ResolveBattleCursor、ApplyCursor、DisposeCursorArt。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md、tools/render_cursors.py。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
namespace SignalFront;

// Red Alert 2 tells the player what a click will do before the click: the pointer becomes a move arrow, a
// target reticle, a no-go sign, an entry marker or a scroll arrow. This file mirrors the decisions of
// IssueBattleOrder/IssueOfficeOrder so the cursor predicts the order that a right-click (or a left-click in
// a targeting mode) will send. It only reads the world; every order still goes through IBattleCommands.
public partial class Main
{
    private const string CursorAtlasPath="res://Assets/UI/Cursors/cursors-v1.png";
    private const string CursorMetadataPath="res://Assets/UI/Cursors/cursors-v1.json";
    // Logical size on screen. Classic RTS cursors are roughly this size at 800x600-era pixel density.
    private const int CursorDisplaySize=40;
    private readonly Dictionary<string,(Texture2D Texture,Vector2 Hotspot)> cursorArt=new();
    private bool cursorArtLoaded,contextCursorsEnabled=true;
    private string activeCursor="";
    private Vector2 edgeScrollDirection;

    private void LoadCursorArt()
    {
        cursorArtLoaded=true;
        if(!FileAccess.FileExists(CursorMetadataPath)||!ResourceLoader.Exists(CursorAtlasPath))return;
        using var atlas=GD.Load<Texture2D>(CursorAtlasPath)?.GetImage();
        if(atlas==null)return;
        if(atlas.IsCompressed())atlas.Decompress();
        using var document=JsonDocument.Parse(FileAccess.GetFileAsString(CursorMetadataPath));
        int cell=document.RootElement.GetProperty("cell").GetInt32(),columns=document.RootElement.GetProperty("columns").GetInt32();
        float scale=CursorDisplaySize/(float)cell;
        foreach(var entry in document.RootElement.GetProperty("cursors").EnumerateArray())
        {
            int index=entry.GetProperty("cell").GetInt32();
            using var region=atlas.GetRegion(new Rect2I(index%columns*cell,index/columns*cell,cell,cell));
            region.Resize(CursorDisplaySize,CursorDisplaySize,Image.Interpolation.Lanczos);
            var hotspot=entry.GetProperty("hotspot");
            cursorArt[entry.GetProperty("name").GetString()!]=(ImageTexture.CreateFromImage(region),
                new Vector2(hotspot[0].GetSingle(),hotspot[1].GetSingle())*scale);
        }
    }

    /// <summary>Once per frame, after camera scrolling: pick and apply the cursor for the current pointer.</summary>
    private void UpdateContextCursor()
    {
        if(!cursorArtLoaded)LoadCursorArt();
        UpdateHoveredUnit(GetViewport().GetMousePosition());
        ApplyCursor(contextCursorsEnabled&&cursorArt.Count>0?ResolveBattleCursor(GetViewport().GetMousePosition()):"");
    }

    private void UpdateHoveredUnit(Vector2 mouse)
    {
        hoveredUnitId=-1;
        if(!running||sim.Finished||replayUi.Session!=null||mouse.X<0||mouse.X>=BattleRight||mouse.Y<0||mouse.Y>=BattleBottom||MinimapPanel.HasPoint(mouse))return;
        hoveredUnitId=PickBattleUnit(sim.Units.Where(u=>u.Alive&&CanView(u)),mouse)?.Id??-1;
    }

    private void ApplyCursor(string name)
    {
        if(name==activeCursor)return;
        activeCursor=name;
        if(name.Length==0||!cursorArt.TryGetValue(name,out var art))
            Input.SetCustomMouseCursor(null);
        else
            Input.SetCustomMouseCursor(art.Texture,Input.CursorShape.Arrow,art.Hotspot);
    }

    // The display server retains the active texture until the system cursor is restored.
    private void DisposeCursorArt()
    {
        ApplyCursor("");
        foreach(var (texture,_) in cursorArt.Values)texture.Dispose();
        cursorArt.Clear();
        cursorArtLoaded=false;
    }

    private static string ScrollCursor(Vector2 screenDirection)
    {
        // Screen Y grows downward; the atlas names compass directions as seen on screen.
        float angle=Mathf.RadToDeg(Mathf.Atan2(-screenDirection.Y,screenDirection.X));
        int sector=(int)MathF.Round(Mathf.PosMod(angle,360)/45)%8;
        return "scroll_"+new[]{"e","ne","n","nw","w","sw","s","se"}[sector];
    }

    /// <summary>Returns the atlas name for the pointer at <paramref name="mouse"/>, or "" for the system arrow.</summary>
    private string ResolveBattleCursor(Vector2 mouse)
    {
        if(!running||replayUi.Session!=null||mapEditor?.Visible==true||fieldManual.Visible||audioSettings.Visible||
            quitDialog.Visible||result.Visible)return "";
        if(sim.Finished||BattleSuspended)return "pointer";
        // Scrolling wins over every order: the camera is moving, not the army.
        if(rightButtonDragged)
        {
            var pull=mouse-rightButtonPressAt;
            return pull.LengthSquared()>4?ScrollCursor(camera.Zoom>0&&rightDragJoystick?pull:-pull):"pointer";
        }
        if(edgeScrollDirection!=Vector2.Zero)return ScrollCursor(-edgeScrollDirection);
        if(mouse.X<0||mouse.X>=BattleRight||mouse.Y<0||mouse.Y>=BattleBottom||MinimapPanel.HasPoint(mouse)||TopHudContains(mouse))
            return "pointer";
        if(placing.HasValue)return "pointer";
        if(buildingCursorMode!=BuildingCursorMode.None)return BuildingModeCursor(mouse);
        if(IsParticipantSpectator)return "pointer";

        var hostile=PickBattleUnit(sim.Units.Where(u=>u.Alive&&sim.AreHostile(LocalOwner,u.Team)&&CanView(u)),mouse);
        var troops=selected.Select(id=>sim.Get(id)).Where(u=>u is {Alive:true}&&u.Team==LocalOwner&&!u.Building).Cast<Unit>().ToArray();
        bool forceFire=Input.IsKeyPressed(Key.Ctrl)||Input.IsKeyPressed(Key.Meta);
        bool forceMove=Input.IsKeyPressed(Key.Alt)&&troops.Length>0;

        if(groundTarget==GroundTarget.Patrol)return "attack_move";
        if(groundTarget==GroundTarget.Attack)return hostile!=null&&troops.Any(u=>u.Armed)?"attack":"attack_move";
        if(groundTarget==GroundTarget.Move)return GroundMoveCursor(mouse,troops);
        if(troops.Length==0)
        {
            var building=SelectedBuilding();
            var own=PickBattleUnit(sim.Units.Where(u=>u.Alive&&u.Team==LocalOwner),mouse);
            if(own!=null)return "select";
            if(building!=null&&building.Ready&&IsProductionBuilding(building))return "rally";
            return "pointer";
        }
        if(forceMove)return GroundMoveCursor(mouse,troops,"force_move");
        // Ctrl/Cmd targets a hostile even where the viewer cannot currently see it.
        if(forceFire&&troops.Any(u=>u.Armed)&&PickBattleUnit(sim.Units.Where(u=>u.Alive&&sim.AreHostile(LocalOwner,u.Team)),mouse)!=null)
            return "force_fire";
        if(forceFire&&troops.Any(sim.CanAttackBridge)&&BridgeAtScreen(mouse) is {Intact:true})return "force_fire";
        // Revision 30: Ctrl/Cmd on an own or allied unit outside the selection fires on it; on open ground it is a
        // ground attack, which only siege units can carry out. Offices keep their own order below.
        if(forceFire&&sim.Rules.FocusedAttack)
        {
            if(PickBattleUnit(sim.Units.Where(u=>u.Alive&&!selected.Contains(u.Id)&&CanView(u)),mouse)!=null)return troops.Any(u=>u.Armed)?"force_fire":"nomove";
            if(PickOffice(mouse)==null)
            {
                var ground=SurfaceUnproject(mouse);
                return troops.Any(u=>sim.CanAttackGround(u,ground))?"force_fire":"nomove";
            }
        }
        if(troops.Any(u=>u.Kind==Kind.Engineer)&&EngineerTargetAt(mouse) is {} engineerTarget)return engineerTarget.Repair?"repair":"capture";
        if(hostile!=null)return troops.Any(u=>u.Armed)?"attack":"nomove";
        var ownUnit=PickBattleUnit(sim.Units.Where(u=>u.Alive&&u.Team==LocalOwner),mouse);
        if(ownUnit!=null)
        {
            if(ownUnit.Kind==Kind.Lifter&&!selected.Contains(ownUnit.Id)&&troops.Any(u=>u.Kind is Kind.Infantry or Kind.Rocket))return "enter";
            if(!selected.Contains(ownUnit.Id)||troops.Length>1)return "select";
            return ownUnit.Kind is Kind.Artillery or Kind.Atlas?"deploy":"select";
        }
        if(PickOffice(mouse) is {} office)
        {
            if(office.Owner is >=0&&sim.AreHostile(LocalOwner,office.Owner.Value))return troops.Any(u=>u.Armed)?"attack":"nomove";
            return troops.Any(u=>u.Kind is Kind.Infantry or Kind.Rocket)?"enter":troops.Any(u=>u.Armed)?"attack":"nomove";
        }
        var point=SurfaceUnproject(mouse);
        if(troops.Any(u=>u.Kind==Kind.Harvester)&&sim.Ores.Any(o=>ViewerExplored(o.Position)&&
            (o.FieldRadius>0?point.DistanceTo(o.Position)<=o.FieldRadius:Project(o.Position).DistanceTo(mouse)<25*camera.Zoom)))
            return "harvest";
        if(RelayHit(mouse)&&troops.Any(u=>u.Kind is Kind.Infantry or Kind.Rocket))return "capture";
        return GroundMoveCursor(mouse,troops);
    }

    // Unexplored ground stays a legal-looking move, exactly like the order it predicts: the unit plans once
    // it can see the way. Known blocked ground under a pure ground selection shows the no-go sign.
    private string GroundMoveCursor(Vector2 mouse,Unit[] troops,string allowed="move")
    {
        var point=SurfaceUnproject(mouse);
        if(!sim.InAirBounds(point))return "nomove";
        if(troops.Length==0||troops.Any(u=>u.Airborne||u.Seaborne)||!ViewerExplored(point))return allowed;
        return sim.Walkable(Simulation.Cell(point))?allowed:"nomove";
    }
}
