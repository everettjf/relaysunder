// ParticipantExternalIntegration.cs — 在场景生命周期中启动、推进和停止各席位的外部代理。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：StartParticipantExternalDrivers、TickParticipantExternalDrivers、StopParticipantExternalDrivers。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
// 本分文件负责：在场景生命周期中启动、推进和停止各席位的外部代理；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly Dictionary<int,JevDriver> participantExternalDrivers=new();
    private Simulation? participantExternalWorld;
    private string participantSessionJevKey="";
    private int participantExternalCursor;

    private void StartParticipantExternalDrivers(MatchParticipants config,string jevKey)
    {
        StopParticipantExternalDrivers();
        var requestedWorld=sim;
        if(jevKey.Length>0&&config.Players.Any(p=>p.ExternalProvider==AgentProvider.Jev)&&AiDataConsent.Require(this,"https://api.typesafe.ai/v1/systemone","battle observations and action choices",()=>{if(sim==requestedWorld&&running)StartParticipantExternalDrivers(config,jevKey);}))return;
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
