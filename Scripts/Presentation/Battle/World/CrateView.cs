// CrateView.cs — 绘制当前可见的奖励箱，以及拾取后的飘字反馈。
// 学习顺序：Scripts/Simulation/Crates.cs → Scripts/Presentation/Battle/World/TechSiteView.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；DrawCrates 在科技设施之后绘制，只读取模拟状态，不下达命令。拾取提示音沿用 Notice 的提示音。
// 阅读入口：DrawCrates、LoadCrateArt。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md、tools/render_tech_sites.py。

using Godot;
using System;
using System.Text.Json;
namespace SignalFront;

public partial class Main
{
    private Texture2D? crateTexture;
    private Vector2 cratePivot=new(.5f,.72f);
    private bool crateArtLoaded;
    private const float CrateDrawWidth=30;

    private void LoadCrateArt()
    {
        crateArtLoaded=true;
        const string directory="res://Assets/TechSites/";
        if(!FileAccess.FileExists(directory+"sprites-v1.json"))return;
        using var document=JsonDocument.Parse(FileAccess.GetFileAsString(directory+"sprites-v1.json"));
        if(!document.RootElement.GetProperty("sprites").TryGetProperty("crate",out var sprite))return;
        crateTexture=GD.Load<Texture2D>(directory+sprite.GetProperty("file").GetString());
        var pivot=sprite.GetProperty("groundPivot");cratePivot=new(pivot[0].GetSingle(),pivot[1].GetSingle());
    }

    // Crates show only where the viewer currently has vision - a crate in the fog is a surprise, as in the
    // original. Each one bobs and glows so it reads as a pickup at battlefield zoom.
    private void DrawCrates()
    {
        if(!running||!sim.Rules.BonusCrates)return;
        if(!crateArtLoaded)LoadCrateArt();
        float clock=(float)Time.GetTicksMsec()/1000f;
        foreach(var crate in sim.Crates)
        {
            if(!ViewerVisible(crate.Position))continue;
            var ground=Project(crate.Position);
            float phase=crate.Id*.7f,bob=MathF.Sin(clock*3+phase)*1.5f;
            EffectBasis(crate.Position,out var center,out var ex,out var ey);
            DrawColoredPolygon(EffectArt.Loop(center,ex,ey,.42f,20),new Color(0,0,0,.32f));
            float glow=.35f+.25f*MathF.Sin(clock*4+phase);
            DrawPolyline(EffectArt.Loop(center,ex,ey,.55f,24),new Color(1,.86f,.42f,glow),1.4f,true);
            if(crateTexture!=null)
            {
                var size=new Vector2(CrateDrawWidth,CrateDrawWidth*crateTexture.GetHeight()/crateTexture.GetWidth());
                DrawTextureRect(crateTexture,new Rect2(ground+new Vector2(0,-bob)-cratePivot*size,size),false,NightUnitLight);
            }
            else DrawRect(new Rect2(ground-new Vector2(9,18+bob),new Vector2(18,18)),new Color("8a6a3a"));
        }
        foreach(var pickup in sim.CratePickups)
        {
            float age=sim.Time-pickup.At;
            if(age<0||age>2.4f||pickup.Team!=ViewOwner&&!ViewerVisible(pickup.Position))continue;
            string text=pickup.Kind switch
            {
                CrateKind.Money=>$"+${Simulation.CrateMoney}",CrateKind.Heal=>Loc.T("Repaired"),
                CrateKind.Veteran=>Loc.T("Promoted"),_=>Loc.T("Map revealed")
            };
            var color=pickup.Kind==CrateKind.Money?new Color(1,.86f,.36f):new Color(.55f,.95f,.65f);
            color.A=Mathf.Clamp(2.4f-age,0,1);
            WorldLabel(Project(pickup.Position)+new Vector2(0,-30-age*18),text,13,color);
        }
    }
}
