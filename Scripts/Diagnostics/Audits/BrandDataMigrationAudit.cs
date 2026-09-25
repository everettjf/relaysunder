using Godot;
using System;
using System.IO;
namespace SignalFront;
public static partial class BrandDataMigration
{
    public static void Audit()
    {
        string root=Path.Combine(Path.GetTempPath(),"orbiraze-data-audit-"+Guid.NewGuid().ToString("N"));
        string previous=Path.Combine(root,"previous"),current=Path.Combine(root,"current");
        try
        {
            Directory.CreateDirectory(Path.Combine(previous,"replays"));
            Directory.CreateDirectory(current);
            File.WriteAllText(Path.Combine(previous,"settings.cfg"),"old settings");
            File.WriteAllText(Path.Combine(current,"settings.cfg"),"new settings");
            File.WriteAllText(Path.Combine(previous,"session.cfg"),"saved match");
            File.WriteAllText(Path.Combine(previous,"replays","battle.json"),"replay");
            CopyMissing(previous,current);
            if(File.ReadAllText(Path.Combine(current,"settings.cfg"))!="new settings"||
               File.ReadAllText(Path.Combine(current,"session.cfg"))!="saved match"||
               File.ReadAllText(Path.Combine(current,"replays","battle.json"))!="replay"||
               File.ReadAllText(Path.Combine(previous,"settings.cfg"))!="old settings")
                throw new InvalidDataException("Brand data copy overwrote an existing file or missed a legacy file.");
            GD.Print("BRAND_DATA_MIGRATION_OK missing-only copy preserves existing settings, saved match, replay and source");
        }
        finally{if(Directory.Exists(root))Directory.Delete(root,true);}
    }
}
