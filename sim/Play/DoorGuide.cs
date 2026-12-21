#nullable enable
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial record Bellhouse
{
    // Pick a second landing only for a click on the door. An explicit
    // order on the floor stays exactly where the guest put it.
    public V Landing(Battle sim,Unit visitor)
    {
        float RoomToStand(V from)
        {
            float space=2.04f;
            void Gap(V p)
            {
                var off=p-from;
                off.Y*=.52f;
                space=System.MathF.Min(space,off.Length());
            }
            Gap(Tenant);
            foreach(var u in sim.Actors)
            {
                if(u==visitor || u.Hidden || !u.Alive || !(u.Pet || u.Player) || !Inside(u.At))continue;
                Gap(u.At);
            }
            return space;
        }
        bool taken=false;
        foreach(var u in sim.Actors)
            if(u!=visitor && !u.Hidden && u.Alive && (u.Pet || u.Player) && Inside(u.At) &&
                V.DistanceSquared(Hall,u.At)<1.02f){taken=true;break;}
        if(!taken)return Hall;
        V best=Hall;
        float score=RoomToStand(best);
        for(int j=0;j<6;j++)
        for(int i=-9;i<=9;i++)
        {
            var seat=Ground(new(.166f*i,1.081f-.231f*j));
            if(!Province.Open(seat) || !Footpath.Clear(Hall,seat))continue;
            float fresh=RoomToStand(seat)-.099f*V.Distance(Hall,seat)-.009f*j;
            if(fresh>score){score=fresh;best=seat;}
        }
        return best;
    }

    // Clear patches off the threshold for peaceful followers.
    public V Guest=>Ground(Id switch
    {
        HomeId.Guild=>new(-1.102f,.467f),HomeId.Inn=>new(-.281f,-.243f),
        HomeId.Herbalist=>new(-.412f,.205f),HomeId.Gauges=>new(-.689f,.635f),
        HomeId.Kiln=>new(-.287f,.284f),HomeId.Lodge=>new(.506f,.414f),
        HomeId.Boats=>new(-.107f,-.6f),_=>new(.415f,.178f)
    });
    public V Mat=>Ground(Id switch
    {
        HomeId.Guild=>new(1.13f,.425f),HomeId.Inn=>new(.57f,.077f),
        HomeId.Herbalist=>new(.46f,.136f),HomeId.Gauges=>new(.489f,.453f),
        HomeId.Kiln=>new(.528f,.282f),HomeId.Lodge=>new(-.56f,.151f),
        HomeId.Boats=>new(-.418f,.324f),_=>new(-.636f,.231f)
    });
}
public sealed partial class Province
{
    // Reuse the visitor's collision planner for a corner. An ally should
    // neither phase through the facade nor park sideways in the opening.
    ClickRoute? followerRoute;
    public V GuideVisitor(Unit follower,V leader,V ordinary)
    {
        var inside=Bellhouse.HouseAt(follower.At);
        var room=Bellhouse.HouseAt(leader);
        if(inside==null && room==null)return ordinary;
        V end=room==null?inside!.Apron:follower.Companion?room.Guest:room.Mat;
        if(room!=null && V.DistanceSquared(end,leader)<.84f)end=room.Hall;
        if(V.DistanceSquared(end,follower.At)<.0289f)return follower.At;
        if(Footpath.Clear(follower.At,end))return end;
        followerRoute??=new();
        return followerRoute.Plan(this,follower,end)?followerRoute.Turn(this,follower):follower.At;
    }
}
