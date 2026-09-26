// MapEditorAudit.cs — 原生编辑器布局、画布手势、试玩返回和双语截图审计。
// 学习顺序：MapEditorView.cs → MapEditorCanvas.cs → StartupDiagnostics.cs。
// 使用方式：--map-editor-audit，需要原生渲染窗口；只写 .build-cache，不覆盖用户地图草稿。
using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
public partial class Main
{
    private async Task AuditMapEditor()
    {
        try
        {
            pauseWhenUnfocused=false;terrainComparisonCapture=true;
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            async Task Settle()
            {
                for(int i=0;i<4;i++){QueueRedraw();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
            }
            void Press(string text)=>Descendants(mapEditor!).OfType<Button>().First(b=>b.Text==Loc.T(text)).EmitSignal(BaseButton.SignalName.Pressed);
            void Check(bool value,string message){if(!value)throw new Exception(message);GD.Print("MAP_EDITOR_CHECK "+message);}
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);DisplayServer.WindowSetSize(new(1440,900));await Settle();
            Loc.SetLanguage(GameLanguage.English);ShowMapEditor();mapEditor!.StorageDirectory=System.IO.Path.GetFullPath(".build-cache/map-editor-audit");
            await Settle();Press("New");await Settle();
            var editor=mapEditor;var canvas=editor.Canvas;
            canvas.Brush=MapBrush.Water;canvas.Rectangle=true;
            float scale=Math.Min(canvas.Size.X/96,canvas.Size.Y/72);var origin=(canvas.Size-new Vector2(96,72)*scale)*.5f;
            Vector2 P(int x,int y)=>origin+new Vector2(x+.5f,y+.5f)*scale;
            canvas._GuiInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true,Position=P(47,8)});
            canvas._GuiInput(new InputEventMouseMotion{Position=P(48,63)});
            canvas._GuiInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=false,Position=P(48,63)});
            Check(editor.Session.Document.Definition.Water!.Length==112,"rectangle drag paints river");
            Press("Undo");Check((editor.Session.Document.Definition.Water?.Length??0)==0,"toolbar undo restores terrain");Press("Redo");
            editor.Session.Paint(new(46,25),new(49,28),MapBrush.Erase,1,0,MapSymmetry.None,true);editor.Session.Commit();
            editor.Session.Paint(new(46,44),new(49,47),MapBrush.Erase,1,0,MapSymmetry.None,true);editor.Session.Commit();
            Press("Validate");Check(!MapPlayability.Check(editor.Session.Export()).Any(i=>i.Error),"two-crossing river map can launch");
            await Settle();Check(editor.GetGlobalRect().End.X<=ScreenSize.X+1&&editor.GetGlobalRect().End.Y<=ScreenSize.Y+1,"editor fits initial native viewport");
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"map-editor-en");
            var warnings=MapPlayability.Check(editor.Session.Export());
            var warningList=Descendants(editor).OfType<ItemList>().Single();
            warningList.Select(1);warningList.EmitSignal(ItemList.SignalName.ItemSelected,1);await Settle();
            Check(Descendants(editor).OfType<Label>().Any(l=>l.Text==warnings[1].Message),"selected validation issue shows full guidance");
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"map-editor-issue-detail");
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
            paused=true;SaveEffectShot(GetViewport().GetTexture().GetImage(),"map-editor-test-battle");
            battle.Commands.Execute(new SurrenderCommand(0),out _);
            ShowMenu();await Settle();
            Check(editor.Visible&&CustomMapStore.Digest(editor.Session.Export())==before,"return preserves editor document");
            DisplayServer.WindowSetSize(new(1280,720));await Settle();
            Check(editor.Size.X<=ScreenSize.X+1&&editor.Size.Y<=ScreenSize.Y+1,"editor fits 1280 by 720");
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"map-editor-small");
            var aiHash=editor.Session.Document.ContentHash();
            var fake=new MapAiTests.FakeClient();editor.AiClientFactory=(_,_)=>fake;
            Press("AI assistant");await Settle();
            var aiWindow=editor.GetChildren().OfType<Window>().Single(w=>w.Title==Loc.T("AI map assistant"));
            Descendants(aiWindow).OfType<TextEdit>().First(t=>t.Editable).Text="Create twin lakes";
            Press("Generate proposal");fake.Completion.SetResult(MapAiTests.Reply);await Settle();
            Check(editor.Session.Document.ContentHash()==aiHash,"AI preview preserves original");
            SaveEffectShot(aiWindow.GetViewport().GetTexture().GetImage(),"map-editor-ai-en");
            Check(!Descendants(aiWindow).OfType<Button>().First(b=>b.Text==Loc.T("Apply proposal")).Disabled,"valid AI proposal enables apply");
            Press("Apply proposal");Check(editor.Session.Document.ContentHash()!=aiHash,"AI apply changes map");
            aiWindow.EmitSignal(Window.SignalName.CloseRequested);Press("Undo");Check(editor.Session.Document.ContentHash()==aiHash,"AI application is one undo step");
            editor.Hide();ui.RemoveChild(editor);editor.QueueFree();mapEditor=null;
            Loc.SetLanguage(GameLanguage.SimplifiedChinese);ShowMapEditor();mapEditor!.StorageDirectory=System.IO.Path.GetFullPath(".build-cache/map-editor-audit");await Settle();
            Check(mapEditor.Size.Y<=ScreenSize.Y+1,"Chinese editor fits 720p");
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"map-editor-zh");
            Press("AI assistant");await Settle();
            var chineseAi=mapEditor.GetChildren().OfType<Window>().Single(w=>w.Title==Loc.T("AI map assistant"));
            SaveEffectShot(chineseAi.GetViewport().GetTexture().GetImage(),"map-editor-ai-zh");
            GD.Print("MAP_EDITOR_AUDIT_OK");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr("MAP_EDITOR_AUDIT_FAILED "+e);GetTree().Quit(1);}
    }
}
