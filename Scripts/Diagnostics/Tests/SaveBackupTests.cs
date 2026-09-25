// SaveBackupTests.cs — 回归验证存档备份恢复的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.IO;
namespace SignalFront;
/// <summary>回归验证存档备份恢复的正常路径与边界条件。</summary>
public static class SaveBackupTests
{
    /// <summary>回归验证存档备份恢复的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        string folder=Path.Combine(Path.GetTempPath(),"ra7-save-backup-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(folder,"quicksave.json");
        try
        {
            var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=10};
            SaveGame.WriteAtomic(path,sim.Snapshot());
            check(!File.Exists(path+".bak")&&SaveGame.ReadWithBackup(path,out bool first).Time==10&&!first,"save backup: first save loads primary without inventing backup");
            sim.Time=20;SaveGame.WriteAtomic(path,sim.Snapshot());
            check(SaveGame.Read(path).Time==20&&SaveGame.Read(path+".bak").Time==10,"save backup: second save retains previous valid game");
            File.WriteAllText(path,"{broken");
            check(SaveGame.ReadWithBackup(path,out bool recovered).Time==10&&recovered&&File.ReadAllText(path)=="{broken","save backup: recovery reports fallback and preserves damaged primary");
            sim.Time=30;SaveGame.WriteAtomic(path,sim.Snapshot());
            check(SaveGame.Read(path).Time==30&&SaveGame.Read(path+".bak").Time==10,"save backup: corrupt primary cannot replace good backup on next save");
            string primary=File.ReadAllText(path),backup=File.ReadAllText(path+".bak");
            foreach(string field in new[]{"Passengers","Orders","Path","Queue"})
            {
                var malformed=System.Text.Json.Nodes.JsonNode.Parse(primary)!;
                malformed["Units"]![0]![field]=null;
                File.WriteAllText(path,malformed.ToJsonString());
                check(SaveGame.ReadWithBackup(path,out recovered).Time==10&&recovered,
                    "save backup: null unit "+field+" is rejected and recovers backup");
                bool contextual=false;
                try{SaveGame.Read(path);}catch(InvalidDataException error){contextual=error.Message.Contains("Units[id=");}
                check(contextual,"save validation identifies malformed unit "+field);
            }
            File.WriteAllText(path,primary);
            var invalid=sim.Snapshot();invalid.Time=float.NaN;bool rejected=false;
            try{SaveGame.WriteAtomic(path,invalid);}catch(Exception e) when(e is ArgumentException or InvalidDataException){rejected=true;}
            check(rejected&&File.ReadAllText(path)==primary&&File.ReadAllText(path+".bak")==backup,"save backup: rejected new state leaves both copies untouched");
            File.Delete(path);
            check(SaveGame.ReadWithBackup(path,out recovered).Time==10&&recovered,"save backup: missing primary can recover previous game");
            // Patch whatever the current save version is: the check is about an unsupported version, not about
            // which number is current.
            File.WriteAllText(path,System.Text.RegularExpressions.Regex.Replace(primary,"\"Version\": \\d+","\"Version\": 999"));
            check(SaveGame.ReadWithBackup(path,out recovered).Time==10&&recovered,"save backup: incompatible primary can recover compatible backup");
            File.WriteAllText(path+".bak","{broken");rejected=false;
            try{SaveGame.ReadWithBackup(path,out _);}catch(InvalidDataException){rejected=true;}
            check(rejected,"save backup: two invalid copies fail instead of inventing a game");
            File.WriteAllText(path,primary);File.Delete(path+".bak");Directory.CreateDirectory(path+".bak");
            sim.Time=50;rejected=false;
            // Replacing a directory fails as IOException on Unix and UnauthorizedAccessException
            // on Windows. Both must preserve the primary save and remove temporary files.
            try { SaveGame.WriteAtomic(path,sim.Snapshot()); }
            catch(Exception error) when(error is IOException or UnauthorizedAccessException) { rejected=true; }
            check(rejected&&File.ReadAllText(path)==primary,"save backup: failed backup replacement leaves current game intact");
            check(!File.Exists(path+".tmp")&&!File.Exists(path+".bak.tmp"),"save backup: no temporary files after completed writes");
        }
        finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}
    }
}
