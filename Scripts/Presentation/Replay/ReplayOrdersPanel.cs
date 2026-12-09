// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayOrdersPanel.cs — 列出外部输入时间线并关联当前回放位置。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupReplayOrdersPanel、ToggleReplayOrders、BuildReplayOrderRows、NearestVisibleOrderIndex。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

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
    private readonly List<ReplayEntry> replayOrderEntries=new();
    private Label replayOrdersSummary=null!,replayOrdersFilter=null!;
    private bool replayOrdersVisible;
    private int replayOrdersHighlight=-1,replayOrdersSelected=-1,replayOrdersFilterIndex,replayOrdersUnitIndex;
    private const int ReplayOrderRowHeight=22;
    // Action filters for the list, so a long recording can be narrowed to the decisions of one kind.
    private static readonly (string Name,Func<ReplayEntry,bool> Match)[] ReplayOrderFilters=
    {
        ("all",_=>true),
        ("move",entry=>entry.Action=="move"),
        ("attack",entry=>entry.Action is "attack" or "advance"),
        ("build",entry=>entry.Action.StartsWith("build:",StringComparison.Ordinal)||entry.Action.StartsWith("enqueue:",StringComparison.Ordinal)),
        ("orders",entry=>entry.Action is "hold" or "capture" or "repair" or "retreat" or "scout"),
    };

    private void SetupReplayOrdersPanel()
    {
        replayOrdersPanel=new ColorRect{Size=ScreenSize,Color=new Color(0,0,0,.55f),Visible=false,MouseFilter=Control.MouseFilterEnum.Ignore};
        ui.AddChild(replayOrdersPanel);
        var box=Panel(replayOrdersPanel,new(28,52),new(560,420),ink);
        MenuLabel(box,"RECORDED ORDERS",new(16,10),new(300,24),16,cyan);
        replayOrdersSummary=MenuLabel(box,"",new(16,34),new(520,16),11,muted);
        replayOrdersScroll=new ScrollContainer{Position=new(16,78),Size=new(528,296),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        box.AddChild(replayOrdersScroll);
        replayOrdersList=new Control{CustomMinimumSize=new(510,0)};
        replayOrdersScroll.AddChild(replayOrdersList);
        replayOrdersFilter=MenuLabel(box,"",new(16,56),new(520,16),10,cyan);
        ButtonAt(box,"Close  [L]",new(420,384),new(124,26),()=>{replayOrdersVisible=false;replayOrdersPanel.Visible=false;});
    }
    private void ToggleReplayOrders()
    {
        if(replayUi.Session==null)return;
        replayOrdersVisible=!replayOrdersVisible;
        if(replayOrdersVisible)BuildReplayOrderRows();
        replayOrdersPanel.Visible=replayOrdersVisible;
    }
    private void BuildReplayOrderRows()
    {
        if(replayUi.Session==null)return;
        foreach(var row in replayOrderRows)row.QueueFree();
        replayOrderRows.Clear();replayOrderEntries.Clear();
        var all=replayUi.Session.Log.Entries;
        var filter=ReplayOrderFilters[Math.Clamp(replayOrdersFilterIndex,0,ReplayOrderFilters.Length-1)];
        string? unit=null;
        var units=all.Select(entry=>entry.UnitId).Distinct().OrderBy(id=>id).ToArray();
        if(replayOrdersUnitIndex>0&&replayOrdersUnitIndex<=units.Length)unit=units[replayOrdersUnitIndex-1].ToString();
        foreach(var entry in all)
        {
            if(!filter.Match(entry))continue;
            if(unit!=null&&entry.UnitId.ToString()!=unit)continue;
            replayOrderEntries.Add(entry);
        }
        replayOrdersList.CustomMinimumSize=new Vector2(510,Math.Max(1,replayOrderEntries.Count*ReplayOrderRowHeight));
        for(int index=0;index<replayOrderEntries.Count;index++)
        {
            int captured=index;
            var entry=replayOrderEntries[index];
            var button=ButtonAt(replayOrdersList,"",new(0,index*ReplayOrderRowHeight),new(506,20),()=>{
                replayOrdersSelected=captured;SeekReplay(entry.Tick,$"Order {captured+1} of {replayOrderEntries.Count}");
                UpdateReplayOrdersHighlight();
            });
            button.Alignment=HorizontalAlignment.Left;
            button.AddThemeFontSizeOverride("font_size",11);
            button.Text=Loc.F("{0}  {1}{2}  unit {3}  →  ({4:F0},{5:F0})",TimeText(entry.Tick),entry.Action,Loc.T(entry.Queued?" (queued)":""),entry.UnitId,entry.GoalX,entry.GoalY);
            replayOrderRows.Add(button);
        }
        replayOrdersHighlight=-1;replayOrdersSelected=-1;
        replayOrdersFilter.Text=Loc.F("filter: {0} / unit: {1} / {2} of {3} orders shown  (F cycles the kind, U the unit, arrows select, Enter jumps)",Loc.T(filter.Name),unit?.ToString()??Loc.T("all"),replayOrderEntries.Count,all.Count);
        replayOrdersSummary.Text=all.Count==0?Loc.T("This recording contains no external orders."):Loc.F("{0} recorded orders / {1} / click a row or press Enter to seek there",all.Count,TimeText(replayUi.Session.DurationTicks));
        if(replayOrderEntries.Count>0)
        {
            int nearest=NearestVisibleOrderIndex(replayUi.Session.Sim.TickIndex);
            replayOrdersSelected=nearest;UpdateReplayOrdersHighlight();
        }
    }
    private int NearestVisibleOrderIndex(int tick)
    {
        int nearest=0,bestDistance=int.MaxValue;
        for(int index=0;index<replayOrderEntries.Count;index++)
        {
            int distance=Math.Abs(replayOrderEntries[index].Tick-tick);
            if(distance<bestDistance){bestDistance=distance;nearest=index;}
        }
        return nearest;
    }
    // Keyboard navigation and filtering while the list is open. Returns true when the key was consumed.
    private bool ReplayOrdersKey(Key key)
    {
        switch(key)
        {
            case Key.Up:
                if(replayOrdersSelected>0){replayOrdersSelected--;PaintReplayOrderRows();}
                return true;
            case Key.Down:
                if(replayOrdersSelected>=0&&replayOrdersSelected<replayOrderEntries.Count-1){replayOrdersSelected++;PaintReplayOrderRows();}
                return true;
            case Key.Enter:
            case Key.KpEnter:
                if(replayOrdersSelected>=0&&replayOrdersSelected<replayOrderEntries.Count)
                    SeekReplay(replayOrderEntries[replayOrdersSelected].Tick,$"Order {replayOrdersSelected+1} of {replayOrderEntries.Count}");
                return true;
            case Key.F:
                replayOrdersFilterIndex=(replayOrdersFilterIndex+1)%ReplayOrderFilters.Length;BuildReplayOrderRows();
                return true;
            case Key.U:
                var units=replayUi.Session?.Log.Entries.Select(entry=>entry.UnitId).Distinct().Count()??0;
                replayOrdersUnitIndex=units==0?0:(replayOrdersUnitIndex+1)%(units+1);BuildReplayOrderRows();
                return true;
            default:
                return false;
        }
    }
    private void PaintReplayOrderRows()
    {
        for(int index=0;index<replayOrderRows.Count;index++)
            replayOrderRows[index].Modulate=index==replayOrdersSelected?new Color(1.35f,1.35f,1.35f)
                :index==replayOrdersHighlight?new Color(1.12f,1.12f,1.12f):Colors.White;
        if(replayOrdersSelected>=0&&replayOrdersSelected<replayOrderRows.Count)
            ScrollReplayOrderRowIntoView(replayOrdersSelected);
    }
    private void ScrollReplayOrderRowIntoView(int index)
    {
        float top=index*ReplayOrderRowHeight;
        replayOrdersScroll.ScrollVertical=(int)Math.Max(0,top-replayOrdersScroll.Size.Y*.5f+ReplayOrderRowHeight*.5f);
    }
    // Called from the playback loop: highlight the row nearest the playhead and keep it visible.
    private void UpdateReplayOrdersHighlight()
    {
        if(!replayOrdersVisible||replayUi.Session==null||replayOrderRows.Count==0)return;
        int playhead=replayUi.Scrubbing?replayUi.ScrubTick:replayUi.Session.Sim.TickIndex;
        int nearest=NearestVisibleOrderIndex(playhead);
        if(nearest==replayOrdersHighlight)return;
        replayOrdersHighlight=nearest;
        PaintReplayOrderRows();
        if(replayOrdersSelected<0)ScrollReplayOrderRowIntoView(nearest);
    }
}
