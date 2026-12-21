#nullable enable
using System;
using System.Collections.Generic;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Client-side directions for the open province. A line of sight can cross
// water, but a walking instruction must fit through an actual crossing.
public sealed class Footpath
{
    const int Row=128,Size=(1180+28)*Row;
    static int Index(int x,int y)=>(x+28)*Row+y+48;
    static V Point(int i)=>new(i/Row-28,i%Row-48);
    static class Lattice
    {
        public static readonly byte[] Edges=Build();
        static byte[] Build()
        {
            var floor=new bool[Size];
            var edges=new byte[Size];
            for(int x=-27;x<=Province.End;x++)
            for(int y=-32;y<=66;y++)floor[Index(x,y)]=Province.Open(new(x,y));
            for(int id=Row+1;id<Size-Row-1;id++)
            {
                if(!floor[id])continue;
                int bits=0;
                for(int n=0;n<8;n++)
                {
                    int dx=Offsets[n].X*Row,dy=Offsets[n].Y;
                    if(!floor[id+dx+dy] || !floor[id+dx] || !floor[id+dy])continue;
                    if(!Province.Open((Point(id)+Point(id+dx+dy))*.5f))continue;
                    bits|=1<<n;
                }
                edges[id]=(byte)bits;
            }
            return edges;
        }
    }
    static readonly (int X,int Y)[] Offsets=[(1,0),(0,1),(-1,0),(0,-1),(1,1),(-1,1),(-1,-1),(1,-1)];
    public static void WarmUp()=>_ = Lattice.Edges;
    public static bool Clear(V start,V end)
    {
        if(start.Y>120 || end.Y>120 || !Province.Open(start) || !Province.Open(end))return false;
        int n=(int)Ceiling(V.Distance(start,end)*12);
        for(int i=1;i<n;i++)if(!Province.Open(V.Lerp(start,end,i/(float)n)))return false;
        return true;
    }
    static int Snap(V p)
    {
        int x=(int)Round(p.X),y=(int)Round(p.Y);
        int nearest=-1;float best=100;
        for(int i=x-2;i<=x+2;i++)
        for(int j=y-2;j<=y+2;j++)
        {
            int id=Index(i,j);
            if(id<0 || id>=Size || Lattice.Edges[id]==0)continue;
            var at=Point(id);float cost=V.DistanceSquared(at,p);
            if(cost<best && Clear(p,at)){best=cost;nearest=id;}
        }
        return nearest;
    }
    static float Estimate(int a,int b)
    {
        var d=Point(a)-Point(b);
        return Max(Abs(d.X),Abs(d.Y))+.41421356f*Min(Abs(d.X),Abs(d.Y));
    }
    // A* minimises walking distance on the metre lattice. Shortcuts are
    // validated on the continuous collision map. Slopes never imply teleport.
    readonly PriorityQueue<int,float> queue=new();
    int[] seen=[],parent=[];
    float[] cost=[];
    int generation;
    List<V> line=[];
    int next;
    public IReadOnlyList<V> Steps=>line;
    public bool Plan(V from,V end)
    {
        line.Clear();next=0;
        if(!Province.Open(from) || !Province.Open(end) || from.Y>120 || end.Y>120)return false;
        if(Clear(from,end)){line.Add(end);return true;}
        int first=Snap(from),finish=Snap(end);
        if(first<0 || finish<0)return false;
        if(seen.Length==0){seen=new int[Size];parent=new int[Size];cost=new float[Size];}
        generation++;queue.Clear();
        seen[first]=generation;cost[first]=0;queue.Enqueue(first,0);
        while(queue.TryDequeue(out int id,out _))
        {
            if(seen[id]==-generation)continue;
            seen[id]=-generation;
            if(id==finish)break;
            int bits=Lattice.Edges[id];
            for(int n=0;n<8;n++)
            {
                if((bits&(1<<n))==0)continue;
                int to=id+Offsets[n].X*Row+Offsets[n].Y;
                float length=cost[id]+(n<4?1:1.41421356f);
                if(seen[to]==-generation || seen[to]==generation && cost[to]<=length)continue;
                seen[to]=generation;cost[to]=length;parent[to]=id;
                queue.Enqueue(to,length+Estimate(to,finish));
            }
        }
        if(seen[finish]!=-generation)return false;
        var raw=new List<V>{end};
        for(int i=finish;i!=first;i=parent[i])raw.Add(Point(i));
        raw.Add(Point(first));
        var cursor=from;
        for(int i=raw.Count-1;i>=0;)
        {
            int reach=i;
            if(!Clear(cursor,raw[i])){line.Clear();return false;}
            // Probe in doubling steps, then refine only at a turn.
            int span=1;
            while(i-span>=0 && Clear(cursor,raw[i-span])){reach=i-span;span*=2;}
            int far=Math.Max(0,i-span);
            while(reach>far)
            {
                int probe=(reach+far)/2;
                if(Clear(cursor,raw[probe]))reach=probe;
                else far=probe+1;
            }
            cursor=raw[reach];line.Add(cursor);i=reach-1;
        }
        return true;
    }
    public V Toward(V at,V goal)
    {
        if(V.DistanceSquared(at,goal)<16*16 && Clear(at,goal))return goal;
        if(next>=line.Count || V.DistanceSquared(goal,line[^1])>25 ||
           !Clear(at,Battle.Limit(at,line[next],16)))
        {
            if(!Plan(at,goal))return at;
        }
        while(next+1<line.Count && V.DistanceSquared(at,line[next])<5*5 && Clear(at,line[next+1]))next++;
        return line[next];
    }
}
