// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayComparisonPanel.cs — 显示两份录制的汇总比较。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupReplayComparisonPanel、CompareNewestReplays、CopyReplayComparison、ToggleReplayComparison。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;
namespace SignalFront;
// The comparison of two recordings, shown in game: the fastest way to see whether a model or rules change
// altered how a match was played, and to keep a written record of the answer.
public partial class Main
{
    private Control replayComparisonPanel=null!;
    private Label replayComparisonText=null!,replayComparisonPath=null!;
    private ReplayComparison? replayComparison;
    private bool replayComparisonVisible;

    private void SetupReplayComparisonPanel()
    {
        replayComparisonPanel=new ColorRect{Size=ScreenSize,Color=new Color(0,0,0,.6f),Visible=false,MouseFilter=Control.MouseFilterEnum.Ignore};
        ui.AddChild(replayComparisonPanel);
        var box=Panel(replayComparisonPanel,new(24,44),new(660,480),ink);
        MenuLabel(box,"REPLAY COMPARISON",new(16,10),new(400,24),16,cyan);
        MenuLabel(box,"Compares the two newest recordings: orders per minute, action mix, gaps and outcome.",new(16,34),new(620,18),11,muted);
        var scroll=new ScrollContainer{Position=new(16,58),Size=new(628,364),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        box.AddChild(scroll);
        replayComparisonText=new Label{CustomMinimumSize=new(610,0),SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,AutowrapMode=TextServer.AutowrapMode.WordSmart};
        replayComparisonText.AddThemeFontSizeOverride("font_size",11);
        scroll.AddChild(replayComparisonText);
        replayComparisonPath=MenuLabel(box,"",new(16,428),new(620,16),10,muted);
        ButtonAt(box,"Copy report",new(16,450),new(130,26),CopyReplayComparison);
        ButtonAt(box,"Open file",new(156,450),new(120,26),()=>{if(ReplayComparisonIO.Newest() is { } file)OS.ShellOpen("file://"+Uri.EscapeDataString(file));});
        ButtonAt(box,"Close  [J]",new(524,450),new(120,26),()=>{replayComparisonVisible=false;replayComparisonPanel.Visible=false;});
    }
    // Compares the two newest recordings, writes the report and shows it.
    public void CompareNewestReplays()
    {
        try
        {
            var directory=new DirectoryInfo(ReplayIO.Directory);
            var files=(directory.Exists?directory.GetFiles("*.json"):Array.Empty<FileInfo>())
                .OrderByDescending(file=>file.LastWriteTimeUtc).Take(2).ToArray();
            if(files.Length<2){lastEvent=Loc.T("Two recordings are needed for a comparison.");return;}
            var newer=ReplayIO.Load(files[0].FullName);var older=ReplayIO.Load(files[1].FullName);
            var comparison=ReplayComparison.Build(older,newer,files[1].FullName,files[0].FullName);
            string path=ReplayComparisonIO.Write(comparison);
            replayComparison=comparison;
            replayComparisonText.Text=comparison.Summary();
            replayComparisonPath.Text=Loc.F("report: {0}",path);
            replayComparisonVisible=true;replayComparisonPanel.Visible=true;
            ApplyResponsiveLayout();
            lastEvent=comparison.OneLine();
            GD.Print($"REPLAY_COMPARISON path={path} {comparison.OneLine()}");
        }
        catch(Exception error){lastEvent=Loc.F("Comparison failed: {0}",error.Message);GD.PrintErr(error);}
    }
    private void CopyReplayComparison()
    {
        if(replayComparison==null){lastEvent=Loc.T("No comparison is open.");return;}
        DisplayServer.ClipboardSet(replayComparison.Summary());
        lastEvent=Loc.T("Comparison copied to the clipboard.");
    }
    private void ToggleReplayComparison()
    {
        if(replayComparisonVisible){replayComparisonVisible=false;replayComparisonPanel.Visible=false;return;}
        CompareNewestReplays();
    }
}
