// ImpactMaterialTests.cs — 命中材质分类、材质音效映射与炮弹落地记录的回归检查。
// 学习顺序：Scripts/Presentation/Rendering/ImpactMaterials.cs → AudioFeedback.cs（MaterialImpactCue）→ 当前测试。
// 使用：完整自检；无头、游戏线程，不绘制也不播放声音。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class ImpactMaterialTests
{
    internal static void Run(Action<bool,string> check)
    {
        var world=new Simulation(0,Faction.Bastion,Faction.Veil){ComputerEnabled=false};
        world.MutableUnits.Clear();world.Rocks.Clear();world.Water.Clear();Array.Clear(world.Elevation);
        world.Spawn(0,Kind.Base,new(3,3));world.Spawn(1,Kind.Base,new(40,30));
        var tank=world.Spawn(1,Kind.Tank,new(20.5f,20.5f));
        var soldier=world.Spawn(1,Kind.Infantry,new(24.5f,20.5f));
        var barracks=world.Spawn(1,Kind.Barracks,new(28,20));
        var hornet=world.Spawn(1,Kind.Hornet,new(32.5f,20.5f));
        world.Water.Add(new Vector2I(14,10));
        Shot At(Vector2 to,bool toAir=false)=>new(new Vector2(10,10),to,false,0,ToAir:toAir,SourceKind:Kind.Tank,SourceFaction:Faction.Bastion);
        check(Main.ClassifyImpact(world,At(tank.Position))==ImpactMaterial.Armor,"a round on a tank strikes armour");
        check(Main.ClassifyImpact(world,At(soldier.Position))==ImpactMaterial.Infantry,"a round on a soldier strikes infantry");
        // The cross footprint's side cell is still the building, not the ground beside it.
        check(Main.ClassifyImpact(world,At(barracks.Position+Vector2.Right))==ImpactMaterial.Structure,"a round on any footprint cell strikes the structure");
        check(Main.ClassifyImpact(world,At(hornet.Position,toAir:true))==ImpactMaterial.Air,"a round on an aircraft bursts in the air");
        check(Main.ClassifyImpact(world,At(new(14.5f,10.5f)))==ImpactMaterial.Water,"a round into open water splashes");
        check(Main.ClassifyImpact(world,At(new(8.5f,25.5f)))==ImpactMaterial.Ground,"a round into open ground raises dust");
        // Sound follows the material without overriding energy or air voices.
        check(SoundSynthesis.MaterialImpactCue("impact_metal",ImpactMaterial.Water)=="impact_water","a shell into water splashes");
        check(SoundSynthesis.MaterialImpactCue("ricochet",ImpactMaterial.Ground)=="impact_earth","a bullet into ground thuds");
        check(SoundSynthesis.MaterialImpactCue("impact_metal",ImpactMaterial.Armor)=="impact_metal","a shell on armour still rings");
        check(SoundSynthesis.MaterialImpactCue("impact_energy",ImpactMaterial.Water)=="impact_energy","energy hits keep their voice");
        check(SoundSynthesis.MaterialImpactCue(null,ImpactMaterial.Ground)==null,"a silent shot stays silent");
        // Classification is a read: no unit, cell or hash changes.
        ulong before=world.WorldHash();
        Main.ClassifyImpact(world,At(tank.Position));
        check(world.WorldHash()==before,"impact classification does not change the world");
        // A landing siege shell names its weapon so dust, scorch and fireball can be sized; a shell landing
        // writes only the presentation shot list, which no hash reads.
        world.Shells.Add(new Shell(0,new(10,20),new(20.5f,20.5f),world.Time,world.Time));
        world.Tick(1f/30);
        var landing=world.Shots.FirstOrDefault(s=>s.From==s.To&&s.To==new Vector2(20.5f,20.5f));
        check(landing?.SourceKind==Kind.Artillery&&Main.LandingShell(landing),"a landing siege shell records its weapon");
        check(Main.VisualShotLifetime(landing!)>Main.VisualShotLifetime(new Shot(Vector2.Zero,Vector2.Zero,false,0)),"a landing shell keeps its fireball longer than a plain flash");
    }
}
