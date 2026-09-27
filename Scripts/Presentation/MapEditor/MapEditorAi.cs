// MapEditorAi.cs — 地图 AI 连接设置、只读提案预览及显式应用。
// 学习顺序：MapAiCoordinator.cs → MapAiClient.cs → 本文件。
// 使用方式：所有控件与草稿操作在游戏线程；隐藏窗口取消请求并清空内存密钥。
using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SignalFront;

public partial class MapEditorView
{
    private Window? aiWindow;
    private readonly MapAiCoordinator ai=new();
    private OptionButton aiProvider=null!,aiMode=null!,aiModels=null!;
    private LineEdit aiUrl=null!,aiModel=null!,aiKey=null!;
    private TextEdit aiPrompt=null!,aiResult=null!;
    private CheckButton aiJson=null!;
    private SpinBox aiTimeout=null!;
    private Button aiGenerate=null!,aiApply=null!;
    private MapEditorCanvas aiBefore=null!,aiAfter=null!;
    private CancellationTokenSource? modelCancellation;
    private Task<string[]>? modelTask;
    internal Func<MapAiSettings,string,IMapAiClient>? AiClientFactory;
    private MapAiSettings AiSettings()=>new((MapAiProvider)aiProvider.Selected,aiUrl.Text.Trim(),aiModel.Text.Trim(),aiJson.ButtonPressed,(int)aiTimeout.Value);
    private void OpenAi()
    {
        Canvas.Finish();ApplyProperties();
        if(aiWindow==null)BuildAi();
        Loc.Refresh(aiWindow!);
        foreach(var pair in choiceLabels.Where(p=>GodotObject.IsInstanceValid(p.Key)))for(int i=0;i<pair.Value.Length&&i<pair.Key.ItemCount;i++)pair.Key.SetItemText(i,T(pair.Value[i]));
        aiBefore.Session=new MapEditorSession(Session.Export());aiAfter.Session=new MapEditorSession(Session.Export());aiBefore.Fit();aiAfter.Fit();
        aiWindow!.PopupCentered(new Vector2I(Math.Min(1100,(int)GetViewportRect().Size.X-40),Math.Min(850,(int)GetViewportRect().Size.Y-40)));
    }
    private void BuildAi()
    {
        aiWindow=new Window{Title=T("AI map assistant"),Exclusive=true,Transient=true,MinSize=new(640,500)};AddChild(aiWindow);
        aiWindow.CloseRequested+=()=>{CancelAi();aiWindow.Hide();};
        VisibilityChanged+=()=>{if(!Visible){CancelAi();aiWindow.Hide();}};
        var scroll=new ScrollContainer();scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);aiWindow.AddChild(scroll);
        var column=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};scroll.AddChild(column);
        var connection=new HFlowContainer();column.AddChild(connection);
        aiProvider=Choice(new[]{"Ollama","OpenAI-compatible"});connection.AddChild(aiProvider);
        aiUrl=new LineEdit{CustomMinimumSize=new(360,0),PlaceholderText="http://127.0.0.1:11434"};connection.AddChild(aiUrl);
        aiModel=new LineEdit{CustomMinimumSize=new(220,0),PlaceholderText=T("Model name")};connection.AddChild(aiModel);
        connection.AddChild(Button("Load models",()=>AiTry(()=>{CancelModelList();modelCancellation=new();modelTask=new MapAiClient(AiSettings(),aiKey.Text).Models(modelCancellation.Token);aiResult.Text=T("Loading models…");})));
        aiModels=new OptionButton{CustomMinimumSize=new(200,0)};connection.AddChild(aiModels);aiModels.ItemSelected+=i=>aiModel.Text=aiModels.GetItemText((int)i);
        var options=new HFlowContainer();column.AddChild(options);
        options.AddChild(Label("API key (memory only)"));aiKey=new LineEdit{Secret=true,MaxLength=8192,CustomMinimumSize=new(210,0)};options.AddChild(aiKey);
        aiJson=new CheckButton{ButtonPressed=true};Loc.Bind(aiJson,"JSON mode");options.AddChild(aiJson);
        options.AddChild(Label("Timeout (seconds)"));aiTimeout=new SpinBox{MinValue=10,MaxValue=600,Value=180};options.AddChild(aiTimeout);
        aiMode=Choice(new[]{"Modify current map","Generate new layout"});options.AddChild(aiMode);
        var disclosure=Label("Your prompt and map layout will be sent to the configured service. Review the proposal before applying.");disclosure.AutowrapMode=TextServer.AutowrapMode.WordSmart;column.AddChild(disclosure);
        aiPrompt=new TextEdit{CustomMinimumSize=new(0,95),WrapMode=TextEdit.LineWrappingMode.Boundary,PlaceholderText=T("Describe the map or changes you want…")};column.AddChild(aiPrompt);
        var actions=new HBoxContainer();column.AddChild(actions);
        aiGenerate=Button("Generate proposal",GenerateAi);actions.AddChild(aiGenerate);
        actions.AddChild(Button("Cancel / discard",()=>{CancelAi();aiResult.Text=T("Proposal discarded.");}));
        aiApply=Button("Apply proposal",()=>AiTry(()=>{Canvas.Finish();ApplyProperties();if(!ai.Apply(Session))throw new InvalidOperationException(T("Proposal cannot be applied. Check errors or generate again."));Sync();aiApply.Disabled=true;aiResult.Text=T("Proposal applied. Undo restores the previous map.");}));aiApply.Disabled=true;actions.AddChild(aiApply);
        actions.AddChild(Button("Close",()=>{CancelAi();aiWindow.Hide();}));
        var previews=new HBoxContainer();column.AddChild(previews);
        MapEditorCanvas Preview(string title){var box=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};previews.AddChild(box);box.AddChild(Label(title));var canvas=new MapEditorCanvas{Session=new MapEditorSession(Session.Export()),MouseFilter=MouseFilterEnum.Ignore,FocusMode=FocusModeEnum.None,CustomMinimumSize=new(280,230),SizeFlagsHorizontal=SizeFlags.ExpandFill,Grid=false};box.AddChild(canvas);return canvas;}
        aiBefore=Preview("Current map");aiAfter=Preview("AI proposal");
        aiResult=new TextEdit{Editable=false,CustomMinimumSize=new(0,140),WrapMode=TextEdit.LineWrappingMode.Boundary};
        aiResult.AddThemeColorOverride("font_readonly_color",UiPalette.Foreground);column.AddChild(aiResult);
        AiTry(()=>{var s=MapAiClient.LoadSettings(Path.Combine(Root,"ai-settings.json"));aiProvider.Select((int)s.Provider);aiUrl.Text=s.BaseUrl;aiModel.Text=s.Model;aiJson.ButtonPressed=s.JsonMode;aiTimeout.Value=s.TimeoutSeconds;});
        if(string.IsNullOrEmpty(aiUrl.Text))aiUrl.Text=MapAiSettings.Default.BaseUrl;
        aiProvider.ItemSelected+=i=>{CancelAi();aiModels.Clear();aiUrl.Text=i==0?"http://127.0.0.1:11434":"https://api.openai.com/v1";aiModel.Text="";};
        aiUrl.TextChanged+=_=>{CancelAi();aiModels.Clear();};
    }
    private void GenerateAi()=>AiTry(()=>
    {
        Canvas.Finish();ApplyProperties();aiApply.Disabled=true;
        string destination=MapAiClient.BaseUrl(AiSettings());
        if(AiDataConsent.Require(aiWindow!,destination,"your prompt and map layout",GenerateAi))return;
        var settings=AiSettings();var client=AiClientFactory?.Invoke(settings,aiKey.Text)??new MapAiClient(settings,aiKey.Text);
        MapAiClient.SaveSettings(Path.Combine(Root,"ai-settings.json"),settings);
        ai.Start(Session,aiPrompt.Text,aiMode.Selected==1,client);
        aiBefore.Session=new MapEditorSession(Session.Export());aiBefore.Fit();aiAfter.Session=new MapEditorSession(Session.Export());aiAfter.Fit();
        aiGenerate.Disabled=true;aiResult.Text=T("Generating proposal…");
    });
    private void PollAi()
    {
        if(aiWindow==null)return;
        AiTry(()=>
        {
            if(ai.Poll(Session))
            {
                var p=ai.Proposal!;aiAfter.Session=new MapEditorSession(p.Candidate);aiAfter.Fit();
                aiResult.Text=p.Summary+"\n"+p.OperationCount+" "+T("operations")+"\n"+string.Join("\n",p.Issues.Select(i=>(i.Error?"✕ ":"△ ")+i.Message));
                aiApply.Disabled=p.Issues.Any(i=>i.Error);
            }
            if(modelTask?.IsCompleted==true){var task=modelTask;modelTask=null;modelCancellation?.Dispose();modelCancellation=null;var names=task.GetAwaiter().GetResult();aiModels.Clear();foreach(var item in names)aiModels.AddItem(item);if(names.Length>0){aiModels.Select(0);aiModel.Text=names[0];}aiResult.Text=names.Length+" "+T("models available");}
        });
        aiGenerate.Disabled=ai.Busy;
    }
    private void AiTry(Action action)
    {
        try{action();}
        catch(Exception e)when(e is InvalidDataException or IOException or ArgumentException or InvalidOperationException or System.Text.Json.JsonException or OperationCanceledException or TimeoutException or UnauthorizedAccessException)
        {aiResult.Text=e is System.Text.Json.JsonException?T("The AI response is not valid JSON."):e is OperationCanceledException?T("Request cancelled."):e.Message;aiApply.Disabled=true;aiGenerate.Disabled=false;}
    }
    private void CancelModelList(){modelCancellation?.Cancel();modelCancellation?.Dispose();modelCancellation=null;if(modelTask!=null)_=modelTask.ContinueWith(t=>{_=t.Exception;},TaskContinuationOptions.OnlyOnFaulted|TaskContinuationOptions.ExecuteSynchronously);modelTask=null;}
    private void CancelAi(){ai.Cancel();CancelModelList();if(aiWindow!=null){aiKey.Text="";aiApply.Disabled=true;aiGenerate.Disabled=false;}}
    public override void _ExitTree(){ai.Dispose();CancelModelList();}
}
