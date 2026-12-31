# RelaySunder 0.21.0 预览版 / macOS Preview

> 本文件随试玩包一起分发，打包时复制为压缩包里的 `READ_ME.md`。改动后重新打包；`tools/verify_macos_archive.py`
> 会检查包内副本与本文件逐字节一致。This file ships in the player archive as `READ_ME.md`.

[English below](#english)

感谢参加试玩！这是一个离线的即时战略游戏预览版：和电脑对战，支持一对一、一对多、团队战和最多六方的自由混战。
没有玩家联机，不需要账号。普通规则对局离线运行；只有主动配置并使用可选模型服务时，相关对局观察或地图草稿才会发往所选服务。

## 安装

1. 双击 `RelaySunder-macOS-local.zip` 解压（用系统自带的解压即可），把 **RelaySunder.app** 拖进"应用程序"文件夹。
2. 需要 macOS 12 或更新版本，并且是苹果芯片（M 系列）的 Mac；这个版本不支持 Intel 芯片的 Mac。
   安装后约占 1 GB。

## 第一次打开（必看）

这个预览版还没有经过苹果公证，第一次打开会被系统拦下，这是正常的，按下面做一次即可，以后直接双击就能打开：

1. 双击 RelaySunder.app，系统提示"无法验证开发者"或"未打开"，点 **完成**（不要点"移到废纸篓"）。
2. 打开 **系统设置 → 隐私与安全性**，往下拉到"安全性"一栏，会看到关于 RelaySunder 的提示，点 **仍要打开**。
3. 再确认一次 **仍要打开**，输入开机密码或用触控 ID。

不需要、也请不要关闭系统的安全设置。如果提示"已损坏，无法打开"，请重新下载压缩包，并用系统自带的解压重新解压；
仍然不行请联系我们。

## 怎么玩

- 游戏第一次打开是英文界面：按 **F10** 打开设置，把语言切换为 **简体中文**，以后会记住。设置里还有音乐和音效音量、
  全屏或窗口，以及**画质**（高：抗锯齿更平滑、特效更多；较旧的 Mac 若觉得卡顿可以选标准）。
- 第一次玩建议先选 **引导训练 / 从这里开始**（英文界面为 GUIDED TRAINING），十分钟左右学会选兵、移动、经济、
  生产和占领中继站。
- 之后在主菜单选战场、阵营和电脑难度，点 **开始遭遇战**（START SKIRMISH）。战场列表最上面是 10 张手工设计的精选战场，
  其余战场在"显示全部战场"里。
- 常用操作：左键选择、拖框多选；右键移动或攻击；A + 右键攻击移动；Cmd + 右键强制攻击；Cmd + 数字键编组；
  双击单位选中屏幕内同类；滚轮缩放；F1 打开战场手册（含全部兵种和建筑说明）；F5 存档，F9 读档。
  Mac 键盘上的 F 键可能需要同时按 Fn。

## 遇到问题怎么反馈

**录回放：** 回放不会自动录制。想让我们看到问题，请在每局开始时按一次 **F6** 开始录制（屏幕上会提示
"正在录制回放"）；再按一次 F6、对局结束或离开对局时都会保存。

**问题所在的文件**都在这个文件夹里：

```text
~/Library/Application Support/Godot/app_userdata/RelaySunder/
  replays/   回放
  saves/     存档（F5 快速存档）
  logs/      运行日志（游戏卡死或崩溃时最有用）
```

打开方法：在访达里按 **Shift + Cmd + G**，粘贴上面第一行路径，回车。

**反馈时请写清楚**（可以直接复制下面的模板），并附上相关的回放文件；卡死或崩溃时附上 `logs` 里最新的日志：

```text
游戏版本：0.21.0
Mac 型号与系统版本（苹果菜单 → 关于本机）：
战场 / 人数 / 联盟：
自己的阵营 / 电脑难度：
大致对局时间：
我做了什么：
我预期发生什么：
实际发生什么：
回放文件名（如有）：
```

也欢迎写下每局的感受：想不想再来一局、最爽的一刻、最困惑或最无聊的一刻、难度偏低 / 合适 / 偏高。

## 已知问题

- 音效是程序合成的，单位应答是无语音的电台音，正式录音还在计划中。
- 海战目前有护卫舰和炮艇，兵种变化仍较少。
- 电脑对手是规则驱动的，平衡性还需要大家的试玩反馈。
- 电脑之间的四人自由混战在测试中 6–16 分钟结束，节奏是否合适欢迎反馈。
- 当前 macOS 预览包仅面向苹果芯片 Mac；Intel Mac 尚未验证。Windows 预览需单独在 Windows 实机验证。

压缩包里的 `RELEASE_NOTES.md` 是本版更新内容，`Licenses/` 和 `THIRD_PARTY.md` 是第三方许可说明，
`BUILD.json` 记录了构建来源。`run-laya-macos.command` 与 `LAYA_LOCAL.md` 是给开发者用的实验性本地 AI，
试玩时可以忽略。

---

## English

Thanks for playtesting! RelaySunder is an offline real-time strategy game played against the computer: one against
one, one against several, team battles and free-for-alls of up to six seats. There is no online multiplayer or account.
Rules-only play is offline. Optional model services receive battle observations or map drafts only when configured and used.

### Install

Unzip `RelaySunder-macOS-local.zip` and drag **RelaySunder.app** into Applications. It needs macOS 12 or later on a Mac
with Apple silicon (M-series); this build does not run on Intel Macs. It takes about 1 GB.

### First launch

This preview is not notarised by Apple, so macOS blocks the first launch. Do this once:

1. Double-click RelaySunder.app; when macOS says it cannot verify the developer, click **Done** (not Move to Trash).
2. Open **System Settings → Privacy & Security**, scroll to Security and click **Open Anyway** next to RelaySunder.
3. Confirm **Open Anyway** and enter your password or use Touch ID.

Do not turn off system security settings. If macOS says the app is damaged, download the archive again and unzip it
with the built-in Archive Utility; contact us if it still fails.

### Play

Start with **GUIDED TRAINING / start here**. Then pick a battlefield, faction and difficulty and press **START SKIRMISH**; the
ten featured battlefields are at the top of the list. F10 opens settings (language, volume, display), F1 the field
manual with every unit and building, F5 saves and F9 loads. Settings also has Graphics quality: High smooths edges
and shows more effects; choose Standard if an older Mac stutters. Mac function keys may need Fn.

### Reporting a problem

Replays are not recorded automatically: press **F6** at the start of a match to record; it saves when you press F6
again, when the match ends or when you leave it. Replays, saves and logs are in
`~/Library/Application Support/Godot/app_userdata/RelaySunder/` (`replays/`, `saves/`, `logs/`); in Finder press
Shift + Cmd + G and paste that path. Please send the game version (0.21.0), your Mac model and macOS version, the
battlefield, seats and alliances, your faction and difficulty, what you did, what you expected, what happened, and
the replay file — plus the newest file in `logs/` after a freeze or crash.

### Known limits

Synthesised sound effects and wordless unit replies; two warship types; a rule-based computer opponent whose balance
needs your feedback; computer four-way free-for-alls ended in 6–16 minutes in testing; this macOS archive supports Apple silicon only.
