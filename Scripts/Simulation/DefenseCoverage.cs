// DefenseCoverage.cs — 从已探索地形估计防御覆盖，避免读取隐藏敌情。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：DefenseCoverage。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// 本分文件负责：从已探索地形估计防御覆盖，避免读取隐藏敌情；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    // Cell-center estimates from explored terrain only, never enemy-unit knowledge.
    internal (Vector2I Cell,bool Clear)[] DefenseCoverage(int team,Kind kind,Vector2 origin)
    {
        if(kind is not (Kind.Turret or Kind.PhotonArray)||!IsExplored(team,origin)||!Terrain(Cell(origin)))return Array.Empty<(Vector2I,bool)>();
        float range=new Unit{Kind=kind}.Range;var center=Cell(origin);int radius=(int)Math.Ceiling(range);
        var cells=new List<(Vector2I,bool)>();
        for(int x=Math.Max(0,center.X-radius);x<=Math.Min(Width-1,center.X+radius);x++)
        for(int y=Math.Max(0,center.Y-radius);y<=Math.Min(Height-1,center.Y+radius);y++)
        {
            var target=new Vector2(x,y);
            if(!IsExplored(team,target)||!Terrain(new(x,y))||target.DistanceTo(origin)>range)continue;
            bool clear=true,known=true;int steps=Math.Max(1,(int)(origin.DistanceTo(target)*5));
            for(int i=1;i<steps;i++)
            {
                var point=origin.Lerp(target,i/(float)steps);
                if(!IsExplored(team,point)){known=false;break;}
                if(Rocks.Contains(Cell(point))){clear=false;break;}
            }
            if(known)cells.Add((new(x,y),clear));
        }
        return cells.ToArray();
    }
}
