#nullable enable
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void HavenPairs()
    {
        using(var p=new RoutePair(Service.Camp,verge,health:67,
            setup:w=>w.PlaceBeast(Kind.Root,verge+new V(12,1.66f))))
        {
            p.Open();p.DeclineThenAccept();long id=p.Gift!.Id;
            Test(p.Guest.You.Tent==id && p.Author.You.Tent==0,"own registration");
            for(int i=0;i<83 && p.Guest.Me.Alive;i++)p.Command(false,default,V.UnitX);
            p.WaitFor(()=>!p.Guest.Me.Alive,"first defeat",950);
            p.Command(false,new(Verb.Respawn,id,2));p.Steps(9);
            Test(p.Guest.Me.Alive && V.Distance(p.Guest.Me.At,verge)<.1f &&
                p.Guest.You.Tent==0 && p.Author.Sim.Actors[p.Guest.Me.Id].Alive,"accepted guest returns once");
        }
        using(var p=new RoutePair(Service.Rest,verge,
            setup:w=>w.PlaceBeast(Kind.Moss,verge+new V(.17f,9)).Patrol=new V(0,4.1f)))
        {
            p.Open();p.DeclineThenAccept();
            p.Steps(300);
            var patrol=p.Guest.Sim.Actors.Single(x=>x.Kind==Kind.Moss);
            Test(p.Guest.You.Shelter==p.Gift!.Id && p.Guest.Me.NoticeScale==0 && patrol.Target!=p.Guest.Me.Id,"unnoticed");
            p.Command(false,default,-V.UnitX);Test(p.Guest.You.Shelter==0,"rest voluntary");
        }
        using(var p=new RoutePair(Service.Exit,verge))
        {
            p.Open();p.DeclineThenAccept();Test(p.Guest.You.RouteEnd>p.Guest.Sim.Now &&
                p.Guest.You.Route==Province.Place(Stone.Meadow).At,"safe way out");
        }
        using(var p=new RoutePair(Service.Veil,verge))
        {
            p.Open();p.DeclineThenAccept();p.Steps(7);
            Test(p.Guest.Me.NoticeScale<.5f && p.Guest.Me.Stride<.6f && p.Author.Me.NoticeScale==1,"sneak separately");
            p.Command(false,new(Verb.DropEffect));p.Steps(4);Test(p.Guest.Me.NoticeScale==1,"veil removable");
        }
        using(var p=new RoutePair(Service.Reveal,verge,
            setup:w=>w.PlaceBeast(Kind.Root,verge+new V(11,0)).Burrow=true))
        {
            p.Open();
            static bool Seen(Snapshot x)=>x.Sim.Sight(x.Me,x.Sim.Actors.Single(u=>u.Kind==Kind.Root));
            Test(!Seen(p.Guest) && !Seen(p.Author),"hidden before");
            p.DeclineThenAccept();p.Steps(9);Test(Seen(p.Guest) && Seen(p.Author),"visible to both");
        }
        var place=verge+new V(11,6);
        using(var p=new RoutePair(Service.Distract,verge,
            setup:w=>w.PlaceBeast(Kind.Otter,verge+new V(11,0))))
        {
            p.Open(place);p.DeclineThenAccept();p.Steps(115);
            foreach(var frame in new[]{p.Guest,p.Author})
                Test(V.Distance(frame.Sim.Actors.Single(x=>x.Kind==Kind.Otter).At,place)<.5f &&
                    p.Gift!.Triggered,"diversion for both");
        }
    }
}
