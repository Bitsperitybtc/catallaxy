#nullable enable
using System;
using System.Collections.Generic;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Keep the local survey independent of combat, scene nodes and save formats.
// A contour is an ordered shore. A trail's width measures its worn centre
// in metres. Only crossings establish walkable ground over a watercourse.
public readonly record struct Trail(string Id,float Width,params V[] Points);
public readonly record struct Crossing(string Id,V At,float Length,float HalfWidth);
public readonly record struct LandmarkPin(string Id,string Name,V At);
public readonly record struct Seam(string Id,string From,string To,V A,V B);
public sealed class Contour
{
    public readonly V[] Points;
    public readonly V MinCorner,MaxCorner;
    readonly int stride;
    readonly sbyte[] vicinity;
    public Contour(params V[] points)
    {
        if(points.Length<3)throw new ArgumentException("A contour needs at least three vertices");
        Points=points;
        V a=points[0],b=a;
        foreach(var q in points){a=V.Min(a,q);b=V.Max(b,q);}
        MinCorner=a;MaxCorner=b;
        stride=2+(int)(b.X-a.X);
        vicinity=new sbyte[stride*(2+(int)(b.Y-a.Y))];
        for(int i=0;i<vicinity.Length;i++)
        {
            var p=a+new V(i%stride+.5f,i/stride+.5f);
            float d=Edge(p);
            if(d>.71f)vicinity[i]=(sbyte)(Inside(p)?1:-1);
        }
    }
    public float Edge(V p)
    {
        float closest=float.MaxValue;
        V a=Points[^1];
        foreach(var b in Points)
        {
            V dir=b-a;
            float t=Math.Clamp(V.Dot(p-a,dir)/dir.LengthSquared(),0,1);
            closest=Min(closest,(p-a-t*dir).LengthSquared());
            a=b;
        }
        return Sqrt(closest);
    }
    public bool Contains(V p)
    {
        if(p.X<MinCorner.X || p.X>MaxCorner.X || p.Y<MinCorner.Y || p.Y>MaxCorner.Y)return false;
        int x=(int)(p.X-MinCorner.X),y=(int)(p.Y-MinCorner.Y);
        var cell=vicinity[y*stride+x];
        return cell==0?Inside(p):cell>0;
    }
    bool Inside(V p)
    {
        if(p.X<MinCorner.X || p.X>MaxCorner.X || p.Y<MinCorner.Y || p.Y>MaxCorner.Y)return false;
        bool inside=false;
        V a=Points[^1];
        foreach(var b in Points)
        {
            if((a.Y>p.Y)!=(b.Y>p.Y) && p.X<a.X+(p.Y-a.Y)*(b.X-a.X)/(b.Y-a.Y))
                inside=!inside;
            a=b;
        }
        return inside;
    }
}

public sealed record LandSurvey(string Id,string Name,Contour Rim,Trail[] Roads,LandmarkPin[] Sights,Crossing[] Bridges)
{
    public readonly record struct Segment(V A,V Direction,float InverseLength,float Radius)
    {
        public float DistanceSquared(V p)
        {
            var v=p-A;
            return (v-Direction*Math.Clamp(V.Dot(v,Direction)*InverseLength,0,1)).LengthSquared();
        }
    }

    // Broad phase for scattering flowers, paving the same lanes and
    // drawing the player's map. No per-pixel search over all roads.
    const int Width=12;
    readonly Dictionary<(int,int),Segment[]> index=Index(Roads);
    static int Cell(float f)=>(int)Floor(f/Width);
    static Dictionary<(int,int),Segment[]> Index(Trail[] roads)
    {
        Dictionary<(int,int),List<Segment>> cells=[];
        foreach(var road in roads)
        for(int i=1;i<road.Points.Length;i++)
        {
            V a=road.Points[i-1],b=road.Points[i],delta=b-a;
            float d=delta.LengthSquared();
            if(d<.0001f)throw new ArgumentException(road.Id);
            var seg=new Segment(a,delta,1/d,road.Width);
            var lead=new V(6+road.Width);
            V start=V.Min(a,b)-lead,end=V.Max(a,b)+lead;
            for(int x=Cell(start.X);x<=Cell(end.X);x++)
            for(int y=Cell(start.Y);y<=Cell(end.Y);y++)
            {
                if(!cells.TryGetValue((x,y),out var list))cells.Add((x,y),list=[]);
                list.Add(seg);
            }
        }
        Dictionary<(int,int),Segment[]> result=[];
        foreach(var (key,entries) in cells)result[key]=entries.ToArray();
        return result;
    }

    public float RoadDistance(V p)
    {
        if(!index.TryGetValue((Cell(p.X),Cell(p.Y)),out var options))return 8;
        float best=8;
        foreach(var s in options)
            best=Min(best,Sqrt(s.DistanceSquared(p))-s.Radius);
        return best;
    }
}
