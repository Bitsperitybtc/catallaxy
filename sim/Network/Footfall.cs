using System;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Positions for display only. Authority, hit tests and the local command
// history always use the full tick. A repeated or coalesced order can shift
// the estimate by a footstep. Recover that distance over subsequent steps
// without reversing the walk for a frame.
public struct Footfall
{
    public V Previous {get;private set;}
    public V Current {get;private set;}
    public void Place(V point)=>Previous=Current=point;
    public void Advance(V at,V stride,bool continuous)
    {
        if(!continuous || V.DistanceSquared(Current,at)>1.21f){Place(at);return;}
        Previous=Current;
        Current=at;
        float distance=stride.Length();
        if(distance is <.001f or >.214f)return;
        var step=Previous+stride;
        var offset=at-step;
        float correction=offset.Length();
        if(correction is <.00001f or >.55f)return;
        float amount=MathF.Min(.16f,.36f*distance/correction);
        Current=step+amount*offset;
    }
    public V Between(float fraction)=>V.Lerp(Previous,Current,Math.Clamp(fraction,0,1));
}
