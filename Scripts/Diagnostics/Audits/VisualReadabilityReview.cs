// VisualReadabilityReview.cs — 审阅建筑素材、所属方标记与视觉筛选。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditBuildingLibrary、AuditOwnershipMarkers、InstallVisualReviewFilter。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;

// 本分文件负责：审阅建筑素材、所属方标记与视觉筛选；与同名 partial 类型共享状态。
public partial class Main
{
    private async System.Threading.Tasks.Task AuditBuildingLibrary()
    {
        sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);sim.Shots.Clear();sim.Ores.Clear();sim.Rocks.Clear();selected.Clear();
        for(int owner=0;owner<3;owner++)sim.Base(owner).Position=new Vector2(3+owner*10,3);
        var kinds=new[]{Kind.Sentinel,Kind.PhotonArray,Kind.Aegis,Kind.Shipyard,Kind.ChronoChamber,Kind.FieldEmitter};
        int count=0;
        for(int owner=0;owner<3;owner++)foreach(var kind in kinds)
        {
            var faction=Factions.FromChoice(owner);
            if(!FactionRoster.Get(faction,kind).Available)continue;
            if(FactionBuildingTexture(kind,faction)==null)throw new Exception($"Missing rendered building {faction}/{kind}");
            int col=count%5,row=count/5;
            var unit=sim.Spawn(owner,kind,new Vector2(20+col*4+row*8,40-col*4+row*8));
            unit.Hp*=.8f;count++;
        }
        if(count!=14)throw new Exception($"Expected 14 static building variants, got {count}");
        sim.RefreshVision();terrainGeometry.Invalidate();
        camera.Zoom=1;camera.Offset=Vector2.Zero;var focus=Project(new Vector2(36,40));
        foreach(float zoom in new[]{.85f,1.4f})
        {
            camera.Zoom=zoom;camera.Offset=battleCenter-focus*zoom+new Vector2(130,0);
            ulong before=sim.WorldHash();using var frame=await TerrainShot();
            SaveTerrainShot(frame,zoom<1?"building-library-normal":"building-library-near");
            if(before!=sim.WorldHash())throw new Exception("Building library capture changed simulation");
        }
        GD.Print("BUILDING_LIBRARY_REVIEW_OK all 14 available rendered structure variants, two zooms, unchanged simulation hashes; staged land fixture, not shipyard placement validation");
    }

    private async System.Threading.Tasks.Task AuditOwnershipMarkers()
    {
        sim=new Simulation(participants:new MatchParticipants(MatchParticipants.FreeForAll(6,false).Players.Select(p=>p with{Faction=Factions.FromChoice(p.Id%3)}))){ComputerEnabled=false};
        terrainGeometry.Invalidate();
        sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);sim.Ores.Clear();sim.Rocks.Clear();selected.Clear();
        for(int owner=0;owner<6;owner++)
        {
            var point=new Vector2(24+owner*3,36-owner*3);
            sim.Base(owner).Position=point;sim.Base(owner).Hp*=.75f;
            var tank=sim.Spawn(owner,Kind.Tank,point+new Vector2(4,4));tank.Hp*=.6f;
            var air=sim.Spawn(owner,Kind.Hornet,point+new Vector2(7,7));air.Hp*=.6f;
        }
        sim.RefreshVision();UpdateParticipantView();
        camera.Zoom=.85f;camera.Offset=Vector2.Zero;
        var focus=Project(new Vector2(33,33));
        camera.Offset=battleCenter-focus*.85f+new Vector2(130,0);
        ulong before=sim.WorldHash();
        using var frame=await TerrainShot();SaveTerrainShot(frame,"six-seat-ownership");
        if(before!=sim.WorldHash())throw new Exception("Ownership overlay changed simulation");
        // Equalize owner colors for the shape check so a color difference cannot make it pass.
        var savedPalette=ParticipantPalette.ToArray();
        Image monochrome;
        try
        {
            for(int owner=0;owner<ParticipantPalette.Length;owner++)ParticipantPalette[owner]=Colors.White;
            monochrome=await TerrainShot();SaveTerrainShot(monochrome,"six-seat-monochrome-markers");
        }
        finally {Array.Copy(savedPalette,ParticipantPalette,savedPalette.Length);}
        using var markerFrame=monochrome;
        if(before!=sim.WorldHash())throw new Exception("Monochrome ownership capture changed simulation");
        float pixelScale=markerFrame.GetWidth()/ScreenSize.X;
        var hashes=new System.Collections.Generic.HashSet<string>();
        for(int owner=0;owner<6;owner++)
        {
            var center=(minimapOrigin+new Vector2(4+owner*24,110))*pixelScale;
            int radius=(int)MathF.Ceiling(5*pixelScale);
            using var mark=markerFrame.GetRegion(new Rect2I((int)center.X-radius,(int)center.Y-radius,radius*2,radius*2));
            hashes.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(mark.GetData())));
        }
        if(hashes.Count!=6)throw new Exception("Rendered seat legend merged two owner markers");
        GD.Print("OWNERSHIP_REVIEW_OK six seats, two players per faction, damaged ground/air/building badges, six distinct equal-color rendered legend shapes, unchanged world hash");
    }

    // Audit-only screen transform. Source artwork and simulation stay untouched.
    // Machado 2009/2010 severity-1 matrices, checked against Colour's published dataset:
    // https://raw.githubusercontent.com/colour-science/colour/develop/colour/blindness/datasets/machado2010.py
    private void InstallVisualReviewFilter()
    {
        var option=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--visual-filter="));
        if(option==null)return;
        string mode=option.Split('=',2)[1];
        (Vector3 R,Vector3 G,Vector3 B) rows=mode switch
        {
            "grayscale"=>(new(.2126f,.7152f,.0722f),new(.2126f,.7152f,.0722f),new(.2126f,.7152f,.0722f)),
            "protan"=>(new(.152286f,1.052583f,-.204868f),new(.114503f,.786281f,.099216f),new(-.003882f,-.048116f,1.051998f)),
            "deutan"=>(new(.367322f,.860646f,-.227968f),new(.280085f,.672501f,.047413f),new(-.011820f,.042940f,.968881f)),
            "tritan"=>(new(1.255528f,-.076749f,-.178779f),new(-.078411f,.930809f,.147602f),new(.004733f,.691367f,.303900f)),
            _=>throw new ArgumentException("Unknown visual filter: "+mode)
        };
        var shader=new Shader{Code="""
            shader_type canvas_item;
            render_mode unshaded, blend_disabled;
            uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_nearest;
            uniform vec3 row_r;
            uniform vec3 row_g;
            uniform vec3 row_b;
            uniform bool hdr_input;
            vec3 linearize(vec3 c) {
                return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), greaterThan(c, vec3(0.04045)));
            }
            vec3 encode(vec3 c) {
                return mix(c * 12.92, 1.055 * pow(c, vec3(1.0 / 2.4)) - 0.055, greaterThan(c, vec3(0.0031308)));
            }
            void fragment() {
                vec4 source = textureLod(screen_texture, SCREEN_UV, 0.0);
                vec3 c = hdr_input ? source.rgb : linearize(source.rgb);
                vec3 transformed = clamp(vec3(dot(row_r,c), dot(row_g,c), dot(row_b,c)), vec3(0.0), vec3(1.0));
                COLOR = vec4(hdr_input ? transformed : encode(transformed), source.a);
            }
            """};
        var material=new ShaderMaterial{Shader=shader};
        material.SetShaderParameter("row_r",rows.R);material.SetShaderParameter("row_g",rows.G);material.SetShaderParameter("row_b",rows.B);
        material.SetShaderParameter("hdr_input",GetViewport().UseHdr2D);
        var layer=new CanvasLayer{Layer=100};AddChild(layer);
        var overlay=new ColorRect{Material=material,MouseFilter=Control.MouseFilterEnum.Ignore};
        layer.AddChild(overlay);overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        GD.Print($"VISUAL_REVIEW_FILTER mode={mode} hdr2d={GetViewport().UseHdr2D}; approximate display simulation, not user accessibility acceptance");
    }
}
