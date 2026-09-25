// EmbeddedMainMenu.cs — 验证主菜单控件位置与交互。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditMainMenuLayout。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SignalFront;
// 本分文件负责：验证主菜单控件位置与交互；与同名 partial 类型共享状态。
public partial class Main
{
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
                foreach(var button in Descendants(menu).OfType<Button>().Where(b=>b.IsVisibleInTree()&&!b.Disabled))
                    if(button.FocusMode!=Control.FocusModeEnum.All)
                        throw new Exception($"Menu action cannot receive keyboard focus: {button.Text}");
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
                // The start button, its summary and the utility rows live below the page area. A page
                // that grew too tall used to slide under them, where the start button simply covered it.
                var sharedRows=new (string Name,Rect2 Rect)[]
                {
                    ("START SKIRMISH",new(start.Position,start.Size)),
                    ("start summary",new(menuStartHint.Position,menuStartHint.Size)),
                    ("page switch",new(pageSwitchButton.Position,pageSwitchButton.Size)),
                    ("quit",new(quitMenuButton.Position,quitMenuButton.Size)),
                    ("settings",new(MenuButton("Settings").Position,MenuButton("Settings").Size)),
                    ("manual",new(MenuButton("Manual").Position,MenuButton("Manual").Size)),
                };
                foreach(var control in page.GetChildren().OfType<Control>())
                {
                    if(!control.Visible||control is Label)continue;
                    // A page Control sits at the panel origin, so its children are already in panel space.
                    var panelRect=new Rect2(control.Position,control.Size);
                    foreach(var row in sharedRows)
                        if(panelRect.Intersects(row.Rect))
                            throw new Exception($"Menu page control {DescribeMenuControl(control)} runs into the {row.Name} row at {panelRect}");
                }
                if(!page.Visible||(advanced?menuQuickPage:menuAdvancedPage).Visible)
                    throw new Exception($"Menu page switch showed the wrong page (advanced={advanced})");
            }
            var quickControls=Descendants(menuQuickPage).OfType<Control>().Count(c=>c.Visible&&c is Button or OptionButton or HSlider);
            var advancedControls=Descendants(menuAdvancedPage).OfType<Control>().Count(c=>c.Visible&&c is Button or OptionButton or HSlider);
            if(!fundsChoices.Any(choice=>Descendants(menuQuickPage).Contains(choice)))
                throw new Exception("Quick start page lost its starting credits selector");
            if(quickControls>7)
                throw new Exception($"Quick start page lists {quickControls} interactive controls; keep the first screen minimal");
            foreach(var advancedOnly in new Control[]{models,level,factionChoice,interval})
                if(Descendants(menuQuickPage).Contains(advancedOnly))
                    throw new Exception("An advanced-only control leaked onto the quick start page");
            if(!start.Visible||!start.Text.StartsWith("START",StringComparison.Ordinal))
                throw new Exception("Quick start lost its primary action");
            if(!quitMenuButton.Visible)
                throw new Exception("Main menu has no visible way to quit the game");
            // Every mode the home screen offers must actually be reachable. The naval drill entry moved to
            // the advanced page when the home screen gained pages and its audit then failed with "Sequence
            // contains no matching element", so the menu now proves its own entries are present once and
            // visible on the page that offers them.
            foreach(var (entry,onAdvanced) in new[]{("GUIDED TRAINING / start here",false),("Naval drill",true)})
            {
                var matches=Descendants(menu).OfType<Button>().Where(b=>b.Text==entry).ToArray();
                if(matches.Length!=1)
                    throw new Exception($"Home screen entry '{entry}' appears {matches.Length} times");
                SelectMenuTab(onAdvanced);
                if(!matches[0].Visible||!Descendants(onAdvanced?menuAdvancedPage:menuQuickPage).Contains(matches[0]))
                    throw new Exception($"Home screen entry '{entry}' is not visible on the {(onAdvanced?"advanced":"quick")} page");
            }
            SelectMenuTab(previous);
            // The panel is docked to the right so the menu art stays visible; it must not creep back
            // to the middle of the screen.
            if(menu.Position.X+menu.Size.X*.5f<=ScreenSize.X*.5f||menu.Position.X<0||menu.Position.Y<0)
                throw new Exception($"Home panel is not docked to the right: {menu.Position} in {ScreenSize}");
            // A narrow vertical column, not a wide box: two thirds of the earlier width, taller than wide.
            if(menu.Size.X>460||menu.Size.X>=menu.Size.Y)
                throw new Exception($"Home panel is not a narrow vertical column: {menu.Size}");
            GD.Print($"MAIN_MENU_OK quickPageControls={quickControls} advancedPageControls={advancedControls} panel={menu.Position} size={menu.Size} quit=visible");
        }
        finally{SelectMenuTab(previous);}
    }
}
