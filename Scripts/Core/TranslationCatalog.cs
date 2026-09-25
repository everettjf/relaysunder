using System;
using System.Collections.Generic;

namespace SignalFront;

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
