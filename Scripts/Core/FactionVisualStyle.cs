// FactionVisualStyle.cs — 读取阵营涂装配置，区分物体配色与玩家所属方颜色。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：Load。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
namespace SignalFront;

// Faction paint describes the object; owner colors describe who controls it. Never substitute
// these for participant colors, alliance markers or damage/selection state.
internal static class FactionVisualStyle
{
    /// <summary>一个阵营的美术配色配置，与玩家颜色分开使用。</summary>
    internal sealed record Scheme(Color Paint,Color Secondary,Color Dark,Color Light,Color Glass);
    private static readonly Dictionary<Faction,Scheme> schemes=Load();
    private static readonly Scheme legacy=new(new("c9b99a"),new("f0e3c9"),new("26333c"),new("79ddf5"),new("204655"));
    internal static Scheme For(Faction faction)=>schemes.GetValueOrDefault(faction,legacy);
    private static Dictionary<Faction,Scheme> Load()
    {
        using var doc=JsonDocument.Parse(FileAccess.GetFileAsString("res://Assets/Factions/visual-style-v2.json"));
        var root=doc.RootElement;
        if(root.GetProperty("version").GetInt32()!=2||root.GetProperty("colorSpace").GetString()!="sRGB")
            throw new InvalidOperationException("Unsupported faction visual style");
        var result=new Dictionary<Faction,Scheme>();
        foreach(var faction in Factions.Playable)
        {
            var entry=root.GetProperty("factions").GetProperty(faction.ToString());
            Color C(string name)=>new(entry.GetProperty(name).GetString()!);
            result[faction]=new(C("paint"),C("secondary"),C("dark"),C("light"),C("glass"));
        }
        return result;
    }
}
