using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
public partial class Main
{
    private readonly Dictionary<int,JevDriver> participantExternalDrivers=new();
    private Simulation? participantExternalWorld;
    private string participantSessionJevKey="";
    private int participantExternalCursor;

    private void StartParticipantExternalDrivers(MatchParticipants config,string jevKey)
    {
        StopParticipantExternalDrivers();
        participantExternalWorld=sim;
        foreach(var seat in config.Players.Where(p=>p.ExternalProvider!=null))
        {
            if(seat.ExternalProvider==AgentProvider.Jev&&jevKey.Length==0)continue;
            if(seat.ExternalProvider==AgentProvider.Laya&&!LocalLayaReady())continue;
            var session=new AgentSession(sim,seat.Id);
            participantExternalDrivers.Add(seat.Id,JevDriverFactory.Create(session,
                seat.ExternalProvider==AgentProvider.Jev?jevKey:"",provider:seat.ExternalProvider!.Value));
        }
    }

    private void TickParticipantExternalDrivers()
    {
        if(participantExternalWorld!=sim||!running||replayUi.Session!=null)
        {StopParticipantExternalDrivers();return;}
        var drivers=participantExternalDrivers.OrderBy(pair=>pair.Key).Select(pair=>pair.Value).ToArray();
        foreach(var driver in drivers)driver.Tick(BattleSuspended,false);
        int pending=drivers.Count(driver=>driver.HasPending);
        for(int offset=0;offset<drivers.Length&&pending<2;offset++)
        {
            var driver=drivers[(participantExternalCursor+offset)%drivers.Length];
            if(driver.HasPending)continue;
            driver.Tick(BattleSuspended);
            if(driver.HasPending)pending++;
        }
        if(drivers.Length>0)participantExternalCursor=(participantExternalCursor+1)%drivers.Length;
    }

    private void StopParticipantExternalDrivers()
    {
        foreach(var driver in participantExternalDrivers.Values)driver.Dispose();
        participantExternalDrivers.Clear();participantExternalWorld=null;participantExternalCursor=0;
    }
}
