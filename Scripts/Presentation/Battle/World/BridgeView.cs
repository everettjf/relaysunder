// BridgeView.cs — 绘制桥梁（完好、受损、断桥残段），在小地图上标出，并处理 Ctrl+右键攻击桥梁的命令。
// 学习顺序：Scripts/Simulation/Bridges.cs → Scripts/Presentation/Battle/World/TechSiteView.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；DrawBridges 在水面之后、单位之前绘制，只读取模拟状态；TryBridgeAttackOrder 由 IssueBattleOrder 调用，命令经 IBattleCommands。工程师修桥沿用 TechSiteView 的工程师命令。
// 阅读入口：DrawBridges、BridgeAtScreen、TryBridgeAttackOrder。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;

public partial class Main
{
    private static readonly Color BridgeDeckColor=new("6f6658"),BridgeRailColor=new("a7a196"),BridgePierColor=new("4e4a44");
    private const float BridgeDeckLift=5;

    /// <summary>The bridge whose deck lies under a screen point, standing or fallen, if the viewer has seen it.</summary>
    private Bridge? BridgeAtScreen(Vector2 screen)
    {
        if(!sim.Rules.Bridges||sim.Bridges.Count==0)return null;
        var cell=Simulation.Cell(SurfaceUnproject(screen));
        var bridge=sim.BridgeAt(cell);
        return bridge!=null&&ViewerExplored(bridge.Center)?bridge:null;
    }

    // The abutment occupies the single land cell at each end. Its cap meets
    // the lifted deck at the bank, leaving river cells and raised banks visible.
    private void DrawBridgeApproach(Vector2I bank,Vector2 toward,Vector2 across,float lift)
    {
        if(!ViewerExplored(bank)||!sim.Terrain(bank))return;
        var rear=(Vector2)bank-toward*.48f;
        var lip=(Vector2)bank+toward*.5f;
        Vector2 Raised(Vector2 p)=>Project(p)-new Vector2(0,lift);
        var a=SurfacePoint(rear-across*.42f);var b=SurfacePoint(rear+across*.42f);
        var c=Raised(lip+across*.42f);var d=Raised(lip-across*.42f);
        DrawColoredPolygon(new[]{a,b,c,d},new Color("939186")*NightUnitLight);
        var stripe=new Color("e3c785")*NightUnitLight;
        DrawLine(a.Lerp(b,.1f),d.Lerp(c,.1f),stripe,1.4f,true);
        DrawLine(a.Lerp(b,.9f),d.Lerp(c,.9f),stripe,1.4f,true);
        DrawLine(d,c,new Color("5c605e")*NightUnitLight,1.2f,true);
    }

    private void DrawBridges()
    {
        if(!running||!sim.Rules.Bridges)return;
        foreach(var bridge in sim.Bridges)
        {
            if(!ViewerExplored(bridge.Center))continue;
            bool authored=sim.Map.AuthoredBridges is {Length:>0};
            float lift=(BridgeDeckLift+(authored?sim.ElevationAt(bridge.EndA)*MesaStep:0))*(drawingBattle?1:camera.Zoom);
            var along=(Vector2)(bridge.EndB-bridge.EndA).Sign();
            var across=bridge.Horizontal?Vector2.Down:Vector2.Right;
            Vector2 P(Vector2 world,float up=0)=>Project(world)-new Vector2(0,lift+up);
            var start=(Vector2)bridge.EndA+along*.5f;var end=(Vector2)bridge.EndB-along*.5f;
            if(!legacyEnvironment&&authored)
            {
                DrawBridgeApproach(bridge.EndA,along,across,lift);
                DrawBridgeApproach(bridge.EndB,-along,across,lift);
            }
            float health=Mathf.Clamp(bridge.Hp/bridge.MaxHp,0,1);
            var deck=BridgeDeckColor.Darkened((1-health)*.35f)*NightUnitLight;
            if(bridge.Intact)
            {
                // Piers under every joint, then the deck and its two rails.
                for(int i=0;i<=bridge.Deck.Length;i++)
                {
                    var joint=start+along*i;
                    DrawLine(Project(joint),P(joint),BridgePierColor*NightUnitLight,5);
                }
                DrawColoredPolygon(new[]{P(start-across*.42f),P(end-across*.42f),P(end+across*.42f),P(start+across*.42f)},deck);
                for(int i=1;i<bridge.Deck.Length*3;i++)
                {
                    var plank=start+along*(i/3f);
                    DrawLine(P(plank-across*.42f),P(plank+across*.42f),deck.Darkened(.25f),1);
                }
                foreach(float side in new[]{-.42f,.42f})
                    DrawLine(P(start+across*side,6),P(end+across*side,6),BridgeRailColor*NightUnitLight,1.5f,true);
                if(health<.5f)
                    foreach(var cell in bridge.Deck)
                        DrawLine(P((Vector2)cell+new Vector2(-.2f,.1f)),P((Vector2)cell+new Vector2(.15f,-.15f)),new Color(.15f,.12f,.1f,.8f),1.5f);
            }
            else
            {
                // A fallen span: a short stub at each bank and wreckage in the water between.
                foreach(var (from,toward) in new[]{(start,along),(end,-along)})
                {
                    var tip=from+toward*.55f;
                    DrawColoredPolygon(new[]{P(from-across*.42f),P(tip-across*.3f),P(tip+across*.3f),P(from+across*.42f)},deck.Darkened(.2f));
                    DrawLine(Project(from),P(from),BridgePierColor*NightUnitLight,5);
                }
                foreach(var cell in bridge.Deck)
                {
                    var c=Project(cell);
                    DrawLine(c+new Vector2(-6,1),c+new Vector2(5,-2),deck.Darkened(.4f),2);
                }
            }
        }
    }

    private void DrawBridgesOnMinimap(CanvasItem canvas,Vector2 corner,Vector2 cell)
    {
        if(!sim.Rules.Bridges)return;
        foreach(var bridge in sim.Bridges.Where(b=>ViewerExplored(b.Center)))
            canvas.DrawLine(corner+((Vector2)bridge.EndA+Vector2.One*.5f)*cell,corner+((Vector2)bridge.EndB+Vector2.One*.5f)*cell,
                bridge.Intact?new Color("c9c1ad"):new Color(.8f,.3f,.25f,.8f),bridge.Intact?2:1);
    }

    // Ctrl/Cmd right-click on a standing bridge sends every selected unit that can hit it; returns whether any went.
    private bool TryBridgeAttackOrder(Vector2 screen,InputEventMouseButton button)
    {
        if(BridgeAtScreen(screen) is not {Intact:true} bridge)return false;
        int accepted=0;
        foreach(var unit in sim.Units.Where(u=>u.Alive&&u.Team==LocalOwner&&selected.Contains(u.Id)&&sim.CanAttackBridge(u)).ToArray())
            if(battle.Commands.Execute(new AttackBridgeCommand(LocalOwner,unit.Id,bridge.Id),out _))accepted++;
        if(accepted==0)return false;
        lastEvent=Loc.F("{0} units firing on the bridge.",accepted);
        ShowCommandAcceptance(bridge.Center,true,accepted);
        PlayUnitAcknowledgement("attack");
        return true;
    }
}
