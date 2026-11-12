// KeyBindings.cs — 战斗指令快捷键的可重绑定表：默认值、读取与保存、冲突交换、设置面板与侧栏按钮标签。
// 学习顺序：Scripts/Presentation/Input/MainInput.cs（_UnhandledInput 的按键分派）→ Scripts/Presentation/Input/ControlSettings.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；KeyFor/KeyPressedFor 取代硬编码键值，绑定保存在 user://settings.cfg 的 controls 节（key_<id>）。命令行审计不读取玩家绑定。
// 阅读入口：BattleKeys、KeyFor、LoadKeyBindings、SaveKeyBindings、BuildKeyBindingPanel、CaptureKeyBinding。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

// Presentation only: a binding decides which key calls an existing order helper; it never changes an order, a rule
// or a replay. Keys with a fixed role elsewhere (Escape, function keys, digits, arrows, Space, Pause, Home and the
// zoom keys) cannot be assigned, so a rebinding can never hide the menu, saves, groups or the camera.
public partial class Main
{
    private sealed record BattleKey(string Id,string Label,Key Default);
    private static readonly BattleKey[] BattleKeys=
    {
        new("attack_move","Attack-move",Key.A),new("move","Move",Key.M),new("patrol","Patrol",Key.P),
        new("stop","Stop",Key.S),new("guard","Guard",Key.G),new("deploy","Deploy",Key.D),new("scatter","Scatter",Key.X),
        new("hold","Hold position",Key.H),new("autonomy","Return to AI control",Key.Q),
        new("select_army","Select army",Key.Tab),new("select_type","Select same type",Key.E),
        new("sell","Sell mode",Key.Z),new("repair","Repair mode",Key.C)
    };
    private readonly Dictionary<string,Key> keyBindings=BattleKeys.ToDictionary(k=>k.Id,k=>k.Default);
    private readonly Dictionary<string,Button> keyBindingButtons=new();
    private Control? keyBindingPanel;
    private Label? keyBindingStatus;
    private string? keyBindingCapture;

    private Key KeyFor(string action)=>keyBindings[action];
    private bool KeyPressedFor(InputEventKey key,string action)=>key.Keycode==keyBindings[action];
    private static string KeyLabel(Key key)=>OS.GetKeycodeString(key);

    private static bool Bindable(Key key)=>key!=Key.None&&key!=Key.Escape&&key!=Key.Space&&key!=Key.Pause&&key!=Key.Home&&
        key!=Key.Enter&&key!=Key.KpEnter&&key!=Key.Equal&&key!=Key.Minus&&key!=Key.Plus&&
        key is not (Key.Left or Key.Right or Key.Up or Key.Down or Key.Shift or Key.Ctrl or Key.Alt or Key.Meta or Key.Capslock)&&
        !(key>=Key.Key0&&key<=Key.Key9)&&!(key>=Key.F1&&key<=Key.F35);

    private void LoadKeyBindings(ConfigFile config,bool commandLineRun)
    {
        if(commandLineRun)return;
        foreach(var action in BattleKeys)
        {
            var stored=config.GetValue("controls","key_"+action.Id,(long)action.Default);
            if(stored.VariantType!=Variant.Type.Int)continue;
            var key=(Key)(long)stored;
            if(Bindable(key))keyBindings[action.Id]=key;
        }
        // A hand-edited file may bind two actions to one key: later duplicates fall back to any free default.
        var used=new HashSet<Key>();
        foreach(var action in BattleKeys)
            if(!used.Add(keyBindings[action.Id]))
            {
                keyBindings[action.Id]=action.Default;
                if(!used.Add(action.Default))keyBindings[action.Id]=Key.None;
            }
    }

    private void SaveKeyBindings(ConfigFile config)
    {
        foreach(var action in BattleKeys)config.SetValue("controls","key_"+action.Id,(long)keyBindings[action.Id]);
    }

    // The six sidebar command buttons print their key; they follow the binding and the language.
    private void BindCommandKeyLabel(Button button,string label,string action)
        =>Loc.BindRender(button,()=>keyBindings[action]==Key.None?Loc.T(label):$"{Loc.T(label)} [{KeyLabel(keyBindings[action])}]");

    /// <summary>Adds the "Key bindings" button to the settings panel and builds the (hidden) binding list.</summary>
    private void BuildKeyBindingPanel(Control settingsBox,Vector2 position,Vector2 size)
    {
        var open=ButtonAt(settingsBox,"Key bindings",position,size,()=>{keyBindingCapture=null;RefreshKeyBindingButtons();keyBindingPanel!.Visible=true;keyBindingPanel.MoveToFront();});
        open.TooltipText=Loc.T("Change the keys for battle commands. Menu, save, group and camera keys are fixed.");
        var panel=Panel(audioSettings,new(330,150),new(620,590),new Color(UiPalette.Surface));
        panel.Visible=false;keyBindingPanel=panel;
        LabelAt(panel,"KEY BINDINGS",new(30,20),new(560,32),20);
        LabelAt(panel,"Click a command, then press the new key. Esc cancels.",new(30,54),new(560,20),12,muted);
        for(int i=0;i<BattleKeys.Length;i++)
        {
            var action=BattleKeys[i];
            float y=86+i*32;
            LabelAt(panel,action.Label,new(30,y+4),new(330,22),13);
            var button=ButtonAt(panel,"",new(370,y),new(220,28),()=>BeginKeyBindingCapture(action.Id));
            keyBindingButtons[action.Id]=button;
        }
        keyBindingStatus=LabelAt(panel,"",new(30,508),new(560,20),12,muted);
        ButtonAt(panel,"Restore defaults",new(30,538),new(200,34),()=>
        {
            foreach(var action in BattleKeys)keyBindings[action.Id]=action.Default;
            keyBindingCapture=null;keyBindingStatus!.Text=Loc.T("Default keys restored.");RefreshKeyBindingButtons();
        });
        StylePrimaryAction(ButtonAt(panel,"Done",new(410,538),new(180,34),()=>{keyBindingCapture=null;panel.Visible=false;}));
        RefreshKeyBindingButtons();
    }

    private void BeginKeyBindingCapture(string action)
    {
        keyBindingCapture=action;
        keyBindingStatus!.Text=Loc.T("Press a key...");
        RefreshKeyBindingButtons();
    }

    private void RefreshKeyBindingButtons()
    {
        foreach(var (id,button) in keyBindingButtons)
            button.Text=keyBindingCapture==id?"...":keyBindings[id]==Key.None?Loc.T("Unassigned"):KeyLabel(keyBindings[id]);
        Loc.Refresh(ui);
    }

    /// <summary>Called first from _Input: while a binding is being captured the next key press belongs to it.
    /// Returns true when the event was consumed.</summary>
    private bool CaptureKeyBinding(InputEvent input)
    {
        if(keyBindingPanel is not {Visible:true}||!audioSettings.Visible){keyBindingCapture=null;return false;}
        if(input is not InputEventKey{Pressed:true,Echo:false} key)return false;
        if(keyBindingCapture==null)
        {
            if(key.Keycode!=Key.Escape)return false;
            keyBindingPanel.Visible=false;return true;
        }
        string action=keyBindingCapture;keyBindingCapture=null;
        if(key.Keycode==Key.Escape)keyBindingStatus!.Text=Loc.T("Key unchanged.");
        else if(!Bindable(key.Keycode))keyBindingStatus!.Text=Loc.F("{0} is reserved and cannot be assigned.",KeyLabel(key.Keycode));
        else
        {
            // Two commands never share a key: the previous holder takes the key this command gives up.
            var holder=BattleKeys.FirstOrDefault(k=>k.Id!=action&&keyBindings[k.Id]==key.Keycode);
            if(holder!=null)keyBindings[holder.Id]=keyBindings[action];
            keyBindings[action]=key.Keycode;
            keyBindingStatus!.Text=holder==null?Loc.F("Bound to {0}.",KeyLabel(key.Keycode)):Loc.F("Bound to {0}; {1} takes the old key.",KeyLabel(key.Keycode),Loc.T(holder.Label));
        }
        RefreshKeyBindingButtons();
        return true;
    }
}
