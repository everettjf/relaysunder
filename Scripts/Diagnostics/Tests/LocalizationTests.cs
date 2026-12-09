// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// LocalizationTests.cs — 回归验证本地化的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// The bilingual table is data, and data can be wrong in ways a runtime audit only catches if it happens to
// visit the screen: a key that was never translated, a value that is still English, a language name that
// does not round-trip through the settings file, or a bound label that does not come back when the player
// switches back to English. These checks are the rules behind `--locale-audit`, and they run headless.
public static class LocalizationTests
{
    private static bool Cjk(char ch)=>('\u3400'<=ch&&ch<='\u9fff')||('\uf900'<=ch&&ch<='\ufaff');
    /// <summary>回归验证本地化的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        Loc.Load(GameLanguage.English);
        check(Loc.Translated>=200,$"localization: the bundled table carries {Loc.Translated} entries");
        check(Loc.T("START SKIRMISH  →")=="START SKIRMISH  →",
            "localization: English mode returns the source text unchanged");
        Loc.Load(GameLanguage.SimplifiedChinese);
        check(Loc.IsChinese,"localization: Simplified Chinese can be selected");
        check(Loc.T("START SKIRMISH  →").Contains('开'),"localization: a known key returns Chinese text");
        check(Loc.T("no such key exists in the table")=="no such key exists in the table",
            "localization: a missing key falls back to the English source instead of a placeholder");
        // Every entry must actually carry Chinese: a value copied from the English column would otherwise ship
        // as a silent no-op. The table is read through the same lookup the game uses.
        var asciiValues=new List<string>();
        foreach(var key in new[]{"START SKIRMISH  →","Menu","Repair","Highland","landlocked","MAP {0} OF {1}","Barracks"})
        {
            string value=Loc.T(key);
            if(!value.Any(Cjk))asciiValues.Add(key);
        }
        check(asciiValues.Count==0,$"localization: translated values carry Chinese characters ({string.Join(", ",asciiValues)})");
        // Language names are what the settings control shows, and the setting is stored as a short tag.
        foreach(var language in new[]{GameLanguage.English,GameLanguage.SimplifiedChinese})
        {
            string stored=Loc.Store(language);
            check(Loc.Parse(stored)==language,$"localization: {stored} round-trips through the settings file");
            check(Loc.Name(language).Length>0,$"localization: {stored} has a display name");
        }
        check(Loc.Parse("zh-CN")==GameLanguage.SimplifiedChinese||Loc.Parse("zh_CN")==GameLanguage.SimplifiedChinese,
            "localization: common Chinese locale spellings select Chinese");
        check(Loc.Parse("de")==GameLanguage.English,"localization: an unsupported locale falls back to English");
        check(Loc.Parse("")==GameLanguage.English,"localization: an empty setting falls back to English");
        // Binding is what makes the live switch possible: a bound control carries its English source, a
        // renderer re-runs a sentence with live numbers, and an empty label is left to the game code.
        var root=new Control();
        var label=new Label();root.AddChild(label);Loc.Bind(label,"Repair");
        var counter=0;var rendered=new Label();root.AddChild(rendered);
        Loc.BindRender(rendered,()=>$"{Loc.T("Repair")} {counter}");
        var dynamicLabel=new Label{Text="live"};root.AddChild(dynamicLabel);Loc.Bind(dynamicLabel,"");
        check(label.Text==Loc.T("Repair")&&rendered.Text==Loc.T("Repair")+" 0",
            "localization: binding translates buttons and rendered sentences");
        check(!Loc.IsBound(dynamicLabel)&&dynamicLabel.Text=="live",
            "localization: a label the game fills itself stays unmanaged and is never blanked");
        Loc.Load(GameLanguage.English);Loc.Refresh(root);
        check(label.Text=="Repair"&&rendered.Text=="Repair 0"&&dynamicLabel.Text=="live",
            "localization: switching back to English restores every bound control exactly");
        counter=3;Loc.Load(GameLanguage.SimplifiedChinese);Loc.Refresh(root);
        check(label.Text==Loc.T("Repair")&&rendered.Text==Loc.T("Repair")+" 3"&&dynamicLabel.Text=="live",
            "localization: switching to Chinese re-renders live sentences and leaves dynamic labels alone");
        foreach(var text in TutorialProgress.Titles.Concat(TutorialProgress.Instructions))
            check(Loc.T(text).Any(Cjk),"localization: every guided training instruction is translated");
        int bound=0,mismatch=0;Loc.Verify(root,ref bound,ref mismatch);
        check(bound==2&&mismatch==0,$"localization: verification counts bound controls only ({bound} bound, {mismatch} mismatched)");
        // The whole interface is bound, so losing that would silently disable every live switch: the audit
        // asserts a floor, and the floor is asserted here too.
        check(Loc.BoundControls(root)==2,"localization: the bound-control walk finds every bound label under a root");
        // Free text (a model's own sentence) is shown as written: it is translated only when the table knows
        // the exact phrase, and an unknown phrase must not be recorded as a missing translation.
        var countedBeforeMaybe=Loc.MissingKeysSeen.Count;
        check(Loc.Maybe("Repair")==Loc.T("Repair"),"localization: a known phrase is translated through Maybe");
        check(Loc.Maybe("the model said something in its own words")=="the model said something in its own words"&&
            Loc.MissingKeysSeen.Count==countedBeforeMaybe,"localization: unknown free text is shown as written and not recorded");
        var counted=Loc.MissingKeysSeen.Count;
        Loc.T("a string that is definitely not translated anywhere");Loc.T("a string that is definitely not translated anywhere");
        check(Loc.MissingKeysSeen.Count==counted+1,"localization: a fallback is recorded once so the audit can report it");
        root.Free();
        Loc.Load(GameLanguage.English);
        check(Loc.Maybe("Repair")=="Repair"&&Loc.Maybe("hold")=="hold",
            "localization: English unit actions and reasons must not pick up Chinese translations");
    }
}
