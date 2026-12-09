// ReplayUiController.cs — 连接录制、保存、播放、跳转与回放界面。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：ToggleReplayRecording、AutoSaveRecording、StopReplayRecording、ToggleReplayPlayback。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
// 本分文件负责：连接录制、保存、播放、跳转与回放界面；与同名 partial 类型共享状态。
public partial class Main
{
    // F6 toggles recording. The log is written next to the player's settings when recording stops.
    // The path of the last recording saved this session, so tests and the event feed can name the file
    // instead of guessing which one is newest.
    private int recordingStartTick;
    private (string Path,int Start,int End)? matchRecording;
    public string LastSavedReplayPath = "";
    private void ToggleReplayRecording()
    {
        if (!running || sim.Finished)
        {
            lastEvent = Loc.T("Start a match before recording a replay.");
            return;
        }

        if (!recording.Active)
        {
            recordingStartTick=sim.TickIndex;
            recording.Start(sim, model, tactical, decisionInterval, !(airControlsFixture || drillMode || (tutorial != null && tutorial.Stage != 10)));
            lastEvent = Loc.T("Recording a replay. It is saved when you stop, when the match ends, or when you leave.");
            return;
        }

        StopReplayRecording("Recording stopped");
    }

    // A recording is never silently lost: the match ending, leaving for the menu, quitting the game and
    // closing the window all save it first. The log is built from the snapshot captured when recording
    // started, so it stays valid even after the match has finished.
    private void AutoSaveRecording(string reason)
    {
        if (recording.Active)
            StopReplayRecording(reason);
    }

    private void StopReplayRecording(string reason)
    {
        var log = recording.Finish(sim, model, tactical, decisionInterval);
        try
        {
            var path = ReplayIO.Save(log);
            LastSavedReplayPath = path;
            // Keep the segment containing the observed event when F6 starts another segment later.
            if(matchRecording is not { } previous || firstHomeContactTick is not { } contact ||
                contact<previous.Start || contact>previous.End)
                matchRecording=(path,recordingStartTick,log.Hashes.Count==0?recordingStartTick:log.Hashes[^1].Tick);
            lastEvent = Loc.F("{0}: replay saved ({1} inputs, {2} hash samples) as {3}", reason, log.Entries.Count, log.Hashes.Count, System.IO.Path.GetFileName(path));
            GD.Print($"REPLAY_SAVED path={path} entries={log.Entries.Count} hashes={log.Hashes.Count}");
        }
        catch (Exception error)
        {
            lastEvent = Loc.F("Replay could not be saved: {0}", error.Message);
            GD.PrintErr(error);
        }
    }

    // F7 opens the replay browser; a chosen recording plays back through the live renderer.
    private void ToggleReplayPlayback()
    {
        if (replayUi.Session != null)
        {
            StopReplayPlayback();
            return;
        }

        ShowReplayBrowser();
    }

    private void StartReplayPlayback(string path, ReplayLog log)
    {
        try
        {
            var playback = new ReplaySession(log);
            TransitionBattle(playback.Sim, BattleMode.Replay, "Playback started");
            spectatorOwner = -1;
            replayUi.Session = playback;
            replayUi.Path = path;
            ResetBattleCamera();
            lastEvent = Loc.F("Replay: {0} / {1} inputs / {2}. Space pauses, 1-4 set speed, arrows seek, , and . step orders, Home/End jump, +/- or the wheel zoom the timeline, L lists the recorded orders, D writes a diagnostics bundle, Esc exits.", BattleMapName, log.Entries.Count, TimeText(replayUi.Session.DurationTicks));
            GD.Print($"REPLAY_PLAYING path={path} entries={log.Entries.Count} hashes={log.Hashes.Count}");
        }
        catch (Exception error)
        {
            lastEvent = "Replay could not be read: " + error.Message;
            GD.PrintErr(error);
        }
    }

    // Seeking replays the recording to the requested point, so the hash comparison still guards the jump.
    private void SeekReplay(int tick, string label)
    {
        if (replayUi.Session == null)
            return;
        replayUi.Session.SeekTo(tick);
        sim = replayUi.Session.Sim;
        lastEvent = Loc.F("{0}: {1} of {2}", label, TimeText(replayUi.Session.Sim.TickIndex), TimeText(replayUi.Session.DurationTicks)) + (replayUi.Session.Verified ? "" : Loc.T(" (hash mismatch)"));
    }

    private static string TimeText(int ticks) => $"{(int)(ticks / 30) / 60:00}:{(int)(ticks / 30) % 60:00}";
    private void StopReplayPlayback()
    {
        if(debriefReview is { } review)
        {
            TransitionBattle(review.World,BattleMode.Live,"Battle review closed");
            firstHomeContactTick=review.Contact;barracksReadyAtContact=review.BarracksReady;
            matchRecording=review.Recording;
            ResetBattleCamera();
            result.Visible=true;sidebar.Visible=false;
            UpdateDebrief();
            return;
        }
        var status = replayUi.Session?.Status ?? "";
        lastEvent = status.Length > 0 ? Loc.T(status) : Loc.T("Replay stopped.");
        ShowMenu();
    }

    private void ResetReplayPlaybackState()
    {
        debriefReview=null;
        replayUi.Session = null;
        replayUi.Paused = false;
        replayUi.Speed = 1;
        replayUi.Scrubbing = false;
        replayUi.HoverTick = -1;
        replayOrdersVisible = false;
        replayOrdersPanel.Visible = false;
        replayOrdersHighlight = -1;
        replayUi.DiagnosticTick = -1;
        replayUi.Path = "";
        replayUi.ZoomLevel = 0;
    }

    // A thin timeline across the bottom of the battlefield while a replay plays: progress, playhead and a
    // mark for every recorded order, so a viewer can see where the decisions are and jump between them.
    // One definition of the timeline geometry, shared by drawing and by the mouse handling, so a click
    // cannot land somewhere other than the track that is drawn. A match of an hour would otherwise crowd
    // hundreds of order marks into a few hundred pixels, so the track can zoom to a window around the
    // playhead; the whole recording stays visible as a thin context strip above it.
    private Rect2 ReplayTimelineRect => new(8, BattleBottom - 7, Mathf.Max(48, BattleRight - 16), 5);
    private Rect2 ReplayContextRect => new(8, BattleBottom - 6, Mathf.Max(48, BattleRight - 16), 3);
    private int ReplayDuration => replayUi.Session?.DurationTicks ?? 0;
    private int[] ReplayZoomSpans => ReplayTimelineGeometry.ZoomSpans(ReplayDuration);
    private int ReplaySpan => ReplayTimelineGeometry.Span(ReplayDuration, replayUi.ZoomLevel);
    private int ReplayMaxZoomLevel => ReplayZoomSpans.Length;
    private int ReplayViewStart => ReplayTimelineGeometry.ViewStart(ReplayDuration, ReplaySpan, replayUi.Scrubbing ? replayUi.ScrubTick : replayUi.Session?.Sim.TickIndex ?? 0);

    private float ReplayXForTick(int tick, Rect2 rect) => ReplayTimelineGeometry.XForTick(tick, rect, ReplaySpan, ReplayViewStart);
    private int ReplayTickAt(float x) => replayUi.Session == null ? 0 : ReplayTimelineGeometry.TickAt(x, ReplayTimelineRect, ReplayDuration, ReplaySpan, ReplayViewStart);
    private void ZoomReplay(int direction)
    {
        int previous = replayUi.ZoomLevel;
        replayUi.ZoomLevel = Math.Clamp(replayUi.ZoomLevel + direction, 0, ReplayMaxZoomLevel);
        if (replayUi.ZoomLevel != previous)
            lastEvent = Loc.F("Timeline view {0}-{1} of {2}", TimeText(ReplayViewStart), TimeText(ReplayViewStart + ReplaySpan), TimeText(ReplayDuration));
    }

    // The recorded order nearest a tick, used for the hover readout and the highlighted notch.
    private (int Tick, string Label) NearestReplayOrder(int tick)
    {
        if (replayUi.Session == null || replayUi.Session.Log.Entries.Count == 0)
            return (0, "");
        var best = replayUi.Session.Log.Entries[0];
        int bestDistance = Math.Abs(best.Tick - tick);
        foreach (var entry in replayUi.Session.Log.Entries)
        {
            int distance = Math.Abs(entry.Tick - tick);
            if (distance < bestDistance)
            {
                best = entry;
                bestDistance = distance;
            }
        }

        return (best.Tick, $"{TimeText(best.Tick)} {best.Action} unit {best.UnitId}");
    }

    private void DrawReplayTimeline()
    {
        if (replayUi.Session == null || !running)
            return;
        float left = 8, right = Mathf.Max(left + 40, BattleRight - 8), y = BattleBottom - 7, height = 5;
        var track = new Rect2(left, y, right - left, height);
        int duration = ReplayDuration, span = ReplaySpan, viewStart = ReplayViewStart;
        // Whole-recording context strip with a bracket for the visible window.
        if (span < duration)
        {
            DrawRect(ReplayContextRect, new Color(ink, .8f));
            float bracketStart = left + (right - left) * Mathf.Clamp((float)viewStart / duration, 0, 1);
            float bracketWidth = (right - left) * Mathf.Clamp((float)span / duration, 0, 1);
            DrawRect(new Rect2(bracketStart, ReplayContextRect.Position.Y, Mathf.Max(2, bracketWidth), ReplayContextRect.Size.Y), new Color(UiPalette.Accent, .75f));
        }

        DrawRect(track, new Color(ink, .85f));
        int playhead = replayUi.Scrubbing ? replayUi.ScrubTick : replayUi.Session.Sim.TickIndex;
        float head = ReplayXForTick(playhead, track);
        DrawRect(new Rect2(left + 1, y + 1, Mathf.Max(0, head - left - 1), height - 2), UiPalette.Accent);
        foreach (var entry in replayUi.Session.Log.Entries)
        {
            if (entry.Tick < viewStart || entry.Tick > viewStart + span)
                continue;
            float x = ReplayXForTick(entry.Tick, track);
            DrawRect(new Rect2(x, y - 2, 1, height + 4), new Color(1, 1, 1, .55f));
        }

        if (replayUi.HoverTick >= 0)
        {
            var(tick, _) = NearestReplayOrder(replayUi.HoverTick);
            float mark = ReplayXForTick(tick, track);
            DrawRect(new Rect2(mark - 1, y - 5, 2, height + 10), new Color(1, 1, 1, .85f));
        }

        DrawRect(new Rect2(head - 1, y - 3, 2, height + 6), replayUi.Scrubbing ? new Color(1, 1, 1, 1) : new Color(1, 1, 1, .95f));
        // The nearest order is also labelled on the canvas, so a viewer does not have to read the event
        // feed to know what a mark is.
        if ((replayUi.HoverTick >= 0 || replayUi.Scrubbing) && playhead >= 0)
        {
            var(tick, label) = NearestReplayOrder(replayUi.Scrubbing ? replayUi.ScrubTick : replayUi.HoverTick);
            if (label.Length > 0)
            {
                var font = Loc.File;
                var text = $"{label}  /  view {TimeText(viewStart)}-{TimeText(viewStart + span)}";
                float width = font.GetStringSize(text, HorizontalAlignment.Left, -1, 11).X;
                float boxX = Mathf.Clamp(ReplayXForTick(tick, track) - width * .5f, 4, Mathf.Max(4, BattleRight - width - 8));
                DrawRect(new Rect2(boxX - 6, y - 30, width + 12, 18), new Color(0, 0, 0, .78f));
                DrawString(font, new Vector2(boxX, y - 17), text, HorizontalAlignment.Left, -1, 11, new Color(1, 1, 1, .95f));
            }
        }
    }

    private void ProcessReplayFrame()
    {
        if (replayUi.Session is not { } replay)
            return;
        // Playback: each simulated step applies the recorded inputs for that tick, then runs the
        // same rule layer the live match ran, through the shared ReplaySession.
        if (!replayUi.Paused)
            while (accumulator >= 1f / 30 && !replay.Finished)
            {
                for (int step = 0; step < replayUi.Speed && !replay.Finished; step++)
                {
                    unitPoses.CaptureBeforeTick(replay.Sim);
                    replay.Step();
                }
                accumulator -= 1f / 30;
            }
        else
            accumulator = 0;
        UpdateReplayOrdersHighlight();
        if (!replay.Verified && replayUi.DiagnosticTick != replay.DivergentTick)
        {
            replayUi.DiagnosticTick = replay.DivergentTick;
            string bundle = ReplayDiagnostics.Write(replay, "in-game playback", replayUi.Path);
            lastEvent = Loc.F("Replay diverged at {0}:{1}. Diagnostics written to {2}", $"{(int)(replay.DivergentTick / 30) / 60:00}", $"{(int)(replay.DivergentTick / 30) % 60:00}", bundle);
            GD.Print($"REPLAY_DIAGNOSTICS path={bundle} tick={replay.DivergentTick}");
        }

        if (replay.Finished)
            lastEvent = Loc.T(replay.Status);
        string window = ReplaySpan < ReplayDuration ? Loc.F(" / view {0}-{1}", TimeText(ReplayViewStart), TimeText(ReplayViewStart + ReplaySpan)) : "";
        UpdateParticipantView();
        hud.Text = Loc.F("REPLAY / {0} / {1} of {2} / {3}% / x{4}{5}{6}", BattleMapName.ToUpperInvariant(), TimeText(sim.TickIndex), TimeText(replay.DurationTicks), replay.ProgressPercent, replayUi.Speed, window, Loc.T(replayUi.Paused ? " / PAUSED" : "")) + (replay.Verified ? "" : " / HASH MISMATCH");
        UpdateEconomyUI();
        QueueRedraw();
        return;
    }
}
