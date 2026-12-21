#nullable enable
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Selection is a client command. It never grants sight, rotates a projectile
// after launch or hits someone outside the ordinary attack's reach.
public static class AttackSearch
{
    public static Unit? Pick(Battle sim,Unit hero,V point,float reach)
    {
        Unit? best=null;
        float nearest=float.PositiveInfinity;
        foreach(var u in sim.Actors)
        {
            if(u.Hidden || u.Invulnerable || !sim.Enemies(hero,u) ||
                V.DistanceSquared(hero.At,u.At)>reach*reach || !sim.Sight(hero,u))continue;
            float cost=V.DistanceSquared(point,u.At);
            if(cost>=nearest)continue;
            nearest=cost;best=u;
        }
        return best;
    }
}
