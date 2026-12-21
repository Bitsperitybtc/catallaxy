#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public static partial class Lake
{
    public const float Hall=Radius;
    public const int FinTime=153,PlungeTime=28,TorrentTime=128,EbbTime=161,BreathTime=344;
    public static bool InPool(V p)=>V.DistanceSquared(p,Pool)<=Hall*Hall;
    public static bool AtRope(V p)=>V.DistanceSquared(p,Pool)<18.35f*18.35f;
    public static V Window(SongOfIria s)=>Battle.Rotate(s.Axis,s.Turn%2==0?1.12f:-1.3f);
    public static Note Warning(SongOfIria s)=>s.Phase switch
    {
        Tide.Fin=>new(Wake.Lane,Pool,s.Axis,2.77f,0,Hall,s.Since,s.Until),
        Tide.Flood=>new(Wake.Out,Pool,V.Zero,7.86f,0,Hall,s.Since,s.Until),
        Tide.Ebb=>new(Wake.Gap,Pool,Window(s),2.52f,.832f,Hall,s.Since,s.Until),
        _=>default
    };
    public static string Phase(Tide tide)=>tide switch
    {
        Tide.Fin=>"Tauchbahn",Tide.Dive=>"Tauchen",Tide.Flood=>"Flut",
        Tide.Ebb=>"Rückstrom",Tide.Gills=>"Offene Kiemen",Tide.Lost=>"Stille",Tide.Clear=>"Zweite Glocke",_=>"Glockenkarpfen"
    };
    public static V Gill(SongOfIria s)=>Pool+Window(s)*3.61f;
}

public sealed partial class Realm
{
    public Unit? Iria {get;private set;}
    readonly HashSet<long> voicesBelow=[];
    int deserted;
    void StopCarp()
    {
        voicesBelow.Clear();deserted=0;
        if(Iria==null)return;
        Sim.Purge(Iria);
        Iria.Hidden=true;Iria.Invulnerable=true;Iria.Safe=Time+1;Iria.Target=-1;
    }
    void CallIria(Player p)
    {
        if(song.Active || Data.Water is not {Returned:0} || !Lake.InPool(p.Body.At))return;
        if(song.Phase==Tide.Lost && Time<song.Until)
        {p.Say(Time,"Der letzte Ring klingt aus",50);return;}
        StopCarp();
        Iria??=Sim.Spawn(Kind.Iria,20,Lake.Pool);
        int visitors=Players.Values.Count(q=>Visitor(q) && Lake.AtRope(q.Body.At));
        var spec=Species.Get(Kind.Iria);
        Iria.MaxHp=spec.Life+Math.Min(7,Math.Max(0,visitors-1))*564;
        Iria.Radius=spec.Radius;Iria.Speed=0;
        Iria.Reset(Lake.Pool,Time,true);
        Iria.Contact=Time;
        var axis=Battle.Normal(p.Body.At-Lake.Pool,V.UnitY);
        song=new(Tide.Rest,Iria.Id,Time,Time,axis,0);
        StartFin(axis,0);
        LakeEcho(Lake.Pool,23,"Iria   ·   Achte auf die Furche im Stein",116);
    }
    void StartFin(V axis,int turn)
    {
        var carp=Iria!;
        carp.Invulnerable=true;carp.At=carp.Prev=Lake.Pool;
        carp.Face=axis;carp.Safe=Time+Lake.FinTime+Lake.PlungeTime+Lake.TorrentTime+Lake.EbbTime;
        carp.Target=-1;
        song=new(Tide.Fin,carp.Id,Time,Time+Lake.FinTime-(turn>0?24:0),axis,turn);
    }
    void HitRing()
    {
        var carp=Iria!;
        var band=Lake.Warning(song);
        foreach(var p in Players.Values)
        {
            var u=p.Body;
            if(!p.Online || p.InBattle || !u.Alive || !Lake.InPool(u.At))continue;
            if(band.Safe(u.At))
            {
                if(!p.Bot)Page(p,Kind.Iria).Counters++;
                continue;
            }
            int damage=song.Phase switch{Tide.Fin=>187,Tide.Flood=>149,_=>173};
            if(Sim.Hit(carp,u,damage,canParry:song.Phase==Tide.Fin) && u.Alive)
            {
                V force=Battle.Normal(u.At-Lake.Pool,u.Face);
                if(song.Phase==Tide.Fin)force=song.Axis;
                float n=song.Phase switch{Tide.Fin=>2.36f,Tide.Flood=>3.04f,_=>-2.37f};
                u.At=Terrain.Path(u,u.At,u.At+force*n);
            }
        }
    }

    void PartWater()
    {
        var carp=Iria!;
        song=song with{Phase=Tide.Clear,Since=Time,Until=Time+Lake.WindowTravel};
        Data.Water=Data.Water! with{Returned=Time};
        List<string> names=[];
        foreach(var p in Players.Values)
        {
            if(p.Bot || p.InBattle || !p.Online || !voicesBelow.Contains(p.Data.Id) ||
                p.Data.Sound!=Data.Water.Id || V.DistanceSquared(p.Body.At,Lake.Pool)>23*23)continue;
            var page=Page(p,Kind.Iria);page.Kills++;page.Seen=1;
            p.Data.Memories.Add(Lake.Victory);names.Add(p.Data.Name);
            Gather(p,carp);
            Advance(p,Species.Get(Kind.Iria).XP);
            p.Say(Time,"Die zweite Glocke   ·   Hinter dem Glas führt der Überlauf zur Mühle",343);
        }
        long eventId=Data.Id();
        Data.Add(eventId,"Der hängende See",string.Join(", ",names.Take(4))+"   ·   Die zweite Glocke antwortet");
        Change("second-bell",0,eventId);
        StopCarp();
    }

    void AdvanceIria()
    {
        if(!song.Active || Iria is not {} carp)return;
        if(!carp.Alive){PartWater();return;}
        float best=9999;
        Player? near=null;
        foreach(var p in Players.Values)
        {
            var u=p.Body;
            if(!Visitor(p) || !Lake.AtRope(u.At))continue;
            float sq=V.DistanceSquared(u.At,Lake.Pool);
            if(sq>=Lake.Hall*Lake.Hall)continue;
            if(voicesBelow.Add(p.Data.Id))
            {
                var page=Page(p,Kind.Iria);page.Seen=1;page.Weathers|=1;
                Dirty=true;
            }
            u.Contact=Time;u.Split=false;
            if(sq<best){best=sq;near=p;}
        }
        if(near==null)
        {
            if(deserted==0)deserted=Time;
            if(Time-deserted>=45)
            {
                song=song with{Phase=Tide.Lost,Since=Time,Until=Time+94};
                StopCarp();
                LakeEcho(Lake.Pool,29,"Die Furche schließt sich   ·   Das Seil ruft Iria wieder",142);
                return;
            }
        }
        else deserted=0;
        carp.Contact=Time;
        if(Time<song.Until)return;
        void Phase(Tide step,int span)=>song=song with{Phase=step,Since=Time,Until=Time+span};
        switch(song.Phase)
        {
            case Tide.Fin:HitRing();Phase(Tide.Dive,Lake.PlungeTime);break;
            case Tide.Dive:Phase(Tide.Flood,Lake.TorrentTime);break;
            case Tide.Flood:HitRing();Phase(Tide.Ebb,Lake.EbbTime);break;
            case Tide.Ebb:
                HitRing();
                carp.At=carp.Prev=Lake.Gill(song);carp.Face=Battle.Side(Lake.Window(song));
                carp.Safe=0;carp.Invulnerable=false;
                Phase(Tide.Gills,Lake.BreathTime);
                LakeEcho(Lake.Pool,21,"Die Kiemen öffnen sich   ·   Jetzt angreifen",103);
                break;
            case Tide.Gills:
                V aim=near==null?Battle.Rotate(song.Axis,1.3f):Battle.Normal(near.Body.At-Lake.Pool,Lake.Window(song));
                // After a close pass the next furrow still crosses the chosen
                // player, but the fish comes from the opposite direction.
                StartFin(song.Turn%2==0?-aim:aim,song.Turn+1);
                break;
        }
    }
}
