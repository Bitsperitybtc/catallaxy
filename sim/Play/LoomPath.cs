#nullable enable
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Geometric choices shared by the solo expedition and the delayed duel
// controller. No live target or auto-aim in these helpers.
internal static class LoomPath
{
    internal static V OtherEnd(V first,V guess,V side)
    {
        float reach=V.Distance(first,guess);
        return guess+Battle.Normal(guess-first,-side)*System.Math.Clamp(reach+.34f,1.58f,3.8f);
    }

    internal static V AimShard(Battle sim,Unit u,V guess)
    {
        // Going through the near edge of a lens preserves direct hits on
        // a moving target, especially with no auto-turn learned yet.
        var left=sim.Stone(u);var right=sim.Stone(u,1);
        if(left==null)return guess;
        V end=u.At+Battle.Normal(guess-u.At,u.Face)*Battle.ShardRange;
        if(Battle.LineDistance(left.A,u.At,end)<1.17f ||
            right!=null && Battle.LineDistance(right.A,u.At,end)<1.17f)return guess;
        var stone=left;
        if(right!=null && (V.DistanceSquared(guess,left.A)>53 ||
           V.DistanceSquared(left.A,u.At)>116))stone=right;
        if(u.Build.A==0 || V.DistanceSquared(stone.A,guess)>60 ||
           V.DistanceSquared(stone.A,u.At)>127)return guess;
        return Battle.Limit(stone.A,guess,.68f);
    }

    internal static bool WaitForBend(Battle sim,Unit u,Field lens,V guess)
    {
        if(lens.Power!=52 || lens.End-sim.Now<16 || sim.Stone(u,1)==null)return false;
        foreach(var shot in sim.Shots)
        {
            if(shot.Id!=lens.Target || shot.Owner!=u.Id || shot.Bounces!=1)continue;
            var second=sim.Stone(u,1)!;
            if(shot.Visited.Contains(second.Id) || V.DistanceSquared(second.A,guess)>56)return false;
            V to=shot.At+shot.Velocity*Min(9,shot.End-sim.Now);
            return Battle.LineDistance(second.A,shot.At,to)<1.47f;
        }
        return false;
    }
}
