using Godot;
namespace SignalFront;
// Uses the actual map definition so terrain/start previews cannot drift from play.
public partial class BattlefieldPreview : Control
{
    public MapDefinition? Map {get;set;}
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),new Color("101923"));
        if(Map is not { } map)return;
        float cell=Mathf.Min((Size.X-24)/map.Width,(Size.Y-24)/map.Height);
        var dimensions=new Vector2(map.Width,map.Height)*cell;
        var origin=(Size-dimensions)*.5f;
        Vector2 Point(Vector2 tile)=>origin+(tile+Vector2.One*.5f)*cell;
        DrawRect(new Rect2(origin,dimensions),new Color("343e42"));
        if(map.Water!=null)foreach(var tile in map.Water)
            DrawRect(new Rect2(origin+(Vector2)tile*cell,Vector2.One*cell),new Color("234c68"));
        foreach(var tile in map.Rocks)
            DrawRect(new Rect2(origin+(Vector2)tile*cell,Vector2.One*Mathf.Max(cell,2)),new Color("8894a2"));
        DrawRect(new Rect2(origin,dimensions),new Color("617184"),false,1);
        foreach(var ore in map.Ore){var p=Point(ore);DrawColoredPolygon(new[]{p+new Vector2(0,-5),p+new Vector2(5,0),p+new Vector2(0,5),p+new Vector2(-5,0)},new Color("e1b968"));}
        if(map.Relay is Vector2 relay){var p=Point(relay);DrawCircle(p,7,new Color("111a23"));DrawArc(p,5,0,Mathf.Tau,24,new Color("e1e8ed"),2,true);}
        void Core(Vector2 tile,Color color){var p=Point(tile);DrawCircle(p,9,new Color("111a23"));DrawCircle(p,6,color);DrawArc(p,9,0,Mathf.Tau,24,color,1,true);}
        if(map.PlayerStart is Vector2 allied)Core(allied,new Color("91bcf3"));
        if(map.EnemyStart is Vector2 enemy)Core(enemy,new Color("f38d88"));
    }
}
