// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// Localization.cs — 将 Godot 翻译资源接入共享领域词表。
// 学习顺序：TranslationCatalog → Localization → LocalizationUI。
// 使用方式：设置语言可选择同步刷新界面树，所有 Godot 资源操作在游戏线程上执行。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace SignalFront;

public static partial class Loc
{
    private const string ChinesePath = "res://localization/zh_Hans.json";
    public static GameLanguage Language => GameText.Catalog.Language;
    public static int Translated => GameText.Catalog.Count;
    public static IReadOnlyCollection<string> MissingKeysSeen => GameText.Catalog.Missing;
    public static bool IsChinese => Language == GameLanguage.SimplifiedChinese;

    public static string Name(GameLanguage language) =>
        language == GameLanguage.SimplifiedChinese ? "简体中文" : "English";

    public static string Store(GameLanguage language) =>
        language == GameLanguage.SimplifiedChinese ? "zh_Hans" : "en";

    public static GameLanguage Parse(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "zh" or "zh_cn" or "zh_hans" or "zh-hans" or "chinese" or "simplifiedchinese" or "简体中文" => GameLanguage.SimplifiedChinese,
            _ => GameLanguage.English
        };

    public static void Load(GameLanguage language)
    {
        if (Translated == 0) LoadTable();
        GameText.Catalog.Language = language;
        ApplyFont();
    }

    public static void SetLanguage(GameLanguage language, Node? uiRoot = null)
    {
        Load(language);
        if (uiRoot != null) Refresh(uiRoot);
    }

    private static void LoadTable()
    {
        using var resource = FileAccess.Open(ChinesePath, FileAccess.ModeFlags.Read);
        if (resource == null)
        {
            GD.PrintErr($"LOCALE_MISSING {ChinesePath}");
            return;
        }
        try
        {
            var table = JsonSerializer.Deserialize<Dictionary<string, string>>(resource.GetAsText());
            if (table == null) return;
            GameText.Catalog.Add(table);
            GD.Print($"LOCALE_LOADED keys={Translated} source={ChinesePath}");
        }
        catch (JsonException error)
        {
            GD.PrintErr(error);
        }
    }

    public static string T(string english) => GameText.T(english);
    public static string F(string english, params object[] arguments) => GameText.F(english, arguments);
    public static string Maybe(string english) => GameText.Maybe(english);
    public static bool Has(string english) => GameText.Catalog.Has(english);

    public static void Report()
    {
        foreach (string source in MissingKeysSeen.Order(StringComparer.Ordinal))
            GD.Print($"LOCALE_MISSING_KEY {source}");
        GD.Print($"LOCALE_AUDIT language={Store(Language)} translated={Translated} missing={MissingKeysSeen.Count}");
    }
}
