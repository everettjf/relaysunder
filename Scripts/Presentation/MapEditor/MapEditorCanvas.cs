// MapEditorCanvas.cs — 可缩放的俯视画布、格坐标输入与笔画手势。
// 学习顺序：Application/MapEditing/MapEditorSession.cs → 本文件 → MapEditorView.cs。
// 使用方式：只编辑独立草稿；图片缓存按 Revision 失效，释放时销毁 GPU 纹理。
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

public partial class MapEditorCanvas : Control
{
    internal sealed record MissionMarker(Vector2 Point,float Radius,Color Color,string Label);
    internal IReadOnlyList<MissionMarker> MissionMarkers { get; set; }=Array.Empty<MissionMarker>();
    private Action<Vector2I>? missionPick;
    internal bool PickingMissionPoint=>missionPick!=null;
    internal void PickMissionPoint(Action<Vector2I>? selected)
    {
        Finish();
        missionPick=selected;
        QueueRedraw();
    }
    public MapEditorSession Session = null!;
    public MapBrush Brush = MapBrush.Rock;
    public MapSymmetry Symmetry;
    public int BrushSize = 3, HeightLevel = 1, SpawnSlot;
    public bool Rectangle, Grid = true, Heights, Passability;
    public event Action<Vector2I>? Hovered;
    public event Action? Edited;
    private ImageTexture? texture;
    private int drawnRevision = -1;
    private bool drawing, panning;
    private Vector2I first, last, hover;
    private int selectedOre = -1, selectedSpawn = -1;
    private bool selectedRelay;
    private float zoom = 1;
    private Vector2 pan;
    private float CellScale => Math.Max(.2f,Math.Min(Size.X/Session.Document.Definition.Width,Size.Y/Session.Document.Definition.Height)*zoom);
    private Vector2 Origin => (Size-new Vector2(Session.Document.Definition.Width,Session.Document.Definition.Height)*CellScale)*.5f+pan;
    public MapEditorCanvas() { MouseFilter=MouseFilterEnum.Stop; ClipContents=true; FocusMode=FocusModeEnum.All; Resized+=QueueRedraw; }
    public void Fit() { zoom=1; pan=Vector2.Zero; Invalidate(); }
    public void Invalidate() { drawnRevision=-1; QueueRedraw(); }
    public void FocusCell(Vector2I cell) { zoom=Math.Max(zoom,2); pan=Size*.5f-(new Vector2(cell.X+.5f,cell.Y+.5f)*CellScale+(Size-new Vector2(Session.Document.Definition.Width,Session.Document.Definition.Height)*CellScale)*.5f); QueueRedraw(); }
    private Vector2I Cell(Vector2 point) { var p=(point-Origin)/CellScale; return new((int)MathF.Floor(p.X),(int)MathF.Floor(p.Y)); }
    private bool Inside(Vector2I p) => p.X>=0&&p.Y>=0&&p.X<Session.Document.Definition.Width&&p.Y<Session.Document.Definition.Height;
    public override void _GuiInput(InputEvent e)
    {
        if (Session==null) return;
        if (e is InputEventMouseButton b)
        {
            GrabFocus(); hover=Cell(b.Position);
            if (b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown && b.Pressed)
            {
                var anchor=(b.Position-Origin)/CellScale; zoom=Math.Clamp(zoom*(b.ButtonIndex==MouseButton.WheelUp?1.2f:1/1.2f),.5f,12);
                pan+=b.Position-(Origin+anchor*CellScale); QueueRedraw(); AcceptEvent(); return;
            }
            if (b.ButtonIndex is MouseButton.Middle or MouseButton.Right) { panning=b.Pressed; AcceptEvent(); return; }
            if (b.ButtonIndex==MouseButton.Left)
            {
                if (missionPick is {} select)
                {
                    if (b.Pressed && Inside(hover))
                    {
                        missionPick=null;
                        select(hover);
                    }
                    QueueRedraw();AcceptEvent();return;
                }
                if (b.Pressed && Inside(hover))
                {
                    drawing=true; first=last=hover; selectedOre=selectedSpawn=-1; selectedRelay=false;
                    if (Brush==MapBrush.Select)
                    {
                        var m=Session.Document.Definition;
                        selectedSpawn=Array.FindIndex(m.Spawns!,p=>p.DistanceTo(hover)<2);
                        if (selectedSpawn<0) selectedOre=Array.FindIndex(m.Ore,p=>p.DistanceTo(hover)<2);
                        selectedRelay=selectedSpawn<0&&selectedOre<0&&m.Relay is {} r&&r.DistanceTo(hover)<2;
                    }
                    else if (!Rectangle) Paint(hover,hover);
                }
                else if (!b.Pressed && drawing)
                {
                    if (Inside(hover)) last=hover;
                    Finish();
                }
                QueueRedraw(); AcceptEvent();
            }
        }
        if (e is InputEventMouseMotion motion)
        {
            if (panning) { pan+=motion.Relative; QueueRedraw(); return; }
            hover=Cell(motion.Position); Hovered?.Invoke(hover);
            if (drawing && Inside(hover))
            {
                if (Brush==MapBrush.Select)
                {
                    if (selectedOre>=0) Session.MoveOre(selectedOre,hover);
                    else if (selectedSpawn>=0) Session.Paint(hover,hover,MapBrush.Spawn,1,0,MapSymmetry.None,false,selectedSpawn);
                    else if (selectedRelay) Session.Paint(hover,hover,MapBrush.Relay,1,0,MapSymmetry.None,false);
                }
                else if (!Rectangle && Brush is not (MapBrush.Ore or MapBrush.Spawn or MapBrush.Relay))
                {
                    int steps=Math.Max(Math.Abs(hover.X-last.X),Math.Abs(hover.Y-last.Y));
                    for (int i=1;i<=steps;i++) { var p=((Vector2)last).Lerp(hover,(float)i/steps); Paint(new((int)MathF.Round(p.X),(int)MathF.Round(p.Y)),new((int)MathF.Round(p.X),(int)MathF.Round(p.Y))); }
                }
                last=hover;
            }
            QueueRedraw();
        }
    }
    private void Paint(Vector2I a, Vector2I b) => Session.Paint(a,b,Brush,BrushSize,HeightLevel,Symmetry,Rectangle,SpawnSlot);
    public void Finish()
    {
        if (!drawing) return;
        if (Rectangle && Brush!=MapBrush.Select) Paint(first,last);
        drawing=false; Session.Commit(); Edited?.Invoke(); QueueRedraw();
    }
    public override void _Process(double delta)
    {
        // Release outside the canvas still ends a stroke; no stuck brush after a dialog or focus change.
        if (drawing&&!Input.IsMouseButtonPressed(MouseButton.Left)) Finish();
        if (panning&&!Input.IsMouseButtonPressed(MouseButton.Middle)&&!Input.IsMouseButtonPressed(MouseButton.Right)) panning=false;
    }
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),UiPalette.Panel);
        if (Session==null) return;
        var m=Session.Document.Definition; float scale=CellScale; var origin=Origin;
        if (drawnRevision!=Session.Revision)
        {
            using var image=Image.CreateEmpty(m.Width,m.Height,false,Image.Format.Rgba8);
            image.Fill(TerrainPalette.Ground(m.Style));
            foreach (var p in m.Plateaus??Array.Empty<Plateau>())
                for (int y=p.Y;y<p.Y+p.Height;y++) for(int x=p.X;x<p.X+p.Width;x++) image.SetPixel(x,y,Heights?new Color(.25f+p.Level*.16f,.3f+p.Level*.13f,.24f):TerrainPalette.Ground(m.Style).Lightened(p.Level*.12f));
            foreach (var p in m.Wetlands??Array.Empty<Vector2I>()) image.SetPixel(p.X,p.Y,new Color("507766"));
            foreach (var p in m.Water??Array.Empty<Vector2I>()) image.SetPixel(p.X,p.Y,Passability?new Color("742f45"):new Color("285776"));
            foreach (var p in m.Rocks) image.SetPixel(p.X,p.Y,Passability?new Color("742f45"):new Color("96918a"));
            foreach (var p in m.Ramps??Array.Empty<Vector2I>()) image.SetPixel(p.X,p.Y,new Color("c8ae77"));
            texture?.Dispose(); texture=ImageTexture.CreateFromImage(image); drawnRevision=Session.Revision;
        }
        TextureFilter=TextureFilterEnum.Nearest;
        if(texture!=null) DrawTextureRect(texture,new Rect2(origin,new Vector2(m.Width,m.Height)*scale),false);
        Vector2 P(Vector2 p)=>origin+(p+Vector2.One*.5f)*scale;
        foreach(var road in m.Roads??Array.Empty<Vector2[]>()) for(int i=1;i<road.Length;i++) DrawLine(P(road[i-1]),P(road[i]),new Color("a69a7e"),Math.Max(1,scale*.4f));
        foreach (var bridge in m.AuthoredBridges ?? Array.Empty<MapBridgeSpan>())
            DrawLine(P(bridge.EndA), P(bridge.EndB), new Color("b98b57"), Math.Max(2, scale * .65f));
        foreach(var obj in m.Landscape??Array.Empty<LandscapeObject>()) DrawRect(new Rect2(P(obj.Position)-Vector2.One*scale*.5f,(Vector2)obj.Footprint*scale),obj.Kind<=LandscapeObjectKind.Broadleaf?new Color("315b39"):new Color("8d929b"),false);
        if(Grid&&scale>=7)
        {
            for(int x=0;x<=m.Width;x++) DrawLine(origin+new Vector2(x*scale,0),origin+new Vector2(x*scale,m.Height*scale),new Color(0,0,0,.17f));
            for(int y=0;y<=m.Height;y++) DrawLine(origin+new Vector2(0,y*scale),origin+new Vector2(m.Width*scale,y*scale),new Color(0,0,0,.17f));
        }
        foreach(var ore in m.Ore) DrawCircle(P(ore),Math.Max(3,scale*.7f),new Color("f1c464"));
        if(m.Relay is {} relay) DrawCircle(P(relay),Math.Max(4,scale),new Color("63d5db"),false,2);
        for(int i=0;i<m.Spawns!.Length;i++)
        {
            var p=P(m.Spawns[i]); DrawCircle(p,Math.Max(7,scale*1.4f),new Color("ebac4d"),false,2);
            DrawString(ThemeDB.FallbackFont,p+new Vector2(9,-5),$"{i+1}",fontSize:16,modulate:Colors.White);
        }
        var markerLabels=new List<Rect2>();
        var missionFont=ThemeDB.FallbackFont;
        foreach(var marker in MissionMarkers)
        {
            var center=P(marker.Point);
            if(marker.Radius>0)
            {
                DrawCircle(center,marker.Radius*scale,new Color(marker.Color,.2f));
                DrawCircle(center,marker.Radius*scale,marker.Color,false,2);
            }
            DrawCircle(center,Math.Max(4,scale*.55f),marker.Color);
            var textSize=missionFont.GetStringSize(marker.Label,fontSize:15)+new Vector2(8,4);
            var label=new Rect2(center+new Vector2(8,-textSize.Y),textSize);
            label.Position=new Vector2(Math.Clamp(label.Position.X,0,Math.Max(0,Size.X-textSize.X)),
                Math.Clamp(label.Position.Y,0,Math.Max(0,Size.Y-textSize.Y)));
            for(int offset=0;offset<4&&markerLabels.Any(other=>other.Intersects(label));offset++)
            {
                float y=center.Y+(offset%2==0?1:-1)*(offset/2+1)*textSize.Y-textSize.Y;
                label.Position=new Vector2(label.Position.X,Math.Clamp(y,0,Math.Max(0,Size.Y-textSize.Y)));
            }
            markerLabels.Add(label);
            DrawLine(center,label.Position+new Vector2(1,textSize.Y*.5f),marker.Color,1,true);
            DrawRect(label,new Color(.1f,.12f,.12f,.88f));
            DrawString(missionFont,label.Position+new Vector2(4,2+missionFont.GetAscent(15)),marker.Label,fontSize:15,modulate:Colors.White);
        }
        if(Inside(hover))
        {
            var a=PickingMissionPoint?hover:drawing&&Rectangle?new Vector2I(Math.Min(first.X,hover.X),Math.Min(first.Y,hover.Y)):hover-new Vector2I(BrushSize/2,BrushSize/2);
            var extent=PickingMissionPoint?Vector2I.One:drawing&&Rectangle?new Vector2I(Math.Abs(first.X-hover.X)+1,Math.Abs(first.Y-hover.Y)+1):new Vector2I(BrushSize,BrushSize);
            DrawRect(new Rect2(origin+(Vector2)a*scale,(Vector2)extent*scale),Colors.White,false,1);
        }
    }
    public override void _ExitTree() { texture?.Dispose(); texture=null; }
}
