// MovementFeedbackCache.cs — 从实际位移采样短期车辙和扬尘，拥有全部表现缓存。
// 学习顺序：UnitModels.cs → EnvironmentArt.cs → MovementFeedbackView.cs。
// 使用方式：游戏线程每次绘制前 Observe；世界、观看者或时间跳转时清空，不修改模拟。
// 阅读入口：Observe、Clear、Tracks、Puffs；位置为世界坐标，时间为模拟秒。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;

/// <summary>Bounded, disposable-by-clearing decoration. No unit references or saved/replay state.</summary>
internal sealed class MovementFeedbackCache
{
    internal enum Surface { Soil, Snow, Wet, Paved }
    internal readonly record struct Track(Vector2 From,Vector2 To,float At,Surface Ground);
    internal readonly record struct Puff(Vector2 Position,Vector2 Direction,float At,Surface Ground);
    private readonly record struct Sample(Vector2 Position,Vector2 Mark,float At);
    // Together with the simulation's existing 96 destruction scars, at most 256 ground marks.
    internal const int TrackCapacity=160,PuffCapacity=40;
    internal const float TrackLife=24,PuffLife=1.2f;
    internal readonly Queue<Track> Tracks=new(TrackCapacity);
    internal readonly Queue<Puff> Puffs=new(PuffCapacity);
    private readonly Dictionary<int,Sample> samples=new();
    private readonly List<int> retired=new();
    private readonly HashSet<Vector2I> wet=new(),paved=new();
    private Simulation? world;
    private int viewer;
    private float time=-1;

    public void Clear()
    {
        Tracks.Clear();Puffs.Clear();samples.Clear();retired.Clear();wet.Clear();paved.Clear();
        world=null;time=-1;
    }

    /// <summary>Only observed actual displacement emits effects; a queued but blocked order emits none.</summary>
    public void Observe(Simulation current,int owner,IReadOnlyList<CityDistrictLayout.Road> streets)
    {
        if(!ReferenceEquals(world,current)||viewer!=owner||current.Time<time||current.Time-time>.5f)
        {
            Clear();world=current;viewer=owner;
            foreach(var cell in current.Map.Wetlands??Array.Empty<Vector2I>())wet.Add(cell);
            if(current.Map.LayoutRevision>0)
            {
                foreach(var road in current.Map.Roads??Array.Empty<Vector2[]>())
                    for(int i=1;i<road.Length;i++)PaintRoad(road[i-1],road[i]);
                foreach(var road in streets)PaintRoad(road.A,road.B);
            }
        }
        if(current.Time==time)return;
        time=current.Time;
        while(Tracks.TryPeek(out var track)&&time-track.At>=TrackLife)Tracks.Dequeue();
        while(Puffs.TryPeek(out var puff)&&time-puff.At>=PuffLife)Puffs.Dequeue();
        foreach(var unit in current.Units)
        {
            if(!unit.Alive||unit.Building||unit.Airborne||unit.Seaborne||
                unit.Kind is Kind.Infantry or Kind.Rocket||
                owner>=0&&(!current.CanSee(owner,unit)||!current.IsVisible(owner,unit.Position)))continue;
            var position=unit.Position;
            if(!samples.TryGetValue(unit.Id,out var old))old=new(position,position,time);
            float delta=position.DistanceTo(old.Position),distance=position.DistanceTo(old.Mark);
            // Discontinuities (teleport, seek, transport) must never draw a line across the map.
            bool continuous=delta<=Math.Max(.5f,unit.Speed*(time-old.At)*2)&&distance<2;
            var mark=old.Mark;
            if(!continuous)mark=position;
            else if(distance>=.28f)
            {
                var cell=Simulation.Cell(position);
                if(current.Terrain(cell)&&current.Terrain(Simulation.Cell(mark)))
                {
                    var ground=paved.Contains(cell)?Surface.Paved:wet.Contains(cell)?Surface.Wet:
                        current.Map.Style==TerrainStyle.Snow?Surface.Snow:Surface.Soil;
                    bool hover=unit.Kind==Kind.Tank&&unit.Faction==Faction.Resonance;
                    if(!hover)
                    {
                        if(Tracks.Count==TrackCapacity)Tracks.Dequeue();
                        Tracks.Enqueue(new(mark,position,time,ground));
                    }
                    if(ground!=Surface.Paved)
                    {
                        if(Puffs.Count==PuffCapacity)Puffs.Dequeue();
                        Puffs.Enqueue(new(position,(position-mark).Normalized(),time,ground));
                    }
                }
                mark=position;
            }
            samples[unit.Id]=new(position,mark,time);
        }
        // Forget hidden/dead units immediately so reappearance cannot join an unseen route.
        retired.Clear();
        foreach(var pair in samples)if(pair.Value.At!=time)retired.Add(pair.Key);
        foreach(int id in retired)samples.Remove(id);
    }

    private void PaintRoad(Vector2 a,Vector2 b)
    {
        int count=Math.Max(1,(int)MathF.Ceiling(a.DistanceTo(b)*2));
        var side=(b-a).Normalized().Orthogonal()*.65f;
        for(int i=0;i<=count;i++)
        {
            var p=a.Lerp(b,i/(float)count);
            paved.Add(Simulation.Cell(p));paved.Add(Simulation.Cell(p+side));paved.Add(Simulation.Cell(p-side));
        }
    }
}
