// PackedAirDecisions.cs — 压缩空中和地面动作候选，并按请求上下文还原模型输出。
// 学习顺序：Scripts/Application/AI/TacticsRequestOptions.cs → TacticsRequestBuilder.cs → ParticipantModelRuntime.cs。
// 使用方式：在游戏线程捕获和应用状态；只把请求数据交给异步传输，结果须再次校验版本与所属方。
// 阅读入口：PackedAirChoices、PackedGroundChoices、PackedAirSchema、DecodePackedAir。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using static SignalFront.BattleObservation;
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
    public static Dictionary<int,string[]> PackedAirChoices(Simulation sim,Unit[] batch,Observation[] observed,bool tactical)
        =>batch.ToDictionary(u=>u.Id,u=>
        {
            var choices=new List<string>{"hold:-1"};
            if(tactical&&u.AiLevel>0)choices.Add("retreat:-1");
            if(u.Kind==Kind.Wisp)choices.AddRange(sim.ScoutSites().Select(s=>$"scout:{s.id}"));
            if(u.Armed)
            {
                if(sim.Time>=150)choices.Add("advance:-1");
                choices.AddRange(observed.Select(o=>sim.Get(o.id)).Where(t=>t!=null&&sim.AreHostile(t.Team,u.Team)&&sim.CanSee(u.Team,t)&&Combat.CanTarget(u,t)&&(sim.Time>=150||u.Position.DistanceTo(t.Position)<=4)).Select(t=>$"attack:{t!.Id}"));
            }
            return choices.Distinct().ToArray();
        });
    public static Dictionary<int,string[]> PackedGroundChoices(Simulation sim,Unit[] batch,Observation[] observed,bool tactical)
    {
        var choices=PackedAirChoices(sim,batch,observed,tactical);
        foreach(var unit in batch)
        {
            var values=choices[unit.Id].ToList();
            if(unit.Kind is Kind.Infantry or Kind.Rocket)values.Add("capture:20000");
            if(unit.Kind==Kind.Medic)values.AddRange(observed.Select(o=>sim.Get(o.id))
                .Where(t=>t!=null&&t.Team==unit.Team&&t.Id!=unit.Id&&!t.Airborne).Select(t=>$"repair:{t!.Id}"));
            if(unit.Kind==Kind.Harvester)values.AddRange(sim.Ores.Where(o=>sim.IsExplored(unit.Team,o.Position)&&sim.KnownOreAmount(unit.Team,o)!=0&&sim.InHarvestArea(unit,o.Position)).Select(o=>$"harvest:{o.Id}"));
            choices[unit.Id]=values.Distinct().ToArray();
        }
        return choices;
    }
    public static JsonNode PackedAirSchema(IReadOnlyDictionary<int,string[]> choices)
    {
        var properties=new JsonObject();var required=new JsonArray();
        foreach(var (id,values) in choices)
        {
            string key=id.ToString(CultureInfo.InvariantCulture);required.Add(key);
            properties.Add(key,new JsonObject{["type"]="string",["enum"]=new JsonArray(values.Select(v=>(JsonNode?)JsonValue.Create(v)).ToArray())});
        }
        return new JsonObject{["type"]="object",["properties"]=properties,["required"]=required,["additionalProperties"]=false};
    }
    public static List<Decision> DecodePackedAir(string json,IReadOnlyDictionary<int,int> revisions,IReadOnlyDictionary<int,string[]> choices)
    {
        using var document=JsonDocument.Parse(json);var normalized=new JsonObject();
        if(document.RootElement.ValueKind!=JsonValueKind.Object)throw new JsonException("Expected keyed air decisions");
        foreach(var property in document.RootElement.EnumerateObject())
        {
            if(!int.TryParse(property.Name,NumberStyles.None,CultureInfo.InvariantCulture,out int id)||property.Name!=id.ToString(CultureInfo.InvariantCulture)||!choices.TryGetValue(id,out var allowed)||normalized.ContainsKey(property.Name))throw new JsonException("Unknown or duplicate air unit");
            if(property.Value.ValueKind!=JsonValueKind.String)throw new JsonException("Expected packed air choice");
            string value=property.Value.GetString()!;if(!allowed.Contains(value))throw new JsonException("Air choice outside snapshot capabilities");
            var parts=value.Split(':');
            normalized.Add(property.Name,new JsonObject{["a"]=parts[0],["t"]=int.Parse(parts[1],CultureInfo.InvariantCulture)});
        }
        return DecodeKeyed(normalized.ToJsonString(),revisions);
    }
}
