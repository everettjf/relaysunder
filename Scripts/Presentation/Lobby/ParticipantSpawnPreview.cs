// ParticipantSpawnPreview.cs — 绘制并响应席位出生位置预览。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：PositionFor、_Draw、_GuiInput。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;

namespace SignalFront;

// Tactical lobby diagram: numbers are map positions; colored rings show the
// seats currently assigned to them. The same participant layout creates cores.
public sealed partial class ParticipantSpawnPreview : Control
{
    public ParticipantMap Battlefield { get; set; }
    public int Count { get; set; }=2;
    public int SelectedSeat { get; set; }
    public int[] AssignedSpawns { get; set; }=Array.Empty<int>();
    public Color[] SeatColors { get; set; }=Array.Empty<Color>();
    public Action<int>? PositionClicked { get; set; }

    internal Vector2 PositionFor(int slot)
    {
        var map=ParticipantBattlefield.Create(Count,Battlefield,true);
        var point=ParticipantBattlefield.StartForMap(Count,slot,Battlefield,true);
        return new Vector2(20+point.X/map.Width*(Size.X-40),16+point.Y/map.Height*(Size.Y-32));
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),new Color("14252e"));
        DrawRect(new Rect2(new Vector2(12,9),Size-new Vector2(24,18)),new Color("708c98"),false,1);
        var map=ParticipantBattlefield.Create(Count,Battlefield,true);
        Vector2 Point(Vector2 p)=>new(20+p.X/map.Width*(Size.X-40),16+p.Y/map.Height*(Size.Y-32));
        var tile=new Vector2((Size.X-40)/map.Width,(Size.Y-32)/map.Height);
        DrawRect(new Rect2(new Vector2(20,16),Size-new Vector2(40,32)),TerrainPalette.Ground(map.Style));
        foreach(var water in map.Water??Array.Empty<Vector2I>())DrawRect(new Rect2(Point(water),tile+Vector2.One*.2f),new Color("285974"));
        foreach(var ridge in map.Plateaus??Array.Empty<Plateau>())DrawRect(new Rect2(Point(new(ridge.X,ridge.Y)),new Vector2(ridge.Width,ridge.Height)*tile),new Color("a1a28a"));
        foreach(var item in map.Landscape??Array.Empty<LandscapeObject>())DrawRect(new Rect2(Point(item.Position),(Vector2)item.Footprint*tile+Vector2.One*.4f),item.Kind<=LandscapeObjectKind.Broadleaf?new Color("2e553e"):new Color("a7afad"));
        foreach(var ore in map.Ore)DrawCircle(Point(ore),2,new Color("d3ba75"));
        var center=Point(map.Relay??new Vector2(map.Width/2f,map.Height/2f));
        DrawCircle(center,4,new Color("d3ba75"));
        if(Battlefield==ParticipantMap.TidalRing)DrawArc(center,Mathf.Min(Size.X,Size.Y)*.42f,0,Mathf.Tau,96,new Color("5c9caa"),5);
        for(int slot=0;slot<Count;slot++)
        {
            var at=PositionFor(slot);
            int seat=Array.IndexOf(AssignedSpawns,slot);
            var color=seat>=0&&seat<SeatColors.Length?SeatColors[seat]:Colors.White;
            DrawCircle(at,seat==SelectedSeat?16:13,new Color("10202b"));
            DrawArc(at,seat==SelectedSeat?15:12,0,Mathf.Tau,32,color,seat==SelectedSeat?3:2);
            DrawString(GetThemeDefaultFont(),at+new Vector2(-4,5),(slot+1).ToString(),HorizontalAlignment.Left,-1,15,Colors.White);
        }
    }

    public override void _GuiInput(InputEvent input)
    {
        if(input is not InputEventMouseButton {ButtonIndex:MouseButton.Left,Pressed:true} click)return;
        for(int slot=0;slot<Count;slot++)if(click.Position.DistanceTo(PositionFor(slot))<=20)
        {PositionClicked?.Invoke(slot);AcceptEvent();return;}
    }
}
