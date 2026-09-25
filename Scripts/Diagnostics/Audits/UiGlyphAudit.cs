// UiGlyphAudit.cs — 检查界面图标和字形的显示。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditUiGlyphs。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// `--ui-glyph-audit` is the automated test for the catalog icons. It lays every building and unit out as a card,
// captures the real renderer once and measures each icon box from the pixels:
//
//   ink       share of the box the icon covers. Too little means nothing was drawn (a missing atlas or sprite);
//             too much means the icon has flooded its box.
//   contrast  mean luminance difference between the icon's pixels and the card fill. This is the number that
//             says whether an icon reads on the paper surface or washes out into it.
//   edgeInk   icon pixels touching the border of the box, i.e. the icon is clipped.
//
// The thresholds below are set from the measured values with margin, so a later change that drops an atlas, clips
// a silhouette or flattens the contrast fails here instead of being noticed by eye weeks later.
public partial class Main
{
    /// <summary>图标审计记录的单位类型、矩形区域与矢量标记。</summary>
    private sealed record GlyphBox(Kind Kind,Rect2 Box,bool Vector);
    private async Task AuditUiGlyphs()
    {
        try
        {
            pauseWhenUnfocused=false;terrainComparisonCapture=true;
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);UpdateMenuAiControls();
            StartMatch();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(!running||sim==null)throw new Exception("The glyph audit could not start a match");
            paused=true;sim.ComputerEnabled=false;
            var faction=sim.Teams[0].Faction;
            // One card per catalog entry, laid out as a grid over the battlefield. The grid is outside the sidebar
            // so the measurement never depends on scroll position or on which tab happens to be open.
            const int columns=6;
            const float cardWidth=120,cardHeight=96,stepX=128,stepY=104;
            var stage=new Control{Position=new Vector2(560,120),Size=new Vector2(columns*stepX,6*stepY),MouseFilter=Control.MouseFilterEnum.Ignore};
            ui.AddChild(stage);
            var kinds=Content.Buildings.Concat(Content.Troops).ToArray();
            var boxes=new List<GlyphBox>();
            for(int index=0;index<kinds.Length;index++)
            {
                var kind=kinds[index];
                var card=new ColorRect{Position=new Vector2(index%columns*stepX,index/columns*stepY),Size=new Vector2(cardWidth,cardHeight),Color=new Color(UiPalette.PaperRaised)};
                stage.AddChild(card);
                // The catalog shows a rendered building sprite or a unit glyph; the audit measures whichever the
                // sidebar itself would put on the card.
                var sprite=BuildingSprite(kind,faction);
                bool vector=false;
                if(sprite.Texture!=null&&kind!=Kind.Tank&&kind!=Kind.Artillery&&kind!=Kind.Harvester&&kind!=Kind.Medic)
                {
                    // The size has to be applied after the node enters the tree: a TextureRect takes its minimum
                    // size from the texture when it becomes ready, which silently turned these into 1254x1254
                    // controls and left the measured box sitting on a transparent corner.
                    var icon=new TextureRect{Texture=CatalogThumbnail(kind,faction)??sprite.Texture,
                        ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
                        MouseFilter=Control.MouseFilterEnum.Ignore};
                    card.AddChild(icon);
                    icon.Position=new Vector2(6,4);icon.Size=new Vector2(38,30);icon.CustomMinimumSize=Vector2.Zero;
                }
                else
                {
                    var glyph=new CatalogGlyph{Kind=kind,Faction=faction,TurretPlatform=kind==Kind.Turret?turretPlatformTexture:null,
                        Position=new Vector2(6,4),Size=new Vector2(38,30),MouseFilter=Control.MouseFilterEnum.Ignore};
                    card.AddChild(glyph);
                    SetFactionGlyph(glyph,faction);
                    vector=true;
                }
                // Global design-space box: the stage origin has to be added, or the measurement samples the
                // corner of the screen instead of the icon.
                boxes.Add(new GlyphBox(kind,new Rect2(stage.Position.X+index%columns*stepX+6,stage.Position.Y+index/columns*stepY+4,38,30),vector));
            }
            for(int settle=0;settle<4;settle++)
            {
                QueueRedraw();GetWindow().GrabFocus();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
            var image=GetViewport().GetTexture().GetImage();
            if(image==null||image.IsEmpty())throw new Exception("The renderer returned no image for the glyph audit");
            float scale=image.GetWidth()/ScreenSize.X;
            var failures=new List<string>();
            var report=new List<object>();
            foreach(var entry in boxes)
            {
                // The card fill is sampled from the card itself, just outside the icon box.
                var fill=image.GetPixel(Mathf.RoundToInt((entry.Box.Position.X+entry.Box.Size.X+8)*scale),
                    Mathf.RoundToInt((entry.Box.Position.Y+entry.Box.Size.Y*.5f)*scale));
                float background=fill.R*.299f+fill.G*.587f+fill.B*.114f;
                int ink=0,total=0,edge=0;double sum=0;
                int x0=Mathf.RoundToInt(entry.Box.Position.X*scale),y0=Mathf.RoundToInt(entry.Box.Position.Y*scale);
                int width=Mathf.RoundToInt(entry.Box.Size.X*scale),height=Mathf.RoundToInt(entry.Box.Size.Y*scale);
                for(int y=y0;y<y0+height&&y<image.GetHeight();y++)
                for(int x=x0;x<x0+width&&x<image.GetWidth();x++)
                {
                    var pixel=image.GetPixel(x,y);
                    float luminance=pixel.R*.299f+pixel.G*.587f+pixel.B*.114f;
                    total++;
                    // Luminance here is 0..1, so the "differs from the card" threshold is 6/255, not 6.
                    if(Math.Abs(luminance-background)<=6f/255f)continue;
                    ink++;sum+=Math.Abs(luminance-background);
                    bool border=x<=x0+1||x>=x0+width-2||y<=y0+1||y>=y0+height-2;
                    if(border&&pixel.A>.35f)edge++;
                }
                double inkPercent=total==0?0:100.0*ink/total;
                double contrast=ink==0?0:sum/ink*255;
                report.Add(new{kind=entry.Kind.ToString(),inkPercent=Math.Round(inkPercent,1),contrast=Math.Round(contrast,1),edgeInk=edge});
                if(inkPercent<4)failures.Add($"{entry.Kind}: only {inkPercent:F1}% of its box carries ink (nothing drawn, or an atlas failed to load)");
                if(inkPercent>70)failures.Add($"{entry.Kind}: {inkPercent:F1}% of its box is ink, so the icon has flooded the card");
                if(contrast<11)failures.Add($"{entry.Kind}: contrast {contrast:F1} against the card fill is too flat to read");
                // Only the vector glyphs can be clipped by their own control: a rendered sprite is fitted inside
                // its box by the TextureRect, so ink on the box edge there is the art's own margin, not a defect.
                if(entry.Vector&&edge>2)failures.Add($"{entry.Kind}: {edge} ink pixels touch the box border, so the icon is clipped");
            }
            foreach(var row in report)GD.Print($"UI_GLYPH {System.Text.Json.JsonSerializer.Serialize(row)}");
            System.IO.Directory.CreateDirectory(".build-cache");
            System.IO.File.WriteAllText(".build-cache/ui-glyph-audit.json",System.Text.Json.JsonSerializer.Serialize(report,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
            if(failures.Count>0)throw new Exception("Glyph audit failed:\n  "+string.Join("\n  ",failures));
            GD.Print($"UI_GLYPH_AUDIT_OK {report.Count} icons measured for ink coverage, contrast and clipping");
            QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr(e);QuitWithAudio(1);}
    }
}
