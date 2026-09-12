using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// The home screen is deliberately two pages. The first page answers "how do I start playing" with
// the battlefield, the opponent and one large start button; everything that only matters to players
// who want a local model, a drill or a saved game is folded into the second page. The page area,
// start button and utility row are fixed, so the primary action never moves or disappears.
public partial class Main
{
    private Control menuQuickPage=null!,menuAdvancedPage=null!;
    private Button quickTabButton=null!,advancedTabButton=null!,quitMenuButton=null!;
    private Label menuStartHint=null!;
    private bool menuAdvancedTab;
    private const float MenuPageTop=182f;
    private void SetupMainMenu()
    {
        menu=Panel(ui,new(230,110),new(750,630),ink);
        LabelAt(menu,"LOCAL INTELLIGENCE / REAL-TIME STRATEGY",new(38,24),new(670,22),13,cyan);
        LabelAt(menu,"SIGNAL FRONT",new(38,48),new(670,56),42);
        LabelAt(menu,"Pick a battlefield, press START SKIRMISH. No model is needed to play.",new(40,106),new(670,20),13,muted);
        // Two pages, one visible at a time. Both keep the same rectangle so switching cannot move the
        // start button or the close row underneath them.
        quickTabButton=ButtonAt(menu,"QUICK START",new(40,132),new(226,32),()=>SelectMenuTab(false));
        advancedTabButton=ButtonAt(menu,"MODEL & ADVANCED",new(276,132),new(226,32),()=>SelectMenuTab(true));
        quickTabButton.ToggleMode=true;advancedTabButton.ToggleMode=true;
        quickTabButton.TooltipText="Battlefield, opponent and one button to begin.";
        advancedTabButton.TooltipText="Optional local model, request pacing, training drills and the AI monitor.";
        menuQuickPage=MenuPage();
        menuAdvancedPage=MenuPage();
        BuildQuickPage();
        BuildAdvancedPage();
        // Always visible, below both pages.
        start=ButtonAt(menu,"START SKIRMISH  →",new(40,490),new(669,50),StartMatch);start.Disabled=true;
        start.TooltipText="Begin a standard skirmish on the selected battlefield.";
        menuStartHint=LabelAt(menu,"",new(40,542),new(669,18),12,muted);
        menuStartHint.TooltipText="First steps: build a power plant, then a refinery, then a barracks.\nDrag with the left button to select, right-click to move or attack.";
        LabelAt(menu,"New here? Guided training teaches the first five minutes. F1 opens the field manual.",new(40,462),new(669,18),12,muted);
        ButtonAt(menu,"Settings [F10]",new(40,572),new(213,30),ToggleAudioSettings).TooltipText="Sound, music, mute and pause-on-focus-loss.";
        ButtonAt(menu,"Field manual [F1]",new(263,572),new(213,30),ToggleFieldManual).TooltipText="Controls, economy, capture, air, sea, missiles and unit AI.";
        quitMenuButton=ButtonAt(menu,"Quit game  (Cmd+Q)",new(486,572),new(223,30),RequestQuit);
        quitMenuButton.TooltipText="Close Signal Front. You will be asked to confirm; Cmd+Q or closing the window does the same.";
        RefreshSaveEntry();
        SelectMenuTab(false);
    }
    private Control MenuPage()
    {
        var page=new Control{Position=Vector2.Zero,Size=new(750,630),MouseFilter=Control.MouseFilterEnum.Ignore};
        menu.AddChild(page);
        return page;
    }
    // Everything a new player needs, in the order they need it: where, against what, then start.
    // The page area is 288 px tall, so only the decisions that change a normal skirmish live here.
    private void BuildQuickPage()
    {
        LabelAt(menuQuickPage,"BATTLEFIELD",new(40,MenuPageTop),new(320,20),14,muted);
        mapChoice=new OptionButton{Position=new(40,MenuPageTop+22),Size=new(228,34)};
        foreach(var map in Maps.All)mapChoice.AddItem($"{map.Name}  /  {map.Width} x {map.Height}");
        mapChoice.Select(Maps.DefaultIndex);menuQuickPage.AddChild(mapChoice);
        factionChoice=new OptionButton{Position=new(282,MenuPageTop+22),Size=new(228,34)};
        factionChoice.AddItem("Bastion Union / armor & repair");factionChoice.AddItem("Veil Directorate / mobility");
        menuQuickPage.AddChild(factionChoice);
        factionChoice.TooltipText=Factions.Description(Faction.Bastion)+"\n"+Factions.Description(Faction.Veil);
        var mapHint=LabelAt(menuQuickPage,Maps.All[mapChoice.Selected].Description,new(40,MenuPageTop+60),new(669,20),12,muted);
        mapChoice.ItemSelected+=i=>{mapHint.Text=Maps.All[(int)i].Description;UpdateMenuStartHint();};
        LabelAt(menuQuickPage,"OPPONENT",new(40,MenuPageTop+86),new(320,20),14,muted);
        difficultyChoice=new OptionButton{Position=new(40,MenuPageTop+108),Size=new(320,34)};
        foreach(var difficulty in Enum.GetValues<OpponentDifficulty>())difficultyChoice.AddItem(Difficulties.Get(difficulty).Name);
        menuQuickPage.AddChild(difficultyChoice);
        void DescribeDifficulty()=>difficultyChoice.TooltipText=Difficulties.Get((OpponentDifficulty)difficultyChoice.Selected).Description+" Same prices, income, health, vision and unit AI rules.";
        difficultyChoice.ItemSelected+=_=>{DescribeDifficulty();UpdateMenuStartHint();};DescribeDifficulty();
        level=new OptionButton{Position=new(389,MenuPageTop+108),Size=new(320,34)};
        level.AddItem("Tactical unit AI / retreat enabled");level.AddItem("Basic unit AI / attack and repair");
        level.TooltipText="How your own units and the opponent behave between your orders. Available with or without a model.";
        menuQuickPage.AddChild(level);
        LabelAt(menuQuickPage,"AI MODE",new(40,MenuPageTop+148),new(320,20),14,muted);
        models=new OptionButton{Position=new(40,MenuPageTop+168),Size=new(440,38)};
        menuQuickPage.AddChild(models);models.ItemSelected+=_=>UpdateMenuAiControls();
        connection=LabelAt(menuQuickPage,"Detecting local models...",new(40,MenuPageTop+206),new(669,20),12,muted);
        ButtonAt(menuQuickPage,"GUIDED TRAINING / start here",new(40,MenuPageTop+232),new(320,34),StartTutorial)
            .TooltipText="Twenty guided cases that teach economy, capture, air, sea and missiles. No model needed.";
        loadMenuButton=ButtonAt(menuQuickPage,"Load saved skirmish",new(389,MenuPageTop+232),new(320,34),QuickLoad);
    }
    // Optional and advanced: the local model, its request pacing, the training drills and the monitor.
    private void BuildAdvancedPage()
    {
        LabelAt(menuAdvancedPage,"AI MODE / OPTIONAL LOCAL MODEL",new(40,MenuPageTop),new(669,20),14,muted);
        ButtonAt(menuAdvancedPage,"Refresh local models",new(40,MenuPageTop+22),new(320,34),()=>_ = RefreshModels())
            .TooltipText="Ask a local Ollama server which models it has. Play is available either way.";
        ButtonAt(menuAdvancedPage,"Model API settings",new(389,MenuPageTop+22),new(320,34),ShowModelProvider)
            .TooltipText="OpenAI-compatible endpoint, key and model name for an optional remote model.";
        requestGapLabel=LabelAt(menuAdvancedPage,"Request gap (0.5 - 5s)",new(40,MenuPageTop+66),new(320,44),13,muted);
        interval=new HSlider{Position=new(389,MenuPageTop+76),Size=new(320,22),MinValue=.5f,MaxValue=5,Step=.5,Value=1};
        menuAdvancedPage.AddChild(interval);
        LabelAt(menuAdvancedPage,
            "Rules only needs no model and never waits. With a model selected, unit orders are requested every gap,\n"+
            "while your own right-click orders and local reactions continue between requests.",
            new(40,MenuPageTop+116),new(669,40),12,muted);
        LabelAt(menuAdvancedPage,"TRAINING DRILLS",new(40,MenuPageTop+166),new(669,20),14,muted);
        ButtonAt(menuAdvancedPage,"Artillery drill",new(40,MenuPageTop+188),new(214,30),StartSiegeDrill)
            .TooltipText="Short siege and counter-battery exercise.";
        ButtonAt(menuAdvancedPage,"Naval drill",new(263,MenuPageTop+188),new(214,30),StartNavalTraining)
            .TooltipText="Coastal shipyard, frigate and repair exercise.";
        ButtonAt(menuAdvancedPage,"AI monitor [F8]",new(486,MenuPageTop+188),new(223,30),ToggleAiMonitor)
            .TooltipText="Live local-AI report and request history.";
        LabelAt(menuAdvancedPage,
            "Drills and guided training run without a model. Saved skirmishes start paused;\n"+
            "F1 or the field manual button opens the full manual at any time.",
            new(40,MenuPageTop+226),new(669,40),12,muted);
    }
    private void SelectMenuTab(bool advanced)
    {
        menuAdvancedTab=advanced;
        if(menuQuickPage==null)return;
        menuQuickPage.Visible=!advanced;
        menuAdvancedPage.Visible=advanced;
        quickTabButton.ButtonPressed=!advanced;
        advancedTabButton.ButtonPressed=advanced;
        UpdateMenuStartHint();
    }
    // The line under the primary button says what will happen, so nobody has to guess what "start"
    // uses from the page they are not looking at.
    private void UpdateMenuStartHint()
    {
        if(menuStartHint==null)return;
        string mode=models.Selected<0?RulesOnlyModel:models.GetItemText(models.Selected);
        string opponent=Difficulties.Get((OpponentDifficulty)difficultyChoice.Selected).Name;
        string setting=mode==RulesOnlyModel?"local rules, no model requests":$"model: {mode}";
        menuStartHint.Text=$"{Maps.All[mapChoice.Selected].Name} / {opponent} / {setting}   ·   first: power plant, refinery, barracks";
    }
    // The home screen must stay scannable: the quick page is the default, the start button and the
    // utility row are always visible, and no two interactive controls may overlap on either page.
    private void AuditMainMenuLayout()
    {
        bool previous=menuAdvancedTab;
        try
        {
            var panel=new Rect2(menu.Position,menu.Size);
            foreach(bool advanced in new[]{false,true})
            {
                SelectMenuTab(advanced);
                var page=advanced?menuAdvancedPage:menuQuickPage;
                var boxes=new List<(string Name,Rect2 Rect)>();
                foreach(var control in page.GetChildren().OfType<Control>())
                {
                    if(!control.Visible)continue;
                    var rect=new Rect2(control.Position,control.Size);
                    if(control is Label label)
                    {
                        // A transparent label may report a wider rect than requested because Godot
                        // clamps a control to its minimum before the font-size override is live. What
                        // matters is that the text it draws fits the box it was given, so the drawn
                        // text is measured against the intended inner width instead.
                        if(rect.Position.X<0||rect.Position.Y<0||rect.Position.X+50>menu.Size.X)
                            throw new Exception($"Main menu label {label.Name} starts outside the panel at {rect}");
                        if(!MenuTextFits(label,Mathf.Min(rect.Size.X,menu.Size.X-80)))
                            throw new Exception($"Main menu text does not fit its box: '{Shorten(label.Text)}' at {rect}");
                        continue;
                    }
                    if(!new Rect2(Vector2.Zero,menu.Size).Encloses(rect))
                        throw new Exception($"Main menu control {control.Name} ({control.GetType().Name} at {rect}) escapes the panel on the {(advanced?"advanced":"quick")} page");
                    boxes.Add((DescribeMenuControl(control),rect));
                }
                for(int i=0;i<boxes.Count;i++)
                for(int j=i+1;j<boxes.Count;j++)
                    if(boxes[i].Rect.Intersects(boxes[j].Rect))
                        throw new Exception($"Main menu controls overlap on the {(advanced?"advanced":"quick")} page: {boxes[i].Name} and {boxes[j].Name}");
                if(!advanced&&boxes.Count>8)
                    throw new Exception($"Quick start page lists {boxes.Count} interactive controls; keep the first screen minimal");
                if(!start.Visible||!start.Text.StartsWith("START",StringComparison.Ordinal))
                    throw new Exception("Quick start lost its primary action");
                if(!quitMenuButton.Visible)
                    throw new Exception("Main menu has no visible way to quit the game");
                if(!page.Visible||(advanced?menuQuickPage:menuAdvancedPage).Visible)
                    throw new Exception($"Menu tab switch showed the wrong page (advanced={advanced})");
            }
            if(menuQuickPage.GetChildren().OfType<Control>().Any(c=>c.Visible&&c is Button b&&b.Text.Contains("API")))
                throw new Exception("Model API controls leaked onto the quick start page");
            GD.Print($"MAIN_MENU_OK quickPageControls={menuQuickPage.GetChildren().OfType<Control>().Count(c=>c.Visible&&c is Button or OptionButton or HSlider)} advancedPageControls={menuAdvancedPage.GetChildren().OfType<Control>().Count(c=>c.Visible&&c is Button or OptionButton or HSlider)} quit=visible");
        }
        finally{SelectMenuTab(previous);}
    }
    // A label's own size cannot grow in this fixed layout, so the text is measured against the box
    // it was given; otherwise a longer description would silently draw across the panel border.
    private static bool MenuTextFits(Label label,float width)
    {
        var font=label.GetThemeFont("font");int size=label.GetThemeFontSize("font_size");
        foreach(string line in label.Text.Split('\n'))
            if(font.GetStringSize(line,HorizontalAlignment.Left,-1,size).X>width+1)return false;
        return true;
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
