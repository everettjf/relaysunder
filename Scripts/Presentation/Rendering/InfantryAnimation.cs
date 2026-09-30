// InfantryAnimation.cs — 加载 Blender 渲染的步兵动画图集，按移动、开火、待命与阵亡选择帧，并淡出阵亡躯体。
// 学习顺序：tools/render_faction_tanks.py（--animation）→ Scripts/Presentation/Rendering/FactionAircraftAtlas.cs（DrawRenderedBody）→ 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；图集缺失时回退到单姿态方向图集，只读单位状态，不影响规则。
// 阅读入口：LoadInfantryAnimations、DrawInfantryAnimated、DrawInfantryCorpse。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
namespace SignalFront;

/// <summary>One row per direction, one column per frame; clips name frame ranges within a row.</summary>
internal sealed record InfantryAnimationAtlas(Texture2D Texture,int Directions,int Frames,int FramePixels,float LogicalSize,
    int WalkStart,int WalkCount,int FireStart,int FireCount,int DeathStart,int DeathCount)
{
    public Rect2 Region(int direction,int frame)=>new(new Vector2(frame,direction)*FramePixels,Vector2.One*FramePixels);
    public static InfantryAnimationAtlas? Load(string directory)
    {
        if(!FileAccess.FileExists(directory+"anim-atlas-v1.json")||!ResourceLoader.Exists(directory+"anim-atlas-v1.png"))return null;
        using var document=JsonDocument.Parse(FileAccess.GetFileAsString(directory+"anim-atlas-v1.json"));
        var root=document.RootElement;var clips=root.GetProperty("clips");
        (int,int) Clip(string name)=>(clips.GetProperty(name)[0].GetInt32(),clips.GetProperty(name)[1].GetInt32());
        var texture=GD.Load<Texture2D>(directory+"anim-atlas-v1.png");
        int directions=root.GetProperty("directions").GetInt32(),frames=root.GetProperty("framesPerDirection").GetInt32(),pixels=root.GetProperty("framePixels").GetInt32();
        var (walk,walkCount)=Clip("walk");var (fire,fireCount)=Clip("fire");var (death,deathCount)=Clip("death");
        if(texture==null||texture.GetSize()!=new Vector2(frames*pixels,directions*pixels)||walk+walkCount>frames||fire+fireCount>frames||death+deathCount>frames)
            throw new InvalidOperationException("Invalid infantry animation atlas "+directory);
        return new(texture,directions,frames,pixels,root.GetProperty("logicalFrameSize").GetSingle(),walk,walkCount,fire,fireCount,death,deathCount);
    }
}

public partial class Main
{
    private readonly Dictionary<(Faction,Kind),InfantryAnimationAtlas> infantryAnimations=new();
    private readonly Dictionary<int,float> infantryDeathSeenAt=new();
    private Simulation? infantryDeathWorld;
    private const float CorpseFadeStart=6,CorpseFadeEnd=9;

    private void LoadInfantryAnimations()
    {
        if(OS.GetCmdlineUserArgs().Contains("--static-infantry"))return;
        foreach(var faction in Factions.Playable)
            foreach(var kind in new[]{Kind.Infantry,Kind.Rocket})
                if(InfantryAnimationAtlas.Load($"res://Assets/Factions/{faction}/{kind}/") is {} atlas)infantryAnimations[(faction,kind)]=atlas;
    }

    // Walk while following a route, fire for a moment after each shot, otherwise stand.
    private bool DrawInfantryAnimated(Unit unit,Vector2 position)
    {
        if(!infantryAnimations.TryGetValue((unit.Faction,unit.Kind),out var atlas))return false;
        var heading=VisualFacing(unit);if(heading.LengthSquared()<.001f)heading=Vector2.Right;
        int direction=TankDirectionIndex(heading,atlas.Directions);
        float sinceShot=sim.Time-unit.LastVisualShotAt;
        int frame=sinceShot>=0&&sinceShot<.1f?atlas.FireStart:sinceShot>=0&&sinceShot<.22f?atlas.FireStart+Math.Min(1,atlas.FireCount-1):
            unit.Path.Count>0?atlas.WalkStart+(int)MathF.Floor(sim.Time*11+unit.Id*.37f)%atlas.WalkCount:atlas.WalkStart;
        DrawTextureRectRegion(atlas.Texture,new Rect2(position-Vector2.One*atlas.LogicalSize*.5f,Vector2.One*atlas.LogicalSize),atlas.Region(direction,frame),NightUnitLight);
        return true;
    }

    // A fallen soldier plays the fall, lies still, then fades away instead of leaving a vehicle wreck marker.
    private bool DrawInfantryCorpse(Unit unit,Vector2 position)
    {
        if(unit.Kind is not (Kind.Infantry or Kind.Rocket)||!infantryAnimations.TryGetValue((unit.Faction,unit.Kind),out var atlas))return false;
        if(infantryDeathWorld!=sim){infantryDeathSeenAt.Clear();infantryDeathWorld=sim;}
        if(!infantryDeathSeenAt.TryGetValue(unit.Id,out var diedAt))
        {
            // The destruction record carries the exact time; a body already down when first seen is shown lying.
            diedAt=sim.Time-CorpseFadeEnd;
            foreach(var destruction in sim.Destructions)if(destruction.Id==unit.Id){diedAt=destruction.At;break;}
            infantryDeathSeenAt[unit.Id]=diedAt;
        }
        float age=sim.Time-diedAt;
        if(age>=CorpseFadeEnd)return true;
        int step=Math.Clamp((int)(age/.12f),0,atlas.DeathCount-1);
        float alpha=age<CorpseFadeStart?1:1-(age-CorpseFadeStart)/(CorpseFadeEnd-CorpseFadeStart);
        var heading=unit.Facing.LengthSquared()<.001f?Vector2.Right:unit.Facing;
        var tint=NightUnitLight;tint.A*=alpha;
        DrawTextureRectRegion(atlas.Texture,new Rect2(position-Vector2.One*atlas.LogicalSize*.5f,Vector2.One*atlas.LogicalSize),
            atlas.Region(TankDirectionIndex(heading,atlas.Directions),atlas.DeathStart+step),tint);
        return true;
    }
}
