// TerrainPalette.cs — 为实景与预览共享地形风格颜色。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：Ground、Shore、Band、Rock。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
// One source of truth for the per-style terrain colours, shared by the live battlefield and by the
// map picker's preview so a briefing can never drift from what the map actually looks like.
internal static class TerrainPalette
{
    // Display-only palette; keep map definitions and save/replay identity unchanged.
    internal static Color Ground(TerrainStyle style)=>style switch
    {
        TerrainStyle.Snow=>new Color("b8ccd6"),
        TerrainStyle.Desert=>new Color("bca26c"),
        TerrainStyle.Oil=>new Color("4b5961"),
        TerrainStyle.Volcanic=>new Color("3c414c"),
        TerrainStyle.Coast=>new Color("718e76"),
        TerrainStyle.Basin=>new Color("657f58"),
        TerrainStyle.Highland=>new Color("7c8766"),
        TerrainStyle.Marsh=>new Color("526e5b"),
        _=>new Color("637478")
    };
    internal static Color Shore(TerrainStyle style)=>style switch
    {
        TerrainStyle.Snow=>new Color("cfe0ec"),
        TerrainStyle.Desert=>new Color("d9bd85"),
        TerrainStyle.Oil=>new Color("5c4c3c"),
        TerrainStyle.Volcanic=>new Color("241b1d"),
        TerrainStyle.Coast=>new Color("b6c4a2"),
        TerrainStyle.Basin=>new Color("9aa27f"),
        TerrainStyle.Highland=>new Color("b8a882"),
        TerrainStyle.Marsh=>new Color("819c78"),
        _=>new Color("8c9a92")
    };
    internal static Color Band(TerrainStyle style)=>style switch
    {
        TerrainStyle.Snow=>new Color("9fb4c6"),
        TerrainStyle.Desert=>new Color("9c7a4c"),
        TerrainStyle.Oil=>new Color("514434"),
        TerrainStyle.Volcanic=>new Color("4a332c"),
        TerrainStyle.Coast=>new Color("a8b08b"),
        TerrainStyle.Basin=>new Color("99a876"),
        TerrainStyle.Highland=>new Color("6b5f45"),
        TerrainStyle.Marsh=>new Color("355a4e"),
        _=>new Color("919886")
    };
    internal static Color Rock(TerrainStyle style)=>style switch
    {
        TerrainStyle.Snow=>new Color("93a3b0"),
        TerrainStyle.Desert=>new Color("8f7455"),
        TerrainStyle.Oil=>new Color("728087"),
        TerrainStyle.Volcanic=>new Color("59606b"),
        TerrainStyle.Coast=>new Color("63736a"),
        TerrainStyle.Basin=>new Color("939a7d"),
        TerrainStyle.Highland=>new Color("8a7857"),
        TerrainStyle.Marsh=>new Color("61776a"),
        _=>new Color("899899")
    };
    // The operational boundary is drawn on top of the ground at every zoom and has to hold against the
    // playable surface AND against the muted surface outside it, so each style gets a pale tone that reads
    // on its own ground; the wire is also drawn over a dark outline rather than relying on that alone.
    internal static Color Border(TerrainStyle style)=>style switch
    {
        TerrainStyle.Snow=>new Color("f2f7fb"),
        TerrainStyle.Desert=>new Color("f6e7c4"),
        TerrainStyle.Oil=>new Color("d8c9a8"),
        TerrainStyle.Volcanic=>new Color("e8cdb4"),
        _=>new Color("e6eadf")
    };
    // Surface character per style: the tone that tells snow from sand from grass at a glance when the
    // ground is small. Used for briefing-map texture and its legend; shape comes from the map data.
    internal static Color Accent(TerrainStyle style)=>style switch
    {
        TerrainStyle.Snow=>new Color("f4fbff"),
        TerrainStyle.Desert=>new Color("f0d49a"),
        TerrainStyle.Oil=>new Color("7a6a4e"),
        TerrainStyle.Volcanic=>new Color("c2542f"),
        TerrainStyle.Coast=>new Color("9fc48a"),
        TerrainStyle.Basin=>new Color("b4c07e"),
        TerrainStyle.Highland=>new Color("c2b07a"),
        TerrainStyle.Marsh=>new Color("80ad8e"),
        _=>new Color("8fa08c")
    };
    // Water is darker and cooler than land on every map, with a lighter shelf near the coast.
    internal static (Color Deep,Color Shelf) Water(TerrainStyle style)=>style switch
    {
        TerrainStyle.Snow=>(new Color("1d4257"),new Color("5f8ba0")),
        TerrainStyle.Desert=>(new Color("1b4a58"),new Color("4f8f92")),
        TerrainStyle.Oil=>(new Color("16232c"),new Color("3d5f63")),
        TerrainStyle.Volcanic=>(new Color("101a26"),new Color("2f4a58")),
        TerrainStyle.Marsh=>(new Color("183f43"),new Color("47776c")),
        _=>(new Color("16475e"),new Color("39968f"))
    };
}
