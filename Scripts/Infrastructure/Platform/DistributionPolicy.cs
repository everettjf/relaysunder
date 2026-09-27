// DistributionPolicy.cs — 导出渠道能力开关，阻止商店版访问容器外开发配置。
// 学习顺序：export_presets.cfg → 本文件 → BrandDataMigration / ModelProviderUI。
// 使用方式：只读 Godot 导出 feature，不由用户设置或命令行覆盖；所有渠道仍可离线游玩。
using Godot;
namespace SignalFront;
public static class DistributionPolicy
{
    public static bool MacAppStore => OS.HasFeature("mac_app_store");
}
