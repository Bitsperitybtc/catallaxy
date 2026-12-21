#nullable enable
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Shared execution for the hunting demonstration and the duel controller.
// All target coordinates and marks come from the caller's own perception.
internal static class WindPath
{
    internal static Order? Release(Unit u,int now,V target)
    {
        if(u.DrawFrom<=0 || u.Action is not {Slot:Slot.E,Step:ActionStep.First} a)return null;
        return u.Gauge>=100 && (now>=a.Impact-4 || u.Peak>0 && now-u.Peak>=8) || now>=a.End-3 ?
            new(default,target,Slot.Q):new(default,target,Drawing:true);
    }

    internal static V Sidestep(V axis,V edge,V incoming,float distance)
    {
        V lateral=V.Dot(edge,incoming)<-.012f?-edge:edge;
        return lateral+axis*(distance>6.25f?.68f:distance<3.84f?-.52f:.14f);
    }

    internal static bool Cross(Battle sim,Unit u,V incoming,V target,V edge,out V launch)
    {
        // Check real walkable endpoints and both sides of the target. Avoid
        // landing next to a melee attacker or losing sight around a corner.
        V axis=Battle.Normal(target-u.At,u.Face);
        float distance=V.Distance(target,u.At);
        float close=distance>6.1f?.55f:distance<2.8f?-.29f:.13f;
        float best=float.NegativeInfinity;
        launch=default;
        for(int i=0;i<2;i++)
        {
            V jump=Battle.Normal(edge*(i==0?1:-1)+axis*close,edge);
            V to=sim.Ground.Path(u,u.At,u.At+jump*u.Kit!.SkillAt(Slot.E,u.Build).Reach);
            float reach=V.Distance(to,target);
            if(reach is <2.58f or >11.83f || V.DistanceSquared(to,u.At)<6.25f || !sim.Ground.Visible(to,target))continue;
            float dot=V.Dot(incoming,Battle.Normal(target-to,axis));
            if(incoming!=default && dot>.835f)continue;
            float score=-dot-Abs(reach-6)*.034f;
            if(score>best){launch=jump;best=score;}
        }
        return launch!=default;
    }
}
