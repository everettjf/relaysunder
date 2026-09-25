using System.Collections.Generic;

namespace SignalFront;
public partial class Main
{
    private readonly Dictionary<string,IParticipantModel> participantProviders=new();
    private ParticipantModelRuntime? participantModels;
    private Simulation? participantModelWorld;
    private void TickParticipantModels()
    {
        if(sim.Participants==null)return;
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
