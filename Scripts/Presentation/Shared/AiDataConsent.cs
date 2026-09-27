// AiDataConsent.cs — 商店版联网 AI 的会话授权与目的地说明。
// 学习顺序：DistributionPolicy.cs → 本文件 → MapEditorAi / JevUI。
// 使用方式：游戏线程；只记目的与地址，不记录密钥或内容。取消不调用后续动作，退出后重新征求授权。
using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
public static class AiDataConsent
{
    private static readonly HashSet<string> approved=new();
    public static void ShowPrivacy(Node owner)
    {
        var dialog=new AcceptDialog{Title=Loc.T("Privacy and AI"),DialogAutowrap=true,DialogText=Loc.T("Offline battles need no account or model service. Settings, maps, saves and replays stay in this app's local container unless you export them. Optional AI sends map prompts/layouts or battle observations/action choices to the service you approve. The service receives your API key and network address; its own privacy and retention terms apply. API keys and AI permissions are kept for this session only. Closing the game clears them. This build does not include advertising or analytics SDKs. You can decline AI and keep playing offline.")};
        owner.AddChild(dialog);dialog.Confirmed+=()=>dialog.QueueFree();dialog.Canceled+=()=>dialog.QueueFree();dialog.PopupCentered(new(640,350));
    }
    public static bool Require(Node owner,string destination,string purpose,Action retry)
    {
        if(!DistributionPolicy.MacAppStore)return false;
        string key=purpose+"\n"+destination;
        if(approved.Contains(key))return false;
        var dialog=new ConfirmationDialog{Title=Loc.T("Allow AI connection?"),DialogText=Loc.F("Send {0} to {1}? The service receives your data and any API key you entered. Its privacy terms apply. AI is optional; cancelling keeps offline play available.",Loc.T(purpose),destination),Exclusive=true};
        dialog.DialogAutowrap=true;owner.AddChild(dialog);
        dialog.GetOkButton().Text=Loc.T("Allow for this session");dialog.GetCancelButton().Text=Loc.T("Cancel");
        dialog.Confirmed+=()=>{approved.Add(key);dialog.Hide();dialog.QueueFree();if(GodotObject.IsInstanceValid(owner)&&owner.IsInsideTree())retry();};
        dialog.Canceled+=()=>dialog.QueueFree();
        dialog.PopupCentered(new(600,240));return true;
    }
}
