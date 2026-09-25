using Godot;
namespace SignalFront;
// A thin, code-drawn meter avoids the built-in ProgressBar's minimum height.
public partial class CatalogProgress : Control
{
    private double value;
    private Color fillColor=new("91bcf3");
    public double Value { get=>value; set {if(this.value==value)return;this.value=value;QueueRedraw();} }
    public Color FillColor { get=>fillColor; set {if(fillColor==value)return;fillColor=value;QueueRedraw();} }
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),new Color("121924"));
        DrawRect(new Rect2(Vector2.Zero,new Vector2(Size.X*Mathf.Clamp((float)value,0,1),Size.Y)),fillColor);
    }
}
