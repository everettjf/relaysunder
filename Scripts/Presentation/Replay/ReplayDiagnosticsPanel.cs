// SPDX-License-Identifier: GNU-3.0-or-later (see LICENSE)
// ReplayDiagnosticsPanel.cs — 显示回放诊断包并复制问题摘要。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupReplayDiagnosticsPanel、ShowReplayDiagnostics、ToggleReplayDiagnostics、CopyReplayDiagnosticsSummary。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace SignalFront;
// Reads a diagnostics bundle back inside the game, so "why did this replay stop reproducing" can be answered
// without leaving the match: the split, both hashes, the orders around it, both teams' economy and the unit
// mix at that moment, with the summary copyable for a report.
public partial class Main
{
    private Control replayDiagnosticsPanel=null!,replayDiagnosticsList=null!;
    private ScrollContainer replayDiagnosticsScroll=null!;
    private Label replayDiagnosticsTitle=null!,replayDiagnosticsSummary=null!,replayDiagnosticsKey=null!;
    private bool replayDiagnosticsVisible;
    private ReplayDiagnosticsBundle? replayDiagnosticsBundle;
    private string replayDiagnosticsPath="";

    private void SetupReplayDiagnosticsPanel()
    {
        replayDiagnosticsPanel=new ColorRect{Size=ScreenSize,Color=new Color(0,0,0,.6f),Visible=false,MouseFilter=Control.MouseFilterEnum.Ignore};
        ui.AddChild(replayDiagnosticsPanel);
        var box=Panel(replayDiagnosticsPanel,new(24,44),new(640,470),ink);
        replayDiagnosticsTitle=MenuLabel(box,"REPLAY DIAGNOSTICS",new(16,10),new(400,24),16,cyan);
        replayDiagnosticsSummary=MenuLabel(box,"",new(16,36),new(600,60),11,muted);
        replayDiagnosticsSummary.MaxLinesVisible=3;replayDiagnosticsSummary.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        replayDiagnosticsKey=MenuLabel(box,"",new(16,108),new(600,20),11,cyan);
        replayDiagnosticsKey.MaxLinesVisible=1;replayDiagnosticsKey.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        replayDiagnosticsScroll=new ScrollContainer{Position=new(16,136),Size=new(608,290),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        box.AddChild(replayDiagnosticsScroll);
        replayDiagnosticsList=new Control{CustomMinimumSize=new(590,0)};
        replayDiagnosticsScroll.AddChild(replayDiagnosticsList);
        ButtonAt(box,"Copy summary",new(16,436),new(150,26),CopyReplayDiagnosticsSummary)
            .TooltipText=Loc.T("Puts a one-line description of this bundle on the clipboard.");
        ButtonAt(box,"Open file",new(176,436),new(120,26),()=>{if(replayDiagnosticsPath.Length>0)OS.ShellOpen("file://"+Uri.EscapeDataString(replayDiagnosticsPath));})
            .TooltipText=Loc.T("Opens the bundle's folder so the file can be attached to a report.");
        ButtonAt(box,"Close  [K]",new(506,436),new(118,26),()=>{replayDiagnosticsVisible=false;replayDiagnosticsPanel.Visible=false;});
    }
    // Show the newest bundle, or a specific one.
    public void ShowReplayDiagnostics(string? path=null)
    {
        path??=ReplayDiagnosticsReader.Newest();
        if(path==null||!File.Exists(path))
        {
            lastEvent=Loc.T("No replay diagnostics have been written yet. Press D during playback to write one.");
            return;
        }
        try
        {
            var bundle=ReplayDiagnosticsReader.Load(path);
            replayDiagnosticsBundle=bundle;replayDiagnosticsPath=path;
            replayDiagnosticsTitle.Text=Loc.F("REPLAY DIAGNOSTICS / {0}",bundle.Map.ToUpperInvariant());
            replayDiagnosticsSummary.Text=Loc.F("{0}\nreason: {1} / written {2} / file {3}",bundle.Summary(),bundle.Reason,bundle.GeneratedUtc,Path.GetFileName(path));
            replayDiagnosticsKey.Text=Loc.F("diverged at {0} — expected {1} actual {2}{3}",ReplayDiagnosticsBundle.TimeText(bundle.DivergentTick),bundle.ExpectedHash[..Math.Min(16,bundle.ExpectedHash.Length)],bundle.ActualHash[..Math.Min(16,bundle.ActualHash.Length)],bundle.DivergenceContext);
            replayDiagnosticsSummary.TooltipText=replayDiagnosticsSummary.Text;
            replayDiagnosticsKey.TooltipText=replayDiagnosticsKey.Text;
            foreach(var row in replayDiagnosticsList.GetChildren())row.QueueFree();
            float y=0;
            void Line(string text,Color color)
            {
                var label=new Label{Text=text,TooltipText=text,Position=new(4,y),Size=new(580,18),ClipText=true,TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis};
                label.AddThemeFontSizeOverride("font_size",11);label.AddThemeColorOverride("font_color",color);
                replayDiagnosticsList.AddChild(label);y+=18;
            }
            Line("ORDERS BEFORE THE SPLIT",cyan);
            foreach(var order in bundle.PrecedingOrders)Line("  "+order.ToString(),Colors.White);
            Line("ORDERS AFTER THE SPLIT",cyan);
            foreach(var order in bundle.FollowingOrders)Line("  "+order.ToString(),new Color(1,1,1,.75f));
            Line("TEAMS AT THE SPLIT",cyan);
            foreach(var team in bundle.Teams)
                Line($"  {team.Faction}: {team.Credits:F0} credits, {team.Earned:F0} earned, {team.Produced} produced, {team.Alive} alive",Colors.White);
            Line("UNIT MIX AT THE SPLIT",cyan);
            foreach(var group in bundle.Units.GroupBy(unit=>unit.Team).OrderBy(group=>group.Key))
            {
                var kinds=group.GroupBy(unit=>unit.Kind).OrderByDescending(kind=>kind.Count()).Select(kind=>$"{kind.Key}×{kind.Count()}");
                Line($"  team {group.Key}: {string.Join(", ",kinds)}",Colors.White);
            }
            replayDiagnosticsList.CustomMinimumSize=new Vector2(590,Math.Max(1,y));
            replayDiagnosticsVisible=true;replayDiagnosticsPanel.Visible=true;
            ApplyResponsiveLayout();
            GD.Print($"REPLAY_DIAGNOSTICS_SHOWN path={path} divergentTick={bundle.DivergentTick} units={bundle.Units.Length}");
        }
        catch(Exception error){lastEvent="Diagnostics could not be read: "+error.Message;GD.PrintErr(error);}
    }
    private void ToggleReplayDiagnostics()
    {
        if(replayDiagnosticsVisible){replayDiagnosticsVisible=false;replayDiagnosticsPanel.Visible=false;return;}
        ShowReplayDiagnostics(replayDiagnosticsPath.Length>0&&File.Exists(replayDiagnosticsPath)?replayDiagnosticsPath:null);
    }
    private void CopyReplayDiagnosticsSummary()
    {
        if(replayDiagnosticsBundle==null){lastEvent=Loc.T("No diagnostics bundle is open.");return;}
        string line=ReplayDiagnosticsReader.Summary(replayDiagnosticsBundle);
        DisplayServer.ClipboardSet(line+(replayDiagnosticsPath.Length>0?" / file "+Path.GetFileName(replayDiagnosticsPath):""));
        lastEvent=Loc.T("Diagnostics summary copied to the clipboard.");
    }
}
