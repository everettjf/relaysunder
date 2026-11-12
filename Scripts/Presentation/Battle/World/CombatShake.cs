// CombatShake.cs — 常规战斗的镜头微震：建筑坍塌、载具爆炸与区域爆破在视野附近时轻推战场画面。
// 学习顺序：Scripts/Simulation/DestructionFeedback.cs → Scripts/Presentation/Battle/Powers/NukeSpectacle.cs（NukeShake）→ 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；UpdateCombatShake 每帧只读模拟事件，按模拟时间无状态求值，暂停即停、回放一致，不影响规则、存档、输入坐标或界面。
// 阅读入口：UpdateCombatShake、BattleShake、ShakeWeight。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;

// The warhead already shook the screen; every other loss landed silently on a still camera, so a collapsing
// factory and a rifle shot felt the same weight. The shake is a pure function of simulation time and the
// recorded destruction/blast events: nothing is stored, so pausing freezes it and a replay reproduces it.
public partial class Main
{
    private const float CombatShakeSeconds=.42f,CombatShakeLimit=7f;
    private Vector2 combatShake;

    /// <summary>Screen offset applied to the battlefield drawing only: the warhead's shake plus ordinary combat.</summary>
    private Vector2 BattleShake=>nukeShake+combatShake;

    // Pixels of peak displacement at the view centre. Infantry and walls stay silent so a rifle fight is calm.
    private static float ShakeWeight(Destruction effect)
    {
        if(effect.Kind==Kind.Wall||Content.IsInfantry(effect.Kind))return 0;
        if(effect.Building)return 5.5f;
        return Content.Get(effect.Kind).Layer==CombatLayer.Air?1.6f:2.6f;
    }

    /// <summary>Per frame, game thread: sums the decaying contributions of witnessed losses and blasts near the view.</summary>
    private void UpdateCombatShake()
    {
        combatShake=Vector2.Zero;
        if(!running)return;
        float time=sim.Time;
        foreach(var effect in sim.Destructions)
        {
            float age=time-effect.At;
            if(age<0||age>CombatShakeSeconds)continue;
            float weight=ShakeWeight(effect);
            if(weight<=0||!ViewerWitnessed(effect))continue;
            AddCombatShake(effect.Position,age,weight,effect.Id);
        }
        foreach(var blast in sim.Blasts)
        {
            if(blast.Nuclear)continue;
            float age=time-blast.At;
            if(age<0||age>CombatShakeSeconds||!ViewerVisible(blast.Center))continue;
            AddCombatShake(blast.Center,age,Mathf.Clamp(blast.Radius*1.4f,2,6),(int)(blast.Center.X*31+blast.Center.Y*17));
        }
        float length=combatShake.Length();
        if(length>CombatShakeLimit)combatShake*=CombatShakeLimit/length;
        if(reduceEnvironmentMotion)combatShake*=.25f;
    }

    private void AddCombatShake(Vector2 world,float age,float weight,int seed)
    {
        // Full strength inside the view, fading to nothing a little more than one view-width away.
        float near=Mathf.Clamp(1.25f-Project(world).DistanceTo(battleCenter)/Math.Max(1,BattleRight),0,1);
        if(near<=0)return;
        float decay=1-age/CombatShakeSeconds;
        float strength=weight*near*decay*decay;
        combatShake+=new Vector2(MathF.Sin(age*73+seed*1.7f),MathF.Cos(age*61+seed*2.3f))*strength;
    }
}
