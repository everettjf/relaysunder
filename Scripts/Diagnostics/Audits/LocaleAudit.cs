// LocaleAudit.cs — 审计双语界面的文本绑定与显示。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditLocale。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// `--locale-audit` runs the interface in Simplified Chinese and reports the translation gap instead of
// trusting it: the bundled face must carry the glyphs, every string the audit reaches must be in the table,
// the live language switch must round-trip back to English exactly, and the strings the match HUD builds
// while playing are counted (that count is the remaining work, reported rather than hidden).
public partial class Main
{
    private async Task AuditLocale()
    {
        try
        {
            if(Loc.Language!=GameLanguage.SimplifiedChinese)
                throw new Exception("The locale audit did not start in Chinese");
            if(Loc.Theme?.DefaultFont is not { } face)
                throw new Exception("The bundled CJK face is not the interface default font");
            foreach(char glyph in new[]{'中','战','闪','电','核','弹','简','体'})
                if(!face.HasChar(glyph))throw new Exception($"The bundled face has no glyph for {glyph}");
            // Validate the actual translated pages, including new garrison help;
            // a short fixed CJK sample cannot detect a missing newly introduced glyph.
            foreach(char glyph in FieldManualContent.Pages.SelectMany(page=>Loc.T(page)).Where(c=>!char.IsControl(c)).Distinct())
                if(!face.HasChar(glyph))throw new Exception($"The bundled face has no manual glyph for {glyph}");
            GD.Print("LOCALE_FONT_OK: bundled face is the default font and carries CJK glyphs");
            // The display-mode control reads one of two sentences depending on the window, so a run in one
            // mode would miss a translation gap in the other: both are required here.
            foreach(string state in new[]{"Display: Fullscreen [F11]","Display: Windowed [F11]"})
                if(!Loc.Has(state))throw new Exception($"The display-mode control has no translation for {state}");
            ShowMenu();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            // Every battlefield briefing line and every manual page is reached, so a missing translation in
            // them fails the audit rather than showing up as English text on a Chinese screen.
            for(int index=0;index<Maps.All.Length;index++){MapPickerSelect(index);await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
            MapPickerCancel();
            int manualPages=manualTabs.Length;
            for(int page=0;page<manualPages;page++)
            {
                ShowManualPage(page);
                if(!Loc.Has(FieldManualContent.Pages[page])||manualText.Text==FieldManualContent.Pages[page])
                    throw new Exception($"Manual page {page} has no Chinese body");
                if(manualText.Text!=Loc.T(FieldManualContent.Pages[page]))throw new Exception($"Manual page {page} did not use its translation");
            }
            if(running||sidebar.Visible)throw new Exception("The locale audit disturbed the menu state");
            ShowManualPage(0);
            // The language control is the player's route into all of this, so it is pressed for real: English
            // must restore every bound string byte for byte, and Chinese must come back.
            void CheckResonanceChoice()
            {
                int previous=factionChoice.Selected;factionChoice.Select(2);UpdateMenuStartHint();
                if(factionChoice.GetItemText(2)!=Loc.T("Resonance Collective / area control")||!menuStartHint.Text.Contains(Loc.T("Resonance")))throw new Exception("Quick battle Resonance selection failed language refresh");
                factionChoice.Select(previous);UpdateMenuStartHint();
            }
            int englishBound=0,englishMismatch=0;
            languageButton.EmitSignal(Button.SignalName.Pressed);
            if(Loc.Language!=GameLanguage.English)throw new Exception("The language control did not switch to English");
            CheckResonanceChoice();Loc.Verify(ui,ref englishBound,ref englishMismatch);
            if(englishMismatch!=0)throw new Exception($"{englishMismatch} of {englishBound} bound controls did not return to English: {Loc.MismatchSample}");
            GD.Print($"LOCALE_ROUNDTRIP_OK: {englishBound} bound controls returned to their English source");
            languageButton.EmitSignal(Button.SignalName.Pressed);
            if(Loc.Language!=GameLanguage.SimplifiedChinese)throw new Exception("The language control did not switch back to Chinese");
            CheckResonanceChoice();int bound=0,mismatch=0;
            Loc.Verify(ui,ref bound,ref mismatch);
            if(mismatch!=0)throw new Exception($"{mismatch} of {bound} bound controls are not in the table: {Loc.MismatchSample}");
            if(bound<100)throw new Exception($"Only {bound} controls are bound to the translation table");
            foreach(var row in participantRows)for(int index=0;index<Factions.Playable.Count;index++)
                if(row.Faction.GetItemText(index)!=Factions.Name(Factions.Playable[index]))throw new Exception("Participant faction choice failed language round trip");
            if(jevProviderChoice.GetItemText(0)!="Jev"||(LayaAvailable&&jevProviderChoice.GetItemText(1)!="Laya"))throw new Exception("Model brands changed identity during localization");
            int missing=Loc.MissingKeysSeen.Count;
            if(missing!=0){Loc.Report();throw new Exception($"{missing} interface strings reached by the audit have no Chinese translation");}
            GD.Print($"LOCALE_CHROME_OK: {bound} bound controls, every menu, briefing and manual string translated");
            // Every overlay a player can open is opened here, because a translation gap in a panel nobody
            // visits is exactly the kind of thing that ships unnoticed: the replay browser and its four
            // panels, the save panel, the model provider dialog and the AI monitor.
            void Overlays()
            {
                ToggleAiMonitor();
                ShowReplayBrowser();
                ToggleReplayDiagnostics();ToggleReplayDiagnostics();
                ToggleReplayDiff();ToggleReplayDiff();
                ToggleReplayComparison();ToggleReplayComparison();
                ToggleReplayOrders();ToggleReplayOrders();
                ShowJev();jevDialog.Hide();
                string fixture=ProjectSettings.GlobalizePath("user://locale-save-fixture.cfg");
                SaveGame.WriteAtomic(fixture,sim.Snapshot(RulesOnlyModel,tactical,decisionInterval));
                RefreshSaveEntry(fixture);
                try{System.IO.File.Delete(fixture);}catch(Exception){}
            }
            // The match is started for real so the sidebar, event feed and AI report fill themselves in: any
            // string there that goes through the table must be translated too. Literals still written in
            // English are counted by tools/verify_locale.py, which can see them; a runtime lookup cannot.
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);UpdateMenuAiControls();
            if(models.GetItemText(0)!=Loc.T(RulesOnlyModel)||ModelChoiceName(0)!=RulesOnlyModel||interval.Editable)
                throw new Exception("Localized rules-only label changed its model identity or enabled requests");
            languageButton.EmitSignal(Button.SignalName.Pressed);
            if(models.GetItemText(0)!=RulesOnlyModel||ModelChoiceName(0)!=RulesOnlyModel)
                throw new Exception("Rules-only model label did not return to English");
            languageButton.EmitSignal(Button.SignalName.Pressed);
            if(models.GetItemText(0)==RulesOnlyModel||ModelChoiceName(0)!=RulesOnlyModel)
                throw new Exception("Rules-only display and identity were not separated after language switch");
            GD.Print("LOCALE_MODEL_ID_OK: translated rules label, stable identity, no model requests");
            StartMatch();
            if(model!=RulesOnlyModel)throw new Exception("Localized rules-only selection started a model match");
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            UpdateEconomyUI();UpdateAiDiagnostics();
            if(!running||sim==null||sim.Units.Count==0)throw new Exception("The locale audit could not start a match");
            // Every readout a player reads during a match is reached on purpose: a selected combat unit, a
            // selected building, a placement hint, attack-move, a queued catalog state, the AI monitor, a save
            // entry, the training narration and the after-action report.
            foreach(int id in sim.Units.Where(u=>u.Alive&&u.Team==0&&u.Armed&&!u.Building).Take(1).Select(u=>u.Id))
            {selected.Add(id);UpdateEconomyUI();}
            selected.Clear();selected.Add(sim.Base(0).Id);UpdateEconomyUI();
            selected.Clear();
            foreach(Kind kind in new[]{Kind.Barracks,Kind.Turret,Kind.DroneBay}){placing=kind;UpdateEconomyUI();}
            placing=null;attackMove=true;UpdateEconomyUI();attackMove=false;
            ToggleAiMonitor();UpdateAiDiagnostics();ToggleAiMonitor();
            string fixture=ProjectSettings.GlobalizePath("user://locale-fixture.cfg");
            SaveGame.WriteAtomic(fixture,sim.Snapshot(RulesOnlyModel,tactical,decisionInterval));
            RefreshSaveEntry(fixture);
            try{System.IO.File.Delete(fixture);}catch(Exception){}
            Overlays();
            StartTutorial();UpdateTutorialUI();
            if(!feed.Text.Contains(Loc.T(TutorialProgress.Titles[0]))||!feed.Text.Contains(Loc.T(TutorialProgress.Instructions[0])))
                throw new Exception("Guided training bypassed localization for its live title or instruction");
            result.Visible=true;UpdateDebrief();
            // Both drills build their own HUD lines. They are started while a large battlefield is selected,
            // which is the case that used to throw inside the artillery drill.
            mapChoice.Select(Maps.All.Length-1);StartMatch();
            StartSiegeDrill();UpdateSiegeDrill();
            StartNavalTraining();UpdateNavalTrainingUI();
            // Every kind of unit is selected in turn, so every detail line and tooltip is built at least once.
            foreach(var kind in Content.Buildings.Concat(Content.Troops).Distinct())
            {
                var example=sim.Units.FirstOrDefault(u=>u.Kind==kind);
                if(example==null)continue;
                selected.Clear();selected.Add(example.Id);UpdateEconomyUI();
            }
            selected.Clear();placing=null;UpdateEconomyUI();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            int matchMissing=Loc.MissingKeysSeen.Count;
            if(matchMissing!=0){Loc.Report();throw new Exception($"{matchMissing} match strings have no Chinese translation");}
            GD.Print($"LOCALE_MATCH_OK: sidebar, HUD, feed, AI report, save entry, narration and debrief run in Chinese");
            GD.Print($"LOCALE_MANUAL_OK pages={manualPages}: translated bodies and live language roundtrip");
            running=false;
            Loc.Report();
            var battlePopup=battleOptions.GetPopup();
            foreach(var (id,text) in new[]{(7,"Field manual [F1]"),(8,"AI monitor [F8]")})
                if(battlePopup.GetItemText(battlePopup.GetItemIndex(id))!=Loc.T(text))
                    throw new Exception("Battle menu tools did not follow the language switch");
            GD.Print($"LOCALE_AUDIT_OK language={Loc.Store(Loc.Language)} translated={Loc.Translated} bound={bound}");
            QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
    }
}
