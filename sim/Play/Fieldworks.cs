#nullable enable
using System;
using System.Collections.Generic;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public enum Work:byte { Press, Terrace, Apiary, Dray, Hayrick, Pillar, Shard, Abutment, Tree, Drum, Derrick, Root, Cascade, Nets, Husk, Bole, Newel, Readout }
public readonly record struct Pitch(Work Type,V At,V Half,float Yaw,int Variant=0)
{
    public readonly V Across=new(Cos(Yaw),-Sin(Yaw));
    public V Forward=>new(-Across.Y,Across.X);
    public V Ground(float x,float z)=>At+Across*x+Forward*z;
    public V Local(V a)=>new(V.Dot(a-At,Across),V.Dot(a-At,Forward));
    public bool High=>Type is Work.Press or Work.Pillar or Work.Abutment or Work.Tree or Work.Drum or Work.Cascade or Work.Root or Work.Bole or Work.Newel;
    public bool Occupies(V p,float pad=0)
    {
        var q=V.Abs(Local(p))-Half;
        return Max(q.X,q.Y)<pad;
    }
    public bool Intercepts(V a,V b)
    {
        if(!High)return false;
        // A short swept segment in the local frame of an upright object.
        V from=Local(a),delta=Local(b)-from;
        float start=0,end=1;
        static bool Axis(float x,float d,float r,ref float first,ref float last)
        {
            if(Abs(d)<.00001f)return Abs(x)<r;
            float t=-x/d,half=r/Abs(d);
            first=Max(first,t-half);last=Min(last,t+half);
            return first<last;
        }
        return Axis(from.X,delta.X,Half.X,ref start,ref end) &&
            Axis(from.Y,delta.Y,Half.Y,ref start,ref end);
    }
}
public static partial class Bellvale
{
    // One address describes the footings and the visible timber or stone.
    // The thin curb is included in Half so a click just outside stays free.
    public static Pitch[] Works=>Plan.Parts;
    static partial class Plan
    {
        internal static readonly Pitch[] Parts=Assemble();
        const int W=83,H=59;
        static int X(float f)=>(int)Floor((f+148)*.25f);
        static int Y(float f)=>(int)Floor((f+124)*.25f);
        static readonly Pitch[][] plots=MakePlots();
        static Pitch[][] MakePlots()
        {
            Dictionary<int,List<Pitch>> packed=[];
            foreach(var part in Parts)
            {
                var size=V.Abs(part.Across)*part.Half.X+V.Abs(part.Forward)*part.Half.Y+new V(3.11f);
                for(int x=X(part.At.X-size.X);x<=X(part.At.X+size.X);x++)
                for(int y=Y(part.At.Y-size.Y);y<=Y(part.At.Y+size.Y);y++)
                {
                    if((uint)x>=W || (uint)y>=H)throw new InvalidOperationException("field plan overflow "+part.At);
                    if(!packed.TryGetValue(y*W+x,out var list))packed.Add(y*W+x,list=[]);
                    list.Add(part);
                }
            }
            var grid=new Pitch[W*H][];
            foreach(var (id,parts) in packed)grid[id]=parts.ToArray();
            return grid;
        }
        internal static ReadOnlySpan<Pitch> At(V p)
        {
            int x=X(p.X),y=Y(p.Y);
            return (uint)x<W && (uint)y<H?plots[y*W+x]:default;
        }
        static Pitch[] Assemble()
        {
            List<Pitch> all=[];
            WestFarms(all);
            Aqueduct(all);
            Marshworks(all);
            Underwood(all);
            return all.ToArray();
        }
        static void Line(List<Pitch> parts,Work use,V a,V b,float radius,int variant=0)
        {
            var d=b-a;
            parts.Add(new(use,(a+b)*.5f,new(d.Length()*.5f+.18f,radius),Atan2(-d.Y,d.X),variant));
        }
        static void WestFarms(List<Pitch> parts)
        {
            parts.Add(new(Work.Press,new(-112.35f,-11.08f),new(4.44f,2.38f),.105f));
            parts.Add(new(Work.Apiary,new(-82.6f,-46.17f),new(3.41f,1.58f),-.171f));
            parts.Add(new(Work.Apiary,new(-87.54f,-35.12f),new(2.94f,1.482f),.106f,1));
            parts.Add(new(Work.Dray,new(-44.77f,3.535f),new(2.245f,1.213f),-.244f));
            parts.Add(new(Work.Dray,new(-93.48f,4.84f),new(2.245f,1.213f),.494f,1));
            parts.Add(new(Work.Dray,new(-72.3f,30.041f),new(2.245f,1.213f),.249f,2));
            parts.Add(new(Work.Hayrick,new(-84,25.72f),new(2.79f,1.691f),.469f));
            parts.Add(new(Work.Hayrick,new(-81.42f,40),new(2.53f,1.739f),-.058f,1));
            void Bank(V a,V b,int mode=0)=>Line(parts,Work.Terrace,a,b,.448f,mode);
            Bank(new(-47.5f,-6.7f),new(-36.4f,-4.99f));
            Bank(new(-56.8f,-9.6f),new(-51.5f,-8.7f),2);
            Bank(new(-72.5f,-8.93f),new(-65.61f,-9.74f),1);
            Bank(new(-58.579f,3.075f),new(-54.56f,3.257f),1);
            Bank(new(-71.8f,6.42f),new(-61.76f,3.591f),2);
            Bank(new(-88.5f,-4.76f),new(-77,-5.356f),2);
            Bank(new(-101.15f,-8.128f),new(-94.31f,-5.316f),1);
            Bank(new(-88.76f,7.59f),new(-81.5f,7.56f));
            Bank(new(-93.1f,-18.46f),new(-89.5f,-24.339f));
            Bank(new(-67,-21.5f),new(-64.615f,-14.2f),1);
            Bank(new(-55,-20),new(-56,-11),2);
            Bank(new(-91.4f,-37.4f),new(-86.7f,-43.1f));
            Bank(new(-78.2f,-32.62f),new(-74.627f,-36.137f),1);
            Bank(new(-107.1f,13.4f),new(-101.381f,26.187f),2);
            Bank(new(-86.45f,18.42f),new(-77.5f,14.38f),1);
            Bank(new(-75,40.5f),new(-66,41.376f));
            Bank(new(-47.49f,21.22f),new(-43.8f,14.279f),1);
        }
    }

    public static bool Built(V p,float margin=0)
    {
        if(p.X>=Join || p.X is >=-32 and <31 && p.Y is >=-28 and <=27)return false;
        foreach(var part in Plan.At(p))if(part.Occupies(p,margin))return true;
        return false;
    }
    public static bool Occluded(V a,V b)
    {
        if(Min(a.X,b.X)>Join || a.X is >=-29 and <=29 && b.X is >=-29 and <=29 &&
            a.Y is >=-27 and <=26 && b.Y is >=-27 and <=26)return false;
        int n=(int)Ceiling(Min(346,V.Distance(a,b))*.25f);
        for(int i=0;i<=n;i++)
            foreach(var part in Plan.At(V.Lerp(a,b,n==0?0:i/(float)n)))
                if(part.Intercepts(a,b))return true;
        return false;
    }
}
