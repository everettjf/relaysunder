// MacStoreAudit.cs — 真实沙盒中的存取、渠道限制、AI 授权与原生文件面板审计。
// 学习顺序：DistributionPolicy → CustomMapStore → MapEditorView。
// 使用方式：仅本地诊断沙盒导出；数据写入容器。--store-file-panel 由人工操作原生面板。
using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
public partial class Main
{
    private async Task AuditMacStore()
    {
        try
        {
            void Check(bool result,string message){if(!result)throw new Exception(message);GD.Print("STORE_CHECK "+message);}
            Check(DistributionPolicy.MacAppStore,"store export feature enabled");
            Check(OS.GetUserDataDir().Contains("/Containers/"),"user data is inside app container");
            Check(!LayaAvailable&&LocalJevKey()=="","no external runtime launcher or shell credentials");
            string directory=Path.Combine(OS.GetUserDataDir(),"store-audit");Directory.CreateDirectory(directory);
            var map=CustomMap.Blank();string path=Path.Combine(directory,"map.orbmap"),backups=Path.Combine(directory,"backups");
            CustomMapStore.WriteSelectedFile(path,map,backups);
            CustomMapStore.WriteSelectedFile(path,map with{Definition=map.Definition with{Name="Changed"}},backups);
            File.WriteAllText(path,"damaged");var recovered=CustomMapStore.ReadSelectedFile(path,backups,out bool fallback);
            Check(fallback&&recovered.ContentHash()==map.ContentHash(),"container backup recovers selected-file overwrite");
            Check(!File.Exists(path+".bak")&&!File.Exists(path+".tmp"),"selected-file writes do not need sibling access");
            string forbidden="/private/tmp/relaysunder-ungranted-"+Guid.NewGuid()+".txt";bool denied=false;
            try{File.WriteAllText(forbidden,"sandbox probe");File.Delete(forbidden);}catch(UnauthorizedAccessException){denied=true;}
            Check(denied,"OS denies writes outside granted paths");
            if(OS.GetCmdlineUserArgs().Contains("--store-network-probe"))
            {
                var client=new MapAiClient(new(MapAiProvider.Ollama,"http://127.0.0.1:18379","audit"),"");
                Check((await client.Models(default)).Contains("audit"),"sandbox permits requested outbound model-list HTTP");
                var reply=await client.Complete(MapAiPlan.CreatePrompt(map,"Create twin lakes",false),default);
                Check(MapAiPlan.Compile(map,reply,false).Candidate.Definition.Water!.Length==24,"sandbox receives and validates model reply");
            }
            Loc.SetLanguage(GameLanguage.English);ShowMapEditor();mapEditor!.StorageDirectory=directory;
            var editor=mapEditor;editor.Session.ApplyProposal(map with{Id=editor.Session.Document.Id},editor.Session.Revision);
            var picker=editor.GetChildren().OfType<FileDialog>().Single();Check(picker.UseNativeDialog,"map editor requests native file panel");
            bool invoked=false;Check(AiDataConsent.Require(editor,"http://localhost:18379","your prompt and map layout",()=>invoked=true),"AI requires consent before continuation");
            var consent=editor.GetChildren().OfType<ConfirmationDialog>().Last();consent.EmitSignal(ConfirmationDialog.SignalName.Canceled);consent.Hide();
            Check(!invoked,"cancel sends no AI request");
            Check(AiDataConsent.Require(editor,"http://localhost:18379","your prompt and map layout",()=>invoked=true),"cancel does not remember consent");
            consent=editor.GetChildren().OfType<ConfirmationDialog>().Last();consent.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
            Check(invoked&&!AiDataConsent.Require(editor,"http://localhost:18379","your prompt and map layout",()=>{}),"consent is scoped to a session and destination");
            Check(AiDataConsent.Require(editor,"http://localhost:18380","your prompt and map layout",()=>{}),"a new destination needs consent");
            consent=editor.GetChildren().OfType<ConfirmationDialog>().Last();consent.EmitSignal(ConfirmationDialog.SignalName.Canceled);consent.Hide();
            for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(OS.GetCmdlineUserArgs().Contains("--store-file-panel"))
            {
                // This signal is received only after a real macOS save panel selection.
                picker.FileSelected+=selected=>
                {
                    try
                    {
                        Check(File.Exists(selected),"native panel granted external save");
                        editor.Session.Paint(new(35,15),new(35,15),MapBrush.Rock,1,0,MapSymmetry.None,false);editor.Session.Commit();
                        Descendants(editor).OfType<Button>().First(b=>b.Text==Loc.T("Save")).EmitSignal(BaseButton.SignalName.Pressed);
                        Check(CustomMapStore.Read(selected).Definition.Rocks!.Contains(new Vector2I(35,15)),"subsequent save works with the panel grant");
                        GD.Print("MAC_STORE_FILE_PANEL_OK "+selected);GetTree().Quit();
                    }
                    catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
                };
                Descendants(editor).OfType<Button>().First(b=>b.Text==Loc.T("Save as")).EmitSignal(BaseButton.SignalName.Pressed);
                GD.Print("MAC_STORE_PANEL_WAITING");return;
            }
            GD.Print("MAC_STORE_AUDIT_OK");GetTree().Quit();
        }
        catch(Exception error){GD.PrintErr("MAC_STORE_AUDIT_FAILED "+error);GetTree().Quit(1);}
    }
}
