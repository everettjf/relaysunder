// BridgeCapture.cs — 原生窗口中在有桥的地图上用真实输入攻击并修复一座桥，截取完好、断桥与重建三个状态。
// 学习顺序：Scripts/Simulation/Bridges.cs → Scripts/Presentation/Battle/World/BridgeView.cs → 当前诊断。
// 使用方式：--bridge-capture [--capture-dir=.build-cache/bridge]；需要原生渲染窗口，只写截图目录。
// 阅读入口：AuditBridgeCapture。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：桥梁的原生截图与输入检查；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditBridgeCapture()
    {
        int exit=0;
        try
        {
            pauseWhenUnfocused=false;
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);DisplayServer.WindowSetSize(new(1440,900));
            // The first shipped map that the bridge rules give a bridge to.
            int map=Enumerable.Range(0,Maps.All.Length).First(i=>{var probe=new Simulation(i){ModernControls=true};probe.Tick(1f/30);return probe.Bridges.Count>0;});
            mapChoice.Select(map);
            StartMatch(modernControls:true);
            sim.ComputerEnabled=false;
            async Task Frames(int count=1){for(int i=0;i<count;i++){QueueRedraw();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}}
            while(sim.Time<.3f)await Frames();
            if(sim.Bridges.Count==0)throw new Exception("The bridged map placed no bridge in a native match");
            var bridge=sim.Bridges[0];
            for(int x=-9;x<=9;x++)for(int y=-9;y<=9;y++)
                sim.Explored[LocalOwner,Math.Clamp((int)bridge.Center.X+x,0,sim.Width-1),Math.Clamp((int)bridge.Center.Y+y,0,sim.Height-1)]=true;
            var along=bridge.Horizontal?Vector2.Right:Vector2.Down;
            var tank=sim.Spawn(LocalOwner,Kind.Tank,(Vector2)bridge.EndA-along*2);
            var engineer=sim.Spawn(LocalOwner,Kind.Engineer,(Vector2)bridge.EndA-along*1.2f+(bridge.Horizontal?Vector2.Down:Vector2.Right));
            sim.RefreshVision();
            camera.Offset+=battleCenter-Project(bridge.Center);ClampBattleCamera();
            await Frames(6);
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"bridge-intact");
            Vector2 W(Vector2 viewport)=>GetViewport().GetFinalTransform()*viewport;
            var deckPoint=SurfacePoint(bridge.Deck[bridge.Deck.Length/2]);
            async Task RightClick(Vector2 point,bool ctrl)
            {
                var at=W(point);Input.WarpMouse(at);await Frames();
                Input.ParseInputEvent(new InputEventMouseButton{Position=at,GlobalPosition=at,ButtonIndex=MouseButton.Right,ButtonMask=MouseButtonMask.Right,Pressed=true,CtrlPressed=ctrl});
                await Frames();
                Input.ParseInputEvent(new InputEventMouseButton{Position=at,GlobalPosition=at,ButtonIndex=MouseButton.Right,Pressed=false,CtrlPressed=ctrl});
                await Frames(3);
            }
            selected.Clear();selected.Add(tank.Id);
            await RightClick(deckPoint,ctrl:true);
            if(!sim.BridgeAttacks.ContainsKey(tank.Id))throw new Exception("Ctrl+right-click on the deck did not order the tank to fire on the bridge: "+lastEvent);
            // Shorten the wait: the rule test already measures a full demolition.
            bridge.Hp=Math.Min(bridge.Hp,60);
            float sent=sim.Time;
            while(bridge.Intact&&sim.Time-sent<12)await Frames();
            if(bridge.Intact)throw new Exception("The ordered tank did not bring the bridge down");
            await Frames(8);
            if(!announcerCaption.Visible||announcerCaption.Text!=Loc.T("Bridge destroyed"))throw new Exception("The announcer did not report the fallen bridge: "+announcerCaption.Text);
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"bridge-fallen");
            selected.Clear();selected.Add(engineer.Id);
            await RightClick(deckPoint,ctrl:false);
            sent=sim.Time;
            while(!bridge.Intact&&sim.Time-sent<15)await Frames();
            if(!bridge.Intact)throw new Exception("A right-clicked engineer did not rebuild the bridge: "+lastEvent);
            await Frames(6);
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"bridge-rebuilt");
            GD.Print($"BRIDGE_CAPTURE_OK: {Maps.All[map].Name} bridge {bridge.EndA}->{bridge.EndB} fired on with Ctrl+right-click, fell and was rebuilt by an engineer");
        }
        catch(Exception error){GD.PrintErr("BRIDGE_CAPTURE_FAILED "+error);exit=1;}
        GetTree().Quit(exit);
    }
}
