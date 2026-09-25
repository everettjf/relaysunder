using Godot;
using System;

namespace SignalFront;
public partial class Main
{
    private async System.Threading.Tasks.Task AuditModelProviderUI()
    {
        try
        {
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            compatibleModelName="test-compatible-model";EnsureCompatibleModel(true);UpdateMenuAiControls();
            if(ModelChoiceName(models.Selected)!="API / test-compatible-model"||!interval.Editable)throw new Exception("API selection failed");
            ApplyModelList(++modelRefreshRevision,new[]{"local-test-model"});
            if(ModelChoiceName(models.Selected)!="API / test-compatible-model")throw new Exception("Ollama refresh lost API selection");
            ShowModelProvider();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            providerUrl.Text="bad-url";providerDialog.EmitSignal(AcceptDialog.SignalName.Confirmed);
            if(!providerDialog.Visible||providerError.Text=="")throw new Exception("Invalid config accepted");
            providerUrl.Text="http://localhost:1234/v1";providerKey.Text="";providerError.Text="";
            if(!providerKey.Secret)throw new Exception("Key is not masked");
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng("/private/tmp/ra7-provider-ui.png");
            providerDialog.Hide();models.Select(0);UpdateMenuAiControls();
            if(interval.Editable)throw new Exception("Rules-only mode still schedules model controls");
            GD.Print("PROVIDER_UI_OK selection, refresh, validation, masked key and rules-only controls");QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr(e);QuitWithAudio(1);}
    }
}
