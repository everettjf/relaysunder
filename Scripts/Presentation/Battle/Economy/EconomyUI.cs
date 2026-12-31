// EconomyUI.cs — 构建建造目录、经济读数和生产输入界面。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupEconomyUI、ReadyStructure、Producer、RefreshBuildCatalog、UpdateEconomyUI。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// 本分文件负责：构建建造目录、经济读数和生产输入界面；与同名 partial 类型共享状态。
public partial class Main
{
    // Use the full column width for readable art and names, with less vertical chrome.
    // Classic cameo grid: three picture-first tiles per row, so about twelve items show without scrolling.
    private const int CatalogColumns=3;
    private const float CatalogCardWidth=84f;
    private const float CatalogColumnStep=88f;
    private const float CatalogRowStep=76f;
    private const float CatalogCardHeight=72f;
    // --paper-battle-hud is retired: every battle surface now shares the graphite theme.
    private Kind? placing;
    private Control buildList=null!,buildTab=null!,trainTab=null!,bottomHud=null!;
    private Label economyHint=null!,queueInfo=null!;
    private Button readyStructureButton=null!;
    private Button retreatPolicyButton=null!,unitAiLevelButton=null!;
    private readonly Dictionary<Kind,Button> trainButtons=new();
    private readonly Dictionary<Kind,Button> buildButtons=new();
    private void SetupEconomyUI()
    {
        sidebar=Panel(ui,new(988,0),new(292,800),new Color(UiPalette.Surface));sidebar.Theme=CreateInterfaceTheme();
        LabelAt(sidebar,"RELAYSUNDER",new(12,10),new(142,24),15,UiPalette.Foreground);
        // Resources occupy the sidebar header; the battlefield has no header bar.
        hud.Reparent(sidebar);
        hud.AddThemeColorOverride("font_color",new Color(UiPalette.Text));
        SetupBattleOptions();
        SetupBuildingCursorButtons();
        economyHint=LabelAt(sidebar,"",new(12,84),new(268,20),10,UiPalette.Technology);
        // A completed, paid structure needs one unmistakable next action in an ordinary match.
        // This occupies the hint row only while there is something ready to place.
        readyStructureButton=ButtonAt(sidebar,"",new(12,98),new(268,24),()=>
        {
            if(ReadyStructure() is { } kind)BuildFromCard(kind);
        });
        readyStructureButton.Visible=false;
        readyStructureButton.AddThemeFontSizeOverride("font_size",12);
        StylePrimaryAction(readyStructureButton);
        buildModeButton=ButtonAt(sidebar,"BUILD",new(12,108),new(131,26),()=>SelectCatalog(CatalogSection.Structures));
        trainModeButton=ButtonAt(sidebar,"RECRUIT",new(149,108),new(131,26),()=>SelectCatalog(CatalogSection.Vehicles));
        buildTab=new Control{Position=new(12,140),Size=new(268,600),MouseFilter=Control.MouseFilterEnum.Ignore};sidebar.AddChild(buildTab);
        var buildScroll=new ScrollContainer{Size=new(268,596),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};buildTab.AddChild(buildScroll);
        buildList=new Control{CustomMinimumSize=new(262,((Content.Buildings.Length+CatalogColumns-1)/CatalogColumns)*CatalogRowStep)};buildScroll.AddChild(buildList);
        int row=0;
        foreach(var kind in Content.Buildings)
        {
            var k=kind;
            var button=ButtonAt(buildList,"",new((row%CatalogColumns)*CatalogColumnStep,(row/CatalogColumns)*CatalogRowStep),new(CatalogCardWidth,CatalogCardHeight),()=>BuildFromCard(k));
            button.GuiInput+=e=>{if(e is InputEventMouseButton{ButtonIndex:MouseButton.Right,Pressed:true}){CancelBuildCard(k);button.AcceptEvent();}};
            row++;buildButtons[k]=button;StyleCatalogButton(button,k);
        }
        RefreshBuildCatalog();
        trainTab=new Control{Position=new(12,140),Size=new(268,600),Visible=false,MouseFilter=Control.MouseFilterEnum.Ignore};sidebar.AddChild(trainTab);
        var trainScroll=new ScrollContainer{Size=new(268,544),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};trainTab.AddChild(trainScroll);
        var troopsList=new Control{CustomMinimumSize=new(262,((Content.Troops.Length+CatalogColumns-1)/CatalogColumns)*CatalogRowStep)};trainScroll.AddChild(troopsList);
        row=0;
        foreach(var kind in Content.Troops)
        {
            var k=kind;var d=Content.Get(k);
            var button=ButtonAt(troopsList,"",new((row%CatalogColumns)*CatalogColumnStep,(row/CatalogColumns)*CatalogRowStep),new(CatalogCardWidth,CatalogCardHeight),()=>RecruitFromCard(k,Input.IsKeyPressed(Key.Shift)));
            button.GuiInput+=e=>{if(e is InputEventMouseButton{ButtonIndex:MouseButton.Right,Pressed:true}){CancelFromCard(k);button.AcceptEvent();}};
            row++;trainButtons[k]=button;StyleCatalogButton(button,k);button.TooltipText=Combat.Role(k)+(k==Kind.Harvester?"\nWith no refinery selected, recruitment favors a reachable field with fewer assigned or queued workers. Select a refinery to choose the production site. Right-click a nearby ore field to direct its new harvesters; right-click the refinery to restore automatic mining.":"");
        }
        queueInfo=LabelAt(trainTab,"",new(4,556),new(260,40),10,muted);
        locateProductionButton=ButtonAt(trainTab,"Locate production",new(4,600),new(260,24),LocateProduction);
        cancelQueueButton=ButtonAt(trainTab,"Cancel last",Vector2.Zero,new(128,24),CancelLastProduction);
        selectionCaption=LabelAt(sidebar,"SELECTION",new(12,754),new(268,16),9,muted);
        selectionHelp=LabelAt(sidebar,"Select a unit or structure\nto view available commands.",new(12,774),new(268,36),10,muted);
        selectionHelp.AutowrapMode=TextServer.AutowrapMode.Off;
        selectionHelp.MaxLinesVisible=2;
        selectionHelp.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        aiControlButton=ButtonAt(sidebar,"Auto [Q]",new(12,814),new(131,24),Autonomy);
        holdControlButton=ButtonAt(sidebar,"Hold [H]",new(149,814),new(131,24),Hold);
        unitAiLevelButton=ButtonAt(sidebar,"AI: Tactical",new(12,842),new(131,24),()=>{
            if(!running||sim.Finished||BattleSuspended)return;
            var units=SelectedTroops();
            if(units.Length==0)return;int next=units.All(u=>u.AiLevel==1)?0:1;
            foreach(var unit in units){battle.Commands.Execute(new AiLevelCommand(LocalOwner,unit.Id,next),out _);}
            lastEvent=Loc.T(next==1?"Selected units: Tactical AI.":"Selected units: Basic AI.");
        });
        unitAiLevelButton.TooltipText=Loc.T("Set Basic or Tactical AI. Idle Tactical rifle squads, rockets and tanks defend the core from visible ground raids. Manual orders remain active.");
        retreatPolicyButton=ButtonAt(sidebar,"Retreat: 25%",new(149,842),new(131,24),()=>{
            if(!running||sim.Finished||BattleSuspended)return;
            var units=SelectedTroops();
            if(units.Length==0)return;var policy=(RetreatPolicy)(((int)units[0].RetreatPolicy+1)%3);
            foreach(var unit in units){battle.Commands.Execute(new RetreatPolicyCommand(LocalOwner,unit.Id,policy),out _);}
            lastEvent=Loc.F("Retreat policy: {0}. Tactical AI only; manual orders stay in control.",Loc.T(policy.ToString()));
        });
        retreatPolicyButton.TooltipText=Loc.T("Balanced 25%, Cautious 45%, Aggressive 15%. Tactical AI only; manual orders take priority.");
        repairControlButton=ButtonAt(sidebar,"Repair",new(12,814),new(131,24),()=>{
            if(!running||sim.Finished||BattleSuspended)return;var b=SelectedBuilding();
            if(b!=null&&b.Ready){battle.Commands.Execute(new RepairSettingCommand(LocalOwner,b.Id,!b.RepairEnabled),out _);lastEvent=Loc.T(b.RepairEnabled?"Repairs enabled: $5/sec for 10 HP/sec.":"Repairs disabled.");}
        });
        salvageControlButton=ButtonAt(sidebar,"Salvage",new(149,814),new(131,24),ConfirmSalvage);
        salvageControlButton.TooltipText=Loc.T("Refund 50% of value, scaled by health, plus paid queued units. Core cannot be sold.");
        cancelControlButton=ButtonAt(sidebar,"Cancel construction",new(12,870),new(268,24),()=>{
            if(BattleSuspended)return;var b=SelectedBuilding();if(b==null)return;
            if(!b.Ready)battle.Commands.Execute(new BuildingCommand(LocalOwner,b.Id,BuildingOperation.CancelConstruction),out lastEvent);
            else if(battle.Commands.Execute(new BuildingCommand(LocalOwner,b.Id,BuildingOperation.CancelProduction),out _))lastEvent=Loc.T("Last order cancelled. Full refund.");
        });
        armyControlButton=ButtonAt(sidebar,"SELECT ARMY   [Tab]",new(12,898),new(268,24),SelectAll);
        network=LabelAt(sidebar,"",new(12,926),new(268,20),9,muted);
        var bottom=Panel(ui,new(20,680),new(944,107),new Color(UiPalette.Surface));bottom.Theme=CreateInterfaceTheme();bottomHud=bottom;
        details=LabelAt(bottom,"",new(14,10),new(916,46),12);
        feed=LabelAt(ui,"",new(14,61),new(256,35),10,UiPalette.Foreground);
        // This label floats directly over terrain, unlike the labels on the light sidebar.
        feed.AddThemeStyleboxOverride("normal",InterfaceSurface(UiPalette.Surface+"eb","00000000",3));
        SetupBattleSidebar();
    }
    // Build cards: with sidebar construction (revision 24 and the Build, then place setting) a click starts the
    // structure in its lane and a second click on the finished card picks it up for placement; otherwise the
    // card selects a site first and construction happens there, as before.
    // The kind being placed is a finished lane structure, not a site for new construction.
    private bool PlacingReadyStructure=>placing is {} kind&&SidebarConstruction&&
        sim.Teams[LocalOwner].LaneKind[Simulation.StructureLane(kind)]==(int)kind&&sim.Teams[LocalOwner].LaneRemaining[Simulation.StructureLane(kind)]<=0;
    // First cell of a wall line while the left button is held during wall placement.
    private Vector2? wallDragStart;
    // Placement preview and feed: a finished lane structure is already paid for, so only the site is checked.
    private string PlacementCheck(Kind kind,Vector2 site)=>PlacingReadyStructure?sim.PlacementRequirement(LocalOwner,kind,site):sim.CanBuild(LocalOwner,kind,site);
    private bool SidebarConstruction=>buildReadyThenPlace&&sim.ReadyStructuresEnabled&&!IsParticipantSpectator;
    // Read the paid lane, not the catalog selection: another tab may be open when construction finishes.
    // Game thread only; this does not prepare or place anything until the player presses the action.
    private Kind? ReadyStructure()
    {
        if(!running||sim.Finished||BattleSuspended||!SidebarConstruction||placing.HasValue)return null;
        var lanes=sim.Teams[LocalOwner];
        for(int lane=0;lane<lanes.LaneKind.Length;lane++)
            if(lanes.LaneKind[lane]>=0&&lanes.LaneRemaining[lane]<=0)return (Kind)lanes.LaneKind[lane];
        return null;
    }
    private void BuildFromCard(Kind kind)
    {
        if(!running||BattleSuspended||sim.Finished)return;
        SetBuildingCursorMode(BuildingCursorMode.None);
        if(!SidebarConstruction)
        {
            var requirement=sim.BuildRequirement(LocalOwner,kind);
            if(requirement!=""){placing=null;lastEvent=requirement;return;}
            placing=kind;attackMove=false;lastEvent=Loc.T("Choose a construction site. Esc cancels.");
            return;
        }
        var economy=sim.Teams[LocalOwner];int lane=Simulation.StructureLane(kind);
        if(economy.LaneKind[lane]==(int)kind&&economy.LaneRemaining[lane]<=0)
        {placing=kind;attackMove=false;lastEvent=Loc.T("Place the structure. Esc keeps it ready.");return;}
        if(economy.LaneKind[lane]==(int)kind){lastEvent=Loc.F("{0} is still being built. Right-click the card to cancel.",Content.DisplayName(kind));return;}
        placing=null;
        if(battle.Commands.Execute(new PrepareStructureCommand(LocalOwner,kind),out lastEvent))PlayCue("click");
        else if(lastEvent=="Insufficient credits.")Announce("insufficient_funds");
        else PlayUnitAcknowledgement("reject");
    }
    private void CancelBuildCard(Kind kind)
    {
        if(!running||BattleSuspended||sim.Finished||!SidebarConstruction)return;
        int lane=Simulation.StructureLane(kind);
        if(sim.Teams[LocalOwner].LaneKind[lane]!=(int)kind){lastEvent=Loc.T("Nothing of that type is being built.");return;}
        if(placing==kind)placing=null;
        if(battle.Commands.Execute(new CancelStructureCommand(LocalOwner,lane),out lastEvent))PlayCue("click");
    }
    // Shift + click queues five, as in the classic sidebar; each is a normal recorded recruit order and the
    // batch stops at the first refusal (credits, queue, cap), which is reported like a single click.
    private void RecruitFromCard(Kind kind,bool batch=false)
    {
        if(!running||BattleSuspended||sim.Finished)return;
        var d=Content.Get(kind);
        // A held job of this kind resumes on click, as in the classic sidebar, instead of queueing another.
        if(HeldProducer(kind) is {} held){if(battle.Commands.Execute(new ProductionHoldCommand(LocalOwner,held.Id,false),out lastEvent))PlayCue("click");return;}
        int wanted=batch?5:1,queued=0;
        for(int i=0;i<wanted;i++)
        {
            var b=Producer(kind,true);if(b==null){lastEvent=Loc.F("Build {0} first.",Content.DisplayName(d.Producer!.Value));break;}
            if(!battle.Commands.Execute(new RecruitCommand(LocalOwner,b.Id,kind),out lastEvent)){if(lastEvent=="Insufficient credits.")Announce("insufficient_funds");break;}
            lastRecruitProducer=b;lastRecruitWorld=sim;queued++;
        }
        if(wanted>1&&queued>0)lastEvent=Loc.F("Queued {0} × {1}.",queued,Factions.UnitName(kind,sim.Teams[LocalOwner].Faction));
    }
    private Unit? HeldProducer(Kind kind)=>sim.Units.Where(u=>u.Alive&&u.Team==LocalOwner&&u.Building&&u.ProductionHeld&&u.Queue.Count>0&&u.Queue[0].Kind==kind)
        .OrderByDescending(u=>selected.Contains(u.Id)).ThenBy(u=>u.Id).FirstOrDefault();
    // Right click on a recruit card: the first puts the running job of that kind on hold (revision 24), the next
    // takes back one unit of that kind with a full refund. The rule removes a producer's newest job, so the
    // producer whose newest job is this kind is chosen, preferring the selection.
    private void CancelFromCard(Kind kind)
    {
        if(!running||BattleSuspended||sim.Finished||IsParticipantSpectator)return;
        if(sim.Rules.ProductionHold&&sim.Units.Where(u=>u.Alive&&u.Team==LocalOwner&&u.Building&&!u.ProductionHeld&&u.Queue.Count>0&&u.Queue[0].Kind==kind)
            .OrderByDescending(u=>selected.Contains(u.Id)).ThenBy(u=>u.Id).FirstOrDefault() is {} busy)
        {
            if(battle.Commands.Execute(new ProductionHoldCommand(LocalOwner,busy.Id,true),out lastEvent))PlayCue("click");
            return;
        }
        var producers=sim.Units.Where(u=>u.Alive&&u.Team==LocalOwner&&u.Building&&u.Queue.Count>0&&u.Queue[^1].Kind==kind)
            .OrderByDescending(u=>selected.Contains(u.Id)).ThenBy(u=>u.Id).ToArray();
        if(producers.Length==0)
        {
            lastEvent=Loc.T(sim.Units.Any(u=>u.Alive&&u.Team==LocalOwner&&u.Queue.Any(q=>q.Kind==kind))?"Cancel the later orders in that queue first.":"Nothing of that type is queued.");
            PlayUnitAcknowledgement("reject");return;
        }
        if(battle.Commands.Execute(new BuildingCommand(LocalOwner,producers[0].Id,BuildingOperation.CancelProduction),out _))
        {lastEvent=Loc.F("Cancelled one {0}. Full refund.",Factions.UnitName(kind,sim.Teams[LocalOwner].Faction));PlayCue("click");}
    }
    // The catalog depends on the world's rules too (the radar station exists from revision 25).
    private Simulation? catalogWorld;
    private Unit? SelectedBuilding()=>sim.Units.FirstOrDefault(u=>u.Alive&&u.Team==LocalOwner&&u.Building&&selected.Contains(u.Id));
    private Simulation? lastRecruitWorld;
    private Unit? lastRecruitProducer;
    private Simulation? miningProducerWorld;
    private Unit? cachedMiningProducer;
    private float miningProducerAt=-1;
    private Unit? Producer(Kind k,bool refresh=false)
    {
        var chosen=SelectedBuilding();
        if(chosen!=null&&chosen.Kind==Content.Get(k).Producer&&chosen.Ready)return chosen;
        if(k==Kind.Harvester)
        {
            // Refresh immediately on a paid click, but avoid path searches every draw frame.
            if(refresh||miningProducerWorld!=sim||sim.Time<miningProducerAt||sim.Time>=miningProducerAt+.5f)
            {cachedMiningProducer=sim.PreferredMiningProducer(LocalOwner);miningProducerWorld=sim;miningProducerAt=sim.Time;}
            return cachedMiningProducer;
        }
        return sim.Units.Where(b=>b.Team==LocalOwner&&b.Kind==Content.Get(k).Producer&&b.Ready).OrderBy(b=>b.Queue.Count).FirstOrDefault();
    }
    // The catalog rebuilds every frame, but its text only depends on a few state strings.
    // Caching the last applied status skips rebuilding labels, accessibility names and tooltips
    // while nothing changed, which was the largest per-frame allocation in the whole frame.
    private readonly System.Collections.Generic.Dictionary<Kind,string> catalogTrainStatus=new();
    private readonly System.Collections.Generic.Dictionary<Kind,string> catalogBuildStatus=new();
    // A faction cannot own another faction's superweapons, so those rows are removed from the catalog rather
    // than listed and refused. A locked row is not something the player can work toward - it reads as an
    // unlock the game forgot to explain - and the answer, that it belongs to a faction you did not pick this
    // match, is not a build-order decision. The simulation still refuses them (BuildRequirement) and the unit
    // encyclopedia still describes them, so nothing about the rival factions is hidden from a player who goes
    // looking; it is only out of the build list. The dictionary keeps every kind, so the construction-progress
    // lookup and the audits that ask whether a kind is in the catalog keep their meaning.
    private void RefreshBuildCatalog()
    {
        int slot=0;
        foreach(var kind in Content.Buildings)
        {
            var button=buildButtons[kind];
            bool owned=FactionRoster.Get(sim.Teams[LocalOwner].Faction,kind).Available&&SectionFor(kind)==catalogSection&&
                (kind!=Kind.Radar||sim.Rules.RadarStation)&&(kind!=Kind.Wall||sim.Rules.Walls);
            button.Visible=owned;
            if(!owned)continue;
            button.Position=new((slot%CatalogColumns)*CatalogColumnStep,(slot/CatalogColumns)*CatalogRowStep);
            slot++;
        }
        // Compacted height, so the list does not keep empty rows where the removed buildings used to be.
        buildList.CustomMinimumSize=new(262,((slot+CatalogColumns-1)/CatalogColumns)*CatalogRowStep);
        buildList.Size=buildList.CustomMinimumSize;
        slot=0;
        foreach(var kind in Content.Troops)
        {
            if(!trainButtons.TryGetValue(kind,out var button))continue;
            button.Visible=FactionRoster.Get(sim.Teams[LocalOwner].Faction,kind).Available&&SectionFor(kind)==catalogSection&&
                (kind!=Kind.Engineer||sim.Rules.Engineers)&&(kind!=Kind.Corsair||sim.Rules.Gunboats);
            if(!button.Visible)continue;
            button.Position=new((slot%CatalogColumns)*CatalogColumnStep,(slot/CatalogColumns)*CatalogRowStep);slot++;
        }
        if(trainButtons.Count>0)
        {
            var content=(Control)trainButtons.Values.First().GetParent();
            content.CustomMinimumSize=new(262,((slot+CatalogColumns-1)/CatalogColumns)*CatalogRowStep);
            // Cards use manual positions; synchronize the scroll extent even while the tab is hidden.
            // Container sorting is deferred and may otherwise expose the previous zero-height category.
            content.Size=content.CustomMinimumSize;
        }
    }
    private readonly System.Collections.Generic.Dictionary<Kind,Unit> catalogConstruction=new();
    private bool catalogBuildSuspended;
    private Faction? catalogFaction;
    private void UpdateEconomyUI()
    {
        long economyMark=metrics.profileAllocations?GC.GetAllocatedBytesForCurrentThread():0;
        ApplyResponsiveLayout();
        UpdateSidebarSelection();
        bottomHud.Visible=false;hud.Visible=running;feed.Visible=running;
        if(fieldManualButton!=null)fieldManualButton.Visible=false;
        var e=sim.Teams[LocalOwner];
        battleHud.UpdateHeader(battle.Queries.Economy(LocalOwner),running,BattleSuspended,BattleMapName);
        UpdateResourceReadout();
        economyHint.Text=placing.HasValue?Loc.F("PLACE {0} / Esc to cancel",Content.DisplayName(placing.Value).ToUpperInvariant()):EconomyGuidance();
        var ready=ReadyStructure();
        readyStructureButton.Visible=ready.HasValue;
        economyHint.Visible=!ready.HasValue&&tutorial is not { Complete:false };
        if(ready is { } readyKind)
        {
            readyStructureButton.Text=Loc.F("PLACE {0}  →",Content.DisplayName(readyKind));
            readyStructureButton.AccessibilityName=readyStructureButton.Text;
            readyStructureButton.TooltipText=Loc.T("Click, then choose clear ground near your core. Esc keeps the structure ready.");
        }
        if(metrics.profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();metrics.allocEconomyHeader+=allocNow-economyMark;economyMark=allocNow;}
        // The unavailable/dim styling depends on suspension as well as on the status text, and the
        // build buttons' line text does not change when a pause starts, so a suspended toggle
        // forces one full refresh of both catalogs.
        if(catalogBuildSuspended!=BattleSuspended||catalogFaction!=e.Faction||catalogWorld!=sim){catalogBuildSuspended=BattleSuspended;catalogFaction=e.Faction;catalogWorld=sim;catalogTrainStatus.Clear();catalogBuildStatus.Clear();RefreshBuildCatalog();}
        RefreshProductionOverview();
        foreach(var pair in trainButtons)
        {
            var d=Content.Get(pair.Key);var factory=Producer(pair.Key);
            string requirement=sim.RecruitmentRequirement(LocalOwner,pair.Key,factory?.Id??-1);
            // The catalog line is a template plus its values, not a finished sentence: the short form drawn on
            // the button and the full form in the tooltip are both rendered from it in the current language.
            CatalogStatus status=
                BattleSuspended?new("Paused",Array.Empty<object>()):
                HeldProducer(pair.Key)!=null?new("On hold / click to resume",Array.Empty<object>()):
                requirement=="Insufficient credits."?new("Need ${0} more",new object[]{Math.Ceiling(d.Cost-e.Credits)}):
                factory==null?new("Needs completed {0}",new object[]{Loc.T(ShortProducer(d.Producer!.Value))}):
                requirement==$"Unit limit reached ({sim.ArmyCap})."?new("Unit cap includes queued units",Array.Empty<object>()):
                requirement!=""?new(requirement,Array.Empty<object>()):
                factory.DisabledUntil>sim.Time?new("BLACKOUT / orders will wait",Array.Empty<object>()):
                sim.BuildingEfficiency(factory)<1?new("LOW POWER / 35% speed",Array.Empty<object>()):
                new("{0}s / Queue {1}/5",new object[]{d.Seconds,factory.Queue.Count});
            string rendered=status.Text();
            if(!catalogTrainStatus.TryGetValue(pair.Key,out var priorTrainStatus)||priorTrainStatus!=rendered)
            {
                catalogTrainStatus[pair.Key]=rendered;
                SetCatalogContent(pair.Value,Factions.UnitName(pair.Key,sim.Teams[LocalOwner].Faction),d.Cost,status,requirement!=""||BattleSuspended);
                pair.Value.TooltipText=Loc.F("{0}\n{1}\n{2}s / Requires {3}",rendered,string.Join("\n",new[]{sim.UnitRoleDescription(sim.Teams[LocalOwner].Faction,pair.Key)}.Concat(sim.UnitAbilities(sim.Teams[LocalOwner].Faction,pair.Key).Select(Loc.T))),d.Seconds,Content.DisplayName(d.Producer!.Value))+"\n"+Loc.T("Shift-click: queue five / Right-click: hold, again to cancel one");
            }
            pair.Value.Disabled=!running||BattleSuspended||sim.Finished||requirement!="";
            var totalQueued=queuedByKind.GetValueOrDefault(pair.Key);
            queueBadges[pair.Value].Text=totalQueued>0?$"×{totalQueued}":"";
            queueBadges[pair.Value].TooltipText=Loc.F("Queued across producers: {0}",totalQueued);
            var progressProducer=activeByKind.GetValueOrDefault(pair.Key);
            var activeJob=progressProducer?.Queue[0];
            UpdateCatalogProgress(pair.Value,activeJob?.Kind==pair.Key?1-activeJob.Remaining/d.Seconds:null,
                BattleSuspended||progressProducer!=null&&(progressProducer.ProductionHeld||sim.BuildingEfficiency(progressProducer)<=0||activeJob?.Remaining<=0));
        }
        if(metrics.profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();metrics.allocEconomyTrain+=allocNow-economyMark;economyMark=allocNow;}
        // One pass replaces the per-button Where/OrderBy/FirstOrDefault query the build loop used
        // to run every frame; the least-constructed unit per kind is the same choice.
        catalogConstruction.Clear();
        foreach(var candidate in sim.Units)
            if(candidate.Team==LocalOwner&&candidate.Alive&&!candidate.Ready&&buildButtons.ContainsKey(candidate.Kind))
            {
                if(!catalogConstruction.TryGetValue(candidate.Kind,out var current)||candidate.Construction<current.Construction)
                    catalogConstruction[candidate.Kind]=candidate;
            }
        foreach(var pair in buildButtons)
        {
            pair.Value.ToggleMode=true;pair.Value.SetPressedNoSignal(placing==pair.Key);
            var d=Content.Get(pair.Key);string requirement=sim.BuildRequirement(LocalOwner,pair.Key);
            int lane=Simulation.StructureLane(pair.Key);
            bool inLane=SidebarConstruction&&e.LaneKind[lane]==(int)pair.Key,laneReady=inLane&&e.LaneRemaining[lane]<=0;
            if(inLane)requirement="";
            else if(SidebarConstruction&&requirement==""&&e.LaneKind[lane]>=0)requirement=e.LaneRemaining[lane]<=0?"Place the ready structure first.":"Another structure is already being built.";
            CatalogStatus line=
                laneReady?new("READY / click to place",Array.Empty<object>()):
                inLane?new("Building / {0}s",new object[]{Math.Ceiling(e.LaneRemaining[lane])}):
                requirement=="Place the ready structure first."?new("Lane busy / place ready",Array.Empty<object>()):
                requirement=="Another structure is already being built."?new("Lane busy",Array.Empty<object>()):
                requirement=="Insufficient credits."?new("Need ${0} more",new object[]{Math.Ceiling(d.Cost-e.Credits)}):
                requirement=="Requires completed barracks."?new("Needs completed barracks",Array.Empty<object>()):
                requirement!=""?new(requirement,Array.Empty<object>()):
                new("{0}s / {1}{2} power",new object[]{d.Seconds,d.Power>0?"+":"",d.Power});
            if(!catalogBuildStatus.TryGetValue(pair.Key,out var priorBuildStatus)||priorBuildStatus!=line.Text())
            {
                catalogBuildStatus[pair.Key]=line.Text();
                SetCatalogContent(pair.Value,Content.DisplayName(pair.Key),d.Cost,line,requirement!=""||BattleSuspended);
                string tooltip=requirement!=""?Loc.T(requirement):Loc.T(SidebarConstruction?"Click to build in the sidebar; click again when READY to place it. Right-click cancels with a full refund.":"Select, then click a valid construction site.");
                if(pair.Key==Kind.Aegis)tooltip+=Loc.T("\nIntercepts visible cruise missiles within 4.5 tiles. Full power required. 2.5s cooldown; salvos can overwhelm it.");
                if(pair.Key==Kind.DroneBay)tooltip+=Loc.T("\nProduces Wisp scouts, Hornet surface raiders and Kestrel air interceptors.\nRepairs one nearby aircraft: 8 HP/sec, $1 per HP. Low power slows service.");
                if(pair.Key==Kind.Shipyard)tooltip+=Loc.T("\nBuild on land directly beside water. Produces Tidebreaker frigates and Corsair gunboats; right-click water for rally.\nRepairs one nearby ship: 12 HP/sec, $1 per HP. Low power slows service.");
                if(pair.Key==Kind.PhotonArray)tooltip+=Loc.T("\nCharges a powerful surface beam. Requires full power; cannot target aircraft.\nUp to two nearby ready arrays amplify a shot, using their own cooldowns.");
                if(pair.Key is Kind.Turret or Kind.PhotonArray)tooltip+="\nPlacement and selection show estimated ground coverage: blue clear, amber terrain-blocked.\nUnexplored paths are omitted. Actual fire requires target vision and range.";
                if(pair.Key==Kind.Sentinel)tooltip+=Loc.T("\nDedicated anti-air defense. Protects against scouts, raiders and interceptors; cannot attack surface units.");
                pair.Value.TooltipText=(requirement!=""&&line.Text()==Loc.T(requirement)?"":line.Text()+"\n")+tooltip;
            }
            pair.Value.Disabled=!running||BattleSuspended||sim.Finished;
            catalogConstruction.TryGetValue(pair.Key,out var construction);
            if(inLane)UpdateCatalogProgress(pair.Value,1-e.LaneRemaining[lane]/d.Seconds,BattleSuspended);
            else UpdateCatalogProgress(pair.Value,construction==null?null:1-construction.Construction/d.Seconds,BattleSuspended);
        }
        if(metrics.profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();metrics.allocEconomyBuild+=allocNow-economyMark;economyMark=allocNow;}
        var u=sim.Units.FirstOrDefault(u=>u.Alive&&selected.Contains(u.Id));
        var policyUnits=sim.Units.Where(v=>v.Team==LocalOwner&&v.Alive&&!v.Building&&selected.Contains(v.Id)).ToArray();
        unitAiLevelButton.Disabled=!running||BattleSuspended||sim.Finished||policyUnits.Length==0;
        unitAiLevelButton.Text=Loc.T(policyUnits.Length==0?"AI level":policyUnits.Select(v=>v.AiLevel).Distinct().Count()>1?"AI: Mixed":policyUnits[0].AiLevel==1?"AI: Tactical":"AI: Basic");
        retreatPolicyButton.Disabled=!running||BattleSuspended||sim.Finished||policyUnits.Length==0;
        retreatPolicyButton.Text=policyUnits.Length==0?Loc.T("Retreat policy"):policyUnits.Select(v=>v.RetreatPolicy).Distinct().Count()>1?Loc.T("Retreat: mixed"):Loc.F("Retreat: {0:F0}%",policyUnits[0].RetreatThreshold*100);
        if(u==null)details.Text=Loc.T("COMMAND GUIDE   Click to select, double-click for that type. Drag for troops. Alt/Option-click cycles buildings.\nRight-click: orders or right-drag: scroll   |   A + right-click: attack move   |   Q: restore AI");
        else if(policyUnits.Length>1)details.Text=string.Join("\n",policyUnits.GroupBy(v=>v.Kind)
            .OrderBy(g=>g.Key).Select(g=>$"{g.Count()} × {g.First().Name}"));
        else if(u.Building)details.Text=Loc.F("{0} #{1}   /   HP {2:F0}/{3:F0}   /   {4}\n{5}",u.Name,u.Id,u.Hp,u.MaxHp,BuildingStatus(u),BuildingOrderHint(u));
        else details.Text=Loc.F("{0} / HP {1:F0}/{2:F0}\nTask: {3}",u.Name,u.Hp,u.MaxHp,TaskLabel(battle.Queries.UnitTask(LocalOwner,u.Id)??u.Action));
        if(u?.Kind==Kind.PhotonArray)details.Text=Loc.F("Photon array #{0} / HP {1:F0}/{2:F0} / Range 5 / Ground targets\n",u.Id,u.Hp,u.MaxHp)+(u.Construction>0?Loc.T("Under construction"):u.DisabledUntil>sim.Time?Loc.T("BLACKOUT / charge interrupted"):sim.Supply(u.Team)<sim.Demand(u.Team)?Loc.T("FULL POWER REQUIRED / charge interrupted"):u.Cooldown>0?Loc.F("Cooling: {0:F1}s",u.Cooldown):u.PhotonCharge>0?Loc.F("Charging: {0:F0}%",u.PhotonCharge*100):Loc.T("Ready to acquire target"))+Loc.T(" / Countered by aircraft and siege");
        if(u?.Kind==Kind.Aegis)details.Text=Loc.F("Aegis point defense #{0} / HP {1:F0}/{2:F0} / Range 4.5 / Cruise missiles\n",u.Id,u.Hp,u.MaxHp)+            (u.Construction>0?Loc.T("Under construction"):u.DisabledUntil>sim.Time?Loc.T("BLACKOUT / interception offline"):sim.Supply(u.Team)<sim.Demand(u.Team)?Loc.T("FULL POWER REQUIRED"):u.Cooldown>0?Loc.F("Recharging: {0:F1}s",u.Cooldown):Loc.T("Ready to intercept"))+Loc.T(" / One missile per shot; vulnerable to salvos");
        if(u?.Kind==Kind.Shipyard&&u.Ready)details.Text=Loc.F("{0} #{1} / HP {2:F0}/{3:F0} / {4} / Service: {5:F0}%\nRepairs one ship within 1.5 tiles: 12 HP/sec, $1 per HP. Right-click water sets rally.",u.Name,u.Id,u.Hp,u.MaxHp,BuildingStatus(u),sim.BuildingEfficiency(u)*100);
        if(u?.Kind==Kind.DroneBay&&u.Ready)details.Text=Loc.F("{0} #{1} / HP {2:F0}/{3:F0} / {4} / Service: {5:F0}%\nRepairs one drone within 1.5 tiles: 8 HP/sec, $1 per HP. Right-click sets rally.",u.Name,u.Id,u.Hp,u.MaxHp,BuildingStatus(u),sim.BuildingEfficiency(u)*100);
        if(policyUnits.Length>1)
            selectionHelp.Text=Loc.F("{0} units / HP {1:F0}/{2:F0}",policyUnits.Length,policyUnits.Sum(v=>v.Hp),policyUnits.Sum(v=>v.MaxHp))+"\n"+string.Join(" / ",policyUnits.GroupBy(v=>battle.Queries.UnitTask(LocalOwner,v.Id)??v.Action).Select(g=>TaskLabel(g.Key)+" "+g.Count()));
        else if(policyUnits.Length==1)
        {
            var unit=policyUnits[0];
            selectionHelp.Text=Loc.F("HP {0:F0}/{1:F0} / {2}",unit.Hp,unit.MaxHp,TaskLabel(battle.Queries.UnitTask(LocalOwner,unit.Id)??unit.Action))+
                (unit.Orders.Count>0?Loc.F(" / +{0} queued",unit.Orders.Count):"");
        }
        else if(u?.Building==true)
        {
            selectionHelp.Text=Loc.F("HP {0:F0}/{1:F0} / {2}",u.Hp,u.MaxHp,BuildingStatus(u));
            if(u.Queue.Count>0)selectionHelp.Text+="\n"+Loc.F("Queue {0}: {1}",u.Queue.Count,Factions.UnitName(u.Queue[0].Kind,u.Faction));
        }
        else selectionHelp.Text=Loc.T("Select a unit or structure\nto view available commands.");
        selectionHelp.TooltipText=selectionHelp.Text+"\n"+Loc.T(SelectionShortcuts);
        UpdateOfficeControls();
        var producer=SelectedBuilding();
        cancelQueueButton.TooltipText=Loc.T("Cancel the last paid unit at the displayed producer. Full refund.");
        queueInfo.Text=ProductionSummary(QueueProducer);
        cancelQueueButton.Disabled=QueueProducer?.Queue.Count is not >0||!running||sim.Finished||BattleSuspended||IsParticipantSpectator;
        bool confirming=pendingSalvage>=0&&salvageWorld==sim&&SelectedBuilding()?.Id==pendingSalvage&&Time.GetTicksMsec()<salvageUntil;
        if(!confirming)pendingSalvage=-1;
        Loc.Bind(salvageControlButton,confirming?"Confirm salvage":"Salvage");
        locateProductionButton.Disabled=QueueProducer==null||!running||sim.Finished||IsParticipantSpectator;
        network.Text=Loc.T(model==RulesOnlyModel?"LOCAL RULES  /  OFFLINE READY":consecutiveModelFailures>0?"LOCAL RULES  /  MODEL OFFLINE":ModelTacticsDelayed(Time.GetTicksMsec())?"HYBRID AI  /  TACTICS DELAYED":(model.StartsWith(OllamaBrain.CompatiblePrefix)?"HYBRID AI  /  API":"HYBRID AI  /  OLLAMA"));
        network.TooltipText=Loc.F("{0} / {1} / Orders {2}",model,status,sim.Applied);
        if(placing!=null)feed.Text=PlacementCheck(placing.Value,Simulation.Cell(SurfaceUnproject(mouse))) is var reason&&reason!=""?Loc.T(reason):Loc.T("Left-click to build. Esc cancels.");
        else if(moveTarget)feed.Text=Loc.T("MOVE / Click a destination. Esc cancels.");
        else if(patrolTarget)feed.Text=Loc.T("PATROL / Click a patrol point. Esc cancels.");
        else if(attackMove)feed.Text=Loc.T("ATTACK MOVE / Click a destination. Esc cancels.");
        else feed.Text=lastEvent+"   |   "+sim.Notice;
        selectionCaption.TooltipText=details.Text;feed.TooltipText=feed.Text;
        if(metrics.profileAllocations)metrics.allocEconomyDetails+=GC.GetAllocatedBytesForCurrentThread()-economyMark;
    }
    private bool EconomyInput(InputEvent e)
    {
        if(e is InputEventKey k&&k.Pressed&&k.Keycode==Key.Escape&&placing!=null){placing=null;wallDragStart=null;lastEvent=Loc.T("Construction cancelled.");return true;}
        if(e is not InputEventMouseButton b||b.Position.X>=BattleRight||b.Position.Y>=BattleBottom)return false;
        if(placing!=null)
        {
            if(b.Pressed&&b.ButtonIndex==MouseButton.Right){placing=null;wallDragStart=null;lastEvent=Loc.T("Construction cancelled.");swallowRightRelease=true;rightButtonHeld=false;return true;}
            // A ready wall is laid by dragging: press marks the first segment, release the far end of the line.
            if(placing==Kind.Wall&&PlacingReadyStructure&&b.ButtonIndex==MouseButton.Left)
            {
                var cell=SurfaceUnproject(b.Position);
                if(b.Pressed){wallDragStart=(Vector2)Simulation.Cell(cell);return true;}
                if(wallDragStart is not {} start)return true;
                wallDragStart=null;
                if(battle.Commands.Execute(new PlaceWallLineCommand(LocalOwner,start,cell),out lastEvent))placing=null;
                else ShowCommandRejection(lastEvent,b.Position);
                return true;
            }
            if(b.Pressed&&b.ButtonIndex==MouseButton.Left)
            {
                BattleCommand command=PlacingReadyStructure?new PlaceStructureCommand(LocalOwner,placing.Value,SurfaceUnproject(b.Position)):new BuildCommand(LocalOwner,placing.Value,SurfaceUnproject(b.Position));
                if(battle.Commands.Execute(command,out lastEvent))placing=null;
                else ShowCommandRejection(lastEvent,b.Position);
                return true;
            }
            return true;
        }
        // Shift-selection and control groups may contain both a producer and troops.
        // Their combat orders take priority over changing the producer's rally point.
        bool troopsSelected=sim.Units.Any(u=>u.Alive&&u.Team==LocalOwner&&!u.Building&&selected.Contains(u.Id));
        if(!leftClickOrders&&!b.Pressed&&b.ButtonIndex==MouseButton.Right&&!troopsSelected&&SelectedBuilding() is { } factory&&IsProductionBuilding(factory)&&factory.Ready)
        {var p=SurfaceUnproject(b.Position);battle.Commands.Execute(new RallyCommand(LocalOwner,factory.Id,p),out lastEvent);return true;}
        return false;
    }
    private void DrawEconomy()
    {
        DrawDefenseCoverage();
        foreach(var ore in sim.Ores.Where(o=>ViewerExplored(o.Position)))
        {
            if(!EnvironmentOnScreen(Project(ore.Position),180+ore.FieldRadius*32))continue;
            int known=ViewerOreAmount(ore);
            if(ore.FieldRadius>0)DrawOreField(ore,known);else DrawOreDeposit(Project(ore.Position),known==0,ore.Grade);
        }
        if(placing!=null&&running&&mouse.X<BattleRight&&mouse.Y>=0&&mouse.Y<BattleBottom)
        {
            var goal=(Vector2)Simulation.Cell(SurfaceUnproject(mouse));var ok=PlacementCheck(placing.Value,goal)=="";
            if(placing==Kind.Wall&&PlacingReadyStructure)
            {DrawWallLineGhost(wallDragStart??goal,goal);return;}
            var artCentre=sim.Rules.ShapedFootprints?goal+Content.ShapedFootprintCentre(placing.Value):goal;
            DrawBuildingSprite(placing.Value,SurfacePoint(artCentre),new Color(ok?Colors.White:red,.5f),sim.Teams[LocalOwner].Faction);
            Diamond(SurfacePoint(goal),27,16,new Color(ok?cyan:red,.6f));
            // The footprint becomes blocked (one cell under archived rules); the cells just beyond it along each
            // axis show the local passage.
            var footprint=sim.StructureCells(placing.Value,goal).ToList();
            foreach(var cell in footprint)Diamond(SurfacePoint(cell),27,16,new Color(red,.24f));
            foreach(var direction in new[]{Vector2I.Left,Vector2I.Right,Vector2I.Up,Vector2I.Down})
            {
                var cell=Simulation.Cell(goal)+direction*((int)sim.StructureReach(placing.Value,direction)+1);
                Diamond(SurfacePoint(cell),27,16,new Color(sim.Walkable(cell)?cyan:red,.24f));
            }
            // Show actual exclusion distances around neighboring structures, not sprite bounds. Shaped footprints
            // keep a lane between footprint edges: the lane cells around each neighbour are shaded instead.
            if(sim.Rules.ShapedFootprints&&placing!=Kind.Wall)
            {
                var site=footprint.ToHashSet();
                foreach(var neighbor in sim.Units.Where(u=>u.Alive&&u.Building&&u.Kind!=Kind.Wall&&CanView(u)&&u.Position.DistanceTo(goal)<10))
                {
                    int lane=sim.StructureLane(placing.Value,neighbor.Kind);
                    var own=sim.StructureCells(neighbor.Kind,neighbor.Position).ToHashSet();
                    var ring=new HashSet<Vector2I>();
                    foreach(var cell in own)for(int dy=-lane;dy<=lane;dy++)for(int dx=-lane;dx<=lane;dx++){var c=cell+new Vector2I(dx,dy);if(!own.Contains(c))ring.Add(c);}
                    bool blocked=ring.Overlaps(site)||own.Overlaps(site);
                    foreach(var cell in ring)Diamond(SurfacePoint(cell),27,16,new Color(blocked&&site.Contains(cell)?red:cyan,blocked&&site.Contains(cell)?.42f:.1f));
                }
            }
            else
            foreach(var neighbor in sim.Units.Where(u=>u.Alive&&u.Building&&CanView(u)&&u.Position.DistanceTo(goal)<8))
            {
                float clearance=sim.BuildingSeparation(placing.Value,neighbor.Kind);
                bool overlaps=neighbor.Position.DistanceTo(goal)<clearance;
                var boundary=Enumerable.Range(0,49).Select(i=>Project(neighbor.Position+Vector2.FromAngle(i*Mathf.Tau/48)*clearance)).ToArray();
                DrawPolyline(boundary,new Color(overlaps?red:cyan,overlaps?.65f:.18f),overlaps?1.5f:1,true);
            }
            foreach(var area in sim.BuildAreas(LocalOwner))
            {
                var ring=Enumerable.Range(0,65).Select(i=>Project(area.Center+Vector2.FromAngle(i*Mathf.Tau/64)*area.Radius)).ToArray();
                DrawPolyline(ring,new Color(cyan,.35f),1,true);
            }
        }
        var b=SelectedBuilding();if(b!=null&&(b.Queue.Count>0||b.Kind==Kind.Refinery&&b.MiningRally>=0)){var p=SurfacePoint(b.Rally);DrawArc(p,9,0,Mathf.Tau,24,cyan,1);DrawLine(SurfacePoint(b.Position),p,new Color(cyan,.3f),1);}
    }
    private void DrawStructure(Unit u,Vector2 p,Color color)
    {
        // Modern faction paint stays independent of player ownership. Legacy art keeps its old tint.
        var spriteTint=u.Faction==Faction.Legacy&&u.Team!=LocalOwner?new Color(1,.75f,.68f):Colors.White;
        if(u.Construction>0)color=color.Darkened(.3f);
        var dark=color.Darkened(.6f);if(FactionBuildingTexture(u.Kind,u.Faction)==null&&u.Kind is not Kind.Wall and not Kind.PhotonArray and not Kind.PowerPlant and not Kind.Refinery and not Kind.Factory and not Kind.Barracks and not Kind.DroneBay and not Kind.Shipyard and not Kind.Turret)Diamond(p,28,16,dark);
        // Rendered structure bodies are preferred over the procedural drawing for these four kinds;
        // the charge arc and marker lines below stay, because they carry state rather than silhouette.
        bool renderedBody=FactionBuildingTexture(u.Kind,u.Faction)!=null;
        if(u.Kind==Kind.PhotonArray)
        {if(renderedBody)DrawBuildingBody(u,p,spriteTint);else DrawTextureRect(photonTexture,new Rect2(p+new Vector2(-43,-105),new Vector2(86,116)),false,spriteTint);if(u.PhotonCharge>0)DrawArc(p+BuildingWeaponOffset(u.Kind,u.Faction,new Vector2(0,-66)),15+u.PhotonCharge*6,0,Mathf.Tau*u.PhotonCharge,32,new Color("b4ffff"),2,true);}
        else if(u.Kind==Kind.PowerPlant)
        {DrawBuildingBody(u,p,spriteTint);DrawLine(p+new Vector2(-13,12),p+new Vector2(13,12),color,2);}
        else if(u.Kind==Kind.Refinery)
        {DrawBuildingBody(u,p,spriteTint);DrawLine(p+new Vector2(-13,19),p+new Vector2(13,19),color,2);}
        else if(u.Kind==Kind.Factory)
        {DrawBuildingBody(u,p,spriteTint);DrawLine(p+new Vector2(-13,22),p+new Vector2(13,22),color,2);}
        else if(u.Kind==Kind.Barracks)
        {DrawBuildingBody(u,p,spriteTint);DrawLine(p+new Vector2(-13,14),p+new Vector2(13,14),color,2);}
        else if(u.Kind==Kind.SignalSpire)DrawSignalSpire(u,p,color);
        else if(u.Kind==Kind.StormConduit)DrawStormConduit(u,p,color,spriteTint);
        else if(u.Kind==Kind.MissileSilo)DrawMissileSilo(u,p,color,spriteTint);
        else if(u.Kind==Kind.ChronoChamber){if(renderedBody)DrawBuildingBody(u,p,spriteTint);else DrawChronoChamber(u,p,color,spriteTint);}
        else if(u.Kind==Kind.FieldEmitter){if(renderedBody)DrawBuildingBody(u,p,spriteTint);else DrawFieldEmitter(u,p,color,spriteTint);}
        else if(u.Kind==Kind.Shipyard){if(renderedBody)DrawBuildingBody(u,p,spriteTint);else DrawShipyard(u,p,color);}
        else if(u.Kind==Kind.Aegis){if(renderedBody)DrawBuildingBody(u,p,spriteTint);else DrawAegis(u,p,color);}
        else if(u.Kind==Kind.Radar)
        {
            if(renderedBody)DrawBuildingBody(u,p,spriteTint);
            // A sweeping beacon tells a working station from one that is down for lack of power.
            if(u.Ready&&sim.RadarOnline(u.Team))
            {
                float sweep=sim.Time*2.4f;
                DrawArc(p+(ShapedAnchor(u.Kind,u.Faction,"beacon")??new Vector2(0,-62)),9,sweep,sweep+1.2f,10,new Color(.55f,1,.7f,.8f),2,true);
            }
            DrawLine(p+new Vector2(-13,16),p+new Vector2(13,16),color,2);
        }
        else if(u.Kind==Kind.Sentinel)
        {if(renderedBody)DrawBuildingBody(u,p,spriteTint);else DrawSentinelArray(u,p,color);}
        else if(u.Kind==Kind.DroneBay)
        {DrawBuildingBody(u,p,spriteTint);DrawLine(p+new Vector2(-13,19),p+new Vector2(13,19),color,2);}
        else if(u.Kind==Kind.Turret)
        {DrawDefenseTurret(u,p,color,spriteTint);}
        // Walls are procedural blocks that join their neighbours, and never carry a name label.
        else if(u.Kind==Kind.Wall){DrawWall(u,color);return;}
        else
        {DrawRect(new Rect2(p+new Vector2(-23,-24),new(46,27)),dark);Diamond(p+new Vector2(0,-24),30,12,color);DrawRect(new Rect2(p+new Vector2(-12,-16),new(24,19)),new Color("13252c"));for(int i=0;i<3;i++)DrawLine(p+new Vector2(-11,-12+i*5),p+new Vector2(11,-12+i*5),color.Darkened(.25f),1);}
        if(!ShowBuildingLabel(u))return;
        var labelBounds=BuildingLabelBounds(u.Kind);
        var labelOwner=labelBounds.HasArea()?p+labelBounds.Position+labelBounds.Size*new Vector2(.5f,.4f):p;
        var buildingName=u.Kind switch{Kind.SignalSpire=>"SIGNAL SPIRE",Kind.ChronoChamber=>"CHRONO CHAMBER",Kind.FieldEmitter=>"FIELD EMITTER",Kind.MissileSilo=>"MISSILE SILO",Kind.StormConduit=>"STORM CONDUIT",Kind.Shipyard=>"SHIPYARD",Kind.Aegis=>"POINT DEFENSE",Kind.PhotonArray=>"PHOTON ARRAY",Kind.PowerPlant=>"POWER",Kind.Refinery=>"REFINERY",Kind.Barracks=>"BARRACKS",Kind.Factory=>"FACTORY",Kind.DroneBay=>"DRONE BAY",Kind.Sentinel=>"ANTI-AIR",_=>"TURRET"};
        // The label is on the battlefield, so it follows the language like every other readout.
        buildingName=Loc.T(buildingName);
        if(u.Construction>0)buildingName+=Loc.F(" / BUILDING {0:F0}%",Mathf.Clamp(1-u.Construction/Content.Get(u.Kind).Seconds,0,1)*100);
        WorldLabel(p+new Vector2(0,32),buildingName,12,u.Construction>0?new Color("edc780"):color,labelOwner);
    }
    private void DrawEllipse(Vector2 p,Vector2 radius,Color color)=>DrawColoredPolygon(Enumerable.Range(0,24).Select(i=>p+Vector2.FromAngle(i*Mathf.Tau/24)*radius).ToArray(),color);
}
