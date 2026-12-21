#nullable enable
using System;
using System.Collections.Generic;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// A short path for a single pointer order. The client only emits directions.
// Walking, crowd separation, root and temporary cover stay server-authoritative.
public sealed class ClickRoute
{
    const int Radius=72, Width=Radius*2+1, Center=Radius*Width+Radius;
    const float Cell=.625f;
    static readonly (int X,int Y)[] directions=[(1,0),(0,1),(-1,0),(0,-1),(1,1),(-1,1),(-1,-1),(1,-1)];
    struct Node { public int Stamp,Parent; public float Cost; public bool Closed,Pass; }
    readonly Node[] grid=new Node[Width*Width];
    readonly PriorityQueue<int,float> queue=new();
    readonly List<V> line=[],corners=[];
    int generation,index;
    public int Expanded {get;private set;}
    public V Requested {get;private set;}
    public V End=>line.Count>0?line[^1]:Requested;
    public bool Adjusted=>V.DistanceSquared(End,Requested)>.01f;
    public IReadOnlyList<V> Steps=>line;
    public int Index=>index;
    public void Clear(){line.Clear();index=0;}
    // Keep an extra fraction of one step on bends. A click itself can
    // still land anywhere legal, including right beside a wall or rail.
    static bool Tight(Province map,V p,float pad)
    {
        if(Lake.Below(p))return Lake.Clearance(p,map.LakePaths)<pad;
        if(Bellhouse.Obstructed(p,pad))return true;
        if(p is {X:> -34 and <33,Y:> -31 and <30} && Abs(Bellvale.WallDistance(p))<1.78f)
        {
            foreach(var tower in Bellvale.Towers)
                if(V.DistanceSquared(tower.Center,p)<(tower.Radius+pad)*(tower.Radius+pad))return true;
        }
        if(p.X is < -4 and > -11 or >33 and <39 && Abs(p.Y)<28)
        {
            if(Bellvale.StreamEdge(p)>pad+.015f)return false;
            return !Bellvale.OnBridge(new(p.X,p.Y-pad)) || !Bellvale.OnBridge(new(p.X,p.Y+pad));
        }
        return false;
    }
    static bool Straight(Province map,Unit u,V start,V end)
    {
        bool near=Lake.Below(start) || Min(start.X,end.X)<85 && Max(start.X,end.X)>-34 && Min(start.Y,end.Y)<31 && Max(start.Y,end.Y)>-31;
        int count=Math.Max(1,(int)Ceiling(V.Distance(start,end)*9));
        for(int i=1;i<=count;i++)
        {
            var point=V.Lerp(start,end,i/(float)count);
            if(!map.CanLand(u,point) || near && i<count && Tight(map,point,Min(.065f,Min(i,count-i)*.032f)))return false;
        }
        return true;
    }

    // Ease clicks on the eaves, riverbank or edge of the arena onto a
    // walkable point. Equal distances favour the player's side.
    static V Nearest(Province map,Unit u,V from,V want)
    {
        if(map.CanLand(u,want))return want;
        var axis=Battle.Normal(from-want,V.UnitX);
        for(int n=1;n<=24;n++)
        {
            for(int j=0;j<20;j++)
            {
                float angle=(j%2==0?1:-1)*((j+1)/2)*(Tau/20);
                var p=want+Battle.Rotate(axis,angle)*(n*.25f);
                if(map.CanLand(u,p))return p;
            }
        }
        // An order far outside the viewport's playable area ends at the edge.
        for(int i=1;i<=160;i++)
        {
            var p=V.Lerp(want,from,i/160f);
            if(map.CanLand(u,p))return p;
        }
        return from;
    }
    public bool Plan(IGround ground,Unit u,V want)
    {
        Clear();Expanded=0;Requested=want;
        var start=u.At;
        if(!float.IsFinite(want.X) || !float.IsFinite(want.Y) || V.DistanceSquared(start,want)>43*43)return false;
        if(ground is not Province map)
        {
            line.Add(ground.Path(u,start,want));return true;
        }
        var goal=Nearest(map,u,start,want);
        if(Straight(map,u,start,goal)){line.Add(goal);return true;}
        queue.Clear();generation++;
        V At(int i)=>start+new V(i%Width-Radius,i/Width-Radius)*Cell;
        bool Open(int id)
        {
            ref var n=ref grid[id];
            if(n.Stamp!=generation)
            {
                var point=At(id);
                n=new(){Stamp=generation,Pass=map.CanLand(u,point) && !Tight(map,point,.103f),Cost=float.PositiveInfinity};
            }
            return n.Pass;
        }
        int nearest=Center;
        float best=V.Distance(start,goal);
        grid[Center]=new(){Stamp=generation,Parent=-1,Pass=true};
        queue.Enqueue(Center,best);
        // Keep the search local even at a closed gate. Use the same physical
        // map as walking; line of sight alone would route through the water.
        bool closed=map.Arena==WarMode.Siege && map.Doors==Access.None && start.Y is >300 and <462 &&
            (start.X<Citadel.Gate)!=(goal.X<Citadel.Gate);
        int limit=closed?500:Lake.Below(start)?7900:start.Y<120 && Min(start.X,goal.X)<36 &&
            (Bellvale.WallDistance(start)<0)!=(Bellvale.WallDistance(goal)<0)?9800:3700;
        bool reached=false;
        while(Expanded<limit && queue.TryDequeue(out var id,out _))
        {
            ref var node=ref grid[id];
            if(node.Closed)continue;
            node.Closed=true;Expanded++;
            var p=At(id);
            float left=V.Distance(p,goal);
            if(left<best){nearest=id;best=left;}
            if(left<Cell*1.52f && Straight(map,u,p,goal)){nearest=id;reached=true;break;}
            if(id%Width is 0 or Width-1 || id/Width is 0 or Width-1)continue;
            foreach(var (x,y) in directions)
            {
                int next=id+x+y*Width;
                bool diagonal=x*y!=0;
                if(!Open(next) || diagonal && (!Open(id+x) || !Open(id+y*Width)))continue;
                ref var child=ref grid[next];
                float cost=node.Cost+(diagonal?1.414214f:1)*Cell;
                if(child.Closed || child.Cost<=cost)continue;
                var mid=(p+At(next))*.5f;
                if(!map.CanLand(u,mid))continue;
                if((Lake.Below(p) || p is {X:>-34 and <85,Y:>-31 and <31}) &&
                   (Tight(map,mid,.103f) || Tight(map,(p+mid)*.5f,.087f) || Tight(map,(At(next)+mid)*.5f,.087f)))continue;
                child.Cost=cost;child.Parent=id;
                queue.Enqueue(next,cost+1.05f*V.Distance(At(next),goal));
            }
        }
        if(nearest==Center && !reached)return false;
        corners.Clear();
        if(reached)corners.Add(goal);
        for(int i=nearest;i!=Center;i=grid[i].Parent)corners.Add(At(i));
        // Pull the line taut. The final .625 m grid is only a search aid.
        V cursor=start;
        for(int i=corners.Count-1;i>=0;)
        {
            int pick=i;
            while(pick>0 && Straight(map,u,cursor,corners[pick-1]))pick--;
            if(!Straight(map,u,cursor,corners[pick])){Clear();return false;}
            cursor=corners[pick];line.Add(cursor);i=pick-1;
        }
        return line.Count>0;
    }
    public V Turn(IGround ground,Unit u)
    {
        if(index>=line.Count)return u.At;
        if(index+1<line.Count && ground is Province map &&
            V.DistanceSquared(u.At,line[index])<2.25f && Straight(map,u,u.At,line[index+1]))index++;
        if(V.DistanceSquared(u.At,line[index])<.011f && index+1<line.Count)index++;
        return line[index];
    }
}
