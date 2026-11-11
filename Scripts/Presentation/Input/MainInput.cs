// MainInput.cs — 分发 Godot 输入事件和回放快捷操作。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：_UnhandledInput、HandleReplayPlaybackInput。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SignalFront;
// 本分文件负责：分发 Godot 输入事件和回放快捷操作；与同名 partial 类型共享状态。
public partial class Main
{
    public override void _UnhandledInput(InputEvent e)
    {
        if(mapEditor?.Visible==true){mapEditor.HandleShortcut(e);return;}
        if(superCommandDialog?.Visible==true)return;
        if(e is InputEventKey commandKey&&commandKey.Pressed&&!commandKey.Echo&&commandKey.Keycode==Key.Slash&&!commandKey.ShiftPressed)
        {OpenSuperCommand();GetViewport().SetInputAsHandled();return;}
        if(battleOptions.GetPopup().Visible)return;
        // During playback the only controls are pause, speed, hash status and exit: a recorded match has
        // to run exactly as recorded, so orders, selection and camera keys are ignored.
        if(replayUi.Session!=null){HandleReplayPlaybackInput(e);return;}
        // The replay viewer panels stay reachable after playback has been left, so a recorded match can be
        // inspected (diff, comparison, diagnostics) without starting it again.
        if(e is InputEventKey viewerKey&&viewerKey.Pressed&&!viewerKey.Echo)
        {
            if(viewerKey.Keycode==Key.Y){ToggleReplayDiff();return;}
            if(viewerKey.Keycode==Key.J){ToggleReplayComparison();return;}
            if(viewerKey.Keycode==Key.K){ToggleReplayDiagnostics();return;}
        }
        if(e is InputEventKey displayKey&&displayKey.Pressed&&!displayKey.Echo&&displayKey.Keycode==Key.F11)
        {
            ToggleFullscreen();
            GetViewport().SetInputAsHandled();
            return;
        }
        if(quitDialog.Visible||providerDialog?.Visible==true||participantLobby.Visible)return;
        if(campaignMenu.Visible)
        {
            if(e is InputEventKey campaignKey&&campaignKey.Pressed&&campaignKey.Keycode==Key.Escape)campaignMenu.Visible=false;
            return;
        }
        if(mapPicker.Visible)
        {
            if(e is InputEventKey pickerKey&&pickerKey.Pressed&&pickerKey.Keycode==Key.Escape)MapPickerCancel();
            return;
        }
        if(replayBrowser.Visible)
        {
            if(e is InputEventKey browserKey&&browserKey.Pressed&&!browserKey.Echo)
            {
                if(browserKey.Keycode==Key.Escape){replayBrowser.Visible=false;return;}
                if(browserKey.Keycode==Key.Delete){DeleteSelectedReplay();return;}
                if(browserKey.Keycode==Key.Up)SelectReplayRow(replaySelected-1);
                if(browserKey.Keycode==Key.Down)SelectReplayRow(replaySelected+1);
                if(browserKey.Keycode==Key.Enter||browserKey.Keycode==Key.KpEnter)PlayReplayAt(replaySelected);
            }
            return;
        }
        if(e is InputEventKey manualKey&&manualKey.Pressed&&!manualKey.Echo&&(manualKey.Keycode==Key.F1||(fieldManual.Visible&&manualKey.Keycode==Key.Escape))){ToggleFieldManual();return;}
        if(fieldManual.Visible)return;
        if(e is InputEventKey audioKey&&audioKey.Pressed&&!audioKey.Echo&&(audioKey.Keycode==Key.F10||(audioSettings.Visible&&audioKey.Keycode==Key.Escape))){ToggleAudioSettings();return;}
        if(audioSettings.Visible)return;
        if(e is InputEventKey monitor&&monitor.Pressed&&!monitor.Echo&&monitor.Keycode==Key.F8){if(running&&!drillMode&&!sim.Finished)ToggleAiMonitor();return;}
        if(e is InputEventKey saveKey&&saveKey.Pressed&&!saveKey.Echo){if(saveKey.Keycode==Key.F5){QuickSave();return;}if(saveKey.Keycode==Key.F9){QuickLoad();return;}}
        if(e is InputEventKey replayHotkey&&replayHotkey.Pressed&&!replayHotkey.Echo)
        {
            if(replayHotkey.Keycode==Key.F6){ToggleReplayRecording();return;}
            if(replayHotkey.Keycode==Key.F7){ToggleReplayPlayback();return;}
        }
        if(!running||sim.Finished)return;
        if(paused&&e is InputEventMouseButton resumeClick&&resumeClick.Pressed&&resumeClick.ButtonIndex==MouseButton.Left&&PauseResumeBounds.HasPoint(resumeClick.Position))
        {TogglePause();return;}
        if(!paused&&BuildingModeInput(e))return;
        if(CameraInput(e))return;
        if(ParticipantSpectatorInput(e))return;
        if(paused&&e is InputEventKey resumeKey&&resumeKey.Pressed&&!resumeKey.Echo&&resumeKey.Keycode==Key.Pause)
        {TogglePause();return;}
        if(SupportInput(e))return;
        if(StormInput(e))return;
        if(WarheadInput(e))return;
        if(ChronoFieldInput(e))return;
        if(TransportInput(e))return;
        if((!paused||e is InputEventKey{Pressed:true,Keycode:Key.Escape})&&EconomyInput(e))return;
        if(e is InputEventKey k&&k.Pressed&&!k.Echo)
        {
            // Escape opens the battle menu, which suspends play exactly like the original; pause
            // itself moved to the Pause key and Space became the jump-to-last-event key.
            if(k.Keycode==Key.Escape)
            {
                if(CancelSalvage()){lastEvent=Loc.T("Salvage cancelled.");return;}
                if(dragging){dragging=false;return;}
                if(groundTarget!=GroundTarget.None){lastEvent=Loc.T(moveTarget?"Move cancelled.":patrolTarget?"Patrol cancelled.":"Attack-move cancelled.");attackMove=false;return;}
                battleOptions.ShowPopup();return;
            }
            if(k.Keycode==Key.Pause){TogglePause();return;}
            if(k.Keycode==Key.Space){JumpToLastEvent();return;}
            if(paused)return;
            if(KeyPressedFor(k,"select_army"))SelectAll();
            if(KeyPressedFor(k,"autonomy"))Autonomy();
            if(KeyPressedFor(k,"hold"))Hold();
            if(KeyPressedFor(k,"stop"))StopOrder();
            if(KeyPressedFor(k,"guard"))GuardOrder();
            if(KeyPressedFor(k,"deploy"))DeployOrder();
            if(KeyPressedFor(k,"scatter"))ScatterOrder();
            if(KeyPressedFor(k,"attack_move"))BeginGroundTarget(true);
            if(KeyPressedFor(k,"move"))BeginGroundTarget(false);
            if(KeyPressedFor(k,"patrol"))BeginPatrolTarget();
            if(KeyPressedFor(k,"sell"))ToggleBuildingCursorMode(BuildingCursorMode.Sell);
            if(KeyPressedFor(k,"repair"))ToggleBuildingCursorMode(BuildingCursorMode.Repair);
            if(k.Keycode>=Key.Key0&&k.Keycode<=Key.Key9)
                UseControlGroup(k.Keycode==Key.Key0?9:(int)k.Keycode-(int)Key.Key1,k.CtrlPressed||k.MetaPressed,Time.GetTicksMsec(),k.ShiftPressed&&!(k.CtrlPressed||k.MetaPressed));
            if(KeyPressedFor(k,"select_type"))SelectSameType();
            if(k.Keycode is Key.F2 or Key.F3 or Key.F4)UseCameraBookmark((int)k.Keycode-(int)Key.F1+1,k.CtrlPressed||k.MetaPressed);
        }
        if(paused)return;
        if(e is InputEventMouseMotion mm){mouse=mm.Position;}
        if(e is InputEventMouseButton b&&new Rect2(Vector2.Zero,new Vector2(BattleRight,BattleBottom)).HasPoint(b.Position)
            &&!MinimapPanel.HasPoint(b.Position)&&!TopHudContains(b.Position))
        {
            if(b.ButtonIndex==MouseButton.Left)
            {
                if(groundTarget!=GroundTarget.None)
                {
                    if(b.Pressed){dragging=false;IssueBattleOrder(SurfaceUnproject(b.Position),b,false);}
                    return;
                }
                if(b.Pressed){dragging=true;dragStart=b.Position;mouse=b.Position;}
                else if(dragging)
                {
                    bool sameTypeSelection=false;
                    int previousSelection=selected.Count==1?selected.First():-1;
                    dragging=false;
                    var rect=new Rect2(dragStart,b.Position-dragStart).Abs();
                    var candidates=sim.Units.Where(u=>u.Team==LocalOwner&&u.Alive);
                    // Classic scheme: with a selection, a plain left click is an order, not a new selection.
                    if(rect.Size.Length()<=8&&LeftClickOrder(b,candidates))return;
                    selection.OfficeId=-1;if(!b.ShiftPressed)selection.ClearTargets();
                    if(rect.Size.Length()>8)
                    {
                        var boxed=candidates.Where(u=>!u.Building&&rect.Intersects(UnitSelectionBounds(u),true)).ToList();
                        // A band box around an army leaves the harvesters working: they join only when the box
                        // holds nothing else, so sweeping over a refinery never drags miners into a fight.
                        if(boxed.Any(u=>u.Kind!=Kind.Harvester))boxed.RemoveAll(u=>u.Kind==Kind.Harvester);
                        foreach(var u in boxed)selected.Add(u.Id);
                        ShowSelectionFeedback(Loc.F("Units selected: {0}",selected.Count));
                    }
                    else
                    {
                        var hit=b.AltPressed?CycleBuildingPick(candidates,b.Position,previousSelection):PickBattleUnit(candidates,b.Position);
                        if(hit!=null&&(!b.ShiftPressed||!selected.Remove(hit.Id)))selected.Add(hit.Id);
                        if(hit==null&&selected.Count==0&&PickOffice(b.Position) is {} office)SelectOffice(office);
                        // Red Alert 2: a double click selects every unit of that type on screen.
                        ulong now=Time.GetTicksMsec();
                        if(!b.ShiftPressed&&hit!=null&&!hit.Building&&hit.Id==lastLeftClickUnit&&now-lastLeftClickAt<=DoubleClickWindowMilliseconds&&hit.Team==LocalOwner)
                        {SelectAllOfKind(hit);sameTypeSelection=true;}
                        else if(now-lastLeftClickAt>DoubleClickWindowMilliseconds||hit?.Id!=lastLeftClickUnit)
                        {lastLeftClickAt=now;lastLeftClickUnit=hit?.Id??-1;}
                    }
                    if(rect.Size.Length()<=8&&!sameTypeSelection)ShowSelectionFeedback(Loc.F("Units selected: {0}",selected.Count));
                    PlayUnitAcknowledgement("select");
                }
            }
            if(b.ButtonIndex==MouseButton.Right&&!b.Pressed)
            {
                if(rightClickReady)
                {
                    if(leftClickOrders){selection.ClearTargets();selection.OfficeId=-1;PlayCue("click");}
                    else IssueBattleOrder(SurfaceUnproject(b.Position),b,false);
                }
                rightClickReady=false;
            }
        }
    }
    private bool leftClickOrders;
    // Left-click scheme only: a click that is not on one of the player's own units orders the selected troops
    // (move, attack, board, garrison, capture, harvest) or sets the selected producer's rally point. Clicking an
    // own unit still selects it; Shift on the ground queues the order.
    private bool LeftClickOrder(InputEventMouseButton b,System.Collections.Generic.IEnumerable<Unit> own)
    {
        if(!leftClickOrders||b.AltPressed)return false;
        bool troops=selected.Any(id=>sim.Get(id) is {Alive:true,Building:false} u&&u.Team==LocalOwner);
        var hit=PickBattleUnit(own,b.Position);
        if(troops)
        {
            if(hit!=null&&!(hit.Kind==Kind.Lifter&&!selected.Contains(hit.Id)))return false;
            // Shift queues the order exactly like Shift + right click in the default scheme.
            IssueBattleOrder(SurfaceUnproject(b.Position),b,false);
            return true;
        }
        if(hit==null&&SelectedBuilding() is {} factory&&IsProductionBuilding(factory)&&factory.Ready&&PickOffice(b.Position)==null)
        {
            battle.Commands.Execute(new RallyCommand(LocalOwner,factory.Id,SurfaceUnproject(b.Position)),out lastEvent);
            PlayCue("click");return true;
        }
        return false;
    }
    private void HandleReplayPlaybackInput(InputEvent e)
    {
        if(replayUi.Session is not { } replay)return;
        if(e is InputEventKey replayKey&&replayKey.Pressed&&!replayKey.Echo)
        {
            // While the recorded-order list is open the arrows and Enter belong to the list, so a
            // viewer can walk the decisions without the view jumping between them.
            if(replayOrdersVisible&&replayKey.Keycode!=Key.L&&ReplayOrdersKey(replayKey.Keycode))
            {
                GetViewport().SetInputAsHandled();
                return;
            }
            int step=replayKey.ShiftPressed?30*30:5*30;
            switch(replayKey.Keycode)
            {
                case Key.Escape:StopReplayPlayback();break;
                case Key.Space:replayUi.Paused=!replayUi.Paused;lastEvent=Loc.T(replayUi.Paused?"Replay paused.":"Replay running.");break;
                case Key.Key1:replayUi.Speed=1;break;
                case Key.Key2:replayUi.Speed=2;break;
                case Key.Key3:replayUi.Speed=4;break;
                case Key.Key4:replayUi.Speed=8;break;
                case Key.F7:StopReplayPlayback();break;
                case Key.Left:SeekReplay(replay.Sim.TickIndex-step,$"Back {step/30}s");break;
                case Key.Right:SeekReplay(replay.Sim.TickIndex+step,$"Forward {step/30}s");break;
                case Key.Home:SeekReplay(0,"Back to the start");break;
                case Key.End:SeekReplay(replay.DurationTicks,"Jump to the end");break;
                case Key.Comma:SeekReplay(replay.PreviousEntryTick(),"Previous order");break;
                case Key.Period:SeekReplay(replay.NextEntryTick(),"Next order");break;
                case Key.L:ToggleReplayOrders();break;
                case Key.K:ToggleReplayDiagnostics();break;
                case Key.J:ToggleReplayComparison();break;
                case Key.Y:ToggleReplayDiff();break;
                case Key.D:
                {
                    string bundle=ReplayDiagnostics.Write(replay,"manual snapshot",replayUi.Path);
                    lastEvent=Loc.F("Replay diagnostics written to {0}",bundle);
                    break;
                }
                case Key.Equal:ZoomReplay(1);break;
                case Key.Minus:ZoomReplay(-1);break;
            }
            GetViewport().SetInputAsHandled();
            return;
        }
        var timeline=ReplayTimelineRect;
        if(e is InputEventMouseButton replayButton&&replayButton.ButtonIndex==MouseButton.Left)
        {
            if(replayButton.Pressed&&timeline.Grow(4).HasPoint(replayButton.Position))
            {
                // Scrubbing previews the position while the button is held and replays to it on
                // release: seeking is a re-simulation, so doing it on every motion event would stutter.
                replayUi.Scrubbing=true;replayUi.ScrubTick=ReplayTickAt(replayButton.Position.X);replayUi.Paused=true;
                lastEvent=Loc.F("Scrub to {0} of {1}",TimeText(replayUi.ScrubTick),TimeText(replay.DurationTicks));
            }
            else if(!replayButton.Pressed&&replayUi.Scrubbing)
            {
                replayUi.Scrubbing=false;SeekReplay(replayUi.ScrubTick,"Scrubbed");
            }
            GetViewport().SetInputAsHandled();
            return;
        }
        if(e is InputEventMouseButton wheel&&(wheel.ButtonIndex==MouseButton.WheelUp||wheel.ButtonIndex==MouseButton.WheelDown))
        {
            if(wheel.Pressed)ZoomReplay(wheel.ButtonIndex==MouseButton.WheelUp?1:-1);
            GetViewport().SetInputAsHandled();
            return;
        }
        if(e is InputEventMouseMotion replayMotion)
        {
            bool overlapping=timeline.Grow(4).HasPoint(replayMotion.Position);
            if(replayUi.Scrubbing)
            {
                replayUi.ScrubTick=ReplayTickAt(replayMotion.Position.X);
                var (nearest,label)=NearestReplayOrder(replayUi.ScrubTick);
                lastEvent=Loc.F("Scrub to {0} of {1} / nearest order {2}",TimeText(replayUi.ScrubTick),TimeText(replay.DurationTicks),label);
                _=nearest;
            }
            int hover=overlapping?ReplayTickAt(replayMotion.Position.X):-1;
            if(hover!=replayUi.HoverTick)
            {
                replayUi.HoverTick=hover;
                if(hover>=0)
                {
                    var (nearest,label)=NearestReplayOrder(hover);
                    lastEvent=Loc.F("Timeline {0} / nearest order {1}",TimeText(hover),label);
                    _=nearest;
                }
            }
            return;
        }
        return;
    }

}
