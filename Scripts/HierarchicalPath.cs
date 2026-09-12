// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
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
// This is an independent implementation of that design, not a port. Entrances come from the terrain
// layer alone, every edge weight is computed live against the current building blockers and cached per
// building set, and the stitched route is validated cell by cell before it is returned: anything
// inconsistent falls back to the flat search, so a hierarchical bug can cost time but cannot produce an
// illegal path.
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

    private List<int>[] hpaEntrances=Array.Empty<List<int>>();
    private int hpaClusterColumns,hpaClusterRows,hpaTerrainEpoch=-1;
    private readonly Dictionary<long,float> hpaEdgeCosts=new();
    private readonly Dictionary<long,List<int>> hpaEdgePaths=new();
    private int hpaEdgeStamp=int.MinValue,hpaBlockerStamp;
    private float[] hpaCost=Array.Empty<float>();
    private int[] hpaPrevious=Array.Empty<int>(),hpaStamp=Array.Empty<int>();
    private int hpaVisit;
    private readonly PriorityQueue<int,float> hpaQueue=new();
    private readonly List<int> hpaSegment=new();
    private int[] hpaBfsQueue=Array.Empty<int>();
    private bool[] hpaKeep=Array.Empty<bool>();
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
        if(hpaKeep.Length<cells)hpaKeep=new bool[cells];
        System.Array.Clear(hpaKeep);
        // A boundary crossing must be an entrance for both clusters, so entrance cells are decided first
        // and each kept cell then contributes itself and its cross-boundary neighbours. Sampling only one
        // side leaves the abstract graph disconnected, which the hierarchical checks caught.
        for(int y=0;y<Height;y++)
        for(int x=0;x<Width;x++)
        {
            var cell=new Vector2I(x,y);
            if(!Terrain(cell))continue;
            bool post=false,vertical=false,horizontal=false;
            foreach(var direction in PathDirections)
            {
                var next=cell+direction;
                if(next.X<0||next.Y<0||next.X>=Width||next.Y>=Height)continue;
                if(!Terrain(next)){post=true;continue;}
                if(next.X/HpaClusterSize==x/HpaClusterSize&&next.Y/HpaClusterSize==y/HpaClusterSize)continue;
                if(direction.X!=0)vertical=true;else horizontal=true;
            }
            if(!post&&!(vertical&&y%HpaEntranceSpacing==0)&&!(horizontal&&x%HpaEntranceSpacing==0))continue;
            hpaKeep[y*Width+x]=true;
        }
        for(int y=0;y<Height;y++)
        for(int x=0;x<Width;x++)
        {
            if(!hpaKeep[y*Width+x])continue;
            var cell=new Vector2I(x,y);
            hpaEntrances[y/HpaClusterSize*hpaClusterColumns+x/HpaClusterSize].Add(y*Width+x);
            foreach(var direction in PathDirections)
            {
                var next=cell+direction;
                if(next.X<0||next.Y<0||next.X>=Width||next.Y>=Height)continue;
                if(!hpaKeep[next.Y*Width+next.X])continue;
                if(next.X/HpaClusterSize==x/HpaClusterSize&&next.Y/HpaClusterSize==y/HpaClusterSize)continue;
                hpaEntrances[next.Y/HpaClusterSize*hpaClusterColumns+next.X/HpaClusterSize].Add(next.Y*Width+next.X);
            }
        }
        if(hpaCost.Length<cells){hpaCost=new float[cells];hpaPrevious=new int[cells];hpaStamp=new int[cells];}
        hpaTerrainEpoch=Rocks.Count;
        hpaEdgeStamp=int.MinValue;
        hpaEdgeCosts.Clear();hpaEdgePaths.Clear();
    }
    private int BlockerStamp()
    {
        int stamp=17;
        foreach(var unit in Units)if(unit.Alive&&unit.Building)stamp=stamp*31+unit.Id;
        return stamp;
    }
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
        if(Rocks.Count!=hpaTerrainEpoch)BuildHierarchicalGraph();
        // Buildings block their own cell exactly as they do for the flat search. The stamp is captured so
        // a nested flat search cannot invalidate it mid-query.
        hpaBlockerStamp=++pathBlockedVisit;
        foreach(var unit in Units)if(unit.Alive&&unit.Building)
        {
            var cell=Cell(unit.Position);
            if(cell.X>=0&&cell.Y>=0&&cell.X<Width&&cell.Y<Height)pathBlockedStamp[cell.Y*Width+cell.X]=hpaBlockerStamp;
        }
        if(!HpaEnterable(end)||!HpaEnterable(start)){HpaLastFallback="endpoint-blocked";return FindPath(from,to,false,null);}
        int startIndex=start.Y*Width+start.X,endIndex=end.Y*Width+end.X;
        int startCluster=HpaCluster(startIndex),endCluster=HpaCluster(endIndex);
        int stamp=BlockerStamp();
        if(stamp!=hpaEdgeStamp){hpaEdgeCosts.Clear();hpaEdgePaths.Clear();hpaEdgeStamp=stamp;}
        if(startCluster==endCluster){HpaLastFallback="same-cluster";return FindPath(from,to,false,null);}
        if(hpaEntrances[startCluster].Count==0||hpaEntrances[endCluster].Count==0){HpaLastFallback="no-entrances";return FindPath(from,to,false,null);}
        hpaStatsSearches++;
        int visit=++hpaVisit;
        hpaQueue.Clear();
        // The start cell is a real node of the abstract search so the backward walk from the goal ends on
        // it: without this the chain began at the first entrance and the start-to-entrance segment was
        // never stitched, which the route validation caught as a jump.
        hpaStamp[startIndex]=visit;hpaCost[startIndex]=0;hpaPrevious[startIndex]=-1;
        foreach(int entrance in hpaEntrances[startCluster])
        {
            if(!HpaEnterable(new Vector2I(entrance%Width,entrance/Width)))continue;
            if(!LocalRoute(startIndex,entrance,out float cost,hpaSegment))continue;
            HpaRelax(entrance,cost,startIndex,visit,endIndex);
        }
        bool found=false;
        while(hpaQueue.TryDequeue(out var index,out _))
        {
            if(index==endIndex){found=true;break;}
            hpaStatsAbstract++;
            float baseCost=hpaCost[index];
            int indexCluster=HpaCluster(index);
            var cell=new Vector2I(index%Width,index/Width);
            if(indexCluster==endCluster&&LocalRoute(index,endIndex,out float goalCost,hpaSegment))
                HpaRelax(endIndex,baseCost+goalCost,index,visit,endIndex);
            // Crossing into a neighbouring cluster costs one step and lands on that cluster's
            // entrance, because a cell is an entrance exactly when it touches another cluster.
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
                if(!HpaEnterable(new Vector2I(entrance%Width,entrance/Width)))continue;
                if(!LocalRoute(index,entrance,out float cost,hpaSegment))continue;
                HpaRelax(entrance,baseCost+cost,index,visit,endIndex);
            }
        }
        if(!found||hpaStamp[endIndex]!=visit)
        {
            hpaStatsFallbacks++;HpaLastFallback="abstract-search-failed";
            return FindPath(from,to,false,null);
        }
        var chain=new List<int>();
        for(int cursor=endIndex;cursor!=-1;cursor=hpaPrevious[cursor])chain.Add(cursor);
        chain.Reverse();
        var result=new List<Vector2>();
        for(int i=0;i<chain.Count-1;i++)
        {
            int a=chain[i],b=chain[i+1];
            if(HpaAdjacent(a,b))
            {
                result.Add(new Vector2(b%Width,b/Width));
                continue;
            }
            if(!LocalRoute(a,b,out _,hpaSegment))
            {
                hpaStatsFallbacks++;HpaLastFallback=$"stitch-failed {a}->{b}";
                return FindPath(from,to,false,null);
            }
            foreach(int index in hpaSegment)result.Add(new Vector2(index%Width,index/Width));
        }
        hierarchical=HpaValidate(result,start,end);
        if(!hierarchical)
        {
            hpaStatsFallbacks++;
            if(HpaLastFallback.Length==0)HpaLastFallback="validation-failed";
            return FindPath(from,to,false,null);
        }
        return result;
    }
    private void HpaRelax(int node,float cost,int previous,int activeVisit,int goalIndex)
    {
        if(hpaStamp[node]!=activeVisit)
        {
            hpaStamp[node]=activeVisit;hpaCost[node]=cost;hpaPrevious[node]=previous;
            hpaQueue.Enqueue(node,cost+HpaHeuristic(node,goalIndex));
            return;
        }
        if(cost>=hpaCost[node])return;
        hpaCost[node]=cost;hpaPrevious[node]=previous;
        hpaQueue.Enqueue(node,cost+HpaHeuristic(node,goalIndex));
    }
    private bool HpaEnterable(Vector2I cell)
        =>cell.X>=0&&cell.Y>=0&&cell.X<Width&&cell.Y<Height&&Terrain(cell)&&pathBlockedStamp[cell.Y*Width+cell.X]!=hpaBlockerStamp;
    private bool HpaAdjacent(int a,int b)
        =>Math.Abs(a%Width-b%Width)+Math.Abs(a/Width-b/Width)==1;
    private bool HpaValidate(List<Vector2> path,Vector2I start,Vector2I end)
    {
        var previous=start;
        foreach(var waypoint in path)
        {
            var cell=Cell(waypoint);
            if(!Terrain(cell)){HpaLastFallback=$"route leaves terrain at {cell}";return false;}
            if(Math.Abs(cell.X-previous.X)+Math.Abs(cell.Y-previous.Y)!=1){HpaLastFallback=$"route jumps {previous}->{cell}";return false;}
            previous=cell;
        }
        if(previous!=end)HpaLastFallback=$"route ends at {previous} instead of {end}";
        return previous==end;
    }
    // Cached local route between two cells of the same cluster. A pair that has no route inside its own
    // cluster is not cached: it can only be answered by routing through other clusters.
    private bool LocalRoute(int fromIndex,int toIndex,out float cost,List<int> into)
    {
        long key=HpaKey(fromIndex,toIndex);
        if(hpaEdgePaths.TryGetValue(key,out var cached))
        {
            cost=hpaEdgeCosts[key];into.Clear();into.AddRange(cached);
            return cached.Count>0||fromIndex==toIndex;
        }
        hpaStatsLocal++;
        bool ok=LocalSearch(fromIndex,toIndex,out cost,into);
        if(!ok)
        {
            // Remember the failure too: without this an abstract search retries the same impossible
            // local hop on every expansion, which is far more expensive than the flat search it fell
            // back to.
            cost=float.PositiveInfinity;
            hpaEdgeCosts[key]=cost;hpaEdgePaths[key]=new List<int>();
            return false;
        }
        hpaEdgeCosts[key]=cost;hpaEdgePaths[key]=new List<int>(into);
        return true;
    }
    // Breadth-first search inside one cluster. Unit step costs make breadth-first optimal, and the
    // frontier is a plain ring buffer over the cluster's cells, so a local route costs microseconds and
    // allocates nothing.
    private bool LocalSearch(int fromIndex,int toIndex,out float cost,List<int> into)
    {
        into.Clear();cost=0;
        if(fromIndex==toIndex)return true;
        int cluster=HpaCluster(fromIndex);
        int cells=hpaClusterColumns*hpaClusterRows*HpaClusterSize*HpaClusterSize;
        if(hpaBfsQueue.Length<cells)hpaBfsQueue=new int[cells];
        int visit=++pathVisit;
        int head=0,tail=0;
        hpaBfsQueue[tail++]=fromIndex;
        pathVisitedStamp[fromIndex]=visit;pathPrevious[fromIndex]=-1;pathCost[fromIndex]=0;
        while(head<tail)
        {
            int index=hpaBfsQueue[head++];
            if(index==toIndex)
            {
                cost=pathCost[index];
                for(int cursor=index;cursor!=fromIndex;cursor=pathPrevious[cursor])into.Add(cursor);
                into.Reverse();
                return true;
            }
            var p=new Vector2I(index%Width,index/Width);
            float next=pathCost[index]+1;
            foreach(var direction in PathDirections)
            {
                var n=p+direction;
                if(n.X<0||n.Y<0||n.X>=Width||n.Y>=Height)continue;
                if(HpaCluster(n.Y*Width+n.X)!=cluster)continue;
                if(!HeightStep(p,n))continue;
                int nIndex=n.Y*Width+n.X;
                if(pathVisitedStamp[nIndex]==visit)continue;
                if(!HpaEnterable(n))continue;
                pathVisitedStamp[nIndex]=visit;pathCost[nIndex]=next;pathPrevious[nIndex]=index;
                hpaBfsQueue[tail++]=nIndex;
            }
        }
        return false;
    }
    // The whole-army order path: Destination() uses this so a single long order takes one hierarchical
    // route per unit instead of one wide flat search.
    private List<Vector2> PlanPath(Vector2 from,Vector2 goal)
        =>HierarchicalPaths?FindPathSmart(from,goal):FindPath(from,goal);
}
