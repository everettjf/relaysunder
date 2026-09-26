# 驻军手册与当前游玩说明 — 2026-09-26

F1 → 地面与基地现在首先显示城市驻军说明，覆盖特殊办公楼标记、步兵/火箭兵、抵达入口、2/4/6 容量、25% 伤害与额外一格射程、人口计数、撤离及出口受阻、不能混住、Shift 排队限制、被坦克摧毁和楼内乘员死亡。明确告知堵门后需清理出口并再次下达撤离，避免暗示会自动重试。

入门页修正了旧的十一张小地图说明。`docs/LOCAL_BUILD.md`、`docs/PLAYER_GUIDE.md`、世界图集同步当前城市规则，修正旧地图数、初始资金及过时通用模型入口。当前版本保存/加载仍须正确；不要求兼容旧开发版本。

## 实际验证

- Debug 编译通过，0 警告、0 错误。
- ExportRelease 排除诊断构建通过，0 错误；文档、291 参数索引、138 张预览摘要及空白检查通过。
- `python3 tools/verify_locale.py --strict` 通过：1135 个键，无重复、失效或待翻译文案。环境缺少 fontTools，因此 Python 字形检查明确标为 unchecked；工具成功行也已修正，不再同时声称字形全通过。
- 引擎 `--headless --path . -- --locale-audit` 退出 0，`LOCALE_AUDIT_OK ... translated=1135 bound=181`，六页切换/中文/英文恢复通过。诊断新增了对实际中文手册每个非控制字符的默认字体 HasChar 检查，本次通过；不以固定几个汉字替代新增内容覆盖。
- 原生引擎 `--camera-render-audit --manual-render --capture-dir=.build-cache/office-manual-captures` 退出 0，六章双语、翻页滚动复位及 1280×800 布局通过；附带 324 项单位百科读取检查通过。
- 实际查看下面两张 1280×800 引擎截图：驻军三个段落可读，未覆盖关闭按钮，原地面章节仍能滚动查看。

![中文驻军手册](office-manual-zh-2026-09-26.png)

![English garrison manual](office-manual-en-2026-09-26.png)

Mac 处于锁屏状态，截图来自引擎视口，并非系统桌面截图；不宣称真人操作、前台焦点或性能通过。

日志：`.build-cache/office-manual-{build,locale,runtime-locale,render}.log`。同时进行的六方 1200 秒后台耐久测试使用启动时已加载的旧手册程序集，模拟和驻军规则相同；本轮短时编译及另一个引擎进程会竞争系统资源，因此耐久运行不用于性能对照。
