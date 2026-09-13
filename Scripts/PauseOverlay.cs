using Godot;
using System;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private readonly StyleBoxFlat pauseCardStyle=InterfaceSurface(UiPalette.Paper,"b78052",8);
    private Rect2 PauseBounds=>new(0,88,BattleRight,Mathf.Max(0,BattleBottom-88));
    private void DrawPauseOverlay()
    {
        var bounds=PauseBounds;
        DrawRect(bounds,new Color(.16f,.10f,.07f,.58f));
        var center=bounds.GetCenter();
        var card=new Rect2(center-new Vector2(160,49),new Vector2(320,98));
        DrawStyleBox(pauseCardStyle,card);
        void CenterText(string text,float y,int size,Color color)
        {
            float width=font.GetStringSize(text,HorizontalAlignment.Left,-1,size).X;
            DrawString(font,new Vector2(center.X-width*.5f,y),text,HorizontalAlignment.Left,-1,size,color);
        }
        CenterText("BATTLE PAUSED",center.Y-8,21,new Color(UiPalette.Ink));
        CenterText("Pause to resume, or Esc for the menu",center.Y+19,12,new Color(UiPalette.PaperMuted));
    }
    private void AuditPauseInteraction()
    {
        paused=false;dragging=true;panningBattle=true;
        _UnhandledInput(new InputEventKey{Keycode=Key.Pause,Pressed=true});
        if(!paused||dragging||panningBattle)throw new Exception("Pause retained an active selection or camera drag");
        var troop=sim.Units.First(u=>u.Team==0&&u.Alive&&!u.Building);
        selected.Clear();selected.Add(troop.Id);UpdateEconomyUI();
        int revision=troop.Revision,aiLevel=troop.AiLevel;var policy=troop.RetreatPolicy;var action=troop.Action;
        foreach(var button in new[]{aiControlButton,holdControlButton,unitAiLevelButton,retreatPolicyButton})
        {
            if(!button.Disabled)throw new Exception("Paused command button still appears enabled");
            button.EmitSignal(Button.SignalName.Pressed);
        }
        if(troop.Revision!=revision||troop.AiLevel!=aiLevel||troop.RetreatPolicy!=policy||troop.Action!=action)
            throw new Exception("Paused sidebar modified a unit command or AI policy");
        float time=sim.Time;var offset=battleOffset;
        _Process(.1);
        _UnhandledInput(new InputEventMouseMotion{Position=new(450,350),Relative=new(35,20)});
        if(sim.Time!=time||battleOffset!=offset)throw new Exception("Paused battle advanced or retained camera drag");
        if(PauseBounds.End!=new Vector2(BattleRight,BattleBottom))throw new Exception("Pause overlay does not cover the responsive battlefield");
        attackMove=true;
        _UnhandledInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});
        if(!paused||attackMove)throw new Exception("Escape did not cancel a pending command without resuming the paused battle");
        _UnhandledInput(new InputEventKey{Keycode=Key.Pause,Pressed=true});
        if(paused)throw new Exception("Pause key failed to resume the paused battle");
        attackMove=false;UpdateEconomyUI();
        foreach(var button in new[]{aiControlButton,holdControlButton,unitAiLevelButton,retreatPolicyButton})
            if(button.Disabled)throw new Exception("Command controls did not re-enable after resume");
        selected.Clear();
        bool priorFocusPreference=pauseWhenUnfocused;
        try
        {
            pauseWhenUnfocused=false;paused=false;dragging=panningBattle=true;
            PauseForLostFocus();
            if(paused||dragging||panningBattle)throw new Exception("Disabled auto-pause retained drag or paused gameplay");
        }
        finally{pauseWhenUnfocused=priorFocusPreference;}
        GD.Print("PAUSE_INTERACTION_OK: simulation freeze, drag cancellation, responsive bounds and keyboard resume");
    }
}
