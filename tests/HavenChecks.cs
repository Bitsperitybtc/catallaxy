#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static readonly V verge=new(92,5);
    static void CampBed(string situation)
    {
        using var c=new Camp();
        var w=c.World;
        var o=c.Add(Kind.Orren,verge);
        var key=Identity();
        var p=c.Add(Kind.Liora,verge+V.UnitY,key);
        var tent=c.Cast(o,0);
        c.Take(p,tent);
        Test(p.Tent==tent.Id && p.Data.Home==Stone.Town,"bed consent");
        p.Body.At=verge+V.UnitX*18;
        var beast=w.PlaceBeast(Kind.Root,p.Body.At+V.UnitX,true);
        Test(w.Sim.Hit(beast,p.Body,9999),"fatal");
        c.Steps(8);
        if(situation=="restart")
        {
            w.Save();var fresh=new Realm(c.Record);
            var traveler=fresh.Enter(key,"Liora",Kind.Liora);
            Test(traveler.Tent==0 && fresh.Offers.Count==0 && !traveler.Body.Alive,"restart discards temporary camp");
            return;
        }
        if(situation=="blocked")w.PlaceBeast(Kind.Moss,tent.At+V.UnitY,true);
        if(situation=="expired")tent.End=w.Time+1;
        if(situation=="replaced"){c.Steps(431);c.Cast(o,0);}
        c.Act(p,Verb.Respawn,tent.Id,2);
        if(situation=="safe")
        {
            Test(p.Tent==0 && p.Body.At==verge && p.Data.Home==Stone.Town,"one temporary bed");
            c.Steps(309);c.Take(p,tent);Test(p.Tent==0,"no second visit on same bed");
            p.Body.Hp=0;c.Act(p,Verb.Respawn,tent.Id,2);Test(!p.Body.Alive,"bed spent");
        }
        else Test(!p.Body.Alive,"unsafe bed "+situation);
        c.Act(p,Verb.Respawn);Test(p.Body.At==Province.Place(Stone.Town).At,"regular return");
        Console.WriteLine($"CAMP {situation} temporary={(situation=="safe"?1:0)} fallback=true skipped={(situation=="safe"?verge.X:0)} m");
    }

    static void Walking(bool quiet,bool rest)
    {
        using var c=new Camp();
        var w=c.World;
        var o=c.Add(rest?Kind.Orren:Kind.Nyra,verge);
        var p=c.Add(Kind.Kael,verge+V.UnitY);
        var offer=c.Cast(o,rest?1:0);
        if(quiet)c.Take(p,offer);else c.Steps(2);
        o.Body.At=verge-V.UnitX*10;
        var guard=w.PlaceBeast(Kind.Moss,p.Body.At+V.UnitX*3.76f);
        guard.Patrol=new(0,1.3f);
        c.Steps(16);
        Console.WriteLine($"WATCH quiet={quiet} rest={rest} t={w.Time} target={guard.Target} visible radius={p.Body.NoticeScale*5.1f:0.00} pace={p.Body.Pace(w.Time):0.00}");
        Test((guard.Target<0)==quiet,"ordinary patrol detection");
        if(!quiet)return;
        if(rest)
        {
            Test(p.Shelter==offer.Id && p.Gesture==Gesture.Sit,"rests");
            c.Act(p,move:-V.UnitY);c.Steps(6);
            Test(p.Shelter==0 && guard.Target==p.Body.Id,"regular detection on standing");
        }
        else
        {
            Test(p.Body.Pace(w.Time)<4 && !p.Body.Split,"trade mobility for stealth");
            c.Act(p,Verb.DropEffect);c.Steps(6);
            Test(guard.Target==p.Body.Id && p.Data.VeilUntil==0,"loud footsteps");
        }
    }
    static void Retreat()
    {
        using var c=new Camp();
        var w=c.World;
        var o=c.Add(Kind.Orren,verge);
        var a=c.Add(Kind.Nyra,verge+V.UnitY);
        var go=c.Cast(o,2);
        Test(go.Goal==Province.Place(Stone.Meadow).At,"nearest refuge");
        c.Take(a,go);
        Test(a.RouteEnd>w.Time && a.Route==go.Goal,"follow arrow");
        var camp=c.Cast(o,0);c.Take(a,camp);c.Take(o,camp);
        var rest=c.Cast(o,1);c.Take(a,rest);c.Take(o,rest);
        c.Steps(6);Test(o.Body.NoticeScale==0 && a.Body.NoticeScale==0,"shield rest together");
        c.Act(a,move:V.UnitY);
        Test(o.Body.NoticeScale==1 && a.Body.NoticeScale==1,"shared shelter disturbed");
        c.Steps(3);Test(o.Body.NoticeScale==0 && a.Body.NoticeScale==1,"shelter recovers");
        c.Act(o,Verb.DropEffect);Test(o.Tent==0 && a.Tent!=0,"independent registration");
        a.Data.Sharpened=w.Time+36000;
        c.Take(a,c.Cast(a,0));c.Steps(3);
        Test(!a.Body.Split && a.Data.Sharpened==0 && a.Data.VeilUntil>w.Time,"one hunting boon");
        a.Data.Streak=1;a.Data.StreakStart=w.Time;c.Steps(7);
        Test(a.Body.Stride==1 && a.Body.NoticeScale==1,"no measured benefits");
        a.Data.Streak=a.Data.StreakStart=0;c.Steps(4);Test(a.Body.Stride<.6f,"resume timed boon");
        a.Body.Hp=0;c.Steps(1);Test(a.Data.VeilUntil==0,"death ends hunting boon");
    }

    static void Distraction()
    {
        using var c=new Camp();var w=c.World;
        var p=c.Add(Kind.Nyra,verge);
        var guest=c.Add(Kind.Sera,verge+V.UnitY);
        var npc=w.PlaceBeast(Kind.Root,verge+V.UnitX*11);npc.Burrow=true;
        var point=verge+new V(12,5.6f);
        c.Steps(5);
        Test(!w.Sim.Sight(p.Body,npc) && !w.Sim.Sight(guest.Body,npc),"before reveal");
        c.Take(guest,c.Cast(p,1));
        Test(w.Sim.Sight(p.Body,npc) && w.Sim.Sight(guest.Body,npc) && npc.Target<0,"shared reveal before aggression");
        var illusion=c.Cast(p,2,point);
        var passer=c.Add(Kind.Iven,V.Lerp(point,npc.At,.5f)+new V(6,0));
        c.Take(guest,illusion);
        Test(npc.DecoyEnd==0 && !illusion.Triggered,"last moment blocker on route");
        var boss=w.PlaceBeast(Kind.Willow,npc.At+new V(0,-2),true);
        var busy=w.PlaceBeast(Kind.Otter,npc.At+new V(1,0),true);busy.Contact=w.Time;
        passer.Body.At=verge-new V(11,0);c.Take(guest,illusion);c.Steps(75);
        Test(illusion.Triggered && npc.DecoyEnd>w.Time && V.Distance(npc.At,point)<2 &&
            boss.DecoyEnd==0 && busy.DecoyEnd==0,"only idle normals follow");
        int end=npc.DecoyEnd;c.Take(guest,illusion);Test(end==npc.DecoyEnd,"no fresh bait");
        c.Steps(390);
        Test(npc.At.Y<verge.Y+.45f && npc.Target<0,"returns home");
    }
    public static void TrailSkills()
    {
        int start=checks;
        foreach(var q in new[]{"safe","blocked","expired","replaced","restart"})CampBed(q);
        foreach(var quiet in new[]{false,true})foreach(var rest in new[]{false,true})Walking(quiet,rest);
        Retreat();Distraction();
        Console.WriteLine($"OK  {checks-start} shelter checks");
    }
}
