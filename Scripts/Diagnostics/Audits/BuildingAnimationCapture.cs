// BuildingAnimationCapture.cs — 原生窗口中摆出电厂、矿厂卸矿、生产中的兵营、无人机坞、燃烧的建筑与施工中的建筑，隔帧截图并确认画面在动。
// 学习顺序：Scripts/Presentation/Rendering/BuildingAnimation.cs → 当前诊断。
// 使用方式：--building-animation-capture [--capture-dir=.build-cache/building-animation]；需要原生渲染窗口，只写截图目录。
// 阅读入口：AuditBuildingAnimationCapture。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：建筑动画的原生截图；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditBuildingAnimationCapture()
    {
        int exit=0;
        try
        {
            pauseWhenUnfocused=false;
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);DisplayServer.WindowSetSize(new(1440,900));
            StartMatch(modernControls:true);
            sim.ComputerEnabled=false;
            async Task Frames(int count=1){for(int i=0;i<count;i++){QueueRedraw();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}}
            var home=sim.Base(LocalOwner).Position;
            var plant=sim.Spawn(LocalOwner,Kind.PowerPlant,home+new Vector2(-4,4));
            var refinery=sim.Spawn(LocalOwner,Kind.Refinery,home+new Vector2(0,5));
            var barracks=sim.Spawn(LocalOwner,Kind.Barracks,home+new Vector2(4,4));
            var bay=sim.Spawn(LocalOwner,Kind.DroneBay,home+new Vector2(4,-1));
            var burning=sim.Spawn(LocalOwner,Kind.Barracks,home+new Vector2(-4,-1));burning.Hp=burning.MaxHp*.25f;
            var rising=sim.Spawn(LocalOwner,Kind.PowerPlant,home+new Vector2(0,9));rising.Construction=Content.Get(Kind.PowerPlant).Seconds*.5f;
            var harvester=sim.Spawn(LocalOwner,Kind.Harvester,refinery.Position+new Vector2(1.2f,.6f));
            sim.Teams[LocalOwner].Credits=5000;
            sim.Enqueue(LocalOwner,Kind.Infantry,barracks.Id,out _);
            sim.RefreshVision();
            camera.Offset+=battleCenter-Project(home+new Vector2(0,3));ClampBattleCamera();
            await Frames(6);
            if(flameLoop==null||steamLoop==null)throw new Exception("Ambient loops did not load; import Assets/Effects/flame-v1.png and steam-v1.png");
            harvester.LastVisualDeliveryAt=sim.Time;
            await Frames(10);
            var first=GetViewport().GetTexture().GetImage();first.Convert(Image.Format.Rgba8);
            SaveEffectShot(first,"building-animation-a");
            float start=sim.Time;while(sim.Time-start<.35f)await Frames();
            var second=GetViewport().GetTexture().GetImage();second.Convert(Image.Format.Rgba8);
            SaveEffectShot(second,"building-animation-b");
            // The structures stand still and the camera does not move, so any change between the frames is animation.
            int changed=0;
            foreach(var unit in new[]{plant,refinery,bay,burning})
            {
                var center=(Vector2I)(GetViewport().GetFinalTransform()*(SurfacePoint(unit.Position)+new Vector2(0,-40)*camera.Zoom));
                bool moved=false;
                for(int x=-40;x<=40&&!moved;x+=4)for(int y=-40;y<=40&&!moved;y+=4)
                {
                    var p=center+new Vector2I(x,y);
                    if(p.X<0||p.Y<0||p.X>=first.GetWidth()||p.Y>=first.GetHeight())continue;
                    var a=first.GetPixelv(p);var b=second.GetPixelv(p);
                    moved=Mathf.Abs(a.R-b.R)+Mathf.Abs(a.G-b.G)+Mathf.Abs(a.B-b.B)>.08f;
                }
                if(moved)changed++;
            }
            if(changed<3)throw new Exception($"Only {changed} of four animated structures changed between frames");
            GD.Print($"BUILDING_ANIMATION_OK: {changed} of 4 structures animated (reactor pulse and steam, refinery belt and delivery, pad lights, flames); buildup and harvester delivery captured");
        }
        catch(Exception error){GD.PrintErr("BUILDING_ANIMATION_FAILED "+error);exit=1;}
        GetTree().Quit(exit);
    }
}
