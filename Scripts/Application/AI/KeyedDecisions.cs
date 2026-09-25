// KeyedDecisions.cs — 定义 keyed 决策协议并把紧凑响应解码为领域动作。
// 学习顺序：Scripts/Application/AI/TacticsRequestOptions.cs → TacticsRequestBuilder.cs → ParticipantModelRuntime.cs。
// 使用方式：在游戏线程捕获和应用状态；只把请求数据交给异步传输，结果须再次校验版本与所属方。
// 阅读入口：KeyedSchema、DecodeKeyed。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SignalFront;
/// <summary>战术请求构建器的协议辅助分区；格式选择必须与响应解码配套。</summary>
public static partial class TacticsRequestBuilder
{
    public static JsonNode KeyedSchema(object constrainedSchema,IEnumerable<int> ids,IReadOnlySet<int>? basicUnits=null)
    {
        var source=JsonNode.Parse(JsonSerializer.Serialize(constrainedSchema))!;
        var template=source["properties"]!["d"]!["items"]!.DeepClone();
        foreach(var branch in template["anyOf"]!.AsArray())
        {
            branch!["properties"]!.AsObject().Remove("i");
            var required=branch["required"]!.AsArray().Where(v=>v!.GetValue<string>()!="i").Select(v=>v!.DeepClone()).ToArray();
            branch["required"]=new JsonArray(required);
        }
        var properties=new JsonObject();var keys=new JsonArray();
        foreach(int id in ids)
        {
            string key=id.ToString(CultureInfo.InvariantCulture);
            var unitTemplate=template.DeepClone();
            if(basicUnits?.Contains(id)==true)
            {
                var branches=unitTemplate["anyOf"]!.AsArray();
                foreach(var branch in branches)
                {
                    var actions=branch!["properties"]!["a"]!["enum"]!.AsArray();
                    for(int i=actions.Count-1;i>=0;i--)if(actions[i]!.GetValue<string>()=="retreat")actions.RemoveAt(i);
                }
                for(int i=branches.Count-1;i>=0;i--)
                    if(branches[i]!["properties"]!["a"]!["enum"]!.AsArray().Count==0)branches.RemoveAt(i);
            }
            properties.Add(key,unitTemplate);keys.Add(key);
        }
        return new JsonObject{["type"]="object",["properties"]=properties,["required"]=keys,["additionalProperties"]=false};
    }
    public static List<Decision> DecodeKeyed(string json,IReadOnlyDictionary<int,int> revisions,bool includeReason=false)
    {
        using var document=JsonDocument.Parse(json);
        if(document.RootElement.ValueKind!=JsonValueKind.Object)throw new JsonException("Expected unit-keyed object");
        var decisions=new List<Decision>();var seen=new HashSet<int>();
        foreach(var property in document.RootElement.EnumerateObject())
        {
            if(!int.TryParse(property.Name,NumberStyles.None,CultureInfo.InvariantCulture,out int id)||
                property.Name!=id.ToString(CultureInfo.InvariantCulture)||!revisions.ContainsKey(id)||!seen.Add(id))
                throw new JsonException("Unknown or duplicate unit key");
            var item=property.Value;
            if(item.ValueKind!=JsonValueKind.Object)throw new JsonException("Expected decision object");
            var fields=new HashSet<string>();
            foreach(var field in item.EnumerateObject())
                if(!(field.Name is "a" or "t" || includeReason&&field.Name=="r")||!fields.Add(field.Name))
                    throw new JsonException("Unknown or duplicate decision field");
            if(!fields.Contains("a")||!fields.Contains("t")||includeReason&&!fields.Contains("r"))throw new JsonException("Incomplete decision fields");
            decisions.Add(new(id,revisions[id],item.GetProperty("a").GetString()!,item.GetProperty("t").GetInt32(),
                includeReason?Explain(item.GetProperty("r").GetString()):"Model-selected action"));
        }
        if(seen.Count!=revisions.Count)throw new JsonException("Incomplete unit decisions");
        return decisions;
    }
}
