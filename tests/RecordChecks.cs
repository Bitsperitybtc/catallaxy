using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void FindFlock()
    {
        using var c=new Camp();
        var key=Identity();
        var egg=Province.Stop(Site.Quarry);
        var p=c.Add(Kind.Liora,egg.At,key);
        var w=c.World;
        c.Act(p,Verb.Visit,egg.Preview);
        Test(p.Data.StarBegin==0,"no stars before fog");
        c.Act(p,Verb.Title,index:(int)Feat.Trail);
        Test(p.Data.Title==Feat.None,"cannot self-award on request");
        c.Steps(7232-w.Time);
        Test(Distinctions.Mist(w.Time),"mist over the ridge");
        int seed=w.Time;
        for(int t=7231;t<10950;t++)
        for(int i=0;i<3;i++)
        {
            var at=Distinctions.Star(i,t);
            if(!Province.Open(at))throw new Exception($"Missing path for star {i} at {at}");
        }
        void Follow()
        {
            c.Act(p,Verb.Visit,egg.Preview);
            Test(p.Data.StarBegin>0 && p.Data.Stars()==0,"start tracking");
            p.Data.VeilUntil=w.Time+6000;
            for(int i=0;i<1500 && p.Data.StarBegin>0;i++)
            {
                var next=Distinctions.Star(p.Data.Stars(),w.Time);
                c.Act(p,move:next-p.Body.At);
                Test(p.Body.NoticeScale==1 && p.Body.TravelBoost==1,"no aid on stellar clock");
            }
            Test(p.Data.StarBegin==0 && p.Data.Best(Feat.Trail)>0,"follow the stars on foot");
        }
        Follow();
        Test(p.Data.Bestiary[Kind.Ram] is {Seen:1,Kills:0},"recognise the peaceful variant");
        var best=p.Data.Best(Feat.Trail);
        while(V.Distance(p.Body.At,egg.At)>1.67f && w.Time<9800)c.Act(p,move:egg.At-p.Body.At);
        Follow();
        Test(p.Data.Best(Feat.Trail)<=best && p.Data.Records["Siege-Sternensucher"]==2,"repeatable and fastest");
        c.Act(p,Verb.Title,index:(int)Feat.Trail);
        Test(Wire.Inspect(w,p).People.Players[0].Title==Feat.Trail,"visible title");
        var restored=new Realm(c.Record).Enter(key,"Liora",Kind.Liora).Data;
        Test(restored.Title==Feat.Trail && restored.Best(Feat.Trail)==p.Data.Best(Feat.Trail),"title survives restart");
        Console.WriteLine($"STARS t={seed}..{w.Time} {restored.Success(Feat.Trail)} title={restored.Title}");
        c.Act(p,Verb.Title,index:0);
        Test(p.Data.Title==Feat.None,"title optional");
        c.Steps(10946-w.Time);
        p.Body.At=egg.At;c.Act(p,Verb.Visit,egg.Preview);
        c.Steps(7);
        Test(p.Data.StarBegin==0 && p.Data.Records["Siege-Sternensucher"]==2,"ends with fog");
    }

    static void Gatekeepers()
    {
        using var c=new Camp();
        var p=c.Add(Kind.Kael,Province.OnRoad(570));var d=p.Data;
        void Duel(bool hit=false,bool together=false)
        {
            var beast=c.World.PlaceBeast(Kind.Cairn,p.Body.At+V.UnitX*2,true);
            if(hit)c.World.Sim.Hit(beast,p.Body,1);
            if(together)
            {
                var other=c.Add(Kind.Iven,p.Body.At);
                c.World.Sim.Hit(other.Body,beast,1);
            }
            beast.Hp=1;beast.LastHit=c.World.Time; // A wounded sparring target, not a resting guardian.
            c.World.Submit(p,new(new(default,beast.At,Attack:true,Number:p.Ack+1,Selected:beast.Id)));
            c.Steps(54);
            Test(!beast.Alive,"guardian defeated");
        }
        Duel();Duel();
        Test(d.Streak==2,"two clean");
        Duel(true);
        Test(d.Streak==0,"unblocked hit resets streak");
        Duel();Duel(false,true);
        Test(d.Streak==0,"shared kill resets streak");
        for(int i=0;i<5;i++)Duel();
        Test(d.Streak==0 && d.Best(Feat.Mason)>0,"five guardians");
        Console.WriteLine($"MASON {d.Success(Feat.Mason)}");
    }
    static void DismissBeforeTrip()
    {
        using var c=new Camp();
        c.World.GuideSolo=true;
        var p=c.Add(Kind.Liora,Province.Place(Stone.Town).At);
        Test(c.World.Follower(p) is {Online:true},"guide present");
        c.Act(p,Verb.Helper,index:-1);
        c.Steps(3);
        Test(c.World.Follower(p) is {Online:false},"guide waiting");
        c.Steps(7240-c.World.Time);
        var egg=Province.Stop(Site.Quarry);
        p.Body.At=egg.At;
        c.Act(p,Verb.Visit,egg.Preview);
        Test(p.Data.StarBegin>0,"dismissed guides do not block solo goals");
    }
    public static void Records()
    {
        int initial=checks;
        FindFlock();Gatekeepers();DismissBeforeTrip();
        Console.WriteLine($"OK  {checks-initial} expedition goals");
    }
}
