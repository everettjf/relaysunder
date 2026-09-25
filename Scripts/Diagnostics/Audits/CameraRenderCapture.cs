// CameraRenderCapture.cs — 为镜头审计等待并保存已绘制的帧。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：CaptureCameraFrame。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SignalFront;

// 本分文件负责：为镜头审计等待并保存已绘制的帧；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task CaptureCameraFrame(string name,bool pointDefense,bool naval,bool cruise,bool nativeResolution)
    {
                UpdateEconomyUI();
                QueueRedraw();
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(pointDefense)
                {
                    var buildScroll=(ScrollContainer)buildList.GetParent();buildScroll.ScrollVertical=(int)buildScroll.GetVScrollBar().MaxValue;QueueRedraw();
                }
                if(naval||cruise||OS.GetCmdlineUserArgs().Contains("--interceptor-render"))
                {
                    var recruitScroll=(ScrollContainer)trainButtons[Content.Troops.Last()].GetParent().GetParent();
                    recruitScroll.ScrollVertical=(int)recruitScroll.GetVScrollBar().MaxValue;QueueRedraw();
                }
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(naval||cruise||OS.GetCmdlineUserArgs().Contains("--interceptor-render"))
                {
                    var last=trainButtons[Content.Troops.Last()];var clip=((Control)last.GetParent().GetParent()).GetGlobalRect();
                    if(!clip.Encloses(last.GetGlobalRect()))throw new Exception("Final recruit row is not fully visible in rendered capture");
                }
                if(pointDefense&&!((Control)buildList.GetParent()).GetGlobalRect().Encloses(buildButtons[Kind.Aegis].GetGlobalRect()))throw new Exception("Aegis build row is clipped");
                if(OS.GetCmdlineUserArgs().Contains("--expanded-map-render")||OS.GetCmdlineUserArgs().Contains("--mining-traffic-render")||OS.GetCmdlineUserArgs().Contains("--expansion-recovery-render"))
                {
                    // A capture resumed from FramePostDraw can precede the next queued
                    // canvas update. Advance full frames after changing maps/cameras.
                    for(int settle=0;settle<3;settle++)
                    {
                        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);QueueRedraw();
                        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    }
                    GD.Print($"EXPANDED_VIEW {name} center={Unproject(battleCenter)} coreScreen={Project(sim.Base(0).Position)}");
                }
                using var frame=GetViewport().GetTexture().GetImage();
                if(frame==null||frame.IsEmpty())throw new Exception("Renderer returned no image");
                if(nativeResolution)
                {
                    var pixels=GetWindow().Size;
                    var expected=(Vector2)pixels;
                    GD.Print($"NATIVE_PIXELS window={pixels} render={frame.GetSize()} expectedContent={expected}");
                    if(((Vector2)frame.GetSize()).DistanceTo(expected)>2)throw new Exception("Render does not fill native window resolution");
                }
                var outputArg=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--capture-dir=",StringComparison.Ordinal));
                var directory=outputArg==null?ProjectSettings.GlobalizePath("res://.build-cache"):System.IO.Path.GetFullPath(outputArg["--capture-dir=".Length..]);
                System.IO.Directory.CreateDirectory(directory);
                var path=System.IO.Path.Combine(directory,name+".png");
                if(frame.SavePng(path)!=Error.Ok)throw new Exception("Could not save rendered frame");
                GD.Print($"CAMERA_FRAME {name} zoom={camera.Zoom:F3} size={frame.GetSize()}");
    }
}
