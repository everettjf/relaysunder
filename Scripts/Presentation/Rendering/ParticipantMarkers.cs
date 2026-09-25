using Godot;
namespace SignalFront;

public partial class Main
{
    // Seat identity is independent of faction paint and the configurable player color.
    // Shared by map marks, the map legend and health-bar badges, including legacy games.
    private static readonly string[] SeatNumbers={"1","2","3","4","5","6"};
    private static readonly byte[][] SeatMasks=
    {
        new byte[]{28,62,127,127,127,62,28}, // circle
        new byte[]{127,127,127,127,127,127,127}, // square
        new byte[]{8,8,28,28,62,62,127}, // triangle
        new byte[]{8,28,62,127,62,28,8}, // diamond
        new byte[]{28,28,127,127,127,28,28}, // cross
        new byte[]{99,119,62,28,62,119,99} // diagonal cross
    };
    private readonly ImageTexture?[] seatMarkerTextures=new ImageTexture?[6];
    private static readonly Color SeatBadgeInk=new("f1f6f5"),SeatBadgeGround=new("17252e");

    private void DrawSeatMarker(Vector2 center,int owner,Color color,float size,CanvasItem? canvas=null)
    {
        if(owner<0||owner>=SeatMasks.Length)return;
        if(seatMarkerTextures[owner]==null)
        {
            using var pixels=Image.CreateEmpty(7,7,false,Image.Format.Rgba8);
            for(int y=0;y<7;y++)for(int x=0;x<7;x++)
                if((SeatMasks[owner][y]&(1<<x))!=0)pixels.SetPixel(x,y,Colors.White);
            seatMarkerTextures[owner]=ImageTexture.CreateFromImage(pixels);
        }
        (canvas??this).DrawTextureRect(seatMarkerTextures[owner]!,new Rect2(center-Vector2.One*size/2,Vector2.One*size),false,color);
    }

    private void DrawSeatBadge(Vector2 center,int owner)
    {
        if(owner<0||owner>=SeatNumbers.Length)return;
        DrawRect(new Rect2(center-new Vector2(7,8),new Vector2(14,16)),SeatBadgeGround);
        DrawString(font,center+new Vector2(-3,4),SeatNumbers[owner],HorizontalAlignment.Left,-1,12,SeatBadgeInk);
    }

    private void DrawSeatLegend(CanvasItem canvas)
    {
        for(int owner=0;owner<sim.Teams.Length&&owner<SeatNumbers.Length;owner++)
        {
            var position=minimapOrigin+new Vector2(4+owner*38,126);
            DrawSeatMarker(position,owner,ParticipantColor(owner),9,canvas);
            canvas.DrawString(font,position+new Vector2(6,4),SeatNumbers[owner],HorizontalAlignment.Left,-1,12,SeatBadgeInk);
        }
    }
}
