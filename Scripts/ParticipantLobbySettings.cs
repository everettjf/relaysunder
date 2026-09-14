namespace SignalFront;

// Init properties survive SaveGame.Options.IgnoreReadOnlyProperties. Anonymous
// get-only properties silently dropped the entire lobby configuration.
public sealed record ParticipantLobbySettings(ParticipantConfig[] Players,bool SharedAllianceVision,ParticipantMap Battlefield=ParticipantMap.Convergence);
