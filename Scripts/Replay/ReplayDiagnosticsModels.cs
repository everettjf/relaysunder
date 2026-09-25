// ReplayDiagnosticsModels.cs — 定义回放诊断包和可复制的分歧摘要。
// 学习顺序：Scripts/Core/Replay/ReplayLog.cs → Scripts/Replay/ReplayRunner.cs → ReplaySession.cs。
// 使用方式：从起始快照和外部输入理解重放；保留协议版本、采样边界和首次分歧上下文。
// 阅读入口：Summary。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
/// <summary>首次回放分歧及其上下文的可序列化诊断包。</summary>
public sealed class ReplayDiagnosticsBundle
{
    public string GeneratedUtc{get;set;}="";
    public string Reason{get;set;}="";
    public string ReplayPath{get;set;}="";
    public string ReplaySha256{get;set;}="";
    public string Map{get;set;}="";
    public string PlayerFaction{get;set;}="";
    public string EnemyFaction{get;set;}="";
    public string Difficulty{get;set;}="";
    public bool HybridRuleLayer{get;set;}
    public bool InputDigestOk{get;set;}
    public int RecordedInputs{get;set;}
    public int RecordedHashes{get;set;}
    public int RecordedTicks{get;set;}
    public bool Verified{get;set;}
    public int AppliedEntries{get;set;}
    public int DivergentTick{get;set;}
    public string ExpectedHash{get;set;}="";
    public string ActualHash{get;set;}="";
    public string DivergenceContext{get;set;}="";
    public ReplayDiagnosticsOrder[] PrecedingOrders{get;set;}=System.Array.Empty<ReplayDiagnosticsOrder>();
    public ReplayDiagnosticsOrder[] FollowingOrders{get;set;}=System.Array.Empty<ReplayDiagnosticsOrder>();
    public ReplayDiagnosticsTeam[] Teams{get;set;}=System.Array.Empty<ReplayDiagnosticsTeam>();
    public ReplayDiagnosticsUnit[] Units{get;set;}=System.Array.Empty<ReplayDiagnosticsUnit>();
    public string Summary()
    {
        var teams=string.Join("  ",Teams.Select(team=>$"{team.Faction}: {team.Credits:F0} credits, {team.Alive} alive"));
        return $"{(Verified?"reproduced":"diverged at "+TimeText(DivergentTick))} / {Map} / {RecordedInputs} inputs / {RecordedTicks/30}s / digest {(InputDigestOk?"ok":"MISMATCH")} / {teams}";
    }
    public static string TimeText(int ticks)=>$"{(int)(ticks/30)/60:00}:{(int)(ticks/30)%60:00}";
}
/// <summary>诊断包中的邻近外部输入记录。</summary>
public sealed class ReplayDiagnosticsOrder
{
    public int Tick{get;set;}public int UnitId{get;set;}public string Action{get;set;}="";public int Target{get;set;}
    public float GoalX{get;set;}public float GoalY{get;set;}public bool Queued{get;set;}
    public override string ToString()=>$"{ReplayDiagnosticsBundle.TimeText(Tick)}  {Action}{(Queued?" (queued)":"")}  unit {UnitId}  →  ({GoalX:F0},{GoalY:F0})";
}
/// <summary>诊断包中的队伍状态摘要。</summary>
public sealed class ReplayDiagnosticsTeam
{
    public int Team{get;set;}public string Faction{get;set;}="";public float Credits{get;set;}public float Earned{get;set;}
    public int Produced{get;set;}public int Alive{get;set;}
}
/// <summary>诊断包中的单位状态摘要。</summary>
public sealed class ReplayDiagnosticsUnit
{
    public int Id{get;set;}public int Team{get;set;}public string Kind{get;set;}="";public float X{get;set;}public float Y{get;set;}
    public float Hp{get;set;}public string Action{get;set;}="";public float GoalX{get;set;}public float GoalY{get;set;}public int Queued{get;set;}
}
