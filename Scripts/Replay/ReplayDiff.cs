// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayDiff.cs — 按哈希采样和输入窗口定位两份录制的首个差异。
// 学习顺序：Scripts/Core/Replay/ReplayLog.cs → Scripts/Replay/ReplayRunner.cs → ReplaySession.cs。
// 使用方式：从起始快照和外部输入理解重放；保留协议版本、采样边界和首次分歧上下文。
// 阅读入口：Summary、Build、Window。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
// Two recordings of the same match (the same map and factions, from two builds or two model settings) are
// directly comparable tick by tick: the hash samples say whether the matches were identical and, if not, from
// which sample they differed. This is the "when did the change start to matter" answer that a winner/timing
// table cannot give.
public sealed class ReplayDiff
{
    public string GeneratedUtc="";
    public string PathA="",PathB="";
    public string MapA="",MapB="";
    public string FactionsA="",FactionsB="";
    public string ModelA="",ModelB="";
    public int SamplesA,SamplesB,SamplesCompared,IdenticalSamples;
    public bool Identical;
    public int LastIdenticalTick,FirstDifferentTick=-1;
    public string HashA="",HashB="";
    public bool LengthDiffer;
    public int LongerTicks;
    public List<string> OrdersA=new(),OrdersB=new();
    public string Summary()
    {
        if(Identical)return $"identical for {IdenticalSamples} samples ({ReplayComparison.Time(LastIdenticalTick)})";
        if(LengthDiffer&&FirstDifferentTick<0)return $"no sample ticks in common; lengths {ReplayComparison.Time(SamplesA==0?0:0)} A={SamplesA} B={SamplesB}";
        return $"first difference at {ReplayComparison.Time(FirstDifferentTick)} after {IdenticalSamples} identical samples (A {HashA} vs B {HashB})";
    }
    public static ReplayDiff Build(ReplayLog a,ReplayLog b,string pathA="",string pathB="")
    {
        var diff=new ReplayDiff
        {
            GeneratedUtc=DateTime.UtcNow.ToString("O"),PathA=pathA,PathB=pathB,
            MapA=ReplayComparison.MapNameOf(a),MapB=ReplayComparison.MapNameOf(b),
            FactionsA=$"{(Faction)a.PlayerFaction} vs {(Faction)a.EnemyFaction}",FactionsB=$"{(Faction)b.PlayerFaction} vs {(Faction)b.EnemyFaction}",
            ModelA=a.Model.Length==0?"(unknown)":a.Model,ModelB=b.Model.Length==0?"(unknown)":b.Model,
            SamplesA=a.Hashes.Count,SamplesB=b.Hashes.Count,
        };
        // Compare sample by sample, matching on the tick: a recording that stopped earlier simply runs out.
        int index=0;
        while(index<a.Hashes.Count&&index<b.Hashes.Count)
        {
            var left=a.Hashes[index];var right=b.Hashes[index];
            if(left.Tick!=right.Tick){diff.LengthDiffer=true;break;}
            diff.SamplesCompared++;
            if(left.Hash!=right.Hash)
            {
                diff.FirstDifferentTick=left.Tick;diff.HashA=left.Hash.ToString("x16");diff.HashB=right.Hash.ToString("x16");
                break;
            }
            diff.IdenticalSamples++;diff.LastIdenticalTick=left.Tick;
            index++;
        }
        diff.Identical=diff.FirstDifferentTick<0&&!diff.LengthDiffer&&diff.SamplesA==diff.SamplesB;
        if(diff.SamplesA!=diff.SamplesB)diff.LengthDiffer=true;
        if(diff.FirstDifferentTick>=0)
        {
            int tick=diff.FirstDifferentTick;
            diff.OrdersA=Window(a,tick);diff.OrdersB=Window(b,tick);
        }
        return diff;
    }
    // The orders just before and after a tick, so the divergent moment has context on both sides.
    private static List<string> Window(ReplayLog log,int tick)
        =>log.Entries.Where(entry=>Math.Abs(entry.Tick-tick)<=8*30)
            .Select(entry=>$"{ReplayComparison.Time(entry.Tick)} {(entry.Tick<=tick?"before":"after ")} {entry.Action} unit {entry.UnitId} -> ({entry.GoalX:F0},{entry.GoalY:F0})")
            .ToList();
}
