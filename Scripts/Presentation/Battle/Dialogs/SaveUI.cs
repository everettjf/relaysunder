// SaveUI.cs — 提供快速存取档并在校验成功后切换世界。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：RefreshSaveEntry、QuickSave、QuickLoad、LoadSavedGame。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
using System;
using System.IO;

namespace SignalFront;
// 本分文件负责：提供快速存取档并在校验成功后切换世界；与同名 partial 类型共享状态。
public partial class Main
{
    private Button loadMenuButton = null!;
    private void RefreshSaveEntry(string? path = null)
    {
        if (loadMenuButton == null)
            return;
        path ??= SavePath;
        try
        {
            var save = SaveGame.ReadWithBackup(path, out bool recovered);
            loadMenuButton.Disabled = false;
            loadMenuButton.Text = Loc.F("{0} / {1}", Loc.T(recovered ? "Recover backup" : "Continue"), $"{(int)save.Time / 60:00}:{(int)save.Time % 60:00}");
            string savedMap = save.CustomMap?.Definition.Name ?? (save.Participants == null ? Maps.DisplayName(save.MapIndex) : Loc.T(ParticipantBattlefield.Name(save.Battlefield)));
            loadMenuButton.TooltipText = $"{savedMap} / {Difficulties.Get(save.Difficulty).Name}\n" + Loc.F("Credits ${0} / {1}\n", (int)save.Teams[0].Credits, Loc.T(!LegacyModelDiagnostics || save.Model == RulesOnlyModel ? "Local rules" : "Hybrid AI")) + Loc.T(recovered ? "The main save is unavailable. Load the previous backup; the primary file is kept." : "Load your saved skirmish. The battle starts paused.");
        }
        catch (Exception e)
        {
            bool absent = e is FileNotFoundException or DirectoryNotFoundException;
            loadMenuButton.Disabled = true;
            loadMenuButton.Text = Loc.T(absent ? "No saved skirmish" : "Save unavailable");
            loadMenuButton.TooltipText = Loc.T(absent ? "Press F5 during a skirmish to save. Training cannot be saved." : "The save and its backup could not be read. F9 retries loading and reports the problem.");
        }
    }

    private string SavePath => ProjectSettings.GlobalizePath("user://saves/quicksave.json");

    private void QuickSave()
    {
        if (metrics.nativeMatchAudit || !running || sim.Finished || airControlsFixture || drillMode || navalTraining || tutorial != null)
        {
            lastEvent = Loc.T("Save is available during an active skirmish.");
            return;
        }

        try
        {
            SaveGame.WriteAtomic(SavePath, sim.Snapshot(model, tactical, decisionInterval));
            lastEvent = Loc.T("Game saved. F9 loads your save.");
        }
        catch (Exception e)
        {
            lastEvent = Loc.T("Could not save the game. Check available disk space.");
            GD.PrintErr("SAVE_FAILED " + e.Message);
        }
    }

    private void QuickLoad()
    {
        if (metrics.nativeMatchAudit)
        {
            lastEvent = Loc.T("Save/load disabled during automated match audit.");
            return;
        }

        LoadSavedGame(SavePath);
    }

    private void LoadSavedGame(string path)
    {
        try
        {
            var data = SaveGame.ReadWithBackup(path, out bool recovered);
            ApplyLoadedGame(data);
            if (recovered)
                lastEvent = Loc.T("Recovered the previous quicksave backup. Press Pause to resume. The primary file was kept.");
        }
        catch (Exception e)
        {
            string message = e is FileNotFoundException or DirectoryNotFoundException ? "No saved skirmish found. Use F5 during a match." : "Save could not be loaded. It may be damaged or incompatible.";
            if (running)
                lastEvent = message;
            else
                connection.Text = message;
            GD.PrintErr("LOAD_FAILED " + e.Message);
        }
    }

    private void ApplyLoadedGame(SavedGame data)
    {
        // Unsupported legacy connections cannot resume inference through an old save.
        // Replay restoration does not use this live-game migration path.
        if(!LegacyModelDiagnostics&&data.Participants!=null)
            data.Participants=data.Participants.Select(seat=>SupportedLiveParticipant(seat,LayaAvailable)).ToArray();
        var restored = Simulation.Restore(data);
        restored.ExpandingBuildArea = true;
        restored.WideConstructionArea = true;
        restored.VehicleFootprints = true;
        restored.PrismTechnology = true;
        // Finish the old world's recording only after the incoming save validates,
        // and before replacing sim; snapshots, events and hashes must share a world.
        TransitionBattle(restored, BattleMode.Loaded, "Save loaded");
        difficultyChoice.Select((int)sim.Difficulty);
        model = LegacyModelDiagnostics ? data.Model : RulesOnlyModel;
        tactical = data.Tactical;
        decisionInterval = data.Gap;
        mapChoice.Select(sim.MapIndex);
        level.Select(tactical ? 0 : 1);
        interval.Value = decisionInterval;
        if (sim.Teams[LocalOwner].Faction != Faction.Legacy)
            factionChoice.Select(Factions.ChoiceOf(sim.Teams[LocalOwner].Faction));
        int savedModelIndex = -1;
        for (int i = 0; i < models.ItemCount; i++)
            if (ModelChoiceName(i) == model)
            {
                savedModelIndex = i;
                break;
            }

        if (savedModelIndex < 0)
        {
            AddModelChoice(model);
            savedModelIndex = models.ItemCount - 1;
        }

        models.Select(savedModelIndex);
        nextDecision = sim.Time;
        status = Loc.T("Save loaded / waiting to resume");
        lastEvent = Loc.T(model == RulesOnlyModel ? "Save loaded. Press Pause to resume local rules." : "Save loaded. Press Pause to resume; local AI reconnects on resume.");
        if (sim.Participants != null)
            _ = ResumeParticipantProviders(sim);
        ResetBattleCamera();
    }
}
