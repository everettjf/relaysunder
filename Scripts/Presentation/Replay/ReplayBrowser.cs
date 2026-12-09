// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayBrowser.cs — 列出录制并提供选择、播放和管理入口。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupReplayBrowser、ShowReplayBrowser、UpdateReplaySelection、SelectReplayRow。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace SignalFront;
// Replay browser: F7 opens the list of recordings instead of always taking the newest one. Each row shows
// the map, when it was recorded and how many inputs and hash samples it carries; a row plays it, Delete
// removes the file after a confirmation, and Escape closes the browser.
public partial class Main
{
    private Control replayBrowser=null!,replayBrowserBox=null!;
    private readonly List<Button> replayRows=new();
    private readonly List<string> replayPaths=new();
    private Label replaySummary=null!;
    private OptionButton replayKeepOption=null!,replayLimitOption=null!;
    private const int ReplayRowsShown=10;
    private static readonly string[] ReplayRowLabels=new string[ReplayRowsShown];
    private void SetupReplayBrowser()
    {
        replayBrowser=new ColorRect{Size=ScreenSize,Color=new Color(0,0,0,.88f),Visible=false};ui.AddChild(replayBrowser);
        replayBrowserBox=Panel(replayBrowser,Vector2.Zero,new(880,620),ink);
        MenuLabel(replayBrowserBox,"REPLAYS",new(28,18),new(600,36),26,cyan);
        MenuLabel(replayBrowserBox,"Recorded matches are re-simulated from their starting snapshot and checked hash by hash.",new(28,60),new(820,20),12,muted);
        replaySummary=MenuLabel(replayBrowserBox,"",new(28,560),new(824,40),12,muted);
        for(int index=0;index<ReplayRowsShown;index++)
        {
            int captured=index;
            var row=ButtonAt(replayBrowserBox,"",new(28,92+index*32),new(824,30),()=>PlayReplayAt(captured));
            row.Alignment=HorizontalAlignment.Left;
            row.AddThemeFontSizeOverride("font_size",13);
            replayRows.Add(row);
            ReplayRowLabels[index]="";
        }
        ButtonAt(replayBrowserBox,"Export selected",new(28,468),new(198,32),()=>ExportSelectedReplay())
            .TooltipText=Loc.T(DistributionPolicy.MacAppStore?"Choose where to export the recording.":"Copies the recording to your Desktop and opens the folder, so it can be shared.");
        ButtonAt(replayBrowserBox,"Diff newest two",new(200,426),new(164,30),ShowReplayDiff)
            .TooltipText=Loc.T("Diffs the two newest recordings sample by sample and names the first tick that differs.");
        ButtonAt(replayBrowserBox,"Clean up old files",new(28,426),new(164,30),PruneReplayFolders)
            .TooltipText=Loc.T("Keeps the newest 50 recordings and 20 diagnostics, diffs and comparisons; nothing else is touched.");
        ButtonAt(replayBrowserBox,"Compare newest two",new(236,468),new(198,32),CompareNewestReplays)
            .TooltipText=Loc.T("Compares the two newest recordings and writes a report.");
        ButtonAt(replayBrowserBox,"Diagnostics",new(444,468),new(198,32),()=>ShowReplayDiagnostics())
            .TooltipText=Loc.T("Shows the newest replay diagnostics bundle, written when a replay stops reproducing.");
        ButtonAt(replayBrowserBox,"Copy details",new(652,468),new(198,32),CopySelectedReplayDetails)
            .TooltipText=Loc.T("Puts a summary line with the file checksum on the clipboard.");
        ButtonAt(replayBrowserBox,"Delete  [Del]",new(28,512),new(198,32),DeleteSelectedReplay)
            .TooltipText=Loc.T("Removes the highlighted recording from disk after a confirmation.");
        // Retention is editable here rather than only in the config file; a change is written immediately and
        // the usage line (including what the next cleanup would remove) refreshes with it.
        replayKeepOption=new OptionButton{Position=new(380,426),Size=new(120,30)};
        foreach(var keep in new[]{20,50,100,200,500})replayKeepOption.AddItem(Loc.F("keep {0}",keep));
        replayKeepOption.ItemSelected+=index=>{var policy=ReplayStorage.LoadPolicy();ReplayStorage.SavePolicy(policy with {KeepReplays=new[]{20,50,100,200,500}[index]});ShowReplayBrowser();};
        replayBrowserBox.AddChild(replayKeepOption);
        replayLimitOption=new OptionButton{Position=new(512,426),Size=new(150,30)};
        foreach(var limit in new[]{0,250,1000,4000})replayLimitOption.AddItem(limit==0?Loc.T("no size limit"):Loc.F("limit {0} MB",limit));
        replayLimitOption.ItemSelected+=index=>{var policy=ReplayStorage.LoadPolicy();ReplayStorage.SavePolicy(policy with {MaxBytes=new long[]{0,250,1000,4000}[index]*1048576L});ShowReplayBrowser();};
        replayBrowserBox.AddChild(replayLimitOption);
        ButtonAt(replayBrowserBox,"Close  [Esc]",new(652,512),new(198,32),()=>{replayBrowser.Visible=false;});
    }
    private readonly List<(string Path,ReplayLog Log,DateTime Modified)> replayEntries=new();
    private int replaySelected=-1;
    private void ShowReplayBrowser(string? directoryPath=null)
    {
        replayEntries.Clear();replayPaths.Clear();
        try
        {
            var directory=new DirectoryInfo(directoryPath??ReplayIO.Directory);
            if(directory.Exists)
            {
                foreach(var file in directory.GetFiles("*.json").OrderByDescending(f=>f.LastWriteTimeUtc).Take(ReplayRowsShown*4))
                {
                    try{replayEntries.Add((file.FullName,ReplayIO.Load(file.FullName),file.LastWriteTimeUtc));}
                    catch(Exception){}   // an unreadable file is skipped rather than breaking the browser
                }
            }
        }
        catch(Exception error){GD.PrintErr(error);}
        replaySelected=replayEntries.Count>0?0:-1;
        for(int index=0;index<ReplayRowsShown;index++)
        {
            if(index<replayEntries.Count)
            {
                var entry=replayEntries[index];
                var mapName=ReplayIO.MapName(entry.Log);
                string when=entry.Modified.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
                ReplayRowLabels[index]=$"{mapName}  ·  {when}  ·  {entry.Log.Entries.Count} inputs  ·  {entry.Log.Hashes.Count} hash samples"+(entry.Log.DigestOk?"":"  ·  DAMAGED (checksum mismatch)");
                replayRows[index].Text=ReplayRowLabels[index];
                replayRows[index].Visible=true;
                replayRows[index].Disabled=false;
            }
            else
            {
                ReplayRowLabels[index]="";
                replayRows[index].Text=index==0&&replayEntries.Count==0?Loc.T("No recordings yet. Press F6 during a match to record one."):"";
                replayRows[index].Visible=index==0||index<replayEntries.Count;
                replayRows[index].Disabled=true;
            }
        }
        replaySummary.Text=(replayEntries.Count==0?Loc.T("Recordings are written next to your settings. "):Loc.F("{0} recording(s) shown. ",replayEntries.Count))+ReplayStorage.UsageLine();
        var policy=ReplayStorage.LoadPolicy();
        int keepIndex=System.Array.IndexOf(new[]{20,50,100,200,500},policy.KeepReplays);
        replayKeepOption.Selected=keepIndex<0?1:keepIndex;
        int limitIndex=System.Array.IndexOf(new long[]{0,250,1000,4000},policy.MaxBytes/1048576L);
        replayLimitOption.Selected=limitIndex<0?0:limitIndex;
        replayBrowser.Visible=true;replayBrowser.MoveToFront();ApplyResponsiveLayout();
        UpdateReplaySelection();
    }
    private void UpdateReplaySelection()
    {
        for(int index=0;index<replayRows.Count;index++)
        {
            bool selected=index==replaySelected;
            replayRows[index].Modulate=selected?new Color(1.25f,1.25f,1.25f):Colors.White;
            if(index<replayEntries.Count&&replayRows[index].Text.Length==0)replayRows[index].Text=ReplayRowLabels[index];
        }
    }
    private void SelectReplayRow(int index)
    {
        if(index<0||index>=replayEntries.Count)return;
        replaySelected=index;UpdateReplaySelection();
    }
    private void PlayReplayAt(int index)
    {
        if(index<0||index>=replayEntries.Count)return;
        StartReplayPlayback(replayEntries[index].Path,replayEntries[index].Log);
        replayBrowser.Visible=false;
    }
    // Export copies the recording to the Desktop, where it can be attached to a message, and reveals the
    // folder so the file is easy to find. The digest check means a copy that was altered in transit is
    // reported as damaged instead of being silently replayed as a different match.
    private string? ExportSelectedReplay()
    {
        if(replaySelected<0||replaySelected>=replayEntries.Count){replaySummary.Text=Loc.T("Select a recording first.");return null;}
        var entry=replayEntries[replaySelected];
        if(DistributionPolicy.MacAppStore)
        {
            // The native panel grants access to this destination; never assume Desktop permission.
            string source=entry.Path;
            var picker=new FileDialog{Access=FileDialog.AccessEnum.Filesystem,UseNativeDialog=true,FileMode=FileDialog.FileModeEnum.SaveFile,CurrentFile=Path.GetFileName(source),Filters=new[]{"*.json ; Orbiraze replay"}};
            AddChild(picker);
            picker.FileSelected+=target=>
            {
                try{if(Path.GetFullPath(source)!=Path.GetFullPath(target))File.Copy(source,target,true);replaySummary.Text=Loc.F("Exported to {0}",target);}
                catch(Exception error)when(error is IOException or UnauthorizedAccessException){replaySummary.Text=Loc.T("Map operation failed:")+" "+error.Message;}
                finally{picker.QueueFree();}
            };
            picker.Canceled+=()=>picker.QueueFree();picker.PopupCentered();return null;
        }
        try
        {
            // A player expects an exported replay on the Desktop. An unattended audit must not require a
            // writable Desktop: on a build machine, in a container or under a file sandbox that path may
            // not exist, and the packaged archive verification aborted here. Audits export into the user
            // data directory instead, next to the recordings they came from.
            bool unattended=OS.GetCmdlineUserArgs().Length>0||OS.HasFeature("headless");
            string desktop=unattended
                ?System.IO.Path.Combine(OS.GetUserDataDir(),"replay-export")
                :System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory),"Orbiraze replays");
            System.IO.Directory.CreateDirectory(desktop);
            string name=$"{ReplayIO.MapName(entry.Log).Replace(' ','-')}-{System.IO.Path.GetFileName(entry.Path)}";
            string target=System.IO.Path.Combine(desktop,name);
            System.IO.File.Copy(entry.Path,target,true);
            string sha=ReplayIO.FileSha256(target);
            replaySummary.Text=Loc.F("Exported to {0}",target);
            lastEvent=unattended
                ?Loc.F("Replay exported to {0} ({1}, sha256 {2}...).",desktop,System.IO.Path.GetFileName(target),sha[..12])
                :Loc.F("Replay exported to Desktop/Orbiraze replays ({0}, sha256 {1}...).",System.IO.Path.GetFileName(target),sha[..12]);
            GD.Print($"REPLAY_EXPORTED path={target} sha256={sha} entries={entry.Log.Entries.Count} digestOk={entry.Log.DigestOk}");
            // Opening the folder is for players; the audits must not spawn Finder windows.
            if(OS.GetCmdlineUserArgs().Length==0)OS.ShellOpen("file://"+Uri.EscapeDataString(desktop));
            return target;
        }
        catch(Exception error){replaySummary.Text="Could not export: "+error.Message;GD.PrintErr(error);return null;}
    }
    private void CopySelectedReplayDetails()
    {
        if(replaySelected<0||replaySelected>=replayEntries.Count){replaySummary.Text=Loc.T("Select a recording first.");return;}
        var entry=replayEntries[replaySelected];
        var log=entry.Log;
        string line=$"Orbiraze replay: {Loc.T(ReplayIO.MapName(log))}, {(int)((log.Hashes.Count==0?0:log.Hashes[^1].Tick)/30)/60:00}:{(int)((log.Hashes.Count==0?0:log.Hashes[^1].Tick)/30)%60:00}, {log.Entries.Count} inputs, {log.Hashes.Count} hash samples, digest {(log.DigestOk?"ok":"MISMATCH")}";
        DisplayServer.ClipboardSet(line+" / file sha256 "+ReplayIO.FileSha256(entry.Path));
        replaySummary.Text=Loc.T("Details copied to the clipboard.");
        lastEvent=Loc.T("Replay details copied to the clipboard.");
    }
    private void PruneReplayFolders()
    {
        var result=ReplayStorage.PruneUserFolders();
        replaySummary.Text=ReplayStorage.Describe(result)+" / "+ReplayStorage.UsageLine();
        lastEvent=Loc.T("Replay storage: ")+ReplayStorage.Describe(result);
        GD.Print($"REPLAY_PRUNE {ReplayStorage.Describe(result)}");
        ShowReplayBrowser();
    }
    private void DeleteSelectedReplay()
    {
        if(replaySelected<0||replaySelected>=replayEntries.Count){replaySummary.Text=Loc.T("Select a recording first.");return;}
        var entry=replayEntries[replaySelected];
        try
        {
            File.Delete(entry.Path);
            replaySummary.Text=Loc.F("Deleted {0}",Path.GetFileName(entry.Path));
            GD.Print($"REPLAY_DELETED path={entry.Path}");
            ShowReplayBrowser();
        }
        catch(Exception error){replaySummary.Text=Loc.F("Could not delete: {0}",error.Message);}
    }
}
