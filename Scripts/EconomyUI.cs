using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private Kind? placing;
    private Control buildList=null!,buildTab=null!,trainTab=null!,bottomHud=null!;
    private Label economyHint=null!,queueInfo=null!;
    private Button retreatPolicyButton=null!,unitAiLevelButton=null!;
    private readonly Dictionary<Kind,Button> trainButtons=new();
    private readonly Dictionary<Kind,Button> buildButtons=new();
    private void SetupEconomyUI()
    {
        sidebar=Panel(ui,new(988,0),new(292,800),new Color("171c25"));
        LabelAt(sidebar,"SIGNAL FRONT",new(18,20),new(195,26),16,new Color("edf2fa"));
        LabelAt(sidebar,"COMMAND / LOCAL",new(18,51),new(240,18),10,muted);
        SetupBattleOptions();
        economyHint=LabelAt(sidebar,"",new(18,80),new(256,30),11,cyan);
        buildModeButton=ButtonAt(sidebar,"BUILD",new(18,122),new(124,32),()=>{buildTab.Visible=true;trainTab.Visible=false;});
        trainModeButton=ButtonAt(sidebar,"RECRUIT",new(150,122),new(124,32),()=>{buildTab.Visible=false;trainTab.Visible=true;placing=null;});
        buildTab=new Control{Position=new(18,166),Size=new(256,390),MouseFilter=Control.MouseFilterEnum.Ignore};sidebar.AddChild(buildTab);
        var buildScroll=new ScrollContainer{Size=new(256,386),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};buildTab.AddChild(buildScroll);
        buildList=new Control{CustomMinimumSize=new(238,((Content.Buildings.Length+1)/2)*96)};buildScroll.AddChild(buildList);
        int row=0;
        foreach(var kind in Content.Buildings)
        {
            var k=kind;
            var button=ButtonAt(buildList,"",new((row%2)*120,(row/2)*96),new(114,90),()=>{
                if(!running||BattleSuspended||sim.Finished)return;
                var requirement=sim.BuildRequirement(0,k);
                if(requirement!=""){placing=null;lastEvent=requirement;return;}
                placing=k;attackMove=false;lastEvent="Choose a construction site. Esc cancels.";
            });
            row++;buildButtons[k]=button;StyleCatalogButton(button,k);
        }
        trainTab=new Control{Position=new(18,166),Size=new(256,390),Visible=false,MouseFilter=Control.MouseFilterEnum.Ignore};sidebar.AddChild(trainTab);
        var trainScroll=new ScrollContainer{Size=new(256,326),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};trainTab.AddChild(trainScroll);
        var troopsList=new Control{CustomMinimumSize=new(238,((Content.Troops.Length+1)/2)*96)};trainScroll.AddChild(troopsList);
        row=0;
        foreach(var kind in Content.Troops)
        {
            var k=kind;var d=Content.Get(k);
            var button=ButtonAt(troopsList,"",new((row%2)*120,(row/2)*96),new(114,90),()=>{
                if(!running||BattleSuspended||sim.Finished)return;
                var b=Producer(k,true);if(b==null){lastEvent=Loc.F("Build {0} first.",Content.DisplayName(d.Producer!.Value));return;}
                sim.Enqueue(0,k,b.Id,out lastEvent);selected.Clear();selected.Add(b.Id);
            });
            row++;trainButtons[k]=button;StyleCatalogButton(button,k);button.TooltipText=Combat.Role(k)+(k==Kind.Harvester?"\nWith no refinery selected, recruitment favors a reachable field with fewer assigned or queued workers. Select a refinery to choose the production site. Right-click a nearby ore field to direct its new harvesters; right-click the refinery to restore automatic mining.":"");
        }
        queueInfo=LabelAt(trainTab,"",new(4,334),new(246,52),11,muted);
        selectionCaption=LabelAt(sidebar,"SELECTION",new(18,578),new(256,22),11,muted);
        selectionHelp=LabelAt(sidebar,"Select a unit or structure\nto view available commands.",new(18,614),new(256,64),12,muted);
        aiControlButton=ButtonAt(sidebar,"Auto [Q]",new(18,610),new(124,30),Autonomy);
        holdControlButton=ButtonAt(sidebar,"Hold [H]",new(150,610),new(124,30),Hold);
        unitAiLevelButton=ButtonAt(sidebar,"AI: Tactical",new(18,649),new(124,30),()=>{
            if(!running||sim.Finished||BattleSuspended)return;
            var units=sim.Units.Where(u=>selected.Contains(u.Id)&&u.Team==0&&u.Alive&&!u.Building).ToArray();
            if(units.Length==0)return;int next=units.All(u=>u.AiLevel==1)?0:1;
            foreach(var unit in units){unit.AiLevel=next;unit.Revision++;}
            lastEvent=next==1?"Selected units: Tactical AI.":"Selected units: Basic AI.";
        });
        unitAiLevelButton.TooltipText=Loc.T("Set Basic or Tactical AI. Idle Tactical rifle squads, rockets and tanks defend the core from visible ground raids. Manual orders remain active.");
        retreatPolicyButton=ButtonAt(sidebar,"Retreat: 25%",new(150,649),new(124,30),()=>{
            if(!running||sim.Finished||BattleSuspended)return;
            var units=sim.Units.Where(u=>selected.Contains(u.Id)&&u.Team==0&&u.Alive&&!u.Building).ToArray();
            if(units.Length==0)return;var policy=(RetreatPolicy)(((int)units[0].RetreatPolicy+1)%3);
            foreach(var unit in units){unit.RetreatPolicy=policy;unit.Revision++;}
            lastEvent=$"Retreat policy: {policy}. Tactical AI only; manual orders stay in control.";
        });
        retreatPolicyButton.TooltipText=Loc.T("Balanced 25%, Cautious 45%, Aggressive 15%. Tactical AI only; manual orders take priority.");
        repairControlButton=ButtonAt(sidebar,"Repair",new(18,610),new(124,30),()=>{
            if(!running||sim.Finished||BattleSuspended)return;var b=SelectedBuilding();
            if(b!=null&&b.Ready){b.RepairEnabled=!b.RepairEnabled;lastEvent=b.RepairEnabled?"Repairs enabled: $5/sec for 10 HP/sec.":"Repairs disabled.";}
        });
        salvageControlButton=ButtonAt(sidebar,"Salvage",new(150,610),new(124,30),()=>{if(BattleSuspended)return;var b=SelectedBuilding();if(b!=null)sim.SellBuilding(b,out lastEvent);});
        salvageControlButton.TooltipText=Loc.T("Refund 50% of value, scaled by health, plus paid queued units. Core cannot be sold.");
        cancelControlButton=ButtonAt(sidebar,"Cancel construction",new(18,649),new(256,30),()=>{
            if(BattleSuspended)return;var b=SelectedBuilding();if(b==null)return;
            if(!b.Ready)sim.CancelBuilding(b,out lastEvent);
            else if(sim.CancelProduction(b))lastEvent="Last order cancelled. Full refund.";
        });
        armyControlButton=ButtonAt(sidebar,"SELECT ARMY   [Tab]",new(18,710),new(256,30),SelectAll);
        network=LabelAt(sidebar,"",new(18,752),new(256,32),10,muted);
        var bottom=Panel(ui,new(20,680),new(944,107),new Color("171c25"));bottomHud=bottom;
        details=LabelAt(bottom,"",new(14,10),new(916,46),12);
        feed=LabelAt(bottom,"",new(14,61),new(916,35),11,cyan);
    }
    private Unit? SelectedBuilding()=>sim.Units.FirstOrDefault(u=>u.Alive&&u.Team==0&&u.Building&&selected.Contains(u.Id));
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
            {cachedMiningProducer=sim.PreferredMiningProducer(0);miningProducerWorld=sim;miningProducerAt=sim.Time;}
            return cachedMiningProducer;
        }
        return sim.Units.Where(b=>b.Team==0&&b.Kind==Content.Get(k).Producer&&b.Ready).OrderBy(b=>b.Queue.Count).FirstOrDefault();
    }
    // The catalog rebuilds every frame, but its text only depends on a few state strings.
    // Caching the last applied status skips rebuilding labels, accessibility names and tooltips
    // while nothing changed, which was the largest per-frame allocation in the whole frame.
    private readonly System.Collections.Generic.Dictionary<Kind,string> catalogTrainStatus=new();
    private readonly System.Collections.Generic.Dictionary<Kind,string> catalogBuildStatus=new();
    private readonly System.Collections.Generic.Dictionary<Kind,Unit> catalogConstruction=new();
    private bool catalogBuildSuspended;
    private void UpdateEconomyUI()
    {
        long economyMark=profileAllocations?GC.GetAllocatedBytesForCurrentThread():0;
        ApplyResponsiveLayout();
        UpdateSidebarSelection();
        bottomHud.Visible=running;hud.Visible=running;
        if(fieldManualButton!=null)fieldManualButton.Visible=running;
        var e=sim.Teams[0];
        hud.Text=running?$"CREDITS  ${(int)e.Credits}     POWER  {sim.Demand(0)}/{sim.Supply(0)}     UNITS  {sim.MobileCount(0)}/{Simulation.UnitCap}\n{(BattleSuspended?"PAUSED":$"{(int)sim.Time/60:00}:{(int)sim.Time%60:00}")}  /  {Maps.All[sim.MapIndex].Name}  /  {Difficulties.Get(sim.Difficulty).Name}  /  CORE {(int)Math.Max(0,sim.Base(0).Hp)}":"SIGNAL FRONT   /   BASE OPERATIONS";
        economyHint.Text=placing.HasValue?$"PLACE {Content.DisplayName(placing.Value).ToUpperInvariant()}\nClick terrain / Esc to cancel":EconomyGuidance();
        if(profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();allocEconomyHeader+=allocNow-economyMark;economyMark=allocNow;}
        // The unavailable/dim styling depends on suspension as well as on the status text, and the
        // build buttons' line text does not change when a pause starts, so a suspended toggle
        // forces one full refresh of both catalogs.
        if(catalogBuildSuspended!=BattleSuspended){catalogBuildSuspended=BattleSuspended;catalogTrainStatus.Clear();catalogBuildStatus.Clear();}
        foreach(var pair in trainButtons)
        {
            var d=Content.Get(pair.Key);var factory=Producer(pair.Key);
            string requirement=sim.RecruitmentRequirement(0,pair.Key,factory?.Id??-1);
            string status=BattleSuspended?"Paused":requirement=="Insufficient credits."?$"Need ${Math.Ceiling(d.Cost-e.Credits)} more":
                factory==null?$"Needs completed {Content.DisplayName(d.Producer!.Value)}":
                requirement==$"Unit limit reached ({Simulation.UnitCap})."?"Unit cap includes queued units":
                requirement!=""?requirement:factory.DisabledUntil>sim.Time?"BLACKOUT / orders will wait":
                sim.BuildingEfficiency(factory)<1?"LOW POWER / 35% speed":$"{d.Seconds}s / Queue {factory.Queue.Count}/5";
            if(!catalogTrainStatus.TryGetValue(pair.Key,out var priorTrainStatus)||priorTrainStatus!=status)
            {
                catalogTrainStatus[pair.Key]=status;
                SetCatalogContent(pair.Value,Factions.UnitName(pair.Key,sim.Teams[0].Faction),d.Cost,status,requirement!=""||BattleSuspended);
                pair.Value.TooltipText=$"{status}\n{Combat.Role(pair.Key)}\n{d.Seconds}s / Requires {Content.DisplayName(d.Producer!.Value)}";
            }
            pair.Value.Disabled=!running||BattleSuspended||sim.Finished||requirement!="";
            var activeJob=factory!=null&&factory.Queue.Count>0?factory.Queue[0]:null;
            UpdateCatalogProgress(pair.Value,activeJob?.Kind==pair.Key?1-activeJob.Remaining/d.Seconds:null,
                BattleSuspended||factory!=null&&(sim.BuildingEfficiency(factory)<=0||activeJob?.Remaining<=0));
        }
        if(profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();allocEconomyTrain+=allocNow-economyMark;economyMark=allocNow;}
        // One pass replaces the per-button Where/OrderBy/FirstOrDefault query the build loop used
        // to run every frame; the least-constructed unit per kind is the same choice.
        catalogConstruction.Clear();
        foreach(var candidate in sim.Units)
            if(candidate.Team==0&&candidate.Alive&&!candidate.Ready&&buildButtons.ContainsKey(candidate.Kind))
            {
                if(!catalogConstruction.TryGetValue(candidate.Kind,out var current)||candidate.Construction<current.Construction)
                    catalogConstruction[candidate.Kind]=candidate;
            }
        foreach(var pair in buildButtons)
        {
            pair.Value.ToggleMode=true;pair.Value.SetPressedNoSignal(placing==pair.Key);
            var d=Content.Get(pair.Key);string requirement=sim.BuildRequirement(0,pair.Key);
            string line=requirement=="Insufficient credits."?$"Need ${Math.Ceiling(d.Cost-e.Credits)} more":
                requirement=="Requires completed barracks."?"Needs completed barracks":
                requirement!=""?requirement:$"{d.Seconds}s / {(d.Power>0?"+":"")}{d.Power} power";
            if(!catalogBuildStatus.TryGetValue(pair.Key,out var priorBuildStatus)||priorBuildStatus!=line)
            {
                catalogBuildStatus[pair.Key]=line;
                SetCatalogContent(pair.Value,Content.DisplayName(pair.Key),d.Cost,line,requirement!=""||BattleSuspended);
                string tooltip=requirement!=""?requirement:"Select, then click a valid construction site.";
                if(pair.Key==Kind.Aegis)tooltip+="\nIntercepts visible cruise missiles within 4.5 tiles. Full power required. 2.5s cooldown; salvos can overwhelm it.";
                if(pair.Key==Kind.DroneBay)tooltip+="\nProduces Wisp scouts, Hornet surface raiders and Kestrel air interceptors.\nRepairs one nearby aircraft: 8 HP/sec, $1 per HP. Low power slows service.";
                if(pair.Key==Kind.Shipyard)tooltip+="\nBuild on land directly beside water. Produces Tidebreaker frigates; right-click water for rally.\nRepairs one nearby ship: 12 HP/sec, $1 per HP. Low power slows service.";
                if(pair.Key==Kind.PhotonArray)tooltip+="\nCharges a powerful surface beam. Requires full power; cannot target aircraft.\nUp to two nearby ready arrays amplify a shot, using their own cooldowns.";
                if(pair.Key is Kind.Turret or Kind.PhotonArray)tooltip+="\nPlacement and selection show estimated ground coverage: blue clear, amber terrain-blocked.\nUnexplored paths are omitted. Actual fire requires target vision and range.";
                if(pair.Key==Kind.Sentinel)tooltip+="\nDedicated anti-air defense. Protects against scouts, raiders and interceptors; cannot attack surface units.";
                pair.Value.TooltipText=tooltip;
            }
            pair.Value.Disabled=!running||BattleSuspended||sim.Finished;
            catalogConstruction.TryGetValue(pair.Key,out var construction);
            UpdateCatalogProgress(pair.Value,construction==null?null:1-construction.Construction/d.Seconds,BattleSuspended);
        }
        if(profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();allocEconomyBuild+=allocNow-economyMark;economyMark=allocNow;}
        var u=sim.Units.FirstOrDefault(u=>u.Alive&&selected.Contains(u.Id));
        var policyUnits=sim.Units.Where(v=>v.Team==0&&v.Alive&&!v.Building&&selected.Contains(v.Id)).ToArray();
        unitAiLevelButton.Disabled=!running||BattleSuspended||sim.Finished||policyUnits.Length==0;
        unitAiLevelButton.Text=policyUnits.Length==0?"AI level":policyUnits.Select(v=>v.AiLevel).Distinct().Count()>1?"AI: Mixed":policyUnits[0].AiLevel==1?"AI: Tactical":"AI: Basic";
        retreatPolicyButton.Disabled=!running||BattleSuspended||sim.Finished||policyUnits.Length==0;
        retreatPolicyButton.Text=policyUnits.Length==0?"Retreat policy":policyUnits.Select(v=>v.RetreatPolicy).Distinct().Count()>1?"Retreat: mixed":$"Retreat: {policyUnits[0].RetreatThreshold*100:F0}%";
        if(u==null)details.Text="COMMAND GUIDE   Click to select, double-click for that type. Drag for troops. Alt/Option-click cycles buildings.\nRight-click: orders or right-drag: scroll   |   A + right-click: attack move   |   Q: restore AI";
        else if(u.Building)details.Text=$"{u.Name} #{u.Id}   /   HP {u.Hp:F0}/{u.MaxHp:F0}   /   {BuildingStatus(u)}\n{BuildingOrderHint(u)}";
        else details.Text=$"{u.Name} #{u.Id}   /   {selected.Count} selected   /   HP {u.Hp:F0}/{u.MaxHp:F0}   /   {(u.AiLevel==0?"BASIC":"TACTICAL")} AI   /   {(model==RulesOnlyModel&&u.Source=="Pending"?"Local":u.Source)}: {u.Action}   /   Orders {u.Decisions}\n{(model==RulesOnlyModel&&u.Source=="Pending"?"Local reactions enabled; right-click to direct this unit.":u.Reason)}"+(model==RulesOnlyModel?" / Model disabled":u.LastDecisionAt>=0?$" / AI age {Math.Max(0,sim.Time-u.LastDecisionAt):F0}s":" / No AI decision yet")+(u.Kind==Kind.Harvester?$"   /   Cargo {u.Cargo}/160":"")+(u.Orders.Count>0?$"   /   {u.Orders.Count} queued":"");
        if(u?.Kind==Kind.PhotonArray)details.Text=$"Photon array #{u.Id} / HP {u.Hp:F0}/{u.MaxHp:F0} / Range 5 / Ground targets\n"+(u.Construction>0?"Under construction":u.DisabledUntil>sim.Time?"BLACKOUT / charge interrupted":sim.Supply(u.Team)<sim.Demand(u.Team)?"FULL POWER REQUIRED / charge interrupted":u.Cooldown>0?$"Cooling: {u.Cooldown:F1}s":u.PhotonCharge>0?$"Charging: {u.PhotonCharge*100:F0}%":"Ready to acquire target")+" / Countered by aircraft and siege";
        if(u?.Kind==Kind.Aegis)details.Text=$"Aegis point defense #{u.Id} / HP {u.Hp:F0}/{u.MaxHp:F0} / Range 4.5 / Cruise missiles\n"+
            (u.Construction>0?"Under construction":u.DisabledUntil>sim.Time?"BLACKOUT / interception offline":sim.Supply(u.Team)<sim.Demand(u.Team)?"FULL POWER REQUIRED":u.Cooldown>0?$"Recharging: {u.Cooldown:F1}s":"Ready to intercept")+" / One missile per shot; vulnerable to salvos";
        if(u?.Kind==Kind.Shipyard&&u.Ready)details.Text=$"{u.Name} #{u.Id} / HP {u.Hp:F0}/{u.MaxHp:F0} / {BuildingStatus(u)} / Service: {sim.BuildingEfficiency(u)*100:F0}%\nRepairs one ship within 1.5 tiles: 12 HP/sec, $1 per HP. Right-click water sets rally.";
        if(u?.Kind==Kind.DroneBay&&u.Ready)details.Text=$"{u.Name} #{u.Id} / HP {u.Hp:F0}/{u.MaxHp:F0} / {BuildingStatus(u)} / Service: {sim.BuildingEfficiency(u)*100:F0}%\nRepairs one drone within 1.5 tiles: 8 HP/sec, $1 per HP. Right-click sets rally.";
        var producer=SelectedBuilding();
        queueInfo.Text=ProductionSummary(producer);
        network.Text=model==RulesOnlyModel?"LOCAL RULES  /  OFFLINE READY":consecutiveModelFailures>0?"LOCAL RULES  /  MODEL OFFLINE":ModelTacticsDelayed(Time.GetTicksMsec())?"HYBRID AI  /  TACTICS DELAYED":(model.StartsWith(OllamaBrain.CompatiblePrefix)?"HYBRID AI  /  API":"HYBRID AI  /  OLLAMA");
        network.TooltipText=$"{model} / {status} / Orders {sim.Applied}";
        if(placing!=null)feed.Text=$"PLACE {Content.DisplayName(placing.Value).ToUpper()} / "+(sim.CanBuild(0,placing.Value,Simulation.Cell(Unproject(mouse))) is var reason&&reason!=""?reason:"Left-click to build. Esc cancels.");
        else if(attackMove)feed.Text=Loc.T("ATTACK MOVE / Right-click a destination. Esc cancels.");
        else feed.Text=lastEvent+"   |   "+sim.Notice;
        if(profileAllocations)allocEconomyDetails+=GC.GetAllocatedBytesForCurrentThread()-economyMark;
    }
    private bool EconomyInput(InputEvent e)
    {
        if(e is InputEventKey k&&k.Pressed&&k.Keycode==Key.Escape&&placing!=null){placing=null;return true;}
        if(e is not InputEventMouseButton b||b.Position.X>=BattleRight||b.Position.Y>=BattleBottom)return false;
        if(placing!=null)
        {
            if(b.Pressed&&b.ButtonIndex==MouseButton.Right){placing=null;return true;}
            if(b.Pressed&&b.ButtonIndex==MouseButton.Left)
            {if(sim.Build(0,placing.Value,Unproject(b.Position),out lastEvent)){selected.Clear();selected.Add(sim.Units[^1].Id);placing=null;}return true;}
            return true;
        }
        // Shift-selection and control groups may contain both a producer and troops.
        // Their combat orders take priority over changing the producer's rally point.
        bool troopsSelected=sim.Units.Any(u=>u.Alive&&u.Team==0&&!u.Building&&selected.Contains(u.Id));
        if(b.Pressed&&b.ButtonIndex==MouseButton.Right&&!troopsSelected&&SelectedBuilding() is { } factory&&IsProductionBuilding(factory)&&factory.Ready)
        {var p=Unproject(b.Position);if(factory.Kind==Kind.Refinery){sim.SetRefineryRally(factory,p,out lastEvent);return true;}if(sim.CanSetRally(factory,p)){factory.Rally=p;lastEvent="Rally point updated.";}else lastEvent=factory.Kind==Kind.Shipyard?"Choose navigable water connected to this shipyard.":"Choose reachable terrain for the rally point.";return true;}
        return false;
    }
    private void DrawEconomy()
    {
        DrawDefenseCoverage();
        foreach(var ore in sim.Ores.Where(o=>sim.IsExplored(0,o.Position)))
        {
            int known=sim.KnownOreAmount(0,ore);
            DrawOreDeposit(Project(ore.Position),known==0);
        }
        if(placing!=null&&running&&mouse.X<BattleRight&&mouse.Y>100&&mouse.Y<BattleBottom)
        {
            var goal=(Vector2)Simulation.Cell(Unproject(mouse));var ok=sim.CanBuild(0,placing.Value,goal)=="";
            Diamond(Project(goal),27,16,new Color(ok?cyan:red,.6f));
            var ring=Enumerable.Range(0,65).Select(i=>Project(sim.Base(0).Position+Vector2.FromAngle(i*Mathf.Tau/64)*6.5f)).ToArray();DrawPolyline(ring,new Color(cyan,.35f),1,true);
            if(sim.RelayOwner==0){var forward=Enumerable.Range(0,65).Select(i=>Project(sim.RelayPosition+Vector2.FromAngle(i*Mathf.Tau/64)*6)).ToArray();DrawPolyline(forward,new Color(cyan,.55f),2,true);}
        }
        var b=SelectedBuilding();if(b!=null&&(b.Queue.Count>0||b.Kind==Kind.Refinery&&b.MiningRally>=0)){var p=Project(b.Rally);DrawArc(p,9,0,Mathf.Tau,24,cyan,1);DrawLine(Project(b.Position),p,new Color(cyan,.3f),1);}
    }
    private void DrawStructure(Unit u,Vector2 p,Color color)
    {
        var spriteTint=u.Team==0?Colors.White:new Color(1,.75f,.68f);
        if(u.Construction>0){spriteTint*=new Color(.5f,.6f,.68f);color=color.Darkened(.3f);}
        var dark=color.Darkened(.6f);if(u.Kind is not Kind.PhotonArray and not Kind.PowerPlant and not Kind.Refinery and not Kind.Factory and not Kind.Barracks and not Kind.DroneBay and not Kind.Shipyard and not Kind.Turret)Diamond(p,28,16,dark);
        if(u.Kind==Kind.PhotonArray)
        {DrawTextureRect(photonTexture,new Rect2(p+new Vector2(-43,-105),new Vector2(86,116)),false,spriteTint);if(u.PhotonCharge>0)DrawArc(p+new Vector2(0,-66),15+u.PhotonCharge*6,0,Mathf.Tau*u.PhotonCharge,32,new Color("b4ffff"),2,true);}
        else if(u.Kind==Kind.PowerPlant)
        {DrawBuildingSprite(Kind.PowerPlant,p,spriteTint);DrawLine(p+new Vector2(-13,12),p+new Vector2(13,12),color,2);}
        else if(u.Kind==Kind.Refinery)
        {DrawBuildingSprite(Kind.Refinery,p,spriteTint);DrawLine(p+new Vector2(-13,19),p+new Vector2(13,19),color,2);}
        else if(u.Kind==Kind.Factory)
        {DrawBuildingSprite(Kind.Factory,p,spriteTint);DrawLine(p+new Vector2(-13,22),p+new Vector2(13,22),color,2);}
        else if(u.Kind==Kind.Barracks)
        {DrawBuildingSprite(Kind.Barracks,p,spriteTint);DrawLine(p+new Vector2(-13,14),p+new Vector2(13,14),color,2);}
        else if(u.Kind==Kind.Shipyard)DrawShipyard(u,p,color);
        else if(u.Kind==Kind.Aegis)DrawAegis(u,p,color);
        else if(u.Kind==Kind.Sentinel)
        {DrawSentinelArray(u,p,color);}
        else if(u.Kind==Kind.DroneBay)
        {DrawBuildingSprite(Kind.DroneBay,p,spriteTint);DrawLine(p+new Vector2(-13,19),p+new Vector2(13,19),color,2);}
        else if(u.Kind==Kind.Turret)
        {DrawDefenseTurret(u,p,color,spriteTint);}
        else
        {DrawRect(new Rect2(p+new Vector2(-23,-24),new(46,27)),dark);Diamond(p+new Vector2(0,-24),30,12,color);DrawRect(new Rect2(p+new Vector2(-12,-16),new(24,19)),new Color("13252c"));for(int i=0;i<3;i++)DrawLine(p+new Vector2(-11,-12+i*5),p+new Vector2(11,-12+i*5),color.Darkened(.25f),1);}
        if(u.Construction>0)DrawConstructionSite(u,p);
        if(u.Queue.Count>0){float f=1-u.Queue[0].Remaining/Content.Get(u.Queue[0].Kind).Seconds;DrawRect(new Rect2(p+new Vector2(-20,16),new(40*f,3)),cyan);}
        var labelBounds=BuildingLabelBounds(u.Kind);
        var labelOwner=labelBounds.HasArea()?p+labelBounds.Position+labelBounds.Size*new Vector2(.5f,.4f):p;
        var buildingName=u.Kind switch{Kind.Shipyard=>"SHIPYARD",Kind.Aegis=>"POINT DEFENSE",Kind.PhotonArray=>"PHOTON ARRAY",Kind.PowerPlant=>"POWER",Kind.Refinery=>"REFINERY",Kind.Barracks=>"BARRACKS",Kind.Factory=>"FACTORY",Kind.DroneBay=>"DRONE BAY",Kind.Sentinel=>"ANTI-AIR",_=>"TURRET"};
        if(u.Construction>0)buildingName+=$" / BUILDING {Mathf.Clamp(1-u.Construction/Content.Get(u.Kind).Seconds,0,1)*100:F0}%";
        if(ShowBuildingLabel(u))WorldLabel(p+new Vector2(0,32),buildingName,12,u.Construction>0?new Color("edc780"):color,labelOwner);
    }
    private void DrawEllipse(Vector2 p,Vector2 radius,Color color)=>DrawColoredPolygon(Enumerable.Range(0,24).Select(i=>p+Vector2.FromAngle(i*Mathf.Tau/24)*radius).ToArray(),color);
}
