using Godot;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private static readonly Vector2[] GroupSelectionCorners={
        new(-18,-7),new(-18,-13),new(-18,-13),new(-12,-13),
        new(12,-13),new(18,-13),new(18,-13),new(18,-7),
        new(-18,7),new(-18,13),new(-18,13),new(-12,13),
        new(12,13),new(18,13),new(18,13),new(18,7)};
    private void DrawSelectionMarker(Unit unit,Vector2 position)
    {
        if(unit.Building||selected.Count<=8){DrawArc(position,20,0,Mathf.Tau,32,cyan,1.5f,true);return;}
        DrawMultiline(GroupSelectionCorners.Select(p=>p+position).ToArray(),new Color(cyan.R,cyan.G,cyan.B,.65f),1,true);
    }
}
