// EnvironmentReview.cs — 构造环境美术的原生审阅场景。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditEnvironmentReview。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：构造环境美术的原生审阅场景；与同名 partial 类型共享状态。
public partial class Main
{
    // Reproducible lived-in bases on unmodified authored maps, with the actual HUD and shroud.
    private async Task AuditEnvironmentReview()
    {
        try
        {
            await WaitForWindowMode(Window.ModeEnum.Windowed);GetWindow().Size=new(1600,1000);
            for(int i=0;i<5;i++)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
            running=true;paused=false;terrainComparisonCapture=true;pauseWhenUnfocused=false;
            menu.Visible=false;sidebar.Visible=true;selected.Clear();placing=null;
            foreach(var style in new[]{TerrainStyle.Basin,TerrainStyle.Snow,TerrainStyle.Desert})
            {
                int index=Array.FindIndex(Maps.All,map=>map.Style==style);
                sim=new Simulation(index,Faction.Bastion,Faction.Veil){ComputerEnabled=false};
                sim.Teams[0].Credits=6000;var home=sim.Base(0).Position;
                foreach(var kind in new[]{Kind.PowerPlant,Kind.Refinery,Kind.Barracks,Kind.PowerPlant,Kind.Factory})
                {
                    var sites=Enumerable.Range(0,sim.Width).SelectMany(x=>Enumerable.Range(0,sim.Height).Select(y=>new Vector2(x,y)))
                        .Where(p=>p.DistanceSquaredTo(home)<75).OrderBy(p=>p.DistanceSquaredTo(home+new Vector2(3,3)));
                    sim.RefreshVision();
                    foreach(var site in sites)
                        if(sim.Build(0,kind,site,out _)){sim.Units[^1].Construction=0;break;}
                }
                foreach(var site in Enumerable.Range(0,sim.Width).SelectMany(x=>Enumerable.Range(0,sim.Height).Select(y=>new Vector2(x,y)))
                    .Where(p=>sim.Terrain(Simulation.Cell(p))&&p.DistanceSquaredTo(home+new Vector2(5,3))<16&&sim.Units.All(u=>u.Position.DistanceSquaredTo(p)>3)).Take(5))
                    sim.Spawn(0,Kind.Tank,site);
                sim.RefreshVision();terrainGeometry.Invalidate();spectatorOwner=0;ApplyResponsiveLayout();ResetBattleCamera();
                using(var shot=await TerrainShot())SaveTerrainShot(shot,$"review-{style}-natural");
                spectatorOwner=-1;
                for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
                foreach(var language in new[]{GameLanguage.English,GameLanguage.SimplifiedChinese})
                {
                    Loc.SetLanguage(language,ui);camera.Zoom=1.15f;camera.Offset=Vector2.Zero;
                    camera.Offset=battleCenter-Project(home+new Vector2(5,3));
                    var hash=sim.WorldHash();
                    using var shot=await TerrainShot();SaveTerrainShot(shot,$"review-{style}-{Loc.Store(language)}");
                    foreach(var icon in catalogImages.Values.Where(icon=>icon.Image.IsVisibleInTree()))
                    {
                        var rect=icon.Image.GetGlobalRect();var colors=new System.Collections.Generic.HashSet<uint>();
                        for(int y=(int)rect.Position.Y+2;y<(int)rect.End.Y-2;y++)
                        for(int x=(int)rect.Position.X+2;x<(int)rect.End.X-2;x++)
                            colors.Add(shot.GetPixel(x,y).ToRgba32());
                        if(colors.Count<16)throw new Exception($"Catalog icon disappeared: {icon.Kind}, {language}, colors={colors.Count}");
                    }
                    if(sim.WorldHash()!=hash)throw new Exception("Review drawing changed simulation");
                }
                Loc.SetLanguage(GameLanguage.English,ui);
            }
            ToggleAudioSettings();using(var settings=await TerrainShot())SaveTerrainShot(settings,"review-settings");
            GD.Print("ENVIRONMENT_REVIEW_OK three authored maps, paid base construction, natural fog, bilingual HUD, unchanged render hashes");
            QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr("ENVIRONMENT_REVIEW_FAILED "+error);QuitWithAudio(1);}
    }
}
