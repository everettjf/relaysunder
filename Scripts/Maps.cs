using Godot;
using System.Linq;
namespace SignalFront;
public sealed record MapDefinition(string Name,string Description,Vector2I[] Rocks,Vector2[] Ore,string GroundA,string GroundB,Vector2I[]? Water=null,int Width=24,int Height=20,Vector2? PlayerStart=null,Vector2? EnemyStart=null,Vector2? Relay=null);
public static class Maps
{
    private static readonly MapDefinition[] Legacy={
        new("Ashen Crossing","Open center, broken walls and flanking ore fields.",
            Enumerable.Range(2,5).Select(y=>new Vector2I(11,y)).Concat(Enumerable.Range(13,5).Select(y=>new Vector2I(12,y))).ToArray(),
            new[]{new Vector2(2,3),new Vector2(21,17),new Vector2(8,17),new Vector2(15,3)},"263d40","293f41"),
        new("Split Basin","Parallel ridges divide the center from northern and southern expansions.",
            new[]{7,12}.SelectMany(y=>Enumerable.Range(5,14).Where(x=>x<10||x>13).Select(x=>new Vector2I(x,y))).ToArray(),
            new[]{new Vector2(3,4),new Vector2(20,16),new Vector2(7,15),new Vector2(16,4)},"3d3c34","424135"),
        new("Tidal Reach","A northern sea lane overlooks coastal bases. Build shipyards on the shoreline.",
            new[]{new Vector2I(11,10),new Vector2I(11,11),new Vector2I(12,15)},
            new[]{new Vector2(3,6),new Vector2(20,16),new Vector2(7,15),new Vector2(16,6)},"263d40","293f41",
            Enumerable.Range(0,24).SelectMany(x=>Enumerable.Range(0,5).Select(y=>new Vector2I(x,y))).ToArray())
    };
    // Coordinates and IDs of the original maps remain available for version 1/2 saves.
    public static MapDefinition Get(int index,bool expanded)=>expanded?All[index]:Legacy[index];
    public static readonly MapDefinition[] All={
        new("Ashen Crossing","48 x 36 / Wide flanks, central relay and distant command sectors.",
            Enumerable.Range(5,8).Select(y=>new Vector2I(22,y)).Concat(Enumerable.Range(23,8).Select(y=>new Vector2I(25,y))).ToArray(),
            new[]{new Vector2(7,12),new Vector2(40,24),new Vector2(20,22),new Vector2(27,14)},"263d40","293f41",
            Width:48,Height:36,PlayerStart:new(7,18),EnemyStart:new(40,18),Relay:new(23.5f,18)),
        new("Split Basin","48 x 36 / Broad basin, three approach lanes and sheltered home sectors.",
            new[]{11,25}.SelectMany(y=>Enumerable.Range(15,18).Where(x=>x<21||x>26).Select(x=>new Vector2I(x,y))).ToArray(),
            new[]{new Vector2(7,12),new Vector2(40,24),new Vector2(20,22),new Vector2(27,14)},"3d3c34","424135",
            Width:48,Height:36,PlayerStart:new(7,18),EnemyStart:new(40,18),Relay:new(23.5f,18)),
        new("Tidal Reach","48 x 36 / Distant coastal bases, open sea lane and inland flanking routes.",
            new[]{new Vector2I(23,21),new Vector2I(24,21),new Vector2I(23,27),new Vector2I(24,27)},
            new[]{new Vector2(7,21),new Vector2(40,21),new Vector2(20,19),new Vector2(27,19)},"263d40","293f41",
            Enumerable.Range(0,48).SelectMany(x=>Enumerable.Range(0,10).Select(y=>new Vector2I(x,y))).ToArray(),
            48,36,new(7,15),new(40,15),new(23.5f,15))
    };
}
