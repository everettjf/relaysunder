// ThreeFactionUIAudit.cs — 检查三个阵营的目录与界面展示。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditThreeFactionUI。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：检查三个阵营的目录与界面展示；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditThreeFactionUI()
    {
        try
        {
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            participantCount.Select(1);SelectParticipantController(participantRows[0].Controller,0);participantPreset.Select(0);
            ApplyParticipantPreset();RefreshParticipantRows();
            for(int i=0;i<3;i++)
            {
                var row=participantRows[i];row.Faction.Select((i+2)%3);row.Profile.Select(0);row.Roles.Select(0);
            }
            var config=ReadParticipantLobby();
            if(config.Players.Select(p=>p.Faction).Distinct().Count()!=3||config.Players[0].Faction!=Faction.Resonance)
                throw new Exception("Three faction lobby selection failed");
            SaveParticipantSetup(config);participantRows[0].Faction.Select(0);LoadParticipantSetup();
            if(ReadParticipantLobby().Players[0].Faction!=Faction.Resonance)throw new Exception("Resonance preference restored as another faction");
            StartParticipantMatch(config);participantLobby.Hide();pauseWhenUnfocused=false;paused=false;
            sim.ComputerEnabled=false;
            var home=sim.Base(0).Position;
            var spire=sim.Spawn(0,Kind.SignalSpire,home+new Vector2(-3,2));
            for(int i=0;i<6;i++)sim.Spawn(0,Kind.PowerPlant,home+new Vector2(0,5+i));
            spire.SignalCharge=Simulation.SignalChargeSeconds;sim.RefreshVision();
            _Process(0);UpdateStormButton();
            if(!stormButton.Visible||stormButton.Disabled)throw new Exception("Charged signal button unavailable");
            _UnhandledInput(new InputEventKey{Keycode=Key.V,Pressed=true});
            if(!targetingStorm)throw new Exception("V did not enter targeting");
            var target=home+new Vector2(2,2);var screen=Project(target);
            _UnhandledInput(new InputEventMouseButton{Position=screen,ButtonIndex=MouseButton.Left,Pressed=true});
            if(sim.Supports.Count!=1||!sim.Supports[0].Superweapon||spire.SignalCharge!=0||targetingStorm)
                throw new Exception("Native input path failed to launch signal storm");
            using var frame=await TerrainShot();SaveTerrainShot(frame,"three-faction-signal-ui");
            sim=new Simulation(participants:new MatchParticipants(MatchParticipants.FreeForAll(3,false).Players.Select(p=>p with{Faction=Factions.FromChoice(p.Id)}))){ComputerEnabled=false};
            sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);spectatorOwner=-1;paused=true;terrainComparisonCapture=true;
            for(int i=0;i<3;i++)sim.Base(i).Position=new Vector2(28+i*4,32-i*4);
            sim.RefreshVision();camera.Offset=Vector2.Zero;camera.Zoom=1;
            var focus=Project(new Vector2(32,28));camera.Zoom=1.4f;camera.Offset=battleCenter-focus*camera.Zoom;
            terrainGeometry.Invalidate();selected.Clear();targetingStorm=false;
            using var comparison=await TerrainShot();SaveTerrainShot(comparison,"three-faction-core-comparison");
            GD.Print("THREE_FACTION_CORE_CAPTURE_OK same camera and neutral building tint, player markers independent");
            foreach(var core in sim.Units.ToArray())sim.Spawn(core.Team,Kind.Factory,core.Position+new Vector2(4,4));
            for(int owner=0;owner<3;owner++)
                sim.Spawn(owner,new[]{Kind.StormConduit,Kind.MissileSilo,Kind.SignalSpire}[owner],sim.Base(owner).Position+new Vector2(10,10));
            sim.RefreshVision();
            var textures=sim.Units.Select(u=>BuildingSprite(u.Kind,u.Faction).Texture).ToArray();
            if(textures.Any(t=>t==null)||textures.Distinct().Count()!=9)throw new Exception("Faction building mapping is not distinct");
            int hitChecks=0;
            foreach(var zoom in new[]{.85f,1.4f})
            {
                camera.Zoom=1;camera.Offset=Vector2.Zero;focus=Project(new Vector2(36,32));
                camera.Zoom=zoom;camera.Offset=battleCenter-focus*zoom;
                foreach(var unit in sim.Units)
                {
                    var sprite=BuildingSprite(unit.Kind,unit.Faction);
                    using var mask=ArtImages.AlphaMask(sprite.Texture!);int solid=0,transparent=0;
                    // Footprint-true sprites carry their cast shadow, and only their opaque body picks (BattleHit).
                    float threshold=shapedTextures.Contains(sprite.Texture!)?.6f:.15f;
                    for(int y=0;y<9;y++)for(int x=0;x<9;x++)
                    {
                        // Sample at a pixel centre: a grid point on a pixel boundary (e.g. row 350 of a 700 px sprite) can round
                        // to either neighbour once it has been through the camera transform.
                        var size=(Vector2)mask.GetSize();
                        var uv=(((new Vector2((x+.5f)/9,(y+.5f)/9)*size).Floor())+Vector2.One*.5f)/size;
                        var pixel=uv*size;bool expected=mask.GetPixel((int)pixel.X,(int)pixel.Y).A>=threshold;
                        var point=UnitScreen(unit)+(sprite.Bounds.Position+uv*sprite.Bounds.Size)*camera.Zoom;
                        if(BattleHit(unit,point)!=expected)throw new Exception($"Faction alpha picking failed: {unit.Faction}/{unit.Kind} zoom={zoom} sample=({x},{y}) pixel={pixel}");
                        if(expected)solid++;else transparent++;hitChecks++;
                    }
                    if(solid==0||transparent==0)throw new Exception("Sprite lacks testable solid/transparent regions");
                }
                using var factoryComparison=await TerrainShot();
                SaveTerrainShot(factoryComparison,zoom<1?"three-faction-lineup-normal":"three-faction-lineup-near");
            }
            for(int owner=0;owner<3;owner++)for(int power=0;power<4;power++)
                sim.Spawn(owner,Kind.PowerPlant,new Vector2(4+owner*5,4+power*3));
            sim.Teams[0].StormCharge=Simulation.StormChargeSeconds;
            sim.Teams[1].NukeCharge=Simulation.NukeChargeSeconds;
            sim.Units.Single(u=>u.Kind==Kind.SignalSpire).SignalCharge=Simulation.SignalChargeSeconds;
            if(!sim.StormReady(0)||!sim.NukeReady(1)||sim.ReadySignalSpire(2)==null)
                throw new Exception("Charged artwork fixture is not powered and ready");
            using var charged=await TerrainShot();SaveTerrainShot(charged,"three-faction-lineup-charged");
            foreach(var faction in Factions.Playable.Concat(Factions.Playable.Reverse()))
            {
                sim.Teams[0].Faction=faction;UpdateEconomyUI();
                // The card must follow the faction, and no two factions may share one piece of artwork. The check
                // used to compare against the full-resolution faction texture, which pinned the implementation
                // rather than the intent: the catalog draws a cached 128 px thumbnail of that texture now.
                var shownArtwork=catalogImages[buildButtons[Kind.Factory]].Image.Texture;
                if(shownArtwork==null)throw new Exception($"Factory catalog has no artwork for {faction}");
                var expectedArtwork=CatalogThumbnail(Kind.Factory,faction);
                if(shownArtwork!=expectedArtwork)throw new Exception("Factory catalog retained previous faction artwork");
                foreach(var other in Factions.Playable.Where(f=>f!=faction))
                    if(expectedArtwork==CatalogThumbnail(Kind.Factory,other))
                        throw new Exception($"Factory catalog shares artwork between {faction} and {other}");
                foreach(var kind in new[]{Kind.Aegis,Kind.Sentinel,Kind.Shipyard,Kind.ChronoChamber,Kind.FieldEmitter})
                {
                    if(!FactionRoster.Get(faction,kind).Available)continue;
                    var glyph=buildButtons[kind].GetChildren().OfType<CatalogGlyph>().Single();
                    var thumbnail=CatalogThumbnail(kind,faction);
                    if(thumbnail==null||glyph.BuildingTexture!=thumbnail)
                        throw new Exception($"Building icon retained procedural or previous faction artwork: {kind}/{faction}");
                    var display=BuildingSprite(kind,faction).Bounds.Size;
                    if(Mathf.Abs(thumbnail.GetWidth()/(float)thumbnail.GetHeight()-display.X/display.Y)>.02f)
                        throw new Exception($"Building thumbnail distorted the battlefield aspect: {kind}/{faction}");
                }
                foreach(var kind in new[]{Kind.Infantry,Kind.Rocket,Kind.Tank,Kind.Artillery,Kind.Hornet,Kind.Medic})
                {
                    var glyph=trainButtons[kind].GetChildren().OfType<CatalogGlyph>().Single();
                    // Same precedence as SetFactionGlyph: rendered infantry bodies come before the repair atlas.
                    Texture2D? expected=kind switch{Kind.Tank=>factionTankAtlases[faction].Hull,Kind.Artillery=>factionArtilleryAtlases[faction].Hull,Kind.Hornet=>factionAircraftAtlases[faction].Body,
                        _ when factionRenderedBodies.TryGetValue((faction,kind),out var rendered)=>rendered.Body,Kind.Medic=>factionRepairAtlases[faction].Body,_=>null};
                    // Unit atlases pack four frames per row, so a usable crop is smaller than one frame (192 px before 0.12, 384 since).
                    float atlasFrame=expected!=null?expected.GetWidth()/4f:0;
                    if(expected!=null&&(glyph.AtlasRegion.Size.X<=0||glyph.AtlasRegion.Size.Y<=0||glyph.AtlasRegion.Size.X>=atlasFrame||glyph.AtlasRegion.Size.Y>=atlasFrame))
                        throw new Exception("Recruitment atlas has no usable crop");
                    if(glyph.AtlasBody!=expected)throw new Exception($"Recruitment atlas mismatch: {kind}/{faction}");
                    if(glyph.Faction!=faction||glyph.Kind!=kind)throw new Exception($"Recruitment glyph retained wrong faction: {kind}/{faction}");
                }
                SelectCatalog(CatalogSection.Vehicles);
                using var recruit=await TerrainShot();SaveTerrainShot(recruit,$"three-faction-recruit-{faction}");
            }
            GD.Print("THREE_FACTION_CATALOG_OK factory, infantry, faction vehicle and static building glyphs refresh across forward/reverse faction changes; building display aspects preserved");
            GD.Print($"THREE_FACTION_ART_OK nine distinct textures, {hitChecks} native alpha hit checks at two zoom levels");
            GD.Print("THREE_FACTION_UI_OK lobby selection, persisted Resonance preference, local ownership, charged V input and mouse-targeted signal storm");
            QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr("THREE_FACTION_UI_FAILED "+e);QuitWithAudio(1);}
    }
}
