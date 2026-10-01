// Ra2ParityAudit.cs — 以真实输入事件逐项检查红警式常用操作：单击即生效、点到可见部位即选中、命令立即开始执行。
// 学习顺序：Scripts/Presentation/Input/MainInput.cs → Scripts/Presentation/Battle/Commands/BattleOrders.cs → 当前诊断。
// 使用方式：--ra2-parity-audit，需要原生窗口；在快速遭遇战中经 Input.ParseInputEvent 发送鼠标与键盘事件，逐项打印 PARITY 结果，任何失败以非零码退出。
// 阅读入口：AuditRa2Parity。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：真实输入的红警式操作对照；与同名 partial 类型共享状态。
public partial class Main
{
    // Screen offset (unzoomed art pixels) of a point along a tank's drawn heading, for clicking its nose or tail.
    private Vector2 TankArtPointScreen(Unit unit,float forward)
    {
        var heading=VisualFacing(unit).Normalized();
        return new Vector2((heading.X-heading.Y)*forward*.71f,(heading.X+heading.Y)*forward*.71f*.57f-6);
    }
    private async Task AuditRa2Parity()
    {
        int failures=0;
        try
        {
            pauseWhenUnfocused=false;
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);DisplayServer.WindowSetSize(new(1440,900));
            StartMatch(modernControls:true);
            sim.ComputerEnabled=false;
            async Task Frames(int count=1){for(int i=0;i<count;i++){QueueRedraw();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}}
            void Check(bool ok,string name,string detail=""){GD.Print((ok?"PARITY_PASS ":"PARITY_FAIL ")+name+(detail.Length>0?" / "+detail:""));if(!ok)failures++;}
            // Events enter as the OS delivers them, in window pixels; the battlefield is laid out in viewport pixels.
            Vector2 W(Vector2 viewportPoint)=>GetViewport().GetFinalTransform()*viewportPoint;
            void Mouse(Vector2 at,MouseButton button,bool pressed,bool shift=false,bool ctrl=false,bool alt=false,int clicks=1)
            {
                at=W(at);
                Input.ParseInputEvent(new InputEventMouseButton{Position=at,GlobalPosition=at,ButtonIndex=button,Pressed=pressed,ShiftPressed=shift,CtrlPressed=ctrl,AltPressed=alt,DoubleClick=clicks>1,
                    ButtonMask=pressed?(button==MouseButton.Left?MouseButtonMask.Left:MouseButtonMask.Right):0});
            }
            async Task Click(Vector2 at,MouseButton button=MouseButton.Left,bool shift=false,bool ctrl=false,bool alt=false)
            {
                Input.WarpMouse(W(at));Input.ParseInputEvent(new InputEventMouseMotion{Position=W(at),GlobalPosition=W(at)});await Frames();
                Mouse(at,button,true,shift,ctrl,alt);await Frames();
                // Hand jitter between press and release, as a real click has.
                var jitter=at+new Vector2(3,2);
                Input.ParseInputEvent(new InputEventMouseMotion{Position=W(jitter),GlobalPosition=W(jitter),Relative=new(3,2),ButtonMask=button==MouseButton.Left?MouseButtonMask.Left:MouseButtonMask.Right});
                Mouse(jitter,button,false,shift,ctrl,alt);await Frames(2);
            }
            async Task Press(Key key,bool ctrl=false)
            {
                Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true,CtrlPressed=ctrl,MetaPressed=ctrl});await Frames();
                Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
            }
            await Frames(8);
            var core=sim.Base(LocalOwner);var home=core.Position;
            var enemyTeam=Enumerable.Range(0,sim.Teams.Length).First(i=>i!=LocalOwner&&sim.AreHostile(LocalOwner,i));
            var rifle=sim.Spawn(LocalOwner,Kind.Infantry,home+new Vector2(-1,5));
            var rifle2=sim.Spawn(LocalOwner,Kind.Infantry,home+new Vector2(0,6));
            var tank=sim.Spawn(LocalOwner,Kind.Tank,home+new Vector2(4,4));
            var tank2=sim.Spawn(LocalOwner,Kind.Tank,home+new Vector2(6,4));
            var barracks=sim.Spawn(LocalOwner,Kind.Barracks,home+new Vector2(-4,1));
            var enemy=sim.Spawn(enemyTeam,Kind.Tank,home+new Vector2(9,7));enemy.Cooldown=1000;enemy.Hp=enemy.MaxHp*5;
            sim.Teams[LocalOwner].Credits=8000;sim.RefreshVision();
            camera.Zoom=1.3f;camera.Offset+=battleCenter-Project(home+new Vector2(3,4));ClampBattleCamera();
            await Frames(6);
            var ground=home+new Vector2(-6,9);

            // 1. One click on a soldier's body (not only its feet) selects it.
            selection.ClearTargets();
            var rifleBody=UnitScreen(rifle)+new Vector2(0,-16)*camera.Zoom;
            await Click(rifleBody);
            Check(selected.SetEquals(new[]{rifle.Id}),"click on a soldier's upper body selects it",$"selected={string.Join(",",selected)}");
            // 2. One click on a tank's turret selects it.
            selection.ClearTargets();
            await Click(UnitScreen(tank)+new Vector2(0,-14)*camera.Zoom);
            Check(selected.SetEquals(new[]{tank.Id}),"click on a tank's turret selects it",$"selected={string.Join(",",selected)}");
            // 3. A left click on empty ground drops the selection.
            await Click(Project(ground));
            Check(selected.Count==0,"left click on empty ground deselects",$"selected={selected.Count}");
            // 4. Band box selects everything inside.
            var a=UnitScreen(rifle)+new Vector2(-40,-50);var b=UnitScreen(rifle2)+new Vector2(40,30);
            Input.WarpMouse(W(a));Mouse(a,MouseButton.Left,true);await Frames();
            Input.ParseInputEvent(new InputEventMouseMotion{Position=W(b),GlobalPosition=W(b),Relative=W(b)-W(a),ButtonMask=MouseButtonMask.Left});await Frames();
            Mouse(b,MouseButton.Left,false);await Frames(2);
            Check(selected.Contains(rifle.Id)&&selected.Contains(rifle2.Id),"band box selects soldiers",$"selected={string.Join(",",selected)}");
            // 5. One right click moves the selection at once.
            var start=rifle.Position;
            await Click(Project(ground),MouseButton.Right);await Frames(10);
            Check(rifle.Action=="move"&&rifle.Position.DistanceTo(start)>.05f,"one right click moves soldiers immediately",$"action={rifle.Action} moved={rifle.Position.DistanceTo(start):F2}");
            // 6. Right click on a visible enemy attacks it.
            selection.ClearTargets();selected.Add(tank.Id);selected.Add(tank2.Id);
            await Click(UnitScreen(enemy)+new Vector2(0,-10)*camera.Zoom,MouseButton.Right);await Frames(3);
            Check(tank.Action=="attack"&&tank.Target==enemy.Id&&tank2.Target==enemy.Id,"right click on an enemy's body attacks it",$"action={tank.Action} target={tank.Target}");
            // 7. A then one left click attack-moves.
            await Press(Key.A);await Click(Project(home+new Vector2(10,2)));
            Check(tank.Action=="advance","A + click attack-moves",$"action={tank.Action}");
            // 8. Ctrl+1, deselect, 1 recalls.
            await Press(Key.Key1,ctrl:true);await Click(Project(ground));await Press(Key.Key1);
            Check(selected.Contains(tank.Id)&&selected.Contains(tank2.Id),"Ctrl+1 then 1 recalls the group",$"selected={string.Join(",",selected)}");
            // 9. Select a producer with one click, then one right click sets its rally point.
            selection.ClearTargets();
            await Click(UnitScreen(barracks)+new Vector2(0,-20)*camera.Zoom);
            Check(selected.SetEquals(new[]{barracks.Id}),"click on a building selects it",$"selected={string.Join(",",selected)}");
            var rally=home+new Vector2(-8,5);
            await Click(Project(rally),MouseButton.Right);
            Check(barracks.Rally.DistanceTo(rally)<1.5f,"right click with a producer selected sets its rally point",$"rally={barracks.Rally}");
            // 10. Harvester on ore.
            var harvester=sim.Units.FirstOrDefault(u=>u.Team==LocalOwner&&u.Kind==Kind.Harvester&&u.Alive);
            var ore=sim.Ores.Where(o=>o.Amount>0&&sim.IsExplored(LocalOwner,o.Position)).OrderBy(o=>o.Position.DistanceTo(home)).FirstOrDefault();
            if(harvester!=null&&ore!=null)
            {
                camera.Offset+=battleCenter-Project(ore.Position);ClampBattleCamera();await Frames(3);
                selection.ClearTargets();selected.Add(harvester.Id);
                await Click(Project(ore.Position),MouseButton.Right);
                Check(harvester.Action=="harvest"&&harvester.Target==ore.Id,"right click on ore sends the harvester",$"action={harvester.Action} target={harvester.Target} ore={ore.Id}");
                camera.Offset+=battleCenter-Project(home+new Vector2(3,4));ClampBattleCamera();await Frames(3);
            }
            // 11. Double click selects the same type on screen.
            selection.ClearTargets();
            var tankPoint=UnitScreen(tank2)+new Vector2(0,-8)*camera.Zoom;
            Input.WarpMouse(W(tankPoint));
            Mouse(tankPoint,MouseButton.Left,true);Mouse(tankPoint,MouseButton.Left,false);await Frames();
            Mouse(tankPoint,MouseButton.Left,true,clicks:2);Mouse(tankPoint,MouseButton.Left,false);await Frames(2);
            Check(selected.Contains(tank.Id)&&selected.Contains(tank2.Id),"double click selects every tank on screen",$"selected={string.Join(",",selected)}");
            // 12. Shift + right click queues a waypoint.
            selection.ClearTargets();selected.Add(tank2.Id);
            await Click(Project(home+new Vector2(8,10)),MouseButton.Right);
            await Click(Project(home+new Vector2(4,12)),MouseButton.Right,shift:true);
            Check(tank2.Orders.Count==1,"Shift + right click queues a second leg",$"queued={tank2.Orders.Count}");
            // 13. One click on a recruit card queues a unit.
            SelectCatalog(CatalogSection.Infantry);await Frames(3);
            var card=trainButtons[Kind.Infantry];int queued=barracks.Queue.Count;
            var cardPoint=card.GetGlobalRect().GetCenter();
            await Click(cardPoint);
            Check(barracks.Queue.Count==queued+1,"one click on a recruit card queues it",$"queue={barracks.Queue.Count}");
            // 13b. Rapid clicking a recruit card (the second press arrives as a double click) queues one per press.
            queued=barracks.Queue.Count;
            Input.WarpMouse(W(cardPoint));
            Mouse(cardPoint,MouseButton.Left,true);Mouse(cardPoint,MouseButton.Left,false);await Frames();
            Mouse(cardPoint,MouseButton.Left,true,clicks:2);Mouse(cardPoint,MouseButton.Left,false);await Frames(2);
            Check(barracks.Queue.Count==queued+2,"rapid double click on a recruit card queues two",$"queue {queued}->{barracks.Queue.Count}");
            // 14. One click on a build card starts building it in the sidebar.
            SelectCatalog(CatalogSection.Structures);await Frames(3);
            bool wasSidebar=buildReadyThenPlace;buildReadyThenPlace=true;
            await Click(buildButtons[Kind.PowerPlant].GetGlobalRect().GetCenter());
            Check(sim.Teams[LocalOwner].LaneKind[0]==(int)Kind.PowerPlant,"one click on a build card starts construction",$"lane={sim.Teams[LocalOwner].LaneKind[0]} event={lastEvent}");
            buildReadyThenPlace=wasSidebar;
            // 16. Edges of the visible sprite count, at the far and the normal view: helmet, shoulder, tank nose and tail.
            foreach(float zoom in new[]{.8f,1.3f})
            {
                camera.Zoom=zoom;camera.Offset+=battleCenter-Project(home+new Vector2(3,4));ClampBattleCamera();await Frames(3);
                foreach(var (unit,offset,label) in new[]{(rifle2,new Vector2(0,-20),"soldier helmet"),(rifle2,new Vector2(7,-12),"soldier shoulder"),
                    (tank,TankArtPointScreen(tank,22),"tank nose"),(tank,TankArtPointScreen(tank,-20),"tank tail")})
                {
                    selection.ClearTargets();
                    // Separate clicks: two on one unit inside 400 ms are a double click (select the whole type).
                    await ToSignal(GetTree().CreateTimer(.45),SceneTreeTimer.SignalName.Timeout);
                    await Click(UnitScreen(unit)+offset*zoom);
                    Check(selected.SetEquals(new[]{unit.Id}),$"click on the {label} selects it at zoom {zoom}",$"selected={string.Join(",",selected)} offset={offset*zoom}");
                }
            }
            camera.Zoom=1.3f;camera.Offset+=battleCenter-Project(home+new Vector2(3,4));ClampBattleCamera();await Frames(3);
            // 15. The first right click after the window regains focus still orders (no focus-eating click).
            selection.ClearTargets();selected.Add(tank.Id);
            GetWindow().GrabFocus();await Frames(2);
            start=tank.Position;int revision=tank.Revision;
            await Click(Project(home+new Vector2(2,10)),MouseButton.Right);
            Check(tank.Revision!=revision,"the first right click after focus orders",$"revision {revision}->{tank.Revision}");
        }
        catch(Exception error){GD.PrintErr("PARITY_FAILED "+error);failures++;}
        GD.Print(failures==0?"RA2_PARITY_OK":"RA2_PARITY_FAILURES "+failures);
        GetTree().Quit(failures==0?0:1);
    }
}
