// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// SessionSettings.cs — 加载和保存本地会话设置。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：LoadSessionSettings、SaveSessionSettings。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;
// What the game remembers between runs: the setup the player last chose and whether they have been shown the
// manual's review page. Developer audits skip both reading and writing it, so a test run can never depend on
// or disturb the player's own session.
public partial class Main
{
    // Overridable so a check can round-trip through a temporary file.
    public static string SessionPath="user://session.cfg";
    public int SavedMap,SavedFaction,SavedDifficulty,SavedLevel;
    // The model is remembered by name: the list is filled asynchronously after start-up, so an index would
    // point at nothing when the session is restored.
    public string SavedModelName=RulesOnlyModel;
    public float SavedInterval=1;
    public bool SavedFullscreen,SavedManualTipSeen;
    private bool sessionLoaded;
    // Audits run with command-line arguments, so they neither read nor write the player's session file; a
    // check that points SessionPath at a fixture gets the real code path without touching it.
    private static bool SessionRestoreEnabled=>OS.GetCmdlineUserArgs().Length==0||SessionPath!="user://session.cfg";
    // Re-reads the file, for a check that needs to observe the round-trip.
    public void ReloadSessionSettings(){sessionLoaded=false;LoadSessionSettings();}
    private void LoadSessionSettings()
    {
        if(!SessionRestoreEnabled||sessionLoaded)return;
        sessionLoaded=true;
        try
        {
            var config=new ConfigFile();
            if(config.Load(SessionPath)!=Error.Ok)return;
            SetStartingFunds(config.GetValue("setup","starting_credits",5000).AsInt32());
            SavedMap=config.GetValue("setup","map",Maps.DefaultIndex).AsInt32();
            if(config.GetValue("setup","atlas_revision",0).AsInt32()==0&&SavedMap<WorldAtlas.FirstIndex)SavedMap=Maps.DefaultIndex;
            SavedFaction=config.GetValue("setup","faction",0).AsInt32();
            SavedDifficulty=config.GetValue("setup","difficulty",1).AsInt32();
            SavedModelName=LegacyModelDiagnostics?config.GetValue("setup","model_name",RulesOnlyModel).AsString():RulesOnlyModel;
            SavedLevel=config.GetValue("setup","level",0).AsInt32();
            SavedInterval=config.GetValue("setup","interval",1f).AsSingle();
            SavedManualTipSeen=config.GetValue("firstRun","manualTipSeen",false).AsBool();
            SavedFullscreen=config.GetValue("display","fullscreen",true).AsBool();
            if(mapChoice.ItemCount>0)mapChoice.Select(Math.Clamp(SavedMap,0,mapChoice.ItemCount-1));
            if(factionChoice.ItemCount>0)factionChoice.Select(Math.Clamp(SavedFaction,0,factionChoice.ItemCount-1));
            if(difficultyChoice.ItemCount>0)difficultyChoice.Select(Math.Clamp(SavedDifficulty,0,difficultyChoice.ItemCount-1));
            if(level.ItemCount>0)level.Select(Math.Clamp(SavedLevel,0,level.ItemCount-1));
            interval.Value=Math.Clamp(SavedInterval,.25f,4f);
            GD.Print($"SESSION_RESTORED map={mapChoice.Selected} faction={factionChoice.Selected} difficulty={difficultyChoice.Selected} model={SavedModelName} manualTipSeen={SavedManualTipSeen}");
        }
        catch(Exception error){GD.PrintErr(error);}
    }
    private void SaveSessionSettings()
    {
        if(!SessionRestoreEnabled)return;
        try
        {
            var config=new ConfigFile();
            config.SetValue("setup","starting_credits",startingFunds);
            config.SetValue("setup","map",mapChoice.Selected);
            config.SetValue("setup","atlas_revision",1);
            config.SetValue("setup","faction",factionChoice.Selected);
            config.SetValue("setup","difficulty",difficultyChoice.Selected);
            config.SetValue("setup","model_name",models.Selected>=0?ModelChoiceName(models.Selected):SavedModelName);
            config.SetValue("setup","level",level.Selected);
            config.SetValue("setup","interval",(float)interval.Value);
            config.SetValue("firstRun","manualTipSeen",SavedManualTipSeen);
            config.SetValue("display","fullscreen",SavedFullscreen);
            config.Save(SessionPath);
        }
        catch(Exception error){GD.PrintErr(error);}
    }
}
