// MapEditorTests.cs — 自定义地图编辑、文件恢复、快照隔离及回放确定性回归。
// 学习顺序：MapEditorSession → CustomMapStore → Tests.cs。
// 使用方式：无头自检运行；临时文件仅写系统临时目录，不改用户地图。
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace SignalFront;

public static class MapEditorTests
{
    public static void Run(Action<bool,string> check)
    {
        RedAlert2Import(check);
        string sandboxDirectory=Path.Combine(Path.GetTempPath(),"map-selected-"+Guid.NewGuid());Directory.CreateDirectory(sandboxDirectory);
        try
        {
            string chosen=Path.Combine(sandboxDirectory,"chosen.orbmap"),backups=Path.Combine(sandboxDirectory,"container");
            var original=CustomMap.Blank();CustomMapStore.WriteSelectedFile(chosen,original,backups);
            CustomMapStore.WriteSelectedFile(chosen,original with{Definition=original.Definition with{Name="Changed"}},backups);
            check(!File.Exists(chosen+".bak")&&!File.Exists(chosen+".tmp"),"sandbox map: selected file needs no sibling writes");
            File.WriteAllText(chosen,"damaged");var restored=CustomMapStore.ReadSelectedFile(chosen,backups,out bool recovered);
            check(recovered&&restored.ContentHash()==original.ContentHash(),"sandbox map: container backup recovers interrupted external write");
        }
        finally{Directory.Delete(sandboxDirectory,true);}
        var map=CustomMap.Blank();var session=new MapEditorSession(map);
        session.Paint(new(40,20),new(40,50),MapBrush.Water,1,0,MapSymmetry.Horizontal,true);session.Commit();
        check(session.Document.Definition.Water!.Length==62,"map editor: symmetric rectangular river is one transaction");
        session.Undo();check((session.Document.Definition.Water?.Length??0)==0,"map editor: undo removes whole stroke");
        session.Redo();check(session.Document.Definition.Water!.Length==62,"map editor: redo restores whole stroke");
        session.Paint(new(39,30),new(56,32),MapBrush.Erase,1,0,MapSymmetry.None,true);session.Commit();
        check(!session.Document.Definition.Water!.Contains(new(40,31)),"map editor: eraser opens river crossings");
        session.Paint(new(30,20),new(35,25),MapBrush.Height,1,2,MapSymmetry.None,true);session.Commit();
        session.Paint(new(31,21),new(34,24),MapBrush.Height,1,0,MapSymmetry.None,true);session.Commit();
        var edited=session.Export();var terrain=MapPlayability.CreateWorld(edited);
        check(terrain.ElevationAt(new(30,20))==2&&terrain.ElevationAt(new(32,22))==0,"map editor: height lowering survives compilation");
        string encoded=CustomMapStore.Encode(edited);var decoded=CustomMapStore.Decode(encoded);
        check(CustomMapStore.Digest(decoded)==CustomMapStore.Digest(edited),"custom map: file round trip preserves exact content");
        bool rejected=false;try{CustomMapStore.Decode(encoded.Replace("Untitled map","Tampered map"));}catch(InvalidDataException){rejected=true;}
        check(rejected,"custom map: checksum rejects modified payload");
        var copy=session.Export();copy.Definition.Ore[0]=new(1,1);
        check(session.Document.Definition.Ore[0]!=new Vector2(1,1),"map editor: exported arrays are isolated");
        check(!MapPlayability.Check(CustomMap.Blank()).Any(i=>i.Error),"map editor: default blank template is playable");
        var invalid=map with{Definition=map.Definition with{Spawns=new[]{new Vector2(1,1),new Vector2(1,1)}}};
        check(MapPlayability.Check(invalid).Any(i=>i.Error),"map editor: obstructed and overlapping spawns block test");
        foreach(var template in Maps.All)
        {
            var authored=CustomMap.FromTemplate(template);authored.ValidateStructure();
            var result=CustomMapStore.Decode(CustomMapStore.Encode(authored));
            check((result.Definition.Landscape?.Length??0)==(template.Landscape?.Length??0)&&(result.Definition.Roads?.Length??0)==(template.Roads?.Length??0),"custom map: template scenery preserved / "+template.Name);
        }
        for(int players=2;players<=6;players++)
        {
            var doc=CustomMap.Blank(players:players);var world=MapPlayability.CreateWorld(doc);world.ComputerEnabled=false;
            var snapshot=world.Snapshot();check(snapshot.Version==10,"custom map: embedded snapshot version / "+players);
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(snapshot)));
            check(restored.Width==doc.Definition.Width&&restored.Base(players-1).Position==doc.Definition.Spawns![players-1],"custom map: spawn identity restored / "+players);
            check(world.WorldHash()==restored.WorldHash(),"custom map: initial save hash / "+players);
            for(int tick=0;tick<60;tick++){world.Tick(1f/30);restored.Tick(1f/30);}
            check(world.WorldHash()==restored.WorldHash(),"custom map: deterministic continuation / "+players);
            snapshot.CustomMap!.Definition.Ore[0]=new(2,2);
            check(world.Map.Ore[0]!=new Vector2(2,2),"custom map: snapshot owns map arrays / "+players);
        }
        var live=MapPlayability.CreateWorld(edited);live.ComputerEnabled=false;
        var recorder=new ReplayRecorder(SaveGame.Encode);recorder.Start(live,"Rules only",true,1,false);
        for(int tick=0;tick<120;tick++){recorder.BeforeTick(live);live.Tick(1f/30);recorder.AfterTick(live);}
        var log=recorder.Finish(live,"Rules only",true,1);
        edited.Definition.Ore[0]=new(1,1);
        var playback=ReplayRunner.CreateWorld(log);
        check(playback.Map.Ore[0]!=new Vector2(1,1),"custom map: replay is independent of later edits");
        check(ReplayIO.MapName(log)==live.Map.Name,"custom map: replay uses authored title");
        var replayResult=new ReplaySession(log);replayResult.Step(121);
        check(replayResult.Finished&&replayResult.Verified,"custom map: replay hashes verify");
        var copiedSession = new MapEditorSession(CustomMap.FromTemplate(Maps.All[0]));
        copiedSession.Paint(new(23,2),new(24,33),MapBrush.Water,1,0,MapSymmetry.None,true);copiedSession.Commit();
        foreach (int y in new[]{10,24}) { copiedSession.Paint(new(22,y),new(25,y+2),MapBrush.Erase,1,0,MapSymmetry.None,true);copiedSession.Commit(); }
        copiedSession.MoveOre(0,new(9,12));copiedSession.Commit();
        var copiedMap = CustomMapStore.Decode(CustomMapStore.Encode(copiedSession.Export()));
        check(!MapPlayability.Check(copiedMap).Any(i=>i.Error),"custom map acceptance: copied two-player river with crossings and moved ore is playable");
        var completed = MapPlayability.CreateWorld(copiedMap);completed.ComputerEnabled=false;
        recorder.Start(completed,"Rules only",true,1,false);
        for(int tick=0;tick<90;tick++){recorder.BeforeTick(completed);completed.Tick(1f/30);recorder.AfterTick(completed);}
        var commands = new BattleCommands(completed);
        check(commands.Execute(new SurrenderCommand(0),out _) && completed.Finished,"custom map acceptance: battle completes through command gateway");
        var completedLog=recorder.Finish(completed,"Rules only",true,1);
        copiedSession.Paint(new(20,2),new(27,33),MapBrush.Rock,1,0,MapSymmetry.None,true);copiedSession.Commit();
        var completedReplay=new ReplaySession(completedLog);completedReplay.Step(91);
        check(completedReplay.Finished&&completedReplay.Verified&&completedReplay.Sim.Finished,"custom map acceptance: completed match replays after terrain is changed");
        check(copiedMap.ContentHash()!=copiedSession.Document.ContentHash(),"custom map: content hash detects terrain edits");
        var different=MapPlayability.CreateWorld(copiedSession.Export());
        check(MapPlayability.CreateWorld(copiedMap).WorldHash()!=different.WorldHash(),"custom map: world hash includes authored terrain");
        var temp=Path.Combine(Path.GetTempPath(),"ra7-map-"+Guid.NewGuid().ToString("N")+".orbmap");
        try
        {
            CustomMapStore.Write(temp,map);CustomMapStore.Write(temp,decoded);File.WriteAllText(temp,"broken");
            var backup=CustomMapStore.ReadWithBackup(temp,out bool recovered);
            check(recovered&&backup.Id==map.Id,"custom map: damaged primary recovers valid backup");
            File.Delete(temp);check(ReplayRunner.CreateWorld(log).Map.Name==live.Map.Name,"custom map: replay survives map file deletion");
        }
        finally{foreach(var suffix in new[]{"",".bak",".tmp"})if(File.Exists(temp+suffix))File.Delete(temp+suffix);}
    }

    private static void RedAlert2Import(Action<bool,string> check)
    {
        string directory=Path.Combine(Path.GetTempPath(),"ra7-map-import-"+Guid.NewGuid());
        Directory.CreateDirectory(directory);
        try
        {
            var (source, theater)=WriteRedAlert2Fixture(directory);
            var result=RedAlert2MapImport.Read(source,theater);
            var map=result.Map.Definition;
            var origin=new Vector2I(22,26)-(Vector2I)map.Spawns![0];
            check(map.Name=="Synthetic skirmish"&&map.Style==TerrainStyle.Snow,"RA2 import: reads the name and theme");
            check(map.Spawns[1]-map.Spawns[0]==new Vector2(12,0),"RA2 import: neighboring cells and spawn axes are preserved");
            check(map.Water!.Contains(new Vector2I(30,23)-origin)&&map.Ramps!.Contains(new Vector2I(27,26)-origin),
                "RA2 import: theater INI recognizes water and ramp sets");
            check(map.Rocks.Contains(Vector2I.Zero),"RA2 import: outside the playable diamond is blocked");
            check(map.Ore.Length==2&&map.Ore.Contains(new Vector2I(35,25)-origin),"RA2 import: overlay cells merge into separate ore fields");
            check(!MapPlayability.Check(result.Map).Any(i=>i.Error),"RA2 import: draft can launch through the normal editor check");
            var roundTrip=CustomMapStore.Decode(CustomMapStore.Encode(result.Map));
            var world=MapPlayability.CreateWorld(roundTrip);
            check(world.ElevationAt(new Vector2I(28,26)-origin)==1&&roundTrip.ContentHash()==result.Map.ContentHash(),
                "RA2 import: heights survive native map save/load");
            var layoutOnly=RedAlert2MapImport.Read(source,null);
            check(layoutOnly.Map.Definition.Water!.Length==0&&layoutOnly.Warnings.Any(w=>w.Message.StartsWith("No theater INI",StringComparison.Ordinal)),
                "RA2 import: missing theater metadata is reported");
            File.WriteAllText(source,File.ReadAllText(source).Replace("1=", "1=!",StringComparison.Ordinal));
            bool rejected=false;
            try { RedAlert2MapImport.Read(source,theater); }
            catch(InvalidDataException) { rejected=true; }
            check(rejected,"RA2 import: malformed compressed map data is rejected");
        }
        finally { Directory.Delete(directory,true); }
    }

    // Original wire-format fixture shared by the headless and native editor audits.
    internal static (string Map,string Theater) WriteRedAlert2Fixture(string directory)
    {
        string source=Path.Combine(directory,"synthetic-skirmish.yrm");
        string theater=Path.Combine(directory,"snowmd.ini");
        using var tileData=new MemoryStream();
        using(var tiles=new BinaryWriter(tileData,System.Text.Encoding.UTF8,leaveOpen:true))
        {
            foreach(var (x,y,tile,level) in new[]{(22,26,0,0),(34,26,0,0),(30,23,1,0),(27,26,2,0),(28,26,0,1)})
            {
                tiles.Write((short)x);
                tiles.Write((short)y);
                tiles.Write(tile);
                tiles.Write((byte)0);
                tiles.Write((byte)level);
                tiles.Write((byte)0);
            }
        }
        byte[] raw=tileData.ToArray();
        byte[] Lzo(byte[] literals)=>new[]{(byte)(17+literals.Length)}.Concat(literals).Concat(new byte[]{17,0,0}).ToArray();
        using var overlayData=new MemoryStream();
        using(var overlay=new BinaryWriter(overlayData,System.Text.Encoding.UTF8,leaveOpen:true))
        {
            int cursor=0;
            foreach(var (x,y,tile) in new[]{(35,25,27),(20,27,102),(21,27,103),(26,27,122)})
            {
                int index=y*512+x;
                if(index>cursor)
                {
                    overlay.Write((byte)0xfe);
                    overlay.Write((ushort)(index-cursor));
                    overlay.Write((byte)255);
                }
                overlay.Write((byte)0x81);
                overlay.Write((byte)tile);
                cursor=index+1;
            }
            overlay.Write((byte)0x80);
            string orePack=Frame((overlayData.ToArray(),cursor));
            string terrainPack=Frame((Lzo(raw[..15]),15),(Lzo(raw[15..]),raw.Length-15));
            File.WriteAllText(source,$"""
                [Basic]
                Name=Synthetic skirmish
                [Map]
                Size=0,0,32,32
                LocalSize=2,4,28,26
                Theater=SNOW
                [Waypoints]
                1=26034
                0=26022
                9=18021
                [IsoMapPack5]
                1={terrainPack[..53]}
                2={terrainPack[53..]}
                [OverlayPack]
                1={orePack}
                """);
        }
        File.WriteAllText(theater,"""
            [General]
            WaterSet=1
            RampBase=2
            [TileSet0000]
            TilesInSet=1
            [TileSet0001]
            TilesInSet=1
            [TileSet0002]
            TilesInSet=1
            """);
        return (source,theater);
    }

    private static string Frame(params (byte[] Compressed,int Size)[] blocks)
    {
        using var stream=new MemoryStream();
        using var writer=new BinaryWriter(stream);
        foreach(var block in blocks)
        {
            writer.Write((ushort)block.Compressed.Length);
            writer.Write((ushort)block.Size);
            writer.Write(block.Compressed);
        }
        return Convert.ToBase64String(stream.ToArray());
    }
}
