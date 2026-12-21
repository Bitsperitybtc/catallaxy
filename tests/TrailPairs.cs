#nullable enable
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void TrailPairs()
    {
        V den=verge+new V(10,0);
        using(var p=new RoutePair(Service.Hunt,verge,setup:w=>{
            w.Data.Heroes.Values.Single(d=>d.Kind==Kind.Fenna).Bestiary[Kind.Moth]=new(){Seen=1};
            w.PlaceBeast(Kind.Moth,Province.OnRoad(230));
            w.PlaceBeast(Kind.Moth,Province.OnRoad(194));
        }))
        {
            p.Open(id:(int)Kind.Moth);p.DeclineThenAccept();
            Test(p.Guest.You.RouteEnd>p.Guest.Sim.Now && p.Guest.You.Route==Province.OnRoad(194) &&
                p.Author.You.RouteEnd==0 && !p.Guest.You.Data.Bestiary.ContainsKey(Kind.Moth),"known only to guide");
        }
        using(var p=new RoutePair(Service.Lure,verge,setup:w=>{
            w.PlaceBeast(Kind.Otter,den);w.PlaceBeast(Kind.Otter,den+new V(1,1));
        }))
        {
            p.Open(den);p.DeclineThenAccept();
            Test(p.Gift!.Triggered,"lure agreed");
            p.WaitFor(()=>p.Guest.Sim.Actors.Any(v=>v.Kind==Kind.Otter && v.Target==p.Author.Me.Id),"otter at Fenna before lynx engagement");
            foreach(var scene in new[]{p.Guest,p.Author})
                Test(scene.Sim.Actors.Count(v=>v.Kind==Kind.Otter && v.Target==p.Author.Me.Id &&
                    V.Distance(v.At,verge)<3)==1 && scene.Sim.Actors.Any(v=>v.Kind==Kind.Otter && v.Target<0),"one follows");
        }
        using(var p=new RoutePair(Service.Study,verge,setup:w=>w.PlaceBeast(Kind.Willow,den)))
        {
            p.Open(den);p.DeclineThenAccept();p.Steps(96);
            foreach(var scene in new[]{p.Guest,p.Author})
                Test(scene.People.Offers.Any(o=>o.Kind==Service.Study && o.Triggered && o.Animal==Kind.Willow &&
                    o.Activated>0) && !scene.Me.InCombat(scene.Sim.Now),"both see demonstration");
        }
        foreach(bool rough in new[]{false,true})
        using(var p=new RoutePair(Service.Brew,Province.OnRoad(rough?714:203),new V(0,.68f)))
        {
            p.Open();p.DeclineThenAccept(rough?1:0);p.Command(false,default,V.UnitX);p.Steps(9);
            Test(p.Guest.You.Data.BrewUntil>p.Guest.Sim.Now && p.Author.You.Data.BrewUntil==0 &&
                (rough?p.Guest.Me.Stride==1 && p.Author.Me.Stride<.7f:p.Guest.Me.TravelBoost==1.15f),"travelling aid");
            p.Command(false,new(Verb.DropEffect,Index:3));p.Steps(6);
            Test(p.Guest.Me.TravelBoost==1 && p.Guest.Me.Stride==p.Author.Me.Stride,"return to regular pace");
        }
        var kit=Loadout.Template(2);
        using(var p=new RoutePair(Service.Rebuild,verge,setup:w=>{
            var d=w.Data.Heroes.Values.Single(x=>x.Kind==Kind.Kael);
            d.Experience=720;d.Learned=63;d.Build=Loadout.Template(1);d.Pages.Add(kit);d.Timers[(int)Slot.R]=987;
        }))
        {
            p.Open();p.DeclineThenAccept(build:kit);p.Steps(6);
            Test(p.Guest.Me.Build==kit && p.Guest.Me.Timers[(int)Slot.R]==987 && p.Guest.You.Data.Pages.Single()==Loadout.Template(1)
                && p.Author.Sim.At(p.Guest.Me.Id)!.Build==kit,"saved page public, timers retained");
        }
        using(var p=new RoutePair(Service.Explore,verge,setup:w=>{
            w.PlaceBeast(Kind.Root,Province.OnRoad(113,6)).Burrow=true;
            w.PlaceBeast(Kind.Stag,Province.OnRoad(112,3));
        }))
        {
            p.Open();p.DeclineThenAccept();p.Steps(Realm.ScoutFlight+18);
            foreach(var scene in new[]{p.Guest,p.Author})
                Test(scene.People.Offers.Single().Sightings?.Single().Animal==Kind.Stag &&
                    !scene.You.Data.Bestiary.ContainsKey(Kind.Stag),"beetle shares only sightings");
        }
    }
}
