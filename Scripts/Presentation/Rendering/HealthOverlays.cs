using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
public partial class Main
{
    private readonly List<(Unit Unit,Vector2 Position,Color Color)> healthOverlays=new();

    // Collect only visible, living units during world drawing. Flush after world
    // geometry so a nearby tall building cannot obscure another unit's health.
    private void DrawHealthOverlays()
    {
        // Keep tactical overlays readable without scaling their area with the battlefield.
        DrawSetTransform(Vector2.Zero);
        foreach(var (unit,position,color) in healthOverlays)
        {
            bool isSelected=selected.Contains(unit.Id);
            float width=unit.Building?44:isSelected?28:20;
            float height=unit.Kind==Kind.Base?-90:unit.Kind==Kind.PhotonArray?-111:unit.Kind==Kind.Turret?-68:unit.Kind==Kind.Aegis?-56:
                unit.Kind is Kind.PowerPlant or Kind.Refinery or Kind.Factory or Kind.Barracks or Kind.DroneBay?-80:unit.Building?-46:unit.Kind==Kind.Rocket?-36:-29;
            var bar=CameraPoint(position+new Vector2(0,height))-new Vector2(width/2,0);
            DrawSeatBadge(bar+new Vector2(-9,1),unit.Team);
            if(isSelected)DrawRect(new Rect2(bar-new Vector2(1,1),new Vector2(width+2,5)),new Color("d8e7e4"),false,1);
            DrawRect(new Rect2(bar,new Vector2(width,3)),new Color("17252e"));
            DrawRect(new Rect2(bar,new Vector2(width*Math.Clamp(unit.Hp/unit.MaxHp,0,1),3)),color);
            if(unit.Decisions>0)DrawCircle(bar+new Vector2(width+4,1),2,cyan);
        }
        DrawSetTransform(camera.Offset,0,Vector2.One*camera.Zoom);
    }
}
