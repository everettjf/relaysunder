// CampaignEditorAudit.cs — 原生地图编辑器制作护送关：点选、导出、试玩、存读档和独立回放。
// 学习顺序：MapEditorMission.cs → MissionTemplate.cs → Missions.cs → 当前审计。
// 使用：--campaign-editor-audit --capture-dir=<绝对目录>；导出与存档只写指定证据目录。
using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SignalFront;

public partial class Main
{
    private async Task AuditCampaignEditor()
    {
        try
        {
            pauseWhenUnfocused=false;
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            Loc.SetLanguage(GameLanguage.English);
            var outputArg=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--capture-dir=",StringComparison.Ordinal));
            string output=outputArg==null?Directory.CreateTempSubdirectory("ra7-campaign-editor-").FullName:
                Path.GetFullPath(outputArg["--capture-dir=".Length..]);
            Directory.CreateDirectory(output);
            async Task Frame()
            {
                QueueRedraw();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
            DisplayServer.WindowSetSize(new(1440,900));
            ShowMapEditor();
            var editor=mapEditor!;
            editor.StorageDirectory=Path.Combine(output,"draft");
            editor.MissionStorageDirectory=Path.Combine(output,"mission");
            await Frame();
            void Press(string text)=>Descendants(editor).OfType<Button>().First(b=>b.Text==Loc.T(text))
                .EmitSignal(BaseButton.SignalName.Pressed);
            void Select(OptionButton option,int index)
            {
                option.Select(index);
                option.EmitSignal(OptionButton.SignalName.ItemSelected,index);
            }
            void Cell(string button,int x,int y)
            {
                Press(button);
                var canvas=editor.Canvas;
                var map=editor.Session.Document.Definition;
                float scale=Math.Min(canvas.Size.X/map.Width,canvas.Size.Y/map.Height);
                var at=(canvas.Size-new Vector2(map.Width,map.Height)*scale)*.5f+new Vector2(x+.5f,y+.5f)*scale;
                canvas._GuiInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true,Position=at});
                canvas._GuiInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=false,Position=at});
                Require(!canvas.PickingMissionPoint,"canvas consumed the selected map cell");
            }
            void Capture(string name)
            {
                using var frame=GetViewport().GetTexture().GetImage();
                SaveEffectShot(frame,name,output);
            }

            string fixture=OS.GetEnvironment("RA7_MAP_EDITOR_RA2_FIXTURE");
            if(string.IsNullOrWhiteSpace(fixture))fixture=ProjectSettings.GlobalizePath("res://tests/fixtures/ra2-import/yr-river-high");
            var chosen=new[]{Path.Combine(fixture,"battlefield.yrm"),Path.Combine(fixture,"theater.ini")}
                .Concat(Directory.GetFiles(fixture).Where(RedAlert2MapImport.IsTerrainTileFile)).ToArray();
            Press("Import Red Alert 2 map");
            editor.GetChildren().OfType<FileDialog>().Single().EmitSignal(FileDialog.SignalName.FilesSelected,chosen);
            await Frame();
            Require(editor.Session.Document.Definition.AuthoredBridges?.Length==1,"original river map imported");
            var tabs=Descendants(editor).OfType<TabContainer>().Single();
            tabs.CurrentTab=1;await Frame();
            var section=tabs.GetChild(1);
            var options=Descendants(section).OfType<OptionButton>().ToArray();
            var title=Descendants(section).OfType<LineEdit>().First(input=>input.MaxLength==80);
            var radio=Descendants(section).OfType<LineEdit>().First(input=>input.MaxLength==240);
            title.Text="Supply Run at Elm Crossing";
            Descendants(section).OfType<TextEdit>().Single().Text=
                "Drive the cargo vehicle past the bridge checkpoint and into the delivery area. The bridge detail will meet you on the far bank.";
            Select(options[0],2);
            Cell("Pick escort start",28,45);Cell("Pick delivery area",46,45);
            radio.Text="Dispatch received. Follow the river road.";
            Press("Apply trigger");
            Press("New trigger");
            Select(options[1],1);
            Cell("Pick trigger area",38,45);
            radio.Text="Bridge detail is in position.";
            var reinforcement=Descendants(section).OfType<CheckButton>()
                .Single(button=>button.Text==Loc.T("Send reinforcements"));
            reinforcement.ButtonPressed=true;
            Select(options[3],0);
            Cell("Pick reinforcement point",46,41);
            Press("Apply trigger");
            var list=Descendants(section).OfType<ItemList>().Single();
            list.Select(1);list.EmitSignal(ItemList.SignalName.ItemSelected,1);
            Require(list.ItemCount==2&&editor.Canvas.MissionMarkers.Count==4,"timer, area and reinforcement authoring is visible");
            await Frame();
            Capture("campaign-mission-editor");
            Press("Export mission");
            string id=editor.Session.Document.Id;
            string path=Path.Combine(editor.MissionStorageDirectory,MissionTemplate.IdForMap(id)+".json");
            string mapPath=Path.Combine(editor.MissionStorageDirectory,id+".orbmap");
            var mission=MissionCatalog.Parse(File.ReadAllText(path),out var error)??throw new InvalidDataException(error);
            var map=CustomMapStore.Read(mapPath);
            Require(mission.Objectives.Single().Tag=="escort-cargo"&&mission.Triggers.Length==3&&map.Id==mission.CustomMapId,
                "editor exports a valid escort with its map and two authored triggers");
            title.Text="Temporary title";
            Press("Load exported mission");
            Require(title.Text==mission.Title&&list.ItemCount==2,"exported trigger settings reopen in the editor");
            Press("Test mission");
            paused=true;
            Require(running&&editorPlaytest&&sim.Mission?.Definition.Title==mission.Title,"editor starts a playable campaign mission");

            static Unit Cargo(Simulation world)=>world.Get(world.Mission!.Tags["escort-cargo"].Single())!;
            static void Move(Simulation world,Vector2 goal)
            {
                var cargo=Cargo(world);
                if(!new BattleCommands(world).Execute(new PlayerUnitOrder(0,cargo.Id,UnitAction.Move,-1,goal,"Escort route"),out var rejection))
                    throw new InvalidDataException(rejection);
            }
            var delivery=new Vector2(46,45);
            var checkpoint=mission.Triggers.Single(trigger=>trigger.When.Type=="area").Id;
            var timer=mission.Triggers.Single(trigger=>trigger.Id!="intro"&&trigger.When.Type=="time").Id;
            Require(!sim.Mission!.Fired.Contains(checkpoint),"area waits for the escort");
            Move(sim,new(40,45));
            int StepsUntil(Simulation world,Func<bool> done,int limit)
            {
                int elapsed=0;
                while(elapsed<limit&&!done()){world.Tick(1f/30);elapsed++;}
                return elapsed;
            }
            StepsUntil(sim,()=>sim.Mission!.Fired.Contains(checkpoint),1500);
            Require(sim.Mission.Fired.Contains(checkpoint)&&!sim.Finished,"reaching the checkpoint triggers the reinforcements before delivery");
            int[] Reinforcements(Simulation world)=>world.Units.Where(unit=>unit.Team==0&&unit.Kind==Kind.Infantry&&
                unit.Position.DistanceTo(new Vector2(46,41))<4).Select(unit=>unit.Id).ToArray();
            var spawned=Reinforcements(sim);
            Require(spawned.Length==2,"area spawned exactly two friendly reinforcements");
            string savePath=Path.Combine(output,"escort-at-checkpoint.json");
            SaveGame.WriteAtomic(savePath,sim.Snapshot());
            var restored=Simulation.Restore(SaveGame.Read(savePath));
            Require(restored.Mission!.Fired.Contains(checkpoint)&&spawned.SequenceEqual(Reinforcements(restored)),
                "save and load preserve the checkpoint and existing reinforcements");
            StartEditorPlaytest(restored);paused=true;
            StepsUntil(restored,()=>restored.Mission!.Fired.Contains(timer),1200);
            Require(restored.Mission.Fired.Contains(timer)&&spawned.SequenceEqual(Reinforcements(restored)),
                "the timer fires after loading and the area does not spawn a second wave");
            Move(restored,delivery);
            StepsUntil(restored,()=>restored.Finished,1500);
            Require(restored.Finished&&restored.Winner==0&&spawned.SequenceEqual(Reinforcements(restored)),
                "the restored escort delivers the cargo with one reinforcement wave");
            await Frame();Capture("campaign-escort-delivered");

            Simulation Create()=>Simulation.ForMission(mission,map);
            bool departed=false;
            var (replay,report)=ReplayRunner.RecordAndVerify("elm-crossing",Create,1800,(world,tick)=>
            {
                if(tick==0)Move(world,new(40,45));
                if(!departed&&world.Mission!.Fired.Contains(timer)){departed=true;Move(world,delivery);}
            },_=>{},hybridRuleLayer:false);
            Require(replay.MatchFinished&&replay.Winner==0&&replay.Entries.Count==2&&report.Contains("REPLAY_MATCH_OK"),report);
            string replayPath=ReplayIO.Save(replay,Path.Combine(output,"elm-crossing.replay.json"));
            Require(ReplayFileVerifier.Run(replayPath,GD.Print,GD.PrintErr)==0,"serialized escort replay verifies independently");
            debriefReplay.EmitSignal(BaseButton.SignalName.Pressed);
            paused=true;
            Require(running&&editorPlaytest&&sim.Mission?.Fired.Count==0&&Cargo(sim).Alive,"play again restarts the editor's mission");
            ShowMenu();await Frame();
            Require(editor.Visible&&editor.Session.Document.Id==id,"return keeps the editor mission and battlefield");
            GD.Print("CAMPAIGN_EDITOR_AUDIT_OK "+path);
            GetTree().Quit();
        }
        catch(Exception error)
        {
            GD.PrintErr("CAMPAIGN_EDITOR_AUDIT_FAILED "+error);
            GetTree().Quit(1);
        }
    }

    private static void Require(bool condition,string label)
    {
        if(!condition)throw new InvalidDataException(label);
        GD.Print("CAMPAIGN_EDITOR_CHECK "+label);
    }
}
