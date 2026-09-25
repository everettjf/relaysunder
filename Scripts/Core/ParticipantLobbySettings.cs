// ParticipantLobbySettings.cs — 保存大厅设置，使用可序列化的初始化属性保留配置。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：ParticipantLobbySettings。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

namespace SignalFront;

// Init properties survive SaveGame.Options.IgnoreReadOnlyProperties. Anonymous
// get-only properties silently dropped the entire lobby configuration.
public sealed record ParticipantLobbySettings(ParticipantConfig[] Players,bool SharedAllianceVision,ParticipantMap Battlefield=ParticipantMap.Convergence);
