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
    static readonly (int X,int Y)[] Offsets=[(1,0),(0,1),(-1,0),(0,-1),(1,1),(-1,1),(-1,-1),(1,-1)];
    readonly LandAtlas atlas;
    public Footpath():this(Province.Atlas){}
    public Footpath(LandAtlas atlas)=>this.atlas=atlas;
    public static bool Clear(V start,V end)=>Province.Atlas.Clear(start,end);
    public static void WarmUp()=>_ = Province.Atlas.Paths.Value;
    internal sealed class Grid
    {
        readonly LandAtlas map;
        readonly int First,North,Last;
        internal readonly int Row,Size;
        internal readonly byte[] Edges;
        int Index(int x,int y)=>(x-First)*Row+y-North;
        internal V Point(int i)=>new(i/Row+First,i%Row+North);
        internal Grid(LandAtlas source)
        {
            map=source;
            First=(int)Floor(map.Low.X)-2;Last=(int)Ceiling(map.High.X);
            North=(int)Floor(map.Low.Y)-2;
            Row=(int)Ceiling(map.High.Y)+3-North;
            Size=checked((Last-First+3)*Row);
            var floor=new bool[Size];
            var edges=new byte[Size];
            for(int x=First+1;x<=Last;x++)
            for(int y=North+1;y<North+Row-1;y++)floor[Index(x,y)]=map.Open(new(x,y));
            for(int id=Row+1;id<Size-Row-1;id++)
            {
                if(!floor[id])continue;
                int bits=0;
                for(int n=0;n<8;n++)
                {
                    int dx=Offsets[n].X*Row,dy=Offsets[n].Y;
                    if(!floor[id+dx+dy] || !floor[id+dx] || !floor[id+dy])continue;
                    var p=Point(id);var q=Point(id+dx+dy);
                    // Short chords can cut back through the corner of a
                    // quay even when both endpoints and midpoint are dry.
                    if(!map.Open((p+q)*.5f) ||
                        map.At(p)!.CheckCorners && !map.Clear(p,q))continue;
                    bits|=1<<n;
                }
                edges[id]=(byte)bits;
            }
            Edges=edges;
        }
        internal int Snap(V p)
        {
            int x=(int)Round(p.X),y=(int)Round(p.Y);
            int nearest=-1;float best=100;
            for(int i=x-2;i<=x+2;i++)
            for(int j=y-2;j<=y+2;j++)
            {
                if(i<First || i>Last || j<North || j>=North+Row)continue;
                int id=Index(i,j);
                if(id<0 || id>=Size || Edges[id]==0)continue;
                var at=Point(id);float cost=V.DistanceSquared(at,p);
                if(cost<best && map.Clear(p,at)){best=cost;nearest=id;}
            }
            return nearest;
        }
        internal float Estimate(int a,int b)
        {
            var d=Point(a)-Point(b);
            return Max(Abs(d.X),Abs(d.Y))+.41421356f*Min(Abs(d.X),Abs(d.Y));
        }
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
        if(!atlas.Open(from) || !atlas.Open(end))return false;
        if(atlas.Clear(from,end)){line.Add(end);return true;}
        var grid=atlas.Paths.Value;
        int first=grid.Snap(from),finish=grid.Snap(end);
        if(first<0 || finish<0)return false;
        if(seen.Length==0){seen=new int[grid.Size];parent=new int[grid.Size];cost=new float[grid.Size];}
        generation++;queue.Clear();
        seen[first]=generation;cost[first]=0;queue.Enqueue(first,0);
        while(queue.TryDequeue(out int id,out _))
        {
            if(seen[id]==-generation)continue;
            seen[id]=-generation;
            if(id==finish)break;
            int bits=grid.Edges[id];
            for(int n=0;n<8;n++)
            {
                if((bits&(1<<n))==0)continue;
                int to=id+Offsets[n].X*grid.Row+Offsets[n].Y;
                float length=cost[id]+(n<4?1:1.41421356f);
                if(seen[to]==-generation || seen[to]==generation && cost[to]<=length)continue;
                seen[to]=generation;cost[to]=length;parent[to]=id;
                queue.Enqueue(to,length+grid.Estimate(to,finish));
            }
        }
        if(seen[finish]!=-generation)return false;
        var raw=new List<V>{end};
        for(int i=finish;i!=first;i=parent[i])raw.Add(grid.Point(i));
        raw.Add(grid.Point(first));
        var cursor=from;
        for(int i=raw.Count-1;i>=0;)
        {
            int reach=i;
            if(!atlas.Clear(cursor,raw[i])){line.Clear();return false;}
            // Probe in doubling steps, then refine only at a turn.
            int span=1;
            while(i-span>=0 && atlas.Clear(cursor,raw[i-span])){reach=i-span;span*=2;}
            int far=Math.Max(0,i-span);
            while(reach>far)
            {
                int probe=(reach+far)/2;
                if(atlas.Clear(cursor,raw[probe]))reach=probe;
                else far=probe+1;
            }
            cursor=raw[reach];line.Add(cursor);i=reach-1;
        }
        return true;
    }
    public V Toward(V at,V goal)
    {
        if(V.DistanceSquared(at,goal)<16*16 && atlas.Clear(at,goal))return goal;
        if(next>=line.Count || V.DistanceSquared(goal,line[^1])>25 ||
           !atlas.Clear(at,Battle.Limit(at,line[next],16)))
        {
            if(!Plan(at,goal))return at;
        }
        while(next+1<line.Count && V.DistanceSquared(at,line[next])<5*5 && atlas.Clear(at,line[next+1]))next++;
        return line[next];
    }
}
