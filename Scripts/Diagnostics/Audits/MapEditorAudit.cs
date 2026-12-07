// MapEditorAudit.cs — 原生编辑器布局、画布手势、试玩返回和双语截图审计。
// 学习顺序：MapEditorView.cs → MapEditorCanvas.cs → StartupDiagnostics.cs。
// 使用方式：--map-editor-audit 需要原生窗口。测试草稿写入临时目录，截图可用 --capture-dir 指定。
// 测试已打包的应用时，RA7_MAP_EDITOR_RA2_FIXTURE 可指定仓库内 yr-river-high 夹具目录。
using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
public partial class Main
{
    private async Task AuditMapEditor()
    {
        try
        {
            string auditDirectory=Directory.CreateTempSubdirectory("ra7-map-editor-audit-").FullName;
            pauseWhenUnfocused=false;terrainComparisonCapture=true;
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            async Task Settle()
            {
                for(int i=0;i<4;i++){QueueRedraw();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
            }
            void Press(string text)=>Descendants(mapEditor!).OfType<Button>().First(b=>b.Text==Loc.T(text)).EmitSignal(BaseButton.SignalName.Pressed);
            void Check(bool value,string message){if(!value)throw new Exception(message);GD.Print("MAP_EDITOR_CHECK "+message);}
            void Capture(Viewport viewport,string name)
            {
                using var image=viewport.GetTexture().GetImage();
                SaveEffectShot(image,name,auditDirectory);
            }
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);DisplayServer.WindowSetSize(new(1440,900));await Settle();
            Loc.SetLanguage(GameLanguage.English);ShowMapEditor();mapEditor!.StorageDirectory=auditDirectory;
            await Settle();Press("New");await Settle();
            var editor=mapEditor;var canvas=editor.Canvas;
            canvas.Brush=MapBrush.Water;canvas.Rectangle=true;
            float canvasScale=Math.Min(canvas.Size.X/96,canvas.Size.Y/72);var origin=(canvas.Size-new Vector2(96,72)*canvasScale)*.5f;
            Vector2 P(int x,int y)=>origin+new Vector2(x+.5f,y+.5f)*canvasScale;
            canvas._GuiInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true,Position=P(47,8)});
            canvas._GuiInput(new InputEventMouseMotion{Position=P(48,63)});
            canvas._GuiInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=false,Position=P(48,63)});
            Check(editor.Session.Document.Definition.Water!.Length==112,"rectangle drag paints river");
            Press("Undo");Check((editor.Session.Document.Definition.Water?.Length??0)==0,"toolbar undo restores terrain");Press("Redo");
            editor.Session.Paint(new(46,25),new(49,28),MapBrush.Erase,1,0,MapSymmetry.None,true);editor.Session.Commit();
            editor.Session.Paint(new(46,44),new(49,47),MapBrush.Erase,1,0,MapSymmetry.None,true);editor.Session.Commit();
            Press("Validate");Check(!MapPlayability.Check(editor.Session.Export()).Any(i=>i.Error),"two-crossing river map can launch");
            await Settle();Check(editor.GetGlobalRect().End.X<=ScreenSize.X+1&&editor.GetGlobalRect().End.Y<=ScreenSize.Y+1,"editor fits initial native viewport");
            Capture(GetViewport(),"map-editor-en");
            var warnings=MapPlayability.Check(editor.Session.Export());
            var warningList=Descendants(editor).OfType<ItemList>().Single(list=>list.IsVisibleInTree());
            warningList.Select(1);warningList.EmitSignal(ItemList.SignalName.ItemSelected,1);await Settle();
            Check(Descendants(editor).OfType<Label>().Any(l=>l.Text==warnings[1].Message),"selected validation issue shows full guidance");
            Capture(GetViewport(),"map-editor-issue-detail");
            string mapFile=System.IO.Path.Combine(editor.StorageDirectory!,"river-crossings.orbmap");
            Press("Save");await Settle();
            var picker=editor.GetChildren().OfType<FileDialog>().Single();
            Check(picker.Visible&&picker.FileMode==FileDialog.FileModeEnum.SaveFile,"save opens map file picker");
            picker.EmitSignal(FileDialog.SignalName.FileSelected,mapFile);picker.Hide();
            var savedDigest=CustomMapStore.Digest(editor.Session.Export());
            Check(System.IO.File.Exists(mapFile)&&!editor.Session.Dirty,"save writes map and clears dirty state");
            editor.Session.Paint(new(20,10),new(21,11),MapBrush.Rock,1,0,MapSymmetry.None,true);editor.Session.Commit();
            Press("Open");picker.EmitSignal(FileDialog.SignalName.FileSelected,mapFile);picker.Hide();
            var confirmation=editor.GetChildren().OfType<ConfirmationDialog>().Last();
            Check(confirmation.Visible,"opening a map protects unsaved edits");confirmation.EmitSignal(ConfirmationDialog.SignalName.Confirmed);confirmation.Hide();
            Check(CustomMapStore.Digest(editor.Session.Export())==savedDigest,"file picker reloads saved terrain");
            var before=CustomMapStore.Digest(editor.Session.Export());Press("Test map");await Settle();
            Check(running&&!editor.Visible&&sim.CaptureCustomMap()!=null,"test launches isolated custom battle");
            paused=true;Capture(GetViewport(),"map-editor-test-battle");
            battle.Commands.Execute(new SurrenderCommand(0),out _);
            ShowMenu();await Settle();
            Check(editor.Visible&&CustomMapStore.Digest(editor.Session.Export())==before,"return preserves editor document");
            const string riverFixture="tests/fixtures/ra2-import/yr-river-high";
            string fixtureOverride=OS.GetEnvironment("RA7_MAP_EDITOR_RA2_FIXTURE");
            string fixture=string.IsNullOrEmpty(fixtureOverride)?ProjectSettings.GlobalizePath("res://"+riverFixture):fixtureOverride;
            if(!string.IsNullOrEmpty(fixtureOverride)&&!Directory.Exists(fixture))
                throw new DirectoryNotFoundException("RA7_MAP_EDITOR_RA2_FIXTURE does not point to the river fixture.");
            if(Directory.Exists(fixture))
            {
                string source=Path.Combine(fixture,"battlefield.yrm");
                string theater=Path.Combine(fixture,"theater.ini");
                var selected=new[]{source,theater}.Concat(Directory.GetFiles(fixture).Where(RedAlert2MapImport.IsTerrainTileFile)).ToArray();
                Press("Import Red Alert 2 map");await Settle();
                Check(picker.Visible&&picker.FileMode==FileDialog.FileModeEnum.OpenFiles,"RA2 import opens a map and theater picker");
                picker.EmitSignal(FileDialog.SignalName.FilesSelected,selected);await Settle();
                Check(editor.Session.Dirty&&editor.Session.Document.Definition is { Water.Length:>0,AuthoredBridges.Length:1 },
                    "RA2 import opens an unsaved playable draft with a river and an authored bridge");
                Capture(GetViewport(),"map-editor-ra2-import");
                string importedMap=Path.Combine(editor.StorageDirectory!,"converted-skirmish.orbmap");
                string originalIni=File.ReadAllText(source);
                Press("Save");await Settle();
                Check(picker.Visible&&picker.FileMode==FileDialog.FileModeEnum.SaveFile,"RA2 draft Save chooses an Orbiraze destination");
                picker.EmitSignal(FileDialog.SignalName.FileSelected,importedMap);
                Check(CustomMapStore.Read(importedMap).ContentHash()==editor.Session.Document.ContentHash()&&
                    File.ReadAllText(source)==originalIni,"RA2 draft saves as an Orbiraze map and preserves the source");
                Press("Test map");await Settle();
                Check(running&&!editor.Visible&&sim.CaptureCustomMap()?.Definition.Name=="RA7 yr-river-high",
                    "RA2 import launches through the regular editor playtest");
                Check(sim.Bridges.Count==1,"RA2 playtest places the imported bridge");
                paused=true;
                var crossing=sim.Bridges.Single().Center;
                var center=Simulation.Cell(crossing);
                for(int x=Math.Max(0,center.X-9);x<=Math.Min(sim.Width-1,center.X+9);x++)
                    for(int y=Math.Max(0,center.Y-9);y<=Math.Min(sim.Height-1,center.Y+9);y++)
                        sim.Explored[LocalOwner,x,y]=true;
                sim.RefreshVision();
                camera.Offset+=battleCenter-Project(crossing);
                ClampBattleCamera();
                await Settle();
                Capture(GetViewport(),"map-editor-ra2-battle");
                battle.Commands.Execute(new SurrenderCommand(0),out _);
                ShowMenu();await Settle();
            }
            else GD.Print("MAP_EDITOR_RA2_CHECK_SKIPPED set RA7_MAP_EDITOR_RA2_FIXTURE to include the imported bridge fixture");
            DisplayServer.WindowSetSize(new(1280,720));await Settle();
            Check(editor.Size.X<=ScreenSize.X+1&&editor.Size.Y<=ScreenSize.Y+1,"editor fits 1280 by 720");
            Capture(GetViewport(),"map-editor-small");
            var aiHash=editor.Session.Document.ContentHash();
            var fake=new MapAiTests.FakeClient();editor.AiClientFactory=(_,_)=>fake;
            Press("AI assistant");await Settle();
            var aiWindow=editor.GetChildren().OfType<Window>().Single(w=>w.Title==Loc.T("AI map assistant"));
            Descendants(aiWindow).OfType<TextEdit>().First(t=>t.Editable).Text="Create twin lakes";
            Press("Generate proposal");fake.Completion.SetResult(MapAiTests.Reply);await Settle();
            Check(editor.Session.Document.ContentHash()==aiHash,"AI preview preserves original");
            Capture(aiWindow.GetViewport(),"map-editor-ai-en");
            Check(!Descendants(aiWindow).OfType<Button>().First(b=>b.Text==Loc.T("Apply proposal")).Disabled,"valid AI proposal enables apply");
            Press("Apply proposal");Check(editor.Session.Document.ContentHash()!=aiHash,"AI apply changes map");
            aiWindow.EmitSignal(Window.SignalName.CloseRequested);Press("Undo");Check(editor.Session.Document.ContentHash()==aiHash,"AI application is one undo step");
            editor.Hide();ui.RemoveChild(editor);editor.QueueFree();mapEditor=null;
            Loc.SetLanguage(GameLanguage.SimplifiedChinese);ShowMapEditor();mapEditor!.StorageDirectory=auditDirectory;await Settle();
            Check(mapEditor.Size.Y<=ScreenSize.Y+1,"Chinese editor fits 720p");
            Capture(GetViewport(),"map-editor-zh");
            Press("AI assistant");await Settle();
            var chineseAi=mapEditor.GetChildren().OfType<Window>().Single(w=>w.Title==Loc.T("AI map assistant"));
            Capture(chineseAi.GetViewport(),"map-editor-ai-zh");
            GD.Print("MAP_EDITOR_AUDIT_OK");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr("MAP_EDITOR_AUDIT_FAILED "+e);GetTree().Quit(1);}
    }
}
