# 逐文件源码索引

覆盖游戏与独立测试项目的 506 个 C# 源文件。每行给出职责和可搜索的阅读入口，使用前先读 [学习指南](CODE_GUIDE.md)。这是导航，不是逐文件无缺陷证明；函数重命名或文件迁移时同步更新对应行。工具另见 [tools/README.md](../../tools/README.md)。

## Scripts/Application

| 文件 | 职责 | 阅读入口 |
| --- | --- | --- |
| [Scripts/Application/MapEditing/MapAiCoordinator.cs](../../Scripts/Application/MapEditing/MapAiCoordinator.cs) | 捕获请求版本，异步传输结束后由游戏线程领取并编译地图提案 | Start、Poll、Apply |
| [Scripts/Application/MapEditing/MapAiPlan.cs](../../Scripts/Application/MapEditing/MapAiPlan.cs) | 定义模型的有限地图编辑协议，严格解析后在独立草稿上编译提案 | Compile、CreatePrompt |
| [Scripts/Application/MapEditing/MapPlayability.cs](../../Scripts/Application/MapEditing/MapPlayability.cs) | 复用模拟地形与高差规则检查自定义地图 | Check、CreateWorld |
| [Scripts/Application/MapEditing/MissionTemplate.cs](../../Scripts/Application/MapEditing/MissionTemplate.cs) | 把编辑器的任务设置变成任务定义与进攻波次 | Build、Waves |
| [Scripts/Application/MapEditing/MapEditorSession.cs](../../Scripts/Application/MapEditing/MapEditorSession.cs) | 管理地图草稿、笔画事务和撤销重做 | Paint、Commit、Undo、Export |
| [Scripts/Application/AI/AgentSession.cs](../../Scripts/Application/AI/AgentSession.cs) | 把单个参与者的可见世界转成有限候选动作，并校验外部代理提交 | Observe、DecisionStateKey、HasVisibleThreat、Submit |
| [Scripts/Application/AI/AgentSessionOffices.cs](../../Scripts/Application/AI/AgentSessionOffices.cs) | 模型办公楼观察、候选与成员版本验证 | OfficeFacts、ApplyOfficeCandidate |
| [Scripts/Application/AI/AgentSessionCandidates.cs](../../Scripts/Application/AI/AgentSessionCandidates.cs) | 为代理枚举建造、生产、采矿和战术候选，限制可选目标与资源操作 | Decide、AddBuildingCandidates、AddProductionCandidates、AddMinerCandidates |
| [Scripts/Application/AI/AiRequestValidity.cs](../../Scripts/Application/AI/AiRequestValidity.cs) | 判断请求记录的单位版本是否全部过期，供调度器决定取消 | AiRequestValidity |
| [Scripts/Application/AI/AiScheduling.cs](../../Scripts/Application/AI/AiScheduling.cs) | 按等待时间与紧急程度选择 AI 请求批次，限制饥饿与重复抢占 | Next |
| [Scripts/Application/AI/JevDriver.cs](../../Scripts/Application/AI/JevDriver.cs) | 轮询外部选择服务并在游戏线程消费结果，管理代理请求生命周期 | Tick |
| [Scripts/Application/AI/KeyedDecisions.cs](../../Scripts/Application/AI/KeyedDecisions.cs) | 定义 keyed 决策协议并把紧凑响应解码为领域动作 | KeyedSchema、DecodeKeyed |
| [Scripts/Application/AI/LayaOpeningBook.cs](../../Scripts/Application/AI/LayaOpeningBook.cs) | 按阵营选择经过版本固定的 Laya 开局生产计划 | For |
| [Scripts/Application/AI/ModelDecisionController.cs](../../Scripts/Application/AI/ModelDecisionController.cs) | 管理一代异步模型请求的版本、取消与结果领取 | Start、ObserveDiscarded、CancelObsolete、TryTakeCompleted |
| [Scripts/Application/AI/PackedAirDecisions.cs](../../Scripts/Application/AI/PackedAirDecisions.cs) | 压缩空中和地面动作候选，并按请求上下文还原模型输出 | PackedAirChoices、PackedGroundChoices、PackedAirSchema、DecodePackedAir |
| [Scripts/Application/AI/ParticipantModelRuntime.cs](../../Scripts/Application/AI/ParticipantModelRuntime.cs) | 为多个参与者安排模型请求、预算、取消与主线程结果应用 | ParticipantModelRuntime、Disable、Cancel、Tick |
| [Scripts/Application/AI/SharedAiFacts.cs](../../Scripts/Application/AI/SharedAiFacts.cs) | 提取请求中可共享的静态属性，保留各单位独立的动态事实 | ShareRequestedFacts |
| [Scripts/Application/AI/StrategyRequestBuilder.cs](../../Scripts/Application/AI/StrategyRequestBuilder.cs) | 从参与者的观察构造战略请求，供模型选择生产和扩张方向 | Create |
| [Scripts/Application/AI/TacticsRequestBuilder.cs](../../Scripts/Application/AI/TacticsRequestBuilder.cs) | 在游戏线程捕获战术观察、合法选项与解码上下文 | Create、ConstrainTargets、Decode |
| [Scripts/Application/AI/TacticsRequestOptions.cs](../../Scripts/Application/AI/TacticsRequestOptions.cs) | 校验战术协议选项组合，并封装不持有实时世界的待发送请求 | FromArguments、Validate |
| [Scripts/Application/Battle/BattleOrderController.cs](../../Scripts/Application/Battle/BattleOrderController.cs) | 把世界坐标中的选择与战术意图转成统一战斗命令，含 Ctrl/Cmd 强制攻击友军与地面 | ControlSelection、Issue |
| [Scripts/Application/Battle/BattleSession.cs](../../Scripts/Application/Battle/BattleSession.cs) | 持有当前世界、命令查询入口及固定步长时钟，统一会话模式切换 | ConfigureStartingAi、Transition、Advance |
| [Scripts/Application/Commands/BattleCommand.cs](../../Scripts/Application/Commands/BattleCommand.cs) | 定义玩家、模型与历史回放可提交的类型化命令契约 | BattleCommand、PlayerUnitOrder、PlayerControl、PlayerControlCommand |
| [Scripts/Application/Commands/BattleCommands.cs](../../Scripts/Application/Commands/BattleCommands.cs) | 在执行时解析单位 ID 并校验所属方，将外部意图送入模拟规则 | Execute、ExecuteCore |
| [Scripts/Application/Commands/CommandResult.cs](../../Scripts/Application/Commands/CommandResult.cs) | 定义命令成功状态和拒绝原因，供调用者统一处理反馈 | CommandFailure、CommandResult |
| [Scripts/Application/Queries/BattleQueries.cs](../../Scripts/Application/Queries/BattleQueries.cs) | 把实时世界投影成界面可用的单位、建筑和经济值查询 | Building |
| [Scripts/Application/Replay/ReplayRecorder.cs](../../Scripts/Application/Replay/ReplayRecorder.cs) | 捕获录制起点、外部输入与定期哈希，按协议版本安排采样边界 | Start、BeforeTick、AfterTick、Sample |
| [Scripts/Application/Training/NavalTrainingScenario.cs](../../Scripts/Application/Training/NavalTrainingScenario.cs) | 构造海军训练世界并推进训练阶段 | NavalTrainingScenario、Advance |
| [Scripts/Application/Training/SiegeTrainingScenario.cs](../../Scripts/Application/Training/SiegeTrainingScenario.cs) | 构造攻城演练世界并维护演练进度 | SiegeTrainingScenario、Advance |
| [Scripts/Application/Training/TutorialProgress.cs](../../Scripts/Application/Training/TutorialProgress.cs) | 维护入门教学的初始化、目标判定和阶段转换 | Initialize、Update、Advance |

## Scripts/Bootstrap

| 文件 | 职责 | 阅读入口 |
| --- | --- | --- |
| [Scripts/Bootstrap/ProductionStartup.cs](../../Scripts/Bootstrap/ProductionStartup.cs) | 提供生产构建的诊断入口空实现，与诊断版启动器互斥编译 | TryRunPreloadDiagnostics |

## Scripts/Core

| 文件 | 职责 | 阅读入口 |
| --- | --- | --- |
| [Scripts/Core/Maps/CustomMap.cs](../../Scripts/Core/Maps/CustomMap.cs) | 定义版本化地图、深复制与结构校验 | FromTemplate、ValidateStructure、ContentHash |
| [Scripts/Core/Maps/HandmadeMaps.cs](../../Scripts/Core/Maps/HandmadeMaps.cs) | 十张手工布局战场的坐标设计与图集简介 | Briefs、Build、各地图同名方法 |
| [Scripts/Core/Maps/MapCanvas.cs](../../Scripts/Core/Maps/MapCanvas.cs) | 手工地图的作画画布：图元、对称复制、街区与林带、坡道与可达性收尾 | MapShape、Paint、Building、Build |
| [Scripts/Core/Campaign/MissionDefinition.cs](../../Scripts/Core/Campaign/MissionDefinition.cs) | 战役任务的数据定义与结构校验 | MissionDefinition、Validate |
| [Scripts/Core/Snapshots/OfficeSnapshot.cs](../../Scripts/Core/Snapshots/OfficeSnapshot.cs) | 深复制办公楼乘员、侦察记忆、视野边界与待进入命令 | OfficeSnapshot、OfficeEntry、OfficeVisionSnapshot |
| [Scripts/Core/OfficePlot.cs](../../Scripts/Core/OfficePlot.cs) | 定义办公楼地块、容量、入口与不可变观察值 | FromMap、OfficeObservation、OfficeView |
| [Scripts/Core/BattleObservation.cs](../../Scripts/Core/BattleObservation.cs) | 按可见性和数量预算构造世界观察，避免暴露隐藏目标 | IncomingThreats、WorldPayload、Observe |
| [Scripts/Core/Combat.cs](../../Scripts/Core/Combat.cs) | 定义武器对目标层的适用性、装填与伤害计算 | Role |
| [Scripts/Core/Content.cs](../../Scripts/Core/Content.cs) | 维护单位与建筑的只读基础目录和属性定义 | CombatLayer、Definition、Content |
| [Scripts/Core/FactionRoster.cs](../../Scripts/Core/FactionRoster.cs) | 把阵营与单位种类映射到不可变的变体、武器和美术标识 | Get、Build、Create、Roles |
| [Scripts/Core/FactionVisualStyle.cs](../../Scripts/Core/FactionVisualStyle.cs) | 读取阵营涂装配置，区分物体配色与玩家所属方颜色 | Load |
| [Scripts/Core/Maps.cs](../../Scripts/Core/Maps.cs) | 定义地图目录、地形风格和基础几何，保留历史地图索引 | WetPool、Without、Ring |
| [Scripts/Core/MatchParticipants.cs](../../Scripts/Core/MatchParticipants.cs) | 定义席位、联盟、出生点与控制器身份及其关系 | MatchParticipants、OneAgainstComputers、Create、ParticipantLifecycle |
| [Scripts/Core/Models/AgentContracts.cs](../../Scripts/Core/Models/AgentContracts.cs) | 定义外部代理候选、提交、回执与事件的数据契约 | AgentCandidate、AgentDecision、AgentSubmission、AgentActionResult |
| [Scripts/Core/Models/JevContracts.cs](../../Scripts/Core/Models/JevContracts.cs) | 定义 Jev 选择请求响应和客户端接口 | JevChoice、JevReply、AgentProvider、IJevClient |
| [Scripts/Core/Models/ModelDecision.cs](../../Scripts/Core/Models/ModelDecision.cs) | 定义模型战术动作与批次返回值 | Decision、BrainResult |
| [Scripts/Core/Models/ModelEndpointPolicy.cs](../../Scripts/Core/Models/ModelEndpointPolicy.cs) | 构造模型服务地址并约束允许的连接形式 | CompletionUri |
| [Scripts/Core/Models/ParticipantModels.cs](../../Scripts/Core/Models/ParticipantModels.cs) | 定义参与者模型配置、预算、请求响应和传输接口 | Valid、Validate、RequestUri |
| [Scripts/Core/ParticipantLobbySettings.cs](../../Scripts/Core/ParticipantLobbySettings.cs) | 保存大厅设置，使用可序列化的初始化属性保留配置 | ParticipantLobbySettings |
| [Scripts/Core/ParticipantProfileTransaction.cs](../../Scripts/Core/ParticipantProfileTransaction.cs) | 协调凭据与配置文件提交，失败时恢复先前凭据 | Commit |
| [Scripts/Core/Replay/ReplayEntry.cs](../../Scripts/Core/Replay/ReplayEntry.cs) | 定义带 tick、单位、动作与目标的外部输入记录 | ReplayEntry |
| [Scripts/Core/Replay/ReplayLog.cs](../../Scripts/Core/Replay/ReplayLog.cs) | 定义回放文件的起始配置、输入流、哈希与结束信息 | ReplayLog |
| [Scripts/Core/CellSet.cs](../../Scripts/Core/CellSet.cs) | 带版本号的格子集合，Simulation.Rocks 的容器，让依赖岩石布局的视线缓存精确失效 | CellSet、Version |
| [Scripts/Core/Selection.cs](../../Scripts/Core/Selection.cs) | 按可见锚点距离及绘制顺序解决点击选择 | Pick |
| [Scripts/Core/Snapshots/EconomySnapshot.cs](../../Scripts/Core/Snapshots/EconomySnapshot.cs) | 在经济运行态和独立存档值之间复制资源与生产状态 | Capture、Restore |
| [Scripts/Core/Snapshots/SavedGame.cs](../../Scripts/Core/Snapshots/SavedGame.cs) | 定义版本化存档及寻路、矿石记忆等配套数据 | SavedGame、SavedPathRequest、OreMemory |
| [Scripts/Core/Snapshots/UnitSnapshot.cs](../../Scripts/Core/Snapshots/UnitSnapshot.cs) | 逐字段复制单位及乘员、队列等可变状态，隔离快照与实时世界 | Capture、Restore |
| [Scripts/Core/TranslationCatalog.cs](../../Scripts/Core/TranslationCatalog.cs) | 提供不依赖引擎资源的文本查找、格式化与英文回退 | Add、Translate |
| [Scripts/Core/UnitAction.cs](../../Scripts/Core/UnitAction.cs) | 集中维护运行态动作枚举与历史字符串协议之间的映射 | TryParse、ToWire |
| [Scripts/Core/WorldAtlas.cs](../../Scripts/Core/WorldAtlas.cs) | 按固定地理设计生成世界图集，保持旧地图编号与装饰确定性 | Build |

## Scripts/Diagnostics

| 文件 | 职责 | 阅读入口 |
| --- | --- | --- |
| [Scripts/Diagnostics/Audits/CombatPolishAudit.cs](../../Scripts/Diagnostics/Audits/CombatPolishAudit.cs) | 五类武器阶段截图和移动镜头命中稳定性像素审计 | AuditCombatPolish |
| [Scripts/Diagnostics/Audits/GroundTrafficAudit.cs](../../Scripts/Diagnostics/Audits/GroundTrafficAudit.cs) | 固定窄道、跨河、采矿和出厂流量，比较通行、寻路等待、模拟耗时与回放 | Run、RunTrips、VerifyBridgeReplay |
| [Scripts/Diagnostics/Audits/GroundStrikeAudit.cs](../../Scripts/Diagnostics/Audits/GroundStrikeAudit.cs) | 三阵营的陆地和跨河小队战损对照，核对补员、重组、留守及显式命令 | Run、Verify |
| [Scripts/Diagnostics/Audits/CampaignEditorAudit.cs](../../Scripts/Diagnostics/Audits/CampaignEditorAudit.cs) | 原生编辑器制作护送关，验证导出、试玩、存读档与回放 | AuditCampaignEditor |
| [Scripts/Diagnostics/Tests/MovementRecoveryTests.cs](../../Scripts/Diagnostics/Tests/MovementRecoveryTests.cs) | 窄口通行、体积间距、存档回放与真实履带位移回归 | Run、Passage |
| [Scripts/Diagnostics/Tests/BodySpacingTests.cs](../../Scripts/Diagnostics/Tests/BodySpacingTests.cs) | 软体间距：步兵、矿车、医疗车不停在车体内，旧世界保持 0.7 格规则；revision 34 车辆间距 2.1 格（存档、哈希、回放） | Run |
| [Scripts/Diagnostics/Audits/HandmadeMapAudit.cs](../../Scripts/Diagnostics/Audits/HandmadeMapAudit.cs) | 检查手工地图的对称与公平并导出俯视设计图，可追加电脑对局 | Run、Verify、Dump、Match |
| [Scripts/Diagnostics/Audits/OverlapAudit.cs](../../Scripts/Diagnostics/Audits/OverlapAudit.cs) | 自然对局与密集交战的车体重叠深度、矿车收入 A/B | Run、Measure |
| [Scripts/Diagnostics/Tests/DirectorProbeTests.cs](../../Scripts/Diagnostics/Tests/DirectorProbeTests.cs) | 电脑指挥的船厂选址与舰船可达海域探测和原全图扫描逐格一致 | Run |
| [Scripts/Diagnostics/Tests/ShapedFootprintTests.cs](../../Scripts/Diagnostics/Tests/ShapedFootprintTests.cs) | 成形占地、建筑通道、长厂房出口、L 形矿厂交货、快照与旧世界规则、渲染素材与占地一致（含核心、防御塔与超级武器的锚点和炮头图集），以及 revision 33 加时核心禁修 | Run |
| [Scripts/Diagnostics/Tests/ImpactMaterialTests.cs](../../Scripts/Diagnostics/Tests/ImpactMaterialTests.cs) | 命中材质分类、材质音效映射与炮弹落地记录 | Run |
| [Scripts/Diagnostics/Audits/UnitRangeAudit.cs](../../Scripts/Diagnostics/Audits/UnitRangeAudit.cs) | 兵种靶场：各作战单位对各类目标在四种地表开火，截取命中三相与阵容图 | AuditUnitRange、RunRangeCase、CaptureRoster |
| [Scripts/Diagnostics/Audits/PreviewMapsAudit.cs](../../Scripts/Diagnostics/Audits/PreviewMapsAudit.cs) | 预览版精选战场的完整电脑对局：混战、一对多与团队战 | Run、Matches、Play |
| [Scripts/Diagnostics/Audits/InputFeelAudit.cs](../../Scripts/Diagnostics/Audits/InputFeelAudit.cs) | 原生视口手感六类夹具、选择重复和反馈计时；区分内容缩放与系统 DPI | AuditInputFeel |
| [Scripts/Diagnostics/Audits/MacStoreAudit.cs](../../Scripts/Diagnostics/Audits/MacStoreAudit.cs) | 验证真实沙盒、原生文件授权与模型网络访问 | AuditMacStore |
| [Scripts/Diagnostics/Tests/MapAiTests.cs](../../Scripts/Diagnostics/Tests/MapAiTests.cs) | AI 地图提案隔离、版本拒绝、取消及双协议传输回归 | Run |
| [Scripts/Diagnostics/Audits/MapEditorAudit.cs](../../Scripts/Diagnostics/Audits/MapEditorAudit.cs) | 原生编辑手势、试玩返回与双语截图审计 | AuditMapEditor |
| [Scripts/Diagnostics/Audits/RedAlert2CompatibilityAudit.cs](../../Scripts/Diagnostics/Audits/RedAlert2CompatibilityAudit.cs) | 六张红警 2 兼容夹具、地图通路及跨河对局回放验收 | Run、VerifyMap、VerifyCompleteMatch |
| [Scripts/Diagnostics/Tests/MapEditorTests.cs](../../Scripts/Diagnostics/Tests/MapEditorTests.cs) | 自定义地图保存、编辑与回放回归 | Run |
| [Scripts/Diagnostics/Tests/OfficeGarrisonTests.cs](../../Scripts/Diagnostics/Tests/OfficeGarrisonTests.cs) | 验证办公楼容量、进出、战斗、迷雾、存档与回放 | Run |
| [Scripts/Diagnostics/Audits/AiRecoveryAudit.cs](../../Scripts/Diagnostics/Audits/AiRecoveryAudit.cs) | 审计 AI 单位能否从受阻或失效任务中恢复 | AuditAiRecovery |
| [Scripts/Diagnostics/Audits/AirControlsFixture.cs](../../Scripts/Diagnostics/Audits/AirControlsFixture.cs) | 构造可重复的空军控制操作场景 | StartAirControlsFixture |
| [Scripts/Diagnostics/Audits/AircraftPerformanceAudit.cs](../../Scripts/Diagnostics/Audits/AircraftPerformanceAudit.cs) | 采样飞行器场景的帧成本与模型任务表现 | AuditAircraftPerformance |
| [Scripts/Diagnostics/Audits/AudioPriorityAudit.cs](../../Scripts/Diagnostics/Audits/AudioPriorityAudit.cs) | 检查音效变体、冷却与优先级，并可导出合成试听 | AuditCombatAudioVariations、AuditAudioPriority |
| [Scripts/Diagnostics/Audits/AudioVisibilityAudit.cs](../../Scripts/Diagnostics/Audits/AudioVisibilityAudit.cs) | 检查炮击预警音是否遵守观看者可见性 | AuditShellWarningVisibility |
| [Scripts/Diagnostics/Audits/BattleMenuAudit.cs](../../Scripts/Diagnostics/Audits/BattleMenuAudit.cs) | 检查战斗菜单与暂停交互 | AuditBattleMenu |
| [Scripts/Diagnostics/Audits/BrandDataMigrationAudit.cs](../../Scripts/Diagnostics/Audits/BrandDataMigrationAudit.cs) | 验证旧品牌用户数据迁移的保留与幂等行为 | Audit |
| [Scripts/Diagnostics/Audits/CameraInputAudit.cs](../../Scripts/Diagnostics/Audits/CameraInputAudit.cs) | 验证镜头变换后命令落点、触控板操作与建筑点击 | AuditCameraOrders、AuditTrackpadCamera、AuditBuildingPicking |
| [Scripts/Diagnostics/Audits/CameraRenderAudit.cs](../../Scripts/Diagnostics/Audits/CameraRenderAudit.cs) | 调度原生镜头、地形与单位场景的截图和性能采样 | AuditCameraRendering、PrepareCameraAuditFixtures、MeasureCameraPerformance、AuditCameraMenuRender |
| [Scripts/Diagnostics/Audits/CameraRenderCapture.cs](../../Scripts/Diagnostics/Audits/CameraRenderCapture.cs) | 为镜头审计等待并保存已绘制的帧 | CaptureCameraFrame |
| [Scripts/Diagnostics/Audits/CameraRenderFixtures.cs](../../Scripts/Diagnostics/Audits/CameraRenderFixtures.cs) | 构造镜头审计使用的地面、空中与地形负载 | PrepareGroundAndAirRenderFixtures、CreateTerrainPerformanceFixture |
| [Scripts/Diagnostics/Audits/CoastalSpaceRenderAudit.cs](../../Scripts/Diagnostics/Audits/CoastalSpaceRenderAudit.cs) | 检查海岸地图的建设空间与实景表现 | AuditCoastalSpace |
| [Scripts/Diagnostics/Audits/CompactBattleControlsAudit.cs](../../Scripts/Diagnostics/Audits/CompactBattleControlsAudit.cs) | 检查紧凑窗口中的战斗控件交互 | AuditCompactBattleControls |
| [Scripts/Diagnostics/Audits/DialogLayoutAudit.cs](../../Scripts/Diagnostics/Audits/DialogLayoutAudit.cs) | 检查弹窗按钮与内容是否重叠或越界 | AuditDialogLayout |
| [Scripts/Diagnostics/Audits/EconomyProgressionAudit.cs](../../Scripts/Diagnostics/Audits/EconomyProgressionAudit.cs) | 运行经济发展场景并检查资源与生产进展 | Run |
| [Scripts/Diagnostics/Audits/EconomyRecoverySnapshotAudit.cs](../../Scripts/Diagnostics/Audits/EconomyRecoverySnapshotAudit.cs) | 从保存的经济场景检查恢复行为 | Run |
| [Scripts/Diagnostics/Audits/WaterfrontCombatAudit.cs](../../Scripts/Diagnostics/Audits/WaterfrontCombatAudit.cs) | 滨水街区原生框选、护送、采矿与回放帧时间对照 | AuditWaterfrontCombat、MeasureWaterfrontReplay |
| [Scripts/Diagnostics/Audits/EffectsAudit.cs](../../Scripts/Diagnostics/Audits/EffectsAudit.cs) | 构造并截图检查战斗特效 | SaveEffectShot、EffectShot、AuditEffects、AuditDestructionView、AuditMovementFeedback、AuditSustainedCombat |
| [Scripts/Diagnostics/Audits/EmbeddedCoreAlert.cs](../../Scripts/Diagnostics/Audits/EmbeddedCoreAlert.cs) | 验证核心警报控件的可见状态 | AuditCoreAlertUi |
| [Scripts/Diagnostics/Audits/EmbeddedEconomyGuidance.cs](../../Scripts/Diagnostics/Audits/EmbeddedEconomyGuidance.cs) | 验证经济提示是否反映当前可执行操作 | AuditEconomyGuidance |
| [Scripts/Diagnostics/Audits/EmbeddedMainMenu.cs](../../Scripts/Diagnostics/Audits/EmbeddedMainMenu.cs) | 验证主菜单控件位置与交互 | AuditMainMenuLayout |
| [Scripts/Diagnostics/Audits/EmbeddedModelProviderUI.cs](../../Scripts/Diagnostics/Audits/EmbeddedModelProviderUI.cs) | 验证模型配置界面的字段与行为 | AuditModelProviderUI |
| [Scripts/Diagnostics/Audits/EmbeddedPauseOverlay.cs](../../Scripts/Diagnostics/Audits/EmbeddedPauseOverlay.cs) | 验证暂停覆盖层与输入处理 | AuditPauseInteraction |
| [Scripts/Diagnostics/Audits/EmbeddedProductionFeedback.cs](../../Scripts/Diagnostics/Audits/EmbeddedProductionFeedback.cs) | 验证生产进度反馈与混合生产建筑命令 | AuditProductionFeedback、AuditMixedProducerOrders |
| [Scripts/Diagnostics/Audits/EmbeddedSaveUI.cs](../../Scripts/Diagnostics/Audits/EmbeddedSaveUI.cs) | 验证存档入口和保存状态展示 | AuditSaveEntry |
| [Scripts/Diagnostics/Audits/EmbeddedSuperCommandsView.cs](../../Scripts/Diagnostics/Audits/EmbeddedSuperCommandsView.cs) | 验证超级命令界面执行与反馈 | AuditSuperCommand |
| [Scripts/Diagnostics/Audits/EnvironmentReview.cs](../../Scripts/Diagnostics/Audits/EnvironmentReview.cs) | 构造环境美术的原生审阅场景 | AuditEnvironmentReview |
| [Scripts/Diagnostics/Audits/FactionAircraftAudit.cs](../../Scripts/Diagnostics/Audits/FactionAircraftAudit.cs) | 检查阵营飞行器图集、战斗和支援表现 | AuditFactionAircraft、AuditMobileRepair、AuditRepairLinks、AuditAirFocusImpact |
| [Scripts/Diagnostics/Audits/FactionArtilleryAudit.cs](../../Scripts/Diagnostics/Audits/FactionArtilleryAudit.cs) | 检查火炮点击、战斗与阵营素材表现 | AuditArtilleryPicking、AuditArtilleryBattle、AuditFactionArtillery |
| [Scripts/Diagnostics/Audits/FactionHarvesterAudit.cs](../../Scripts/Diagnostics/Audits/FactionHarvesterAudit.cs) | 检查矿车图集和采矿循环的表现 | AuditHarvesterAtlas、AuditHarvesterCycle |
| [Scripts/Diagnostics/Audits/FactionRepairAudit.cs](../../Scripts/Diagnostics/Audits/FactionRepairAudit.cs) | 检查维修车素材与实际维修活动 | AuditRepairAtlas、AuditRepairActivity |
| [Scripts/Diagnostics/Audits/FactionTankAudit.cs](../../Scripts/Diagnostics/Audits/FactionTankAudit.cs) | 检查各阵营坦克图集与方向绘制 | AuditFactionTanks |
| [Scripts/Diagnostics/Audits/JevAudit.cs](../../Scripts/Diagnostics/Audits/JevAudit.cs) | 验证外部代理的候选、提交和回执闭环 | AuditJev |
| [Scripts/Diagnostics/Audits/LayaBalanceAudit.cs](../../Scripts/Diagnostics/Audits/LayaBalanceAudit.cs) | 运行 Laya 对局控制矩阵以记录平衡证据 | Run |
| [Scripts/Diagnostics/Audits/LocaleAudit.cs](../../Scripts/Diagnostics/Audits/LocaleAudit.cs) | 审计双语界面的文本绑定与显示 | AuditLocale |
| [Scripts/Diagnostics/Audits/MapPickerAudits.cs](../../Scripts/Diagnostics/Audits/MapPickerAudits.cs) | 检查地图选择器的内存使用、预览和绘制 | AuditMapPickerMemory、AuditMapPickerRendering |
| [Scripts/Diagnostics/Audits/MapPreviewCapture.cs](../../Scripts/Diagnostics/Audits/MapPreviewCapture.cs) | 定位实景锚点并生成地图预览图片 | ScenicAnchor、GenerateMapPreviews |
| [Scripts/Diagnostics/Audits/MusicAudit.cs](../../Scripts/Diagnostics/Audits/MusicAudit.cs) | 检查音乐播放控制和音频状态 | AuditMusic |
| [Scripts/Diagnostics/Audits/NativeMatchAudit.cs](../../Scripts/Diagnostics/Audits/NativeMatchAudit.cs) | 在原生对局中采集战术快照与运行证据 | AuditSupportDecision、NativeTacticalSnapshot、AuditNativeMatch |
| [Scripts/Diagnostics/Audits/NavalControlsAudit.cs](../../Scripts/Diagnostics/Audits/NavalControlsAudit.cs) | 检查海军选择、命令与界面状态 | AuditNavalControls |
| [Scripts/Diagnostics/Audits/NavalModelAudit.cs](../../Scripts/Diagnostics/Audits/NavalModelAudit.cs) | 运行海军模型控制场景并记录行为 | Run |
| [Scripts/Diagnostics/Audits/NavalTrainingAudit.cs](../../Scripts/Diagnostics/Audits/NavalTrainingAudit.cs) | 检查海军教学的进度与界面 | AuditNavalTraining |
| [Scripts/Diagnostics/Audits/ParticipantKeychainAudit.cs](../../Scripts/Diagnostics/Audits/ParticipantKeychainAudit.cs) | 验证参与者凭据在系统存储中的读写 | Run |
| [Scripts/Diagnostics/Audits/ParticipantLiveMatchAudit.cs](../../Scripts/Diagnostics/Audits/ParticipantLiveMatchAudit.cs) | 运行多参与者真实服务对局并记录结果 | Run |
| [Scripts/Diagnostics/Audits/ParticipantLobbyAudit.cs](../../Scripts/Diagnostics/Audits/ParticipantLobbyAudit.cs) | 验证大厅、重开对局与参与者配置持久化 | AuditParticipantLobby、AuditModelRematch、AuditParticipantPersistence |
| [Scripts/Diagnostics/Audits/ParticipantNativeStressAudit.cs](../../Scripts/Diagnostics/Audits/ParticipantNativeStressAudit.cs) | 在原生场景中施加多参与者负载 | AuditParticipantNativeStress |
| [Scripts/Diagnostics/Audits/ParticipantProviderLiveAudit.cs](../../Scripts/Diagnostics/Audits/ParticipantProviderLiveAudit.cs) | 验证真实模型服务的参与者请求响应 | Run |
| [Scripts/Diagnostics/Audits/ParticipantReplayAudit.cs](../../Scripts/Diagnostics/Audits/ParticipantReplayAudit.cs) | 验证多参与者录制、读档后录制与海岸控制回放 | AuditParticipantReplay、AuditParticipantLoadRecording、AuditCoastalReplayControls |
| [Scripts/Diagnostics/Audits/ParticipantStressAudit.cs](../../Scripts/Diagnostics/Audits/ParticipantStressAudit.cs) | 运行多参与者模拟压力场景 | Run |
| [Scripts/Diagnostics/Audits/PlanetaryCombatReview.cs](../../Scripts/Diagnostics/Audits/PlanetaryCombatReview.cs) | 构造行星地形中的战斗视觉审阅场景 | AuditPlanetaryCombatReview |
| [Scripts/Diagnostics/Audits/Ra2ControlsAudit.cs](../../Scripts/Diagnostics/Audits/Ra2ControlsAudit.cs) | 检查停止、守卫、展开、散开等操作 | AuditRa2Controls |
| [Scripts/Diagnostics/Audits/Ra2FeelAudit.cs](../../Scripts/Diagnostics/Audits/Ra2FeelAudit.cs) | 检查上下文光标、强制移动、同类选择、编组追加、镜头书签、出售模式、左键下令、摇杆滚屏与 Ctrl 强制攻击 | AuditRa2Feel |
| [Scripts/Diagnostics/Audits/Ra2ParityAudit.cs](../../Scripts/Diagnostics/Audits/Ra2ParityAudit.cs) | 以真实输入事件逐项检查红警式常用操作：单击即生效、点到可见部位即选中、命令立即执行 | AuditRa2Parity |
| [Scripts/Diagnostics/Audits/NukeCapture.cs](../../Scripts/Diagnostics/Audits/NukeCapture.cs) | 原生发射战术弹头并在发射、飞行与爆炸各阶段截图 | AuditNukeCapture |
| [Scripts/Diagnostics/Audits/BridgeCapture.cs](../../Scripts/Diagnostics/Audits/BridgeCapture.cs) | 原生窗口中用真实输入攻击并修复一座桥并截图 | AuditBridgeCapture |
| [Scripts/Diagnostics/Audits/BuildingAnimationCapture.cs](../../Scripts/Diagnostics/Audits/BuildingAnimationCapture.cs) | 原生窗口中隔帧截图，确认建筑环境动画在动 | AuditBuildingAnimationCapture |
| [Scripts/Diagnostics/Audits/CampaignCapture.cs](../../Scripts/Diagnostics/Audits/CampaignCapture.cs) | 原生窗口走一遍战役流程并截图 | AuditCampaignCapture |
| [Scripts/Diagnostics/Audits/ControlFeelCapture.cs](../../Scripts/Diagnostics/Audits/ControlFeelCapture.cs) | 原生窗口测量插值前后逐帧位移抖动并输出情境光标截图 | AuditControlFeel |
| [Scripts/Diagnostics/Audits/FactionMatrixAudit.cs](../../Scripts/Diagnostics/Audits/FactionMatrixAudit.cs) | 无头三阵营自然对局矩阵：胜负、时长、兵力峰值与超级武器施放次数 | Run、Play |
| [Scripts/Diagnostics/Audits/RecruitmentUiAudit.cs](../../Scripts/Diagnostics/Audits/RecruitmentUiAudit.cs) | 验证招募按钮与生产状态 | AuditRecruitmentStates |
| [Scripts/Diagnostics/Audits/RenderAuditOptions.cs](../../Scripts/Diagnostics/Audits/RenderAuditOptions.cs) | 解析并校验渲染审计的模式、地图和采样选项 | RenderAuditOptions |
| [Scripts/Diagnostics/Audits/RenderFrameReport.cs](../../Scripts/Diagnostics/Audits/RenderFrameReport.cs) | 输出渲染采样报告，保持耗时与帧索引的关联 | Write |
| [Scripts/Diagnostics/Audits/ReplayAudit.cs](../../Scripts/Diagnostics/Audits/ReplayAudit.cs) | 验证录制快捷键、文件、浏览器与实际播放闭环 | AuditReplayPlayback |
| [Scripts/Diagnostics/Audits/ResizeLayoutAudit.cs](../../Scripts/Diagnostics/Audits/ResizeLayoutAudit.cs) | 验证窗口缩放后的布局边界 | AuditResizeLayout |
| [Scripts/Diagnostics/Audits/ResourceReview.cs](../../Scripts/Diagnostics/Audits/ResourceReview.cs) | 审阅资源设置与矿藏表现 | ReviewResources |
| [Scripts/Diagnostics/Audits/ReviewInterfaceAudit.cs](../../Scripts/Diagnostics/Audits/ReviewInterfaceAudit.cs) | 检查回放审阅面板的布局与状态 | AuditReviewInterface、CheckReviewPanel |
| [Scripts/Diagnostics/Audits/RotationRenderAudit.cs](../../Scripts/Diagnostics/Audits/RotationRenderAudit.cs) | 在旋转视角下检查单位和地形表现 | AuditRotationRendering |
| [Scripts/Diagnostics/Audits/SaveRecoveryUiAudit.cs](../../Scripts/Diagnostics/Audits/SaveRecoveryUiAudit.cs) | 验证损坏主存档后的备份恢复反馈 | AuditSaveRecoveryUi |
| [Scripts/Diagnostics/Audits/SessionTransitionAudit.cs](../../Scripts/Diagnostics/Audits/SessionTransitionAudit.cs) | 验证切换对局时旧任务和界面状态被清理 | AuditSessionTransitions |
| [Scripts/Diagnostics/Audits/StrikeAirAudit.cs](../../Scripts/Diagnostics/Audits/StrikeAirAudit.cs) | 检查攻击机攻击航线与可见表现 | AuditStrikeAir |
| [Scripts/Diagnostics/Audits/SuperweaponAudit.cs](../../Scripts/Diagnostics/Audits/SuperweaponAudit.cs) | 构造超级武器充能、预告和命中场景 | AuditSuperweapon |
| [Scripts/Diagnostics/Audits/TerrainAudit.cs](../../Scripts/Diagnostics/Audits/TerrainAudit.cs) | 检查地形几何、坡道、装饰与绘制可读性 | AuditTerrainGeometry、SegmentStaysOnLand、AuditTerrainRendering、AuditEnvironmentReadability |
| [Scripts/Diagnostics/Audits/TerrainRouteAudit.cs](../../Scripts/Diagnostics/Audits/TerrainRouteAudit.cs) | 检查地形中的可达路线与移动约束 | Run |
| [Scripts/Diagnostics/Audits/ThreeFactionUIAudit.cs](../../Scripts/Diagnostics/Audits/ThreeFactionUIAudit.cs) | 检查三个阵营的目录与界面展示 | AuditThreeFactionUI |
| [Scripts/Diagnostics/Audits/TutorialFlowAudit.cs](../../Scripts/Diagnostics/Audits/TutorialFlowAudit.cs) | 逐阶段验证教学完成流程 | AuditTutorialFlow |
| [Scripts/Diagnostics/Audits/TutorialModeAudit.cs](../../Scripts/Diagnostics/Audits/TutorialModeAudit.cs) | 检查教学模式与普通对局之间的切换 | AuditTutorialModes |
| [Scripts/Diagnostics/Audits/UiCapture.cs](../../Scripts/Diagnostics/Audits/UiCapture.cs) | 捕获界面截图供布局审阅 | AuditUiCapture |
| [Scripts/Diagnostics/Audits/UiGlyphAudit.cs](../../Scripts/Diagnostics/Audits/UiGlyphAudit.cs) | 检查界面图标和字形的显示 | AuditUiGlyphs |
| [Scripts/Diagnostics/Audits/UiLayoutAudit.cs](../../Scripts/Diagnostics/Audits/UiLayoutAudit.cs) | 汇集界面布局与交互审计入口 | AuditUiLayout |
| [Scripts/Diagnostics/Audits/UnitPresenceReview.cs](../../Scripts/Diagnostics/Audits/UnitPresenceReview.cs) | 检查战斗中单位轮廓与存在感 | AuditUnitPresence |
| [Scripts/Diagnostics/Audits/VisualReadabilityReview.cs](../../Scripts/Diagnostics/Audits/VisualReadabilityReview.cs) | 审阅建筑素材、所属方标记与视觉筛选 | AuditBuildingLibrary、AuditOwnershipMarkers、InstallVisualReviewFilter |
| [Scripts/Diagnostics/Audits/WorldAtlasAudit.cs](../../Scripts/Diagnostics/Audits/WorldAtlasAudit.cs) | 检查世界图集地图的生成、发展空间与战斗条件 | Run、VerifyDevelopment、Verify、VerifyCombat |
| [Scripts/Diagnostics/Audits/WorldAtlasUiAudit.cs](../../Scripts/Diagnostics/Audits/WorldAtlasUiAudit.cs) | 检查世界图集在大厅与实景中的展示 | AuditWorldAtlasUi |
| [Scripts/Diagnostics/Benchmarks/AiBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/AiBenchmark.cs) | 运行 AI 协议、兵种与策略请求的控制实验 | Fixture、SharedFacts、Batches、AirRoles |
| [Scripts/Diagnostics/Benchmarks/AiCancellationBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/AiCancellationBenchmark.cs) | 测量过期 AI 请求的取消行为 | Run |
| [Scripts/Diagnostics/Benchmarks/AiSupportBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/AiSupportBenchmark.cs) | 运行支援单位的模型决策实验 | Cohort、Run |
| [Scripts/Diagnostics/Benchmarks/AirCohortBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/AirCohortBenchmark.cs) | 运行空中批次决策的控制实验 | Run |
| [Scripts/Diagnostics/Benchmarks/CombinedArmsPlayer.cs](../../Scripts/Diagnostics/Benchmarks/CombinedArmsPlayer.cs) | 为基准场景提供可重复的合成兵种玩家命令 | Tick |
| [Scripts/Diagnostics/Benchmarks/CounterBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/CounterBenchmark.cs) | 运行兵种克制与混合军队对照实验 | Run、RunMixed |
| [Scripts/Diagnostics/Benchmarks/LiveAirBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/LiveAirBenchmark.cs) | 通过真实模型服务运行空中单位控制实验 | Run |
| [Scripts/Diagnostics/Benchmarks/MiningBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/MiningBenchmark.cs) | 测量采矿流量与经济发展 | Run |
| [Scripts/Diagnostics/Benchmarks/OfficePlaytest.cs](../../Scripts/Diagnostics/Benchmarks/OfficePlaytest.cs) | 普通血量攻楼矩阵与正常开局多席位驻军对照 | Run、Duel、Match |
| [Scripts/Diagnostics/Benchmarks/PlaytestSuite.cs](../../Scripts/Diagnostics/Benchmarks/PlaytestSuite.cs) | 构造对战矩阵、运行比赛并汇总结果与报告 | Run、Matrix、PlayClassic、PlayParticipant |
| [Scripts/Diagnostics/Benchmarks/ReplayBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/ReplayBenchmark.cs) | 录制并验证多地图对局，同时故意丢弃输入检查分歧检测 | Run |
| [Scripts/Diagnostics/Benchmarks/RoutingBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/RoutingBenchmark.cs) | 测量寻路负载与等待情况 | Run、Measure、IntArg |
| [Scripts/Diagnostics/Benchmarks/SkirmishBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/SkirmishBenchmark.cs) | 运行脚本遭遇战并记录胜负和控制输入 | Run、PlayerCommands、DefendPlayerBase |
| [Scripts/Diagnostics/Benchmarks/SwarmBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/SwarmBenchmark.cs) | 构建大规模部队并采样模拟负载 | FullArmyFixture、Fixture、Run |
| [Scripts/Diagnostics/Benchmarks/UnitDrawBenchmark.cs](../../Scripts/Diagnostics/Benchmarks/UnitDrawBenchmark.cs) | 测量原生单位绘制负载 | AuditUnitDrawBenchmark |
| [Scripts/Diagnostics/DiagnosticHost.cs](../../Scripts/Diagnostics/DiagnosticHost.cs) | 提供独立 Godot 自检场景入口 | _Ready |
| [Scripts/Diagnostics/StartupDiagnostics.cs](../../Scripts/Diagnostics/StartupDiagnostics.cs) | 解析开发参数并在合适的启动阶段调度测试与审计 | TryRunPreloadDiagnostics、TryRunLoadedDiagnostics、TryAuditFactionArtLoad |
| [Scripts/Diagnostics/Tests/AirDefensePlacementTests.cs](../../Scripts/Diagnostics/Tests/AirDefensePlacementTests.cs) | 回归验证：为防空建筑提供候选位置 | Run |
| [Scripts/Diagnostics/Tests/AirFormationTests.cs](../../Scripts/Diagnostics/Tests/AirFormationTests.cs) | 回归验证空军编队的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/AirWarfareTests.cs](../../Scripts/Diagnostics/Tests/AirWarfareTests.cs) | 回归验证：实现空军目标、编队、出厂与空地战斗相关规则 | Run |
| [Scripts/Diagnostics/Tests/ArtilleryRallyTests.cs](../../Scripts/Diagnostics/Tests/ArtilleryRallyTests.cs) | 回归验证火炮集结的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ArtilleryTargetingTests.cs](../../Scripts/Diagnostics/Tests/ArtilleryTargetingTests.cs) | 回归验证火炮选敌的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/BattleCommandTests.cs](../../Scripts/Diagnostics/Tests/BattleCommandTests.cs) | 回归验证：定义玩家、模型与历史回放可提交的类型化命令契约 | Run |
| [Scripts/Diagnostics/Tests/BattleOrderControllerTests.cs](../../Scripts/Diagnostics/Tests/BattleOrderControllerTests.cs) | 回归验证：把世界坐标中的选择与战术意图转成统一战斗命令 | Run |
| [Scripts/Diagnostics/Tests/BattleSessionTests.cs](../../Scripts/Diagnostics/Tests/BattleSessionTests.cs) | 回归验证：持有当前世界、命令查询入口及固定步长时钟，统一会话模式切换 | Run |
| [Scripts/Diagnostics/Tests/BlackoutPowerTests.cs](../../Scripts/Diagnostics/Tests/BlackoutPowerTests.cs) | 回归验证断电行为的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/BlockedAdvanceTests.cs](../../Scripts/Diagnostics/Tests/BlockedAdvanceTests.cs) | 回归验证受阻推进的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/BuildingApproachTests.cs](../../Scripts/Diagnostics/Tests/BuildingApproachTests.cs) | 回归验证建筑接近点的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/BuildingClearanceTests.cs](../../Scripts/Diagnostics/Tests/BuildingClearanceTests.cs) | 回归验证建筑间距的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ChronoFieldTests.cs](../../Scripts/Diagnostics/Tests/ChronoFieldTests.cs) | 回归验证超时空与防护场的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/CoastalBuildSpaceTests.cs](../../Scripts/Diagnostics/Tests/CoastalBuildSpaceTests.cs) | 回归验证海岸建设空间的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/CombatLayerTests.cs](../../Scripts/Diagnostics/Tests/CombatLayerTests.cs) | 回归验证空地目标层的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ComponentBoundaryTests.cs](../../Scripts/Diagnostics/Tests/ComponentBoundaryTests.cs) | 回归验证组件依赖边界的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ComputerAirDefenseBudgetTests.cs](../../Scripts/Diagnostics/Tests/ComputerAirDefenseBudgetTests.cs) | 回归验证电脑防空预算的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ComputerBaseDefenseTests.cs](../../Scripts/Diagnostics/Tests/ComputerBaseDefenseTests.cs) | 回归验证：在可见威胁下安排电脑部队守卫基地，丢失接触后结束任务 | Run |
| [Scripts/Diagnostics/Tests/ComputerMedicalSupportTests.cs](../../Scripts/Diagnostics/Tests/ComputerMedicalSupportTests.cs) | 回归验证：为受损军队安排付费医疗补充，避免被可选科技预算阻塞 | Fixture、Run |
| [Scripts/Diagnostics/Tests/ComputerMiningTests.cs](../../Scripts/Diagnostics/Tests/ComputerMiningTests.cs) | 回归验证：按已知可达矿区和扩张状态确定电脑矿车需求 | Run |
| [Scripts/Diagnostics/Tests/ComputerMissileDefenseTests.cs](../../Scripts/Diagnostics/Tests/ComputerMissileDefenseTests.cs) | 回归验证电脑反导建设的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ComputerMissileTests.cs](../../Scripts/Diagnostics/Tests/ComputerMissileTests.cs) | 回归验证电脑导弹运用的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ComputerNavyTests.cs](../../Scripts/Diagnostics/Tests/ComputerNavyTests.cs) | 回归验证：判断海军经济条件并规划船厂与舰队生产 | Run |
| [Scripts/Diagnostics/Tests/ComputerSupportTests.cs](../../Scripts/Diagnostics/Tests/ComputerSupportTests.cs) | 回归验证：为电脑支援技能选择可见目标并计算施放预算 | Run |
| [Scripts/Diagnostics/Tests/ComputerTechnologyBudgetTests.cs](../../Scripts/Diagnostics/Tests/ComputerTechnologyBudgetTests.cs) | 回归验证：按存活及排队兵种决定车辆补充与科技储备 | Run |
| [Scripts/Diagnostics/Tests/CoreAlertTests.cs](../../Scripts/Diagnostics/Tests/CoreAlertTests.cs) | 回归验证核心警报的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/CruiseMissileTests.cs](../../Scripts/Diagnostics/Tests/CruiseMissileTests.cs) | 回归验证巡航导弹的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/DefenseCoverageTests.cs](../../Scripts/Diagnostics/Tests/DefenseCoverageTests.cs) | 回归验证：从已探索地形估计防御覆盖，避免读取隐藏敌情 | Run |
| [Scripts/Diagnostics/Tests/DefenseGuidanceTests.cs](../../Scripts/Diagnostics/Tests/DefenseGuidanceTests.cs) | 回归验证：只依据本方和可见敌情生成建议，不自动下令 | Run |
| [Scripts/Diagnostics/Tests/DroneServiceTests.cs](../../Scripts/Diagnostics/Tests/DroneServiceTests.cs) | 回归验证：寻找有电且可达的维护设施，处理无人机与舰艇付费维修 | Run |
| [Scripts/Diagnostics/Tests/ExhaustedEconomyTests.cs](../../Scripts/Diagnostics/Tests/ExhaustedEconomyTests.cs) | 回归验证枯竭经济的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ExpandedMapTests.cs](../../Scripts/Diagnostics/Tests/ExpandedMapTests.cs) | 回归验证扩展地图的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ExpansionRecoveryTests.cs](../../Scripts/Diagnostics/Tests/ExpansionRecoveryTests.cs) | 回归验证：通过正常建造与实际回收款恢复失去收入的扩张经济 | Fixture、Run |
| [Scripts/Diagnostics/Tests/GroundRecoveryTests.cs](../../Scripts/Diagnostics/Tests/GroundRecoveryTests.cs) | 回归验证：结束地面单位撤退休整并恢复战斗任务 | Run |
| [Scripts/Diagnostics/Tests/GroundRelayMissionTests.cs](../../Scripts/Diagnostics/Tests/GroundRelayMissionTests.cs) | 回归验证：给符合条件的部队安排中继站任务和枯竭经济恢复 | Run |
| [Scripts/Diagnostics/Tests/GroundStandingOrdersTests.cs](../../Scripts/Diagnostics/Tests/GroundStandingOrdersTests.cs) | 回归验证：为闲置电脑地面单位补充常驻任务，保留显式命令优先级 | Run |
| [Scripts/Simulation/GroundStrikeReinforcements.cs](../../Scripts/Simulation/GroundStrikeReinforcements.cs) | 均衡电脑依据炮兵与前排状态安排付费补员、重组及留守 | MaintainGroundStrikeEscort、GroundStrikeVehicleRecruit |
| [Scripts/Diagnostics/Tests/HierarchicalPathTests.cs](../../Scripts/Diagnostics/Tests/HierarchicalPathTests.cs) | 回归验证：构建分层寻路图、簇入口与阻挡版本缓存 | Run |
| [Scripts/Diagnostics/Tests/HornetTests.cs](../../Scripts/Diagnostics/Tests/HornetTests.cs) | 回归验证Hornet 飞行器的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/HybridAiTests.cs](../../Scripts/Diagnostics/Tests/HybridAiTests.cs) | 回归验证：在外部指挥之间运行本地反应，并释放过期模型待命 | Run |
| [Scripts/Diagnostics/Tests/InterceptorTests.cs](../../Scripts/Diagnostics/Tests/InterceptorTests.cs) | 回归验证：为拦截机维护本地常驻任务 | Run |
| [Scripts/Diagnostics/Tests/JevTests.cs](../../Scripts/Diagnostics/Tests/JevTests.cs) | 回归验证外部代理契约的正常路径与边界条件 | Run、SendAsync |
| [Scripts/Diagnostics/Tests/LargeMapTests.cs](../../Scripts/Diagnostics/Tests/LargeMapTests.cs) | 回归验证大地图的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/LocalizationTests.cs](../../Scripts/Diagnostics/Tests/LocalizationTests.cs) | 回归验证本地化的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/MatchParticipantsTests.cs](../../Scripts/Diagnostics/Tests/MatchParticipantsTests.cs) | 回归验证：定义席位、联盟、出生点与控制器身份及其关系 | Run |
| [Scripts/Diagnostics/Tests/MiningProductionTests.cs](../../Scripts/Diagnostics/Tests/MiningProductionTests.cs) | 回归验证：选择适合新矿车的生产建筑，保留现有玩家任务 | Run |
| [Scripts/Diagnostics/Tests/MiningTrafficTests.cs](../../Scripts/Diagnostics/Tests/MiningTrafficTests.cs) | 回归验证采矿交通的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/MissileDefenseTests.cs](../../Scripts/Diagnostics/Tests/MissileDefenseTests.cs) | 回归验证：推进来袭导弹探测与拦截规则 | Fixture、Run |
| [Scripts/Diagnostics/Tests/MissileStandingOrdersTests.cs](../../Scripts/Diagnostics/Tests/MissileStandingOrdersTests.cs) | 回归验证：推进导弹单位的本地常驻任务 | Run |
| [Scripts/Diagnostics/Tests/ModelDecisionControllerTests.cs](../../Scripts/Diagnostics/Tests/ModelDecisionControllerTests.cs) | 回归验证：管理一代异步模型请求的版本、取消与结果领取 | Run |
| [Scripts/Diagnostics/Tests/ModelMiningRecoveryTests.cs](../../Scripts/Diagnostics/Tests/ModelMiningRecoveryTests.cs) | 回归验证模型控制下的采矿恢复的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ModelProviderTests.cs](../../Scripts/Diagnostics/Tests/ModelProviderTests.cs) | 回归验证：组装聊天补全请求并提取供应商响应内容 | RunLive、Run |
| [Scripts/Diagnostics/Tests/ModernFactionTests.cs](../../Scripts/Diagnostics/Tests/ModernFactionTests.cs) | 回归验证现代阵营的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/NavalRepairTests.cs](../../Scripts/Diagnostics/Tests/NavalRepairTests.cs) | 回归验证海军维修的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/NavalTests.cs](../../Scripts/Diagnostics/Tests/NavalTests.cs) | 回归验证海军规则的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/OreGradeTests.cs](../../Scripts/Diagnostics/Tests/OreGradeTests.cs) | 回归验证矿石品位的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ParticipantLayoutTests.cs](../../Scripts/Diagnostics/Tests/ParticipantLayoutTests.cs) | 回归验证参与者出生布局的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ParticipantModelTests.cs](../../Scripts/Diagnostics/Tests/ParticipantModelTests.cs) | 回归验证参与者模型契约的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ParticipantProfileTransactionTests.cs](../../Scripts/Diagnostics/Tests/ParticipantProfileTransactionTests.cs) | 回归验证：协调凭据与配置文件提交，失败时恢复先前凭据 | Run |
| [Scripts/Diagnostics/Tests/ParticipantReplayTests.cs](../../Scripts/Diagnostics/Tests/ParticipantReplayTests.cs) | 回归验证多参与者回放的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ParticipantSimulationTests.cs](../../Scripts/Diagnostics/Tests/ParticipantSimulationTests.cs) | 回归验证：构造多参与者战场、出生布局与席位生命周期 | Run、Benchmark |
| [Scripts/Diagnostics/Tests/PathBurstTests.cs](../../Scripts/Diagnostics/Tests/PathBurstTests.cs) | 回归验证突发寻路请求的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/PathShapeTests.cs](../../Scripts/Diagnostics/Tests/PathShapeTests.cs) | 回归验证寻路形状的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/PhotonArrayTests.cs](../../Scripts/Diagnostics/Tests/PhotonArrayTests.cs) | 回归验证：推进光子阵列的目标选择与武器行为 | Run |
| [Scripts/Diagnostics/Tests/PhotonCooperationTests.cs](../../Scripts/Diagnostics/Tests/PhotonCooperationTests.cs) | 回归验证光子协作的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/PlateauAuthoringTests.cs](../../Scripts/Diagnostics/Tests/PlateauAuthoringTests.cs) | 回归验证高地地图设计的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/PlateauTests.cs](../../Scripts/Diagnostics/Tests/PlateauTests.cs) | 回归验证高地移动与视线的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/PlayerBaseDefenseTests.cs](../../Scripts/Diagnostics/Tests/PlayerBaseDefenseTests.cs) | 回归验证：维护玩家本地基地防御反应 | Run |
| [Scripts/Diagnostics/Tests/PreviewTerrainTests.cs](../../Scripts/Diagnostics/Tests/PreviewTerrainTests.cs) | 回归验证预览地形一致性的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/BattleUsabilityTests.cs](../../Scripts/Diagnostics/Tests/BattleUsabilityTests.cs) | 验证编队停车、移动语义、固定区域守卫与回放 | Run |
| [Scripts/Diagnostics/Tests/ResponsiveMovementTests.cs](../../Scripts/Diagnostics/Tests/ResponsiveMovementTests.cs) | 验证 revision 24 行军：保留路线等待刷新、错开刷新、编队完成与移动方式存档/回放 | Run |
| [Scripts/Diagnostics/Tests/ReadyStructureTests.cs](../../Scripts/Diagnostics/Tests/ReadyStructureTests.cs) | 验证侧栏建造的付费、通道、就绪、放置、退款、存档与回放 | Run |
| [Scripts/Diagnostics/Tests/VeterancyTests.cs](../../Scripts/Diagnostics/Tests/VeterancyTests.cs) | 验证军衔晋升、伤害与受伤倍率、精英自修和旧规则隔离 | Run |
| [Scripts/Diagnostics/Tests/FocusedOrderTests.cs](../../Scripts/Diagnostics/Tests/FocusedOrderTests.cs) | 验证 revision 30 命令手感：攻击专一追击、强制向友军开火、攻城单位炮击地面、放建筑只让受影响单位重寻路、攻击移动续接路点、旧规则、存档与回放 | Run |
| [Scripts/Diagnostics/Tests/MovementFeelTests.cs](../../Scripts/Diagnostics/Tests/MovementFeelTests.cs) | 验证 revision 31 移动手感：车辆转向速率与原地调头、加速斜坡、玩家车辆路线拉直、斜向等速、建筑占地阻挡与边缘起算的出口/交货/放置、旧规则、存档与回放 | Run |
| [Scripts/Diagnostics/Tests/VoiceSynthesisTests.cs](../../Scripts/Diagnostics/Tests/VoiceSynthesisTests.cs) | 检查合成语音非静音、不削顶、可复现且各族群可区分 | Run |
| [Scripts/Diagnostics/Tests/RadarAndOreTests.cs](../../Scripts/Diagnostics/Tests/RadarAndOreTests.cs) | 验证雷达站与电力对地图的影响、矿藏再生及旧规则、存档与回放隔离 | Run |
| [Scripts/Diagnostics/Tests/EngineerTests.cs](../../Scripts/Diagnostics/Tests/EngineerTests.cs) | 验证工程师占领与修理、科技设施放置与收益、电脑工程师及旧规则、存档与回放隔离 | Run |
| [Scripts/Diagnostics/Tests/CrateTests.cs](../../Scripts/Diagnostics/Tests/CrateTests.cs) | 验证奖励箱的定时掉落、确定性位置、四种奖励、旧规则、存档与回放 | Run |
| [Scripts/Diagnostics/Tests/WallTests.cs](../../Scripts/Diagnostics/Tests/WallTests.cs) | 验证围墙的直线铺设、阻挡、目标选择、电脑破墙、旧规则、存档与回放 | Run |
| [Scripts/Diagnostics/Tests/BridgeTests.cs](../../Scripts/Diagnostics/Tests/BridgeTests.cs) | 验证桥梁的确定性架设、通行、攻击与坠毁、工程师修复、旧规则、存档与回放 | Run |
| [Scripts/Diagnostics/Tests/CampaignTests.cs](../../Scripts/Diagnostics/Tests/CampaignTests.cs) | 验证战役任务的读取校验、目标与触发器、胜负、存档、回放、编辑器模板与解锁顺序 | Run |
| [Scripts/Diagnostics/Tests/CrushTests.cs](../../Scripts/Diagnostics/Tests/CrushTests.cs) | 回归验证 revision 35 的碾压规则与随参战方数变化的兵力上限 | Run |
| [Scripts/Diagnostics/Tests/GunboatTests.cs](../../Scripts/Diagnostics/Tests/GunboatTests.cs) | 回归验证 revision 35 的 Corsair 炮艇：规则门槛、船坞生产、水面通行、对空与电脑护航 | Run |
| [Scripts/Diagnostics/Tests/LocalCounterattackTests.cs](../../Scripts/Diagnostics/Tests/LocalCounterattackTests.cs) | 验证局部反击、手动优先、旧规则及存档回放 | Run |
| [Scripts/Diagnostics/Tests/PatrolTests.cs](../../Scripts/Diagnostics/Tests/PatrolTests.cs) | 回归验证巡逻的循环、追加点、替换、规则门槛、存档与回放录制 | Run |
| [Scripts/Diagnostics/Tests/PersonalityTests.cs](../../Scripts/Diagnostics/Tests/PersonalityTests.cs) | 回归验证空军、海军、要塞性格、席位收入让分与快速遭遇战对手风格 | Run |
| [Scripts/Diagnostics/Tests/ProductionRallyTests.cs](../../Scripts/Diagnostics/Tests/ProductionRallyTests.cs) | 回归验证生产集结的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/QueueOrderTests.cs](../../Scripts/Diagnostics/Tests/QueueOrderTests.cs) | 回归验证命令队列的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/RefineryRallyTests.cs](../../Scripts/Diagnostics/Tests/RefineryRallyTests.cs) | 回归验证：校验炼矿厂集结点并关联可达矿藏 | Run |
| [Scripts/Diagnostics/Tests/RelayRecoveryBudgetTests.cs](../../Scripts/Diagnostics/Tests/RelayRecoveryBudgetTests.cs) | 回归验证：通过保留关键经济设施和回收可选建筑筹措中继恢复预算 | Run |
| [Scripts/Diagnostics/Tests/RepairLinkTests.cs](../../Scripts/Diagnostics/Tests/RepairLinkTests.cs) | 回归验证维修连接的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/RepairStandingOrdersTests.cs](../../Scripts/Diagnostics/Tests/RepairStandingOrdersTests.cs) | 回归验证：为维修单位补充本地支援任务，保留显式移动与维修命令 | Run |
| [Scripts/Diagnostics/Tests/ReplayDiffTests.cs](../../Scripts/Diagnostics/Tests/ReplayDiffTests.cs) | 回归验证：按哈希采样和输入窗口定位两份录制的首个差异 | Run |
| [Scripts/Diagnostics/Tests/ReplayFileTests.cs](../../Scripts/Diagnostics/Tests/ReplayFileTests.cs) | 回归验证回放文件的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ReplayTests.cs](../../Scripts/Diagnostics/Tests/ReplayTests.cs) | 回归验证回放确定性的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ResourceSetupTests.cs](../../Scripts/Diagnostics/Tests/ResourceSetupTests.cs) | 回归验证初始资源配置的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/SaveBackupTests.cs](../../Scripts/Diagnostics/Tests/SaveBackupTests.cs) | 回归验证存档备份恢复的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/ScoutStandingOrdersTests.cs](../../Scripts/Diagnostics/Tests/ScoutStandingOrdersTests.cs) | 回归验证：使用公共位置与已探索地图分配互不重复的侦察目的地 | Run |
| [Scripts/Diagnostics/Tests/ShellEvasionTests.cs](../../Scripts/Diagnostics/Tests/ShellEvasionTests.cs) | 回归验证：为单位选择避开来袭炮弹的局部移动 | Run |
| [Scripts/Diagnostics/Tests/SignalSuperweaponTests.cs](../../Scripts/Diagnostics/Tests/SignalSuperweaponTests.cs) | 回归验证：推进信号尖塔充能、电脑选点与风暴施放 | Run |
| [Scripts/Diagnostics/Tests/SignalSuppressionTests.cs](../../Scripts/Diagnostics/Tests/SignalSuppressionTests.cs) | 回归验证：从已保存支援效果推导压制、共振与武器恢复修正 | Run |
| [Scripts/Diagnostics/Tests/SkirmishCompareTests.cs](../../Scripts/Diagnostics/Tests/SkirmishCompareTests.cs) | 回归验证：汇总两轮脚本对战的胜负、时间和录制差异 | Run |
| [Scripts/Diagnostics/Tests/SnapshotIsolationTests.cs](../../Scripts/Diagnostics/Tests/SnapshotIsolationTests.cs) | 回归验证快照隔离的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/StrikeAircraftTests.cs](../../Scripts/Diagnostics/Tests/StrikeAircraftTests.cs) | 回归验证攻击机规则的正常路径与边界条件 | Run、VerifyMission、VerifyPass |
| [Scripts/Diagnostics/Tests/SuperweaponTests.cs](../../Scripts/Diagnostics/Tests/SuperweaponTests.cs) | 回归验证超级武器的正常路径与边界条件 | PowerTestWorld、Run |
| [Scripts/Diagnostics/Tests/SwarmProductionTests.cs](../../Scripts/Diagnostics/Tests/SwarmProductionTests.cs) | 回归验证大规模生产的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/Tests.cs](../../Scripts/Diagnostics/Tests/Tests.cs) | 汇集规则回归测试并输出成功数量与失败状态 | Run |
| [Scripts/Diagnostics/Tests/TrainingScenarioTests.cs](../../Scripts/Diagnostics/Tests/TrainingScenarioTests.cs) | 回归验证训练场景的正常路径与边界条件 | Run |
| [Scripts/Diagnostics/Tests/UnitPresenceTests.cs](../../Scripts/Diagnostics/Tests/UnitPresenceTests.cs) | 回归验证单位战场表现的正常路径与边界条件 | AuditMatch、Run |
| [Scripts/Diagnostics/Tests/WarheadTests.cs](../../Scripts/Diagnostics/Tests/WarheadTests.cs) | 回归验证：推进战术弹头飞行、爆炸与辐射区域 | Run |

## Scripts/Infrastructure

| 文件 | 职责 | 阅读入口 |
| --- | --- | --- |
| [Scripts/Infrastructure/Platform/DistributionPolicy.cs](../../Scripts/Infrastructure/Platform/DistributionPolicy.cs) | 识别商店导出渠道并约束平台能力 | MacAppStore |
| [Scripts/Infrastructure/Maps/MapAiClient.cs](../../Scripts/Infrastructure/Maps/MapAiClient.cs) | 地图创作专用 Ollama / OpenAI-compatible 传输与无密钥设置 | Complete、Models |
| [Scripts/Infrastructure/Maps/CustomMapStore.cs](../../Scripts/Infrastructure/Maps/CustomMapStore.cs) | 地图 JSON、内容摘要与原子备份恢复 | Encode、Decode、Write、ReadWithBackup |
| [Scripts/Infrastructure/Maps/RedAlert2MapImport.cs](../../Scripts/Infrastructure/Maps/RedAlert2MapImport.cs) | 读取红警 2 对战地图与剧场 INI，生成本地地图草稿 | Read、ConvertMap |
| [Scripts/Infrastructure/Maps/RedAlert2Terrain.cs](../../Scripts/Infrastructure/Maps/RedAlert2Terrain.cs) | 红警 2 剧场索引与地形子图块通行元数据 | ReadTheater、ReadTileHeader |
| [Scripts/Infrastructure/Maps/WestwoodMapCompression.cs](../../Scripts/Infrastructure/Maps/WestwoodMapCompression.cs) | 有界解码地图的 LZO1X 地形块与 LCW 覆盖物块 | Read、ExpandLzo、ExpandLcw |
| [Scripts/Infrastructure/Campaign/MissionCatalog.cs](../../Scripts/Infrastructure/Campaign/MissionCatalog.cs) | 读取内置与自定义任务，保存自定义任务与战役进度 | BuiltIn、Custom、SaveCustom、MarkCompleted |
| [Scripts/Infrastructure/Agents/AgentHttpServer.cs](../../Scripts/Infrastructure/Agents/AgentHttpServer.cs) | 把外部 HTTP 请求排队交给游戏线程，并返回观察与动作回执 | AgentHttpServer、Accept、Handle、Reply |
| [Scripts/Infrastructure/Models/JevClient.cs](../../Scripts/Infrastructure/Models/JevClient.cs) | 实现 Jev 选择服务的 HTTP 请求、响应和取消 | JevClient、Choose |
| [Scripts/Infrastructure/Models/JevDriverFactory.cs](../../Scripts/Infrastructure/Models/JevDriverFactory.cs) | 在组合边界连接抽象 Jev 驱动与具体 HTTP 客户端 | JevDriverFactory |
| [Scripts/Infrastructure/Models/ModelCredentialStore.cs](../../Scripts/Infrastructure/Models/ModelCredentialStore.cs) | 通过系统凭据存储读写模型密钥，避免写入配置或命令参数 | Query、Read、Write、Delete |
| [Scripts/Infrastructure/Models/ModelProvider.cs](../../Scripts/Infrastructure/Models/ModelProvider.cs) | 组装聊天补全请求并提取供应商响应内容 | OllamaBrain、CreateDecisionRequest、ReplyContent |
| [Scripts/Infrastructure/Models/OllamaBrain.cs](../../Scripts/Infrastructure/Models/OllamaBrain.cs) | 提供本地模型枚举和战术决策传输的兼容入口 | Models、Decide |
| [Scripts/Infrastructure/Models/ParticipantModelClient.cs](../../Scripts/Infrastructure/Models/ParticipantModelClient.cs) | 把不可变参与者模型请求发送到服务并解析回复 | ParticipantModelClient、CreateRequest、Complete、Parse |
| [Scripts/Infrastructure/Persistence/BrandDataMigration.cs](../../Scripts/Infrastructure/Persistence/BrandDataMigration.cs) | 把旧品牌用户目录中缺失的数据复制到新目录，保留旧数据 | CopyLegacyUserData、CopyMissing |
| [Scripts/Infrastructure/Persistence/SaveGame.cs](../../Scripts/Infrastructure/Persistence/SaveGame.cs) | 提供存档编解码兼容入口、原子写入与有效备份恢复 | WriteAtomic、WriteJsonAtomic、Read、ReadWithBackup |
| [Scripts/Infrastructure/Persistence/SavedGameCodec.cs](../../Scripts/Infrastructure/Persistence/SavedGameCodec.cs) | 限制输入大小并执行 JSON 编解码，把结构校验交给验证器 | Read、Write、Decode |
| [Scripts/Infrastructure/Persistence/SavedGameValidator.cs](../../Scripts/Infrastructure/Persistence/SavedGameValidator.cs) | 校验存档集合形状、数值范围及单位和所属方交叉引用 | Validate、ValidateMetadata、ValidateUnits、ValidateParticipants |
| [Scripts/Infrastructure/Replay/ReplayComparisonIO.cs](../../Scripts/Infrastructure/Replay/ReplayComparisonIO.cs) | 读写回放比较报告并查找最新报告 | Write、Load、Newest |
| [Scripts/Infrastructure/Replay/ReplayDiffIO.cs](../../Scripts/Infrastructure/Replay/ReplayDiffIO.cs) | 持久化逐 tick 回放差异报告并提供命令入口 | Write、Load、Run |
| [Scripts/Infrastructure/Replay/ReplayIO.cs](../../Scripts/Infrastructure/Replay/ReplayIO.cs) | 为回放命名、保存、校验摘要和加载文件 | MapName、NewPath、Save、ComputeDigest |
| [Scripts/Infrastructure/Replay/ReplayStorage.cs](../../Scripts/Infrastructure/Replay/ReplayStorage.cs) | 预览并执行回放及诊断文件的显式保留策略 | ApplyRetention、LoadPolicy、SavePolicy、Describe |

## Scripts 根入口

| 文件 | 职责 | 阅读入口 |
| --- | --- | --- |
| [Scripts/Main.cs](../../Scripts/Main.cs) | Godot 场景入口，组合战斗会话、界面、模型客户端和绘制生命周期 | _Ready、_Process（MainRuntime.cs）、_Draw、_ExitTree |

## Scripts/Presentation

| 文件 | 职责 | 阅读入口 |
| --- | --- | --- |
| [Scripts/Presentation/Shared/AiDataConsent.cs](../../Scripts/Presentation/Shared/AiDataConsent.cs) | 提供商店 AI 会话授权和数据说明 | Require、ShowPrivacy |
| [Scripts/Presentation/MapEditor/MapEditorAi.cs](../../Scripts/Presentation/MapEditor/MapEditorAi.cs) | 地图 AI 连接设置、只读提案预览及显式应用 | OpenAi、PollAi |
| [Scripts/Presentation/MapEditor/MapEditorHost.cs](../../Scripts/Presentation/MapEditor/MapEditorHost.cs) | 连接菜单、编辑器和独立试玩世界 | ShowMapEditor |
| [Scripts/Presentation/MapEditor/MapEditorView.cs](../../Scripts/Presentation/MapEditor/MapEditorView.cs) | 编辑页面、属性、文件和试玩设置 | Replace、Validate、Test |
| [Scripts/Presentation/MapEditor/MapEditorMission.cs](../../Scripts/Presentation/MapEditor/MapEditorMission.cs) | 地图编辑器中的护送目标、任务导出和独立试玩 | BuildMissionSection、RunMission |
| [Scripts/Presentation/MapEditor/MapEditorTriggers.cs](../../Scripts/Presentation/MapEditor/MapEditorTriggers.cs) | 任务的区域、计时、增援与消息表单和画布标记 | BuildTriggersSection、ApplyTrigger |
| [Scripts/Presentation/MapEditor/MapEditorCanvas.cs](../../Scripts/Presentation/MapEditor/MapEditorCanvas.cs) | 俯视画布、坐标转换、缩放与笔画输入 | _GuiInput、_Draw、Finish |
| [Scripts/Presentation/Audio/AudioFeedback.cs](../../Scripts/Presentation/Audio/AudioFeedback.cs) | 把可见战斗事件转成音效，并处理离局与退出前的录制保存 | ShotCue、Voice、Pcm、HandleSystemQuit |
| [Scripts/Presentation/Audio/Announcer.cs](../../Scripts/Presentation/Audio/Announcer.cs) | 战场播报：阵亡、建造完成、就绪、出厂、晋升、资金不足、出售与基地遇袭的提示音和字幕 | UpdateAnnouncer、Announce、SetupAnnouncer |
| [Scripts/Presentation/Audio/VoiceSynthesis.cs](../../Scripts/Presentation/Audio/VoiceSynthesis.cs) | 合成各兵种族群的无线电语音应答与播报音型，支持录音文件覆盖 | VoiceSynthesis.Pcm、Family、Announcement、LoadVoiceOverride |
| [Scripts/Presentation/Audio/AudioShutdown.cs](../../Scripts/Presentation/Audio/AudioShutdown.cs) | 停止音频并等待混音器释放引用，协调安全退出 | StopAudioPlayback、QuitWithAudio |
| [Scripts/Presentation/Audio/BackgroundMusic.cs](../../Scripts/Presentation/Audio/BackgroundMusic.cs) | 在主场景中初始化并更新背景音乐 | UpdateMusic |
| [Scripts/Presentation/Audio/BattleMusic.cs](../../Scripts/Presentation/Audio/BattleMusic.cs) | 战斗音乐：三首合成主题的双层播放、点唱模式与原声曲目 | Setup、Update、SetMode、NextTrack、Stop |
| [Scripts/Presentation/Battle/BattleHud.cs](../../Scripts/Presentation/Battle/BattleHud.cs) | 维护战斗抬头信息及每帧界面状态 | UpdateHeader |
| [Scripts/Presentation/Battle/Commands/BattleOrders.cs](../../Scripts/Presentation/Battle/Commands/BattleOrders.cs) | 把战场与小地图输入交给同一个世界坐标命令入口 | IssueBattleOrder |
| [Scripts/Presentation/Battle/Commands/BuildingCursorModes.cs](../../Scripts/Presentation/Battle/Commands/BuildingCursorModes.cs) | 红警式出售与维修光标模式 | ToggleBuildingCursorMode、BuildingModeInput、BuildingModeCursor |
| [Scripts/Presentation/Battle/Commands/BuildingPicking.cs](../../Scripts/Presentation/Battle/Commands/BuildingPicking.cs) | 结合建筑图像和实际轮廓处理命中、选择与目录缩略图 | RawBuildingSprite、BuildingSprite、CatalogThumbnail、DrawBuildingSprite |
| [Scripts/Presentation/Battle/Commands/CommandFeedback.cs](../../Scripts/Presentation/Battle/Commands/CommandFeedback.cs) | 绘制命令目标、攻击移动光标及拒绝原因 | ShowCommandRejection、DrawAttackMoveCursor、DrawCommandFeedback、DrawCommandRejection |
| [Scripts/Presentation/Battle/Commands/OfficeUI.cs](../../Scripts/Presentation/Battle/Commands/OfficeUI.cs) | 选取办公楼、显示可见驻军情报并提交进驻/撤离/攻击命令 | PickOffice、IssueOfficeOrder、UpdateOfficeControls |
| [Scripts/Presentation/Battle/Commands/UsabilityFeedback.cs](../../Scripts/Presentation/Battle/Commands/UsabilityFeedback.cs) | 绘制框选预览并提供生产取消、出售确认和通路预警 | DrawSelectionPreview、ConfirmSalvage |
| [Scripts/Presentation/Battle/Commands/SelectionFeedback.cs](../../Scripts/Presentation/Battle/Commands/SelectionFeedback.cs) | 显示选择操作的短暂反馈 | ShowSelectionFeedback、DrawSelectionFeedback |
| [Scripts/Presentation/Battle/Commands/SuperCommandsView.cs](../../Scripts/Presentation/Battle/Commands/SuperCommandsView.cs) | 提供开发超级命令的输入界面 | OpenSuperCommand、SubmitSuperCommand |
| [Scripts/Presentation/Battle/Commands/TransportUI.cs](../../Scripts/Presentation/Battle/Commands/TransportUI.cs) | 把运输机装载、卸载输入转成命令并显示运输状态 | TransportInput、UnloadSelectedTransport、TryLoadOnto、UpdateTransportButton |
| [Scripts/Presentation/Battle/Dialogs/DebriefUI.cs](../../Scripts/Presentation/Battle/Dialogs/DebriefUI.cs) | 显示战斗结算并连接训练结束后的对战入口 | SetupDebrief、UpdateDebrief、StartSkirmishAfterTraining |
| [Scripts/Presentation/Battle/Dialogs/DialogPresentation.cs](../../Scripts/Presentation/Battle/Dialogs/DialogPresentation.cs) | 统一弹窗主题和引擎确认、取消按钮的排列 | CreateDialogTheme、AlignDialogActions |
| [Scripts/Presentation/Battle/Dialogs/FieldManual.cs](../../Scripts/Presentation/Battle/Dialogs/FieldManual.cs) | 构建游戏手册的分页界面 | SetupFieldManual、ShowManualPage、ToggleFieldManual |
| [Scripts/Presentation/Battle/Dialogs/FieldManualContent.cs](../../Scripts/Presentation/Battle/Dialogs/FieldManualContent.cs) | 保存手册整页原文，这些字符串同时是本地化键 | FieldManualContent |
| [Scripts/Presentation/Battle/Dialogs/FocusPause.cs](../../Scripts/Presentation/Battle/Dialogs/FocusPause.cs) | 处理窗口失焦和原生弹窗焦点转移时的暂停 | SetupFocusPause、OnFocusLost、CheckBattleMenuFocus、PauseForLostFocus |
| [Scripts/Presentation/Battle/Dialogs/InterfaceTheme.cs](../../Scripts/Presentation/Battle/Dialogs/InterfaceTheme.cs) | 定义面板、按钮和选中状态的界面样式 | InterfaceSurface、CreateInterfaceTheme、StyleSidebarAction、AddLift |
| [Scripts/Presentation/Battle/Dialogs/PauseOverlay.cs](../../Scripts/Presentation/Battle/Dialogs/PauseOverlay.cs) | 绘制暂停时覆盖在战场上的提示 | DrawPauseOverlay |
| [Scripts/Presentation/Battle/Dialogs/SaveUI.cs](../../Scripts/Presentation/Battle/Dialogs/SaveUI.cs) | 提供快速存取档并在校验成功后切换世界 | RefreshSaveEntry、QuickSave、QuickLoad、LoadSavedGame |
| [Scripts/Presentation/Battle/Dialogs/UnitEncyclopedia.cs](../../Scripts/Presentation/Battle/Dialogs/UnitEncyclopedia.cs) | 显示单位图鉴、角色与选中单位的详细资料 | SetupEncyclopedia、OpenEncyclopedia、RefreshEncyclopedia、EncyclopediaRole |
| [Scripts/Presentation/Battle/Dialogs/WindowModeTransition.cs](../../Scripts/Presentation/Battle/Dialogs/WindowModeTransition.cs) | 等待窗口模式稳定后完成显示模式切换 | WaitForWindowMode、ChangeDisplayMode |
| [Scripts/Presentation/Battle/Economy/BuildingGuidance.cs](../../Scripts/Presentation/Battle/Economy/BuildingGuidance.cs) | 为生产建筑生成当前可执行操作的提示 | BuildingOrderHint |
| [Scripts/Presentation/Battle/Economy/BuildingStatus.cs](../../Scripts/Presentation/Battle/Economy/BuildingStatus.cs) | 将建筑值查询转成生产、供电与维修状态文字 | BuildingStatus |
| [Scripts/Presentation/Battle/Economy/EconomyGuidance.cs](../../Scripts/Presentation/Battle/Economy/EconomyGuidance.cs) | 根据本方经济与生产状态生成可操作的建议 | EconomyGuidance |
| [Scripts/Presentation/Battle/Economy/EconomyUI.cs](../../Scripts/Presentation/Battle/Economy/EconomyUI.cs) | 构建建造目录、经济读数和生产输入界面 | SetupEconomyUI、Producer、RefreshBuildCatalog、UpdateEconomyUI |
| [Scripts/Presentation/Battle/Economy/PlacementHintView.cs](../../Scripts/Presentation/Battle/Economy/PlacementHintView.cs) | 绘制建造位置是否合法及其防护提示 | PlacementHint、DrawPlacementHint |
| [Scripts/Presentation/Battle/Economy/ProductionFeedback.cs](../../Scripts/Presentation/Battle/Economy/ProductionFeedback.cs) | 显示目录生产进度与队列摘要 | UpdateCatalogProgress、ProductionSummary |
| [Scripts/Presentation/Battle/Economy/ProductionOverview.cs](../../Scripts/Presentation/Battle/Economy/ProductionOverview.cs) | 汇总生产线并支持定位生产建筑 | RefreshProductionOverview、LocateProduction |
| [Scripts/Presentation/Battle/Participants/AiMonitor.cs](../../Scripts/Presentation/Battle/Participants/AiMonitor.cs) | 显示模型延迟、单位诊断和请求统计 | UpdateAiStatus、SelectedUnitDiagnostics、SetupAiDiagnostics、UpdateAiDiagnostics |
| [Scripts/Presentation/Battle/Participants/JevUI.cs](../../Scripts/Presentation/Battle/Participants/JevUI.cs) | 配置 Jev 与 Laya 外部代理并管理本地连接入口 | LocalJevKey、SetupJev、UpdateJevProviderSetup、StartJevMatch |
| [Scripts/Presentation/Battle/Participants/ParticipantExternalIntegration.cs](../../Scripts/Presentation/Battle/Participants/ParticipantExternalIntegration.cs) | 在场景生命周期中启动、推进和停止各席位的外部代理 | StartParticipantExternalDrivers、TickParticipantExternalDrivers、StopParticipantExternalDrivers |
| [Scripts/Presentation/Battle/Participants/ParticipantModelIntegration.cs](../../Scripts/Presentation/Battle/Participants/ParticipantModelIntegration.cs) | 在游戏线程连接参与者模型运行器与当前战斗 | TickParticipantModels、StopParticipantModels |
| [Scripts/Presentation/Battle/Participants/ParticipantMonitor.cs](../../Scripts/Presentation/Battle/Participants/ParticipantMonitor.cs) | 显示各参与者控制器与模型运行状态 | SetupParticipantMonitor、UpdateParticipantMonitor |
| [Scripts/Presentation/Battle/Participants/ParticipantView.cs](../../Scripts/Presentation/Battle/Participants/ParticipantView.cs) | 按观看者身份提供颜色、联盟和可见性查询 | ControllerLabel、SetupParticipantView、UpdateParticipantView、ParticipantSpectatorInput |
| [Scripts/Presentation/Battle/Powers/AbilityPanel.cs](../../Scripts/Presentation/Battle/Powers/AbilityPanel.cs) | 排列小地图下方的技能按钮与固定槽位 | SetupAbilityPanel、LayoutAbilityPanel |
| [Scripts/Presentation/Battle/Powers/FactionsView.cs](../../Scripts/Presentation/Battle/Powers/FactionsView.cs) | 处理阵营支援的目标输入、范围绘制和状态提示 | SupportInput、DrawSupport、DrawSupportRing、UpdateSupportUI |
| [Scripts/Presentation/Battle/Powers/NukeSpectacle.cs](../../Scripts/Presentation/Battle/Powers/NukeSpectacle.cs) | 战术弹头演出：发射烟柱、飞行烟迹、白闪、震屏、冲击波、连环爆炸、蘑菇云、焦土 | UpdateNukeSpectacle、DrawNukeGround、DrawNukeAir、DrawNukeFlash |
| [Scripts/Presentation/Battle/Powers/SignalSuperweaponView.cs](../../Scripts/Presentation/Battle/Powers/SignalSuperweaponView.cs) | 绘制信号尖塔及其可见状态 | DrawSignalSpire |
| [Scripts/Presentation/Battle/Powers/StormUI.cs](../../Scripts/Presentation/Battle/Powers/StormUI.cs) | 提供风暴技能按钮、选点与世界充能表现 | SetupStormButton、BeginStorm、StormInput、UpdateStormButton |
| [Scripts/Presentation/Battle/Powers/SuperweaponPowersUI.cs](../../Scripts/Presentation/Battle/Powers/SuperweaponPowersUI.cs) | 提供超时空与防护场技能输入和建筑表现 | SetupChronoFieldButtons、BeginChrono、BeginField、ChronoFieldInput |
| [Scripts/Presentation/Battle/Powers/WarheadUI.cs](../../Scripts/Presentation/Battle/Powers/WarheadUI.cs) | 提供弹头发射输入、发射井充能及飞行表现 | SetupWarheadButton、BeginWarhead、WarheadInput、UpdateWarheadButton |
| [Scripts/Presentation/Battle/Sidebar/BattleSidebar.cs](../../Scripts/Presentation/Battle/Sidebar/BattleSidebar.cs) | 构建战斗侧栏、目录分类与手动命令区 | SectionFor、SelectCatalog、BeginGroundTarget、SetupBattleSidebar |
| [Scripts/Presentation/Battle/Sidebar/CoreAlert.cs](../../Scripts/Presentation/Battle/Sidebar/CoreAlert.cs) | 根据核心受威胁状态更新警报界面 | Update、SetupCoreAlert、UpdateCoreAlert |
| [Scripts/Presentation/Battle/Sidebar/ResourceReadout.cs](../../Scripts/Presentation/Battle/Sidebar/ResourceReadout.cs) | 侧栏资源读数的图形化呈现：资金数字、电力与兵力比例条、对局时间；标签文本仍保留 | ResourceReadout._Draw、UpdateResourceReadout |
| [Scripts/Presentation/Battle/Sidebar/ResponsiveLayout.cs](../../Scripts/Presentation/Battle/Sidebar/ResponsiveLayout.cs) | 在窗口尺寸变化时重新安排战斗界面 | ApplyResponsiveLayout |
| [Scripts/Presentation/Battle/Sidebar/SidebarDesign.cs](../../Scripts/Presentation/Battle/Sidebar/SidebarDesign.cs) | 统一目录卡片、阵营图标和侧栏文本样式 | StyleCatalogButton、SetFactionGlyph、SetCatalogContent、ShortProducer |
| [Scripts/Presentation/Battle/World/AirWarfareView.cs](../../Scripts/Presentation/Battle/World/AirWarfareView.cs) | 处理高程投影与空地单位在战场上的表现 | SurfaceHeightAtCell、AtlasSurfaceHeight、SurfaceUnproject、DrawWisp |
| [Scripts/Presentation/Battle/World/DefenseCoverageView.cs](../../Scripts/Presentation/Battle/World/DefenseCoverageView.cs) | 绘制已知防御覆盖及其图例 | DrawDefenseCoverage、DrawDefenseCoverageLegend |
| [Scripts/Presentation/Battle/World/DestructionFeedbackView.cs](../../Scripts/Presentation/Battle/World/DestructionFeedbackView.cs) | 绘制战斗残痕和单位摧毁效果 | PrepareSecondaryParticles、DrawTerrainBodiesUntil、DrawBattleScars、DrawDestructions |
| [Scripts/Presentation/Battle/World/InterceptorView.cs](../../Scripts/Presentation/Battle/World/InterceptorView.cs) | 绘制拦截机轮廓与方向 | DrawKestrel |
| [Scripts/Presentation/Battle/World/MissileDefenseView.cs](../../Scripts/Presentation/Battle/World/MissileDefenseView.cs) | 绘制反导拦截事件 | DrawInterceptions |
| [Scripts/Presentation/Battle/World/MovementFeedbackView.cs](../../Scripts/Presentation/Battle/World/MovementFeedbackView.cs) | 绘制车辙、雪尘与湿地飞溅，保持迷雾边界 | DrawMovementTracks、DrawMovementDust |
| [Scripts/Presentation/Battle/World/NavalMovementView.cs](../../Scripts/Presentation/Battle/World/NavalMovementView.cs) | 缓存分块水面、按视口更新波纹并绘制舰艇几何 | PrepareWaterGeometry、DrawWater、FrigateHullTriangles、DrawFrigate |
| [Scripts/Presentation/Battle/World/RelayView.cs](../../Scripts/Presentation/Battle/World/RelayView.cs) | 绘制中继站、占领反馈和加时提示 | DrawOvertimeBanner、DrawRelay |
| [Scripts/Presentation/Battle/World/TechSiteView.cs](../../Scripts/Presentation/Battle/World/TechSiteView.cs) | 绘制和拾取科技设施，处理工程师占领与修理命令 | DrawTechSites、EngineerTargetAt、TryEngineerOrder |
| [Scripts/Presentation/Battle/World/CrateView.cs](../../Scripts/Presentation/Battle/World/CrateView.cs) | 绘制可见奖励箱与拾取飘字 | DrawCrates |
| [Scripts/Presentation/Battle/World/WallView.cs](../../Scripts/Presentation/Battle/World/WallView.cs) | 程序化绘制相连的围墙段与铺墙预览 | DrawWall、DrawWallLineGhost |
| [Scripts/Presentation/Battle/World/BridgeView.cs](../../Scripts/Presentation/Battle/World/BridgeView.cs) | 绘制桥梁与断桥、小地图标记，处理 Ctrl+右键攻击桥梁 | DrawBridges、BridgeAtScreen、TryBridgeAttackOrder |
| [Scripts/Presentation/Battle/World/CombatShake.cs](../../Scripts/Presentation/Battle/World/CombatShake.cs) | 常规战斗的镜头微震：建筑坍塌、载具爆炸与区域爆破；无状态、只改表现 | UpdateCombatShake、BattleShake、ShakeWeight |
| [Scripts/Presentation/Campaign/CampaignMenu.cs](../../Scripts/Presentation/Campaign/CampaignMenu.cs) | 战役页面：任务列表、解锁、简报与开始任务 | ShowCampaignMenu、StartCampaignMission |
| [Scripts/Presentation/Campaign/MissionView.cs](../../Scripts/Presentation/Campaign/MissionView.cs) | 任务中的目标清单与消息横幅 | UpdateMissionView |
| [Scripts/Presentation/Battle/World/SiegeView.cs](../../Scripts/Presentation/Battle/World/SiegeView.cs) | 连接攻城演练界面并绘制炮击警告 | UpdateSiegeDrill、StartSiegeDrill、DrawSiegeWarnings |
| [Scripts/Presentation/Battle/World/VisionView.cs](../../Scripts/Presentation/Battle/World/VisionView.cs) | 绘制战争迷雾并更新小地图可见区域 | DrawSmoothFog、DrawFogSurround、DrawFogAndMinimap、MinimapVisibility |
| [Scripts/Presentation/Battle/World/WaterSheen.cs](../../Scripts/Presentation/Battle/World/WaterSheen.cs) | 水面高光层：离屏小视口里的着色器生成可平铺水纹，叠加在水面网格上；仅高画质，只改表现 | SetupWaterSheen、WaterSheenActive、DrawWaterSheen |
| [Scripts/Presentation/Camera/BattleCameraTransform.cs](../../Scripts/Presentation/Camera/BattleCameraTransform.cs) | 集中定义战场投影、反投影和初始缩放 | Unproject、Clamp、ZoomAt |
| [Scripts/Presentation/Capture/CaptureState.cs](../../Scripts/Presentation/Capture/CaptureState.cs) | 保存诊断截图所需的场景捕获状态 | Main |
| [Scripts/Presentation/Input/BattleCamera.cs](../../Scripts/Presentation/Input/BattleCamera.cs) | 处理镜头移动、缩放、旋转与边界限制 | ResetBattleCamera、ZoomBattle、ZoomBattleBy、_Input |
| [Scripts/Presentation/Input/BattleSelection.cs](../../Scripts/Presentation/Input/BattleSelection.cs) | 持有选择、编组与清理操作的界面状态 | Clear |
| [Scripts/Presentation/Input/ControlGroups.cs](../../Scripts/Presentation/Input/ControlGroups.cs) | 保存和恢复玩家控制编组 | UseControlGroup |
| [Scripts/Presentation/Input/ContextCursor.cs](../../Scripts/Presentation/Input/ContextCursor.cs) | 按悬停目标、选中单位与输入模式切换战场鼠标光标 | UpdateContextCursor、ResolveBattleCursor、ApplyCursor |
| [Scripts/Presentation/Input/ControlSettings.cs](../../Scripts/Presentation/Input/ControlSettings.cs) | 滚屏速度、摇杆式右键拖动、情境光标、平滑运动和左键下令偏好 | LoadControlSettings、BuildControlSettings、ContinuousCameraScroll |
| [Scripts/Presentation/Input/KeyBindings.cs](../../Scripts/Presentation/Input/KeyBindings.cs) | 战斗指令快捷键的可重绑定表、设置面板与侧栏按钮标签 | BattleKeys、KeyFor、LoadKeyBindings、BuildKeyBindingPanel、CaptureKeyBinding |
| [Scripts/Presentation/Input/MainInput.cs](../../Scripts/Presentation/Input/MainInput.cs) | 分发 Godot 输入事件和回放快捷操作 | _UnhandledInput、HandleReplayPlaybackInput |
| [Scripts/Presentation/Input/Ra2Controls.cs](../../Scripts/Presentation/Input/Ra2Controls.cs) | 把停止、守卫、展开与散开快捷键转成战斗操作 | StopOrder、GuardOrder、DeployOrder、ScatterOrder |
| [Scripts/Presentation/Lobby/MainMenu.cs](../../Scripts/Presentation/Lobby/MainMenu.cs) | 构建主菜单页面和快速开局入口 | SetupMainMenu、PlaceMenu、MenuLabel、MenuPage |
| [Scripts/Presentation/Lobby/MapPicker.cs](../../Scripts/Presentation/Lobby/MapPicker.cs) | 提供地图筛选、预览与选择界面 | SetupMapPicker、ShowMapPicker、MapPickerSelect、SetPickerView |
| [Scripts/Presentation/Lobby/MapScenicPreviews.cs](../../Scripts/Presentation/Lobby/MapScenicPreviews.cs) | 定位地图实景预览资源 | Main |
| [Scripts/Presentation/Lobby/MatchSetupOptions.cs](../../Scripts/Presentation/Lobby/MatchSetupOptions.cs) | 维护开局资金等对局配置选项 | StartingFundsChoice、SetStartingFunds |
| [Scripts/Presentation/Lobby/MenuBackdrop.cs](../../Scripts/Presentation/Lobby/MenuBackdrop.cs) | 绘制主菜单背景 | DrawMenuBackdrop |
| [Scripts/Presentation/Lobby/ModelProviderUI.cs](../../Scripts/Presentation/Lobby/ModelProviderUI.cs) | 定义 Jev/Laya 平台入口并隔离历史模型诊断界面 | SetupModelProviderUI、EnsureCompatibleModel、ShowModelProvider |
| [Scripts/Presentation/Lobby/ParticipantBudgetsUI.cs](../../Scripts/Presentation/Lobby/ParticipantBudgetsUI.cs) | 编辑各席位的模型请求与用量预算 | SetupParticipantBudgets、ShowParticipantBudgets、ApplyParticipantBudgets |
| [Scripts/Presentation/Lobby/ParticipantLanguage.cs](../../Scripts/Presentation/Lobby/ParticipantLanguage.cs) | 刷新参与者表单的双语文案并保持固定标识 | BindParticipantForm、RefreshParticipantLanguage |
| [Scripts/Presentation/Lobby/ParticipantLobby.cs](../../Scripts/Presentation/Lobby/ParticipantLobby.cs) | 构建多参与者席位、控制器与高级设置表单 | LobbyChoice、SetupParticipantLobby、RefreshAdvancedSettings、RefreshControllerFields |
| [Scripts/Presentation/Lobby/ParticipantPlacementUI.cs](../../Scripts/Presentation/Lobby/ParticipantPlacementUI.cs) | 编辑出生位置并同步席位颜色 | SetupParticipantPlacement、SwapPlacementSelection、RefreshParticipantPlacementColors、ShowParticipantPlacement |
| [Scripts/Presentation/Lobby/ParticipantProfilesUI.cs](../../Scripts/Presentation/Lobby/ParticipantProfilesUI.cs) | 连接模型配置表单、凭据事务和配置文件存储 | WriteParticipantJson、SetupParticipantProfiles、ShowParticipantProfiles、LoadParticipantProfileForm |
| [Scripts/Presentation/Lobby/ParticipantSpawnPreview.cs](../../Scripts/Presentation/Lobby/ParticipantSpawnPreview.cs) | 绘制并响应席位出生位置预览 | PositionFor、_Draw、_GuiInput |
| [Scripts/Presentation/Lobby/SessionSettings.cs](../../Scripts/Presentation/Lobby/SessionSettings.cs) | 加载和保存本地会话设置 | LoadSessionSettings、SaveSessionSettings |
| [Scripts/Presentation/Rendering/AegisDrawing.cs](../../Scripts/Presentation/Rendering/AegisDrawing.cs) | 绘制 Aegis 装置并计算命中轮廓 | DrawAegisArt |
| [Scripts/Presentation/Rendering/ArmoredVehicleDrawing.cs](../../Scripts/Presentation/Rendering/ArmoredVehicleDrawing.cs) | 绘制坦克装甲、炮口与信号效果 | DrawSignalFocus、DrawStationaryArmor、TankMuzzleOffset、DrawBattleTankArt |
| [Scripts/Presentation/Rendering/BattleGrade.cs](../../Scripts/Presentation/Rendering/BattleGrade.cs) | 战场后处理层：按地貌与昼夜调色，高画质下泛光与暗角；只改表现 | SetupBattleGrade、UpdateBattleGrade、GradeFor |
| [Scripts/Presentation/Rendering/BattleLights.cs](../../Scripts/Presentation/Rendering/BattleLights.cs) | 战场动态光照：按模拟事件摆放点光源池，单位图集带法线贴图；仅高画质，只改表现 | SetupBattleLights、UpdateBattleLights、Lit、BattleLightsActive |
| [Scripts/Presentation/Rendering/BattleRenderAdapter.cs](../../Scripts/Presentation/Rendering/BattleRenderAdapter.cs) | 定义战斗渲染器与场景绘制函数之间的接口 | Main |
| [Scripts/Presentation/Rendering/BattleRenderer.cs](../../Scripts/Presentation/Rendering/BattleRenderer.cs) | 按稳定顺序提交单位绘制并处理遮挡与覆盖层 | OrderUnits、DrawUnits |
| [Scripts/Presentation/Rendering/BattleTerrain.cs](../../Scripts/Presentation/Rendering/BattleTerrain.cs) | 把缓存地形几何提交到战场画布 | RefreshTerrainStyle、DrawTerrainRamps、DrawContactShadow、DrawTerrainSurface |
| [Scripts/Presentation/Rendering/CityDistrictLayout.cs](../../Scripts/Presentation/Rendering/CityDistrictLayout.cs) | 缓存只读地形派生的城市支路、净空、街边庭院和停车装卸标线 | Build、Roads、RoadClearance、Markings |
| [Scripts/Presentation/Rendering/CoastPresentation.cs](../../Scripts/Presentation/Rendering/CoastPresentation.cs) | 准备并绘制连续岸线表现 | PrepareCoastPresentation、DrawContinuousCoast |
| [Scripts/Presentation/Rendering/ConstructionDrawing.cs](../../Scripts/Presentation/Rendering/ConstructionDrawing.cs) | 缓存并绘制建筑施工、生产、供电、维修与受损状态 | PrepareBuildingVisualStates、DrawBuildingBody、DrawBuildingActivity、DrawConstructionSite |
| [Scripts/Presentation/Rendering/BuildingAnimation.cs](../../Scripts/Presentation/Rendering/BuildingAnimation.cs) | 建筑环境动画：反应环与蒸汽、矿厂传送带与卸矿、兵营与无人机坞灯光、受损火焰、施工焊花 | DrawBuildingAmbience、DrawRefineryDelivery、DrawBuildingFlames、DrawConstructionSparks |
| [Scripts/Presentation/Rendering/CruiseMissileDrawing.cs](../../Scripts/Presentation/Rendering/CruiseMissileDrawing.cs) | 绘制巡航导弹与对应载具表现 | DrawAtlas、DrawCruiseMissiles |
| [Scripts/Presentation/Rendering/DefenseTurretDrawing.cs](../../Scripts/Presentation/Rendering/DefenseTurretDrawing.cs) | 绘制防御炮塔、炮口与点击轮廓：渲染底座加 32 方向炮头，缺素材时程序绘制 | TurretMuzzle、TurretHit、DrawDefenseTurret、DrawDefenseTurretArt |
| [Scripts/Presentation/Rendering/DirectionalAtlas.cs](../../Scripts/Presentation/Rendering/DirectionalAtlas.cs) | 加载并校验方向图集，提供帧区域与 alpha 命中查询；ArtImages 为压缩纹理提供可读的 CPU 副本 | Load、Hit、ArtImages.AlphaMask |
| [Scripts/Presentation/Rendering/DroneBodyCache.cs](../../Scripts/Presentation/Rendering/DroneBodyCache.cs) | 烘焙、复用并释放无人机机体图像缓存 | BakeDroneBodies、DrawCachedDrone、DrawDroneBody |
| [Scripts/Presentation/Rendering/EffectGround.cs](../../Scripts/Presentation/Rendering/EffectGround.cs) | 绘制位于单位下方的区域效果地面层 | EffectBasis、DrawEffectGround |
| [Scripts/Presentation/Rendering/EnvironmentArt.cs](../../Scripts/Presentation/Rendering/EnvironmentArt.cs) | 加载环境美术并构建地面、水域和气氛装饰 | LoadEnvironmentArt、BuildWaterSurround、DrawWaterSurround、BuildEnvironmentArt |
| [Scripts/Presentation/Rendering/FactionAircraftAtlas.cs](../../Scripts/Presentation/Rendering/FactionAircraftAtlas.cs) | 加载各阵营飞行器图集并绘制方向帧 | AircraftLightTexture、LoadFactionAircraftAtlases、LoadBodyAtlas、DrawRenderedBody |
| [Scripts/Presentation/Rendering/FactionArt.cs](../../Scripts/Presentation/Rendering/FactionArt.cs) | 加载阵营建筑素材（含按占地渲染的建筑、锚点与炮头图集）并表现超级武器充能 | LoadFactionArt、LoadShapedBuildingArt、ShapedAnchor、DrawSuperweaponCharge |
| [Scripts/Presentation/Rendering/FactionArtilleryAtlas.cs](../../Scripts/Presentation/Rendering/FactionArtilleryAtlas.cs) | 绘制阵营火炮图集、后坐与炮口 | LoadFactionArtilleryAtlases、FactionSiegeMuzzle、ArtilleryRecoil、FactionArtilleryHit |
| [Scripts/Presentation/Rendering/FactionHarvesterAtlas.cs](../../Scripts/Presentation/Rendering/FactionHarvesterAtlas.cs) | 绘制阵营矿车方向图集并处理命中 | LoadFactionHarvesterAtlases、DrawFactionHarvester、FactionHarvesterHit |
| [Scripts/Presentation/Rendering/FactionRepairAtlas.cs](../../Scripts/Presentation/Rendering/FactionRepairAtlas.cs) | 绘制阵营维修车方向图集并处理命中 | LoadFactionRepairAtlases、DrawFactionRepair、FactionRepairHit |
| [Scripts/Presentation/Rendering/FactionTankAtlas.cs](../../Scripts/Presentation/Rendering/FactionTankAtlas.cs) | 加载分层坦克图集并协调车体、炮塔方向和锚点 | LoadFactionTankAtlases、TankDirectionIndex、TankArtPoint、DrawFactionTank |
| [Scripts/Presentation/Rendering/HealthOverlays.cs](../../Scripts/Presentation/Rendering/HealthOverlays.cs) | 在单位绘制后提交生命值等覆盖层 | DrawHealthOverlays |
| [Scripts/Presentation/Rendering/InfantryAnimation.cs](../../Scripts/Presentation/Rendering/InfantryAnimation.cs) | 加载步兵动画图集，按移动、开火、待命与阵亡选帧并淡出躯体 | LoadInfantryAnimations、DrawInfantryAnimated、DrawInfantryCorpse |
| [Scripts/Presentation/Rendering/InfantryDrawing.cs](../../Scripts/Presentation/Rendering/InfantryDrawing.cs) | 绘制步兵关节、瞄准和炮口表现 | InfantryJointTexture、InfantryAim、InfantryMuzzleOffset、DrawInfantryArt |
| [Scripts/Presentation/Rendering/LandscapeRenderer.cs](../../Scripts/Presentation/Rendering/LandscapeRenderer.cs) | 构建并按遮挡顺序绘制世界图集中的树木与建筑 | BuildLandscape、DrawLandscapeGround、DrawLandscapeBehind、DrawLandscapeTree |
| [Scripts/Presentation/Rendering/MovementFeedbackCache.cs](../../Scripts/Presentation/Rendering/MovementFeedbackCache.cs) | 按实际位移维护有上限的车辙与地表粒子缓存 | Observe、Clear |
| [Scripts/Presentation/Rendering/OrderPathDrawing.cs](../../Scripts/Presentation/Rendering/OrderPathDrawing.cs) | 绘制选中单位的排队命令与圆滑路径 | DrawRoundedRoute、DrawSelectedOrderPaths、DrawOrderStep |
| [Scripts/Presentation/Rendering/OreDrawing.cs](../../Scripts/Presentation/Rendering/OreDrawing.cs) | 绘制矿点、矿田范围与资源外观 | BuildOreArt、DrawOreDeposit、DrawOreField |
| [Scripts/Presentation/Rendering/ParticipantMarkers.cs](../../Scripts/Presentation/Rendering/ParticipantMarkers.cs) | 绘制席位颜色、所属方徽记与图例 | DrawSeatMarker、DrawSeatBadge、DrawSeatLegend |
| [Scripts/Presentation/Rendering/ProjectedQuadDrawing.cs](../../Scripts/Presentation/Rendering/ProjectedQuadDrawing.cs) | 把投影后的四边形提交给画布 | DrawProjectedQuad |
| [Scripts/Presentation/Rendering/SelectionMarkers.cs](../../Scripts/Presentation/Rendering/SelectionMarkers.cs) | 绘制单位选中标记 | DrawSelectionMarker |
| [Scripts/Presentation/Rendering/SentinelDrawing.cs](../../Scripts/Presentation/Rendering/SentinelDrawing.cs) | 绘制 Sentinel 阵列并计算点击轮廓 | SentinelHit、DrawSentinelArt |
| [Scripts/Presentation/Rendering/ShipyardDrawing.cs](../../Scripts/Presentation/Rendering/ShipyardDrawing.cs) | 按岸线方向绘制船厂结构 | ShipyardDirection、ShipyardPoint、DrawShipyard |
| [Scripts/Presentation/Rendering/SiegeCrawlerDrawing.cs](../../Scripts/Presentation/Rendering/SiegeCrawlerDrawing.cs) | 绘制攻城载具装甲、线条与炮口 | SiegeMuzzleOffset、DrawSiegeLines、DrawSiegePlates、DrawSiegeCrawler |
| [Scripts/Presentation/Rendering/SiegeProjectileDrawing.cs](../../Scripts/Presentation/Rendering/SiegeProjectileDrawing.cs) | 绘制攻城弹道中的飞行炮弹 | DrawSiegeProjectiles |
| [Scripts/Presentation/Rendering/TacticalBackdrop.cs](../../Scripts/Presentation/Rendering/TacticalBackdrop.cs) | 绘制菜单插画缺失时的中性背景 | DrawTacticalBackdrop |
| [Scripts/Presentation/Rendering/TankPoseCache.cs](../../Scripts/Presentation/Rendering/TankPoseCache.cs) | 烘焙并复用坦克姿态，退出时释放缓存纹理 | DrawCachedTank、BakeTankPose、DisposeTankPoses |
| [Scripts/Presentation/Rendering/UnitPoseCache.cs](../../Scripts/Presentation/Rendering/UnitPoseCache.cs) | 插值绘制位置与朝向，并按实际位移累计履带距离 | CaptureBeforeTick、BeginFrame、TravelDistance、Heading |
| [Scripts/Presentation/Rendering/TerrainGeometryCache.cs](../../Scripts/Presentation/Rendering/TerrainGeometryCache.cs) | 拥有地形几何与复用缓冲，按世界和地图状态失效重建 | Ensure、Invalidate、BuildTerrainVariation |
| [Scripts/Presentation/Rendering/UtilityVehicleDrawing.cs](../../Scripts/Presentation/Rendering/UtilityVehicleDrawing.cs) | 绘制辅助车辆的程序化外观 | DrawUtilityVehicle |
| [Scripts/Presentation/Rendering/GraphicsQuality.cs](../../Scripts/Presentation/Rendering/GraphicsQuality.cs) | 画质档位（标准 / 高）：4× 二维抗锯齿与次级粒子预算；只改表现 | LoadGraphicsQuality、ApplyGraphicsQuality、BuildGraphicsQualitySetting |
| [Scripts/Presentation/Rendering/ImpactMaterials.cs](../../Scripts/Presentation/Rendering/ImpactMaterials.cs) | 按命中对象与地表区分命中效果、炮弹落地火球与地面焦痕 | ClassifyImpact、DrawMaterialImpact、DrawScorches |
| [Scripts/Presentation/Rendering/WeaponFeedback.cs](../../Scripts/Presentation/Rendering/WeaponFeedback.cs) | 保留射击尾迹并绘制枪口、直射弹道与受限亮度的命中 | CaptureWeaponFeedback、ShotMuzzle、DrawImpact、DrawDirectShot |
| [Scripts/Presentation/Rendering/WorldLabelRenderer.cs](../../Scripts/Presentation/Rendering/WorldLabelRenderer.cs) | 为世界标签安排位置和引线，避免碰撞与交叉 | LeaderEnd、LeadersCross、LeaderCrossesBox、Draw |
| [Scripts/Presentation/Rendering/WorldLabels.cs](../../Scripts/Presentation/Rendering/WorldLabels.cs) | 从当前战场收集建筑标签并与 HUD 遮挡区域协调 | HoveredBuildingLabel、WorldLabel |
| [Scripts/Presentation/Replay/ReplayBrowser.cs](../../Scripts/Presentation/Replay/ReplayBrowser.cs) | 列出录制并提供选择、播放和管理入口 | SetupReplayBrowser、ShowReplayBrowser、UpdateReplaySelection、SelectReplayRow |
| [Scripts/Presentation/Replay/ReplayComparisonPanel.cs](../../Scripts/Presentation/Replay/ReplayComparisonPanel.cs) | 显示两份录制的汇总比较 | SetupReplayComparisonPanel、CompareNewestReplays、CopyReplayComparison、ToggleReplayComparison |
| [Scripts/Presentation/Replay/ReplayDiagnosticsPanel.cs](../../Scripts/Presentation/Replay/ReplayDiagnosticsPanel.cs) | 显示回放诊断包并复制问题摘要 | SetupReplayDiagnosticsPanel、ShowReplayDiagnostics、ToggleReplayDiagnostics、CopyReplayDiagnosticsSummary |
| [Scripts/Presentation/Replay/ReplayDiffPanel.cs](../../Scripts/Presentation/Replay/ReplayDiffPanel.cs) | 显示回放差异并跳转到首次分歧 | SetupReplayDiffPanel、ShowReplayDiff、JumpToReplayDivergence、CopyReplayDiffSummary |
| [Scripts/Presentation/Replay/ReplayOrdersPanel.cs](../../Scripts/Presentation/Replay/ReplayOrdersPanel.cs) | 列出外部输入时间线并关联当前回放位置 | SetupReplayOrdersPanel、ToggleReplayOrders、BuildReplayOrderRows、NearestVisibleOrderIndex |
| [Scripts/Presentation/Replay/ReplayTimelineGeometry.cs](../../Scripts/Presentation/Replay/ReplayTimelineGeometry.cs) | 在 tick、缩放区间与屏幕位置之间换算 | ZoomSpans、Span、ViewStart、XForTick |
| [Scripts/Presentation/Replay/ReplayUiController.cs](../../Scripts/Presentation/Replay/ReplayUiController.cs) | 连接录制、保存、播放、跳转与回放界面 | ToggleReplayRecording、AutoSaveRecording、StopReplayRecording、ToggleReplayPlayback |
| [Scripts/Presentation/Replay/ReplayUiState.cs](../../Scripts/Presentation/Replay/ReplayUiState.cs) | 集中保存回放控件和传输操作共享的状态 | ReplayUiState |
| [Scripts/Presentation/Runtime/BattleTransition.cs](../../Scripts/Presentation/Runtime/BattleTransition.cs) | 退出旧世界的录制与异步工作，再绑定新世界和界面 | TransitionBattle |
| [Scripts/Presentation/Runtime/FrameMetrics.cs](../../Scripts/Presentation/Runtime/FrameMetrics.cs) | 持有游戏线程的帧耗时与分阶段分配统计 | FrameMetrics |
| [Scripts/Presentation/Runtime/MainRuntime.cs](../../Scripts/Presentation/Runtime/MainRuntime.cs) | 在 Godot 帧回调中协调输入状态、固定步模拟和界面刷新 | _Process、PauseAfterDestruction |
| [Scripts/Presentation/Runtime/ModelDecisionView.cs](../../Scripts/Presentation/Runtime/ModelDecisionView.cs) | 在场景中安排单批模型请求并应用已授权结果 | ApplyCompletedDecision、ScheduleDecision |
| [Scripts/Presentation/Shared/BattlefieldPreview.cs](../../Scripts/Presentation/Shared/BattlefieldPreview.cs) | 直接从真实地图数据绘制大厅战术预览 | Noise、CellAt、TerrainAt、_Draw |
| [Scripts/Presentation/Shared/CatalogGlyph.cs](../../Scripts/Presentation/Shared/CatalogGlyph.cs) | 在目录卡片中绘制矢量符号与图集缩略图 | SetBuildingTexture、VisibleRegion、SetAtlas、GroundPlate |
| [Scripts/Presentation/Shared/CatalogProgress.cs](../../Scripts/Presentation/Shared/CatalogProgress.cs) | 绘制紧凑的目录进度条和时钟式生产遮罩 | _Draw |
| [Scripts/Presentation/Shared/DefenseGuidance.cs](../../Scripts/Presentation/Shared/DefenseGuidance.cs) | 只依据本方和可见敌情生成建议，不自动下令 | Observe、Heading、Counter、Debrief |
| [Scripts/Presentation/Shared/DestructionDrawing.cs](../../Scripts/Presentation/Shared/DestructionDrawing.cs) | 绘制可复用的摧毁闪光、烟尘、冲击环与 Blender 爆炸逐帧 | Draw |
| [Scripts/Presentation/Shared/DestructionPreview.cs](../../Scripts/Presentation/Shared/DestructionPreview.cs) | 提供摧毁效果的交互预览场景 | _UnhandledInput、_Draw |
| [Scripts/Presentation/Shared/EffectArt.cs](../../Scripts/Presentation/Shared/EffectArt.cs) | 以模拟时间和显式参数绘制可复现的区域特效 | VaporIndices、Vapor、Noise、Loop |
| [Scripts/Presentation/Shared/Localization.cs](../../Scripts/Presentation/Shared/Localization.cs) | 加载双语文本表并对接领域翻译目录 | Load、SetLanguage、LoadTable、Parse |
| [Scripts/Presentation/Shared/LocalizationFont.cs](../../Scripts/Presentation/Shared/LocalizationFont.cs) | 为界面配置 CJK 字体与绘制字号 | ApplyFont |
| [Scripts/Presentation/Shared/LocalizationUI.cs](../../Scripts/Presentation/Shared/LocalizationUI.cs) | 维护控件与翻译来源的绑定，语言切换时刷新动态文本 | Bind、BindRender、SetText、GetText |
| [Scripts/Presentation/Shared/MusicSynthesis.cs](../../Scripts/Presentation/Shared/MusicSynthesis.cs) | 合成循环环境音乐的采样数据 | Render |
| [Scripts/Presentation/Shared/OrderedQuadBatch.cs](../../Scripts/Presentation/Shared/OrderedQuadBatch.cs) | 按遮挡边界批量提交固定容量的有序面片与线段 | OrderedQuadBatch、OrderedLineBatch、Add、Flush |
| [Scripts/Presentation/Shared/ProjectedQuadBatch.cs](../../Scripts/Presentation/Shared/ProjectedQuadBatch.cs) | 复用精确长度的投影面片数组以降低绘制分配 | ProjectedQuadBatch、Add、Flush |
| [Scripts/Presentation/Shared/TerrainPalette.cs](../../Scripts/Presentation/Shared/TerrainPalette.cs) | 为实景与预览共享地形风格颜色 | Ground、Shore、Band、Rock |
| [Scripts/Presentation/Shared/UiPalette.cs](../../Scripts/Presentation/Shared/UiPalette.cs) | 定义界面专用颜色，独立于队伍与战斗标记 | UiPalette |
| [Scripts/Presentation/Shared/UnitArtPalette.cs](../../Scripts/Presentation/Shared/UnitArtPalette.cs) | 缓存单位美术常量色，避免每帧重复解析 | UnitArtPalette |
| [Scripts/Presentation/Training/NavalTraining.cs](../../Scripts/Presentation/Training/NavalTraining.cs) | 连接海军训练场景、进度和教学界面 | StartNavalTraining、UpdateNavalTraining、UpdateNavalTrainingUI |
| [Scripts/Presentation/Training/Tutorial.cs](../../Scripts/Presentation/Training/Tutorial.cs) | 连接入门教学进度与场景界面 | StartTutorial、UpdateTutorialUI |

## Scripts/Replay

| 文件 | 职责 | 阅读入口 |
| --- | --- | --- |
| [Scripts/Replay/ReplayComparison.cs](../../Scripts/Replay/ReplayComparison.cs) | 汇总两份回放的结果、动作构成和时间线差异 | Outcome、Build、LongestGap、PerMinute |
| [Scripts/Replay/ReplayComparisonCli.cs](../../Scripts/Replay/ReplayComparisonCli.cs) | 为回放比较提供命令行入口和退出状态 | Run |
| [Scripts/Replay/ReplayDiagnostics.cs](../../Scripts/Replay/ReplayDiagnostics.cs) | 把首次分歧和关联输入写成可排查的诊断包 | Write |
| [Scripts/Replay/ReplayDiagnosticsModels.cs](../../Scripts/Replay/ReplayDiagnosticsModels.cs) | 定义回放诊断包和可复制的分歧摘要 | Summary |
| [Scripts/Replay/ReplayDiagnosticsReader.cs](../../Scripts/Replay/ReplayDiagnosticsReader.cs) | 加载诊断包并生成报告所需的简短说明 | Load、Newest、Summary |
| [Scripts/Replay/ReplayDiff.cs](../../Scripts/Replay/ReplayDiff.cs) | 按哈希采样和输入窗口定位两份录制的首个差异 | Summary、Build、Window |
| [Scripts/Replay/ReplayFileVerifier.cs](../../Scripts/Replay/ReplayFileVerifier.cs) | 从文件驱动回放验证并输出命令行结果 | Run |
| [Scripts/Replay/ReplayRunner.cs](../../Scripts/Replay/ReplayRunner.cs) | 重建录制世界并按历史协议应用输入，验证确定性 | ValidateVersion、CreateWorld、ApplyEntry、RecordAndVerify |
| [Scripts/Replay/ReplaySession.cs](../../Scripts/Replay/ReplaySession.cs) | 维护回放游标、跳转、逐步推进和首次哈希分歧 | ReplaySession 构造函数、Step、SeekTo、CheckHashes |
| [Scripts/Replay/SkirmishCompare.cs](../../Scripts/Replay/SkirmishCompare.cs) | 汇总两轮脚本对战的胜负、时间和录制差异 | Parse、ReadRecording、DescribeInputs、Build |

## Scripts 根入口

| 文件 | 职责 | 阅读入口 |
| --- | --- | --- |
| [Scripts/Simulation.cs](../../Scripts/Simulation.cs) | 战斗世界的状态容器与固定步长主循环，协调经济、单位行为和延迟伤害结算 | Simulation 构造函数、Tick、TickWorldSystems、TickUnit |

## Scripts/Simulation

| 文件 | 职责 | 阅读入口 |
| --- | --- | --- |
| [Scripts/Simulation/OfficeCombat.cs](../../Scripts/Simulation/OfficeCombat.cs) | 办公楼窗户射击、海陆空攻楼射位、棱镜蓄能、弹药与坍塌结算 | AttackOffice、TickGarrisonWeapons、QueueOfficeShellDamage、ResolveOfficeDamage |
| [Scripts/Simulation/OfficeSimulation.cs](../../Scripts/Simulation/OfficeSimulation.cs) | 执行驻军命令、到门转移、撤离与按席位保存的侦察记忆 | EnterOffice、EvacuateOffice、ObserveOffice、RememberOfficeStates |
| [Scripts/Simulation/OfficeGarrison.cs](../../Scripts/Simulation/OfficeGarrison.cs) | 维护独立办公楼的乘员归属、原子进出与坍塌损失边界 | CanEnter、TryEnter、Evacuate、ResolveDamage |
| [Scripts/Simulation/AiReconsideration.cs](../../Scripts/Simulation/AiReconsideration.cs) | 捕获 AI 请求时的态势并判断结果返回前是否需要重审 | SenseAiContext、BeginAiRequest、ConfirmAiReview、AiReviewReason |
| [Scripts/Simulation/AirDefensePlacement.cs](../../Scripts/Simulation/AirDefensePlacement.cs) | 为防空建筑提供候选位置 | AirDefenseSites |
| [Scripts/Simulation/AirDefenseSiteRanker.cs](../../Scripts/Simulation/AirDefenseSiteRanker.cs) | 对防空候选位置按防护价值排序 | Rank |
| [Scripts/Simulation/AirWarfare.cs](../../Scripts/Simulation/AirWarfare.cs) | 实现空军目标、编队、出厂与空地战斗相关规则 | NearbyAirFocusTarget、QueueFragmentation、ProductionExitReaches、CanSetRally |
| [Scripts/Simulation/ComputerOffices.cs](../../Scripts/Simulation/ComputerOffices.cs) | 依据可见办公楼安排驻军、撤离与攻楼；保留手动和模型任务 | TickComputerOffices |
| [Scripts/Simulation/ComputerBaseDefense.cs](../../Scripts/Simulation/ComputerBaseDefense.cs) | 在可见威胁下安排电脑部队守卫基地，丢失接触后结束任务 | TickComputerBaseDefense |
| [Scripts/Simulation/ComputerDefense.cs](../../Scripts/Simulation/ComputerDefense.cs) | 根据观察到的威胁规划电脑地面、防空与反导建设 | GroundDefenseTarget、HomeGuardTarget、PlannedGroundDefense、PlannedPhotonDefense |
| [Scripts/Simulation/ComputerMedicalSupport.cs](../../Scripts/Simulation/ComputerMedicalSupport.cs) | 为受损军队安排付费医疗补充，避免被可选科技预算阻塞 | RecruitRecoveryMedic |
| [Scripts/Simulation/ComputerMining.cs](../../Scripts/Simulation/ComputerMining.cs) | 按已知可达矿区和扩张状态确定电脑矿车需求 | ComputerHarvesterTarget |
| [Scripts/Simulation/ComputerNavy.cs](../../Scripts/Simulation/ComputerNavy.cs) | 判断海军经济条件并规划船厂与舰队生产 | PlannedShipyard、RecruitComputerNavy |
| [Scripts/Simulation/ComputerSupport.cs](../../Scripts/Simulation/ComputerSupport.cs) | 为电脑支援技能选择可见目标并计算施放预算 | DefensiveSuppression、ComputerSupportTarget、ComputerSupportReserve |
| [Scripts/Simulation/ComputerTechnologyBudget.cs](../../Scripts/Simulation/ComputerTechnologyBudget.cs) | 按存活及排队兵种决定车辆补充与科技储备 | ComputerVehicleChoice、ComputerTechnologyReserve |
| [Scripts/Simulation/Crowding.cs](../../Scripts/Simulation/Crowding.cs) | 构建空间邻域、编队槽位与局部避让，减少单位拥堵；按世界规则给出单位碰撞半径（revision 34 车辆 1.05 格） | BodyRadius、FormationSlots、RebuildCrowdBuckets、FindTrafficNeighbors、TrafficStep |
| [Scripts/Simulation/DefenseCoverage.cs](../../Scripts/Simulation/DefenseCoverage.cs) | 从已探索地形估计防御覆盖，避免读取隐藏敌情 | DefenseCoverage |
| [Scripts/Simulation/LocalCounterattack.cs](../../Scripts/Simulation/LocalCounterattack.cs) | 记录受击警觉并在固定半径内自动反击、回位 | NoticeLocalAttack、TickLocalCounterattacks |
| [Scripts/Simulation/DestructionFeedback.cs](../../Scripts/Simulation/DestructionFeedback.cs) | 执行伤害并记录摧毁反馈，区分领域结果与观测计数 | ApplyDamage |
| [Scripts/Simulation/Difficulty.cs](../../Scripts/Simulation/Difficulty.cs) | 定义难度压力参数并保持旧存档中的枚举数值 | Get |
| [Scripts/Simulation/DroneService.cs](../../Scripts/Simulation/DroneService.cs) | 寻找有电且可达的维护设施，处理无人机与舰艇付费维修 | TickDroneService、ContinueDroneService |
| [Scripts/Simulation/EconomyModels.cs](../../Scripts/Simulation/EconomyModels.cs) | 定义矿藏、经济与射击事件的运行态数据 | OreGrade、Ore、Economy、Shot |
| [Scripts/Simulation/EconomyRecovery.cs](../../Scripts/Simulation/EconomyRecovery.cs) | 寻找可达矿藏并通过采矿、出售和交付恢复经济 | AssignMining、SellBuilding、ReserveRecoveryFunds |
| [Scripts/Simulation/Expansion.cs](../../Scripts/Simulation/Expansion.cs) | 计算建造与采矿范围并执行电脑扩张规划 | BuildAreas、AssignOreGrades、ExpandComputer |
| [Scripts/Simulation/ExpansionRecovery.cs](../../Scripts/Simulation/ExpansionRecovery.cs) | 通过正常建造与实际回收款恢复失去收入的扩张经济 | TryRecoverMiningExpansion |
| [Scripts/Simulation/FactionTechnology.cs](../../Scripts/Simulation/FactionTechnology.cs) | 按阵营能力规划电脑科技与超级武器设施 | ComputerPlan、PlannedFactionSuperweapon |
| [Scripts/Simulation/ForcedFire.cs](../../Scripts/Simulation/ForcedFire.cs) | revision 30：玩家显式攻击专一追击、Ctrl/Cmd 向己方或盟友开火、攻城单位炮击地面点 | FocusedPlayerAttack、CanAttackGround、TickGroundAttack |
| [Scripts/Simulation/StructureFootprints.cs](../../Scripts/Simulation/StructureFootprints.cs) | revision 31：建筑按 Content.Footprint 阻挡整片格子，出口、交货与工程师到达从占地边缘起算 | Occupies、StructureCells、CollectStructureCells、CurrentStructureCells、StructureReach |
| [Scripts/Simulation/VehicleMotion.cs](../../Scripts/Simulation/VehicleMotion.cs) | revision 31：地面车辆按种类转向速率转动车体，急转先原地调头，再沿短加速斜坡提速 | TurnsLikeVehicle、TurnRate、TurnHull |
| [Scripts/Simulation/Factions.cs](../../Scripts/Simulation/Factions.cs) | 定义阵营身份、说明和技能选择映射 | Description、CastSupport、TickSupport |
| [Scripts/Simulation/GroundRecovery.cs](../../Scripts/Simulation/GroundRecovery.cs) | 结束地面单位撤退休整并恢复战斗任务 | FinishGroundRecovery |
| [Scripts/Simulation/GroundRelayMission.cs](../../Scripts/Simulation/GroundRelayMission.cs) | 给符合条件的部队安排中继站任务和枯竭经济恢复 | ContinueRelayAssault、NeedsRelayMiningRecovery、AssignRelayAssault |
| [Scripts/Simulation/GroundStandingOrders.cs](../../Scripts/Simulation/GroundStandingOrders.cs) | 为闲置电脑地面单位补充常驻任务，保留显式命令优先级 | TickGroundStandingOrders |
| [Scripts/Simulation/HierarchicalPath.cs](../../Scripts/Simulation/HierarchicalPath.cs) | 构建分层寻路图、簇入口与阻挡版本缓存 | FindPathSmart、FindPathHierarchical、PrepareRouteClusters、ExploreCluster |
| [Scripts/Simulation/HybridAi.cs](../../Scripts/Simulation/HybridAi.cs) | 在外部指挥之间运行本地反应，并释放过期模型待命 | TickHybridAi、ReleaseExpiredModelStandby、RuleOrder |
| [Scripts/Simulation/Interceptor.cs](../../Scripts/Simulation/Interceptor.cs) | 为拦截机维护本地常驻任务 | TickInterceptorStandingOrder |
| [Scripts/Simulation/MiningProduction.cs](../../Scripts/Simulation/MiningProduction.cs) | 选择适合新矿车的生产建筑，保留现有玩家任务 | PreferredMiningProducer |
| [Scripts/Simulation/MissileDefense.cs](../../Scripts/Simulation/MissileDefense.cs) | 推进来袭导弹探测与拦截规则 | TickMissileDefense |
| [Scripts/Simulation/MissilePositioning.cs](../../Scripts/Simulation/MissilePositioning.cs) | 为导弹单位寻找适合交战的阵位 | TryPositionMissile |
| [Scripts/Simulation/MissileStandingOrders.cs](../../Scripts/Simulation/MissileStandingOrders.cs) | 推进导弹单位的本地常驻任务 | TickMissileStandingOrder |
| [Scripts/Simulation/NavalMovement.cs](../../Scripts/Simulation/NavalMovement.cs) | 定义海面可通行性、岸线与海军接近目标位置 | CanMoveTo |
| [Scripts/Simulation/NavalPatrol.cs](../../Scripts/Simulation/NavalPatrol.cs) | 根据公共岸线和探索状态给电脑舰队安排巡逻 | TryPatrolComputerNavy |
| [Scripts/Simulation/NavalStandingOrders.cs](../../Scripts/Simulation/NavalStandingOrders.cs) | 推进舰艇常驻作战与移动任务 | TickNavalStandingOrder |
| [Scripts/Simulation/OreFields.cs](../../Scripts/Simulation/OreFields.cs) | 为新对局扩展矿田，已保存的矿藏位置与半径保持原样 | ExpandOreFields |
| [Scripts/Simulation/ParticipantReplayControls.cs](../../Scripts/Simulation/ParticipantReplayControls.cs) | 记录参与者手动控制与运输等操作，保留回放所需参数 | GuardPlayerUnit、LoadPlayerTransport、UnloadPlayerTransport、RecordParticipantControl |
| [Scripts/Simulation/ParticipantSimulation.cs](../../Scripts/Simulation/ParticipantSimulation.cs) | 构造多参与者战场、出生布局与席位生命周期 | StartForMap、Name、Create、EnemyBase |
| [Scripts/Simulation/ParticipantStrategy.cs](../../Scripts/Simulation/ParticipantStrategy.cs) | 保存和应用参与者战略选择及模型用量 | ApplyStrategy |
| [Scripts/Simulation/PhotonArray.cs](../../Scripts/Simulation/PhotonArray.cs) | 推进光子阵列的目标选择与武器行为 | TickPhotonArray |
| [Scripts/Simulation/PlacementHint.cs](../../Scripts/Simulation/PlacementHint.cs) | 根据已知威胁生成建造位置提示 | KnownGroundThreatAt |
| [Scripts/Simulation/PlayerBaseDefense.cs](../../Scripts/Simulation/PlayerBaseDefense.cs) | 维护玩家本地基地防御反应 | TickPlayerBaseDefense、TickLocalBaseDefense |
| [Scripts/Simulation/PrismTank.cs](../../Scripts/Simulation/PrismTank.cs) | 执行棱镜坦克开火与关联伤害规则 | FirePrismTank |
| [Scripts/Simulation/RefineryRally.cs](../../Scripts/Simulation/RefineryRally.cs) | 校验炼矿厂集结点并关联可达矿藏 | RefineryCanReach、RefineryRallyOre、SetRefineryRally |
| [Scripts/Simulation/Relay.cs](../../Scripts/Simulation/Relay.cs) | 推进中继站占领、视野与资源枯竭后的加时规则；revision 33 起加时期间核心禁修 | TickOvertime、OvertimeBlocksRepair、TickRelay、RevealRelay |
| [Scripts/Simulation/ReadyStructures.cs](../../Scripts/Simulation/ReadyStructures.cs) | 红警式侧栏建造：先付费建成，就绪后放置（revision 24） | StructureLane、PrepareStructure、PlaceStructure、CancelPreparedStructure |
| [Scripts/Simulation/RadarAndOre.cs](../../Scripts/Simulation/RadarAndOre.cs) | revision 25：雷达站决定玩家战场地图，矿藏按品位再生 | RadarOnline、OreCapacity、RegrowOre |
| [Scripts/Simulation/TechSites.cs](../../Scripts/Simulation/TechSites.cs) | revision 26：工程师占领或修理建筑，中立油井与野战医院 | PlaceTechSites、TickEngineers、TickTechSites、TickComputerEngineers |
| [Scripts/Simulation/Crates.cs](../../Scripts/Simulation/Crates.cs) | revision 27：确定性掉落的奖励箱与地面单位拾取 | TickCrates、SpawnCrate、CollectCrate |
| [Scripts/Simulation/Walls.cs](../../Scripts/Simulation/Walls.cs) | revision 28：围墙直线放置与电脑破墙 | WallLineCells、PlaceWallLine、TickWallBreach |
| [Scripts/Simulation/Bridges.cs](../../Scripts/Simulation/Bridges.cs) | revision 29：狭窄水道上可摧毁、可修复的桥梁 | PlaceBridges、AttackBridge、TickBridgeAttack、DamageBridgesAt、RepairBridge |
| [Scripts/Simulation/Crush.cs](../../Scripts/Simulation/Crush.cs) | 碾压：行驶中的坦克、棱镜坦克与矿车压死敌方步兵（revision 35） | CanCrush、ResolveCrush |
| [Scripts/Simulation/Missions.cs](../../Scripts/Simulation/Missions.cs) | 战役任务运行时：部署、目标、触发器与胜负 | ForMission、StartMission、TickMission |
| [Scripts/Simulation/Patrol.cs](../../Scripts/Simulation/Patrol.cs) | 巡逻：以自续的排队攻击移动在出发点与巡逻点之间循环（wire 动作 patrol） | CanPatrol、PatrolOrder、StartPatrolLeg |
| [Scripts/Simulation/RelayRecoveryBudget.cs](../../Scripts/Simulation/RelayRecoveryBudget.cs) | 通过保留关键经济设施和回收可选建筑筹措中继恢复预算 | FundRelayRecovery |
| [Scripts/Simulation/RepairLinks.cs](../../Scripts/Simulation/RepairLinks.cs) | 执行维修连接、跟随与工程重置等支援规则 | NeedsEngineeringReset、TryEngineeringReset、FollowRepairTarget、RepairResonanceNeighbors |
| [Scripts/Simulation/RepairStandingOrders.cs](../../Scripts/Simulation/RepairStandingOrders.cs) | 为维修单位补充本地支援任务，保留显式移动与维修命令 | TickRepairStandingOrder |
| [Scripts/Simulation/ReplayControl.cs](../../Scripts/Simulation/ReplayControl.cs) | 把手动锁定单位交还自主控制并记录必要输入 | ReturnToAutonomy |
| [Scripts/Simulation/RuleCapabilities.cs](../../Scripts/Simulation/RuleCapabilities.cs) | 将历史规则 revision 映射到具名能力开关 | RuleCapabilities、Simulation |
| [Scripts/Simulation/RuleSets.cs](../../Scripts/Simulation/RuleSets.cs) | 定义电脑策略性格及生产、扩张和威胁响应参数 | Get、TryRuleExpansion |
| [Scripts/Simulation/ScatterOrders.cs](../../Scripts/Simulation/ScatterOrders.cs) | 根据可见敌人和来袭炮弹选择可通行的短距离散开位置 | ScatterOrder |
| [Scripts/Simulation/ScoutRouting.cs](../../Scripts/Simulation/ScoutRouting.cs) | 生成侦察路线并检查路段威胁 | ScoutRoute、ScoutSegmentSafe |
| [Scripts/Simulation/ScoutStandingOrders.cs](../../Scripts/Simulation/ScoutStandingOrders.cs) | 使用公共位置与已探索地图分配互不重复的侦察目的地 | TickScoutStandingOrder |
| [Scripts/Simulation/ShellEvasion.cs](../../Scripts/Simulation/ShellEvasion.cs) | 为单位选择避开来袭炮弹的局部移动 | TryEvadeShell |
| [Scripts/Simulation/Siege.cs](../../Scripts/Simulation/Siege.cs) | 推进炮弹飞行和命中结算 | ResolveShells |
| [Scripts/Simulation/SignalSuperweapon.cs](../../Scripts/Simulation/SignalSuperweapon.cs) | 推进信号尖塔充能、电脑选点与风暴施放 | TickSignalCharge、ComputerSignalStormTarget、TickComputerSignalStorm、CastSignalStorm |
| [Scripts/Simulation/SignalSuppression.cs](../../Scripts/Simulation/SignalSuppression.cs) | 从已保存支援效果推导压制、共振与武器恢复修正 | ArtilleryPulseActive、SignalSourceOperational、ResonanceFocusActive、WeaponRecoveryRate |
| [Scripts/Simulation/SimulationDirector.cs](../../Scripts/Simulation/SimulationDirector.cs) | 按节奏协调电脑经济、生产、防御与阵营规划 | ComputerTick |
| [Scripts/Simulation/SimulationEconomy.cs](../../Scripts/Simulation/SimulationEconomy.cs) | 校验和执行建造、招募、取消与经济进度 | BuildRequirement、CanBuild、BuildSiteRequirement、Build |
| [Scripts/Simulation/SimulationPathfinding.cs](../../Scripts/Simulation/SimulationPathfinding.cs) | 分配寻路预算、排队规划并维护移动路径；放建筑后只重规划穿过新占用格的路线 | Octile、RecordPathWait、PathWaitQuantile、ResetPathPlanning、RepathAroundStructures |
| [Scripts/Simulation/SnapshotMapping.cs](../../Scripts/Simulation/SnapshotMapping.cs) | 在整个世界与存档之间映射地形、单位、经济和规划状态 | Snapshot、Restore |
| [Scripts/Simulation/SuperCommands.cs](../../Scripts/Simulation/SuperCommands.cs) | 解析开发超级命令并在世界中执行 | ExecuteSuperCommand |
| [Scripts/Simulation/SuperweaponPowers.cs](../../Scripts/Simulation/SuperweaponPowers.cs) | 推进超时空移动和防护场的充能、预告与效果 | TickChronoFieldCharges、CastChrono、ChronoMovers、CastField |
| [Scripts/Simulation/Superweapons.cs](../../Scripts/Simulation/Superweapons.cs) | 推进风暴装置的充能、施放预告和区域打击 | TickStormCharge、CastStorm、TickStorms、StrikeStorm |
| [Scripts/Simulation/TankTactics.cs](../../Scripts/Simulation/TankTactics.cs) | 按固定单位身份选择坦克绕射和保持射程的移动 | UnitRoleDescription、UnitAbilities、TryOrbitFireStep、TrySkirmishStep |
| [Scripts/Simulation/Transport.cs](../../Scripts/Simulation/Transport.cs) | 处理步兵登机、离机、降落位置和电脑运输任务 | LoadTransport、UnloadTransport、LandingSpot、TickComputerTransport |
| [Scripts/Simulation/UnitCollection.cs](../../Scripts/Simulation/UnitCollection.cs) | 持有实时单位名册（列表加 ID 索引）并提供成员只读、支持值类型枚举的单位视图，元素仍是实时单位 | UnitRoster、UnitCollection |
| [Scripts/Simulation/UnitModels.cs](../../Scripts/Simulation/UnitModels.cs) | 定义单位、生产队列和排队指令的可变运行态 | Kind、RetreatPolicy、Unit、Production |
| [Scripts/Simulation/Veterancy.cs](../../Scripts/Simulation/Veterancy.cs) | 单位军衔：击杀计价晋升，老兵与精英的伤害、受伤倍率和精英自修 | Rank、CreditKill、RankDamage、RankArmor |
| [Scripts/Simulation/Vision.cs](../../Scripts/Simulation/Vision.cs) | 维护探索、当前视野与武器视线，区分空中和地面阻挡 | ClearShot、RefreshVision |
| [Scripts/Simulation/Warhead.cs](../../Scripts/Simulation/Warhead.cs) | 推进战术弹头飞行、爆炸与辐射区域 | TickNukeCharge、CastWarhead、TickRadiation、DetonateWarhead |

## tests/ArchitectureChecks

| 文件 | 职责 | 阅读入口 |
| --- | --- | --- |
| [tests/ArchitectureChecks/Program.cs](../../tests/ArchitectureChecks/Program.cs) | 运行 Roslyn 架构边界与违规夹具检查 | 文件中的顶层执行流程 |

## tests/PureRules

| 文件 | 职责 | 阅读入口 |
| --- | --- | --- |
| [tests/PureRules/Program.cs](../../tests/PureRules/Program.cs) | 运行翻译与凭据事务的引擎无关回归测试 | 文件中的顶层执行流程 |
