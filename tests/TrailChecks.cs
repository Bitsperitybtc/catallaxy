#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void CallTest(int caseId)
    {
        using var c=new Camp();
        var fen=c.Add(Kind.Fenna,verge);
        var novice=c.Add(Kind.Tamo,verge+V.UnitY*1.6f);
        var w=c.World;
        var otter=w.PlaceBeast(Kind.Otter,verge+new V(11,0));
        var moth=w.PlaceBeast(Kind.Otter,verge+new V(12,-2));
        var bull=w.PlaceBeast(Kind.Matriarch,verge+new V(2,12),true);
        c.Act(fen,Verb.Service,index:1,aim:bull.At);
        Test(fen.Casting==null,"elites excluded");
        c.Act(fen,Verb.Service,index:1,aim:otter.At+new V(3,0));
        Test(fen.Casting==null,"manual selection");
        var lure=c.Cast(fen,1,otter.At);
        c.Act(novice,Verb.Inspect,lure.Id);
        if(caseId==0)otter.Target=novice.Body.Id;
        var traveler=c.Add(Kind.Kael,verge+new V(caseId==1?4:-15,0));
        c.Act(novice,Verb.Accept,lure.Id);
        if(caseId<2)
        {
            Test(!lure.Triggered && otter.LureOwner<0,"blocked by new fight or stranger");
            return;
        }
        Test(lure.Triggered && otter.LureGuest==novice.Body.Id && otter.LureOwner==fen.Body.Id,"two consenting partners");
        c.Steps(50);
        Test(otter.At.X<verge.X+9 && otter.Target<0 && moth.At==moth.Home,"exactly one approaches");
        if(caseId==2)traveler.Body.At=verge+new V(3,-2);
        else if(caseId==3)w.Leave(fen);
        else if(caseId==4)fen.Body.At=verge-new V(9,0);
        else if(caseId==5)fen.Body.At=verge+new V(10,8);
        if(caseId<6)
        {
            c.Steps(190);
            Test(otter.LureOwner==-1 && otter.Target<0 && !traveler.Body.InCombat(w.Time) &&
                V.Distance(otter.At,otter.Home)<.15f,"return without aggro on interruption "+caseId);
        }
        else
        {
            int steps=0;
            while(steps++<167 && otter.Target<0)c.Steps();
            Test(otter.Target==fen.Body.Id && moth.Target<0 && V.Distance(fen.Body.At,otter.At)<2.8f &&
                !novice.Body.InCombat(w.Time) && !traveler.Body.InCombat(w.Time),"only the caller targeted");
            Console.WriteLine($"LURE within {V.Distance(otter.At,verge):0.00} m after {steps+49} ticks · second {V.Distance(moth.At,moth.Home):0.00} m displaced");
        }
    }

    static void QuarryTrail()
    {
        using var c=new Camp();
        var w=c.World;
        var fen=c.Add(Kind.Fenna,verge);
        var traveler=c.Add(Kind.Tamo,verge+V.UnitY);
        var nearby=w.PlaceBeast(Kind.Otter,Province.OnRoad(112),true);
        var other=w.PlaceBeast(Kind.Otter,Province.OnRoad(146),true);
        var closest=w.PlaceBeast(Kind.Otter,verge+new V(6,0),true);closest.Contact=w.Time;
        c.Act(fen,Verb.Service,(int)Kind.Otter);
        Test(fen.Casting==null,"species unfamiliar");
        fen.Data.Bestiary[Kind.Otter]=new(){Seen=1};
        c.Act(fen,Verb.Service,(int)Kind.Otter+256);
        Test(fen.Casting==null,"no alias outside enum range");
        nearby.Patrol=new V(2,0);
        var trail=c.Cast(fen,0,id:(int)Kind.Otter);
        Test(trail.Target==nearby.Id && trail.Animal==Kind.Otter,"nearest unengaged animal");
        c.Take(traveler,trail);
        var begin=traveler.Route;
        c.Steps(120);
        Test(traveler.Route==nearby.At && begin!=traveler.Route,"track a patrol");
        nearby.Hp=0;nearby.LostAt=w.Time;c.Steps();
        Test(traveler.RouteEnd==0 && !w.Offers.Contains(trail) && other.Alive,"trail stops when still other animals alive");
        var willow=w.PlaceBeast(Kind.Willow,verge+new V(3,12),true);
        var demo=c.Cast(fen,2,willow.At);c.Take(traveler,demo);
        Test(demo.Triggered && demo.Animal==Kind.Willow && demo.End==w.Time+720,"study duration");
        c.Steps(721);
        Test(willow.Action.Ready && willow.Target<0 && traveler.Body.Hp==traveler.Body.MaxHp && !w.Offers.Contains(demo),
            "demonstration cannot deal damage");
    }
    static void Beetle()
    {
        using var c=new Camp();
        var w=c.World;
        var t=c.Add(Kind.Tamo,verge);var other=c.Add(Kind.Sera,verge+V.UnitY);
        var at=Province.OnRoad(110);
        Test(Province.NextFork(verge,verge-V.UnitX)==Province.OnRoad(85) &&
            Province.NextFork(verge,verge+V.UnitX)==at,"choice in either direction");
        Test(Province.NextFork(Province.OnRoad(1160),new(1173,0))==null,"no gate past the last fork");
        var root=w.PlaceBeast(Kind.Root,at+new V(8,3),true);root.Burrow=true;
        var ram=w.PlaceBeast(Kind.Ram,at+new V(10,6),true);
        w.PlaceBeast(Kind.Otter,at+new V(26,0),true);
        var scan=c.Cast(t,2,verge+V.UnitX);
        Test(scan.Goal==at && scan.Sightings==null,"unlaunched");
        c.Take(other,scan);
        c.Steps(Realm.ScoutFlight-1);
        Test(scan.Sightings==null,"no instant sight");
        c.Steps();
        Test(scan.Sightings?.Single().Animal==Kind.Ram,"exclude hidden and far");
        root.Revealed=w.Time+50;
        ram.Hp=0;ram.LostAt=w.Time;c.Steps(15);
        Test(scan.Sightings?.Single().Animal==Kind.Root,"reveal visible, dead leave");
        c.Steps(61);
        Test(scan.Sightings?.Count==0 && other.Data.Bestiary.Count==0 && t.Data.Bestiary.Count==0,"empty report without XP");
        c.Steps(Realm.ScoutWatch);
        Test(!w.Offers.Contains(scan),"end of watch");
    }
    static void Pages()
    {
        using var c=new Camp();
        var w=c.World;
        var owner=c.Add(Kind.Tamo,verge);
        var id=Identity();var ally=c.Add(Kind.Kael,V.Zero,id);
        var d=ally.Data;
        void Learn(Loadout kit)
        {
            w.Submit(ally,new(new(default,default,Number:ally.Ack+1),new(Verb.Build,Build:kit)));c.Steps();
        }
        var a=Loadout.Template(0);var b=Loadout.Template(1);var custom=new Loadout(3,3,1,1,3);
        Learn(a);Learn(b);Learn(custom);Learn(custom);
        Test(d.Pages.SequenceEqual(new[]{b,a}),"history excludes current, duplicates and starter");
        ally.Body.At=verge+V.UnitY;
        Learn(a);Test(d.Build==custom,"cannot swap alone");
        var bench=c.Cast(owner,1);
        void Change(Loadout kit)
        {
            c.Act(ally,Verb.Inspect,bench.Id);
            w.Submit(ally,new(new(default,default,Number:ally.Ack+1),new(Verb.Accept,bench.Id,Build:kit)));c.Steps();
        }
        Change(Loadout.Template(2));Test(d.Build==custom,"cannot use unsaved template");
        Change(a with {A=7});Test(d.Build==custom,"invalid page");
        d.Learned=3;
        Change(b);Test(d.Build==custom && d.Learned==3,"cannot gain unknown ability");
        d.Learned=63;
        var danger=w.PlaceBeast(Kind.Cairn,verge+new V(7,0),true);
        Change(a);Test(d.Build==custom,"unsafe area");
        danger.Hidden=true;
        ally.Body.Contact=w.Time;
        Change(a);Test(d.Build==custom,"hostility");
        c.Steps(300);
        ally.Body.Timers[(int)Slot.F]=884;ally.Body.Timers[(int)Slot.R]=872;
        var versus=d.Versus;
        Change(b);
        Test(d.Build==b && ally.Body.Build==b && d.Pages.SequenceEqual(new[]{custom,a}) &&
             d.Versus==versus && ally.Body.Timers[(int)Slot.F]==884 && ally.Body.Timers[(int)Slot.R]==872,"PvE only");
        w.Leave(ally);w.Save();var again=new Realm(c.Record);
        var back=again.Enter(id,"Kael",Kind.Kael);
        Test(back.Data.Pages.SequenceEqual(new[]{custom,a}) && back.Data.Build==b && back.Body.Timers[(int)Slot.F]==884,"switch persisted");
        back.Body.At=V.Zero;
        for(int i=0;i<6;i++)
        {
            var next=new Loadout(2,2,3,(byte)i,(byte)((i+1)%6));
            again.Submit(back,new(new(default,default,Number:i+1),new(Verb.Build,Build:next)));again.Step();
        }
        Test(back.Data.Pages.Count==3 && back.Data.Pages.Distinct().Count()==3 && back.Data.Pages[0].First==4,"bounded and ordered");
    }
static int RunAcross(float start,float end,int style,float side=0)
    {
        using var c=new Camp();
        V place=Province.OnRoad(start,side);
        var cook=c.Add(Kind.Tamo,place-V.UnitY);
        var client=c.Add(Kind.Kael,place);
        var pot=c.Cast(cook,0);
        if(style>=0)c.Take(client,pot,style);
        else {c.Act(client,Verb.Inspect,pot.Id);c.Act(client,Verb.Decline);}
        int count=0;
        while(client.Body.At.X<end && count++<4000)
        {
            V next=Province.OnRoad(client.Body.At.X+.63f,side);
            c.Act(client,move:V.Normalize(next-client.Body.At));
        }
        Test(count<4000,"existing road walkable");
        return count;
    }
    static void Kettle()
    {
        foreach(var (name,start,finish,side) in new (string,float,float,float)[]{
            ("Road",209,252,0),("Grass",209,252,6),("Ford",356,373,0),("Scree",667,735,0)})
        {
            int raw=RunAcross(start,finish,-1,side),road=RunAcross(start,finish,0,side),rock=RunAcross(start,finish,1,side);
            Console.WriteLine($"KETTLE {name,-6} x={start}..{finish} 60Hz base={raw} road={road} surefoot={rock}");
            Test(name switch {
                "Road"=>road<raw*.88f && rock==raw,
                "Grass"=>road==raw && rock==raw,
                _=>rock<road && road<raw
            },"one aid for "+name);
        }
        using var c=new Camp();
        var w=c.World;
        var id=Identity();var at=Province.OnRoad(221);
        var cook=c.Add(Kind.Tamo,at);
        var p=c.Add(Kind.Kael,at+V.UnitY,id);
        var pot=c.Cast(cook,0);
        c.Take(p,pot,2);Test(p.Data.BrewUntil==0,"choice required");
        p.EscortEnd=w.Time+555;p.Escort=cook.Body.Id;p.Wind=651;
        c.Take(p,pot);int end=p.Data.BrewUntil;
        c.Steps(30);Test(p.Body.TravelBoost==1.15f && p.EscortEnd==0 && p.Wind==0 && end==w.Time+35970,"one boost for ten minutes");
        w.Leave(p);w.Save();var again=new Realm(c.Record);
        var back=again.Enter(id,"Kael",Kind.Kael);again.Step();
        Test(back.Data.BrewUntil==end && back.Body.TravelBoost==1.15f,"timer persists");
        back.Data.StreakStart=again.Time;again.Step();
        Test(back.Body.TravelBoost==1,"pause in trial");
        back.Data.StreakStart=0;again.Step();
        Test(back.Body.TravelBoost==1.15f && back.Data.BrewUntil==end,"resume with same timer");
        var hostile=again.PlaceBeast(Kind.Otter,at+V.UnitX*4);
        for(int i=0;i<8;i++)again.Step();
        Test(hostile.Target==back.Body.Id && back.Body.TravelBoost==1 && back.Data.BrewUntil==0,"contact before first impact");
        var q=c.Add(Kind.Orren,at);
        c.Take(q,pot);c.Act(q,Verb.DropEffect,index:3);c.Steps(4);
        Test(q.Body.TravelBoost==1 && q.Data.BrewUntil==0,"removable");
        c.Take(q,pot);
        w.Submit(q,new(new(V.UnitX,at+V.UnitX,Slot.Q,Number:q.Ack+1)));w.Step();
        Test(q.Body.TravelBoost==1,"no benefit on first attack");
    }
    public static void Trailcraft()
    {
        int initial=checks;
        for(int i=0;i<=6;i++)CallTest(i);
        QuarryTrail();Beetle();Pages();Kettle();
        Console.WriteLine($"OK  {checks-initial} trailcraft checks");
    }
}
