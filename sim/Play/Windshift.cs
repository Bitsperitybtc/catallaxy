using System;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Reading the animal and the wind uses the same world clock as weather.
// A spectator can arrive mid-gust without needing the beginning event.
public static class Windshift
{
    public const int Span=408;
    public static readonly V Den=Province.OnRoad(551.36f,-2.62f);
    public static int Age(int now)=>now%Span;
    public static float Direction(int now)=>((now/Span)&1)==0?1:-1;
    public static float Gust(int now)
    {
        static float Ease(float value)
        {
            float t=Math.Clamp(value,0,1);
            return t*t*(3-2*t);
        }
        int t=Age(now);
        return Ease((t-92)/35f)*(1-Ease((t-178)/64f));
    }

    public static bool Quiet(Unit u,int t)=>u.Kind==Kind.Moss && u.Alive && u.Target<0 &&
        u.Action.Ready && !u.InCombat(t) && u.DecoyEnd<=t;

    public static bool Sees(Unit traveller,Unit animal,int t)=>
        Quiet(animal,t) && animal.At.X is >541 and <559 && t%Span is >=142 and <=182 &&
        !traveller.InCombat(t) && V.DistanceSquared(traveller.At,animal.At)<8*8;
}
