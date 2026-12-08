// UiLayoutAudit.cs — 汇集界面布局与交互审计入口。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditUiLayout。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：汇集界面布局与交互审计入口；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditUiLayout()
    {
        try
        {
            if(!ProjectSettings.GetSetting("display/window/dpi/allow_hidpi").AsBool()||
               ProjectSettings.GetSetting("display/window/stretch/mode").AsString()!="canvas_items"||
               ProjectSettings.GetSetting("display/window/stretch/aspect").AsString()!="expand"||
               ProjectSettings.GetSetting("display/window/size/window_width_override").AsInt32()<1600||
               ProjectSettings.GetSetting("display/window/size/window_height_override").AsInt32()<1000)
                throw new Exception("High-resolution display defaults missing");
            GD.Print("DISPLAY_DEFAULTS_OK: HiDPI, native canvas rendering, window override at least 1600x1000");
            string? menuContrast=null;string? menuRowFailure=null;string? menuPickerContrast=null;string? lobbyContrast=null;
            running=true;menu.Visible=false;sidebar.Visible=true;UpdateEconomyUI();
            await AuditResizeLayout();
            // Session setup round-trips through its file (the audit skips the player's own session file).
            string previousSessionPath=SessionPath;
            SessionPath=ProjectSettings.GlobalizePath("user://session-fixture.cfg");
            mapChoice.Select(3);factionChoice.Select(1);difficultyChoice.Select(0);SetStartingFunds(10000);
            SaveSessionSettings();
            mapChoice.Select(0);factionChoice.Select(0);difficultyChoice.Select(2);SetStartingFunds(1200);
            ReloadSessionSettings();
            if(mapChoice.Selected!=3||factionChoice.Selected!=1||difficultyChoice.Selected!=0||startingFunds!=10000||fundsChoices.Any(c=>StartingFundsOptions[c.Selected]!=10000))
                throw new Exception($"Session settings did not round-trip (map {mapChoice.Selected}, faction {factionChoice.Selected}, difficulty {difficultyChoice.Selected})");
            mapChoice.Select(0);factionChoice.Select(0);difficultyChoice.Select(1);SetStartingFunds(5000);SyncMapEntry();UpdateMenuStartHint();
            try{System.IO.File.Delete(SessionPath);}catch(System.Exception){}
            SessionPath=previousSessionPath;
            AuditPauseInteraction();
            AuditEconomyGuidance();
            AuditSaveEntry();
            AuditSaveRecoveryUi();
            AuditCoreAlertUi();
            await AuditBattleMenu();
            paused=false;dragging=panningBattle=true;ToggleFieldManual();
            if(dragging||panningBattle)throw new Exception("Manual retained an interrupted drag");
            if(!fieldManual.Visible||!paused)throw new Exception("Field manual failed to pause");
            var manualZoom=camera.Zoom;
            _Input(new InputEventKey{Keycode=Key.Equal,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=Key.Space,Pressed=true});
            if(camera.Zoom!=manualZoom||!paused)throw new Exception("Manual leaked gameplay input");
            ShowManualPage(2);
            if(!manualText.Text.Contains("Tidebreaker"))throw new Exception("Air/sea manual page missing");
            // The review guide is a page of its own, reachable through its tab, and it must name the keys a
            // player needs for a replay review rather than describing the feature abstractly.
            if(manualTabs.Length!=6)throw new Exception($"The manual has {manualTabs.Length} tabs, expected six");
            manualTabs[5].EmitSignal(Button.SignalName.Pressed);
            if(!manualText.Text.Contains("RECORD AND WATCH")||!manualText.Text.Contains("FIND A MOMENT")||
               !manualText.Text.Contains("WHEN SOMETHING LOOKS WRONG")||!manualText.Text.Contains("FOR TUNING RUNS"))
                throw new Exception("The replay review page is missing one of its sections");
            foreach(var key in new[]{"F6","F7","K ","J ","Y ","L ","--replay-verify","--replay-storage"})
                if(!manualText.Text.Contains(key))throw new Exception($"The replay review page does not mention {key}");
            // First-run tip: shown until the review page has been opened, gone afterwards.
            SavedManualTipSeen=false;UpdateMenuStartHint();
            if(!menuStartHint.TooltipText.Contains("F1 opens the manual"))
                throw new Exception($"The first-run tip is missing from the start hint: {menuStartHint.Text}");
            manualTabs[5].EmitSignal(Button.SignalName.Pressed);
            if(!SavedManualTipSeen)throw new Exception("Opening the review page did not record the tip as seen");
            UpdateMenuStartHint();
            if(menuStartHint.TooltipText.Contains("F1 opens the manual"))
                throw new Exception($"The first-run tip survived opening the manual: {menuStartHint.Text}");
            var manualBox=fieldManual.GetChildren().OfType<Control>().First().GetGlobalRect();
            if(!new Rect2(Vector2.Zero,ScreenSize).Encloses(manualBox))
                throw new Exception($"The manual panel leaves the window at {ScreenSize}: {manualBox}");
            _UnhandledInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});
            if(fieldManual.Visible||paused)throw new Exception("Manual did not restore live match");
            paused=true;ToggleFieldManual();ToggleFieldManual();
            if(!paused)throw new Exception("Manual resumed previously paused match");
            paused=false;ShowManualPage(0);
            GD.Print("FIELD_MANUAL_OK: page switching, modal input, pause and resume state");
            paused=false;dragging=panningBattle=true;
            if(GetTree().AutoAcceptQuit)throw new Exception("OS quit bypasses confirmation");
            GetWindow().EmitSignal(Window.SignalName.CloseRequested);
            GetWindow().EmitSignal(Window.SignalName.CloseRequested);
            if(dragging||panningBattle)throw new Exception("Quit dialog retained an interrupted drag");
            if(!quitDialog.Visible||!paused||!quitDialog.DialogText.Contains("Unsaved"))throw new Exception("Quit warning did not protect active match");
            var quitZoom=camera.Zoom;
            _Input(new InputEventKey{Keycode=Key.Equal,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=Key.Space,Pressed=true});
            if(camera.Zoom!=quitZoom||!paused)throw new Exception("Quit dialog leaked gameplay input");
            quitDialog.Hide();quitDialog.EmitSignal(ConfirmationDialog.SignalName.Canceled);
            if(paused)throw new Exception("Cancel quit failed to restore live match");
            paused=true;GetWindow().EmitSignal(Window.SignalName.CloseRequested);quitDialog.Hide();quitDialog.EmitSignal(ConfirmationDialog.SignalName.Canceled);
            if(!paused)throw new Exception("Cancel quit resumed paused match");
            paused=false;
            GD.Print("QUIT_CANCEL_OK: warning, modal input and pause restoration");
            var leaveWorld=sim;var leaveCredits=sim.Teams[0].Credits;var leaveCount=sim.Units.Count;
            battleOptions.GetPopup().EmitSignal(PopupMenu.SignalName.IdPressed,4L);
            if(!quitDialog.Visible||!paused||!running||!leaveForMenu)throw new Exception("Menu button abandoned match without warning");
            quitDialog.Hide();quitDialog.EmitSignal(ConfirmationDialog.SignalName.Canceled);
            if(paused||!running||sim!=leaveWorld||sim.Teams[0].Credits!=leaveCredits||sim.Units.Count!=leaveCount)throw new Exception("Cancel menu damaged match state");
            RequestMainMenu();quitDialog.Hide();quitDialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
            if(running||!menu.Visible||sidebar.Visible||pending!=null)throw new Exception("Confirmed leave did not settle at menu");
            // The home page is only on screen here, so this is where it is measured.
            menuContrast=WeakestText("main menu",menu);
            menuRowFailure=MenuRowFailure();
            // The map picker is only reachable from the home page; its rows are hand-placed, so it gets the same
            // two checks as the rest. The custom-battle lobby lays its rows out with Godot containers, so overlap
            // there is structural rather than checked - it is measured for contrast only.
            ShowMapPicker();
            // Scroll containers settle their child positions on deferred layout passes.
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            CheckPanel("map picker",pickerBox);
            if(WeakestText("map picker",pickerBox) is { } pickerWeak)menuPickerContrast=pickerWeak;
            MapPickerCancel();
            ShowParticipantLobby();
            if(participantLobby.GetChildren().OfType<Control>().FirstOrDefault() is { } lobbyForm)
                lobbyContrast=WeakestText("participant lobby",lobbyForm);
            participantLobby.Hide();
            running=true;menu.Visible=false;sidebar.Visible=true;
            GD.Print("SYSTEM_QUIT_OK: OS close confirms, repeated requests preserve cancel/pause state");
            GD.Print("LEAVE_MATCH_OK: actual sidebar button, cancel preserves match, confirm returns to menu");
            var worldPoint=new Vector2(7,9);var before=Project(worldPoint);var zoomBefore=camera.Zoom;
            CameraInput(new InputEventMouseButton{Position=before,ButtonIndex=MouseButton.WheelUp,Pressed=true});
            if(camera.Zoom<=zoomBefore||Project(worldPoint).DistanceTo(before)>.01f||Unproject(Project(worldPoint)).DistanceTo(worldPoint)>.01f)
                throw new Exception("Camera zoom anchor or world picking changed");
            CameraInput(new InputEventMouseButton{Position=before,ButtonIndex=MouseButton.Middle,Pressed=true});
            CameraInput(new InputEventMouseMotion{ButtonMask=MouseButtonMask.Middle,Position=before+new Vector2(30,20),Relative=new Vector2(30,20)});
            CameraInput(new InputEventMouseButton{ButtonIndex=MouseButton.Middle,Pressed=false});
            if(Project(worldPoint).DistanceTo(before+new Vector2(30,20))>.01f||Unproject(Project(worldPoint)).DistanceTo(worldPoint)>.01f)
                throw new Exception("Camera pan or picking failed");
            CameraInput(new InputEventKey{Keycode=Key.Home,Pressed=true});
            if(camera.Zoom!=DefaultBattleZoom||Project(sim.Base(0).Position+new Vector2(3,0)).DistanceTo(battleCenter)>.02f||panningBattle)throw new Exception("Camera reset failed");
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            paused=false;dragging=panningBattle=true;ToggleAudioSettings();
            if(dragging||panningBattle)throw new Exception("Settings retained an interrupted drag");
            GD.Print("MODAL_DRAG_OK manual, quit and settings clear interrupted drags");
            if(!paused||!audioSettings.Visible)throw new Exception("Settings did not pause match");
            var settingsBox=audioSettings.GetChildren().OfType<Control>().First();
            foreach(var control in settingsBox.GetChildren().OfType<Control>())
                if(control.Position.X<0||control.Position.Y<0||control.Position.X+control.Size.X>settingsBox.Size.X+.1f||control.Position.Y+control.Size.Y>settingsBox.Size.Y+.1f)
                    throw new Exception("Settings control outside panel: "+control.Name);
            if(DisplayServer.GetName()!="headless")
            {
                displayModeButton.EmitSignal(Button.SignalName.Pressed);
                if(!paused||!audioSettings.Visible)throw new Exception("Display switch closed settings or resumed match");
                _UnhandledInput(new InputEventKey{Keycode=Key.F11,Pressed=true});
                if(!paused||!audioSettings.Visible)throw new Exception("F11 closed settings or resumed match");
                await displayModeTransition;
            }
            // Exercise failure/retry against isolated paths, never the player's settings file.
            var settingsTest=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"ra7-settings-"+Guid.NewGuid().ToString("N"));
            try
            {
                var motionToggle=settingsBox.GetChildren().OfType<CheckButton>().Single(button=>button.Text==Loc.T("Reduce environment motion"));
                motionToggle.ButtonPressed=!reduceEnvironmentMotion;
                var rainToggle=settingsBox.GetChildren().OfType<CheckButton>().Single(button=>button.Text==Loc.T("Rain ambience"));
                rainToggle.ButtonPressed=!rainEnvironment;
                var nightToggle=settingsBox.GetChildren().OfType<CheckButton>().Single(button=>button.Text==Loc.T("Night ambience"));
                nightToggle.ButtonPressed=true;
                if(rainEnvironment||rainToggle.ButtonPressed)throw new Exception("Night mode retained rain");
                rainToggle.ButtonPressed=true;
                if(nightEnvironment||nightToggle.ButtonPressed)throw new Exception("Rain mode retained night");
                nightToggle.ButtonPressed=true;
                SaveAndCloseAudioSettings(System.IO.Path.Combine(settingsTest,"preferences.cfg"));
                if(!audioSettings.Visible||!paused||!settingsSaveStatus.Text.Contains("Could not save"))
                    throw new Exception("Settings save failure did not preserve the modal and pause");
                System.IO.Directory.CreateDirectory(settingsTest);
                var preferences=System.IO.Path.Combine(settingsTest,"preferences.cfg");
                SaveAndCloseAudioSettings(preferences);
                using var savedPreferences=new ConfigFile();
                if(audioSettings.Visible||paused||savedPreferences.Load(preferences)!=Error.Ok||
                   Math.Abs(savedPreferences.GetValue("audio","volume").AsDouble()-effectsVolume)>.001||
                   savedPreferences.GetValue("audio","mute").AsBool()!=mutedAudio||
                   savedPreferences.GetValue("display","reduce_environment_motion").AsBool()!=reduceEnvironmentMotion||
                   savedPreferences.GetValue("display","rain_environment").AsBool()!=rainEnvironment||
                   savedPreferences.GetValue("display","night_environment").AsBool()!=nightEnvironment||
                   Math.Abs(savedPreferences.GetValue("audio","music").AsDouble()-musicVolume)>.001||
                   savedPreferences.GetValue("gameplay","pause_unfocused").AsBool()!=pauseWhenUnfocused)
                    throw new Exception("Settings retry did not persist preferences and restore pause state");
                GD.Print("SETTINGS_SAVE_RECOVERY_OK: failed save stays open, retry persists preferences and resumes");
            }
            finally{if(System.IO.Directory.Exists(settingsTest))System.IO.Directory.Delete(settingsTest,true);}
            foreach(var panel in new[]{buildList,buildTab,trainTab,sidebar})
            {
                var buttons=panel.GetChildren().OfType<Button>().Where(b=>b.Visible).ToArray();
                foreach(var button in buttons)
                {
                    if(button.Position.X<0||button.Position.Y<0||button.Position.X+button.Size.X>panel.Size.X+.1f||button.Position.Y+button.Size.Y>panel.Size.Y+.1f)
                        throw new Exception("Button outside panel: "+button.Text);
                    foreach(var other in buttons.Where(b=>b.GetInstanceId()>button.GetInstanceId()))
                        if(button.GetRect().Intersects(other.GetRect()))throw new Exception("Overlapping buttons: "+button.Text+" / "+other.Text);
                }
            }
            // The right column mixes parents: most of its chrome belongs to the sidebar panel, but the AI
            // monitor, the field manual and the message feed hang off the root and are placed into the same
            // column by hand. A per-panel check cannot see those pairs, which is how a compacting pass shipped
            // SELECT ARMY on top of AI monitor - so compare the column's chrome by global rect instead.
            var column=new List<(string Name,Control Control)>();
            foreach(var control in sidebar.GetChildren().OfType<Control>())
                if(control.Visible&&control is Button or Label)column.Add((control.Name.ToString(),control));
            foreach(var extra in new Control?[]{aiStatusButton,fieldManualButton,feed})
                if(extra!=null&&extra.Visible)column.Add((extra.Name.ToString(),extra));
            for(int left=0;left<column.Count;left++)
            for(int right=left+1;right<column.Count;right++)
            {
                var first=column[left].Control.GetGlobalRect();var second=column[right].Control.GetGlobalRect();
                if(first.Intersects(second))
                    throw new Exception($"Right column controls overlap: {column[left].Name} {first} / {column[right].Name} {second}");
            }
            // The left column: the alert banner, the field-powers panel and its rows are placed by hand over the
            // battlefield, and none of them may drift onto the minimap panel or onto each other.
            var leftColumn=new List<(string Name,Control Control)>();
            if(coreAlertButton.Visible)leftColumn.Add(("core alert",coreAlertButton));
            if(abilityTitle?.Visible==true)leftColumn.Add(("powers title",abilityTitle));
            foreach(var power in new Button?[]{supportButton,stormButton,warheadButton,chronoButton,fieldButton,transportButton})
                if(power!=null&&power.Visible)leftColumn.Add((power.AccessibilityName is { Length:>0 } name?name:power.Text,power));
            for(int left=0;left<leftColumn.Count;left++)
            for(int right=left+1;right<leftColumn.Count;right++)
            {
                var first=leftColumn[left].Control.GetGlobalRect();var second=leftColumn[right].Control.GetGlobalRect();
                if(first.Intersects(second))throw new Exception($"Field powers overlap: {leftColumn[left].Name} {first} / {leftColumn[right].Name} {second}");
            }
            var minimap=MinimapPanel;
            foreach(var entry in leftColumn)
                if(minimap.Intersects(entry.Control.GetGlobalRect()))
                    throw new Exception($"Field powers overlap the minimap: {entry.Name} {entry.Control.GetGlobalRect()} / {minimap}");
            // The main menu stacks a shared block - title, primary action, page switch - under one of two pages.
            // Only the open page is visible, so comparing every visible control on the panel by global rect is
            // what catches a row that a compacting pass moved onto another one.
            // Every dialog is a stack of hand-placed rows too, so each one gets the same check as the sidebar,
            // the field-powers panel and the menu: no two visible rows on a panel may intersect.
            string? MenuRowFailure()
            {
                var column=new List<(string Name,Control Control)>();
                foreach(var control in Descendants(menu).OfType<Control>())
                {
                    // IsVisibleInTree, not Visible: a hidden menu page leaves its children's own flag true, which
                    // reported the two pages' rows as overlapping each other.
                    if(!control.IsVisibleInTree()||control is not (Button or Label or OptionButton or HSlider))continue;
                    if(control.GetGlobalRect().Size==Vector2.Zero)continue;
                    column.Add((control is Button button&&button.Text.Length>0?button.Text:control.Name.ToString(),control));
                }
                for(int left=0;left<column.Count;left++)
                for(int right=left+1;right<column.Count;right++)
                {
                    var first=column[left].Control.GetGlobalRect();var second=column[right].Control.GetGlobalRect();
                    if(first.Intersects(second))return $"{column[left].Name} {first} / {column[right].Name} {second}";
                }
                return null;
            }
            void CheckPanel(string what,Control? panel)
            {
                if(panel==null||!panel.IsVisibleInTree())return;
                var rows=new List<(string Name,Control Control)>();
                foreach(var control in Descendants(panel).OfType<Control>())
                {
                    if(!control.IsVisibleInTree()||control is not (Button or Label or OptionButton or CheckButton or HSlider))continue;
                    if(control.GetGlobalRect().Size==Vector2.Zero)continue;
                    if(control.GetParent() is Button or CheckButton)continue;
                    rows.Add((control is Button button&&button.Text.Length>0?button.Text:control.Name.ToString(),control));
                }
                GD.Print($"DIALOG_ROWS {what}: {rows.Count} rows checked");
                for(int left=0;left<rows.Count;left++)
                for(int right=left+1;right<rows.Count;right++)
                {
                    Rect2 VisibleRect(Control control)
                    {
                        var rect=control.GetGlobalRect();
                        for(var parent=control.GetParent();parent!=null;parent=parent.GetParent())
                            if(parent is Control {ClipContents:true} clip)rect=rect.Intersection(clip.GetGlobalRect());
                        return rect;
                    }
                    var first=VisibleRect(rows[left].Control);var second=VisibleRect(rows[right].Control);
                    if(first.Intersects(second))
                        throw new Exception($"{what} rows overlap: {rows[left].Name} {first} / {rows[right].Name} {second}");
                }
            }
            // Text contrast, the one dimension the layout checks never measured. It reads the colour a control
            // actually resolves through the theme and the surface actually behind it, then applies the floors the
            // interface plan states: 4.5:1 for body text, 3:1 for large text, and a lower bar for disabled text,
            // which is exempt from the guideline but still has to be legible enough to read as text.
            double RelativeLuminance(Color colour)
            {
                double Channel(double value)=>value<=.03928?value/12.92:Math.Pow((value+.055)/1.055,2.4);
                return .2126*Channel(colour.R)+.7152*Channel(colour.G)+.0722*Channel(colour.B);
            }
            double ContrastRatio(Color first,Color second)
            {
                double a=RelativeLuminance(first),b=RelativeLuminance(second);
                return (Math.Max(a,b)+.05)/(Math.Min(a,b)+.05);
            }
            Color? SurfaceBehind(Control control,bool disabled)
            {
                if(control is Button or OptionButton or CheckButton)
                {
                    var own=control.GetThemeStylebox(disabled?"disabled":"normal",control.GetClass()) as StyleBoxFlat;
                    if(own is { } ownSurface&&ownSurface.BgColor.A>=.85f)return ownSurface.BgColor;
                }
                for(var node=control.GetParent();node!=null;node=node.GetParent())
                {
                    if(node is ColorRect rect&&rect.Color.A>=.85f)return rect.Color;
                    if(node is Panel panel&&panel.GetThemeStylebox("panel","Panel") is StyleBoxFlat panelSurface&&panelSurface.BgColor.A>=.85f)
                        return panelSurface.BgColor;
                }
                return null;
            }
            string? WeakestText(string what,Control? panel)
            {
                if(panel==null||!panel.IsVisibleInTree())return null;
                string? weakest=null;double lowest=99;int measured=0;
                foreach(var control in Descendants(panel).OfType<Control>())
                {
                    if(!control.IsVisibleInTree()||control is not (Button or Label or OptionButton or CheckButton or RichTextLabel))continue;
                    if(control is RichTextLabel rich&&string.IsNullOrWhiteSpace(rich.GetParsedText()))continue;
                    // OptionButton first: it derives from Button, so the Button arm would swallow it.
                    string text=control switch
                    {
                        OptionButton option when option.ItemCount>0=>option.GetItemText(option.Selected),
                        Button button=>button.Text,Label label=>label.Text,_=>""
                    };
                    if(string.IsNullOrWhiteSpace(text))continue;
                    bool disabled=control is Button state&&state.Disabled;
                    int size=control.GetThemeFontSize("font_size");
                    if(SurfaceBehind(control,disabled) is not { } background)continue;
                    // A RichTextLabel keys its body colour off default_color; the others use font_color.
                    var colour=control is RichTextLabel
                        ?control.GetThemeColor("default_color",control.GetClass())
                        :control.GetThemeColor(disabled?"font_disabled_color":"font_color",control.GetClass());
                    // A catalog card draws its own labels and sets the button's own text fully transparent on
                    // purpose, so an invisible string is not a contrast failure.
                    if(colour.A<.1f)continue;
                    double ratio=ContrastRatio(colour,background);
                    double floor=disabled?2.4:size>=18?3.0:4.5;
                    measured++;
                    if(ratio<floor&&ratio<lowest){lowest=ratio;weakest=$"\"{text[..Math.Min(30,text.Length)]}\" {ratio:F2}:1 at {size} px, floor {floor:F1}";}
                }
                GD.Print($"DIALOG_CONTRAST {what}: {measured} texts measured");
                return weakest;
            }
            // Each dialog is opened in turn: a panel that is not on screen would make the check a silent no-op,
            // and the row count is printed so a pass can be told apart from a skip.
            // Contrast is measured while each dialog is actually on screen: a panel checked after it closes
            // would report nothing and look like a pass.
            var contrastFailures=new List<string>();
            void Note(string what,Control? panel)
            {
                if(WeakestText(what,panel) is { } weak)contrastFailures.Add($"{what}: {weak}");
            }
            Note("sidebar",sidebar);
            if(menuContrast is { } menuWeak)contrastFailures.Add($"main menu: {menuWeak}");
            if(menuPickerContrast is { } pickerFailure)contrastFailures.Add($"map picker: {pickerFailure}");
            if(lobbyContrast is { } lobbyFailure)contrastFailures.Add($"participant lobby: {lobbyFailure}");
            if(menuRowFailure is { } menuRows)throw new Exception($"Menu rows overlap: {menuRows}");
            ToggleAudioSettings();CheckPanel("settings",audioSettings);Note("settings",audioSettings);ToggleAudioSettings();
            ToggleFieldManual();CheckPanel("field manual",fieldManual);Note("field manual",fieldManual);ToggleFieldManual();
            ToggleAiMonitor();CheckPanel("AI monitor",aiPanel);Note("AI monitor",aiPanel);ToggleAiMonitor();
            ShowReplayBrowser();CheckPanel("replay browser",replayBrowser);Note("replay browser",replayBrowser);replayBrowser.Visible=false;
            running=true;result.Visible=true;UpdateDebrief();CheckPanel("debrief",result);Note("debrief",result);
            result.Visible=false;sidebar.Visible=true;
            if(contrastFailures.Count>0)throw new Exception("Text contrast below its floor:\n  "+string.Join("\n  ",contrastFailures));
            // Canvas text is not a Control, so it has no theme colour to resolve. Every world label is drawn with
            // a 3 px dark outline behind it, so the outline - not the terrain - is the surface the text has to be
            // legible on, and that is what is measured here. The frame is given something to label first: a
            // selected building and a selected unit both submit captions.
            // A caption is submitted only for a building that is under construction, selected or hovered, and a
            // fresh match has none of those, so the fixture raises one and selects it.
            selected.Clear();
            var canvasBuilding=sim.Spawn(0,Kind.Barracks,sim.Base(0).Position+new Vector2(4,2));
            canvasBuilding.Construction=0;
            selected.Add(canvasBuilding.Id);
            var canvasUnit=sim.Units.FirstOrDefault(u=>u.Team==0&&!u.Building&&u.Alive);
            if(canvasUnit!=null)selected.Add(canvasUnit.Id);
            // The relay caption is a different canvas colour from a building caption or an ore amount, and it is
            // only submitted while a selected unit is capturing or the relay is contested, so the frame is given
            // a capture order rather than waiting for one.
            if(canvasUnit!=null)sim.Order(canvasUnit,"capture",20000,sim.RelayPosition,Loc.T("Take the relay"),true);
            sim.RefreshVision();
            // A headless run has no renderer, so waiting for a drawn frame would hang: ProcessFrame still fires,
            // and the drawing code runs because QueueRedraw plus a process frame calls _Draw.
            bool headless=DisplayServer.GetName()=="headless";
            for(int settle=0;settle<3;settle++)
            {
                QueueRedraw();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!headless)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
            var canvasOutline=new Color("0b141c");
            int canvasLabels=0;string? worstCanvas=null;double lowestCanvas=99;
            foreach(var label in worldLabels)
            {
                if(label.Color.A<.35f)continue;
                canvasLabels++;
                double floor=label.Size>=16?3.0:4.5;
                double ratio=ContrastRatio(label.Color,canvasOutline);
                if(ratio<floor&&ratio<lowestCanvas)
                {
                    lowestCanvas=ratio;
                    worstCanvas=$"\"{label.Text}\" #{label.Color.ToHtml(false)} {ratio:F2}:1 at {label.Size} px on the label outline";
                }
            }
            var canvasSamples=worldLabels.Where(l=>l.Color.A>=.35f).Select(l=>$"\"{l.Text}\"@{l.Size}").Distinct().Take(6).ToArray();
            GD.Print($"CANVAS_TEXT {canvasLabels} world labels measured against the label outline: {string.Join(", ",canvasSamples)}");
            selected.Clear();
            if(worstCanvas!=null)throw new Exception($"Canvas text contrast below its floor: {worstCanvas}");
            foreach(var card in buildButtons.Values.Concat(trainButtons.Values))
            {
                var bounds=new Rect2(Vector2.Zero,card.Size);
                foreach(var child in card.GetChildren().OfType<Control>())
                    if(!bounds.Encloses(child.GetRect()))throw new Exception($"Catalog content exceeds card: {card.AccessibilityName} child={child.GetClass()} rect={child.GetRect()} card={card.Size}");
                if(card.Size.X>CatalogCardWidth+.1f||string.IsNullOrWhiteSpace(card.AccessibilityName))
                    throw new Exception("Catalog card lost compact width or accessible description");
            }
            var statusCard=buildButtons[Kind.PowerPlant];
            // Each required condition is checked with the template the game actually builds it from, and the
            // card must keep the full wording in its text and accessible name while the small label stays
            // short enough to fit.
            var none=Array.Empty<object>();
            foreach(var (message,status) in new (string,CatalogStatus)[]
            {
                ("Needs completed Vehicle factory",new CatalogStatus("Needs completed {0}",new object[]{"Vehicle factory"})),
                ("Needs completed Coastal shipyard",new CatalogStatus("Needs completed {0}",new object[]{"Coastal shipyard"})),
                ("Needs completed Drone bay",new CatalogStatus("Needs completed {0}",new object[]{"Drone bay"})),
                ("Needs completed Barracks",new CatalogStatus("Needs completed {0}",new object[]{"Barracks"})),
                ("Requires completed vehicle factory.",new CatalogStatus("Requires completed vehicle factory.",none)),
                ("Requires completed barracks.",new CatalogStatus("Requires completed barracks.",none)),
                ("This map has no navigable sea.",new CatalogStatus("This map has no navigable sea.",none)),
                ("Unit cap includes queued units",new CatalogStatus("Unit cap includes queued units",none)),
                ("BLACKOUT / orders will wait",new CatalogStatus("BLACKOUT / orders will wait",none)),
                ("LOW POWER / 35% speed",new CatalogStatus("LOW POWER / 35% speed",none)),
                ("Queue full (5).",new CatalogStatus("Queue full (5).",none)),
                ("Need $550 more",new CatalogStatus("Need ${0} more",new object[]{550})),
                ("Bastion technology only.",new CatalogStatus("Bastion technology only.",none)),
                ("Veil technology only.",new CatalogStatus("Veil technology only.",none)),
                ("Resonance technology only.",new CatalogStatus("Resonance technology only.",none)),
            })
            {
                SetCatalogContent(statusCard,"Power plant",150,status,true);
                var label=catalogLabels[statusCard].Status;
                if(label.GetThemeFont("font").GetStringSize(label.Text,HorizontalAlignment.Left,-1,label.GetThemeFontSize("font_size")).X>label.Size.X)
                    throw new Exception("Required catalog condition is truncated: "+label.Text);
                if(!statusCard.AccessibilityName.Contains(message)||!statusCard.Text.Contains(message))
                    throw new Exception("Compact status discarded full condition");
            }
            UpdateEconomyUI();
            GD.Print("CATALOG_CONDITIONS_OK: producer, terrain, capacity and power conditions fit; full descriptions retained");
            GD.Print("COMPACT_CATALOG_OK: three-column cameo cards, thumbnail/text bounds, accessible descriptions");
            var unit=sim.Units.First(u=>u.Team==0&&!u.Building);selected.Add(unit.Id);UpdateEconomyUI();
            retreatPolicyButton.EmitSignal(Button.SignalName.Pressed);UpdateEconomyUI();
            if(unit.RetreatPolicy!=RetreatPolicy.Cautious||retreatPolicyButton.Text!="Retreat: 45%")throw new Exception("Policy button did not update unit and label");
            var otherUnit=sim.Units.First(u=>u.Team==0&&!u.Building&&u.Id!=unit.Id);selected.Add(otherUnit.Id);UpdateEconomyUI();
            if(retreatPolicyButton.Text!="Retreat: mixed")throw new Exception("Mixed policies not displayed");
            sim.Order(unit,"hold",-1,unit.Position,"Manual hold",true);
            retreatPolicyButton.EmitSignal(Button.SignalName.Pressed);UpdateEconomyUI();
            if(unit.RetreatPolicy!=RetreatPolicy.Aggressive||otherUnit.RetreatPolicy!=unit.RetreatPolicy||!float.IsPositiveInfinity(unit.LockUntil))throw new Exception("Group policy or manual priority changed incorrectly");
            otherUnit.AiLevel=0;UpdateEconomyUI();
            if(unitAiLevelButton.Text!="AI: Mixed")throw new Exception("Mixed AI levels not shown");
            unitAiLevelButton.EmitSignal(Button.SignalName.Pressed);UpdateEconomyUI();
            if(unit.AiLevel!=1||otherUnit.AiLevel!=1||unitAiLevelButton.Text!="AI: Tactical"||!float.IsPositiveInfinity(unit.LockUntil))throw new Exception("Group AI level not unified or manual lock lost");
            unitAiLevelButton.EmitSignal(Button.SignalName.Pressed);UpdateEconomyUI();
            if(unit.AiLevel!=0||otherUnit.AiLevel!=0||unitAiLevelButton.Text!="AI: Basic")throw new Exception("Group Basic level failed");
            selected.Clear();UpdateEconomyUI();
            if(!retreatPolicyButton.Disabled||!unitAiLevelButton.Disabled)throw new Exception("AI control enabled without troops");
            selected.Add(sim.Base(0).Id);UpdateEconomyUI();
            if(!retreatPolicyButton.Disabled)throw new Exception("Policy control enabled for a building");
            // The recruit buttons live inside a scrolling content control now.
            var recruitContent=(Control)trainButtons[Kind.Kestrel].GetParent();
            var recruitScroll=(ScrollContainer)recruitContent.GetParent();
            SelectCatalog(CatalogSection.Vehicles);
            // Native container sorting and scrollbar ranges settle after the process signal.
            // Await both phases before requesting the bottom scroll position.
            for(int settle=0;settle<3;settle++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            var recruitButtons=recruitContent.GetChildren().OfType<Button>().ToArray();
            if(recruitButtons.Length!=Content.Troops.Length)throw new Exception("Missing recruit button");
            foreach(var button in recruitButtons.Where(b=>b.Visible))
            {
                if(!new Rect2(Vector2.Zero,recruitContent.Size).Encloses(button.GetRect()))throw new Exception($"Recruit button exceeds content bounds: {button.AccessibilityName}, card={button.GetRect()}, content={recruitContent.Size}");
                foreach(var other in recruitButtons.Where(b=>b.Visible&&b.GetInstanceId()>button.GetInstanceId()))
                    if(button.GetRect().Intersects(other.GetRect()))throw new Exception("Recruit buttons overlap");
            }
            recruitScroll.ScrollVertical=10000;
            for(int settle=0;settle<3;settle++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            var kestrelButton=trainButtons[Kind.Kestrel];
            var clip=recruitScroll.GetGlobalRect();var buttonRect=trainButtons[Content.Troops.Last()].GetGlobalRect();
            if(!clip.HasPoint(buttonRect.Position)||!clip.HasPoint(buttonRect.End-new Vector2(.1f,.1f))||clip.Intersects(queueInfo.GetGlobalRect()))
                throw new Exception($"Final recruit row is clipped or overlaps queue information: clip={clip}, row={buttonRect}, queue={queueInfo.GetGlobalRect()}, scroll={recruitScroll.ScrollVertical}, content={recruitContent.Size}");
            sim.Teams[0].Credits=2000;var airProducer=sim.Spawn(0,Kind.DroneBay,new(7,11));selected.Clear();selected.Add(airProducer.Id);UpdateEconomyUI();
            int queued=airProducer.Queue.Count;float credits=sim.Teams[0].Credits;
            // Say why, not just that: this check ran green three times in isolation and failed inside the
            // release sweep, which is the signature of a state-dependent assertion rather than a broken one.
            string why=sim.RecruitmentRequirement(0,Kind.Kestrel,airProducer.Id);
            if(kestrelButton.Disabled)
                throw new Exception($"Available interceptor recruit button disabled: requirement=\"{why}\" "
                    +$"producerReady={airProducer.Ready} construction={airProducer.Construction} queue={queued} "
                    +$"mobile={sim.ReservedMobileCount(0)}/{Simulation.UnitCap} credits={sim.Teams[0].Credits}");
            kestrelButton.EmitSignal(Button.SignalName.Pressed);
            if(airProducer.Queue.Count!=queued+1||airProducer.Queue.Last().Kind!=Kind.Kestrel||sim.Teams[0].Credits!=credits-Content.Get(Kind.Kestrel).Cost)
                throw new Exception("Recruit button failed to queue and charge interceptor");
            GD.Print("INTERCEPTOR_RECRUIT_OK: last row scroll visibility, no queue overlap, actual button production and cost");
            var factory=sim.Spawn(0,Kind.Factory,new(6,14));selected.Clear();selected.Add(factory.Id);UpdateEconomyUI();
            var atlasButton=trainButtons[Kind.Atlas];queued=factory.Queue.Count;credits=sim.Teams[0].Credits;
            if(atlasButton.Disabled)throw new Exception("Available Atlas button disabled");
            atlasButton.EmitSignal(Button.SignalName.Pressed);
            if(factory.Queue.Count!=queued+1||factory.Queue.Last().Kind!=Kind.Atlas||sim.Teams[0].Credits!=credits-Content.Get(Kind.Atlas).Cost)
                throw new Exception("Atlas recruit failed to queue and charge");
            GD.Print("ATLAS_RECRUIT_OK: final troop row visible, factory production and price");
            SelectCatalog(CatalogSection.Defenses);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            var constructionScroll=(ScrollContainer)buildList.GetParent();constructionScroll.ScrollVertical=10000;
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(!constructionScroll.GetGlobalRect().Encloses(buildButtons[Kind.Aegis].GetGlobalRect()))throw new Exception("Aegis build row is clipped");
            var site=(from x in Enumerable.Range(0,sim.Width) from y in Enumerable.Range(0,sim.Height)
                      let point=new Vector2(x,y) where sim.CanBuild(0,Kind.Aegis,point)=="" select point).First();
            credits=sim.Teams[0].Credits;buildButtons[Kind.Aegis].EmitSignal(Button.SignalName.Pressed);
            if(placing!=Kind.Aegis)throw new Exception("Aegis button failed to enter placement");
            EconomyInput(new InputEventMouseButton{Position=Project(site),ButtonIndex=MouseButton.Left,Pressed=true});
            if(placing!=null||sim.Units[^1].Kind!=Kind.Aegis||sim.Units[^1].Construction<=0||sim.Teams[0].Credits!=credits-Content.Get(Kind.Aegis).Cost)
                throw new Exception("Aegis placement failed to construct and charge");
            UpdateEconomyUI();
            selected.Clear();selected.Add(sim.Units[^1].Id);UpdateEconomyUI();
            if(!details.Text.Contains("Cruise missiles")||details.Text.Contains("set rally"))throw new Exception("Aegis selected panel shows wrong role");
            GD.Print("AEGIS_BUILD_OK: last build row visible, button placement and construction cost");
            AuditCameraOrders();
            if(DisplayServer.GetName()!="headless")
            {
                GetWindow().GrabFocus();
                for(int attempt=0;attempt<40&&!GetWindow().HasFocus();attempt++)
                    await ToSignal(GetTree().CreateTimer(.25),SceneTreeTimer.SignalName.Timeout);
                if(!GetWindow().HasFocus())
                    throw new Exception("Native control audit requires a focused window; the display did not grant focus after GrabFocus. Edge-scroll behavior is not certified.");
            }
            AuditRa2Controls();
            AuditRa2Feel();
            AuditRecruitmentStates();
            AuditCompactBattleControls();
            AuditProductionFeedback();
            AuditShellWarningVisibility();
            AuditAudioPriority();
            AuditTerrainGeometry();
            AuditMainMenuLayout();
            AuditReplayPlayback();
            AuditAiRecovery();
            await AuditNavalControls();
            if(models.ItemCount==0)AddModelChoice("audit-model-no-network");
            models.Select(0);StartMatch();
            model=RulesOnlyModel;_Process(1f/30);
            if(pending!=null||requests!=0||sim.Time<=0)throw new Exception("Rules-only mode requested inference or failed to advance");
            var rulesSave=SaveGame.Decode(SaveGame.Encode(sim.Snapshot(model,tactical,decisionInterval)));
            mapChoice.Select(1);level.Select(1);interval.Value=4;
            camera.Zoom=2;camera.Offset=new(50,30);selected.Add(sim.Base(0).Id);
            commandFeedbackUntil=CommandFeedbackNow+300;commandFeedbackPosition=new Vector2(10,10);
            ApplyLoadedGame(rulesSave);
            if(commandFeedbackUntil>=CommandFeedbackNow)throw new Exception("Loading earlier save retained previous-world command feedback");
            GD.Print("LOAD_COMMAND_FEEDBACK_OK previous-world marker cleared");
            if(mapChoice.Selected!=rulesSave.MapIndex||level.Selected!=(rulesSave.Tactical?0:1)||interval.Value!=rulesSave.Gap||ModelChoiceName(models.Selected)!=RulesOnlyModel)
                throw new Exception("Loaded match settings were not synchronized for rematch");
            if(model!=RulesOnlyModel||!paused||selected.Count!=0||camera.Zoom!=DefaultBattleZoom||Project(sim.Base(0).Position+new Vector2(3,0)).DistanceTo(battleCenter)>.02f||lastEvent.Contains("reconnect"))
                throw new Exception("Rules-only load lost mode or retained old view/control state");
            TogglePause();_Process(1f/30);
            if(pending!=null||requests!=0||sim.Time<=rulesSave.Time)throw new Exception("Rules-only loaded world failed to resume without inference");
            aiPanel.Visible=true;UpdateAiDiagnostics();
            if(!aiReport.Text.Contains("no model requests")||aiReport.Text.Contains("queue wait"))throw new Exception("Rules-only monitor displays a model queue");
            aiPanel.Visible=false;
            sim.Surrender(0);_Process(0);
            var settledUnit=sim.Units.First(u=>u.Team==0&&!u.Building);selected.Add(settledUnit.Id);
            int settledRevision=settledUnit.Revision;Hold();Autonomy();
            if(sidebar.Visible||settledUnit.Revision!=settledRevision)
                throw new Exception("Result overlay permits battle controls to change settled units");
            if(!result.Visible||!outcome.Text.Contains("DEFEAT")||!session.IsCancellationRequested||pending!=null)
                throw new Exception("Surrender did not settle UI and inference state");
            var oldWorld=sim;
            result.GetChildren().OfType<Button>().Single(b=>b.Text=="Play again").EmitSignal(Button.SignalName.Pressed);
            if(sim==oldWorld||sim.Finished||sim.Time!=0||result.Visible||!running||paused||session.IsCancellationRequested||selected.Count!=0)
                throw new Exception("Rematch did not create a clean active world");
            sim.Base(1).Hp=0;sim.Tick(1f/30);_Process(0);
            if(!result.Visible||!outcome.Text.Contains("VICTORY"))throw new Exception("Core destruction did not show victory");
            result.GetChildren().OfType<Button>().Single(b=>b.Text=="Main menu").EmitSignal(Button.SignalName.Pressed);
            if(running||!menu.Visible||sidebar.Visible||result.Visible||pending!=null)
                throw new Exception("Result menu transition retained battle UI or inference");
            GD.Print("MATCH_FLOW_OK: surrender, rematch, core victory, main menu; no model requests");
            AuditTutorialModes();
            AuditSessionTransitions();
            // Exercise the real dropdown builder for both OS policies, even on a Mac runner.
            foreach(bool macOS in new[]{false,true})
            {
                var choices=new OptionButton();
                try
                {
                    PopulateParticipantControllers(choices,macOS);
                    var ids=Enumerable.Range(0,choices.ItemCount).Select(choices.GetItemId).ToArray();
                    if(!ids.SequenceEqual(macOS?new[]{0,1,2,3}:new[]{0,1,3}))throw new Exception("Unsupported controller choices");
                    SelectParticipantController(choices,3);
                    if(choices.GetSelectedId()!=3)throw new Exception("Rules ID changed when Laya was hidden");
                    SelectParticipantController(choices,2);
                    if(choices.GetSelectedId()!=(macOS?2:3))throw new Exception("Saved Laya choice bypassed platform policy");
                }
                // Detached controls have no scene owner to free their native popup children.
                // Dispose only releases the managed binding; Free destroys the node hierarchy.
                finally{choices.Free();}
            }
            SavedModelName="API / obsolete-provider";
            ApplyModelList(++modelRefreshRevision,new[]{"qwen2.5:7b","API / obsolete-provider"});
            if(models.ItemCount!=1||ModelChoiceName(models.Selected)!=RulesOnlyModel||models.Visible||interval.Visible)
                throw new Exception("Legacy model discovery or saved selection escaped the product policy");
            if(providerDialog!=null||participantProfileDialog!=null)throw new Exception("Legacy model dialog constructed in normal UI");
            participantAdvanced.ButtonPressed=true;RefreshAdvancedSettings();
            if(participantProfilesButton.Visible||participantBudgetsButton.Visible||ReadParticipantLobby().Players.Any(p=>p.Model.Roles!=ModelRole.None))
                throw new Exception("Advanced lobby exposes unsupported model connections");
            if(jevProviderChoice.ItemCount!=(LayaAvailable?2:1)||jevProviderChoice.GetItemText(0)!="Jev")
                throw new Exception("AI setup exposes an unsupported provider");
            if(!LayaAvailable&&jevProviderChoice.ItemCount!=1)throw new Exception("Windows exposes Laya");
            var legacySeat=new ParticipantConfig(0,0,ParticipantController.ExternalAgent,Faction.Bastion,0,0)
                {ExternalProvider=AgentProvider.Laya,Model=new(){ProfileId="old-api",Roles=ModelRole.Tactics}};
            var windowsSeat=SupportedLiveParticipant(legacySeat,false);
            var macSeat=SupportedLiveParticipant(legacySeat,true);
            if(windowsSeat.Controller!=ParticipantController.Computer||windowsSeat.ExternalProvider!=null||windowsSeat.Model.Roles!=ModelRole.None||macSeat.ExternalProvider!=AgentProvider.Laya)
                throw new Exception("Unsupported saved controller was reactivated");
            GD.Print("MODEL_SELECTION_OK: Jev/macOS Laya only; stable IDs; old model choices rejected");
            GD.Print("UI_LAYOUT_OK: build/recruit/sidebar bounds and button intersections; single/mixed/group policy signals; manual priority; disabled states");
            if(OS.GetCmdlineUserArgs().Contains("--settle-audio"))
                await ToSignal(GetTree().CreateTimer(1),SceneTreeTimer.SignalName.Timeout);
            QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
    }
}
