using Godot;
namespace SignalFront;
public partial class Main
{
    private Texture2D? menuBackdrop;
    private void DrawMenuBackdrop()
    {
        menuBackdrop??=GD.Load<Texture2D>("res://Assets/Menu/frontier-menu-v1.png");
        if(menuBackdrop==null){DrawTacticalBackdrop();return;}
        var dimensions=menuBackdrop.GetSize();
        float factor=Mathf.Max(ScreenSize.X/dimensions.X,ScreenSize.Y/dimensions.Y);
        var fitted=dimensions*factor;
        DrawTextureRect(menuBackdrop,new Rect2((ScreenSize-fitted)*.5f,fitted),false);
        DrawRect(new Rect2(Vector2.Zero,ScreenSize),new Color(.025f,.035f,.055f,.18f));
    }
}
