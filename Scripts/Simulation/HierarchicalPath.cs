// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// HierarchicalPath.cs — 构建分层寻路图、簇入口与阻挡版本缓存。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：BuildHierarchicalGraph、HpaEntranceCell、BlockerStamp、StampBlockers。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
// Hierarchical pathfinding inside the simulation.
//
// A whole-army long-range order on a 96 x 72 theater expands about 1600 cells per unit and costs up to
// 0.85 ms, so sixty-four of them inside one tick reach the entire 30 Hz step budget (measured; see
// docs/NEXT_STEP_PLAN.md workstream D). The flat search fans out because the Manhattan heuristic ties
// across open ground, which is the case the published hierarchical approach (HPA*, Botea et al. 2004)
// addresses: split the map into clusters, precompute the cells that connect a cluster to its neighbours
// ("entrances"), search the much smaller graph of entrances first, then refine each abstract hop with a
// local search that never leaves its cluster.
//
// Rewritten from that design on 2026-09-16, to the same policy rather than the same code: entrances come
// from the terrain layer alone, every edge weight is computed live against the current building blockers
// and cached per building set, a hop with no route inside its own cluster is cached as a failure, and the
// stitched route is validated cell by cell before it is returned. Anything inconsistent falls back to the
// flat search, so a hierarchical bug can cost time but cannot produce an illegal path.
//
// The rewrite is a risk reduction, not a clearance: the same person wrote and read both versions, so it is
// not a clean-room implementation and does not settle the file's notice question. See
// docs/SOURCE_LICENSE_REVIEW.md and docs/NOTICE_REWRITE_COST.md.
public sealed partial class Simulation
{
    public const int HpaClusterSize=12;
    // Every open boundary cell would be an entrance on these mostly-open maps, which makes the abstract
    // graph dense and the local edge costs dominate. Sampling the open boundary keeps the graph
    // connected while cutting the entrance count; cells that touch blocked terrain are always kept so a
    // one-cell corridor can never lose its entrance.
    public const int HpaEntranceSpacing=4;
    // Below this separation the flat search is cheaper and already exact, so short orders keep exactly
    // the behaviour they had before hierarchical routing existed.
    public const int HpaMinDistance=18;
    // Off by default, and that is a measured decision rather than a shortcut. `--routing-benchmark
    // --routing-units=64` on the ten shipped maps shows the hierarchical search matching the flat one
    // per order (0.25-0.63 ms median) but costing 1.5-3x more per whole-army burst, because these maps
    // are mostly open: nearly every cluster boundary is an entrance, so building and looking up the
    // abstract edges costs more than the expansions it saves. Pass --routing-hierarchical to measure it,
    // and see docs/NEXT_STEP_PLAN.md workstream D for the design that would make it pay (precomputed
    // adjacency arrays rather than dictionary lookups, and burst smoothing, which is the fix the
    // measurements actually point at).
    public static bool HierarchicalPaths=false;

    // One cached abstract edge, or one cached failure to find a local route. The first version kept cost
    // and path in two parallel dictionaries and encoded failure as an empty path, which made "no route"
    // and "the trivial route from a cell to itself" the same value and needed the caller to tell them
    // apart. An explicit flag says which it is.
    private readonly struct HpaEdge
    {
        public readonly float Cost;
        public readonly int[] Path;
        public readonly bool Routable;
        public HpaEdge(float cost,int[] path,bool routable){Cost=cost;Path=path;Routable=routable;}
    }
    // The hierarchical search owns its scratch state. The first version borrowed the flat search's visited
    // stamps, costs, predecessors and blocked-cell stamps, plus its visit counters; that is why the blocker
    // stamp had to be captured into a separate field with a comment warning that a nested flat search could
    // invalidate it mid-query. Owning the arrays removes the hazard rather than documenting it.
    private List<int>[] hpaEntrances=Array.Empty<List<int>>();
    private int hpaClusterColumns,hpaClusterRows,hpaTerrainEpoch=-1;
    private readonly Dictionary<long,HpaEdge> hpaEdges=new();
    private int hpaEdgeBlockerStamp=int.MinValue;
    // Two node sets, not one. The abstract search and the cluster-local breadth-first search run inside
    // the same query, so sharing one visited/cost/predecessor triple would let every local hop erase the
    // abstract search's node state. The first version avoided this by borrowing the flat search's arrays
    // for the local pass; owning both sets is clearer than borrowing and says the same thing.
    private float[] hpaCost=Array.Empty<float>(),hpaLocalCost=Array.Empty<float>();
    private int[] hpaPrevious=Array.Empty<int>(),hpaVisited=Array.Empty<int>();
    private int[] hpaLocalPrevious=Array.Empty<int>(),hpaLocalVisited=Array.Empty<int>();
    private int hpaVisit,hpaLocalVisit;
    private readonly PriorityQueue<int,float> hpaFrontier=new();
    private readonly List<int> hpaHop=new();
    private int[] hpaLocalQueue=Array.Empty<int>();
    private int[] hpaBlocked=Array.Empty<int>();
    private int hpaBlockerStamp,hpaBlockerVisit;
    private long hpaStatsSearches,hpaStatsLocal,hpaStatsAbstract,hpaStatsFallbacks;
    public long HpaSearches=>hpaStatsSearches;
    public long HpaAbstractExpansions=>hpaStatsAbstract;
    public long HpaLocalSearches=>hpaStatsLocal;
    public long HpaFallbacks=>hpaStatsFallbacks;
    // Why the last hierarchical query gave up, for the diagnostics and the checks.
    public string HpaLastFallback="";

    private int HpaCluster(int cellIndex)=>((cellIndex/Width)/HpaClusterSize)*hpaClusterColumns+(cellIndex%Width)/HpaClusterSize;
    private float HpaHeuristic(int index,int goalIndex)
        =>Math.Abs(index%Width-goalIndex%Width)+Math.Abs(index/Width-goalIndex/Width);
    private static long HpaKey(int a,int b)=>((long)a<<32)|(uint)b;

    // Entrances depend on terrain only, so the graph is rebuilt when the rock set changes — which is how
    // the diagnostic fixtures reshape a map — and never while ordinary buildings appear or disappear.
    // Edge costs and routes are cached against a stamp of the current building set instead.
    //
    // A cell on a cluster boundary is kept when it sits on the sampling lattice for the direction it
    // crosses, and any cell that touches blocked terrain is kept regardless: sampling a one-cell corridor
    // out of the graph would disconnect it. A kept cell contributes itself to its own cluster and any kept
    // cross-boundary neighbour to that neighbour's cluster, because a crossing has to be usable from both
    // sides or the abstract graph is not symmetric and a route can end at a boundary it cannot leave.
    private void BuildHierarchicalGraph()
    {
        hpaClusterColumns=(Width+HpaClusterSize-1)/HpaClusterSize;
        hpaClusterRows=(Height+HpaClusterSize-1)/HpaClusterSize;
        int clusters=hpaClusterColumns*hpaClusterRows;
        if(hpaEntrances.Length!=clusters)
        {
            hpaEntrances=new List<int>[clusters];
            for(int i=0;i<clusters;i++)hpaEntrances[i]=new List<int>();
        }
        else foreach(var list in hpaEntrances)list.Clear();
        int cells=Width*Height;
        if(hpaBlocked.Length<cells)hpaBlocked=new int[cells];
        // Seeding every kept cell into its own cluster first, then adding the far side of each crossing,
        // replaces the first version's separate keep-mask pass and second neighbourhood pass over the map.
        for(int y=0;y<Height;y++)
        for(int x=0;x<Width;x++)
        {
            var cell=new Vector2I(x,y);
            if(!Terrain(cell))continue;
            bool touchesBlockedTerrain=false,crossesVertical=false,crossesHorizontal=false;
            foreach(var direction in PathDirections)
            {
                var next=cell+direction;
                if(next.X<0||next.Y<0||next.X>=Width||next.Y>=Height)continue;
                if(!Terrain(next)){touchesBlockedTerrain=true;continue;}
                if(next.X/HpaClusterSize==x/HpaClusterSize&&next.Y/HpaClusterSize==y/HpaClusterSize)continue;
                if(direction.X!=0)crossesVertical=true;else crossesHorizontal=true;
            }
            bool kept=touchesBlockedTerrain
                ||crossesVertical&&y%HpaEntranceSpacing==0
                ||crossesHorizontal&&x%HpaEntranceSpacing==0;
            if(!kept)continue;
            int index=y*Width+x;
            hpaEntrances[y/HpaClusterSize*hpaClusterColumns+x/HpaClusterSize].Add(index);
            // The far side of every crossing, found from this side rather than by a second pass.
            foreach(var direction in PathDirections)
            {
                var next=cell+direction;
                if(next.X<0||next.Y<0||next.X>=Width||next.Y>=Height)continue;
                if(next.X/HpaClusterSize==x/HpaClusterSize&&next.Y/HpaClusterSize==y/HpaClusterSize)continue;
                if(!HpaEntranceCell(next))continue;
                hpaEntrances[next.Y/HpaClusterSize*hpaClusterColumns+next.X/HpaClusterSize].Add(next.Y*Width+next.X);
            }
        }
        if(hpaCost.Length<cells)
        {
            hpaCost=new float[cells];hpaPrevious=new int[cells];hpaVisited=new int[cells];
            hpaLocalCost=new float[cells];hpaLocalPrevious=new int[cells];hpaLocalVisited=new int[cells];
        }
        hpaTerrainEpoch=Rocks.Count^(BridgeEpoch<<20);
        hpaEdgeBlockerStamp=int.MinValue;
        hpaEdges.Clear();
    }
    // The entrance predicate on its own, so the crossing pass above asks the same question the seeding pass
    // did instead of repeating the rule and letting the two drift apart.
    private bool HpaEntranceCell(Vector2I cell)
    {
        if(!Terrain(cell))return false;
        int x=cell.X,y=cell.Y;
        bool crossesVertical=false,crossesHorizontal=false;
        foreach(var direction in PathDirections)
        {
            var next=cell+direction;
            if(next.X<0||next.Y<0||next.X>=Width||next.Y>=Height)continue;
            if(!Terrain(next))return true;
            if(next.X/HpaClusterSize==x/HpaClusterSize&&next.Y/HpaClusterSize==y/HpaClusterSize)continue;
            if(direction.X!=0)crossesVertical=true;else crossesHorizontal=true;
        }
        return crossesVertical&&y%HpaEntranceSpacing==0||crossesHorizontal&&x%HpaEntranceSpacing==0;
    }
    private int BlockerStamp()
    {
        int stamp=17;
        foreach(var unit in Units)if(unit.Alive&&unit.Building)stamp=stamp*31+unit.Id;
        return stamp;
    }
    // Buildings block their own cell exactly as they do for the flat search. Stamping them once per query
    // into this search's own array is what lets HpaBlocked be a cheap integer compare.
    private void StampBlockers()
    {
        hpaBlockerStamp=++hpaBlockerVisit;
        foreach(var unit in Units)if(unit.Alive&&unit.Building)
        {
            var cell=Cell(unit.Position);
            if(cell.X>=0&&cell.Y>=0&&cell.X<Width&&cell.Y<Height)hpaBlocked[cell.Y*Width+cell.X]=hpaBlockerStamp;
        }
    }
    private bool HpaBlocked(int index)=>hpaBlocked[index]==hpaBlockerStamp;
    private bool HpaBlocked(Vector2I cell)
        =>cell.X<0||cell.Y<0||cell.X>=Width||cell.Y>=Height||hpaBlocked[cell.Y*Width+cell.X]==hpaBlockerStamp;
    // Long ground orders take the hierarchical route; sea movement, explicit exclusions and short hops
    // keep using the flat search.
    public List<Vector2> FindPathSmart(Vector2 from,Vector2 to,bool sea=false,Vector2I? excluded=null)
    {
        if(!HierarchicalPaths||sea||excluded!=null)return FindPath(from,to,sea,excluded);
        var start=Cell(from);var end=Cell(to);
        if(Math.Abs(start.X-end.X)+Math.Abs(start.Y-end.Y)<HpaMinDistance)return FindPath(from,to,false,null);
        return FindPathHierarchical(from,to,out _);
    }
    public List<Vector2> FindPathHierarchical(Vector2 from,Vector2 to,out bool hierarchical)
    {
        hierarchical=false;
        var start=Cell(from);var end=Cell(to);
        if(start.X<0||start.Y<0||start.X>=Width||start.Y>=Height)return new List<Vector2>();
        if(end.X<0||end.Y<0||end.X>=Width||end.Y>=Height)return new List<Vector2>();
        if((Rocks.Count^(BridgeEpoch<<20))!=hpaTerrainEpoch)BuildHierarchicalGraph();
        StampBlockers();
        if(!HpaEnterable(end)||!HpaEnterable(start)){HpaLastFallback="endpoint-blocked";return FindPath(from,to,false,null);}
        int startIndex=start.Y*Width+start.X,endIndex=end.Y*Width+end.X;
        int startCluster=HpaCluster(startIndex),endCluster=HpaCluster(endIndex);
        if(startCluster==endCluster){HpaLastFallback="same-cluster";return FindPath(from,to,false,null);}
        if(hpaEntrances[startCluster].Count==0||hpaEntrances[endCluster].Count==0){HpaLastFallback="no-entrances";return FindPath(from,to,false,null);}
        int stamp=BlockerStamp();
        if(stamp!=hpaEdgeBlockerStamp){hpaEdges.Clear();hpaEdgeBlockerStamp=stamp;}
        hpaStatsSearches++;
        if(!HpaAbstractSearch(startIndex,endIndex,startCluster,endCluster,out List<int>? chain))
        {
            hpaStatsFallbacks++;HpaLastFallback="abstract-search-failed";
            return FindPath(from,to,false,null);
        }
        var result=HpaStitch(chain!);
        if(result==null)
        {
            hpaStatsFallbacks++;
            if(HpaLastFallback.Length==0)HpaLastFallback="stitch-failed";
            return FindPath(from,to,false,null);
        }
        // Validation runs on the stitched chain of single-tile hops, which is what it checks; straightening
        // happens afterwards, and re-checks its own line of sight with the same corner rule.
        hierarchical=HpaValidate(result,start,end);
        if(!hierarchical)
        {
            hpaStatsFallbacks++;
            if(HpaLastFallback.Length==0)HpaLastFallback="validation-failed";
            return FindPath(from,to,false,null);
        }
        if(EightWayRoutes)SmoothPath(result,false);
        return result;
    }
    // A* over the entrance graph. The start cell is a real node so the backward walk from the goal ends on
    // it: without this the chain began at the first entrance and the start-to-entrance segment was never
    // stitched, which the route validation caught as a jump.
    private bool HpaAbstractSearch(int startIndex,int endIndex,int startCluster,int endCluster,out List<int>? chain)
    {
        chain=null;
        int visit=++hpaVisit;
        hpaFrontier.Clear();
        hpaVisited[startIndex]=visit;hpaCost[startIndex]=0;hpaPrevious[startIndex]=-1;
        // Seeds first, in list order, so a repeated query relaxes in the same order and returns the same
        // route: the frontier is not a stable queue, and determinism here is a tested property.
        foreach(int entrance in hpaEntrances[startCluster])
        {
            if(!HpaEnterable(entrance))continue;
            if(!LocalRoute(startIndex,entrance,out float cost))continue;
            HpaRelax(entrance,cost,startIndex,visit,endIndex);
        }
        bool reached=false;
        while(hpaFrontier.TryDequeue(out var index,out _))
        {
            if(index==endIndex){reached=true;break;}
            hpaStatsAbstract++;
            float baseCost=hpaCost[index];
            int indexCluster=HpaCluster(index);
            var cell=new Vector2I(index%Width,index/Width);
            if(indexCluster==endCluster&&LocalRoute(index,endIndex,out float goalCost))
                HpaRelax(endIndex,baseCost+goalCost,index,visit,endIndex);
            // Crossing into a neighbouring cluster costs one step and lands on that cluster's entrance,
            // because a cell is an entrance exactly when it touches another cluster.
            foreach(var direction in PathDirections)
            {
                var next=cell+direction;
                if(next.X<0||next.Y<0||next.X>=Width||next.Y>=Height)continue;
                int nextIndex=next.Y*Width+next.X;
                if(HpaCluster(nextIndex)==indexCluster||!HpaEnterable(next))continue;
                HpaRelax(nextIndex,baseCost+1,index,visit,endIndex);
            }
            // Inside the cluster, entrances are joined by their true local route.
            foreach(int entrance in hpaEntrances[indexCluster])
            {
                if(entrance==index)continue;
                if(!HpaEnterable(entrance))continue;
                if(!LocalRoute(index,entrance,out float cost))continue;
                HpaRelax(entrance,baseCost+cost,index,visit,endIndex);
            }
        }
        if(!reached&&hpaVisited[endIndex]!=visit)return false;
        chain=new List<int>();
        for(int cursor=endIndex;cursor!=-1;cursor=hpaPrevious[cursor])chain.Add(cursor);
        chain.Reverse();
        return true;
    }
    // Turns the abstract chain into a waypoint list, filling each non-adjacent hop with its local route.
    private List<Vector2>? HpaStitch(List<int> chain)
    {
        var result=new List<Vector2>();
        for(int i=0;i<chain.Count-1;i++)
        {
            int a=chain[i],b=chain[i+1];
            if(HpaAdjacent(a,b))
            {
                result.Add(new Vector2(b%Width,b/Width));
                continue;
            }
            if(!LocalRoute(a,b,out _))
            {
                HpaLastFallback=$"stitch-failed {a}->{b}";
                return null;
            }
            foreach(int index in hpaHop)result.Add(new Vector2(index%Width,index/Width));
        }
        return result;
    }
    private void HpaRelax(int node,float cost,int previous,int activeVisit,int goalIndex)
    {
        if(hpaVisited[node]!=activeVisit)
        {
            hpaVisited[node]=activeVisit;hpaCost[node]=cost;hpaPrevious[node]=previous;
            hpaFrontier.Enqueue(node,cost+HpaHeuristic(node,goalIndex));
            return;
        }
        if(cost>=hpaCost[node])return;
        hpaCost[node]=cost;hpaPrevious[node]=previous;
        hpaFrontier.Enqueue(node,cost+HpaHeuristic(node,goalIndex));
    }
    private bool HpaEnterable(Vector2I cell)=>Terrain(cell)&&!HpaBlocked(cell);
    private bool HpaEnterable(int index)=>!HpaBlocked(index)&&Terrain(new Vector2I(index%Width,index/Width));
    private bool HpaAdjacent(int a,int b)
        =>Math.Abs(a%Width-b%Width)+Math.Abs(a/Width-b/Width)==1;
    private bool HpaValidate(List<Vector2> path,Vector2I start,Vector2I end)
    {
        var previous=start;
        foreach(var waypoint in path)
        {
            var cell=Cell(waypoint);
            if(!Terrain(cell)){HpaLastFallback=$"route leaves terrain at {cell}";return false;}
            // A step is one tile in any of the eight directions now that units roll diagonally; a diagonal
            // still has to obey the corner rule, so validation keeps rejecting genuine jumps and corner cuts.
            int stepX=Math.Abs(cell.X-previous.X),stepY=Math.Abs(cell.Y-previous.Y);
            if(Math.Max(stepX,stepY)!=1){HpaLastFallback=$"route jumps {previous}->{cell}";return false;}
            if(stepX==1&&stepY==1)
            {
                var sideA=new Vector2I(cell.X,previous.Y);var sideB=new Vector2I(previous.X,cell.Y);
                if(!HpaEnterable(sideA)||!HpaEnterable(sideB)){HpaLastFallback=$"route cuts a corner at {previous}->{cell}";return false;}
            }
            previous=cell;
        }
        if(previous!=end)HpaLastFallback=$"route ends at {previous} instead of {end}";
        return previous==end;
    }
    // Cached local route between two cells of the same cluster. A pair that has no route inside its own
    // cluster is cached as a failure rather than recomputed: without that an abstract search retries the
    // same impossible local hop on every expansion, which costs far more than the flat search it fell back
    // to. The path is written into hpaHop either way, so the caller never allocates.
    private bool LocalRoute(int fromIndex,int toIndex,out float cost)
    {
        hpaHop.Clear();
        long key=HpaKey(fromIndex,toIndex);
        if(hpaEdges.TryGetValue(key,out var cached))
        {
            cost=cached.Cost;
            if(!cached.Routable)return false;
            hpaHop.AddRange(cached.Path);
            return true;
        }
        hpaStatsLocal++;
        bool routable=LocalSearch(fromIndex,toIndex,out cost);
        hpaEdges[key]=new HpaEdge(routable?cost:float.PositiveInfinity,routable?hpaHop.ToArray():Array.Empty<int>(),routable);
        return routable;
    }
    // Local route inside one cluster. This used to be a breadth-first search, which is optimal only while every
    // step costs the same; diagonal steps cost sqrt(2), so it is a Dijkstra now. The frontier is one cluster's
    // worth of cells (144 at the current cluster size), so a linear minimum scan beats a heap and still allocates
    // nothing beyond the buffers. Settled cells are swapped to the front, which needs no extra stamp.
    private bool LocalSearch(int fromIndex,int toIndex,out float cost)
    {
        cost=0;
        if(fromIndex==toIndex)return true;
        int cluster=HpaCluster(fromIndex);
        int cells=hpaClusterColumns*hpaClusterRows*HpaClusterSize*HpaClusterSize;
        if(hpaLocalQueue.Length<cells)hpaLocalQueue=new int[cells];
        int visit=++hpaLocalVisit;
        if(!EightWayRoutes)
        {
            // The breadth-first search this has always used: with unit step costs it is optimal, and it is kept
            // verbatim so the default route is the one the shipped balance was measured against.
            int head=0,tail=0;
            hpaLocalQueue[tail++]=fromIndex;
            hpaLocalVisited[fromIndex]=visit;hpaLocalPrevious[fromIndex]=-1;hpaLocalCost[fromIndex]=0;
            while(head<tail)
            {
                int index=hpaLocalQueue[head++];
                if(index==toIndex)
                {
                    cost=hpaLocalCost[index];
                    for(int cursor=index;cursor!=fromIndex;cursor=hpaLocalPrevious[cursor])hpaHop.Add(cursor);
                    hpaHop.Reverse();
                    return true;
                }
                var p=new Vector2I(index%Width,index/Width);
                float next=hpaLocalCost[index]+1;
                foreach(var direction in PathDirections)
                {
                    var n=p+direction;
                    if(n.X<0||n.Y<0||n.X>=Width||n.Y>=Height)continue;
                    if(HpaCluster(n.Y*Width+n.X)!=cluster)continue;
                    if(!HeightStep(p,n))continue;
                    int nIndex=n.Y*Width+n.X;
                    if(hpaLocalVisited[nIndex]==visit)continue;
                    if(!HpaEnterable(n))continue;
                    hpaLocalVisited[nIndex]=visit;hpaLocalCost[nIndex]=next;hpaLocalPrevious[nIndex]=index;
                    hpaLocalQueue[tail++]=nIndex;
                }
            }
            return false;
        }
        int count=0;
        hpaLocalQueue[count++]=fromIndex;
        hpaLocalVisited[fromIndex]=visit;hpaLocalPrevious[fromIndex]=-1;hpaLocalCost[fromIndex]=0;
        for(int settled=0;settled<count;settled++)
        {
            int best=settled;
            for(int i=settled+1;i<count;i++)if(hpaLocalCost[hpaLocalQueue[i]]<hpaLocalCost[hpaLocalQueue[best]])best=i;
            (hpaLocalQueue[settled],hpaLocalQueue[best])=(hpaLocalQueue[best],hpaLocalQueue[settled]);
            int index=hpaLocalQueue[settled];
            if(index==toIndex)
            {
                cost=hpaLocalCost[index];
                for(int cursor=index;cursor!=fromIndex;cursor=hpaLocalPrevious[cursor])hpaHop.Add(cursor);
                hpaHop.Reverse();
                return true;
            }
            var p=new Vector2I(index%Width,index/Width);
            foreach(var step in PathSteps)
            {
                var direction=step.Delta;var n=p+direction;
                if(n.X<0||n.Y<0||n.X>=Width||n.Y>=Height)continue;
                if(HpaCluster(n.Y*Width+n.X)!=cluster)continue;
                if(direction.X!=0&&direction.Y!=0)
                {
                    // The same corner rule the flat search uses: no slipping between two blocked tiles.
                    var sideA=new Vector2I(n.X,p.Y);var sideB=new Vector2I(p.X,n.Y);
                    if(!HpaEnterable(sideA)||!HpaEnterable(sideB))continue;
                    if(!HeightStep(p,sideA)||!HeightStep(sideA,n)||!HeightStep(p,sideB)||!HeightStep(sideB,n))continue;
                }
                if(!HeightStep(p,n))continue;
                int nIndex=n.Y*Width+n.X;
                float candidate=hpaLocalCost[index]+step.Cost;
                if(hpaLocalVisited[nIndex]!=visit)
                {
                    if(!HpaEnterable(n))continue;
                    hpaLocalVisited[nIndex]=visit;hpaLocalCost[nIndex]=candidate;hpaLocalPrevious[nIndex]=index;
                    hpaLocalQueue[count++]=nIndex;
                }
                else if(candidate<hpaLocalCost[nIndex])
                {
                    hpaLocalCost[nIndex]=candidate;hpaLocalPrevious[nIndex]=index;
                }
            }
        }
        return false;
    }
    // The whole-army order path: Destination() uses this so a single long order takes one hierarchical
    // route per unit instead of one wide flat search.
    private List<Vector2> PlanPath(Vector2 from,Vector2 goal)
        =>HierarchicalPaths?FindPathSmart(from,goal):FindPath(from,goal);
}
