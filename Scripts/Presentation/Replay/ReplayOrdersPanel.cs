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

public partial class Main
{
    private Control replayOrdersPanel = null!, replayOrdersList = null!;
    private ScrollContainer replayOrdersScroll = null!;
    private readonly List<Button> replayOrderRows = [];
    private readonly List<ReplayEntry> replayOrderEntries = [];
    private Label replayOrdersSummary = null!, replayOrdersFilter = null!;
    private bool replayOrdersVisible;
    private int replayOrdersHighlight = -1, replayOrdersSelected = -1, replayOrdersFilterIndex, replayOrdersUnitIndex;
    private const int ReplayOrderRowHeight = 30;
    private static readonly (string Name,Func<ReplayEntry,bool> Match)[] ReplayOrderFilters = [
        ("all",_ => true),
        ("move",e => e.Action == "move"),
        ("attack",e => e.Action is "attack" or "advance"),
        ("production",e => ReplayComparison.ActionKind(e.Action) is "build" or "recruit"),
        ("other",e => ReplayComparison.ActionKind(e.Action) is not ("build" or "recruit" or "move" or "attack" or "advance"))
    ];

    private void SetupReplayOrdersPanel()
    {
        var box = ReplayDialog(out replayOrdersPanel,"RECORDED ORDERS",new(850,550));
        replayOrdersSummary = LabelAt(box,"",new(24,54),new(802,30),15);
        replayOrdersFilter = LabelAt(box,"",new(24,91),new(802,46),14);
        replayOrdersScroll = new ScrollContainer { Position = new(24,142), Size = new(802,338), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        box.AddChild(replayOrdersScroll);
        replayOrdersList = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        replayOrdersScroll.AddChild(replayOrdersList);
        ButtonAt(box,"Close  [L]",new(648,492),new(178,34),ToggleReplayOrders);
    }

    private void ToggleReplayOrders()
    {
        replayOrdersVisible = !replayOrdersVisible && replayUi.Session != null;
        if (!replayOrdersVisible) { replayOrdersPanel.Hide(); return; }
        replayOrdersFilterIndex = replayOrdersUnitIndex = 0;
        BuildReplayOrderRows();
        PresentReplayDialog(replayOrdersPanel);
    }

    private void BuildReplayOrderRows()
    {
        foreach (var row in replayOrderRows) { replayOrdersList.RemoveChild(row); row.QueueFree(); }
        replayOrderRows.Clear();
        replayOrderEntries.Clear();
        if (replayUi.Session is not { } session) return;
        var entries = session.Log.Entries;
        int[] units = entries.Select(e => e.UnitId).Distinct().Order().ToArray();
        replayOrdersUnitIndex = Math.Clamp(replayOrdersUnitIndex,0,units.Length);
        int? unit = replayOrdersUnitIndex == 0 ? null : units[replayOrdersUnitIndex - 1];
        var filter = ReplayOrderFilters[replayOrdersFilterIndex];
        foreach (var entry in entries.Where(e => filter.Match(e) && (unit == null || e.UnitId == unit)))
        {
            int index = replayOrderEntries.Count;
            var button = ButtonAt(replayOrdersList,"",Vector2.Zero,Vector2.Zero,() => {
                replayOrdersSelected = index;
                SeekReplay(entry.Tick,entry.Action);
                UpdateReplayOrdersHighlight();
                PaintReplayOrderRows();
            });
            button.CustomMinimumSize = new(0,ReplayOrderRowHeight);
            button.Alignment = HorizontalAlignment.Left;
            button.Text = Loc.F("{0}  {1}{2}  unit {3}  →  ({4:F0},{5:F0})",TimeText(entry.Tick),entry.Action,entry.Queued ? " (queued)" : "",entry.UnitId,entry.GoalX,entry.GoalY);
            replayOrderEntries.Add(entry);
            replayOrderRows.Add(button);
        }
        replayOrdersSummary.Text = entries.Count == 0 ? Loc.T("This recording contains no external orders.") :
            Loc.F("{0} recorded orders / {1} / click a row or press Enter to seek there",entries.Count,TimeText(session.DurationTicks));
        replayOrdersFilter.Text = Loc.F("filter: {0} / unit: {1} / {2} of {3} orders shown  (F cycles the kind, U the unit, arrows select, Enter jumps)",
            Loc.Maybe(filter.Name),unit?.ToString() ?? Loc.T("all"),replayOrderRows.Count,entries.Count);
        replayOrdersHighlight = replayOrdersSelected = NearestVisibleOrderIndex(session.Sim.TickIndex);
        PaintReplayOrderRows();
        ScrollReplayOrderRowIntoView(replayOrdersSelected);
    }

    private int NearestVisibleOrderIndex(int tick)
    {
        int best = -1;
        long smallest = long.MaxValue;
        for (int i = 0; i < replayOrderEntries.Count; i++)
        {
            long distance = Math.Abs((long)replayOrderEntries[i].Tick - tick);
            if (distance >= smallest) continue;
            smallest = distance;
            best = i;
        }
        return best;
    }

    private bool ReplayOrdersKey(Key key)
    {
        if (replayUi.Session is not { } session) return false;
        switch (key)
        {
            case Key.F:
                replayOrdersFilterIndex = (replayOrdersFilterIndex + 1) % ReplayOrderFilters.Length;
                BuildReplayOrderRows();
                return true;
            case Key.U:
                int units = session.Log.Entries.Select(e => e.UnitId).Distinct().Count();
                replayOrdersUnitIndex = (replayOrdersUnitIndex + 1) % (units + 1);
                BuildReplayOrderRows();
                return true;
            case Key.Down:
            case Key.Up:
                if (replayOrderEntries.Count > 0)
                {
                    replayOrdersSelected = Math.Clamp(replayOrdersSelected + (key == Key.Down ? 1 : -1),0,replayOrderEntries.Count - 1);
                    PaintReplayOrderRows();
                    ScrollReplayOrderRowIntoView(replayOrdersSelected);
                }
                return true;
            case Key.Enter:
            case Key.KpEnter:
                if (replayOrdersSelected >= 0) replayOrderRows[replayOrdersSelected].EmitSignal(Button.SignalName.Pressed);
                return true;
            default:
                return false;
        }
    }

    private void PaintReplayOrderRows()
    {
        for (int i = 0; i < replayOrderRows.Count; i++)
        {
            var row = replayOrderRows[i];
            row.AddThemeColorOverride("font_color",i == replayOrdersHighlight ? UiPalette.Accent : UiPalette.Foreground);
            row.Flat = i != replayOrdersSelected;
        }
    }

    private void ScrollReplayOrderRowIntoView(int index)
    {
        if ((uint)index < (uint)replayOrderRows.Count) replayOrdersScroll.EnsureControlVisible(replayOrderRows[index]);
    }

    private void UpdateReplayOrdersHighlight()
    {
        if (!replayOrdersVisible || replayUi.Session == null) return;
        int nearest = NearestVisibleOrderIndex(replayUi.Session.Sim.TickIndex);
        if (nearest == replayOrdersHighlight) return;
        replayOrdersHighlight = nearest;
        PaintReplayOrderRows();
        ScrollReplayOrderRowIntoView(nearest);
    }
}
