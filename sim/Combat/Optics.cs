#nullable enable
using System;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public readonly record struct PathPart(V From,V To,V Pivot,FieldKind? Lens);
public sealed partial class Battle
{
    V StoneDirection(Unit u,Field stone,V at,V incoming,int count)
    {
        if(count==1 && Stone(u,1) is {} other && other!=stone)return Normal(other.A-at,incoming);
        // Only the two landmarks chosen by the player may turn a shard.
        // On the last lens continue along the line, even with a foe nearby.
        return incoming;
    }

    // Display the free flight of the primary shard through the current
    // stones. Movement, bodies and shields can still interrupt the shot.
    public int PredictShard(Unit u,V cursor,Span<PathPart> output)
    {
        if(output.Length==0)return 0;
        var from=u.At;
        var at=from;
        var velocity=Normal(cursor-from,u.Face)*ShardSpeed;
        int n=0,turns=0;
        int ticks=(int)MathF.Ceiling(ShardRange/ShardSpeed);
        Span<int> visits=stackalloc int[5];
        for(int tick=0;tick<ticks;tick++)
        {
            if(!Ground.Visible(at,at+velocity))break;
            at+=velocity;
            foreach(var lens in Fields)
            {
                if(n>=output.Length-1 || n>=visits.Length || lens.Owner!=u.Id ||
                   lens.Kind is not (FieldKind.Rune or FieldKind.Crosswind) || !lens.Active(Now+tick+8) ||
                   !lens.Contains(at) || visits[..n].Contains(lens.Id))continue;
                visits[n]=lens.Id;
                if(lens.Kind==FieldKind.Crosswind)
                {
                    var offset=WindShift(lens,at,velocity);
                    if(!Ground.Visible(at,at+offset))continue;
                    output[n++]=new(from,at,lens.A,lens.Kind);
                    from=at+=offset;
                    continue;
                }
                var pivot=lens.A;
                turns++;
                if(u.Build.A>=1)
                {
                    velocity=StoneDirection(u,lens,at,Normal(velocity,u.Face),turns)*.42f;
                    ticks+=8;
                }
                if(u.Build.B>=2 && turns==1)pivot=Ground.Path(u,lens.A,lens.A+Normal(velocity,u.Face)*1.15f);
                output[n++]=new(from,at,pivot,lens.Kind);
                from=at;
            }
        }
        output[n++]=new(from,at,default,null);
        return n;
    }
}
