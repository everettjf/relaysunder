// ReviewInterfaceAudit.cs — 检查回放审阅面板的布局与状态。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditReviewInterface、CheckReviewPanel。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
namespace SignalFront;

// 本分文件负责：检查回放审阅面板的布局与状态；与同名 partial 类型共享状态。
public partial class Main
{
    // Isolated files populate real UI paths. Never overwrite a player's recording or save.
    private async Task AuditReviewInterface(Func<string,Task> capture)
    {
        string directory=Path.Combine(Path.GetTempPath(),"ra7-review-ui-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            SetProcess(false);model=RulesOnlyModel;running=true;paused=true;
            menu.Visible=false;UpdateAiDiagnostics();ToggleAiMonitor();
            await capture("review-ai-rules");aiPanel.Visible=false;
            ShowMenu();_Process(0);
            string savePath=Path.Combine(directory,"save.json");
            RefreshSaveEntry(savePath);await capture("review-save-absent");
            SaveGame.WriteAtomic(savePath,sim.Snapshot(RulesOnlyModel,true,1));
            RefreshSaveEntry(savePath);await capture("review-save-valid");
            SaveGame.WriteAtomic(savePath,sim.Snapshot(RulesOnlyModel,true,1));
            File.WriteAllText(savePath,"invalid fixture");
            RefreshSaveEntry(savePath);await capture("review-save-backup");
            RefreshSaveEntry();

            string replayDirectory=Path.Combine(directory,"replays");Directory.CreateDirectory(replayDirectory);
            var log=new ReplayLog{MapIndex=0,Model=RulesOnlyModel,FinalTicks=3600,Hashes=new(){(30,1),(60,2)}};
            ShowReplayBrowser(replayDirectory);await capture("review-replays-empty");
            for(int i=0;i<10;i++)ReplayIO.Save(log,Path.Combine(replayDirectory,$"recording-{i}.json"));
            ShowReplayBrowser(replayDirectory);CheckReviewPanel(replayBrowserBox);
            await capture("review-replays-full");replayBrowser.Visible=false;

            string older=Path.Combine(replayDirectory,"recording-0.json"),newer=Path.Combine(replayDirectory,"recording-1.json");
            log.Hashes[1]=(60,3);ReplayIO.Save(log,newer);
            ShowReplayDiff(older,newer);CheckReviewPanel((Control)replayDiffPanel.GetChild(0));
            await capture("review-replay-diff");
            if(replayDiffText.Size.X<500)throw new Exception("Replay diff body collapsed inside scroll container");
            replayDiffVisible=false;replayDiffPanel.Visible=false;
            replayComparison=ReplayComparison.Build(ReplayIO.Load(older),log,older,newer);
            replayComparisonText.Text=replayComparison.Summary();
            replayComparisonPath.Text=Loc.F("report: {0}","review-fixture.json");
            replayComparisonVisible=true;replayComparisonPanel.Visible=true;ApplyResponsiveLayout();
            CheckReviewPanel((Control)replayComparisonPanel.GetChild(0));
            await capture("review-replay-comparison");
            if(replayComparisonText.Size.X<500)throw new Exception("Replay comparison body collapsed inside scroll container");
            replayComparisonVisible=false;replayComparisonPanel.Visible=false;

            var bundle=new ReplayDiagnosticsBundle{Map=Maps.All[0].Name,Reason="UI review fixture",GeneratedUtc="2026-09-12",
                DivergentTick=60,ExpectedHash="0000000000000002",ActualHash="0000000000000003",RecordedTicks=3600,
                Teams=new[]{new ReplayDiagnosticsTeam{Faction="Bastion",Credits=1500,Alive=12},new ReplayDiagnosticsTeam{Faction="Veil",Credits=1200,Alive=10}}};
            string diagnostics=Path.Combine(directory,"diagnostics.json");File.WriteAllText(diagnostics,JsonSerializer.Serialize(bundle));
            ShowReplayDiagnostics(diagnostics);await capture("review-replay-diagnostics");
            int rowCount=replayDiagnosticsList.GetChildCount();ShowReplayDiagnostics(diagnostics);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(replayDiagnosticsList.GetChildCount()!=rowCount)throw new Exception("Diagnostics accumulated stale rows on reopen");
            replayDiagnosticsVisible=false;replayDiagnosticsPanel.Visible=false;

            replayUi.Session=new ReplaySession(log);BuildReplayOrderRows();replayOrdersPanel.Visible=true;ApplyResponsiveLayout();
            CheckReviewPanel((Control)replayOrdersPanel.GetChild(0));
            await capture("review-replay-orders-empty");
            for(int i=0;i<40;i++)log.Entries.Add(new ReplayEntry(i*30,1,"move",-1,10+i,12,"UI fixture",false));
            BuildReplayOrderRows();await capture("review-replay-orders");
            if(replayOrderRows.Count!=40||replayOrdersScroll.GetVScrollBar().MaxValue<=replayOrdersScroll.Size.Y)
                throw new Exception("Recorded orders did not populate a scrollable list");
            replayOrdersPanel.Visible=false;replayUi.Session=null;

            // Tight viewport catches fixed-layout collisions that a 4K screenshot alone can hide.
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);DisplayServer.WindowSetSize(new(1280,800));
            await ToSignal(GetTree().CreateTimer(.5),SceneTreeTimer.SignalName.Timeout);
            ShowReplayBrowser(replayDirectory);CheckReviewPanel(replayBrowserBox);
            await capture("review-replays-1280");replayBrowser.Visible=false;
            GD.Print("REVIEW_UI_RENDER_OK: save states, full/empty replay browser, rules monitor, diff, comparison, diagnostics reopen, orders and minimum viewport; temporary files only");
        }
        finally{Directory.Delete(directory,true);}
    }
    private void CheckReviewPanel(Control panel)
    {
        if(!new Rect2(Vector2.Zero,ScreenSize).Encloses(panel.GetGlobalRect()))throw new Exception("Review panel escapes viewport");
        var controls=panel.GetChildren().OfType<Control>().Where(c=>c.Visible).ToArray();
        foreach(var control in controls)
            if(!new Rect2(Vector2.Zero,panel.Size).Encloses(new Rect2(control.Position,control.Size)))
                throw new Exception($"Review control {control.Name} escapes panel");
        var buttons=controls.OfType<BaseButton>().ToArray();
        for(int a=0;a<buttons.Length;a++)for(int b=a+1;b<buttons.Length;b++)
            if(buttons[a].GetGlobalRect().Intersects(buttons[b].GetGlobalRect()))
                throw new Exception($"Review buttons overlap: {buttons[a].Name} and {buttons[b].Name}");
        // Since the dark-UI unification, Muted is the ordinary secondary text on dark panels, so the test is
        // legibility itself: every label needs WCAG AA contrast (4.5:1) against the panel's own surface.
        var surface=panel.GetThemeStylebox("panel") is StyleBoxFlat flat?flat.BgColor:new Color(UiPalette.Surface);
        static double Luminance(Color c){double Channel(float v)=>v<=.03928?v/12.92:Math.Pow((v+.055)/1.055,2.4);return .2126*Channel(c.R)+.7152*Channel(c.G)+.0722*Channel(c.B);}
        foreach(var label in controls.OfType<Label>())
        {
            var text=label.GetThemeColor("font_color");
            double a=Luminance(text),b=Luminance(surface),ratio=(Math.Max(a,b)+.05)/(Math.Min(a,b)+.05);
            if(ratio<4.5)throw new Exception($"Review panel text is not legible: \"{label.Text}\" #{text.ToHtml(false)} on #{surface.ToHtml(false)} is {ratio:F2}:1");
        }
    }
}
