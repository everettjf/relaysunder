// SharedAiFacts.cs — 提取请求中可共享的静态属性，保留各单位独立的动态事实。
// 学习顺序：Scripts/Application/AI/TacticsRequestOptions.cs → TacticsRequestBuilder.cs → ParticipantModelRuntime.cs。
// 使用方式：在游戏线程捕获和应用状态；只把请求数据交给异步传输，结果须再次校验版本与所属方。
// 阅读入口：ShareRequestedFacts。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
namespace SignalFront;
/// <summary>战术请求构建器的协议辅助分区；格式选择必须与响应解码配套。</summary>
public static partial class TacticsRequestBuilder
{
    // Only identical static attributes are shared; all unit state stays explicit.
    public static JsonObject ShareRequestedFacts(object requested)
    {
        var units=JsonNode.Parse(JsonSerializer.Serialize(requested))!.AsArray();
        var shared=new JsonObject();
        if(units.Count>1)
            foreach(string key in new[]{"movement","layer","weaponTargets","faction","speed","range","minRange","team","maxHp","role"})
            {
                var first=units[0]!.AsObject();
                if(!first.ContainsKey(key)||!units.All(u=>u!.AsObject().ContainsKey(key)&&JsonNode.DeepEquals(first[key],u[key])))continue;
                shared[key]=first[key]?.DeepClone();
                foreach(var unit in units)unit!.AsObject().Remove(key);
            }
        return new JsonObject{["shared"]=shared,["units"]=units};
    }
}
