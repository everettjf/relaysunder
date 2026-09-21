using Godot;
using System;
namespace SignalFront;
public partial class Main
{
    private AcceptDialog providerDialog=null!;
    private LineEdit providerUrl=null!,providerName=null!,providerKey=null!;
    private CheckBox providerJson=null!;
    private Label providerError=null!;
    private string compatibleModelName="";
    private const string ProviderConfigPath="user://model-provider.cfg";
    private void SetupModelProviderUI()
    {
        providerDialog=new AcceptDialog{Title=Loc.T("Optional OpenAI-compatible API"),Size=new(620,390),Exclusive=true};
        AddChild(providerDialog);providerDialog.GetOkButton().Text=Loc.T("Apply API settings");
        providerDialog.Theme=CreateDialogTheme();
        AlignDialogActions(providerDialog);
        providerDialog.DialogHideOnOk=false;
        var form=new VBoxContainer();providerDialog.AddChild(form);
        Label Caption(string source){var label=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(560,0)};Loc.Bind(label,source);return label;}
        form.AddChild(Caption("Base URL (include /v1 if required by your server)"));
        providerUrl=new LineEdit{Text="http://127.0.0.1:1234/v1",CustomMinimumSize=new(560,36)};form.AddChild(providerUrl);
        form.AddChild(Caption("Model name"));providerName=new LineEdit{PlaceholderText=Loc.T("Exact model ID"),CustomMinimumSize=new(560,36)};form.AddChild(providerName);
        form.AddChild(Caption("API key (optional; kept only for this session)"));
        providerKey=new LineEdit{Secret=true,CustomMinimumSize=new(560,36),Text=System.Environment.GetEnvironmentVariable("RA7_AI_API_KEY")??""};form.AddChild(providerKey);
        providerJson=new CheckBox{Text=Loc.T("Request JSON mode (disable if unsupported)"),ButtonPressed=true};form.AddChild(providerJson);
        form.AddChild(Caption("Rules keep running while the model responds.\nSelecting this provider sends battle observations to your server."));
        Loc.Bind(providerJson,"Request JSON mode (disable if unsupported)");
        providerError=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(560,22)};form.AddChild(providerError);
        var config=new ConfigFile();
        if(config.Load(ProviderConfigPath)==Error.Ok)
        {
            providerUrl.Text=config.GetValue("api","base_url",providerUrl.Text).AsString();
            providerName.Text=config.GetValue("api","model","").AsString();
            providerJson.ButtonPressed=config.GetValue("api","json_mode",true).AsBool();
        }
        compatibleModelName=providerName.Text;brain.CompatibleJsonMode=providerJson.ButtonPressed;brain.CompatibleBaseUrl=providerUrl.Text;brain.CompatibleApiKey=providerKey.Text;
        providerDialog.Confirmed+=()=>{
            try
            {
                OllamaBrain.CompletionUri(providerUrl.Text);
                if(providerName.Text.Trim().Length>180)throw new ArgumentException("Model name must be 180 characters or fewer.");
                if(string.IsNullOrWhiteSpace(providerName.Text))throw new ArgumentException("Enter a model name.");
                if(providerKey.Text.Contains('\n')||providerKey.Text.Contains('\r'))throw new ArgumentException("API key must be a single line.");
                brain.CompatibleJsonMode=providerJson.ButtonPressed;brain.CompatibleBaseUrl=providerUrl.Text.Trim();brain.CompatibleApiKey=providerKey.Text.Trim();
                var saved=new ConfigFile();saved.SetValue("api","base_url",brain.CompatibleBaseUrl);saved.SetValue("api","model",providerName.Text.Trim());saved.SetValue("api","json_mode",providerJson.ButtonPressed);
                var savedResult=saved.Save(ProviderConfigPath);
                compatibleModelName=providerName.Text.Trim();
                for(int i=models.ItemCount-1;i>=0;i--)if(ModelChoiceName(i).StartsWith(OllamaBrain.CompatiblePrefix))models.RemoveItem(i);
                ++modelRefreshRevision;EnsureCompatibleModel(true);UpdateMenuAiControls();
                connection.Text=Loc.T(savedResult==Error.Ok?"API selected. Local rules remain active while waiting.":"API selected for this session; settings could not be saved.");
                providerDialog.Hide();
            }
            catch(ArgumentException e){providerError.Text=e.Message;}
        };
    }
    private void EnsureCompatibleModel(bool select=false)
    {
        if(string.IsNullOrWhiteSpace(compatibleModelName))return;
        string name=OllamaBrain.CompatiblePrefix+compatibleModelName;
        int index=-1;for(int i=0;i<models.ItemCount;i++)if(ModelChoiceName(i)==name){index=i;break;}
        if(index<0){AddModelChoice(name);index=models.ItemCount-1;}
        if(select)models.Select(index);
    }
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
    private void ShowModelProvider()
    {
        providerUrl.Text=brain.CompatibleBaseUrl;providerName.Text=compatibleModelName;providerKey.Text=brain.CompatibleApiKey;providerJson.ButtonPressed=brain.CompatibleJsonMode;
        providerDialog.Title=Loc.T("Optional OpenAI-compatible API");providerDialog.OkButtonText=Loc.T("Apply API settings");
        providerName.PlaceholderText=Loc.T("Exact model ID");Loc.Refresh(providerDialog);
        providerError.Text="";providerDialog.PopupCentered(new Vector2I(620,390));
    }
}
