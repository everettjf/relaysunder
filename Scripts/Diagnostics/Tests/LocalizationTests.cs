// SPDX-License-Identifier: GPL-3.0-only
// LocalizationTests.cs — exercises the shipped dictionary, locale settings and live controls.
// Read TranslationCatalog, LocalizationUI and localization/README.md for their contracts.
// Run through the Godot test host so resource paths and Control lifetimes are real.
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace SignalFront;

public static class LocalizationTests
{
    private static bool Cjk(char ch) => ch >= '\u3400' && ch <= '\u9fff';

    public static void Run(Action<bool, string> check)
    {
        void Expect(bool condition, string contract) => check(condition, "localization: " + contract);
        var before = Loc.Language;
        var root = new Control();
        try
        {
            Loc.Load(GameLanguage.English);
            var table = JsonSerializer.Deserialize<Dictionary<string, string>>(
                FileAccess.GetFileAsString("res://localization/zh_Hans.json"))!;
            const string sample = "Power plant";
            Expect(Loc.T(sample) == sample, "English presents the source key");
            Loc.SetLanguage(GameLanguage.SimplifiedChinese);
            Expect(Loc.IsChinese && Loc.Translated == table.Count, "all bundled entries load in Chinese");
            Expect(Loc.T(sample) == table[sample] && table[sample].Any(Cjk), "content name matches the bundled translation");
            // The public name is a proper noun in both locales; only these two UI spellings may stay Latin.
            Expect(table["RELAYSUNDER"] == "RelaySunder" && table["RelaySunder"] == "RelaySunder",
                "public brand remains exactly RelaySunder in both locales");

            var unlocalized = table.Where(pair => !pair.Value.Any(Cjk) && !pair.Key.StartsWith("{0}") &&
                !(pair.Value == "RelaySunder" && (pair.Key == "RELAYSUNDER" || pair.Key == "RelaySunder")))
                .Select(pair => pair.Key).ToArray();
            Expect(unlocalized.Length == 0, "natural-language values contain Chinese characters: " + string.Join(", ", unlocalized));
            foreach (var key in TutorialProgress.Titles.Concat(TutorialProgress.Instructions))
                Expect(Loc.Has(key) && Loc.T(key).Any(Cjk), "training text is available for " + key);

            foreach (var language in Enum.GetValues<GameLanguage>())
            {
                Expect(Loc.Parse(Loc.Store(language)) == language, "setting round-trips for " + language);
                Expect(!string.IsNullOrWhiteSpace(Loc.Name(language)), "language selector names " + language);
            }
            foreach (var alias in new[] { "zh", "zh-Hans", "zh_CN", "ZH_hans" })
                Expect(Loc.Parse(alias) == GameLanguage.SimplifiedChinese, "recognizes locale " + alias);
            Expect(Loc.Parse("") == GameLanguage.English && Loc.Parse("fr") == GameLanguage.English,
                "unknown and unset languages recover to English");

            var button = new Button();
            var live = new Label();
            var manual = new Label { Text = "controller supplied" };
            root.AddChild(button);
            button.AddChild(live);
            root.AddChild(manual);
            int cargo = 1;
            Loc.Bind(button, sample);
            Loc.BindRender(live, () => Loc.F("Unloaded {0} units.", cargo));
            Loc.Bind(manual, "");
            Expect(button.Text == table[sample] && live.Text == string.Format(table["Unloaded {0} units."], 1),
                "binding initializes static and formatted labels immediately");

            cargo++;
            Loc.SetLanguage(GameLanguage.English, root);
            Expect(button.Text == sample && live.Text == "Unloaded 2 units.", "refresh re-evaluates live values in English");
            Expect(Loc.Maybe("hold") == "hold" && Loc.Maybe("Guarding position") == "Guarding position",
                "the English unit action and order reason stay in English");
            Loc.SetLanguage(GameLanguage.SimplifiedChinese, root);
            Expect(button.Text == table[sample] && live.Text == string.Format(table["Unloaded {0} units."], 2),
                "the same controls reflect the next language change");
            Expect(manual.Text == "controller supplied" && !Loc.IsBound(manual), "an empty binding leaves external text alone");
            int bound = 0, mismatches = 0;
            Loc.Verify(root, ref bound, ref mismatches);
            Expect(bound == 2 && mismatches == 0 && Loc.BoundControls(root) == bound, "nested verification visits both bound controls");


            const string freeText = "locale fixture / commander note";
            const string missing = "locale fixture / missing key";
            Expect(Loc.Maybe(sample) == table[sample] && Loc.Maybe(freeText) == freeText &&
                !Loc.MissingKeysSeen.Contains(freeText), "optional translation leaves free-form notes unreported");
            Expect(Loc.T(missing) == missing && Loc.T(missing) == missing &&
                Loc.MissingKeysSeen.Count(key => key == missing) == 1, "required misses fall back and are recorded once");
        }
        finally
        {
            root.Free();
            Loc.SetLanguage(before);
        }
    }
}
