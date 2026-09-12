// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// The recorded orders as a list, so finding the interesting thirty seconds of a long match is a click
// rather than a guess at the timeline marks. Rows are built once per recording, the row nearest the
// playhead is highlighted and kept in view, and clicking a row seeks there through the same verified
// ReplaySession path the timeline uses.
public partial class Main
{
    private Control replayOrdersPanel=null!,replayOrdersList=null!;
    private ScrollContainer replayOrdersScroll=null!;
    private readonly List<Button> replayOrderRows=new();
    private Label replayOrdersSummary=null!;
    private bool replayOrdersVisible;
    private int replayOrdersHighlight=-1;
    private const int ReplayOrderRowHeight=22;

    private void SetupReplayOrdersPanel()
    {
        replayOrdersPanel=new ColorRect{Size=ScreenSize,Color=new Color(0,0,0,.55f),Visible=false,MouseFilter=Control.MouseFilterEnum.Ignore};
        ui.AddChild(replayOrdersPanel);
        var box=Panel(replayOrdersPanel,new(28,52),new(560,420),ink);
        MenuLabel(box,"RECORDED ORDERS",new(16,10),new(300,24),16,cyan);
        replayOrdersSummary=MenuLabel(box,"",new(16,34),new(520,16),11,muted);
        replayOrdersScroll=new ScrollContainer{Position=new(16,56),Size=new(528,318),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        box.AddChild(replayOrdersScroll);
        replayOrdersList=new Control{CustomMinimumSize=new(510,0)};
        replayOrdersScroll.AddChild(replayOrdersList);
        ButtonAt(box,"Close  [L]",new(420,384),new(124,26),()=>{replayOrdersVisible=false;replayOrdersPanel.Visible=false;});
    }
    private void ToggleReplayOrders()
    {
        if(replaySession==null)return;
        replayOrdersVisible=!replayOrdersVisible;
        if(replayOrdersVisible)BuildReplayOrderRows();
        replayOrdersPanel.Visible=replayOrdersVisible;
    }
    private void BuildReplayOrderRows()
    {
        if(replaySession==null)return;
        foreach(var row in replayOrderRows)row.QueueFree();
        replayOrderRows.Clear();
        var entries=replaySession.Log.Entries;
        replayOrdersList.CustomMinimumSize=new Vector2(510,Math.Max(1,entries.Count*ReplayOrderRowHeight));
        for(int index=0;index<entries.Count;index++)
        {
            int captured=index;
            var entry=entries[index];
            var button=ButtonAt(replayOrdersList,"",new(0,index*ReplayOrderRowHeight),new(506,20),()=>SeekReplay(entry.Tick,$"Order {captured+1}"));
            button.Alignment=HorizontalAlignment.Left;
            button.AddThemeFontSizeOverride("font_size",11);
            button.Text=$"{TimeText(entry.Tick)}  {entry.Action}{(entry.Queued?" (queued)":"")}  unit {entry.UnitId}  →  ({entry.GoalX:F0},{entry.GoalY:F0})";
            replayOrderRows.Add(button);
        }
        replayOrdersHighlight=-1;
        replayOrdersSummary.Text=entries.Count==0?"This recording contains no external orders.":$"{entries.Count} recorded orders / {TimeText(replaySession.DurationTicks)} / click one to seek there";
    }
    // Called from the playback loop: highlight the row nearest the playhead and keep it visible.
    private void UpdateReplayOrdersHighlight()
    {
        if(!replayOrdersVisible||replaySession==null||replayOrderRows.Count==0)return;
        var entries=replaySession.Log.Entries;
        int playhead=replayScrubbing?replayScrubTick:replaySession.Sim.TickIndex;
        int nearest=0,bestDistance=int.MaxValue;
        for(int index=0;index<entries.Count;index++)
        {
            int distance=Math.Abs(entries[index].Tick-playhead);
            if(distance<bestDistance){bestDistance=distance;nearest=index;}
        }
        if(nearest==replayOrdersHighlight)return;
        if(replayOrdersHighlight>=0&&replayOrdersHighlight<replayOrderRows.Count)
            replayOrderRows[replayOrdersHighlight].Modulate=Colors.White;
        replayOrdersHighlight=nearest;
        replayOrderRows[nearest].Modulate=new Color(1.35f,1.35f,1.35f);
        float top=nearest*ReplayOrderRowHeight;
        replayOrdersScroll.ScrollVertical=(int)Math.Max(0,top-replayOrdersScroll.Size.Y*.5f+ReplayOrderRowHeight*.5f);
    }
}
