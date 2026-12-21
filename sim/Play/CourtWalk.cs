#nullable enable
using System;
using System.Linq;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed class CourtWalk(bool together=false)
{
    public static readonly V[] Route=[
        new(-53,0),new(-38,0),new(-24,0),new(-8,0),Citadel.North,
        new(8,-21),new(27,-17),new(30,-3),Citadel.Bell,
        new(32,18),Citadel.South,new(-17,Citadel.Stream),new(-28.5f,Citadel.Stream),
        Citadel.Hidden,new(-28.5f,Citadel.Stream),new(-39,Citadel.Stream),
        new(-51,Citadel.Stream),new(-56,4),Citadel.Door
    ];
    public bool Entered {get;private set;}
    public int Mark {get;private set;}
    public bool Done {get;private set;}
    int since,delay;
    bool touched;
    public Message Decide(Snapshot frame)
    {
        if(Done)return default;
        var me=frame.Me;var d=frame.You;int now=frame.Sim.Now;
        if(now<delay)return default;
        Message Request(Verb key,Site site)
        {
            delay=now+12;
            return new(default,new(key,Province.Stop(site).Preview));
        }
        Message Passage(Site site)=>Request(d.Preview==Province.Stop(site).Preview?Verb.Accept:Verb.Visit,site);
        if(me.At.Y<120)
        {
            if(Entered){Done=true;return default;}
            return Passage(Site.Fort);
        }
        Entered=true;
        if(Mark>=Route.Length)return Passage(Site.Return);
        var spot=Citadel.Peace+Route[Mark];
        var dir=spot-me.At;
        if(dir.Length()>.37f)return new(new(dir,spot));
        if(since==0)since=now;
        if(Mark is 8 or 13)
        {
            var site=Mark==8?Site.Tower:Site.Weir;
            if(!touched && now-since>32)
            {
                touched=true;return Request(Verb.Visit,site);
            }
            if(now-since<208 || together && !frame.People.Beacons.Any(x=>x.Where==site && x.With!=""))return default;
        }
        if(now-since<26)return default;
        touched=false;Mark++;since=0;
        return default;
    }
}
