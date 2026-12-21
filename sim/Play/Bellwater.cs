using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public readonly record struct Backwater(V Center,V Radius,float Tilt)
{
    // The survey, collision checks and the shore print use the same
    // radial depth. Diverging shelves keep bays from reading as ellipses.
    float Scale(float a)
    {
        float roll=Center.X*.81f+Center.Y*.211f;
        return 1+.123f*Sin(a*3+roll)+.086f*Cos(a*5-roll)+.037f*Sin(a*8+roll*2)+.023f*Sin(a*14-roll);
    }
    public V[] Trace(int count=110)
    {
        var shape=new V[count];
        for(int i=0;i<count;i++)
        {
            float a=Tau*i/count;
            V q=new V(Cos(a),Sin(a))*Radius*Scale(a);
            shape[i]=Center+new V(q.X-Tilt*q.Y,q.Y);
        }
        return shape;
    }
    public float Clearance(V p)
    {
        if(Abs(p.X-Center.X)>Radius.X+18 || Abs(p.Y-Center.Y)>Radius.Y+18)return 50;
        V a=p-Center;
        var q=new V(a.X+Tilt*a.Y,a.Y)/Radius;
        float r=q.Length(),depth=Min(Radius.X,Radius.Y);
        if(r>1.3f+9/depth)return 10;
        return (r-Scale(Atan2(q.Y,q.X)))*depth;
    }
}
public static partial class Bellvale
{
    // The river narrows at the crossings and the current stays within
    // the surveyed deck. Bank gives the same section to collision, art and sound.
    public const int WaterStart=-116,WaterSamples=928;
    public static readonly Backwater[] Pools=[
        new(new(-44,61),new(13.7f,9.7f),-.38f),
        new(new(-22,81),new(7.7f,5.9f),.21f),
        new(new(46,70),new(8.7f,13.4f),.54f),
        new(new(6,47),new(5.62f,4.27f),-.62f),
        new(new(81,63.4f),new(12.1f,9.7f),-.67f),
        new(new(-36,-85),new(8.4f,5.6f),.51f),
        new(new(34,-43),new(5.7f,8.15f),-.27f),
        new(new(-18.1f,39.46f),new(6.07f,2.911f),.34f),
        new(new(-32.052f,50.751f),new(1.74f,4.24f),.26f),
        new(new(21.86f,72.948f),new(2.161f,8.779f),.301f),
        new(new(-7.117f,67.18f),new(8.271f,3.896f),-.444f)
    ];
    public static float Pond(V p)
    {
        float gap=50;
        if(p.Y<27 && p.Y>-31 || p.X< -64 || p.X>110)return gap;
        foreach(var b in Pools)gap=Min(gap,b.Clearance(p));
        return gap;
    }
    public static Backwater Flowerbank=>new(Lily,new(6.26f,5.75f),.008f);
    public static float Isle(V p)=>Flowerbank.Clearance(p);
    static class Channels
    {
        // X and half-width of the mill stream, then the east fork.
        internal static readonly System.Numerics.Vector4[] Profile=Survey();
        static System.Numerics.Vector4[] Survey()
        {
            (float Z,float Left,float W,float Right,float W2)[] knots=[
                (-117,-18,2.4f,24,1.81f),(-102,-16,3,21,2.36f),
                (-92,-8,2.61f,26,2.75f),(-83,-12,1.81f,23,1.76f),
                (-74,-19,3.8f,33,1.9f),(-65,-10,2.13f,39,2.2f),
                (-61,-7.42f,1.53f,36,1.9f),(-59,-7.71f,1.53f,35.9f,1.9f),
                (-51,-15,2.25f,42.4f,2.8f),(-42,-14.5f,3.41f,36,3.3f),
                (-35,-9,2,34.4f,1.92f),(-29,-8,1.53f,36,1.9f),
                (29,-7,1.53f,36,1.9f),(37,-9.6f,2.6f,31,2),
                (47,-15,3.13f,32.5f,2.83f),(52,-11,2,36,1.9f),
                (56,-8,1.63f,36,1.9f),(59,-7.4f,1.53f,31,2.88f),
                (66,-5.7f,2.91f,28,5.4f),(74,-10.5f,3.3f,31.7f,6.11f),
                (86,-6.8f,6.1f,23.5f,8.2f),(118,-10,9,20,12)
            ];
            var data=new System.Numerics.Vector4[WaterSamples];
            int i=0;
            for(int j=0;j<data.Length;j++)
            {
                float z=WaterStart+j*.25f;
                while(i<knots.Length-2 && z>knots[i+1].Z)i++;
                var a=knots[i];var b=knots[i+1];
                float t=(z-a.Z)/(b.Z-a.Z);
                t=t*t*(3-2*t);
                float left=a.Left+t*(b.Left-a.Left),right=a.Right+t*(b.Right-a.Right);
                float w=a.W+t*(b.W-a.W),w2=a.W2+t*(b.W2-a.W2);
                float open=Math.Clamp((Abs(z)-29)/6,0,1);
                left+=(1-open)*(-7.4f+.74f*Sin(.26f*z)-left);
                float ripple=Sin(z*.63f)*.13f*open;
                data[j]=new(left+ripple,w,right-ripple,w2);
            }
            return data;
        }
    }
    public static System.Numerics.Vector4 Bank(float z)
    {
        float f=Math.Clamp((z-WaterStart)*4,0,WaterSamples-1.01f);
        int i=(int)f;
        return System.Numerics.Vector4.Lerp(Channels.Profile[i],Channels.Profile[i+1],f-i);
    }
    public static float Marsh(V p)
    {
        var gap=Pond(p);
        return p.X< -31 && p.Y>44?Max(gap,-Isle(p)):gap;
    }
    public static float StreamEdge(V p)
    {
        var b=Bank(p.Y);
        return Min(Abs(p.X-b.X)-b.Y,Abs(p.X-b.Z)-b.W);
    }
    public static bool Flooded(V p)
    {
        if(p.X< -64 || p.X>110)return false;
        if(p.Y is >-27 and <27)return
            ((p.X is >-10 and <-5 && Abs(p.X-Province.River(p.Y))<1.53f) || Abs(p.X-36)<1.9f) && !OnBridge(p);
        if(p.X>-27 && p.X<55 && StreamEdge(p)<0 && !OnBridge(p))return !OnPier(p);
        if(Marsh(p)>=0)return false;
        return !OnPier(p);
    }

    public readonly record struct Boardwalk(V Start,V End,float HalfWidth)
    {
        public float Length=>V.Distance(Start,End);
        public V Along=>V.Normalize(End-Start);
        public float Distance(V p)=>Battle.LineDistance(p,Start,End);
    }
    public static readonly Boardwalk[] Piers=[
        new(new(-40.04f,68.43f),new(-36.84f,74.03f),1.31f),
        new(new(-45.55f,48.4f),new(-42.48f,62.76f),1.31f),
        new(new(-1.09f,35.82f),new(4,43),1.34f),
        new(new(4,43),new(14.86f,50.6f),1.34f),
        new(new(39.35f,54),new(42,54),1.38f),
        new(new(42,54),new(54,58),1.38f),
        new(new(54,58),new(60.5f,54),1.38f),
        new(new(-31.93f,-69),new(-34,-78),1.39f),
        // The last piling is out in the lake. Extend only the deck. The
        // surveyed shore still describes the water under and beside it.
        new(new(12.947f,79.18f),new(13,84.6f),3.782f),
        new(new(13,85.31f),new(13,91.57f),1.576f),
        new(new(9.212f,91.25f),new(16.79f,91.25f),1.527f)
    ];
    public static bool OnPier(V p)
    {
        foreach(var line in Piers)if(line.Distance(p)<=line.HalfWidth)return true;
        return false;
    }
}
