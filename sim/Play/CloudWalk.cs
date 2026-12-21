#nullable enable
using System;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Scripted for the recorded test. Uses only public positions, the visible
// rhythm of the wind, personal state and the same interaction as V.
public sealed class CloudWalk
{
    public int Steps {get;private set;}
    public int Winds {get;private set;}
    public bool Flown {get;private set;}
    public bool Done {get;private set;}
    public bool Boarding=true;
    int delay;
    public Message Decide(Snapshot scene)
    {
        if(Done)return default;
        var me=scene.Me;
        var a=scene.People.Whale;
        int now=scene.Sim.Now,notes=a?.Notes??0;
        if(a==null && Flown){Done=true;return default;}
        if(now<delay)return default;
        if(a?.Riding(me.Id)==true)
        {
            if(a.Flying(now))Flown=true;
            return default;
        }
        if(a?.Playing(me.Id)==true)return default;
        if(CloudSong.Ridge(me.At) && notes is 1 or 2 && CloudSong.Force(now)>.2f && CloudSong.Shelter(me.At))Winds++;
        while(Steps<notes*2-1)Steps++;
        var point=Steps<5 && Steps%2==1?CloudSong.Hollows[Steps/2]:CloudSong.Stones[Math.Min(2,notes)];
        float gap=V.Distance(me.At,point);
        if(gap<.72f)
        {
            if(notes==3 && !Boarding)return default;
            if(Steps%2==1 && Steps<5){Steps++;return default;}
            delay=now+11;
            return new(default,new(Verb.Resonate,a?.Id??0,notes));
        }
        if(notes is 1 or 2 && CloudSong.Shelter(me.At))
        {
            float away=MathF.Max(1,gap-2.02f);
            float need=away/me.Pace(now)*60+6;
            int phase=CloudSong.Phase(now);
            if(phase+need>=139 && phase<273)return default;
        }
        return new(new(point-me.At,point));
    }
}
