// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// Localization.cs — 加载双语文本表并对接领域翻译目录。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：Load、SetLanguage、LoadTable、Parse。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
namespace SignalFront;
// Bilingual support. The English source string is the key, so a call site reads as the sentence it shows and
// a missing translation falls back to English instead of to a key: `Loc.T("START SKIRMISH")`. Translations
// live in `res://localization/zh_Hans.json` (a flat English-to-Chinese object), the Chinese text is drawn with
// a bundled Open Font Licence face because Godot's fallback font has no CJK glyphs, and every lookup that had
// to fall back is recorded so `--locale-audit` can report the gap instead of hiding it.
public static partial class Loc
{
    private const string ChinesePath="res://localization/zh_Hans.json";
    private static TranslationCatalog Catalog=>GameText.Catalog;
    public static GameLanguage Language=>Catalog.Language;
    public static int Translated=>Catalog.Count;
    public static IReadOnlyCollection<string> MissingKeysSeen=>Catalog.Missing;
    public static bool IsChinese=>Language==GameLanguage.SimplifiedChinese;
    public static string Name(GameLanguage language)=>language==GameLanguage.SimplifiedChinese?"简体中文":"English";
    public static void Load(GameLanguage language)
    {
        Catalog.Language=language;
        if(Catalog.Count==0)LoadTable();
        ApplyFont();
    }
    // Switching language is live: every bound Control carries its English source in metadata, so the caller
    // hands us the UI root and each label, button, check box and option list is re-read from the table.
    public static void SetLanguage(GameLanguage language,Node? uiRoot=null)
    {
        Load(language);
        if(uiRoot!=null)Refresh(uiRoot);
    }
    private static void LoadTable()
    {
        try
        {
            using var file=Godot.FileAccess.Open(ChinesePath,Godot.FileAccess.ModeFlags.Read);
            if(file==null){GD.PrintErr($"LOCALE_MISSING {ChinesePath}");return;}
            var parsed=JsonSerializer.Deserialize<Dictionary<string,string>>(file.GetAsText());
            if(parsed==null)return;
            Catalog.Add(parsed);
            GD.Print($"LOCALE_LOADED keys={Catalog.Count} source={ChinesePath}");
        }
        catch(Exception error){GD.PrintErr(error);}
    }
    // The bundled face is applied as the default theme font so every Control and every DrawString call can
    // render Chinese; without it Godot's fallback font draws empty boxes.
    public static string T(string english)=>GameText.T(english);
    public static string F(string english,params object[] arguments)=>GameText.F(english,arguments);
    public static bool Has(string english)=>Catalog.Has(english);
    public static string Maybe(string english)=>GameText.Maybe(english);
    public static GameLanguage Parse(string value)=>value.Trim().ToLowerInvariant() switch
    {
        "zh" or "zh_cn" or "zh-hans" or "zh_hans" or "simplifiedchinese" or "chinese" or "简体中文"=>GameLanguage.SimplifiedChinese,
        _=>GameLanguage.English,
    };
    public static string Store(GameLanguage language)=>language==GameLanguage.SimplifiedChinese?"zh_Hans":"en";
    // `--locale-audit` prints the gap: how much of the shipped table is filled and every string that fell back
    // to English, so a missing translation is a reported number rather than a silently English screen.
    public static void Report()
    {
        var missing=new List<string>(Catalog.Missing);missing.Sort(StringComparer.Ordinal);
        foreach(var key in missing)GD.Print($"LOCALE_MISSING_KEY {key.Replace("\\","\\\\").Replace("\n","\\n").Replace("\r","\\r")}");
        GD.Print($"LOCALE_AUDIT language={Store(Language)} translated={Catalog.Count} missing={Catalog.Missing.Count}");
    }
}
