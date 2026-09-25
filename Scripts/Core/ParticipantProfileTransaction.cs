// ParticipantProfileTransaction.cs — 协调凭据与配置文件提交，失败时恢复先前凭据。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：Commit。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Threading.Tasks;

namespace SignalFront;
// The metadata file is the commit point. Keep the prior credential available for
// rollback until that write succeeds; callers publish in-memory changes afterward.
public static class ParticipantProfileTransaction
{
    /// <summary>以配置持久化成功为提交点；凭据操作或持久化失败时回滚，并保留原始异常和回滚异常。</summary>
    public static async Task Commit(string oldReference, string newReference, string newKey, Func<string, Task<string>> read, Func<string, string, Task> write, Func<string, Task> delete, Action persist)
    {
        if (newReference != "" && newReference == oldReference)
            throw new ArgumentException("Use a fresh credential reference.");
        string oldKey = oldReference == "" ? "" : await read(oldReference);
        bool attemptedNew = false, attemptedDelete = false;
        try
        {
            if (newReference != "")
            {
                attemptedNew = true;
                await write(newReference, newKey);
            }

            if (oldReference != "")
            {
                attemptedDelete = true;
                await delete(oldReference);
            }

            persist();
        }
        catch (Exception original)
        {
            Exception? rollbackError = null;
            if (attemptedDelete && oldKey != "")
                try
                {
                    await write(oldReference, oldKey);
                }
                catch (Exception e)
                {
                    rollbackError = e;
                }

            if (attemptedNew)
                try
                {
                    await delete(newReference);
                }
                catch (Exception e)
                {
                    rollbackError ??= e;
                }

            if (rollbackError != null)
                throw new InvalidOperationException("Credential rollback failed.", new AggregateException(original, rollbackError));
            throw;
        }
    }
}
