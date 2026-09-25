using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
namespace SignalFront;
public static class ReplayFileVerifier
{
    public static int Run(string path,Action<string> report,Action<string> fail)
    {
        try
        {
            var log=ReplayIO.Load(path);
            var session=new ReplaySession(log);
            long guard=30L*60*60;
            while(!session.Finished&&session.Sim.TickIndex<guard)session.Step();
            var summary=$"{System.IO.Path.GetFileName(path)} map={ReplayIO.MapName(log)} entries={log.Entries.Count} hashes={log.Hashes.Count} ticks={session.Sim.TickIndex}";
            report($"REPLAY_FILE {(session.Verified?"OK":"DIVERGED")} {summary} {session.Status}");
            if(!session.Verified)
            {
                string bundle=ReplayDiagnostics.Write(session,"replay-verify",path);
                report($"REPLAY_DIAGNOSTICS path={bundle}");
                var teams=Enumerable.Range(0,session.Sim.Teams.Length).Select(team=>$"team{team}=[{session.Sim.Teams[team].Faction} credits={session.Sim.Teams[team].Credits:F0} alive={session.Sim.MobileCount(team)}]").ToArray();
                report($"REPLAY_DIAGNOSTICS_SUMMARY divergentTick={session.DivergentTick} inputDigestOk={log.DigestOk} recordedEntries={log.Entries.Count} appliedEntries={session.AppliedEntries} {string.Join(" ",teams)}");
            }
            return session.Verified?0:1;
        }
        catch(Exception error){fail("REPLAY_FILE_FAILED "+error.Message);return 1;}
    }
}
