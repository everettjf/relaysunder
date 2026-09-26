// OfficeSnapshot.cs — 保存独立办公楼、侦察记忆、视野刷新边界及尚未到门的驻军命令。
// 学习顺序：OfficePlot.cs → Simulation/OfficeGarrison.cs → Simulation/SnapshotMapping.cs。
// 使用方式：深复制乘员和记忆列表，视野打包为独立位数组；由 SavedGameValidator 校验后交给模拟线程。
using System.Collections.Generic;
using System.Text.Json.Serialization;
namespace SignalFront;
public sealed class OfficeSnapshot
{
    public int Id;
    public float Health;
    // Omitted before office revision 10 to preserve historical snapshot/hash payloads.
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public float? DisabledUntil;
    public List<UnitSnapshot> Occupants=new();
    // Omit for revisions 1/2, preserving their serialized office world-hash input.
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public List<OfficeObservation>? Observations;
}
public sealed record OfficeEntry(int UnitId,int OfficeId);
/// <summary>revision 3 保存视野刷新边界；位序为 (owner * width + x) * height + y，低位在前。</summary>
public sealed class OfficeVisionSnapshot
{
    public float NextRefresh;
    public byte[] Visible=System.Array.Empty<byte>();
}
