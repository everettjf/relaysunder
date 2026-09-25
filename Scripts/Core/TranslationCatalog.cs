// TranslationCatalog.cs — 提供不依赖引擎资源的文本查找、格式化与英文回退。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：Add、Translate。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;

namespace SignalFront;

/// <summary>支持的界面语言标识。</summary>
public enum GameLanguage { English, SimplifiedChinese }

// Text lookup has no dependency on Godot resources, fonts, controls or filesystem IO.
public sealed class TranslationCatalog
{
    private readonly Dictionary<string,string> entries=new(StringComparer.Ordinal);
    private readonly HashSet<string> missing=new(StringComparer.Ordinal);
    public GameLanguage Language { get; set; }
    public int Count=>entries.Count;
    public IReadOnlyCollection<string> Missing=>missing;
    public void Add(IEnumerable<KeyValuePair<string,string>> values)
    {
        foreach(var pair in values)
            if(!string.IsNullOrWhiteSpace(pair.Key)&&!string.IsNullOrEmpty(pair.Value))entries[pair.Key]=pair.Value;
    }
    public string Translate(string source)
    {
        if(Language==GameLanguage.English||string.IsNullOrEmpty(source))return source;
        if(entries.TryGetValue(source,out var translated))return translated;
        if(missing.Count<4000)missing.Add(source);
        return source;
    }
    public string Maybe(string source)=>Language==GameLanguage.SimplifiedChinese&&entries.TryGetValue(source,out var translated)?translated:source;
    public bool Has(string source)=>entries.ContainsKey(source);
}

// Shared text context. The presentation adapter selects the language and loads translations.
public static class GameText
{
    public static TranslationCatalog Catalog { get; }=new();
    public static string T(string source)=>Catalog.Translate(source);
    public static string F(string source,params object[] arguments)=>string.Format(T(source),arguments);
    public static string Maybe(string source)=>Catalog.Maybe(source);
}
