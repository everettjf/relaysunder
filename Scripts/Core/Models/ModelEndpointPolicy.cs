// ModelEndpointPolicy.cs — 构造模型服务地址并约束允许的连接形式。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：CompletionUri。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
namespace SignalFront;
/// <summary>构造模型服务地址并约束允许的连接形式。</summary>
public static class ModelEndpointPolicy
{
    public static Uri CompletionUri(string baseUrl)
    {
        if(!Uri.TryCreate(baseUrl.Trim(),UriKind.Absolute,out var uri)||
            (uri.Scheme!="https"&&!(uri.Scheme=="http"&&uri.IsLoopback))||
            uri.UserInfo!=""||uri.Query!=""||uri.Fragment!="")
            throw new ArgumentException("Use an HTTPS base URL, or HTTP on localhost, without credentials or query parameters.");
        return new Uri(uri.AbsoluteUri.TrimEnd('/')+"/chat/completions");
    }
}
