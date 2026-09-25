// CommandResult.cs — 定义命令成功状态和拒绝原因，供调用者统一处理反馈。
// 学习顺序：Scripts/Application/Battle/BattleSession.cs → Commands/BattleCommand.cs → 当前文件。
// 使用方式：通过会话连接命令、查询或训练流程；保持编排与 Godot 控件、具体传输实现分离。
// 阅读入口：CommandFailure、CommandResult。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

namespace SignalFront;

/// <summary>命令拒绝原因的稳定分类，展示文案由调用方处理。</summary>
public enum CommandFailure { None, InvalidOwner, Rejected }

// Message retains existing domain feedback for compatibility; views own localization.
public readonly record struct CommandResult(bool Accepted, CommandFailure Failure, string Message)
{
    public static CommandResult Success => new(true,CommandFailure.None,"");
}
