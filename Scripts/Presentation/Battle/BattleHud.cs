using Godot;
using System;

namespace SignalFront;

internal sealed class BattleHud(Label header)
{
    public Label Header { get; }=header;
    public WorldLabelRenderer Labels { get; }=new();

    public void UpdateHeader(BattleEconomyStatus status,bool running,bool suspended,string mapName)
    {
        Header.Visible=running;
        var text=running?Loc.F("CREDITS  ${0}     POWER  {1}/{2}     UNITS  {3}/{4}\n{5}  /  {6}  /  {7}  /  CORE {8}",
            (int)status.Credits,status.Demand,status.Supply,status.MobileUnits,status.UnitLimit,
            suspended?Loc.T("PAUSED"):$"{(int)status.Time/60:00}:{(int)status.Time%60:00}",
            mapName,Difficulties.Get(status.Difficulty).Name,(int)Math.Max(0,status.CoreHealth)):
            Loc.T("ORBIRAZE   /   BASE OPERATIONS");
        Header.TooltipText=text;
        Header.Text=string.Join("\n",text.Split('\n')[0].Split("     "));
        Header.AddThemeFontSizeOverride("font_size",12);
    }
    public void BeginFrame()=>Labels.Clear();
}
