#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// The duelling court: open lanes, two flanks behind broken walls and a ford in
// the middle. Everything is mirrored through the centre, so neither side of the
// draw is better. Coordinates are relative to the centre.
public static class Court
{
    public const float SideLimit=25,EndLimit=17,Start=12;
    public static readonly Barrier[] Walls=Mirrored(
        new(new(5.4f,-6.4f),new(3.1f,.5f)),new(new(11.4f,4.2f),new(.5f,2.6f)),
        new(new(17.6f,-7.2f),new(.5f,2.4f)),new(new(15.6f,11.4f),new(2.6f,.5f)),
        new(new(3.2f,12.2f),new(.8f,.8f)));
    public static readonly Reach[] Ponds=[new(new(-2.6f,1.5f),new(2.6f,-1.5f),2.1f)];
    static Barrier[] Mirrored(params Barrier[] half)
    {
        var all=new Barrier[half.Length*2];
        for(int i=0;i<half.Length;i++){all[2*i]=half[i];all[2*i+1]=half[i] with {Center=-half[i].Center};}
        return all;
    }
    public static bool Floor(V p)=>Abs(p.X)<=SideLimit && Abs(p.Y)<=EndLimit && !Barrier.Any(Walls,p);
    public static bool Damp(V p)
    {
        foreach(var pond in Ponds)if(pond.Contains(p))return true;
        return false;
    }
    // The next place to walk to on the way to a goal: the goal itself, or the
    // corner that makes the shortest way around whatever stands between.
    public static V Toward(V from,V goal)
    {
        const float room=.7f;
        if(!Barrier.Blocks(Walls,from,goal))return goal;
        V best=goal;float least=float.MaxValue;
        foreach(var wall in Walls)
            for(int i=0;i<4;i++)
            {
                var corner=wall.Center+new V((i%2*2-1)*(wall.Half.X+room),(i/2*2-1)*(wall.Half.Y+room));
                if(V.DistanceSquared(from,corner)<.2f || !Floor(corner) || Barrier.Blocks(Walls,from,corner))continue;
                float length=V.Distance(from,corner)+V.Distance(corner,goal)+(Barrier.Blocks(Walls,corner,goal)?6:0);
                if(length<least){least=length;best=corner;}
            }
        return best;
    }
    // Where to look for somebody who has slipped out of sight.
    public static V Patrol(int now)=>Battle.Rotate(new V(9.5f,0),(now/150%4)*(PI/2));
}
