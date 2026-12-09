// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// SessionSettings.cs — 加载和保存本地会话设置。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：LoadSessionSettings、SaveSessionSettings。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;

namespace SignalFront;

public partial class Main
{
    private const string PlayerSessionFile = "user://session.cfg";
    public static string SessionPath = PlayerSessionFile;
    public int SavedMap = Maps.DefaultIndex, SavedFaction, SavedDifficulty = 1, SavedLevel;
    public string SavedModelName = "";
    public float SavedInterval = 1;
    public bool SavedFullscreen = true, SavedManualTipSeen;
    private bool sessionLoaded;
    private static bool SessionRestoreEnabled => OS.GetCmdlineUserArgs().Length == 0 || SessionPath != PlayerSessionFile;

    public void ReloadSessionSettings()
    {
        sessionLoaded = false;
        LoadSessionSettings();
    }

    /// <summary>The model list is populated asynchronously. Keep the desired name for ApplyModelList.</summary>
    private void LoadSessionSettings()
    {
        if (sessionLoaded || !SessionRestoreEnabled) return;
        sessionLoaded = true;
        using var cfg = new ConfigFile();
        if (cfg.Load(SessionPath) != Error.Ok) return;
        int Restore(OptionButton control,string key,int fallback)
        {
            int index = Math.Clamp(cfg.GetValue("setup",key,fallback).AsInt32(),0,control.ItemCount - 1);
            control.Select(index);
            return index;
        }
        SavedMap = Restore(mapChoice,"map",Maps.DefaultIndex);
        if (!cfg.HasSectionKey("setup","atlas_revision") && SavedMap < WorldAtlas.FirstIndex)
            mapChoice.Select(SavedMap = Maps.DefaultIndex);
        SavedFaction = Restore(factionChoice,"faction",0);
        SavedDifficulty = Restore(difficultyChoice,"difficulty",1);
        SavedLevel = Restore(level,"level",0);
        SavedInterval = (float)Math.Clamp(cfg.GetValue("setup","interval",interval.Value).AsDouble(),interval.MinValue,interval.MaxValue);
        interval.Value = SavedInterval;
        SavedModelName = LegacyModelDiagnostics ? cfg.GetValue("setup","model_name",RulesOnlyModel).AsString() : RulesOnlyModel;
        SavedManualTipSeen = cfg.GetValue("firstRun","manualTipSeen",false).AsBool();
        SavedFullscreen = cfg.GetValue("display","fullscreen",true).AsBool();
        SetStartingFunds(cfg.GetValue("setup","starting_credits",startingFunds).AsInt32());
        SyncMapEntry();
        UpdateMenuStartHint();
        GD.Print($"SESSION_RESTORED map={SavedMap} faction={SavedFaction} difficulty={SavedDifficulty} model={SavedModelName} manualTipSeen={SavedManualTipSeen}");
    }

    private void SaveSessionSettings()
    {
        if (!SessionRestoreEnabled || mapChoice == null) return;
        using var cfg = new ConfigFile();
        SavedMap = mapChoice.Selected;
        SavedFaction = factionChoice.Selected;
        SavedDifficulty = difficultyChoice.Selected;
        SavedLevel = level.Selected;
        SavedInterval = (float)interval.Value;
        SavedFullscreen = GetWindow().Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen;
        if (!LegacyModelDiagnostics) SavedModelName = RulesOnlyModel;
        else if (models.Selected >= 0) SavedModelName = ModelChoiceName(models.Selected);
        cfg.SetValue("setup","map",SavedMap);
        cfg.SetValue("setup","atlas_revision",1);
        cfg.SetValue("setup","faction",SavedFaction);
        cfg.SetValue("setup","difficulty",SavedDifficulty);
        cfg.SetValue("setup","level",SavedLevel);
        cfg.SetValue("setup","interval",SavedInterval);
        cfg.SetValue("setup","model_name",SavedModelName);
        cfg.SetValue("setup","starting_credits",startingFunds);
        cfg.SetValue("firstRun","manualTipSeen",SavedManualTipSeen);
        cfg.SetValue("display","fullscreen",SavedFullscreen);
        if (cfg.Save(SessionPath) != Error.Ok) GD.PushWarning("Could not save session settings.");
    }
}
