#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// The boundary belongs to the spell. These same coordinates are consumed
// by contact resolution, the 3D ground marks and the aiming exercise.
public readonly record struct Reach(V A,V B,float Radius)
{
    public float Gap(V point)=>Battle.LineDistance(point,A,B)-Radius;
    public bool Contains(V point)=>Battle.LineDistance(point,A,B)<=Radius;
    public static Reach Circle(V at,float radius)=>new(at,at,radius);

    // A foot tests a point. A flying hook sweeps the entire step. Ignore a
    // ring the cast is already inside, so Kael can fire out of the landing.
    internal static bool FirstPost(ReadOnlySpan<V> posts,float range2,V from,V to,out V anchor)
    {
        anchor=default;
        var step=to-from;
        float len2=step.LengthSquared(),best=float.MaxValue;
        foreach(var p in posts)
        {
            if(len2==0)
            {
                if(V.DistanceSquared(from,p)<range2){anchor=p;return true;}
                continue;
            }
            if(V.DistanceSquared(from,p)<range2)continue;
            float t=Math.Clamp(V.Dot(p-from,step)/len2,0,1);
            if(t>=best || V.DistanceSquared(p,from+step*t)>=range2)continue;
            anchor=p;best=t;
        }
        return best<float.MaxValue;
    }
}
public sealed partial class Battle
{
    public const float ArrowStep=.89f,ArrowRange=18,HuntBand=.91f,HuntEndSquared=2.05f;
    public static Reach Weave(Unit u)=>Weave(u,new(u.Action.Origin,u.Action.Goal,u.Action.Charge));
    public static Reach Weave(Unit u,Loom plan)
    {
        if(u.Build.A==4)return Reach.Circle(plan.Center,3.55f);
        if(u.Build.C==4)return Reach.Circle(plan.Center,4.2f);
        return new(plan.A,plan.B,u.Build.B==4?1.62f:2.12f);
    }

    // StepShots moves the projectile once on its launch tick. A blocked
    // step stops before testing contacts. The warning is the envelope of
    // the actual path up to terrain, independent of moving interceptors.
    public Reach FlightPath(V start,V facing,float speed,float length,float width)=>
        FlightPath(start,facing,speed,length,width,false,out _);

    public Reach FlightPath(V start,V facing,float speed,float length,float width,bool hooks,out V? anchor)
    {
        anchor=null;
        V to=start,step=facing*speed;
        int n=(int)Ceiling(length/speed);
        for(int i=0;i<n;i++)
        {
            V next=to+step;
            if(!Ground.Visible(to,next))break;
            if(hooks && Ground.Hook(to,next,out var post))
            {
                anchor=post;
                to=next;break;
            }
            to=next;
        }
        return new(start,to,width);
    }
    public Reach ArrowPath(Unit u)=>FlightPath(u.Action.Origin,u.Action.Direction,ArrowStep,ArrowRange,
        Description(u,Slot.R,u.Action.Step).Width);
}
