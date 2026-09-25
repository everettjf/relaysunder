// WorldAtlasUiAudit.cs — 检查世界图集在大厅与实景中的展示。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditWorldAtlasUi。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：检查世界图集在大厅与实景中的展示；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditWorldAtlasUi()
    {
        try
        {
            SetProcess(false);GetWindow().GrabFocus();
            var output=ProjectSettings.GlobalizePath("res://.build-cache/world-atlas");Directory.CreateDirectory(output);
            for(int index=WorldAtlas.FirstIndex;index<Maps.All.Length;index++)
            {
                var map=Maps.All[index];running=false;ui.Visible=true;ShowMenu();ShowMapPicker();
                mapPickerRows[index].EmitSignal(Button.SignalName.Pressed);
                if(pickerPreview.Map!=map||!mapPickerRows[index].Visible)throw new Exception("Atlas map absent from picker: "+map.Name);
                SetPickerMode(1);MapPickerConfirm();
                if(map.Players>2)
                {
                    if(!participantLobby.Visible||participantCount.Selected+2!=map.Players||participantBattlefield.Selected!=index-WorldAtlas.FirstIndex+5)
                        throw new Exception("Map confirmation did not select its multiplayer layout: "+map.Name);
                }
                else
                {participantCount.Select(0);RefreshParticipantRows();participantBattlefield.Select(index-WorldAtlas.FirstIndex+5);}
                var players=ReadParticipantLobby();
                participantLobby.Hide();ui.Visible=false;menu.Visible=false;sidebar.Visible=false;mapPicker.Visible=false;
                SetStartingFunds(5000);StartParticipantMatch(players);sim.ComputerEnabled=false;
                ui.Visible=false;menu.Visible=false;sidebar.Visible=false;mapPicker.Visible=false;
                foreach(var seat in players.Players)
                {
                    var shown=ParticipantBattlefield.StartForMap(players.Players.Count,seat.SpawnSlot,players.Battlefield,true);
                    if(sim.Base(seat.Id).Position!=shown)throw new Exception("Lobby start disagrees with match");
                }
                for(int owner=0;owner<sim.Teams.Length;owner++)for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
                    sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;
                running=true;paused=true;terrainComparisonCapture=true;selected.Clear();
                terrainGeometry.Invalidate();RefreshTerrainStyle();
                var anchors=new List<(string Name,Vector2 Position)>{("city",ScenicAnchor(map,2)),("center",map.Relay!.Value)};
                var hill=map.Plateaus!.OrderByDescending(p=>p.Level).First();anchors.Add(("highland",new(hill.X+hill.Width/2f,hill.Y)));
                var samples=new List<double>();metrics.measureDrawSubmission=true;
                foreach(var (name,anchor) in anchors)
                {
                    camera.Zoom=.9f;
                    camera.Offset=ScreenSize*.5f-BattleCameraTransform.Project(anchor,ViewportOrigin())*camera.Zoom;
                    for(int frame=0;frame<12;frame++)
                    {
                        double before=metrics.drawSubmissionMilliseconds;
                        QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                        if(frame>=3)samples.Add(metrics.drawSubmissionMilliseconds-before);
                    }
                    // This regression protects terrain culling when far from the original screen origin.
                    if(!terrainView.HasPoint(BattleCameraTransform.Project(anchor,ViewportOrigin())))throw new Exception("Camera culled the visible world anchor");
                    using var image=GetViewport().GetTexture().GetImage();
                    if(image.SavePng(Path.Combine(output,$"{index:D2}-{name}.png"))!=Error.Ok)throw new IOException("Atlas audit capture failed");
                }
                samples.Sort();
                GD.Print($"ATLAS_DRAW_PHASES {index} terrain={drawAdditionalPhaseMilliseconds.Y:F2} economy={drawAdditionalPhaseMilliseconds.Z:F2} water={metrics.drawPhaseMilliseconds.X:F2} units={metrics.drawPhaseMilliseconds.Y:F2} fogEffects={metrics.drawPhaseMilliseconds.Z:F2} labels={metrics.drawPhaseMilliseconds.W:F2} waterDetail={waterPhaseCosts}");
                GD.Print($"ATLAS_UI_MAP_OK {index} {map.Name} owners={players.Players.Count} drawMedianMs={samples[samples.Count/2]:F2} drawP95Ms={samples[(int)(samples.Count*.95)]:F2}");
            }
            GD.Print($"WORLD_ATLAS_UI_OK {WorldAtlas.Briefs.Length} map selections, multiplayer configurations, cameras and {WorldAtlas.Briefs.Length*3} real battle views");QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr("WORLD_ATLAS_UI_FAILED "+e);QuitWithAudio(1);}
    }
}
