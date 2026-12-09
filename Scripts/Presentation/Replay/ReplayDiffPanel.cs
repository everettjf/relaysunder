// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayDiffPanel.cs — 显示回放差异并跳转到首次分歧。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupReplayDiffPanel、ShowReplayDiff、JumpToReplayDivergence、CopyReplayDiffSummary。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;
namespace SignalFront;
// The tick-level difference between two recordings, shown in game, with a jump straight to the moment they
// start to disagree: "when did this build start playing differently" answered where the player already is.
public partial class Main
{
    private Control replayDiffPanel=null!;
    private Label replayDiffText=null!,replayDiffPath=null!,replayDiffJump=null!;
    private ReplayDiff? replayDiff;
    private string replayDiffNewer="";
    private bool replayDiffVisible;

    private void SetupReplayDiffPanel()
    {
        replayDiffPanel=new ColorRect{Size=ScreenSize,Color=new Color(0,0,0,.6f),Visible=false,MouseFilter=Control.MouseFilterEnum.Ignore};
        ui.AddChild(replayDiffPanel);
        var box=Panel(replayDiffPanel,new(24,44),new(660,478),ink);
        MenuLabel(box,"REPLAY DIFF",new(16,10),new(400,24),16,cyan);
        MenuLabel(box,"Diffs the two newest recordings sample by sample and names the first tick that differs.",new(16,34),new(620,18),11,muted);
        var scroll=new ScrollContainer{Position=new(16,58),Size=new(628,336),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        box.AddChild(scroll);
        replayDiffText=new Label{CustomMinimumSize=new(610,0),SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,AutowrapMode=TextServer.AutowrapMode.WordSmart};
        replayDiffText.AddThemeFontSizeOverride("font_size",11);
        scroll.AddChild(replayDiffText);
        replayDiffJump=MenuLabel(box,"",new(16,398),new(620,16),11,cyan);
        replayDiffPath=MenuLabel(box,"",new(16,416),new(620,14),10,muted);
        ButtonAt(box,"Jump to divergence",new(16,436),new(160,26),JumpToReplayDivergence)
            .TooltipText=Loc.T("Starts the newer recording and seeks to the first tick that differs.");
        ButtonAt(box,"Copy summary",new(186,436),new(130,26),CopyReplayDiffSummary);
        ButtonAt(box,"Close  [Y]",new(524,436),new(120,26),()=>{replayDiffVisible=false;replayDiffPanel.Visible=false;});
    }
    // Diff the two newest recordings; when they are the same match this is the "where did it change" answer.
    public void ShowReplayDiff()=>ShowReplayDiff(null,null);
    // An explicit pair is used by the audit so the check does not depend on which files happen to be newest.
    public void ShowReplayDiff(string? olderPath,string? newerPath)
    {
        try
        {
            FileInfo olderFile,newerFile;
            if(olderPath!=null&&newerPath!=null)
            {
                olderFile=new FileInfo(olderPath);newerFile=new FileInfo(newerPath);
                if(!olderFile.Exists||!newerFile.Exists){lastEvent=Loc.T("Those recordings are no longer on disk.");return;}
            }
            else
            {
                var directory=new DirectoryInfo(ReplayIO.Directory);
                var files=(directory.Exists?directory.GetFiles("*.json"):Array.Empty<FileInfo>())
                    .OrderByDescending(file=>file.LastWriteTimeUtc).Take(2).ToArray();
                if(files.Length<2){lastEvent=Loc.T("Two recordings are needed for a diff.");return;}
                newerFile=files[0];olderFile=files[1];
            }
            var newer=ReplayIO.Load(newerFile.FullName);var older=ReplayIO.Load(olderFile.FullName);
            var diff=ReplayDiff.Build(older,newer,olderFile.FullName,newerFile.FullName);
            replayDiff=diff;replayDiffNewer=newerFile.FullName;
            var lines=new System.Collections.Generic.List<string>
            {
                $"A (older): {diff.MapA} / {diff.FactionsA} / model {diff.ModelA}",
                $"B (newer): {diff.MapB} / {diff.FactionsB} / model {diff.ModelB}",
                diff.Summary(),
            };
            if(diff.FirstDifferentTick>=0)
            {
                lines.Add("");
                lines.Add("ORDERS AROUND THE SPLIT (A)");
                lines.AddRange(diff.OrdersA.Select(line=>"  "+line));
                lines.Add("ORDERS AROUND THE SPLIT (B)");
                lines.AddRange(diff.OrdersB.Select(line=>"  "+line));
            }
            replayDiffText.Text=string.Join("\n",lines);
            replayDiffJump.Text=diff.FirstDifferentTick>=0
                ?$"jump: {(int)(diff.FirstDifferentTick/30)/60:00}:{(int)(diff.FirstDifferentTick/30)%60:00}"
                :"these recordings agree on every sample";
            replayDiffVisible=true;replayDiffPanel.Visible=true;
            ApplyResponsiveLayout();
            lastEvent=diff.Identical?Loc.T("The two newest recordings are identical."):Loc.T("Recordings differ: ")+diff.Summary();
            GD.Print($"REPLAY_DIFF_SHOWN identical={diff.Identical} firstDifference={diff.FirstDifferentTick}");
        }
        catch(Exception error){lastEvent=Loc.F("Diff failed: {0}",error.Message);GD.PrintErr(error);}
    }
    // Jumping starts the newer recording if playback is not running and seeks to the first difference.
    private void JumpToReplayDivergence()
    {
        if(replayDiff==null){lastEvent=Loc.T("No diff is open.");return;}
        if(replayDiff.FirstDifferentTick<0){lastEvent=Loc.T("These recordings agree on every sample, so there is nothing to jump to.");return;}
        try
        {
            if(replayUi.Session==null)
            {
                var log=ReplayIO.Load(replayDiffNewer);
                StartReplayPlayback(replayDiffNewer,log);
            }
            if(replayUi.Session==null){lastEvent=Loc.T("Could not start the recording.");return;}
            SeekReplay(replayDiff.FirstDifferentTick,"Jump to the first difference");
            replayDiffVisible=false;replayDiffPanel.Visible=false;
        }
        catch(Exception error){lastEvent="Jump failed: "+error.Message;GD.PrintErr(error);}
    }
    private void CopyReplayDiffSummary()
    {
        if(replayDiff==null){lastEvent=Loc.T("No diff is open.");return;}
        DisplayServer.ClipboardSet(replayDiff.Summary());
        lastEvent=Loc.T("Diff summary copied to the clipboard.");
    }
    private void ToggleReplayDiff()
    {
        if(replayDiffVisible){replayDiffVisible=false;replayDiffPanel.Visible=false;return;}
        ShowReplayDiff();
    }
}
