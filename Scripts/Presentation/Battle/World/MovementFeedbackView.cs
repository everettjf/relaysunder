// MovementFeedbackView.cs — 绘制沿实际轨迹留下的车辙与分地表扬尘。
// 学习顺序：MovementFeedbackCache.cs → Main.cs 的地面/空中绘制顺序。
// 使用方式：游戏线程绘制；缓存不改变模拟，换局清空，历史装饰不写存档。
// 阅读入口：DrawMovementTracks、DrawMovementDust；SurfacePoint 接收世界坐标。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;

public partial class Main
{
    private readonly MovementFeedbackCache movementFeedback=new();
    private void DrawMovementTracks()
    {
        if(legacyEnvironment||reduceEnvironmentMotion){movementFeedback.Clear();return;}
        movementFeedback.Observe(sim,ViewOwner,cityDistrict.Roads);
        foreach(var mark in movementFeedback.Tracks)
        {
            if(SurfaceHeight(mark.From)>0||SurfaceHeight(mark.To)>0)
            {
                var a=Simulation.Cell(mark.From);var b=Simulation.Cell(mark.To);
                groundDecorations.Add(new(Mathf.Max(a.X+a.Y,b.X+b.Y)-.005f,null,mark));
            }
            else DrawMovementTrack(mark);
        }
    }
    private void DrawMovementTrack(MovementFeedbackCache.Track mark)
    {
        if(!ViewerVisible(mark.From)||!ViewerVisible(mark.To))return;
        var center=SurfacePoint(mark.To);if(!EnvironmentOnScreen(center,35))return;
        float fade=Mathf.Min(1,(MovementFeedbackCache.TrackLife-(sim.Time-mark.At))/6);
        var color=mark.Ground switch
        {
            MovementFeedbackCache.Surface.Snow=>new Color("708992",.34f*fade),
            MovementFeedbackCache.Surface.Wet=>new Color("283a32",.32f*fade),
            MovementFeedbackCache.Surface.Paved=>new Color("24282b",.15f*fade),
            _=>new Color("65533b",.26f*fade)
        };
        var side=(mark.To-mark.From).Normalized().Orthogonal()*.24f;
        for(int sign=-1;sign<=1;sign+=2)
        {
            var a=mark.From+side*sign;var b=mark.To+side*sign;
            if(!sim.Terrain(Simulation.Cell(a))||!sim.Terrain(Simulation.Cell(b))||!ViewerVisible(a)||!ViewerVisible(b))continue;
            DrawLine(SurfacePoint(a),SurfacePoint(b),color,2.2f,true);
        }
    }

    private void DrawMovementDust()
    {
        if(legacyEnvironment||reduceEnvironmentMotion||environmentMask==null)return;
        foreach(var puff in movementFeedback.Puffs)
        {
            if(!ViewerVisible(puff.Position))continue;
            float age=sim.Time-puff.At,fade=1-age/MovementFeedbackCache.PuffLife;
            var position=puff.Position-puff.Direction*(.12f+age*.2f);
            if(!ViewerVisible(position))continue;
            var p=SurfacePoint(position);if(!EnvironmentOnScreen(p,35))continue;
            if(!TrySpendSecondaryParticle())break;
            bool wet=puff.Ground==MovementFeedbackCache.Surface.Wet;
            var size=new Vector2(17+age*22,wet?5+age*4:9+age*15);
            p.Y-=wet?0:age*9;
            var color=puff.Ground==MovementFeedbackCache.Surface.Snow?new Color("e4eef3",.18f*fade):
                wet?new Color("506c62",.16f*fade):new Color("c3aa7f",.16f*fade);
            DrawTextureRect(environmentMask,new Rect2(p-size*.5f,size),false,color);
        }
    }
}
