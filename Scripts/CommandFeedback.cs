using Godot;
namespace SignalFront;
public partial class Main
{
    private Vector2 commandFeedbackPosition;
    private bool commandFeedbackAttack;
    private float commandFeedbackUntil=-1;
    private void DrawCommandFeedback()
    {
        if(!running||sim.Time>=commandFeedbackUntil)return;
        float remaining=Mathf.Clamp(commandFeedbackUntil-sim.Time,0,1);
        var center=Project(commandFeedbackPosition);
        var color=commandFeedbackAttack?red:cyan;color.A=remaining*.85f;
        DrawArc(center,8+(1-remaining)*14,0,Mathf.Tau,28,color,1.5f,true);
        DrawMultiline(new[]{center+new Vector2(-7,0),center+new Vector2(-2,0),center+new Vector2(2,0),center+new Vector2(7,0),center+new Vector2(0,-7),center+new Vector2(0,-2),center+new Vector2(0,2),center+new Vector2(0,7)},color,1.5f,true);
    }
}
