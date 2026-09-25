using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
namespace SignalFront;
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
