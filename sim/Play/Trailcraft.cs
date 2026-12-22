#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public readonly record struct Sighting(Kind Animal,V At);

public sealed partial class Province
{
    // Path junctions, bridges, camps and trailheads in order along the road.
    public static ReadOnlySpan<int> Forks=>[36,52,68,85,110,124,145,171,199,227,253,274,290,
        322,347,370,391,417,442,470,484,516,538,564,597,630,659,688,705,732,762,788,815,844,
        867,895,927,961,986,1020,1051,1081,1106,1132,1142];
    public static V? NextFork(V from,V aim)
    {
        int dir=aim.X<from.X?-1:1;
        V? choice=null;
        foreach(int x in Forks)
        {
            float ahead=(x-from.X)*dir;
            if(ahead<7 || ahead>55)continue;
            var at=OnRoad(x);
            if(Open(at) && (choice==null || (choice.Value.X-x)*dir>0))choice=at;
        }
        return choice;
    }
}

public sealed partial class Realm
{
    public const int ScoutFlight=135,ScoutWatch=1200,StudyLength=720;
    public static bool Trackable(Kind animal)=>animal is >=Kind.Moss and <=Kind.Ram or Kind.Willow or Kind.Matriarch || ValeHunts.Local(animal);
    bool Unoccupied(Unit v)=>v.Alive && Trackable(v.Kind) && v.Target<0 && !v.InCombat(Time) &&
        v.DecoyEnd<=Time && v.Action.Ready && (v.Invisible<=Time || v.Revealed>Time);
    bool ValidPrey(Unit caller,Unit v,Service kind)=>Unoccupied(v) && Sim.Sight(caller,v) &&
        (kind==Service.Lure?v.Wild && V.DistanceSquared(v.At,caller.At)<=13*13 && !Province.Refuge(caller.At):
        V.DistanceSquared(v.At,caller.At)<=19*19);

    bool TrailChoice(Player p,Request r,Service kind,ref V goal,ref int target)
    {
        V here=p.Body.At;
        if(Province.Zone(here) is Region.Keep or Region.Foundry)
        {p.Say(Time,"Diese Hilfe ist für die offene Provinz gedacht");return false;}
        switch(kind)
        {
            case Service.Hunt:
                if(r.Id<0 || r.Id>255 || !Trackable((Kind)r.Id) ||
                   !p.Data.Bestiary.TryGetValue((Kind)r.Id,out var entry) || entry.Seen<=0)
                {p.Say(Time,"Erst eine Tierart in der Provinz entdecken");return false;}
                var prey=Fauna.Where(v=>v.Kind==(Kind)r.Id && Unoccupied(v)).MinBy(v=>V.DistanceSquared(v.At,here));
                if(prey==null){p.Say(Time,"Im Augenblick keine frische Fährte dieser Art");return false;}
                target=prey.Id;goal=prey.At;return true;
            case Service.Lure:case Service.Study:
                var animal=Fauna.Where(v=>ValidPrey(p.Body,v,kind)).MinBy(v=>V.DistanceSquared(v.At,r.Aim));
                if(animal==null || V.DistanceSquared(animal.At,r.Aim)>2.35f*2.35f)
                {
                    p.Say(Time,kind==Service.Lure?"Außerhalb der Rast ein freies normales Tier wählen  ·  13 m":
                        "Ein ungestörtes Tier in Sichtweite wählen  ·  19 m");
                    return false;
                }
                target=animal.Id;goal=animal.At;
                if(kind==Service.Study)return true;
                goal=Battle.Limit(here,animal.At,2.4f);
                if(CanApproach(animal,p.Body,goal))return true;
                p.Say(Time,"Die Rufbahn zum Tier ist versperrt");return false;
            case Service.Rebuild:
                if(WorkshopHere(here))return true;
                p.Say(Time,"Eine sichere Rastfläche außerhalb der Ortschaft suchen");return false;
            case Service.Explore:
                if(Province.NextFork(here,r.Aim) is V fork){goal=fork;return true;}
                p.Say(Time,"In dieser Richtung ist kein Abzweig mehr in Reichweite");return false;
            case Service.Brew:return true;
        }
        return false;
    }

    bool TrailOffer(Player p,Offer o)
    {
        switch(o.Kind)
        {
            case Service.Hunt:case Service.Lure:case Service.Study:
                if(!Sim.Live(o.Target,out var animal) || !Unoccupied(animal))return false;
                o.Animal=animal.Kind;
                if(o.Kind==Service.Hunt)return true;
                if(!ValidPrey(p.Body,animal,o.Kind))return false;
                return o.Kind==Service.Study || CanApproach(animal,p.Body,o.Goal);
            case Service.Brew:case Service.Explore:return true;
            case Service.Rebuild:return WorkshopHere(o.At);
        }
        return false;
    }

    bool AcceptTrail(Player p,Request r,Offer o)
    {
        switch(o.Kind)
        {
            case Service.Hunt:
                if(!Sim.Live(o.Target,out var prey) || !Unoccupied(prey))
                {p.Say(Time,"Die Spur ist schon kalt");return false;}
                p.RouteEnd=Time+7200;p.Route=prey.At;p.Quarry=prey.Id;
                p.Say(Time,"Folge den Pfotenabdrücken   ·   "+prey.Name);return true;
            case Service.Lure:
                if(!Players.TryGetValue(o.Owner,out var owner) || !Peace(owner) ||
                   V.DistanceSquared(owner.Body.At,o.At)>2.25f || !Sim.Live(o.Target,out var animal) ||
                   !ValidPrey(owner.Body,animal,o.Kind) || !CanApproach(animal,owner.Body,o.Goal) ||
                   !ClearRun(animal,o.Goal,o.Owner,p.Body.Id))
                {p.Say(Time,"Ruf abgebrochen   ·   Tier, Jägerin und Rufbahn müssen frei sein");return false;}
                animal.LureOwner=o.Owner;animal.LureGuest=p.Body.Id;
                animal.Decoy=o.Goal;animal.DecoyEnd=Time+234;
                o.End=animal.DecoyEnd;o.Triggered=true;o.Activated=Time;
                Sim.Emit(Spark.Ping,owner.Body,animal.At);
                owner.Say(Time,"Lockruf   ·   Bleib an der Rufstelle");
                p.Say(Time,animal.Name+" folgt dem Ruf zu "+o.Name);return true;
            case Service.Study:
                if(!Sim.Live(o.Target,out var specimen) || !ValidPrey(p.Body,specimen,o.Kind))
                {p.Say(Time,"Keine freie Sicht mehr auf das ruhende Tier");return false;}
                o.Triggered=true;o.Activated=Time;o.End=Time+StudyLength;
                p.Say(Time,"Wildkunde   ·   Achte auf den Beginn der Bewegung");return true;
            case Service.Brew:
                if(r.Index is not (0 or 1))return false;
                EndBoost(p);
                p.Data.BrewUntil=Time+36000;p.Data.Surefoot=r.Index==1;
                p.Say(Time,p.Data.Surefoot?"Sicherer Tritt   ·   Furten und Geröll":"Wegzehrung   ·   15 % schneller auf Wegen");
                return true;
            case Service.Rebuild:
                var kit=r.Build;
                if(!WorkshopHere(o.At) || !WorkshopHere(p.Body.At) || !Terrain.Visible(o.At,p.Body.At))
                {p.Say(Time,"Die Werkstatt ist nicht mehr sicher");return false;}
                if(kit==p.Data.Build || !(p.Data.Sheeted?p.Data.Fits(kit):kit.Valid(p.Data.Budget,p.Data.Learned)) || !p.Data.Pages.Contains(kit))
                {p.Say(Time,"Wähle ein anderes gespeichertes Talentblatt");return false;}
                EquipPage(p,kit);
                p.Say(Time,"Ausbildung gewechselt   ·   "+FieldNotes.Summary(p.Body.Kind,kit));return true;
            case Service.Explore:
                o.Triggered=true;o.Activated=Time;o.End=Time+ScoutFlight+ScoutWatch;
                p.Say(Time,"Spähkäfer unterwegs   ·   Am Gerät bleiben");return true;
        }
        return false;
    }

    void TrailStep(Offer o)
    {
        if(o.Kind==Service.Explore && o.Triggered && Time>=o.Activated+ScoutFlight &&
           (Time-o.Activated-ScoutFlight)%15==0)
        {
            var scan=o.Sightings??=[];
            scan.Clear();
            foreach(var v in Fauna)
            {
                if(!v.Alive || !Trackable(v.Kind) || v.Invisible>Time && v.Revealed<=Time ||
                   V.DistanceSquared(o.Goal,v.At)>15*15 || !Terrain.Visible(o.Goal,v.At))continue;
                scan.Add(new(v.Kind,v.At));
            }
        }
        if(o.Kind is not (Service.Hunt or Service.Lure or Service.Study))return;
        if(o.Triggered)
        {
            if(o.Kind==Service.Lure && (!Sim.Live(o.Target,out var lured) || lured.LureOwner!=o.Owner))o.End=Time;
            return;
        }
        if(!Sim.Live(o.Target,out var tracked) || !Unoccupied(tracked))o.End=Time;
    }
    void CheckTrail(Player p)
    {
        var u=p.Body;
        if(p.Quarry<0 && p.RouteEnd>Time && V.DistanceSquared(u.At,p.Route)<2.25f)p.RouteEnd=0;
        if(p.Quarry>=0)
        {
            if(p.RouteEnd>Time && Sim.Live(p.Quarry,out var animal) && Unoccupied(animal))p.Route=animal.At;
            else {p.RouteEnd=0;p.Quarry=-1;}
        }
        if(!u.Alive || u.InCombat(Time) || (p.EscortEnd>Time || p.Data.BrewUntil>Time || p.Wind!=0) &&
           Fauna.Any(v=>v.Alive && v.Target==u.Id))EndBoost(p);
    }

    // Only the named animal follows. Any third party entering the lane,
    // a departing caller or a lost line of sight sends it quietly home.
    bool CanApproach(Unit v,Unit owner,V goal)=>!Province.Refuge(goal) && Province.Open(goal) &&
        V.DistanceSquared(v.Home,goal)<144 && V.DistanceSquared(owner.At,v.Home)<13.8f*13.8f &&
        Terrain.Visible(v.At,goal) && V.DistanceSquared(Terrain.Path(v,v.At,goal),goal)<.04f;
    bool ClearRun(Unit v,V goal,int owner,int guest)
    {
        foreach(var other in Players.Values)
            if(other.Online && !other.Bot && !other.InBattle && other.Body.Alive &&
                other.Body.Id!=owner && other.Body.Id!=guest &&
                Battle.LineDistance(other.Body.At,v.At,goal)<Species.Get(v.Kind).Notice+1.24f)return false;
        return true;
    }
    void RecallUnsafeLures()
    {
        foreach(var v in Fauna)
        {
            if(v.LureOwner<0)continue;
            if(v.InCombat(Time) || v.Target>=0 || !v.Alive)
            {v.LureOwner=v.LureGuest=-1;v.DecoyEnd=0;continue;}
            if(v.DecoyEnd>Time+1 && Players.TryGetValue(v.LureOwner,out var owner) && Peace(owner) &&
               V.DistanceSquared(owner.Body.At,v.Decoy)<4*4 && !Province.Refuge(owner.Body.At) &&
               Terrain.Visible(v.At,owner.Body.At) && ClearRun(v,owner.Body.At,v.LureOwner,v.LureGuest))continue;
            v.LureOwner=v.LureGuest=-1;
            v.Decoy=v.Home;v.DecoyEnd=Time+30+(int)(V.Distance(v.At,v.Home)*Battle.Hz/v.Speed);
        }
    }

    bool WorkshopHere(V spot)
    {
        if(!CampHere(spot))return false;
        foreach(var v in Fauna)
            if(v.Alive && Trackable(v.Kind) && V.Distance(spot,v.At)<Species.Get(v.Kind).Notice+1.56f)return false;
        return true;
    }
    void EquipPage(Player p,Loadout kit)
    {
        var d=p.Data;
        if(d.Build!=kit && (d.Sheeted?d.Fits(d.Build) && Sheet.Spent(d.Build)>0:d.Build.Valid(d.Budget,d.Learned) && d.Build.Points>0))
        {
            d.Pages.Remove(d.Build);
            d.Pages.Remove(kit);
            d.Pages.Insert(0,d.Build);
            if(d.Pages.Count>3)d.Pages.RemoveRange(3,d.Pages.Count-3);
        }
        Battle.Rearrange(p.Body,kit);d.Build=kit;p.Body.Queue=null;Dirty=true;
    }
    void EndBoost(Player p)
    {
        p.EscortEnd=0;p.Wind=0;
        if(p.Data.BrewUntil!=0){p.Data.BrewUntil=0;Dirty=true;}
    }
    void TravelAids(Player p,bool allowed)
    {
        var u=p.Body;
        if(!allowed || u.Input.Attack || u.Input.Cast!=Slot.None || u.Input.Drawing || !u.Action.Ready || u.InCombat(Time))
        {u.TravelBoost=1;return;}
        if(p.Data.BrewUntil<=Time || p.Data.VeilUntil>Time)return;
        if(p.Data.Surefoot)u.Stride=1;
        else if(Province.Pathway(u.At))u.TravelBoost=MathF.Max(u.TravelBoost,1.15f);
    }
}
