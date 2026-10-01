// ConstructionDrawing.cs — 绘制建筑施工、工作、供电和受损状态；环境动画、火焰与焊花见 BuildingAnimation.cs。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：PrepareBuildingVisualStates、DrawBuildingBody、DrawBuildingActivity、DrawConstructionSite。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
namespace SignalFront;
// Values are captured per draw on the game thread; no simulation state is mutated.
internal readonly record struct BuildingVisualState(float Completion,float Damage,bool Offline,bool LowPower,
    bool Working,bool Repairing,float Progress);
public partial class Main
{
    private readonly Dictionary<int,BuildingVisualState> buildingVisualStates=new();
    private float[] buildingOwnerEfficiency=System.Array.Empty<float>();
    private int damagedBuildingGroupsRemaining;
    private void PrepareBuildingVisualStates()
    {
        buildingVisualStates.Clear();damagedBuildingGroupsRemaining=0;
        if(buildingOwnerEfficiency.Length!=sim.Teams.Length)buildingOwnerEfficiency=new float[sim.Teams.Length];
        for(int owner=0;owner<sim.Teams.Length;owner++)buildingOwnerEfficiency[owner]=sim.Efficiency(owner);
        foreach(var unit in sim.Units)
        {
            if(!unit.Alive||!unit.Building||!CanView(unit))continue;
            float completion=unit.Construction<=0?1:Mathf.Clamp(1-unit.Construction/Mathf.Max(.01f,Content.Get(unit.Kind).Seconds),0,1);
            bool ours=unit.Team==LocalOwner;
            bool offline=unit.DisabledUntil>sim.Time;
            bool low=ours&&unit.Ready&&unit.Variant.Economy.Power<0&&buildingOwnerEfficiency[unit.Team]<1;
            bool working=ours&&unit.Ready&&!offline&&unit.Queue.Count>0;
            float progress=ours&&unit.Queue.Count>0?Mathf.Clamp(1-unit.Queue[0].Remaining/Content.Get(unit.Queue[0].Kind).Seconds,0,1):0;
            // Repair consumes 5 credits/sec in the fixed 30 Hz economy step. A toggle
            // alone must not show active welding while the owner cannot afford it.
            bool repair=ours&&unit.Ready&&unit.RepairEnabled&&unit.Hp<unit.MaxHp&&sim.Teams[unit.Team].Credits>=5f/30;
            float damage=unit.Ready?Mathf.Clamp(1-unit.Hp/unit.MaxHp,0,1):0;
            buildingVisualStates[unit.Id]=new(completion,damage,offline,low,working,repair,progress);
            if(damage>=.35f&&EnvironmentOnScreen(SurfacePoint(unit.Position),180))damagedBuildingGroupsRemaining++;
        }
    }
    private void DrawBuildingBody(Unit unit,Vector2 point,Color tint)
    {
        var (texture,bounds)=BuildingSprite(unit.Kind,unit.Faction);
        if(texture==null)return;
        if(!buildingVisualStates.TryGetValue(unit.Id,out var state))
        {DrawBuildingSprite(unit.Kind,point,tint,unit.Faction);return;}
        float shade=1-state.Damage*.24f;
        if(state.Offline)shade*=.62f;
        tint*=new Color(shade,shade,shade)*NightUnitLight;
        var target=new Rect2(point+bounds.Position,bounds.Size);
        if(state.Completion>=1){DrawTextureRect(texture,target,false,tint);return;}
        // A faint blueprint retains the intended footprint while the assembled body
        // grows from its ground anchor. Picking still uses the full intended outline.
        DrawTextureRect(texture,target,false,new Color(.50f,.66f,.73f,.20f));
        float reveal=.12f+state.Completion*.88f;
        float hidden=1-reveal;
        var shown=new Rect2(target.Position+new Vector2(0,target.Size.Y*hidden),new Vector2(target.Size.X,target.Size.Y*reveal));
        var pixels=texture.GetSize();
        DrawTextureRectRegion(texture,shown,new Rect2(0,pixels.Y*hidden,pixels.X,pixels.Y*reveal),tint);
        DrawConstructionSparks(unit,target,hidden);
    }
    private void DrawBuildingActivity(Unit unit,Vector2 point)
    {
        if(!buildingVisualStates.TryGetValue(unit.Id,out var state)||!EnvironmentOnScreen(point,180))return;
        if(state.Completion<1){DrawConstructionSite(unit,point);return;}
        var bounds=BuildingSprite(unit.Kind,unit.Faction).Bounds;
        var front=point+new Vector2(0,Mathf.Max(12,bounds.End.Y-5));
        DrawBuildingAmbience(unit,point,state,bounds);
        if(state.Working||unit.Team==LocalOwner&&unit.Queue.Count>0)
        {
            var color=state.Offline?new Color("db735c"):state.LowPower?new Color("e6b960"):cyan;
            DrawRect(new Rect2(front-new Vector2(22,1),new Vector2(44,5)),new Color("142128"));
            DrawRect(new Rect2(front-new Vector2(20,0),new Vector2(40*state.Progress,3)),new Color(color,.8f));
            // Three physical-looking work lights advance only while production runs.
            float speed=state.LowPower?.35f:1;
            int active=(int)(sim.Time*4*speed)%3;
            for(int lamp=0;lamp<3;lamp++)
                DrawCircle(front+new Vector2(-11+lamp*11,-7),2,state.Working&&lamp==active?color:new Color("4a585d"));
        }
        if(state.Offline||state.LowPower)
        {
            var at=point+new Vector2(bounds.Size.X*.30f,bounds.Position.Y*.35f);
            var warning=state.Offline?new Color("ee796b"):new Color("efc367");
            DrawCircle(at,8,new Color("172229",.92f));
            DrawLine(at+new Vector2(2,-6),at+new Vector2(-3,1),warning,2,true);
            DrawLine(at+new Vector2(-3,1),at+new Vector2(3,-1),warning,2,true);
            DrawLine(at+new Vector2(3,-1),at+new Vector2(-2,6),warning,2,true);
            if(state.Offline)DrawLine(at-new Vector2(6,6),at+new Vector2(6,6),warning,1.5f,true);
        }
        if(state.Repairing)
        {
            var at=front+new Vector2(-bounds.Size.X*.25f,-10);
            float pulse=.45f+.35f*Mathf.Sin(sim.Time*7+unit.Id);
            DrawCircle(at,6,new Color("152b29",.9f));
            DrawLine(at-new Vector2(3,0),at+new Vector2(3,0),new Color(.58f,1,.78f,pulse+.2f),2,true);
            DrawLine(at-new Vector2(0,3),at+new Vector2(0,3),new Color(.58f,1,.78f,pulse+.2f),2,true);
        }
        if(state.Damage<.35f||environmentMask==null)return;
        int vents=state.Damage>.65f?2:1;
        int available=secondaryParticlesRemaining-reservedDestructionParticles;
        int allowance=damagedBuildingGroupsRemaining>0?Mathf.Min(vents*4,(available+damagedBuildingGroupsRemaining-1)/damagedBuildingGroupsRemaining):0;
        damagedBuildingGroupsRemaining=Mathf.Max(0,damagedBuildingGroupsRemaining-1);
        // Rendered flames replace the procedural heat glow when the loop is available.
        if(!DrawBuildingFlames(unit,point,state,bounds)&&state.Damage>.65f&&secondaryParticlesRemaining>reservedDestructionParticles)
        {
            var heat=point+new Vector2(-bounds.Size.X*.14f,bounds.Position.Y*.48f);
            float flicker=.65f+.15f*Mathf.Sin(sim.Time*11+unit.Id);
            DrawTextureRect(environmentMask,new Rect2(heat-new Vector2(8,8),new Vector2(16,16)),false,new Color(1,.36f,.08f,flicker));
            DrawCircle(heat,1.8f,new Color(1,.74f,.28f,flicker));
        }
        for(int vent=0;vent<vents;vent++)for(int puff=0;puff<4&&allowance>0&&TrySpendSecondaryParticle();puff++,allowance--)
        {
            float age=(sim.Time*.35f+puff*.25f+unit.Id*.137f)%1;
            var at=point+new Vector2((vent==0?-.14f:.19f)*bounds.Size.X+age*12,bounds.Position.Y*.55f-age*45);
            float size=20+age*30;
            float alpha=(1-age)*(.35f+state.Damage*.35f);
            DrawTextureRect(environmentMask,new Rect2(at-Vector2.One*size*.5f,Vector2.One*size),false,new Color(.12f,.15f,.17f,alpha));
        }
    }
    private void DrawConstructionSite(Unit unit,Vector2 origin)
    {
        float progress=Mathf.Clamp(1-unit.Construction/Content.Get(unit.Kind).Seconds,0,1);
        var sprite=BuildingSprite(unit.Kind,unit.Faction);
        float width=sprite.Texture!=null?sprite.Bounds.Size.X*.42f:28;
        float height=sprite.Texture!=null?-sprite.Bounds.Position.Y*.8f:40;
        var amber=new Color("edc780");
        var left=origin+new Vector2(-width,0);var right=origin+new Vector2(width,0);
        foreach(var foot in new[]{left,right})
        {
            DrawLine(foot,foot-new Vector2(0,height),new Color(amber,.65f),1,true);
            DrawLine(foot-new Vector2(4,0),foot+new Vector2(4,0),amber,2,true);
            for(int level=10;level<height;level+=12)
                DrawLine(foot+new Vector2(-3,-level),foot+new Vector2(3,-level-4),amber,1,true);
        }
        // Assembly rail rises with construction progress; it disappears when ready.
        var lift=new Vector2(0,height*(.2f+.8f*progress));
        DrawLine(left-lift,right-lift,new Color(amber,.8f),1,true);
        DrawCircle(left-lift,2,amber);DrawCircle(right-lift,2,amber);
        DrawRect(new Rect2(origin+new Vector2(-24,10),new(48,4)),new Color("16252c"));
        DrawRect(new Rect2(origin+new Vector2(-24,10),new(48*progress,4)),amber);
    }
}
