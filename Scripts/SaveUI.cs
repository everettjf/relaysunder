using Godot;
using System;
using System.IO;
namespace SignalFront;
public partial class Main
{
    private Button loadMenuButton=null!;
    private void RefreshSaveEntry(string? path=null)
    {
        if(loadMenuButton==null)return;
        path??=SavePath;
        try
        {
            var save=SaveGame.ReadWithBackup(path,out bool recovered);
            loadMenuButton.Disabled=false;
            loadMenuButton.Text=Loc.F("{0} / {1}",Loc.T(recovered?"Recover backup":"Continue"),$"{(int)save.Time/60:00}:{(int)save.Time%60:00}");
            string savedMap=save.Participants==null?Maps.DisplayName(save.MapIndex):Loc.T(save.Battlefield==ParticipantMap.TidalRing?"Tidal Ring":"Convergence");
            loadMenuButton.TooltipText=$"{savedMap} / {Difficulties.Get(save.Difficulty).Name}\n"+
                Loc.F("Credits ${0} / {1}\n",(int)save.Teams[0].Credits,Loc.T(save.Model==RulesOnlyModel?"Local rules":"Hybrid AI"))+
                Loc.T(recovered?"The main save is unavailable. Load the previous backup; the primary file is kept.":"Load your saved skirmish. The battle starts paused.");
        }
        catch(Exception e)
        {
            bool absent=e is FileNotFoundException or DirectoryNotFoundException;
            loadMenuButton.Disabled=true;loadMenuButton.Text=Loc.T(absent?"No saved skirmish":"Save unavailable");
            loadMenuButton.TooltipText=Loc.T(absent?"Press F5 during a skirmish to save. Training cannot be saved.":"The save and its backup could not be read. F9 retries loading and reports the problem.");
        }
    }
    private void AuditSaveEntry()
    {
        string directory=Path.Combine(Path.GetTempPath(),"ra7-save-entry-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);string path=Path.Combine(directory,"quicksave.json");
        try
        {
            RefreshSaveEntry(path);
            if(!loadMenuButton.Disabled||loadMenuButton.Text!="No saved skirmish")throw new Exception("Missing-save menu state incorrect");
            var world=new Simulation(1){ComputerEnabled=false};world.Time=125;
            SaveGame.WriteAtomic(path,world.Snapshot(RulesOnlyModel,true,1));RefreshSaveEntry(path);
            if(loadMenuButton.Disabled||loadMenuButton.Text!="Continue / 02:05"||!loadMenuButton.TooltipText.Contains(Maps.All[1].Name))
                throw new Exception("Save preview does not describe the actual saved match");
            world.Time=200;SaveGame.WriteAtomic(path,world.Snapshot(RulesOnlyModel,true,1));File.WriteAllText(path,"broken");
            RefreshSaveEntry(path);
            if(loadMenuButton.Disabled||loadMenuButton.Text!="Recover backup / 02:05"||File.ReadAllText(path)!="broken")
                throw new Exception("Backup preview missing or mutated primary save");
            File.WriteAllText(path+".bak","broken");RefreshSaveEntry(path);
            if(!loadMenuButton.Disabled||loadMenuButton.Text!="Save unavailable")throw new Exception("Corrupt save advertised as resumable");
            var coastal=new Simulation(participants:new MatchParticipants(MatchParticipants.FreeForAll(6,true).Players,battlefield:ParticipantMap.TidalRing));
            SaveGame.WriteAtomic(path,coastal.Snapshot(RulesOnlyModel,true,1));RefreshSaveEntry(path);
            if(loadMenuButton.Disabled||!loadMenuButton.TooltipText.StartsWith(Loc.T("Tidal Ring")+" /"))
                throw new Exception("Participant save preview shows a classic map instead of the saved coastal map");
            GD.Print("SAVE_ENTRY_OK: absent, valid summary, backup recovery and unreadable save; temporary files only");
        }
        finally{Directory.Delete(directory,true);RefreshSaveEntry();}
    }
    private string SavePath=>ProjectSettings.GlobalizePath("user://saves/quicksave.json");
    private void QuickSave()
    {
        if(nativeMatchAudit||!running||sim.Finished||airControlsFixture||drillMode||navalTraining||tutorial!=null){lastEvent=Loc.T("Save is available during an active skirmish.");return;}
        try{SaveGame.WriteAtomic(SavePath,sim.Snapshot(model,tactical,decisionInterval));lastEvent=Loc.T("Game saved. F9 loads your save.");}
        catch(Exception e){lastEvent=Loc.T("Could not save the game. Check available disk space.");GD.PrintErr("SAVE_FAILED "+e.Message);}
    }
    private void QuickLoad(){if(nativeMatchAudit){lastEvent=Loc.T("Save/load disabled during automated match audit.");return;}LoadSavedGame(SavePath);}
    private void LoadSavedGame(string path)
    {
        try
        {
            var data=SaveGame.ReadWithBackup(path,out bool recovered);
            ApplyLoadedGame(data);
            if(recovered)lastEvent=Loc.T("Recovered the previous quicksave backup. Press Pause to resume. The primary file was kept.");
        }
        catch(Exception e)
        {
            string message=e is FileNotFoundException or DirectoryNotFoundException?"No saved skirmish found. Use F5 during a match.":"Save could not be loaded. It may be damaged or incompatible.";
            if(running)lastEvent=message;else connection.Text=message;
            GD.PrintErr("LOAD_FAILED "+e.Message);
        }
    }
    private void ApplyLoadedGame(SavedGame data)
    {
        var restored=Simulation.Restore(data);
        restored.ExpandingBuildArea=true;
        restored.WideConstructionArea=true;
        restored.VehicleFootprints=true;
        restored.PrismTechnology=true;
        // Finish the old world's recording only after the incoming save validates,
        // and before replacing sim; snapshots, events and hashes must share a world.
        AutoSaveRecording("Save loaded");
        if(replaySession!=null)StopReplayPlayback();
        StopParticipantModels();
        session.Cancel();session.Dispose();session=new();pending=null;
        airControlsFixture=false;sim=restored;difficultyChoice.Select((int)sim.Difficulty);model=data.Model;tactical=data.Tactical;decisionInterval=data.Gap;
        mapChoice.Select(sim.MapIndex);level.Select(tactical?0:1);interval.Value=decisionInterval;
        if(sim.Teams[0].Faction!=Faction.Legacy)factionChoice.Select(Factions.ChoiceOf(sim.Teams[0].Faction));
        int savedModelIndex=-1;
        for(int i=0;i<models.ItemCount;i++)if(ModelChoiceName(i)==model){savedModelIndex=i;break;}
        if(savedModelIndex<0){AddModelChoice(model);savedModelIndex=models.ItemCount-1;}
        models.Select(savedModelIndex);
        selected.Clear();groups.Clear();placing=null;commandFeedbackUntil=-1;attackMove=false;dragging=false;accumulator=0;nextDecision=sim.Time;requests=0;ResetAiMetrics();
        targetingSupport=false;tutorial=null;drillMode=false;navalTraining=false;running=true;paused=true;menu.Visible=false;result.Visible=false;sidebar.Visible=true;
        status=Loc.T("Save loaded / waiting to resume");lastEvent=Loc.T(model==RulesOnlyModel?"Save loaded. Press Pause to resume local rules.":"Save loaded. Press Pause to resume; local AI reconnects on resume.");
        if(sim.Participants!=null)_=ResumeParticipantProviders(sim);
        ResetBattleCamera();
    }

}
