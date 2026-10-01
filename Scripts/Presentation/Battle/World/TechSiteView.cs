// TechSiteView.cs — 绘制并拾取中立科技设施，处理工程师的占领与修理命令和对应光标。
// 学习顺序：Scripts/Simulation/TechSites.cs → Scripts/Presentation/Battle/World/RelayView.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；DrawTechSites 在单位之后绘制已探索的设施，TryEngineerOrder 在 IssueBattleOrder 中先于普通命令处理工程师，命令经 IBattleCommands。
// 阅读入口：DrawTechSites、TechSiteAt、EngineerTargetAt、TryEngineerOrder。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md、tools/render_tech_sites.py。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
namespace SignalFront;

public partial class Main
{
    private readonly Dictionary<TechKind,(Texture2D Texture,Vector2 Pivot,Vector2 Size)> techSiteArt=new();
    private bool techSiteArtLoaded;
    private const float TechSiteDrawWidth=86;

    private void LoadTechSiteArt()
    {
        techSiteArtLoaded=true;
        const string directory="res://Assets/TechSites/";
        if(!FileAccess.FileExists(directory+"sprites-v1.json"))return;
        using var document=JsonDocument.Parse(FileAccess.GetFileAsString(directory+"sprites-v1.json"));
        foreach(var (kind,key) in new[]{(TechKind.OilDerrick,"oil-derrick"),(TechKind.Hospital,"hospital")})
        {
            if(!document.RootElement.GetProperty("sprites").TryGetProperty(key,out var sprite))continue;
            var texture=GD.Load<Texture2D>(directory+sprite.GetProperty("file").GetString());
            if(texture==null)continue;
            var pivot=sprite.GetProperty("groundPivot");
            float width=TechSiteDrawWidth,height=width*texture.GetHeight()/texture.GetWidth();
            techSiteArt[kind]=(texture,new Vector2(pivot[0].GetSingle(),pivot[1].GetSingle()),new Vector2(width,height));
        }
    }

    private static string TechSiteName(TechKind kind)=>kind==TechKind.OilDerrick?"Oil derrick":"Field hospital";

    private Rect2 TechSiteScreenRect(TechSite site)
    {
        if(!techSiteArtLoaded)LoadTechSiteArt();
        var ground=Project(site.Position);float zoom=drawingBattle?1:camera.Zoom;
        if(!techSiteArt.TryGetValue(site.Kind,out var art))return new Rect2(ground-new Vector2(24,40)*zoom,new Vector2(48,48)*zoom);
        return new Rect2(ground-art.Pivot*art.Size*zoom,art.Size*zoom);
    }

    /// <summary>Tech site under a screen point (explored by the viewer), or null.</summary>
    private TechSite? TechSiteAt(Vector2 screen)
    {
        if(!sim.Rules.Engineers)return null;
        foreach(var site in sim.TechSites.OrderByDescending(s=>s.Position.X+s.Position.Y))
            if(ViewerExplored(site.Position)&&TechSiteScreenRect(site).Grow(-6).HasPoint(screen))return site;
        return null;
    }

    private void DrawTechSites()
    {
        if(!running||!sim.Rules.Engineers)return;
        if(!techSiteArtLoaded)LoadTechSiteArt();
        foreach(var site in sim.TechSites.OrderBy(s=>s.Position.X+s.Position.Y))
        {
            if(!ViewerExplored(site.Position))continue;
            var ground=Project(site.Position);
            if(techSiteArt.TryGetValue(site.Kind,out var art))
                DrawTextureRect(art.Texture,new Rect2(ground-art.Pivot*art.Size,art.Size),false,NightUnitLight);
            else DrawRect(new Rect2(ground-new Vector2(18,30),new Vector2(36,30)),new Color("6b6e70"));
            // The owner's pennant: grey and furled while the site is neutral.
            var pole=ground+new Vector2(-30,-6);
            DrawLine(pole,pole+new Vector2(0,-34),new Color("d8dcdc"),1.5f,true);
            var flag=site.Owner<0?new Color("8e9396"):ParticipantColor(site.Owner);
            DrawColoredPolygon(new[]{pole+new Vector2(0,-34),pole+new Vector2(14,-30),pole+new Vector2(0,-25)},flag);
            if(site.Kind==TechKind.Hospital&&site.Owner==ViewOwner&&ViewOwner>=0)
            {
                EffectBasis(site.Position,out var center,out var ex,out var ey);
                DrawPolyline(EffectArt.Loop(center,ex,ey,Simulation.HospitalRadius,48),new Color(.4f,.95f,.6f,.22f),1.2f,true);
            }
            WorldLabel(ground+new Vector2(0,14),Loc.T(TechSiteName(site.Kind))+(site.Owner<0?"":" / "+(site.Owner==ViewOwner?Loc.T("ours"):Loc.T("held"))),10,
                site.Owner<0?new Color("c9cdd0"):flag.Lightened(.3f));
        }
    }

    private void DrawTechSitesOnMinimap(CanvasItem canvas,Vector2 corner,Vector2 cell)
    {
        if(!sim.Rules.Engineers)return;
        foreach(var site in sim.TechSites.Where(s=>ViewerExplored(s.Position)))
        {
            var p=corner+site.Position*cell;
            canvas.DrawRect(new Rect2(p-new Vector2(2.5f,2.5f),new Vector2(5,5)),site.Owner<0?new Color("c9cdd0"):ParticipantColor(site.Owner));
        }
    }

    /// <summary>What an engineer in the selection would do at this screen point: capture or repair, and the target id.</summary>
    private (int Target,bool Repair,Vector2 Goal)? EngineerTargetAt(Vector2 screen)
    {
        if(!sim.Rules.Engineers)return null;
        // A damaged or fallen bridge: the engineer walks to the bank nearest the selection.
        if(BridgeAtScreen(screen) is {} bridge)
        {
            if(!sim.EngineerCanTarget(LocalOwner,bridge.Id))return null;
            var from=sim.Units.Where(u=>u.Alive&&u.Kind==Kind.Engineer&&selected.Contains(u.Id)).Select(u=>u.Position).DefaultIfEmpty(bridge.Center).First();
            return (bridge.Id,true,(Vector2)sim.BridgeEndNear(bridge,from));
        }
        if(TechSiteAt(screen) is {} site)
            return sim.EngineerCanTarget(LocalOwner,site.Id)?(site.Id,false,site.Position):null;
        var structure=PickBattleUnit(sim.Units.Where(u=>u.Alive&&u.Building&&(u.Team==LocalOwner||sim.AreHostile(LocalOwner,u.Team)&&CanView(u))),screen);
        if(structure==null||!sim.EngineerCanTarget(LocalOwner,structure.Id))return null;
        return (structure.Id,structure.Team==LocalOwner,structure.Position);
    }

    // Engineers in the selection take the capture or repair; the rest of the selection gets the ordinary order.
    // Returns the ids that still need an ordinary order (all of them when no engineer acts).
    private HashSet<int> TryEngineerOrder(Vector2 screen,InputEventMouseButton button,bool fromMinimap)
    {
        var remaining=new HashSet<int>(selected);
        if(fromMinimap||moveTarget||button.AltPressed)return remaining;
        var engineers=sim.Units.Where(u=>u.Alive&&u.Team==LocalOwner&&u.Kind==Kind.Engineer&&selected.Contains(u.Id)).ToArray();
        if(engineers.Length==0||EngineerTargetAt(screen) is not {} target)return remaining;
        int accepted=0;
        foreach(var engineer in engineers)
            if(battle.Commands.Execute(new PlayerUnitOrder(LocalOwner,engineer.Id,UnitAction.Capture,target.Target,target.Goal,
                target.Repair?"Engineer repair":"Engineer capture",button.ShiftPressed),out _)){accepted++;remaining.Remove(engineer.Id);}
        if(accepted>0)
        {
            lastEvent=Loc.F(target.Repair?"{0} engineers sent to repair.":"{0} engineers sent to capture.",accepted);
            commandFeedbackPosition=target.Goal;commandFeedbackAttack=false;commandFeedbackUntil=sim.Time+1;
            PlayUnitAcknowledgement("order");
        }
        return remaining;
    }
}
