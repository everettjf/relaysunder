using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
public sealed record Destruction(int Id,Vector2 Position,Kind Kind,bool Building,float At,int SeenBy);
public sealed partial class Simulation
{
    public readonly List<Destruction> Destructions=new();
    public readonly List<Destruction> BattleScars=new();
    public readonly Dictionary<(int Attacker,int Defender),float> CombatDamage=new();
    public readonly Dictionary<int,float> ArmorPreventedDamage=new();
    // Observational counters only; never used by simulation decisions or world hashes.
    public readonly Dictionary<int,int> RaiderShots=new();
    public readonly Dictionary<int,int> RaiderFocusShots=new();
    public readonly Dictionary<int,float> RaiderFocusRawBonus=new();
    public readonly Dictionary<int,int> FragmentHits=new();
    public readonly Dictionary<int,float> FragmentDamage=new();
    public readonly Dictionary<int,float> OrbitDistance=new();
    public readonly Dictionary<int,float> MobileRepairDistance=new();
    public readonly Dictionary<int,float> RepairLinkHealing=new();
    public readonly Dictionary<int,float> RepairLinkCredits=new();
    public readonly Dictionary<int,int> SignalFocusShots=new();
    public readonly Dictionary<int,float> SignalFocusRawBonus=new();
    public bool StationaryArmored(Unit unit)=>StationaryArmorEnabled&&unit.Alive&&unit.Kind==Kind.Tank&&unit.Faction==Faction.Bastion&&unit.BraceTimer>=1.5f&&(ActualStationaryArmor?unit.Position.DistanceSquaredTo(unit.BracePosition)<.00000001f:unit.Path.Count==0&&!PathPending(unit));
    internal void ApplyDamage(Unit unit,float amount,int attacker=-1,bool directFire=false)
    {
        if(!unit.Alive||amount<=0)return;
        // A friendly Aegis dome makes everything inside it immune, whatever the source.
        if(Fielded(unit))return;
        if(directFire&&StationaryArmored(unit)){ArmorPreventedDamage[unit.Team]=ArmorPreventedDamage.GetValueOrDefault(unit.Team)+amount*.2f;amount*=.8f;}
        if(attacker>=0)CombatDamage[(attacker,unit.Team)]=CombatDamage.GetValueOrDefault((attacker,unit.Team))+Math.Min(unit.Hp,amount);
        unit.Hp-=amount;
        if(unit.Alive)return;
        // A transport goes down with its passengers: they were never in the world, and clearing the list is
        // what makes them unrecoverable rather than a ghost that could be unloaded later.
        if(unit.Passengers.Count>0)unit.Passengers.Clear();
        int seen=0;for(int owner=0;owner<Teams.Length;owner++)if(CanSee(owner,unit))seen|=1<<owner;
        Destructions.Add(new(unit.Id,unit.Position,unit.Kind,unit.Building,Time,seen));
        if(!unit.Airborne&&Terrain(Cell(unit.Position)))
        {
            BattleScars.Add(new(unit.Id,unit.Position,unit.Kind,unit.Building,Time,seen));
            if(BattleScars.Count>96)BattleScars.RemoveAt(0);
        }
        if(Destructions.Count>64)Destructions.RemoveAt(0);
    }
}
public static class DestructionDrawing
{
    public const float Duration=2.4f;
    public static float SmokeDuration(Kind kind)=>kind is Kind.Wisp or Kind.Hornet?1.15f:kind==Kind.Kestrel?1.6f:Duration;
    public static void Draw(CanvasItem canvas,Destruction effect,Vector2 point,float age,float zoom=1,float smokeStrength=1)
    {
        if(age<0||age>=Duration)return;
        bool lightDrone=effect.Kind is Kind.Wisp or Kind.Hornet;
        float size=(effect.Building?34:lightDrone?14:effect.Kind is Kind.Infantry or Kind.Rocket?11:22)*zoom;
        float fade=1-age/Duration;
        float smokeDuration=SmokeDuration(effect.Kind);
        float smokeFade=Mathf.Max(0,1-age/smokeDuration);
        // Expanding shock ring and short flash keep silhouettes readable.
        if(age<.65f)canvas.DrawArc(point,size*(.3f+age*1.8f),0,Mathf.Tau,40,new Color(1,.63f,.25f,(1-age/.65f)*.75f),2*zoom,true);
        for(int n=0;n<5;n++)
        {
            float angle=n*Mathf.Tau/5+(effect.Id%7)*.3f;
            var drift=new Vector2(MathF.Cos(angle)*size*.5f,MathF.Sin(angle)*size*.22f);
            var smoke=point+drift*(.3f+age)-new Vector2(0,age*size*.8f);
            if(smokeFade>0&&(!lightDrone||n<3))
                canvas.DrawCircle(smoke,size*(.15f+age*.22f),new Color(.21f,.25f,.27f,smokeFade*(lightDrone?.3f:.6f)*smokeStrength));
            float spread=Math.Min(age*3,1);
            var debris=point+new Vector2(MathF.Cos(angle),MathF.Sin(angle)*.55f)*size*spread;
            debris.Y-=MathF.Sin(Math.Min(age/.7f,1)*MathF.PI)*size*.45f;
            canvas.DrawLine(debris,debris+new Vector2(4,-2)*zoom,new Color(.75f,.62f,.40f,fade),2*zoom,true);
        }
        if(age<.28f)
        {
            float flash=1-age/.28f;
            canvas.DrawCircle(point-new Vector2(0,size*.22f),size*(.22f+age),new Color(1,.55f,.17f,flash));
            canvas.DrawCircle(point-new Vector2(0,size*.22f),size*.14f,new Color(1,.93f,.68f,flash));
        }
    }
}
public partial class Main
{
    private float destructionAfterEnd;
    private bool pauseOnDestruction;
    private readonly Dictionary<Vector2I,int> smokeDensity=new();
    private readonly Vector2[] scarOutline=new Vector2[12];
    private void DrawBattleScars()
    {
        foreach(var scar in sim.BattleScars)
        {
            float age=sim.Time-scar.At;
            if(age<.25f||age>=90||(scar.SeenBy&1)==0||!ViewerVisible(scar.Position))continue;
            var point=Project(scar.Position);
            float radius=scar.Building?27:scar.Kind is Kind.Infantry or Kind.Rocket?7:15;
            float fade=Mathf.Min(1,(90-age)/20)*Mathf.Min(1,age);
            for(int i=0;i<scarOutline.Length;i++)
            {
                float angle=i*Mathf.Tau/scarOutline.Length;
                float rough=1+((scar.Id+i*7)%5-2)*.07f;
                scarOutline[i]=point+new Vector2(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius*.48f)*rough;
            }
            DrawColoredPolygon(scarOutline,new Color(.18f,.13f,.10f,.42f*fade));
            for(int i=0;i<4;i++)
            {
                float angle=(scar.Id%11)*.4f+i*1.7f;
                var offset=new Vector2(Mathf.Cos(angle)*radius*.55f,Mathf.Sin(angle)*radius*.24f);
                DrawLine(point+offset,point+offset+new Vector2(3,-1),new Color(.54f,.40f,.27f,.55f*fade),1.2f,true);
            }
        }
    }
    private void DrawDestructions()
    {
        smokeDensity.Clear();
        Vector2I Sector(Destruction effect)=>new(Mathf.FloorToInt(effect.Position.X/2),Mathf.FloorToInt(effect.Position.Y/2));
        bool Visible(Destruction effect)=>sim.Time+destructionAfterEnd-effect.At<DestructionDrawing.Duration&&(effect.SeenBy&1)!=0&&ViewerVisible(effect.Position);
        foreach(var effect in sim.Destructions)
            if(Visible(effect)&&sim.Time+destructionAfterEnd-effect.At<DestructionDrawing.SmokeDuration(effect.Kind))
            {var cell=Sector(effect);smokeDensity[cell]=smokeDensity.GetValueOrDefault(cell)+1;}
        foreach(var effect in sim.Destructions)
            if(Visible(effect))
            {
                // Reduce only smoke opacity in a dense loss cluster; every impact remains visible.
                float strength=1/(1+.45f*Math.Max(0,smokeDensity.GetValueOrDefault(Sector(effect))-1));
                DestructionDrawing.Draw(this,effect,Project(effect.Position),sim.Time+destructionAfterEnd-effect.At,smokeStrength:strength);
            }
    }
}
