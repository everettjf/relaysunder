// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
using Godot;
using System;
using System.IO;
using System.Linq;
namespace SignalFront;
// Drives the player-facing replay path through the real hotkeys: record a short match, stop and save it,
// play it back through the live renderer, confirm the hash comparison passes and that Escape returns to
// the menu. The headless rule checks cover the format and the session; this covers the wiring.
public partial class Main
{
    private void AuditReplayPlayback()
    {
        var previousSim=sim;bool previousRunning=running,previousPaused=paused;
        try
        {
            models.Clear();models.AddItem(RulesOnlyModel);models.Select(0);
            mapChoice.Select(0);StartMatch();SetProcess(false);
            if(!running||sim.Finished)throw new Exception("Replay audit could not start a match");
            _UnhandledInput(new InputEventKey{Keycode=Key.F6,Pressed=true});
            if(!replayRecording)throw new Exception("F6 did not start recording");
            // Player orders after recording starts are the external inputs the log has to carry; rule-AI
            // orders are deliberately re-derived instead of recorded.
            foreach(var unit in sim.Units.Where(u=>u.Team==0&&u.Ready&&!u.Building).Take(4))
                sim.Order(unit,"move",-1,unit.Position+new Vector2(2,1),"Replay audit order",true);
            for(int i=0;i<200;i++)_Process(1f/30);
            if(replayHashes.Count==0)throw new Exception("Recording captured no world hashes");
            if(sim.Replay.Count==0)throw new Exception("Recording captured no external input");
            _UnhandledInput(new InputEventKey{Keycode=Key.F6,Pressed=true});
            if(replayRecording)throw new Exception("F6 did not stop recording");
            var path=ReplayIO.Newest();
            if(path==null||!File.Exists(path))throw new Exception("Stopping the recording wrote no replay file");
            var log=ReplayIO.Load(path);
            if(log.Entries.Count!=sim.Replay.Count&&log.Entries.Count==0)throw new Exception("Saved replay lost its inputs");
            // F7 opens the browser; the first row is the recording that was just written.
            _UnhandledInput(new InputEventKey{Keycode=Key.F7,Pressed=true});
            if(!replayBrowser.Visible)throw new Exception("F7 did not open the replay browser");
            if(replayEntries.Count==0||replaySelected!=0)throw new Exception("Replay browser listed no recording");
            _UnhandledInput(new InputEventKey{Keycode=Key.Down,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=Key.Up,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=Key.Enter,Pressed=true});
            if(replayBrowser.Visible)throw new Exception("Choosing a recording left the browser open");
            if(replaySession==null)throw new Exception("Choosing a recording did not start playback");
            for(int i=0;i<400&&!replaySession.Finished;i++)_Process(1f/30);
            if(!replaySession.Verified)throw new Exception("Replay playback diverged from the recording: "+replaySession.Status);
            if(!replaySession.Finished)throw new Exception("Replay playback did not reach the end of the recording");
            _UnhandledInput(new InputEventKey{Keycode=Key.Space,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=Key.Key4,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});
            if(replaySession!=null||!menu.Visible)throw new Exception("Escape did not leave replay playback");
            // The browser can delete a recording, and the list refreshes afterwards.
            _UnhandledInput(new InputEventKey{Keycode=Key.F7,Pressed=true});
            if(!replayBrowser.Visible)throw new Exception("F7 did not reopen the replay browser");
            _UnhandledInput(new InputEventKey{Keycode=Key.Delete,Pressed=true});
            if(File.Exists(path))throw new Exception("Delete in the replay browser left the file on disk");
            if(replayEntries.Any(entry=>entry.Path==path))throw new Exception("Deleted recording stayed in the list");
            _UnhandledInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});
            if(replayBrowser.Visible)throw new Exception("Escape did not close the replay browser");
            // Leaving a match while recording must save it rather than dropping it.
            mapChoice.Select(0);StartMatch();SetProcess(false);
            var beforeLeave=ReplayIO.Newest();
            _UnhandledInput(new InputEventKey{Keycode=Key.F6,Pressed=true});
            if(!replayRecording)throw new Exception("F6 did not start the leave-recording fixture");
            sim.Order(sim.Units.First(u=>u.Team==0&&u.Ready&&!u.Building),"move",-1,new Vector2(12,12),"Leave fixture",true);
            for(int frame=0;frame<120;frame++)_Process(1f/30);
            int entriesBefore=sim.Replay.Count;
            ShowMenu();
            if(replayRecording)throw new Exception("Leaving the match kept the recording open");
            var afterLeave=ReplayIO.Newest();
            if(afterLeave==null||afterLeave==beforeLeave)throw new Exception("Leaving the match did not save the recording");
            var left=ReplayIO.Load(afterLeave);
            if(left.Entries.Count!=entriesBefore||left.InitialSnapshot==null)throw new Exception("The auto-saved recording is incomplete");
            try{File.Delete(afterLeave);}catch(Exception){}
            GD.Print($"REPLAY_PLAYBACK_OK inputs={log.Entries.Count} hashes={log.Hashes.Count} ticks={log.Hashes[^1].Tick} recorded-map={Maps.All[log.MapIndex].Name} browser=list/select/play/delete/autosave");
        }
        finally
        {
            replaySession=null;replayRecording=false;replayPaused=false;replaySpeed=1;sim.Recording=false;
            sim=previousSim;running=previousRunning;paused=previousPaused;
        }
    }
}
