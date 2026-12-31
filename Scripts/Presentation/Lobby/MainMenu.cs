// MainMenu.cs — 构建主菜单页面和快速开局入口。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupMainMenu、PlaceMenu、MenuLabel、MenuPage。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// The home screen is one compact panel docked to the right edge, so the menu art stays visible, with
// two pages inside it. The first page answers "how do I start playing" with a battlefield, an
// opponent and one large start button; faction, unit AI, the optional model, the drills and the
// diagnostics live one click away behind the Advanced switch. The start button, its summary line and
// the utility row are outside both pages, so the primary action never moves or disappears.
public partial class Main
{
    private Control menuQuickPage=null!,menuAdvancedPage=null!;
    private Button pageSwitchButton=null!,quitMenuButton=null!;
    private Label menuStartHint=null!,mapHint=null!;
    private Button mapEntryButton=null!;
    private bool menuAdvancedTab;
    // One narrow column, two thirds of the earlier panel width, docked to the right edge. Everything
    // is a single vertical stack; only the small paired rows share a line.
    // One rhythm for both pages: a section label is 14 tall, a full row 30, a half row 26, and every step is 34
    // so the gaps are even instead of 22, 34 and 66 pixels depending on the block.
    private const float MenuWidth=440f,MenuHeight=600f,MenuPageTop=104f,MenuContentWidth=384f,MenuPad=28f;
    private const float MenuHalfButton=186f,MenuHalfGap=12f;
    private const string AdvancedLabel="Advanced settings  >",QuickLabel="<  Quick start";
    private void SetupMainMenu()
    {
        menu=Panel(ui,Vector2.Zero,new(MenuWidth,MenuHeight),new Color(UiPalette.Surface));
        menu.Theme=CreateInterfaceTheme();
        MenuLabel(menu,"RelaySunder",new(MenuPad,14),new(MenuContentWidth,44),28);
        MenuLabel(menu,"INTERPLANETARY REAL-TIME STRATEGY",new(MenuPad,58),new(MenuContentWidth,15),10,cyan);
        MenuLabel(menu,"Pick a battlefield, then press START SKIRMISH.",new(MenuPad,78),new(MenuContentWidth,16),10,muted);
        menuQuickPage=MenuPage();
        menuAdvancedPage=MenuPage();
        BuildQuickPage();
        BuildAdvancedPage();
        // Shared by both pages, so switching pages can never move the primary action or the way out.
        start=ButtonAt(menu,"START SKIRMISH  →",new(MenuPad,440),new(MenuContentWidth,38),()=>StartMatch(true));start.Disabled=true;StylePrimaryAction(start);
        start.TooltipText=Loc.T("Begin a standard skirmish on the selected battlefield.");
        menuStartHint=MenuLabel(menu,"",new(MenuPad,482),new(MenuContentWidth,44),10,muted);
        menuStartHint.MaxLinesVisible=2;menuStartHint.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        menuStartHint.TooltipText=Loc.T("First steps: build a power plant, then a refinery, then a barracks.\nDrag with the left button to select, right-click to move or attack.");
        pageSwitchButton=ButtonAt(menu,AdvancedLabel,new(MenuPad,530),new(MenuHalfButton,24),()=>SelectMenuTab(!menuAdvancedTab));
        pageSwitchButton.TooltipText=Loc.T("Faction, unit AI level, AI controllers and the training drills.");
        quitMenuButton=ButtonAt(menu,"Quit game",new(MenuPad+MenuHalfButton+MenuHalfGap,530),new(MenuHalfButton,24),RequestQuit);
        quitMenuButton.TooltipText=Loc.T("Close RelaySunder (Cmd+Q). You will be asked to confirm; cancelling returns here.");
        ButtonAt(menu,"Settings [F10]",new(MenuPad,558),new(MenuHalfButton,24),ToggleAudioSettings).TooltipText=Loc.T("Sound, music, mute and pause-on-focus-loss.");
        ButtonAt(menu,"Manual [F1]",new(MenuPad+MenuHalfButton+MenuHalfGap,558),new(MenuHalfButton,24),ToggleFieldManual).TooltipText=Loc.T("Controls, economy, capture, air, sea, missiles and unit AI.");
        SyncMapEntry();
        RefreshSaveEntry();
        SelectMenuTab(false);RefreshMenuLanguage();
        // Menu actions must be reachable with Tab/Shift+Tab and activated with Enter/Space.
        // Battle buttons deliberately keep their separate, shortcut-oriented focus policy.
        foreach(var button in Descendants(menu).OfType<Button>())
            button.FocusMode=Control.FocusModeEnum.All;
    }
    private void PlaceMenu()
    {
        var size=ScreenSize;
        menu.Position=new(Mathf.Max(20,size.X-MenuWidth-36),Mathf.Max(20,(size.Y-MenuHeight)*.5f));
    }
    // A Label is clamped up to its minimum size before the font-size override is live, which would let
    // a long battlefield description draw past this narrow panel. The intended box is restored once
    // the override and the autowrap measurement are active; the layout audit then checks that the
    // re-flowed text really fits it.
    private Label MenuLabel(Control parent,string text,Vector2 position,Vector2 size,int fontSize,Color? color=null)
    {
        // LabelAt resolves shared text roles for every page.
        var label=LabelAt(parent,text,position,size,fontSize,color);
        label.Size=size;
        return label;
    }
    private Control MenuPage()
    {
        var page=new Control{Position=Vector2.Zero,Size=new(MenuWidth,MenuHeight),MouseFilter=Control.MouseFilterEnum.Ignore};
        menu.AddChild(page);
        return page;
    }
    // Four decisions and one start button, top to bottom: where, against what, and how to be taught.
    private void BuildQuickPage()
    {
        MenuLabel(menuQuickPage,"Starting credits",new(MenuPad,MenuPageTop+282),new(185,30),12,muted);
        var funds=StartingFundsChoice();funds.Position=new(MenuPad+MenuHalfButton+MenuHalfGap,MenuPageTop+280);funds.Size=new(MenuHalfButton,30);menuQuickPage.AddChild(funds);
        MenuLabel(menuQuickPage,"BATTLEFIELD",new(MenuPad,MenuPageTop),new(MenuContentWidth,14),10,muted);
        // One entry: the current map, and a page to choose another one.
        mapEntryButton=ButtonAt(menuQuickPage,"",new(MenuPad,MenuPageTop+16),new(MenuContentWidth,30),ShowMapPicker);
        mapEntryButton.AddThemeFontSizeOverride("font_size",12);
        mapChoice=new OptionButton{Position=new(-600,0),Size=new(MenuContentWidth,34),Visible=false};
        foreach(var map in Maps.All)mapChoice.AddItem($"{Loc.T(map.Name)}  /  {map.Width} x {map.Height}");
        mapChoice.Select(Maps.DefaultIndex);menuQuickPage.AddChild(mapChoice);
        mapHint=MenuLabel(menuQuickPage,"",new(MenuPad,MenuPageTop+50),new(MenuContentWidth,28),10,muted);
        mapChoice.ItemSelected+=_=>{SyncMapEntry();UpdateMenuStartHint();};
        MenuLabel(menuQuickPage,"OPPONENT",new(MenuPad,MenuPageTop+84),new(MenuContentWidth,14),10,muted);
        difficultyChoice=new OptionButton{Position=new(MenuPad,MenuPageTop+100),Size=new(MenuContentWidth,30)};
        foreach(var difficulty in Enum.GetValues<OpponentDifficulty>())difficultyChoice.AddItem(Difficulties.Get(difficulty).Name);
        menuQuickPage.AddChild(difficultyChoice);
        void DescribeDifficulty()=>difficultyChoice.TooltipText=Difficulties.Get((OpponentDifficulty)difficultyChoice.Selected).Description+Loc.T(" Same prices, income, health, vision and unit AI rules.");
        difficultyChoice.ItemSelected+=_=>{DescribeDifficulty();UpdateMenuStartHint();};DescribeDifficulty();
        ButtonAt(menuQuickPage,"GUIDED TRAINING / start here",new(MenuPad,MenuPageTop+146),new(MenuContentWidth,30),StartTutorial)
            .TooltipText=Loc.T("Twenty guided cases that teach economy, capture, air, sea and missiles. No model needed.");
        loadMenuButton=ButtonAt(menuQuickPage,"Load saved skirmish",new(MenuPad,MenuPageTop+180),new(MenuContentWidth,30),QuickLoad);
        ButtonAt(menuQuickPage,"Custom battle",new(MenuPad,MenuPageTop+232),new(MenuHalfButton,30),ShowParticipantLobby);
        ButtonAt(menuQuickPage,"Campaign",new(MenuPad+MenuHalfButton+MenuHalfGap,MenuPageTop+232),new(MenuHalfButton,30),ShowCampaignMenu)
            .TooltipText=Loc.T("Three short missions with objectives, and the missions you export from the map editor.");
        MenuLabel(menuQuickPage,"New here? Guided training teaches the first five minutes.",new(MenuPad,MenuPageTop+214),new(MenuContentWidth,14),10,muted);
    }
    // Set once and then forgotten: faction, unit AI, the optional model, the drills and the monitor.
    private void BuildAdvancedPage()
    {
        MenuLabel(menuAdvancedPage,"PLAYER & UNIT AI",new(MenuPad,MenuPageTop),new(MenuContentWidth,18),12,muted);
        factionChoice=new OptionButton{Position=new(MenuPad,MenuPageTop+18),Size=new(MenuContentWidth,30)};
        factionChoice.AddItem(Loc.T("Bastion Union / armor & repair"));factionChoice.AddItem(Loc.T("Veil Directorate / mobility"));factionChoice.AddItem(Loc.T("Resonance Collective / area control"));
        factionChoice.TooltipText=Factions.Description(Faction.Bastion)+"\n"+Factions.Description(Faction.Veil)+"\n"+Factions.Description(Faction.Resonance);
        factionChoice.ItemSelected+=_=>UpdateMenuStartHint();
        menuAdvancedPage.AddChild(factionChoice);
        level=new OptionButton{Position=new(MenuPad,MenuPageTop+52),Size=new(MenuContentWidth,30)};
        level.AddItem(Loc.T("Tactical unit AI / retreat enabled"));level.AddItem(Loc.T("Basic unit AI / attack and repair"));
        level.TooltipText=Loc.T("How your own units and the opponent behave between your orders. Available with or without a model.");
        menuAdvancedPage.AddChild(level);
        // The hidden selector keeps old simulation/audit bindings; it never discovers or
        // schedules a generic model during ordinary play.
        models=new OptionButton{Visible=false};menuAdvancedPage.AddChild(models);
        AddModelChoice(RulesOnlyModel);models.Select(0);
        models.ItemSelected+=_=>UpdateMenuAiControls();
        MenuLabel(menuAdvancedPage,"AI CONTROLLERS",new(MenuPad,MenuPageTop+90),new(MenuContentWidth,18),12,muted);
        ButtonAt(menuAdvancedPage,"Configure AI opponent",new(MenuPad,MenuPageTop+116),new(MenuContentWidth,32),ShowJev);
        connection=MenuLabel(menuAdvancedPage,LayaAvailable?"AI controllers: Jev or Laya (macOS).":"AI controller: Jev.",new(MenuPad,MenuPageTop+156),new(MenuContentWidth,28),11,muted);
        requestGapLabel=MenuLabel(menuAdvancedPage,"Local rules / No model requests",new(MenuPad,MenuPageTop+198),new(MenuContentWidth,18),10,muted);
        interval=new HSlider{Position=new(MenuPad,MenuPageTop+216),Size=new(MenuContentWidth,20),MinValue=.5f,MaxValue=5,Step=.5,Value=1,Visible=false};
        menuAdvancedPage.AddChild(interval);
        if(DistributionPolicy.MacAppStore)ButtonAt(menuAdvancedPage,"Privacy and AI",new(MenuPad,MenuPageTop+216),new(MenuContentWidth,24),()=>AiDataConsent.ShowPrivacy(this));
        MenuLabel(menuAdvancedPage,"TRAINING & DIAGNOSTICS",new(MenuPad,MenuPageTop+244),new(MenuContentWidth,14),10,muted);
        ButtonAt(menuAdvancedPage,"Artillery drill",new(MenuPad,MenuPageTop+262),new(MenuHalfButton,26),StartSiegeDrill)
            .TooltipText=Loc.T("Short siege and counter-battery exercise.");
        ButtonAt(menuAdvancedPage,"Naval drill",new(MenuPad+MenuHalfButton+MenuHalfGap,MenuPageTop+262),new(MenuHalfButton,26),StartNavalTraining)
            .TooltipText=Loc.T("Coastal shipyard, frigate and repair exercise.");
        ButtonAt(menuAdvancedPage,"Map editor",new(MenuPad,MenuPageTop+292),new(MenuHalfButton,26),ShowMapEditor);
        ButtonAt(menuAdvancedPage,"AI monitor [F8]",new(MenuPad+MenuHalfButton+MenuHalfGap,MenuPageTop+292),new(MenuHalfButton,26),ToggleAiMonitor)
            .TooltipText=Loc.T("Live local-AI report and request history.");
    }
    private void RefreshMenuLanguage()
    {
        RefreshBattleMenuLanguage();
        RefreshParticipantLanguage();
        RefreshModelChoiceLabels();
        foreach(var difficulty in Enum.GetValues<OpponentDifficulty>())
            difficultyChoice.SetItemText((int)difficulty,Difficulties.Get(difficulty).Name);
        factionChoice.SetItemText(0,Loc.T("Bastion Union / armor & repair"));
        factionChoice.SetItemText(1,Loc.T("Veil Directorate / mobility"));
        factionChoice.SetItemText(2,Loc.T("Resonance Collective / area control"));
        level.SetItemText(0,Loc.T("Tactical unit AI / retreat enabled"));
        level.SetItemText(1,Loc.T("Basic unit AI / attack and repair"));
        SyncMapEntry();SelectMenuTab(menuAdvancedTab);
    }
    private void SelectMenuTab(bool advanced)
    {
        menuAdvancedTab=advanced;
        if(menuQuickPage==null)return;
        menuQuickPage.Visible=!advanced;
        menuAdvancedPage.Visible=advanced;
        Loc.Bind(pageSwitchButton,advanced?QuickLabel:AdvancedLabel);
        pageSwitchButton.TooltipText=advanced
            ?"Back to the battlefield, opponent and start button."
            :"Faction, unit AI level, AI controllers and the training drills.";
        UpdateMenuStartHint();
    }
    // The line under the primary button says what will happen, so nobody has to guess what "start"
    // uses from the page they are not looking at.
    private void UpdateMenuStartHint()
    {
        if(menuStartHint==null)return;
        if(mapChoice==null||difficultyChoice==null||models==null||factionChoice==null)return;
        string mode=models.Selected<0?RulesOnlyModel:ModelChoiceName(models.Selected);
        string opponent=Difficulties.Get((OpponentDifficulty)difficultyChoice.Selected).Name;
        string side=Loc.T(Factions.FromChoice(factionChoice.Selected) switch{Faction.Bastion=>"Bastion",Faction.Veil=>"Veil",_=>"Resonance"});
        string setting=mode==RulesOnlyModel?Loc.T("local rules, no model"):Loc.F("model: {0}",mode);
        // Until the manual's review page has been opened once, the hint also says how to find it.
        string firstRun=SavedManualTipSeen?"":Loc.T("   ·   F1 opens the manual (Replays & review covers recording)");
        menuStartHint.Text=Loc.F("{0} / {1} / {2}\n{3}",Maps.DisplayName(mapChoice.Selected),side,opponent,setting);
        menuStartHint.TooltipText=menuStartHint.Text+"\n"+Loc.T("First steps: build a power plant, then a refinery, then a barracks.\nDrag with the left button to select, right-click to move or attack.")+firstRun;
    }
    // A label's own size cannot grow in this fixed layout, so the text is measured against the box
    // it was given; otherwise a longer description would silently draw across the panel border.
    // Wrapping labels are measured by re-flowing their words and counting the lines they need.
    private static bool MenuTextFits(Label label,float width)
    {
        var font=label.GetThemeFont("font");int size=label.GetThemeFontSize("font_size");
        float lineHeight=Math.Max(1,font.GetHeight(size));
        int totalLines=0;
        foreach(string paragraph in label.Text.Split('\n'))
        {
            if(label.AutowrapMode==TextServer.AutowrapMode.Off)
            {
                if(font.GetStringSize(paragraph,HorizontalAlignment.Left,-1,size).X>width+1)return false;
                totalLines++;
                continue;
            }
            totalLines++;float line=0;
            foreach(string word in paragraph.Split(' ',StringSplitOptions.RemoveEmptyEntries))
            {
                float wordWidth=font.GetStringSize(word,HorizontalAlignment.Left,-1,size).X;
                if(wordWidth>width+1)return false;
                if(line>0&&line+wordWidth+font.GetStringSize(" ",HorizontalAlignment.Left,-1,size).X>width){totalLines++;line=wordWidth;}
                else line+=wordWidth+(line>0?font.GetStringSize(" ",HorizontalAlignment.Left,-1,size).X:0);
            }
        }
        return totalLines*lineHeight<=label.Size.Y+2;
    }
    private static string Shorten(string text)=>text.Length<=48?text:text[..48]+"...";
    // Audits press home-screen buttons by their visible label; page nesting must not matter to them.
    private Button MenuButton(string prefix)=>Descendants(menu).OfType<Button>().First(b=>b.Text.StartsWith(prefix,StringComparison.Ordinal));
    private static IEnumerable<Control> Descendants(Node node)
    {
        foreach(var child in node.GetChildren())
        {
            if(child is Control control)yield return control;
            foreach(var nested in Descendants(child))yield return nested;
        }
    }
    private static string DescribeMenuControl(Control control)=>control switch
    {
        OptionButton option=>$"option '{option.GetItemText(option.Selected)}'",
        Button button=>$"button '{button.Text}'",
        _=>control.GetType().Name
    };
}
