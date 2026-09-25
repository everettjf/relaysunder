// UnitArtPalette.cs — 缓存单位美术常量色，避免每帧重复解析。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：UnitArtPalette。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;

namespace SignalFront;
// Parse fixed art colors once rather than on every unit on every frame.
internal static class UnitArtPalette
{
    internal static readonly Color C172938=new("172938");
    internal static readonly Color C182d37=new("182d37");
    internal static readonly Color C193b4b=new("193b4b");
    internal static readonly Color C202e35=new("202e35");
    internal static readonly Color C243a46=new("243a46");
    internal static readonly Color C253441=new("253441");
    internal static readonly Color C26333c=new("26333c");
    internal static readonly Color C273f49=new("273f49");
    internal static readonly Color C283e51=new("283e51");
    internal static readonly Color C292b2b=new("292b2b");
    internal static readonly Color C2b414c=new("2b414c");
    internal static readonly Color C2d3945=new("2d3945");
    internal static readonly Color C303330=new("303330");
    internal static readonly Color C31444e=new("31444e");
    internal static readonly Color C324657=new("324657");
    internal static readonly Color C34464e=new("34464e");
    internal static readonly Color C354c60=new("354c60");
    internal static readonly Color C384c58=new("384c58");
    internal static readonly Color C3c5561=new("3c5561");
    internal static readonly Color C3d5364=new("3d5364");
    internal static readonly Color C465962=new("465962");
    internal static readonly Color C4c4a42=new("4c4a42");
    internal static readonly Color C4f646d=new("4f646d");
    internal static readonly Color C536e83=new("536e83");
    internal static readonly Color C544d43=new("544d43");
    internal static readonly Color C5b5549=new("5b5549");
    internal static readonly Color C63787f=new("63787f");
    internal static readonly Color C665e50=new("665e50");
    internal static readonly Color C6a8294=new("6a8294");
    internal static readonly Color C6d6455=new("6d6455");
    internal static readonly Color C827c70=new("827c70");
    internal static readonly Color C829298=new("829298");
    internal static readonly Color C849797=new("849797");
    internal static readonly Color C887c65=new("887c65");
    internal static readonly Color C8baeb7=new("8baeb7");
    internal static readonly Color C8d9f9f=new("8d9f9f");
    internal static readonly Color C91a9bb=new("91a9bb");
    internal static readonly Color C968b76=new("968b76");
    internal static readonly Color C988a71=new("988a71");
    internal static readonly Color C9b907b=new("9b907b");
    internal static readonly Color C9cbbbe=new("9cbbbe");
    internal static readonly Color C9d743e=new("9d743e");
    internal static readonly Color Ca1b8c8=new("a1b8c8");
    internal static readonly Color Ca5987e=new("a5987e");
    internal static readonly Color Cab9879=new("ab9879");
    internal static readonly Color Cb1a38b=new("b1a38b");
    internal static readonly Color Cb9ab91=new("b9ab91");
    internal static readonly Color Cc1b49a=new("c1b49a");
    internal static readonly Color Cc2ceca=new("c2ceca");
    internal static readonly Color Cc79b55=new("c79b55");
    internal static readonly Color Cc9b99a=new("c9b99a");
    internal static readonly Color Ccf7551=new("cf7551");
    internal static readonly Color Cd1d3c5=new("d1d3c5");
    internal static readonly Color Cd4edf0=new("d4edf0");
    internal static readonly Color Cd6b77d=new("d6b77d");
    internal static readonly Color Cd7c7a7=new("d7c7a7");
    internal static readonly Color Cd8e2e9=new("d8e2e9");
    internal static readonly Color Cddd1b6=new("ddd1b6");
    internal static readonly Color Ce1c184=new("e1c184");
    internal static readonly Color Ce3d7bd=new("e3d7bd");
    internal static readonly Color Ce5ad66=new("e5ad66");
    internal static readonly Color Ce5d7ba=new("e5d7ba");
    internal static readonly Color Ce7b967=new("e7b967");
    internal static readonly Color Ce7f0f4=new("e7f0f4");
    internal static readonly Color Ceee1c5=new("eee1c5");
    internal static readonly Color Cf0d299=new("f0d299");
    internal static readonly Color Cf0e3c9=new("f0e3c9");
}
