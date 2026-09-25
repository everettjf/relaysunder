# C# 逐文件结构索引（2026-09-25 修复后）

覆盖 `Scripts` 下全部 469 个 C# 文件，统计已更新到本轮重构。这里是自动结构扫描，不是逐文件人工批准，也不表示没有标记的文件没有问题。原始问题见 [复审报告](CODE_STRUCTURE_REVIEW_2026-09-25.md)，实施情况见 [修复记录](CODE_STRUCTURE_REFACTOR_RESULTS.md)。

标记只表达结构事实。长行可能是文本或数据，文件大小不能单独证明职责混杂。行数包含空行、注释和辅助类型。

| 文件 | 行数 | 超过 200 字符的行数 | 结构标记 |
| --- | ---: | ---: | --- |
| [Scripts/Application/AI/AgentSession.cs](../../Scripts/Application/AI/AgentSession.cs) | 247 | 7 | 未命中上述结构标记 |
| [Scripts/Application/AI/AgentSessionCandidates.cs](../../Scripts/Application/AI/AgentSessionCandidates.cs) | 241 | 13 | 未命中上述结构标记 |
| [Scripts/Application/AI/AiRequestValidity.cs](../../Scripts/Application/AI/AiRequestValidity.cs) | 12 | 0 | 未命中上述结构标记 |
| [Scripts/Application/AI/AiScheduling.cs](../../Scripts/Application/AI/AiScheduling.cs) | 25 | 0 | 未命中上述结构标记 |
| [Scripts/Application/AI/JevDriver.cs](../../Scripts/Application/AI/JevDriver.cs) | 71 | 2 | 未命中上述结构标记 |
| [Scripts/Application/AI/KeyedDecisions.cs](../../Scripts/Application/AI/KeyedDecisions.cs) | 64 | 0 | 未命中上述结构标记 |
| [Scripts/Application/AI/LayaOpeningBook.cs](../../Scripts/Application/AI/LayaOpeningBook.cs) | 30 | 0 | 未命中上述结构标记 |
| [Scripts/Application/AI/ModelDecisionController.cs](../../Scripts/Application/AI/ModelDecisionController.cs) | 71 | 0 | 未命中上述结构标记 |
| [Scripts/Application/AI/PackedAirDecisions.cs](../../Scripts/Application/AI/PackedAirDecisions.cs) | 62 | 3 | 未命中上述结构标记 |
| [Scripts/Application/AI/ParticipantModelRuntime.cs](../../Scripts/Application/AI/ParticipantModelRuntime.cs) | 297 | 4 | 未命中上述结构标记 |
| [Scripts/Application/AI/SharedAiFacts.cs](../../Scripts/Application/AI/SharedAiFacts.cs) | 22 | 0 | 未命中上述结构标记 |
| [Scripts/Application/AI/StrategyRequestBuilder.cs](../../Scripts/Application/AI/StrategyRequestBuilder.cs) | 22 | 4 | 未命中上述结构标记 |
| [Scripts/Application/AI/TacticsRequestBuilder.cs](../../Scripts/Application/AI/TacticsRequestBuilder.cs) | 476 | 34 | 较大文件，按职责复核 |
| [Scripts/Application/AI/TacticsRequestOptions.cs](../../Scripts/Application/AI/TacticsRequestOptions.cs) | 50 | 0 | 未命中上述结构标记 |
| [Scripts/Application/Battle/BattleOrderController.cs](../../Scripts/Application/Battle/BattleOrderController.cs) | 60 | 0 | 未命中上述结构标记 |
| [Scripts/Application/Battle/BattleSession.cs](../../Scripts/Application/Battle/BattleSession.cs) | 55 | 0 | 未命中上述结构标记 |
| [Scripts/Application/Commands/BattleCommand.cs](../../Scripts/Application/Commands/BattleCommand.cs) | 36 | 0 | 未命中上述结构标记 |
| [Scripts/Application/Commands/BattleCommands.cs](../../Scripts/Application/Commands/BattleCommands.cs) | 144 | 0 | 未命中上述结构标记 |
| [Scripts/Application/Commands/CommandResult.cs](../../Scripts/Application/Commands/CommandResult.cs) | 9 | 0 | 未命中上述结构标记 |
| [Scripts/Application/Queries/BattleQueries.cs](../../Scripts/Application/Queries/BattleQueries.cs) | 27 | 4 | 未命中上述结构标记 |
| [Scripts/Application/Replay/ReplayRecorder.cs](../../Scripts/Application/Replay/ReplayRecorder.cs) | 63 | 0 | 未命中上述结构标记 |
| [Scripts/Application/Training/NavalTrainingScenario.cs](../../Scripts/Application/Training/NavalTrainingScenario.cs) | 54 | 0 | 未命中上述结构标记 |
| [Scripts/Application/Training/SiegeTrainingScenario.cs](../../Scripts/Application/Training/SiegeTrainingScenario.cs) | 28 | 0 | 未命中上述结构标记 |
| [Scripts/Application/Training/TutorialProgress.cs](../../Scripts/Application/Training/TutorialProgress.cs) | 51 | 1 | 未命中上述结构标记 |
| [Scripts/Bootstrap/ProductionStartup.cs](../../Scripts/Bootstrap/ProductionStartup.cs) | 15 | 0 | 共享 Main |
| [Scripts/Core/BattleObservation.cs](../../Scripts/Core/BattleObservation.cs) | 60 | 2 | 未命中上述结构标记 |
| [Scripts/Core/Combat.cs](../../Scripts/Core/Combat.cs) | 47 | 22 | 未命中上述结构标记 |
| [Scripts/Core/Content.cs](../../Scripts/Core/Content.cs) | 69 | 2 | 未命中上述结构标记 |
| [Scripts/Core/FactionRoster.cs](../../Scripts/Core/FactionRoster.cs) | 101 | 0 | 未命中上述结构标记 |
| [Scripts/Core/FactionVisualStyle.cs](../../Scripts/Core/FactionVisualStyle.cs) | 30 | 0 | 未命中上述结构标记 |
| [Scripts/Core/Maps.cs](../../Scripts/Core/Maps.cs) | 169 | 1 | 未命中上述结构标记 |
| [Scripts/Core/MatchParticipants.cs](../../Scripts/Core/MatchParticipants.cs) | 119 | 2 | 未命中上述结构标记 |
| [Scripts/Core/Models/AgentContracts.cs](../../Scripts/Core/Models/AgentContracts.cs) | 7 | 0 | 未命中上述结构标记 |
| [Scripts/Core/Models/JevContracts.cs](../../Scripts/Core/Models/JevContracts.cs) | 12 | 0 | 未命中上述结构标记 |
| [Scripts/Core/Models/ModelDecision.cs](../../Scripts/Core/Models/ModelDecision.cs) | 4 | 0 | 未命中上述结构标记 |
| [Scripts/Core/Models/ModelEndpointPolicy.cs](../../Scripts/Core/Models/ModelEndpointPolicy.cs) | 13 | 0 | 未命中上述结构标记 |
| [Scripts/Core/Models/ParticipantModels.cs](../../Scripts/Core/Models/ParticipantModels.cs) | 57 | 0 | 未命中上述结构标记 |
| [Scripts/Core/ParticipantLobbySettings.cs](../../Scripts/Core/ParticipantLobbySettings.cs) | 5 | 0 | 未命中上述结构标记 |
| [Scripts/Core/ParticipantProfileTransaction.cs](../../Scripts/Core/ParticipantProfileTransaction.cs) | 30 | 0 | 未命中上述结构标记 |
| [Scripts/Core/Replay/ReplayEntry.cs](../../Scripts/Core/Replay/ReplayEntry.cs) | 15 | 0 | 未命中上述结构标记 |
| [Scripts/Core/Replay/ReplayLog.cs](../../Scripts/Core/Replay/ReplayLog.cs) | 46 | 0 | 未命中上述结构标记 |
| [Scripts/Core/Selection.cs](../../Scripts/Core/Selection.cs) | 16 | 0 | 未命中上述结构标记 |
| [Scripts/Core/Snapshots/EconomySnapshot.cs](../../Scripts/Core/Snapshots/EconomySnapshot.cs) | 73 | 0 | 未命中上述结构标记 |
| [Scripts/Core/Snapshots/SavedGame.cs](../../Scripts/Core/Snapshots/SavedGame.cs) | 47 | 0 | 未命中上述结构标记 |
| [Scripts/Core/Snapshots/UnitSnapshot.cs](../../Scripts/Core/Snapshots/UnitSnapshot.cs) | 174 | 0 | 未命中上述结构标记 |
| [Scripts/Core/TranslationCatalog.cs](../../Scripts/Core/TranslationCatalog.cs) | 39 | 0 | 未命中上述结构标记 |
| [Scripts/Core/UnitAction.cs](../../Scripts/Core/UnitAction.cs) | 26 | 0 | 未命中上述结构标记 |
| [Scripts/Core/WorldAtlas.cs](../../Scripts/Core/WorldAtlas.cs) | 197 | 1 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Audits/AiRecoveryAudit.cs](../../Scripts/Diagnostics/Audits/AiRecoveryAudit.cs) | 76 | 1 | 共享 Main |
| [Scripts/Diagnostics/Audits/AirControlsFixture.cs](../../Scripts/Diagnostics/Audits/AirControlsFixture.cs) | 31 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/AircraftPerformanceAudit.cs](../../Scripts/Diagnostics/Audits/AircraftPerformanceAudit.cs) | 67 | 1 | 共享 Main |
| [Scripts/Diagnostics/Audits/AudioPriorityAudit.cs](../../Scripts/Diagnostics/Audits/AudioPriorityAudit.cs) | 70 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/AudioVisibilityAudit.cs](../../Scripts/Diagnostics/Audits/AudioVisibilityAudit.cs) | 33 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/BattleMenuAudit.cs](../../Scripts/Diagnostics/Audits/BattleMenuAudit.cs) | 68 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/BrandDataMigrationAudit.cs](../../Scripts/Diagnostics/Audits/BrandDataMigrationAudit.cs) | 29 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Audits/CameraInputAudit.cs](../../Scripts/Diagnostics/Audits/CameraInputAudit.cs) | 188 | 1 | 共享 Main |
| [Scripts/Diagnostics/Audits/CameraRenderAudit.cs](../../Scripts/Diagnostics/Audits/CameraRenderAudit.cs) | 1535 | 16 | 共享 Main；较大文件，按职责复核 |
| [Scripts/Diagnostics/Audits/CameraRenderCapture.cs](../../Scripts/Diagnostics/Audits/CameraRenderCapture.cs) | 58 | 1 | 共享 Main |
| [Scripts/Diagnostics/Audits/CameraRenderFixtures.cs](../../Scripts/Diagnostics/Audits/CameraRenderFixtures.cs) | 139 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/CoastalSpaceRenderAudit.cs](../../Scripts/Diagnostics/Audits/CoastalSpaceRenderAudit.cs) | 36 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/CompactBattleControlsAudit.cs](../../Scripts/Diagnostics/Audits/CompactBattleControlsAudit.cs) | 191 | 2 | 共享 Main |
| [Scripts/Diagnostics/Audits/DialogLayoutAudit.cs](../../Scripts/Diagnostics/Audits/DialogLayoutAudit.cs) | 89 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/EconomyProgressionAudit.cs](../../Scripts/Diagnostics/Audits/EconomyProgressionAudit.cs) | 62 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Audits/EconomyRecoverySnapshotAudit.cs](../../Scripts/Diagnostics/Audits/EconomyRecoverySnapshotAudit.cs) | 24 | 1 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Audits/EffectsAudit.cs](../../Scripts/Diagnostics/Audits/EffectsAudit.cs) | 242 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/EmbeddedCoreAlert.cs](../../Scripts/Diagnostics/Audits/EmbeddedCoreAlert.cs) | 27 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/EmbeddedEconomyGuidance.cs](../../Scripts/Diagnostics/Audits/EmbeddedEconomyGuidance.cs) | 60 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/EmbeddedMainMenu.cs](../../Scripts/Diagnostics/Audits/EmbeddedMainMenu.cs) | 111 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/EmbeddedModelProviderUI.cs](../../Scripts/Diagnostics/Audits/EmbeddedModelProviderUI.cs) | 30 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/EmbeddedPauseOverlay.cs](../../Scripts/Diagnostics/Audits/EmbeddedPauseOverlay.cs) | 50 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/EmbeddedProductionFeedback.cs](../../Scripts/Diagnostics/Audits/EmbeddedProductionFeedback.cs) | 114 | 1 | 共享 Main |
| [Scripts/Diagnostics/Audits/EmbeddedSaveUI.cs](../../Scripts/Diagnostics/Audits/EmbeddedSaveUI.cs) | 34 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/EmbeddedSuperCommandsView.cs](../../Scripts/Diagnostics/Audits/EmbeddedSuperCommandsView.cs) | 25 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/EnvironmentReview.cs](../../Scripts/Diagnostics/Audits/EnvironmentReview.cs) | 61 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/FactionAircraftAudit.cs](../../Scripts/Diagnostics/Audits/FactionAircraftAudit.cs) | 307 | 1 | 共享 Main；较大文件，按职责复核 |
| [Scripts/Diagnostics/Audits/FactionArtilleryAudit.cs](../../Scripts/Diagnostics/Audits/FactionArtilleryAudit.cs) | 157 | 1 | 共享 Main |
| [Scripts/Diagnostics/Audits/FactionHarvesterAudit.cs](../../Scripts/Diagnostics/Audits/FactionHarvesterAudit.cs) | 99 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/FactionRepairAudit.cs](../../Scripts/Diagnostics/Audits/FactionRepairAudit.cs) | 78 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/FactionTankAudit.cs](../../Scripts/Diagnostics/Audits/FactionTankAudit.cs) | 135 | 2 | 共享 Main |
| [Scripts/Diagnostics/Audits/JevAudit.cs](../../Scripts/Diagnostics/Audits/JevAudit.cs) | 80 | 5 | 共享 Main |
| [Scripts/Diagnostics/Audits/LayaBalanceAudit.cs](../../Scripts/Diagnostics/Audits/LayaBalanceAudit.cs) | 49 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Audits/LocaleAudit.cs](../../Scripts/Diagnostics/Audits/LocaleAudit.cs) | 153 | 1 | 共享 Main |
| [Scripts/Diagnostics/Audits/MapPickerAudits.cs](../../Scripts/Diagnostics/Audits/MapPickerAudits.cs) | 199 | 2 | 共享 Main |
| [Scripts/Diagnostics/Audits/MapPreviewCapture.cs](../../Scripts/Diagnostics/Audits/MapPreviewCapture.cs) | 82 | 1 | 共享 Main |
| [Scripts/Diagnostics/Audits/MusicAudit.cs](../../Scripts/Diagnostics/Audits/MusicAudit.cs) | 63 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/NativeMatchAudit.cs](../../Scripts/Diagnostics/Audits/NativeMatchAudit.cs) | 212 | 18 | 共享 Main |
| [Scripts/Diagnostics/Audits/NavalControlsAudit.cs](../../Scripts/Diagnostics/Audits/NavalControlsAudit.cs) | 50 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/NavalModelAudit.cs](../../Scripts/Diagnostics/Audits/NavalModelAudit.cs) | 50 | 2 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Audits/NavalTrainingAudit.cs](../../Scripts/Diagnostics/Audits/NavalTrainingAudit.cs) | 61 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/ParticipantKeychainAudit.cs](../../Scripts/Diagnostics/Audits/ParticipantKeychainAudit.cs) | 58 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Audits/ParticipantLiveMatchAudit.cs](../../Scripts/Diagnostics/Audits/ParticipantLiveMatchAudit.cs) | 79 | 2 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Audits/ParticipantLobbyAudit.cs](../../Scripts/Diagnostics/Audits/ParticipantLobbyAudit.cs) | 299 | 4 | 共享 Main |
| [Scripts/Diagnostics/Audits/ParticipantNativeStressAudit.cs](../../Scripts/Diagnostics/Audits/ParticipantNativeStressAudit.cs) | 118 | 9 | 共享 Main |
| [Scripts/Diagnostics/Audits/ParticipantProviderLiveAudit.cs](../../Scripts/Diagnostics/Audits/ParticipantProviderLiveAudit.cs) | 46 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Audits/ParticipantReplayAudit.cs](../../Scripts/Diagnostics/Audits/ParticipantReplayAudit.cs) | 143 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/ParticipantStressAudit.cs](../../Scripts/Diagnostics/Audits/ParticipantStressAudit.cs) | 69 | 3 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Audits/PlanetaryCombatReview.cs](../../Scripts/Diagnostics/Audits/PlanetaryCombatReview.cs) | 69 | 1 | 共享 Main |
| [Scripts/Diagnostics/Audits/Ra2ControlsAudit.cs](../../Scripts/Diagnostics/Audits/Ra2ControlsAudit.cs) | 171 | 3 | 共享 Main |
| [Scripts/Diagnostics/Audits/RecruitmentUiAudit.cs](../../Scripts/Diagnostics/Audits/RecruitmentUiAudit.cs) | 32 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/RenderAuditOptions.cs](../../Scripts/Diagnostics/Audits/RenderAuditOptions.cs) | 25 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Audits/RenderFrameReport.cs](../../Scripts/Diagnostics/Audits/RenderFrameReport.cs) | 96 | 13 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Audits/ReplayAudit.cs](../../Scripts/Diagnostics/Audits/ReplayAudit.cs) | 372 | 1 | 共享 Main；较大文件，按职责复核 |
| [Scripts/Diagnostics/Audits/ResizeLayoutAudit.cs](../../Scripts/Diagnostics/Audits/ResizeLayoutAudit.cs) | 144 | 1 | 共享 Main |
| [Scripts/Diagnostics/Audits/ResourceReview.cs](../../Scripts/Diagnostics/Audits/ResourceReview.cs) | 34 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/ReviewInterfaceAudit.cs](../../Scripts/Diagnostics/Audits/ReviewInterfaceAudit.cs) | 96 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/RotationRenderAudit.cs](../../Scripts/Diagnostics/Audits/RotationRenderAudit.cs) | 99 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/SaveRecoveryUiAudit.cs](../../Scripts/Diagnostics/Audits/SaveRecoveryUiAudit.cs) | 27 | 1 | 共享 Main |
| [Scripts/Diagnostics/Audits/SessionTransitionAudit.cs](../../Scripts/Diagnostics/Audits/SessionTransitionAudit.cs) | 44 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/StrikeAirAudit.cs](../../Scripts/Diagnostics/Audits/StrikeAirAudit.cs) | 163 | 3 | 共享 Main |
| [Scripts/Diagnostics/Audits/SuperweaponAudit.cs](../../Scripts/Diagnostics/Audits/SuperweaponAudit.cs) | 333 | 4 | 共享 Main；较大文件，按职责复核 |
| [Scripts/Diagnostics/Audits/TerrainAudit.cs](../../Scripts/Diagnostics/Audits/TerrainAudit.cs) | 378 | 1 | 共享 Main；较大文件，按职责复核 |
| [Scripts/Diagnostics/Audits/TerrainRouteAudit.cs](../../Scripts/Diagnostics/Audits/TerrainRouteAudit.cs) | 95 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Audits/ThreeFactionUIAudit.cs](../../Scripts/Diagnostics/Audits/ThreeFactionUIAudit.cs) | 126 | 1 | 共享 Main |
| [Scripts/Diagnostics/Audits/TutorialFlowAudit.cs](../../Scripts/Diagnostics/Audits/TutorialFlowAudit.cs) | 73 | 5 | 共享 Main |
| [Scripts/Diagnostics/Audits/TutorialModeAudit.cs](../../Scripts/Diagnostics/Audits/TutorialModeAudit.cs) | 47 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/UiCapture.cs](../../Scripts/Diagnostics/Audits/UiCapture.cs) | 119 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/UiGlyphAudit.cs](../../Scripts/Diagnostics/Audits/UiGlyphAudit.cs) | 123 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/UiLayoutAudit.cs](../../Scripts/Diagnostics/Audits/UiLayoutAudit.cs) | 587 | 6 | 共享 Main；较大文件，按职责复核 |
| [Scripts/Diagnostics/Audits/UnitPresenceReview.cs](../../Scripts/Diagnostics/Audits/UnitPresenceReview.cs) | 71 | 1 | 共享 Main |
| [Scripts/Diagnostics/Audits/VisualReadabilityReview.cs](../../Scripts/Diagnostics/Audits/VisualReadabilityReview.cs) | 124 | 0 | 共享 Main |
| [Scripts/Diagnostics/Audits/WorldAtlasAudit.cs](../../Scripts/Diagnostics/Audits/WorldAtlasAudit.cs) | 113 | 2 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Audits/WorldAtlasUiAudit.cs](../../Scripts/Diagnostics/Audits/WorldAtlasUiAudit.cs) | 68 | 1 | 共享 Main |
| [Scripts/Diagnostics/Benchmarks/AiBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/AiBenchmark.cs) | 317 | 12 | 较大文件，按职责复核 |
| [Scripts/Diagnostics/Benchmarks/AiCancellationBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/AiCancellationBenchmark.cs) | 37 | 2 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Benchmarks/AiSupportBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/AiSupportBenchmark.cs) | 118 | 5 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Benchmarks/AirCohortBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/AirCohortBenchmark.cs) | 63 | 3 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Benchmarks/CombinedArmsPlayer.cs](../../Scripts/Diagnostics/Benchmarks/CombinedArmsPlayer.cs) | 101 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Benchmarks/CounterBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/CounterBenchmark.cs) | 105 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Benchmarks/LiveAirBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/LiveAirBenchmark.cs) | 96 | 5 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Benchmarks/MiningBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/MiningBenchmark.cs) | 51 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Benchmarks/PlaytestSuite.cs](../../Scripts/Diagnostics/Benchmarks/PlaytestSuite.cs) | 399 | 4 | 较大文件，按职责复核 |
| [Scripts/Diagnostics/Benchmarks/ReplayBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/ReplayBenchmark.cs) | 57 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Benchmarks/RoutingBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/RoutingBenchmark.cs) | 251 | 2 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Benchmarks/SkirmishBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/SkirmishBenchmark.cs) | 251 | 4 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Benchmarks/SwarmBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/SwarmBenchmark.cs) | 93 | 3 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Benchmarks/UnitDrawBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/UnitDrawBenchmark.cs) | 92 | 0 | 共享 Main |
| [Scripts/Diagnostics/DiagnosticHost.cs](../../Scripts/Diagnostics/DiagnosticHost.cs) | 16 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/StartupDiagnostics.cs](../../Scripts/Diagnostics/StartupDiagnostics.cs) | 190 | 6 | 共享 Main |
| [Scripts/Diagnostics/Tests/AirDefensePlacementTests.cs](../../Scripts/Diagnostics/Tests/AirDefensePlacementTests.cs) | 24 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/AirFormationTests.cs](../../Scripts/Diagnostics/Tests/AirFormationTests.cs) | 86 | 3 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/AirWarfareTests.cs](../../Scripts/Diagnostics/Tests/AirWarfareTests.cs) | 96 | 1 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ArtilleryRallyTests.cs](../../Scripts/Diagnostics/Tests/ArtilleryRallyTests.cs) | 35 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ArtilleryTargetingTests.cs](../../Scripts/Diagnostics/Tests/ArtilleryTargetingTests.cs) | 28 | 1 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/BattleCommandTests.cs](../../Scripts/Diagnostics/Tests/BattleCommandTests.cs) | 106 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/BattleOrderControllerTests.cs](../../Scripts/Diagnostics/Tests/BattleOrderControllerTests.cs) | 42 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/BattleSessionTests.cs](../../Scripts/Diagnostics/Tests/BattleSessionTests.cs) | 50 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/BlackoutPowerTests.cs](../../Scripts/Diagnostics/Tests/BlackoutPowerTests.cs) | 34 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/BlockedAdvanceTests.cs](../../Scripts/Diagnostics/Tests/BlockedAdvanceTests.cs) | 38 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/BuildingApproachTests.cs](../../Scripts/Diagnostics/Tests/BuildingApproachTests.cs) | 30 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/BuildingClearanceTests.cs](../../Scripts/Diagnostics/Tests/BuildingClearanceTests.cs) | 31 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ChronoFieldTests.cs](../../Scripts/Diagnostics/Tests/ChronoFieldTests.cs) | 203 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/CoastalBuildSpaceTests.cs](../../Scripts/Diagnostics/Tests/CoastalBuildSpaceTests.cs) | 39 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/CombatLayerTests.cs](../../Scripts/Diagnostics/Tests/CombatLayerTests.cs) | 44 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ComponentBoundaryTests.cs](../../Scripts/Diagnostics/Tests/ComponentBoundaryTests.cs) | 42 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ComputerAirDefenseBudgetTests.cs](../../Scripts/Diagnostics/Tests/ComputerAirDefenseBudgetTests.cs) | 27 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ComputerBaseDefenseTests.cs](../../Scripts/Diagnostics/Tests/ComputerBaseDefenseTests.cs) | 35 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ComputerMedicalSupportTests.cs](../../Scripts/Diagnostics/Tests/ComputerMedicalSupportTests.cs) | 39 | 2 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ComputerMiningTests.cs](../../Scripts/Diagnostics/Tests/ComputerMiningTests.cs) | 27 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ComputerMissileDefenseTests.cs](../../Scripts/Diagnostics/Tests/ComputerMissileDefenseTests.cs) | 39 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ComputerMissileTests.cs](../../Scripts/Diagnostics/Tests/ComputerMissileTests.cs) | 45 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ComputerNavyTests.cs](../../Scripts/Diagnostics/Tests/ComputerNavyTests.cs) | 71 | 3 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ComputerSupportTests.cs](../../Scripts/Diagnostics/Tests/ComputerSupportTests.cs) | 107 | 2 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ComputerTechnologyBudgetTests.cs](../../Scripts/Diagnostics/Tests/ComputerTechnologyBudgetTests.cs) | 39 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/CoreAlertTests.cs](../../Scripts/Diagnostics/Tests/CoreAlertTests.cs) | 24 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/CruiseMissileTests.cs](../../Scripts/Diagnostics/Tests/CruiseMissileTests.cs) | 41 | 1 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/DefenseCoverageTests.cs](../../Scripts/Diagnostics/Tests/DefenseCoverageTests.cs) | 41 | 1 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/DefenseGuidanceTests.cs](../../Scripts/Diagnostics/Tests/DefenseGuidanceTests.cs) | 39 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/DroneServiceTests.cs](../../Scripts/Diagnostics/Tests/DroneServiceTests.cs) | 93 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ExhaustedEconomyTests.cs](../../Scripts/Diagnostics/Tests/ExhaustedEconomyTests.cs) | 36 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ExpandedMapTests.cs](../../Scripts/Diagnostics/Tests/ExpandedMapTests.cs) | 50 | 1 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ExpansionRecoveryTests.cs](../../Scripts/Diagnostics/Tests/ExpansionRecoveryTests.cs) | 59 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/GroundRecoveryTests.cs](../../Scripts/Diagnostics/Tests/GroundRecoveryTests.cs) | 37 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/GroundRelayMissionTests.cs](../../Scripts/Diagnostics/Tests/GroundRelayMissionTests.cs) | 55 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/GroundStandingOrdersTests.cs](../../Scripts/Diagnostics/Tests/GroundStandingOrdersTests.cs) | 75 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/HierarchicalPathTests.cs](../../Scripts/Diagnostics/Tests/HierarchicalPathTests.cs) | 83 | 1 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/HornetTests.cs](../../Scripts/Diagnostics/Tests/HornetTests.cs) | 47 | 2 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/HybridAiTests.cs](../../Scripts/Diagnostics/Tests/HybridAiTests.cs) | 101 | 4 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/InterceptorTests.cs](../../Scripts/Diagnostics/Tests/InterceptorTests.cs) | 56 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/JevTests.cs](../../Scripts/Diagnostics/Tests/JevTests.cs) | 331 | 6 | 较大文件，按职责复核 |
| [Scripts/Diagnostics/Tests/LargeMapTests.cs](../../Scripts/Diagnostics/Tests/LargeMapTests.cs) | 103 | 2 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/LocalizationTests.cs](../../Scripts/Diagnostics/Tests/LocalizationTests.cs) | 82 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/MatchParticipantsTests.cs](../../Scripts/Diagnostics/Tests/MatchParticipantsTests.cs) | 66 | 1 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/MiningProductionTests.cs](../../Scripts/Diagnostics/Tests/MiningProductionTests.cs) | 60 | 2 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/MiningTrafficTests.cs](../../Scripts/Diagnostics/Tests/MiningTrafficTests.cs) | 61 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/MissileDefenseTests.cs](../../Scripts/Diagnostics/Tests/MissileDefenseTests.cs) | 36 | 1 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/MissileStandingOrdersTests.cs](../../Scripts/Diagnostics/Tests/MissileStandingOrdersTests.cs) | 31 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ModelDecisionControllerTests.cs](../../Scripts/Diagnostics/Tests/ModelDecisionControllerTests.cs) | 53 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ModelMiningRecoveryTests.cs](../../Scripts/Diagnostics/Tests/ModelMiningRecoveryTests.cs) | 36 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ModelProviderTests.cs](../../Scripts/Diagnostics/Tests/ModelProviderTests.cs) | 214 | 6 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ModernFactionTests.cs](../../Scripts/Diagnostics/Tests/ModernFactionTests.cs) | 34 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/NavalRepairTests.cs](../../Scripts/Diagnostics/Tests/NavalRepairTests.cs) | 25 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/NavalTests.cs](../../Scripts/Diagnostics/Tests/NavalTests.cs) | 55 | 2 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/OreGradeTests.cs](../../Scripts/Diagnostics/Tests/OreGradeTests.cs) | 45 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ParticipantLayoutTests.cs](../../Scripts/Diagnostics/Tests/ParticipantLayoutTests.cs) | 54 | 3 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ParticipantModelTests.cs](../../Scripts/Diagnostics/Tests/ParticipantModelTests.cs) | 156 | 9 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ParticipantProfileTransactionTests.cs](../../Scripts/Diagnostics/Tests/ParticipantProfileTransactionTests.cs) | 49 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ParticipantReplayTests.cs](../../Scripts/Diagnostics/Tests/ParticipantReplayTests.cs) | 147 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ParticipantSimulationTests.cs](../../Scripts/Diagnostics/Tests/ParticipantSimulationTests.cs) | 296 | 10 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/PathBurstTests.cs](../../Scripts/Diagnostics/Tests/PathBurstTests.cs) | 69 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/PathShapeTests.cs](../../Scripts/Diagnostics/Tests/PathShapeTests.cs) | 86 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/PhotonArrayTests.cs](../../Scripts/Diagnostics/Tests/PhotonArrayTests.cs) | 57 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/PhotonCooperationTests.cs](../../Scripts/Diagnostics/Tests/PhotonCooperationTests.cs) | 27 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/PlateauAuthoringTests.cs](../../Scripts/Diagnostics/Tests/PlateauAuthoringTests.cs) | 99 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/PlateauTests.cs](../../Scripts/Diagnostics/Tests/PlateauTests.cs) | 81 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/PlayerBaseDefenseTests.cs](../../Scripts/Diagnostics/Tests/PlayerBaseDefenseTests.cs) | 28 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/PreviewTerrainTests.cs](../../Scripts/Diagnostics/Tests/PreviewTerrainTests.cs) | 55 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ProductionRallyTests.cs](../../Scripts/Diagnostics/Tests/ProductionRallyTests.cs) | 26 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/QueueOrderTests.cs](../../Scripts/Diagnostics/Tests/QueueOrderTests.cs) | 70 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/RefineryRallyTests.cs](../../Scripts/Diagnostics/Tests/RefineryRallyTests.cs) | 34 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/RelayRecoveryBudgetTests.cs](../../Scripts/Diagnostics/Tests/RelayRecoveryBudgetTests.cs) | 43 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/RepairLinkTests.cs](../../Scripts/Diagnostics/Tests/RepairLinkTests.cs) | 112 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/RepairStandingOrdersTests.cs](../../Scripts/Diagnostics/Tests/RepairStandingOrdersTests.cs) | 56 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ReplayDiffTests.cs](../../Scripts/Diagnostics/Tests/ReplayDiffTests.cs) | 72 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ReplayFileTests.cs](../../Scripts/Diagnostics/Tests/ReplayFileTests.cs) | 141 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ReplayTests.cs](../../Scripts/Diagnostics/Tests/ReplayTests.cs) | 61 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ResourceSetupTests.cs](../../Scripts/Diagnostics/Tests/ResourceSetupTests.cs) | 29 | 2 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/SaveBackupTests.cs](../../Scripts/Diagnostics/Tests/SaveBackupTests.cs) | 54 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ScoutStandingOrdersTests.cs](../../Scripts/Diagnostics/Tests/ScoutStandingOrdersTests.cs) | 51 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/ShellEvasionTests.cs](../../Scripts/Diagnostics/Tests/ShellEvasionTests.cs) | 127 | 1 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/SignalSuperweaponTests.cs](../../Scripts/Diagnostics/Tests/SignalSuperweaponTests.cs) | 44 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/SignalSuppressionTests.cs](../../Scripts/Diagnostics/Tests/SignalSuppressionTests.cs) | 144 | 5 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/SkirmishCompareTests.cs](../../Scripts/Diagnostics/Tests/SkirmishCompareTests.cs) | 71 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/SnapshotIsolationTests.cs](../../Scripts/Diagnostics/Tests/SnapshotIsolationTests.cs) | 61 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/StrikeAircraftTests.cs](../../Scripts/Diagnostics/Tests/StrikeAircraftTests.cs) | 246 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/SuperweaponTests.cs](../../Scripts/Diagnostics/Tests/SuperweaponTests.cs) | 171 | 2 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/SwarmProductionTests.cs](../../Scripts/Diagnostics/Tests/SwarmProductionTests.cs) | 34 | 2 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/Tests.cs](../../Scripts/Diagnostics/Tests/Tests.cs) | 693 | 50 | 较大文件，按职责复核 |
| [Scripts/Diagnostics/Tests/TrainingScenarioTests.cs](../../Scripts/Diagnostics/Tests/TrainingScenarioTests.cs) | 25 | 0 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/UnitPresenceTests.cs](../../Scripts/Diagnostics/Tests/UnitPresenceTests.cs) | 75 | 3 | 未命中上述结构标记 |
| [Scripts/Diagnostics/Tests/WarheadTests.cs](../../Scripts/Diagnostics/Tests/WarheadTests.cs) | 145 | 0 | 未命中上述结构标记 |
| [Scripts/Infrastructure/Agents/AgentHttpServer.cs](../../Scripts/Infrastructure/Agents/AgentHttpServer.cs) | 98 | 1 | 未命中上述结构标记 |
| [Scripts/Infrastructure/Models/JevClient.cs](../../Scripts/Infrastructure/Models/JevClient.cs) | 59 | 4 | 未命中上述结构标记 |
| [Scripts/Infrastructure/Models/JevDriverFactory.cs](../../Scripts/Infrastructure/Models/JevDriverFactory.cs) | 10 | 0 | 未命中上述结构标记 |
| [Scripts/Infrastructure/Models/ModelCredentialStore.cs](../../Scripts/Infrastructure/Models/ModelCredentialStore.cs) | 77 | 1 | 未命中上述结构标记 |
| [Scripts/Infrastructure/Models/ModelProvider.cs](../../Scripts/Infrastructure/Models/ModelProvider.cs) | 45 | 0 | 未命中上述结构标记 |
| [Scripts/Infrastructure/Models/OllamaBrain.cs](../../Scripts/Infrastructure/Models/OllamaBrain.cs) | 112 | 3 | 未命中上述结构标记 |
| [Scripts/Infrastructure/Models/ParticipantModelClient.cs](../../Scripts/Infrastructure/Models/ParticipantModelClient.cs) | 105 | 1 | 未命中上述结构标记 |
| [Scripts/Infrastructure/Persistence/BrandDataMigration.cs](../../Scripts/Infrastructure/Persistence/BrandDataMigration.cs) | 49 | 0 | 未命中上述结构标记 |
| [Scripts/Infrastructure/Persistence/SaveGame.cs](../../Scripts/Infrastructure/Persistence/SaveGame.cs) | 92 | 0 | 未命中上述结构标记 |
| [Scripts/Infrastructure/Persistence/SavedGameCodec.cs](../../Scripts/Infrastructure/Persistence/SavedGameCodec.cs) | 57 | 0 | 未命中上述结构标记 |
| [Scripts/Infrastructure/Persistence/SavedGameValidator.cs](../../Scripts/Infrastructure/Persistence/SavedGameValidator.cs) | 326 | 0 | 较大文件，按职责复核 |
| [Scripts/Infrastructure/Replay/ReplayComparisonIO.cs](../../Scripts/Infrastructure/Replay/ReplayComparisonIO.cs) | 33 | 0 | 未命中上述结构标记 |
| [Scripts/Infrastructure/Replay/ReplayDiffIO.cs](../../Scripts/Infrastructure/Replay/ReplayDiffIO.cs) | 42 | 0 | 未命中上述结构标记 |
| [Scripts/Infrastructure/Replay/ReplayIO.cs](../../Scripts/Infrastructure/Replay/ReplayIO.cs) | 83 | 0 | 未命中上述结构标记 |
| [Scripts/Infrastructure/Replay/ReplayStorage.cs](../../Scripts/Infrastructure/Replay/ReplayStorage.cs) | 167 | 1 | 未命中上述结构标记 |
| [Scripts/Main.cs](../../Scripts/Main.cs) | 607 | 6 | 共享 Main；较大文件，按职责复核 |
| [Scripts/Presentation/Audio/AudioFeedback.cs](../../Scripts/Presentation/Audio/AudioFeedback.cs) | 328 | 5 | 共享 Main；较大文件，按职责复核 |
| [Scripts/Presentation/Audio/AudioShutdown.cs](../../Scripts/Presentation/Audio/AudioShutdown.cs) | 37 | 0 | 共享 Main |
| [Scripts/Presentation/Audio/BackgroundMusic.cs](../../Scripts/Presentation/Audio/BackgroundMusic.cs) | 14 | 0 | 共享 Main |
| [Scripts/Presentation/Audio/BattleMusic.cs](../../Scripts/Presentation/Audio/BattleMusic.cs) | 60 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Battle/BattleHud.cs](../../Scripts/Presentation/Battle/BattleHud.cs) | 24 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Battle/Commands/BattleOrders.cs](../../Scripts/Presentation/Battle/Commands/BattleOrders.cs) | 40 | 1 | 共享 Main |
| [Scripts/Presentation/Battle/Commands/BuildingPicking.cs](../../Scripts/Presentation/Battle/Commands/BuildingPicking.cs) | 128 | 1 | 共享 Main |
| [Scripts/Presentation/Battle/Commands/CommandFeedback.cs](../../Scripts/Presentation/Battle/Commands/CommandFeedback.cs) | 47 | 1 | 共享 Main |
| [Scripts/Presentation/Battle/Commands/SelectionFeedback.cs](../../Scripts/Presentation/Battle/Commands/SelectionFeedback.cs) | 35 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Commands/SuperCommandsView.cs](../../Scripts/Presentation/Battle/Commands/SuperCommandsView.cs) | 37 | 1 | 共享 Main |
| [Scripts/Presentation/Battle/Commands/TransportUI.cs](../../Scripts/Presentation/Battle/Commands/TransportUI.cs) | 83 | 1 | 共享 Main |
| [Scripts/Presentation/Battle/Dialogs/DebriefUI.cs](../../Scripts/Presentation/Battle/Dialogs/DebriefUI.cs) | 73 | 3 | 共享 Main |
| [Scripts/Presentation/Battle/Dialogs/DialogPresentation.cs](../../Scripts/Presentation/Battle/Dialogs/DialogPresentation.cs) | 41 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Dialogs/FieldManual.cs](../../Scripts/Presentation/Battle/Dialogs/FieldManual.cs) | 48 | 1 | 共享 Main |
| [Scripts/Presentation/Battle/Dialogs/FieldManualContent.cs](../../Scripts/Presentation/Battle/Dialogs/FieldManualContent.cs) | 153 | 43 | 未命中上述结构标记 |
| [Scripts/Presentation/Battle/Dialogs/FocusPause.cs](../../Scripts/Presentation/Battle/Dialogs/FocusPause.cs) | 40 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Dialogs/InterfaceTheme.cs](../../Scripts/Presentation/Battle/Dialogs/InterfaceTheme.cs) | 142 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Dialogs/PauseOverlay.cs](../../Scripts/Presentation/Battle/Dialogs/PauseOverlay.cs) | 25 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Dialogs/SaveUI.cs](../../Scripts/Presentation/Battle/Dialogs/SaveUI.cs) | 125 | 3 | 共享 Main |
| [Scripts/Presentation/Battle/Dialogs/UnitEncyclopedia.cs](../../Scripts/Presentation/Battle/Dialogs/UnitEncyclopedia.cs) | 84 | 1 | 共享 Main |
| [Scripts/Presentation/Battle/Dialogs/WindowModeTransition.cs](../../Scripts/Presentation/Battle/Dialogs/WindowModeTransition.cs) | 58 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Economy/BuildingGuidance.cs](../../Scripts/Presentation/Battle/Economy/BuildingGuidance.cs) | 18 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Economy/BuildingStatus.cs](../../Scripts/Presentation/Battle/Economy/BuildingStatus.cs) | 15 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Economy/EconomyGuidance.cs](../../Scripts/Presentation/Battle/Economy/EconomyGuidance.cs) | 35 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Economy/EconomyUI.cs](../../Scripts/Presentation/Battle/Economy/EconomyUI.cs) | 395 | 23 | 共享 Main；较大文件，按职责复核 |
| [Scripts/Presentation/Battle/Economy/PlacementHintView.cs](../../Scripts/Presentation/Battle/Economy/PlacementHintView.cs) | 41 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Economy/ProductionFeedback.cs](../../Scripts/Presentation/Battle/Economy/ProductionFeedback.cs) | 26 | 1 | 共享 Main |
| [Scripts/Presentation/Battle/Economy/ProductionOverview.cs](../../Scripts/Presentation/Battle/Economy/ProductionOverview.cs) | 36 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Participants/AiMonitor.cs](../../Scripts/Presentation/Battle/Participants/AiMonitor.cs) | 83 | 6 | 共享 Main |
| [Scripts/Presentation/Battle/Participants/JevUI.cs](../../Scripts/Presentation/Battle/Participants/JevUI.cs) | 172 | 9 | 共享 Main |
| [Scripts/Presentation/Battle/Participants/ParticipantExternalIntegration.cs](../../Scripts/Presentation/Battle/Participants/ParticipantExternalIntegration.cs) | 48 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Participants/ParticipantModelIntegration.cs](../../Scripts/Presentation/Battle/Participants/ParticipantModelIntegration.cs) | 23 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Participants/ParticipantMonitor.cs](../../Scripts/Presentation/Battle/Participants/ParticipantMonitor.cs) | 63 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Participants/ParticipantView.cs](../../Scripts/Presentation/Battle/Participants/ParticipantView.cs) | 89 | 3 | 共享 Main |
| [Scripts/Presentation/Battle/Powers/AbilityPanel.cs](../../Scripts/Presentation/Battle/Powers/AbilityPanel.cs) | 54 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Powers/FactionsView.cs](../../Scripts/Presentation/Battle/Powers/FactionsView.cs) | 66 | 2 | 共享 Main |
| [Scripts/Presentation/Battle/Powers/SignalSuperweaponView.cs](../../Scripts/Presentation/Battle/Powers/SignalSuperweaponView.cs) | 33 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Powers/StormUI.cs](../../Scripts/Presentation/Battle/Powers/StormUI.cs) | 186 | 4 | 共享 Main |
| [Scripts/Presentation/Battle/Powers/SuperweaponPowersUI.cs](../../Scripts/Presentation/Battle/Powers/SuperweaponPowersUI.cs) | 165 | 2 | 共享 Main |
| [Scripts/Presentation/Battle/Powers/WarheadUI.cs](../../Scripts/Presentation/Battle/Powers/WarheadUI.cs) | 153 | 1 | 共享 Main |
| [Scripts/Presentation/Battle/Sidebar/BattleSidebar.cs](../../Scripts/Presentation/Battle/Sidebar/BattleSidebar.cs) | 72 | 1 | 共享 Main |
| [Scripts/Presentation/Battle/Sidebar/CoreAlert.cs](../../Scripts/Presentation/Battle/Sidebar/CoreAlert.cs) | 62 | 1 | 共享 Main |
| [Scripts/Presentation/Battle/Sidebar/ResponsiveLayout.cs](../../Scripts/Presentation/Battle/Sidebar/ResponsiveLayout.cs) | 71 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/Sidebar/SidebarDesign.cs](../../Scripts/Presentation/Battle/Sidebar/SidebarDesign.cs) | 158 | 5 | 共享 Main |
| [Scripts/Presentation/Battle/World/AirWarfareView.cs](../../Scripts/Presentation/Battle/World/AirWarfareView.cs) | 133 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/World/DefenseCoverageView.cs](../../Scripts/Presentation/Battle/World/DefenseCoverageView.cs) | 58 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/World/DestructionFeedbackView.cs](../../Scripts/Presentation/Battle/World/DestructionFeedbackView.cs) | 51 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/World/InterceptorView.cs](../../Scripts/Presentation/Battle/World/InterceptorView.cs) | 19 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/World/MissileDefenseView.cs](../../Scripts/Presentation/Battle/World/MissileDefenseView.cs) | 15 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/World/NavalMovementView.cs](../../Scripts/Presentation/Battle/World/NavalMovementView.cs) | 194 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/World/RelayView.cs](../../Scripts/Presentation/Battle/World/RelayView.cs) | 62 | 1 | 共享 Main |
| [Scripts/Presentation/Battle/World/SiegeView.cs](../../Scripts/Presentation/Battle/World/SiegeView.cs) | 43 | 0 | 共享 Main |
| [Scripts/Presentation/Battle/World/VisionView.cs](../../Scripts/Presentation/Battle/World/VisionView.cs) | 196 | 3 | 共享 Main |
| [Scripts/Presentation/Camera/BattleCameraTransform.cs](../../Scripts/Presentation/Camera/BattleCameraTransform.cs) | 37 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Capture/CaptureState.cs](../../Scripts/Presentation/Capture/CaptureState.cs) | 6 | 0 | 共享 Main |
| [Scripts/Presentation/Input/BattleCamera.cs](../../Scripts/Presentation/Input/BattleCamera.cs) | 182 | 0 | 共享 Main |
| [Scripts/Presentation/Input/BattleSelection.cs](../../Scripts/Presentation/Input/BattleSelection.cs) | 14 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Input/ControlGroups.cs](../../Scripts/Presentation/Input/ControlGroups.cs) | 31 | 0 | 共享 Main |
| [Scripts/Presentation/Input/MainInput.cs](../../Scripts/Presentation/Input/MainInput.cs) | 232 | 0 | 共享 Main |
| [Scripts/Presentation/Input/Ra2Controls.cs](../../Scripts/Presentation/Input/Ra2Controls.cs) | 145 | 0 | 共享 Main |
| [Scripts/Presentation/Lobby/MainMenu.cs](../../Scripts/Presentation/Lobby/MainMenu.cs) | 226 | 3 | 共享 Main |
| [Scripts/Presentation/Lobby/MapPicker.cs](../../Scripts/Presentation/Lobby/MapPicker.cs) | 182 | 0 | 共享 Main |
| [Scripts/Presentation/Lobby/MapScenicPreviews.cs](../../Scripts/Presentation/Lobby/MapScenicPreviews.cs) | 17 | 0 | 共享 Main |
| [Scripts/Presentation/Lobby/MatchSetupOptions.cs](../../Scripts/Presentation/Lobby/MatchSetupOptions.cs) | 23 | 0 | 共享 Main |
| [Scripts/Presentation/Lobby/MenuBackdrop.cs](../../Scripts/Presentation/Lobby/MenuBackdrop.cs) | 16 | 0 | 共享 Main |
| [Scripts/Presentation/Lobby/ModelProviderUI.cs](../../Scripts/Presentation/Lobby/ModelProviderUI.cs) | 72 | 1 | 共享 Main |
| [Scripts/Presentation/Lobby/ParticipantBudgetsUI.cs](../../Scripts/Presentation/Lobby/ParticipantBudgetsUI.cs) | 60 | 2 | 共享 Main |
| [Scripts/Presentation/Lobby/ParticipantLanguage.cs](../../Scripts/Presentation/Lobby/ParticipantLanguage.cs) | 39 | 0 | 共享 Main |
| [Scripts/Presentation/Lobby/ParticipantLobby.cs](../../Scripts/Presentation/Lobby/ParticipantLobby.cs) | 247 | 4 | 共享 Main |
| [Scripts/Presentation/Lobby/ParticipantPlacementUI.cs](../../Scripts/Presentation/Lobby/ParticipantPlacementUI.cs) | 62 | 1 | 共享 Main |
| [Scripts/Presentation/Lobby/ParticipantProfilesUI.cs](../../Scripts/Presentation/Lobby/ParticipantProfilesUI.cs) | 239 | 5 | 共享 Main |
| [Scripts/Presentation/Lobby/ParticipantSpawnPreview.cs](../../Scripts/Presentation/Lobby/ParticipantSpawnPreview.cs) | 56 | 1 | 未命中上述结构标记 |
| [Scripts/Presentation/Lobby/SessionSettings.cs](../../Scripts/Presentation/Lobby/SessionSettings.cs) | 70 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/AegisDrawing.cs](../../Scripts/Presentation/Rendering/AegisDrawing.cs) | 35 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/ArmoredVehicleDrawing.cs](../../Scripts/Presentation/Rendering/ArmoredVehicleDrawing.cs) | 177 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/BattleRenderAdapter.cs](../../Scripts/Presentation/Rendering/BattleRenderAdapter.cs) | 30 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/BattleRenderer.cs](../../Scripts/Presentation/Rendering/BattleRenderer.cs) | 114 | 2 | 未命中上述结构标记 |
| [Scripts/Presentation/Rendering/BattleTerrain.cs](../../Scripts/Presentation/Rendering/BattleTerrain.cs) | 381 | 0 | 共享 Main；较大文件，按职责复核 |
| [Scripts/Presentation/Rendering/CoastPresentation.cs](../../Scripts/Presentation/Rendering/CoastPresentation.cs) | 74 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/ConstructionDrawing.cs](../../Scripts/Presentation/Rendering/ConstructionDrawing.cs) | 27 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/CruiseMissileDrawing.cs](../../Scripts/Presentation/Rendering/CruiseMissileDrawing.cs) | 29 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/DefenseTurretDrawing.cs](../../Scripts/Presentation/Rendering/DefenseTurretDrawing.cs) | 91 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/DirectionalAtlas.cs](../../Scripts/Presentation/Rendering/DirectionalAtlas.cs) | 34 | 1 | 未命中上述结构标记 |
| [Scripts/Presentation/Rendering/DroneBodyCache.cs](../../Scripts/Presentation/Rendering/DroneBodyCache.cs) | 88 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/EffectGround.cs](../../Scripts/Presentation/Rendering/EffectGround.cs) | 101 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/EnvironmentArt.cs](../../Scripts/Presentation/Rendering/EnvironmentArt.cs) | 252 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/FactionAircraftAtlas.cs](../../Scripts/Presentation/Rendering/FactionAircraftAtlas.cs) | 148 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/FactionArt.cs](../../Scripts/Presentation/Rendering/FactionArt.cs) | 41 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/FactionArtilleryAtlas.cs](../../Scripts/Presentation/Rendering/FactionArtilleryAtlas.cs) | 77 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/FactionHarvesterAtlas.cs](../../Scripts/Presentation/Rendering/FactionHarvesterAtlas.cs) | 86 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/FactionRepairAtlas.cs](../../Scripts/Presentation/Rendering/FactionRepairAtlas.cs) | 66 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/FactionTankAtlas.cs](../../Scripts/Presentation/Rendering/FactionTankAtlas.cs) | 77 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/HealthOverlays.cs](../../Scripts/Presentation/Rendering/HealthOverlays.cs) | 30 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/InfantryDrawing.cs](../../Scripts/Presentation/Rendering/InfantryDrawing.cs) | 144 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/LandscapeRenderer.cs](../../Scripts/Presentation/Rendering/LandscapeRenderer.cs) | 133 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/OrderPathDrawing.cs](../../Scripts/Presentation/Rendering/OrderPathDrawing.cs) | 83 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/OreDrawing.cs](../../Scripts/Presentation/Rendering/OreDrawing.cs) | 83 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/ParticipantMarkers.cs](../../Scripts/Presentation/Rendering/ParticipantMarkers.cs) | 50 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/ProjectedQuadDrawing.cs](../../Scripts/Presentation/Rendering/ProjectedQuadDrawing.cs) | 19 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/SelectionMarkers.cs](../../Scripts/Presentation/Rendering/SelectionMarkers.cs) | 16 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/SentinelDrawing.cs](../../Scripts/Presentation/Rendering/SentinelDrawing.cs) | 82 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/ShipyardDrawing.cs](../../Scripts/Presentation/Rendering/ShipyardDrawing.cs) | 85 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/SiegeCrawlerDrawing.cs](../../Scripts/Presentation/Rendering/SiegeCrawlerDrawing.cs) | 65 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/SiegeProjectileDrawing.cs](../../Scripts/Presentation/Rendering/SiegeProjectileDrawing.cs) | 31 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/TacticalBackdrop.cs](../../Scripts/Presentation/Rendering/TacticalBackdrop.cs) | 22 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/TankPoseCache.cs](../../Scripts/Presentation/Rendering/TankPoseCache.cs) | 84 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/TerrainGeometryCache.cs](../../Scripts/Presentation/Rendering/TerrainGeometryCache.cs) | 375 | 1 | 较大文件，按职责复核 |
| [Scripts/Presentation/Rendering/UtilityVehicleDrawing.cs](../../Scripts/Presentation/Rendering/UtilityVehicleDrawing.cs) | 97 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/WeaponFeedback.cs](../../Scripts/Presentation/Rendering/WeaponFeedback.cs) | 201 | 0 | 共享 Main |
| [Scripts/Presentation/Rendering/WorldLabelRenderer.cs](../../Scripts/Presentation/Rendering/WorldLabelRenderer.cs) | 123 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Rendering/WorldLabels.cs](../../Scripts/Presentation/Rendering/WorldLabels.cs) | 27 | 2 | 共享 Main |
| [Scripts/Presentation/Replay/ReplayBrowser.cs](../../Scripts/Presentation/Replay/ReplayBrowser.cs) | 193 | 3 | 共享 Main |
| [Scripts/Presentation/Replay/ReplayComparisonPanel.cs](../../Scripts/Presentation/Replay/ReplayComparisonPanel.cs) | 65 | 0 | 共享 Main |
| [Scripts/Presentation/Replay/ReplayDiagnosticsPanel.cs](../../Scripts/Presentation/Replay/ReplayDiagnosticsPanel.cs) | 97 | 1 | 共享 Main |
| [Scripts/Presentation/Replay/ReplayDiffPanel.cs](../../Scripts/Presentation/Replay/ReplayDiffPanel.cs) | 113 | 0 | 共享 Main |
| [Scripts/Presentation/Replay/ReplayOrdersPanel.cs](../../Scripts/Presentation/Replay/ReplayOrdersPanel.cs) | 151 | 2 | 共享 Main |
| [Scripts/Presentation/Replay/ReplayTimelineGeometry.cs](../../Scripts/Presentation/Replay/ReplayTimelineGeometry.cs) | 53 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Replay/ReplayUiController.cs](../../Scripts/Presentation/Replay/ReplayUiController.cs) | 252 | 2 | 共享 Main |
| [Scripts/Presentation/Replay/ReplayUiState.cs](../../Scripts/Presentation/Replay/ReplayUiState.cs) | 15 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Runtime/BattleTransition.cs](../../Scripts/Presentation/Runtime/BattleTransition.cs) | 41 | 0 | 共享 Main |
| [Scripts/Presentation/Runtime/FrameMetrics.cs](../../Scripts/Presentation/Runtime/FrameMetrics.cs) | 26 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Runtime/MainRuntime.cs](../../Scripts/Presentation/Runtime/MainRuntime.cs) | 82 | 1 | 共享 Main |
| [Scripts/Presentation/Runtime/ModelDecisionView.cs](../../Scripts/Presentation/Runtime/ModelDecisionView.cs) | 95 | 2 | 共享 Main |
| [Scripts/Presentation/Shared/BattlefieldPreview.cs](../../Scripts/Presentation/Shared/BattlefieldPreview.cs) | 338 | 1 | 较大文件，按职责复核 |
| [Scripts/Presentation/Shared/CatalogGlyph.cs](../../Scripts/Presentation/Shared/CatalogGlyph.cs) | 264 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Shared/CatalogProgress.cs](../../Scripts/Presentation/Shared/CatalogProgress.cs) | 15 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Shared/DefenseGuidance.cs](../../Scripts/Presentation/Shared/DefenseGuidance.cs) | 49 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Shared/DestructionDrawing.cs](../../Scripts/Presentation/Shared/DestructionDrawing.cs) | 38 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Shared/DestructionPreview.cs](../../Scripts/Presentation/Shared/DestructionPreview.cs) | 32 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Shared/EffectArt.cs](../../Scripts/Presentation/Shared/EffectArt.cs) | 219 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Shared/Localization.cs](../../Scripts/Presentation/Shared/Localization.cs) | 66 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Shared/LocalizationFont.cs](../../Scripts/Presentation/Shared/LocalizationFont.cs) | 31 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Shared/LocalizationUI.cs](../../Scripts/Presentation/Shared/LocalizationUI.cs) | 86 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Shared/MusicSynthesis.cs](../../Scripts/Presentation/Shared/MusicSynthesis.cs) | 61 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Shared/OrderedQuadBatch.cs](../../Scripts/Presentation/Shared/OrderedQuadBatch.cs) | 31 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Shared/ProjectedQuadBatch.cs](../../Scripts/Presentation/Shared/ProjectedQuadBatch.cs) | 38 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Shared/TerrainPalette.cs](../../Scripts/Presentation/Shared/TerrainPalette.cs) | 91 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Shared/UiPalette.cs](../../Scripts/Presentation/Shared/UiPalette.cs) | 15 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Shared/UnitArtPalette.cs](../../Scripts/Presentation/Shared/UnitArtPalette.cs) | 74 | 0 | 未命中上述结构标记 |
| [Scripts/Presentation/Training/NavalTraining.cs](../../Scripts/Presentation/Training/NavalTraining.cs) | 39 | 1 | 共享 Main |
| [Scripts/Presentation/Training/Tutorial.cs](../../Scripts/Presentation/Training/Tutorial.cs) | 24 | 1 | 共享 Main |
| [Scripts/Replay/ReplayComparison.cs](../../Scripts/Replay/ReplayComparison.cs) | 133 | 0 | 未命中上述结构标记 |
| [Scripts/Replay/ReplayComparisonCli.cs](../../Scripts/Replay/ReplayComparisonCli.cs) | 27 | 0 | 未命中上述结构标记 |
| [Scripts/Replay/ReplayDiagnostics.cs](../../Scripts/Replay/ReplayDiagnostics.cs) | 76 | 2 | 未命中上述结构标记 |
| [Scripts/Replay/ReplayDiagnosticsModels.cs](../../Scripts/Replay/ReplayDiagnosticsModels.cs) | 55 | 0 | 未命中上述结构标记 |
| [Scripts/Replay/ReplayDiagnosticsReader.cs](../../Scripts/Replay/ReplayDiagnosticsReader.cs) | 27 | 0 | 未命中上述结构标记 |
| [Scripts/Replay/ReplayDiff.cs](../../Scripts/Replay/ReplayDiff.cs) | 71 | 0 | 未命中上述结构标记 |
| [Scripts/Replay/ReplayFileVerifier.cs](../../Scripts/Replay/ReplayFileVerifier.cs) | 31 | 2 | 未命中上述结构标记 |
| [Scripts/Replay/ReplayRunner.cs](../../Scripts/Replay/ReplayRunner.cs) | 242 | 2 | 未命中上述结构标记 |
| [Scripts/Replay/ReplaySession.cs](../../Scripts/Replay/ReplaySession.cs) | 149 | 0 | 未命中上述结构标记 |
| [Scripts/Replay/SkirmishCompare.cs](../../Scripts/Replay/SkirmishCompare.cs) | 178 | 2 | 未命中上述结构标记 |
| [Scripts/Simulation/AiReconsideration.cs](../../Scripts/Simulation/AiReconsideration.cs) | 51 | 2 | 共享 Simulation |
| [Scripts/Simulation/AirDefensePlacement.cs](../../Scripts/Simulation/AirDefensePlacement.cs) | 18 | 0 | 共享 Simulation |
| [Scripts/Simulation/AirDefenseSiteRanker.cs](../../Scripts/Simulation/AirDefenseSiteRanker.cs) | 34 | 0 | 未命中上述结构标记 |
| [Scripts/Simulation/AirWarfare.cs](../../Scripts/Simulation/AirWarfare.cs) | 63 | 0 | 共享 Simulation |
| [Scripts/Simulation/ComputerBaseDefense.cs](../../Scripts/Simulation/ComputerBaseDefense.cs) | 42 | 0 | 共享 Simulation |
| [Scripts/Simulation/ComputerDefense.cs](../../Scripts/Simulation/ComputerDefense.cs) | 81 | 0 | 共享 Simulation |
| [Scripts/Simulation/ComputerMedicalSupport.cs](../../Scripts/Simulation/ComputerMedicalSupport.cs) | 17 | 0 | 共享 Simulation |
| [Scripts/Simulation/ComputerMining.cs](../../Scripts/Simulation/ComputerMining.cs) | 25 | 0 | 共享 Simulation |
| [Scripts/Simulation/ComputerNavy.cs](../../Scripts/Simulation/ComputerNavy.cs) | 28 | 0 | 共享 Simulation |
| [Scripts/Simulation/ComputerSupport.cs](../../Scripts/Simulation/ComputerSupport.cs) | 63 | 0 | 共享 Simulation |
| [Scripts/Simulation/ComputerTechnologyBudget.cs](../../Scripts/Simulation/ComputerTechnologyBudget.cs) | 42 | 0 | 共享 Simulation |
| [Scripts/Simulation/Crowding.cs](../../Scripts/Simulation/Crowding.cs) | 158 | 2 | 共享 Simulation |
| [Scripts/Simulation/DefenseCoverage.cs](../../Scripts/Simulation/DefenseCoverage.cs) | 30 | 0 | 共享 Simulation |
| [Scripts/Simulation/DestructionFeedback.cs](../../Scripts/Simulation/DestructionFeedback.cs) | 47 | 1 | 共享 Simulation |
| [Scripts/Simulation/Difficulty.cs](../../Scripts/Simulation/Difficulty.cs) | 35 | 0 | 共享 Simulation |
| [Scripts/Simulation/DroneService.cs](../../Scripts/Simulation/DroneService.cs) | 46 | 1 | 共享 Simulation |
| [Scripts/Simulation/EconomyModels.cs](../../Scripts/Simulation/EconomyModels.cs) | 29 | 1 | 未命中上述结构标记 |
| [Scripts/Simulation/EconomyRecovery.cs](../../Scripts/Simulation/EconomyRecovery.cs) | 36 | 2 | 共享 Simulation |
| [Scripts/Simulation/Expansion.cs](../../Scripts/Simulation/Expansion.cs) | 53 | 3 | 共享 Simulation |
| [Scripts/Simulation/ExpansionRecovery.cs](../../Scripts/Simulation/ExpansionRecovery.cs) | 60 | 0 | 共享 Simulation |
| [Scripts/Simulation/FactionTechnology.cs](../../Scripts/Simulation/FactionTechnology.cs) | 32 | 0 | 共享 Simulation |
| [Scripts/Simulation/Factions.cs](../../Scripts/Simulation/Factions.cs) | 58 | 4 | 共享 Simulation |
| [Scripts/Simulation/GroundRecovery.cs](../../Scripts/Simulation/GroundRecovery.cs) | 32 | 0 | 共享 Simulation |
| [Scripts/Simulation/GroundRelayMission.cs](../../Scripts/Simulation/GroundRelayMission.cs) | 67 | 0 | 共享 Simulation |
| [Scripts/Simulation/GroundStandingOrders.cs](../../Scripts/Simulation/GroundStandingOrders.cs) | 62 | 0 | 共享 Simulation |
| [Scripts/Simulation/HierarchicalPath.cs](../../Scripts/Simulation/HierarchicalPath.cs) | 465 | 0 | 共享 Simulation；较大文件，按职责复核 |
| [Scripts/Simulation/HybridAi.cs](../../Scripts/Simulation/HybridAi.cs) | 110 | 0 | 共享 Simulation |
| [Scripts/Simulation/Interceptor.cs](../../Scripts/Simulation/Interceptor.cs) | 23 | 0 | 共享 Simulation |
| [Scripts/Simulation/MiningProduction.cs](../../Scripts/Simulation/MiningProduction.cs) | 28 | 0 | 共享 Simulation |
| [Scripts/Simulation/MissileDefense.cs](../../Scripts/Simulation/MissileDefense.cs) | 23 | 0 | 共享 Simulation |
| [Scripts/Simulation/MissilePositioning.cs](../../Scripts/Simulation/MissilePositioning.cs) | 33 | 0 | 共享 Simulation |
| [Scripts/Simulation/MissileStandingOrders.cs](../../Scripts/Simulation/MissileStandingOrders.cs) | 31 | 0 | 共享 Simulation |
| [Scripts/Simulation/NavalMovement.cs](../../Scripts/Simulation/NavalMovement.cs) | 14 | 1 | 共享 Simulation |
| [Scripts/Simulation/NavalPatrol.cs](../../Scripts/Simulation/NavalPatrol.cs) | 35 | 0 | 共享 Simulation |
| [Scripts/Simulation/NavalStandingOrders.cs](../../Scripts/Simulation/NavalStandingOrders.cs) | 30 | 0 | 共享 Simulation |
| [Scripts/Simulation/OreFields.cs](../../Scripts/Simulation/OreFields.cs) | 28 | 0 | 共享 Simulation |
| [Scripts/Simulation/ParticipantReplayControls.cs](../../Scripts/Simulation/ParticipantReplayControls.cs) | 74 | 0 | 共享 Simulation |
| [Scripts/Simulation/ParticipantSimulation.cs](../../Scripts/Simulation/ParticipantSimulation.cs) | 129 | 0 | 共享 Simulation |
| [Scripts/Simulation/ParticipantStrategy.cs](../../Scripts/Simulation/ParticipantStrategy.cs) | 23 | 0 | 共享 Simulation |
| [Scripts/Simulation/PhotonArray.cs](../../Scripts/Simulation/PhotonArray.cs) | 33 | 2 | 共享 Simulation |
| [Scripts/Simulation/PlacementHint.cs](../../Scripts/Simulation/PlacementHint.cs) | 10 | 0 | 共享 Simulation |
| [Scripts/Simulation/PlayerBaseDefense.cs](../../Scripts/Simulation/PlayerBaseDefense.cs) | 39 | 0 | 共享 Simulation |
| [Scripts/Simulation/PrismTank.cs](../../Scripts/Simulation/PrismTank.cs) | 20 | 0 | 共享 Simulation |
| [Scripts/Simulation/RefineryRally.cs](../../Scripts/Simulation/RefineryRally.cs) | 25 | 0 | 共享 Simulation |
| [Scripts/Simulation/Relay.cs](../../Scripts/Simulation/Relay.cs) | 55 | 2 | 共享 Simulation |
| [Scripts/Simulation/RelayRecoveryBudget.cs](../../Scripts/Simulation/RelayRecoveryBudget.cs) | 23 | 0 | 共享 Simulation |
| [Scripts/Simulation/RepairLinks.cs](../../Scripts/Simulation/RepairLinks.cs) | 49 | 0 | 共享 Simulation |
| [Scripts/Simulation/RepairStandingOrders.cs](../../Scripts/Simulation/RepairStandingOrders.cs) | 29 | 0 | 共享 Simulation |
| [Scripts/Simulation/ReplayControl.cs](../../Scripts/Simulation/ReplayControl.cs) | 10 | 0 | 共享 Simulation |
| [Scripts/Simulation/RuleCapabilities.cs](../../Scripts/Simulation/RuleCapabilities.cs) | 31 | 0 | 共享 Simulation |
| [Scripts/Simulation/RuleSets.cs](../../Scripts/Simulation/RuleSets.cs) | 42 | 0 | 共享 Simulation |
| [Scripts/Simulation/ScatterOrders.cs](../../Scripts/Simulation/ScatterOrders.cs) | 34 | 0 | 共享 Simulation |
| [Scripts/Simulation/ScoutRouting.cs](../../Scripts/Simulation/ScoutRouting.cs) | 51 | 0 | 共享 Simulation |
| [Scripts/Simulation/ScoutStandingOrders.cs](../../Scripts/Simulation/ScoutStandingOrders.cs) | 55 | 0 | 共享 Simulation |
| [Scripts/Simulation/ShellEvasion.cs](../../Scripts/Simulation/ShellEvasion.cs) | 27 | 0 | 共享 Simulation |
| [Scripts/Simulation/Siege.cs](../../Scripts/Simulation/Siege.cs) | 24 | 0 | 共享 Simulation |
| [Scripts/Simulation/SignalSuperweapon.cs](../../Scripts/Simulation/SignalSuperweapon.cs) | 44 | 0 | 共享 Simulation |
| [Scripts/Simulation/SignalSuppression.cs](../../Scripts/Simulation/SignalSuppression.cs) | 45 | 0 | 共享 Simulation |
| [Scripts/Simulation/SimulationDirector.cs](../../Scripts/Simulation/SimulationDirector.cs) | 146 | 7 | 共享 Simulation |
| [Scripts/Simulation/SimulationEconomy.cs](../../Scripts/Simulation/SimulationEconomy.cs) | 141 | 4 | 共享 Simulation |
| [Scripts/Simulation/SimulationPathfinding.cs](../../Scripts/Simulation/SimulationPathfinding.cs) | 334 | 0 | 共享 Simulation；较大文件，按职责复核 |
| [Scripts/Simulation/SnapshotMapping.cs](../../Scripts/Simulation/SnapshotMapping.cs) | 160 | 1 | 共享 Simulation |
| [Scripts/Simulation/SuperCommands.cs](../../Scripts/Simulation/SuperCommands.cs) | 24 | 0 | 共享 Simulation |
| [Scripts/Simulation/SuperweaponPowers.cs](../../Scripts/Simulation/SuperweaponPowers.cs) | 180 | 0 | 共享 Simulation |
| [Scripts/Simulation/Superweapons.cs](../../Scripts/Simulation/Superweapons.cs) | 125 | 0 | 共享 Simulation |
| [Scripts/Simulation/TankTactics.cs](../../Scripts/Simulation/TankTactics.cs) | 52 | 0 | 共享 Simulation |
| [Scripts/Simulation/Transport.cs](../../Scripts/Simulation/Transport.cs) | 88 | 0 | 共享 Simulation |
| [Scripts/Simulation/UnitCollection.cs](../../Scripts/Simulation/UnitCollection.cs) | 17 | 0 | 未命中上述结构标记 |
| [Scripts/Simulation/UnitModels.cs](../../Scripts/Simulation/UnitModels.cs) | 82 | 1 | 未命中上述结构标记 |
| [Scripts/Simulation/Vision.cs](../../Scripts/Simulation/Vision.cs) | 55 | 0 | 共享 Simulation |
| [Scripts/Simulation/Warhead.cs](../../Scripts/Simulation/Warhead.cs) | 112 | 0 | 共享 Simulation |
| [Scripts/Simulation.cs](../../Scripts/Simulation.cs) | 991 | 11 | 共享 Simulation；较大文件，按职责复核 |
