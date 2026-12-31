// BattleHud.cs — 维护战斗抬头信息及每帧界面状态。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：UpdateHeader。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;

namespace SignalFront;

/// <summary>维护战斗抬头信息及每帧界面状态。</summary>
internal sealed class BattleHud(Label header)
{
    public Label Header { get; }=header;
    public WorldLabelRenderer Labels { get; }=new();

    /// <summary>The values behind the last standard readout, for the graphic resource readout.</summary>
    public BattleEconomyStatus Status { get; private set; }
    public bool Suspended { get; private set; }
    private string readoutText="";
    /// <summary>True while the label still shows what UpdateHeader wrote for a running battle: a training step, drill
    /// or spectator line written afterwards replaces the text and this turns false.</summary>
    public bool ShowsReadout=>readoutText.Length>0&&Header.Text==readoutText;
    public void UpdateHeader(BattleEconomyStatus status,bool running,bool suspended,string mapName)
    {
        Status=status;Suspended=suspended;
        Header.Visible=running;
        var text=running?Loc.F("CREDITS  ${0}     POWER  {1}/{2}     UNITS  {3}/{4}\n{5}  /  {6}  /  {7}  /  CORE {8}",
            (int)status.Credits,status.Demand,status.Supply,status.MobileUnits,status.UnitLimit,
            suspended?Loc.T("PAUSED"):$"{(int)status.Time/60:00}:{(int)status.Time%60:00}",
            mapName,Difficulties.Get(status.Difficulty).Name,(int)Math.Max(0,status.CoreHealth)):
            Loc.T("RELAYSUNDER   /   BASE OPERATIONS");
        Header.TooltipText=text;
        Header.Text=string.Join("\n",text.Split('\n')[0].Split("     "));
        readoutText=running?Header.Text:"";
        Header.AddThemeFontSizeOverride("font_size",12);
    }
    public void BeginFrame()=>Labels.Clear();
}
