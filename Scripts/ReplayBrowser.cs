// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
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
    private const int ReplayRowsShown=10;
    private static readonly string[] ReplayRowLabels=new string[ReplayRowsShown];
    private void SetupReplayBrowser()
    {
        replayBrowser=new ColorRect{Size=ScreenSize,Color=new Color(0,0,0,.88f),Visible=false};ui.AddChild(replayBrowser);
        replayBrowserBox=Panel(replayBrowser,Vector2.Zero,new(880,560),ink);
        MenuLabel(replayBrowserBox,"REPLAYS",new(28,22),new(600,34),26,cyan);
        MenuLabel(replayBrowserBox,"Recorded matches are re-simulated from their starting snapshot and checked hash by hash.",new(28,58),new(820,18),12,muted);
        replaySummary=MenuLabel(replayBrowserBox,"",new(28,510),new(600,20),12,muted);
        for(int index=0;index<ReplayRowsShown;index++)
        {
            int captured=index;
            var row=ButtonAt(replayBrowserBox,"",new(28,92+index*38),new(824,34),()=>PlayReplayAt(captured));
            row.Alignment=HorizontalAlignment.Left;
            row.AddThemeFontSizeOverride("font_size",13);
            replayRows.Add(row);
            ReplayRowLabels[index]="";
        }
        ButtonAt(replayBrowserBox,"Delete selected  [Del]",new(430,510),new(200,30),DeleteSelectedReplay)
            .TooltipText="Removes the highlighted recording from disk after a confirmation.";
        ButtonAt(replayBrowserBox,"Close  [Esc]",new(648,510),new(204,30),()=>{replayBrowser.Visible=false;});
    }
    private readonly List<(string Path,ReplayLog Log,DateTime Modified)> replayEntries=new();
    private int replaySelected=-1;
    private void ShowReplayBrowser()
    {
        replayEntries.Clear();replayPaths.Clear();
        try
        {
            var directory=new DirectoryInfo(ReplayIO.Directory);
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
                var map=Maps.All[Math.Clamp(entry.Log.MapIndex,0,Maps.All.Length-1)];
                string when=entry.Modified.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
                ReplayRowLabels[index]=$"{map.Name}  ·  {when}  ·  {entry.Log.Entries.Count} inputs  ·  {entry.Log.Hashes.Count} hash samples";
                replayRows[index].Text=ReplayRowLabels[index];
                replayRows[index].Visible=true;
                replayRows[index].Disabled=false;
            }
            else
            {
                ReplayRowLabels[index]="";
                replayRows[index].Text=index==0&&replayEntries.Count==0?"No recordings yet. Press F6 during a match to record one.":"";
                replayRows[index].Visible=index==0||index<replayEntries.Count;
                replayRows[index].Disabled=true;
            }
        }
        replaySummary.Text=replayEntries.Count==0?"Recordings are written next to your settings.":$"{replayEntries.Count} recording(s) in {ReplayIO.Directory}";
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
    private void DeleteSelectedReplay()
    {
        if(replaySelected<0||replaySelected>=replayEntries.Count){replaySummary.Text="Select a recording first.";return;}
        var entry=replayEntries[replaySelected];
        try
        {
            File.Delete(entry.Path);
            replaySummary.Text=$"Deleted {Path.GetFileName(entry.Path)}";
            GD.Print($"REPLAY_DELETED path={entry.Path}");
            ShowReplayBrowser();
        }
        catch(Exception error){replaySummary.Text="Could not delete: "+error.Message;}
    }
}
