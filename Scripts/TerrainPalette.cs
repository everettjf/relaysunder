using Godot;
namespace SignalFront;
// One source of truth for the per-style terrain colours, shared by the live battlefield and by the
// map picker's preview so a briefing can never drift from what the map actually looks like.
internal static class TerrainPalette
{
    internal static Color Shore(TerrainStyle style)=>style switch
    {
        TerrainStyle.Snow=>new Color("cfe0ec"),
        TerrainStyle.Desert=>new Color("d9bd85"),
        TerrainStyle.Oil=>new Color("5c4c3c"),
        TerrainStyle.Volcanic=>new Color("241b1d"),
        TerrainStyle.Coast=>new Color("b6c4a2"),
        TerrainStyle.Basin=>new Color("9aa27f"),
        TerrainStyle.Highland=>new Color("b8a882"),
        _=>new Color("8c9a92")
    };
    internal static Color Band(TerrainStyle style)=>style switch
    {
        TerrainStyle.Snow=>new Color("9fb4c6"),
        TerrainStyle.Desert=>new Color("9c7a4c"),
        TerrainStyle.Oil=>new Color("514434"),
        TerrainStyle.Volcanic=>new Color("4a332c"),
        TerrainStyle.Coast=>new Color("2b5560"),
        TerrainStyle.Basin=>new Color("585444"),
        TerrainStyle.Highland=>new Color("6b5f45"),
        _=>new Color("3c4b4f")
    };
    internal static Color Rock(TerrainStyle style)=>style switch
    {
        TerrainStyle.Snow=>new Color("93a3b0"),
        TerrainStyle.Desert=>new Color("8f7455"),
        TerrainStyle.Oil=>new Color("6d5c4a"),
        TerrainStyle.Volcanic=>new Color("4e3c39"),
        TerrainStyle.Coast=>new Color("63736a"),
        TerrainStyle.Basin=>new Color("5f6555"),
        TerrainStyle.Highland=>new Color("8a7857"),
        _=>new Color("526667")
    };
    // Water is darker and cooler than land on every map, with a lighter shelf near the coast.
    internal static (Color Deep,Color Shelf) Water(TerrainStyle style)=>style switch
    {
        TerrainStyle.Snow=>(new Color("1d4257"),new Color("5f8ba0")),
        TerrainStyle.Desert=>(new Color("1b4a58"),new Color("4f8f92")),
        TerrainStyle.Oil=>(new Color("16232c"),new Color("3d5f63")),
        TerrainStyle.Volcanic=>(new Color("101a26"),new Color("2f4a58")),
        _=>(new Color("153a50"),new Color("2b6971"))
    };
}
