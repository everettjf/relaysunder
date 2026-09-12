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
    private Label menuStartHint=null!;
    private bool menuAdvancedTab;
    private const float MenuWidth=660f,MenuHeight=540f,MenuPageTop=118f,MenuContentWidth=596f;
    private const string AdvancedLabel="Advanced settings  >",QuickLabel="<  Quick start";
    private void SetupMainMenu()
    {
        menu=Panel(ui,Vector2.Zero,new(MenuWidth,MenuHeight),ink);
        LabelAt(menu,"LOCAL INTELLIGENCE / REAL-TIME STRATEGY",new(32,24),new(MenuContentWidth,20),13,cyan);
        LabelAt(menu,"SIGNAL FRONT",new(32,44),new(MenuContentWidth,44),36);
        LabelAt(menu,"Pick a battlefield, then press START SKIRMISH. No model is needed to play.",new(32,92),new(MenuContentWidth,18),12,muted);
        pageSwitchButton=ButtonAt(menu,AdvancedLabel,new(MenuWidth-32-190,22),new(190,26),()=>SelectMenuTab(!menuAdvancedTab));
        pageSwitchButton.TooltipText="Faction, unit AI level, the optional local model and the training drills.";
        menuQuickPage=MenuPage();
        menuAdvancedPage=MenuPage();
        BuildQuickPage();
        BuildAdvancedPage();
        // Shared by both pages, so switching pages can never move the primary action or the way out.
        start=ButtonAt(menu,"START SKIRMISH  →",new(32,400),new(MenuContentWidth,48),StartMatch);start.Disabled=true;
        start.TooltipText="Begin a standard skirmish on the selected battlefield.";
        menuStartHint=LabelAt(menu,"",new(32,452),new(MenuContentWidth,16),12,muted);
        menuStartHint.TooltipText="First steps: build a power plant, then a refinery, then a barracks.\nDrag with the left button to select, right-click to move or attack.";
        ButtonAt(menu,"Settings [F10]",new(32,476),new(190,28),ToggleAudioSettings).TooltipText="Sound, music, mute and pause-on-focus-loss.";
        ButtonAt(menu,"Field manual [F1]",new(230,476),new(190,28),ToggleFieldManual).TooltipText="Controls, economy, capture, air, sea, missiles and unit AI.";
        quitMenuButton=ButtonAt(menu,"Quit game  (Cmd+Q)",new(428,476),new(200,28),RequestQuit);
        quitMenuButton.TooltipText="Close Signal Front. You will be asked to confirm; Cmd+Q or closing the window does the same.";
        RefreshSaveEntry();
        SelectMenuTab(false);
    }
    private void PlaceMenu()
    {
        var size=ScreenSize;
        menu.Position=new(Mathf.Max(20,size.X-MenuWidth-36),Mathf.Max(20,(size.Y-MenuHeight)*.5f));
    }
    private Control MenuPage()
    {
        var page=new Control{Position=Vector2.Zero,Size=new(MenuWidth,MenuHeight),MouseFilter=Control.MouseFilterEnum.Ignore};
        menu.AddChild(page);
        return page;
    }
    // Four decisions and one start button: where, against what, and how to be taught.
    private void BuildQuickPage()
    {
        LabelAt(menuQuickPage,"BATTLEFIELD",new(32,MenuPageTop),new(MenuContentWidth,18),13,muted);
        mapChoice=new OptionButton{Position=new(32,MenuPageTop+20),Size=new(380,34)};
        foreach(var map in Maps.All)mapChoice.AddItem($"{map.Name}  /  {map.Width} x {map.Height}");
        mapChoice.Select(Maps.DefaultIndex);menuQuickPage.AddChild(mapChoice);
        mapChoice.TooltipText="Ten battlefields from 48 x 36 to 96 x 72 tiles.";
        ButtonAt(menuQuickPage,"Preview map",new(428,MenuPageTop+20),new(200,34),ShowMapBriefing)
            .TooltipText="Open the battlefield briefing: starting cores, ore, ridges and sea lanes.";
        var mapHint=LabelAt(menuQuickPage,Maps.All[mapChoice.Selected].Description,new(32,MenuPageTop+62),new(MenuContentWidth,30),12,muted);
        mapChoice.ItemSelected+=i=>{mapHint.Text=Maps.All[(int)i].Description;UpdateMenuStartHint();};
        LabelAt(menuQuickPage,"OPPONENT",new(32,MenuPageTop+102),new(MenuContentWidth,18),13,muted);
        difficultyChoice=new OptionButton{Position=new(32,MenuPageTop+122),Size=new(MenuContentWidth,34)};
        foreach(var difficulty in Enum.GetValues<OpponentDifficulty>())difficultyChoice.AddItem(Difficulties.Get(difficulty).Name);
        menuQuickPage.AddChild(difficultyChoice);
        void DescribeDifficulty()=>difficultyChoice.TooltipText=Difficulties.Get((OpponentDifficulty)difficultyChoice.Selected).Description+" Same prices, income, health, vision and unit AI rules.";
        difficultyChoice.ItemSelected+=_=>{DescribeDifficulty();UpdateMenuStartHint();};DescribeDifficulty();
        ButtonAt(menuQuickPage,"GUIDED TRAINING / start here",new(32,MenuPageTop+176),new(290,34),StartTutorial)
            .TooltipText="Twenty guided cases that teach economy, capture, air, sea and missiles. No model needed.";
        loadMenuButton=ButtonAt(menuQuickPage,"Load saved skirmish",new(338,MenuPageTop+176),new(290,34),QuickLoad);
        LabelAt(menuQuickPage,"New here? Guided training teaches the first five minutes. F1 opens the field manual.",new(32,MenuPageTop+220),new(MenuContentWidth,18),11,muted);
    }
    // Set once and then forgotten: faction, unit AI, the local model, the drills and the monitor.
    private void BuildAdvancedPage()
    {
        LabelAt(menuAdvancedPage,"PLAYER & UNIT AI",new(32,MenuPageTop),new(MenuContentWidth,18),13,muted);
        factionChoice=new OptionButton{Position=new(32,MenuPageTop+20),Size=new(290,34)};
        factionChoice.AddItem("Bastion Union / armor & repair");factionChoice.AddItem("Veil Directorate / mobility");
        factionChoice.TooltipText=Factions.Description(Faction.Bastion)+"\n"+Factions.Description(Faction.Veil);
        factionChoice.ItemSelected+=_=>UpdateMenuStartHint();
        menuAdvancedPage.AddChild(factionChoice);
        level=new OptionButton{Position=new(338,MenuPageTop+20),Size=new(290,34)};
        level.AddItem("Tactical unit AI / retreat enabled");level.AddItem("Basic unit AI / attack and repair");
        level.TooltipText="How your own units and the opponent behave between your orders. Available with or without a model.";
        menuAdvancedPage.AddChild(level);
        LabelAt(menuAdvancedPage,"OPTIONAL LOCAL MODEL",new(32,MenuPageTop+62),new(MenuContentWidth,18),13,muted);
        models=new OptionButton{Position=new(32,MenuPageTop+82),Size=new(380,34)};
        menuAdvancedPage.AddChild(models);models.ItemSelected+=_=>UpdateMenuAiControls();
        ButtonAt(menuAdvancedPage,"Refresh local models",new(428,MenuPageTop+82),new(200,34),()=>_ = RefreshModels())
            .TooltipText="Ask a local Ollama server which models it has. Play is available either way.";
        connection=LabelAt(menuAdvancedPage,"Detecting local models...",new(32,MenuPageTop+120),new(MenuContentWidth,16),11,muted);
        ButtonAt(menuAdvancedPage,"Model API settings",new(32,MenuPageTop+144),new(290,34),ShowModelProvider)
            .TooltipText="OpenAI-compatible endpoint, key and model name for an optional remote model.";
        requestGapLabel=LabelAt(menuAdvancedPage,"Request gap (0.5 - 5s)",new(338,MenuPageTop+144),new(290,20),12,muted);
        interval=new HSlider{Position=new(338,MenuPageTop+166),Size=new(290,20),MinValue=.5f,MaxValue=5,Step=.5,Value=1};
        menuAdvancedPage.AddChild(interval);
        LabelAt(menuAdvancedPage,
            "Rules only needs no model and never waits. With a model selected, orders are requested every gap.",
            new(32,MenuPageTop+190),new(MenuContentWidth,16),11,muted);
        LabelAt(menuAdvancedPage,"TRAINING & DIAGNOSTICS",new(32,MenuPageTop+214),new(MenuContentWidth,18),13,muted);
        ButtonAt(menuAdvancedPage,"Artillery drill",new(32,MenuPageTop+236),new(190,28),StartSiegeDrill)
            .TooltipText="Short siege and counter-battery exercise.";
        ButtonAt(menuAdvancedPage,"Naval drill",new(230,MenuPageTop+236),new(190,28),StartNavalTraining)
            .TooltipText="Coastal shipyard, frigate and repair exercise.";
        ButtonAt(menuAdvancedPage,"AI monitor [F8]",new(428,MenuPageTop+236),new(200,28),ToggleAiMonitor)
            .TooltipText="Live local-AI report and request history.";
    }
    private void SelectMenuTab(bool advanced)
    {
        menuAdvancedTab=advanced;
        if(menuQuickPage==null)return;
        menuQuickPage.Visible=!advanced;
        menuAdvancedPage.Visible=advanced;
        pageSwitchButton.Text=advanced?QuickLabel:AdvancedLabel;
        pageSwitchButton.TooltipText=advanced
            ?"Back to the battlefield, opponent and start button."
            :"Faction, unit AI level, the optional local model and the training drills.";
        UpdateMenuStartHint();
    }
    // The line under the primary button says what will happen, so nobody has to guess what "start"
    // uses from the page they are not looking at.
    private void UpdateMenuStartHint()
    {
        if(menuStartHint==null)return;
        if(mapChoice==null||difficultyChoice==null||models==null||factionChoice==null)return;
        string mode=models.Selected<0?RulesOnlyModel:models.GetItemText(models.Selected);
        string opponent=Difficulties.Get((OpponentDifficulty)difficultyChoice.Selected).Name;
        string side=factionChoice.Selected==0?"Bastion":"Veil";
        string setting=mode==RulesOnlyModel?"local rules, no model":"model: "+mode;
        menuStartHint.Text=$"{Maps.All[mapChoice.Selected].Name} / {side} / {opponent} / {setting}   ·   first: power plant, refinery, barracks";
    }
    // The home screen must stay scannable: the quick page is the default, the start button and the
    // utility row are always visible, the panel stays on the right, and no two interactive controls
    // may overlap on either page.
    private void AuditMainMenuLayout()
    {
        bool previous=menuAdvancedTab;
        try
        {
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
                        if(!MenuTextFits(label,Mathf.Min(rect.Size.X,MenuContentWidth)))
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
                if(!page.Visible||(advanced?menuQuickPage:menuAdvancedPage).Visible)
                    throw new Exception($"Menu page switch showed the wrong page (advanced={advanced})");
            }
            var quickControls=Descendants(menuQuickPage).OfType<Control>().Count(c=>c.Visible&&c is Button or OptionButton or HSlider);
            var advancedControls=Descendants(menuAdvancedPage).OfType<Control>().Count(c=>c.Visible&&c is Button or OptionButton or HSlider);
            if(quickControls>6)
                throw new Exception($"Quick start page lists {quickControls} interactive controls; keep the first screen minimal");
            foreach(var advancedOnly in new Control[]{models,level,factionChoice,interval})
                if(Descendants(menuQuickPage).Contains(advancedOnly))
                    throw new Exception("An advanced-only control leaked onto the quick start page");
            if(!start.Visible||!start.Text.StartsWith("START",StringComparison.Ordinal))
                throw new Exception("Quick start lost its primary action");
            if(!quitMenuButton.Visible)
                throw new Exception("Main menu has no visible way to quit the game");
            // The panel is docked to the right so the menu art stays visible; it must not creep back
            // to the middle of the screen.
            if(menu.Position.X+menu.Size.X*.5f<=ScreenSize.X*.5f||menu.Position.X<0||menu.Position.Y<0)
                throw new Exception($"Home panel is not docked to the right: {menu.Position} in {ScreenSize}");
            GD.Print($"MAIN_MENU_OK quickPageControls={quickControls} advancedPageControls={advancedControls} panel={menu.Position} quit=visible");
        }
        finally{SelectMenuTab(previous);}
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
