// ModelProviderUI.cs — 定义 Jev/Laya 平台入口并隔离历史模型诊断界面。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupModelProviderUI、EnsureCompatibleModel、ShowModelProvider。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：定义 Jev/Laya 平台入口并隔离历史模型诊断界面；与同名 partial 类型共享状态。
public partial class Main
{
    private AcceptDialog providerDialog=null!;
    private LineEdit providerUrl=null!,providerName=null!,providerKey=null!;
    private CheckBox providerJson=null!;
    private Label providerError=null!;
    private string compatibleModelName="";
    private const string ProviderConfigPath="user://model-provider.cfg";
    // Generic transports remain available only to explicit historical regression audits.
    // Normal launches, screenshots and production exports expose Jev and macOS Laya only.
    private static bool LegacyModelDiagnostics
    {
        get
        {
#if DIAGNOSTICS
            // --participant-replay-audit records and replays model strategy, tactics and usage events, so it needs the
            // participant model runtime that normal launches no longer start.
            return OS.GetCmdlineUserArgs().Any(arg=>arg is "--provider-ui-audit" or "--participant-lobby-audit" or "--participant-keychain-audit" or "--participant-replay-audit"
                ||arg.StartsWith("--participant-persistence-audit=",StringComparison.Ordinal));
#else
            return false;
#endif
        }
    }
    private static bool LayaAvailable=>OperatingSystem.IsMacOS()&&!DistributionPolicy.MacAppStore;

    // Stable item IDs are independent of platform-specific list indices and saved values.
    private static void PopulateParticipantControllers(OptionButton choice,bool macOS)
    {
        choice.Clear();
        var names=macOS?new[]{"Human","Jev","Laya","Rules"}:new[]{"Human","Jev","Rules"};
        foreach(var name in names)choice.AddItem(Loc.T(name),name switch{"Human"=>0,"Jev"=>1,"Laya"=>2,_=>3});
        choice.SetMeta("participant_choices",names);
    }
    private static void SelectParticipantController(OptionButton choice,int id)
    {
        int index=choice.GetItemIndex(id);
        choice.Select(index>=0?index:choice.GetItemIndex(3));
    }
    // Apply only to new/live-loaded games, never to historical replay snapshots.
    private static ParticipantConfig SupportedLiveParticipant(ParticipantConfig seat,bool macOS)
    {
        bool unavailable=seat.Controller==ParticipantController.ExternalAgent&&
            (seat.ExternalProvider==null||seat.ExternalProvider==AgentProvider.Laya&&!macOS);
        return seat with {Model=new(),Controller=unavailable?ParticipantController.Computer:seat.Controller,
            ExternalProvider=unavailable?null:seat.ExternalProvider,RuleBaseline=unavailable?false:seat.RuleBaseline};
    }
    private void SetupModelProviderUI()
    {
        if(!LegacyModelDiagnostics)return;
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
        if(!LegacyModelDiagnostics||string.IsNullOrWhiteSpace(compatibleModelName))return;
        string name=OllamaBrain.CompatiblePrefix+compatibleModelName;
        int index=-1;for(int i=0;i<models.ItemCount;i++)if(ModelChoiceName(i)==name){index=i;break;}
        if(index<0){AddModelChoice(name);index=models.ItemCount-1;}
        if(select)models.Select(index);
    }
    private void ShowModelProvider()
    {
        if(!LegacyModelDiagnostics){ShowJev();return;}
        providerUrl.Text=brain.CompatibleBaseUrl;providerName.Text=compatibleModelName;providerKey.Text=brain.CompatibleApiKey;providerJson.ButtonPressed=brain.CompatibleJsonMode;
        providerDialog.Title=Loc.T("Optional OpenAI-compatible API");providerDialog.OkButtonText=Loc.T("Apply API settings");
        providerName.PlaceholderText=Loc.T("Exact model ID");Loc.Refresh(providerDialog);
        providerError.Text="";providerDialog.PopupCentered(new Vector2I(620,390));
    }
}
