// ParticipantModelIntegration.cs — 在游戏线程连接参与者模型运行器与当前战斗。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：TickParticipantModels、StopParticipantModels。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Collections.Generic;

namespace SignalFront;
// 本分文件负责：在游戏线程连接参与者模型运行器与当前战斗；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly Dictionary<string,IParticipantModel> participantProviders=new();
    private ParticipantModelRuntime? participantModels;
    private Simulation? participantModelWorld;
    private void TickParticipantModels()
    {
        if(!LegacyModelDiagnostics||sim.Participants==null)return;
        if(participantModelWorld!=sim)
        {
            StopParticipantModels();participantModelWorld=sim;
            participantModels=new(sim,participantProviders.Values,tacticsOptions:TacticsRequestOptions.FromArguments(Godot.OS.GetCmdlineUserArgs()));
        }
        participantModels!.Tick();
    }
    private void StopParticipantModels()
    {
        participantModels?.Dispose();participantModels=null;participantModelWorld=null;
    }
}
