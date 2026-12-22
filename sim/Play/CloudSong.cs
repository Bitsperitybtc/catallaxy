#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// No group or registration. The first note calls the whale even when the
// natural migration has just passed. The entire province shares one melody.
public sealed record CloudView(long Id,int Notes,int End,int Started,int Launch,int[] Players,int[] Riders)
{
    public bool Landed=>Launch>0;
    public bool Flying(int tick)=>Landed && tick>=Launch && tick<End;
    public bool Riding(int player)=>Array.IndexOf(Riders,player)>=0;
    public bool Playing(int player)=>Array.IndexOf(Players,player)>=0;
    public int Due=>Started+CloudSong.Duration(Players.Length);
}

public sealed class CloudSong
{
    public static readonly V[] Stones=[new(986,-.7f),new(1000,-6.7f),new(1013,-7.2f)];
    public static readonly V[] Hollows=[new(992,-5.27f),new(1006,-4.06f)];
    public static V Bank=>Stones[2];
    public static bool Ridge(V p)=>p.X is >972 and <1036 && p.Y is >-27 and <37;
    public static bool Valley(V p)=>p.X is >981 and <1018 && p.Y is >-14 and <2.9f;
    public static bool Nearby(V p,int index)=>index is >=0 and <3 && V.DistanceSquared(p,Stones[index])<2.22f*2.22f;
    public static bool Shelter(V p)
    {
        foreach(var stone in Stones)if(V.DistanceSquared(p,stone)<2.54f*2.54f)return true;
        foreach(var hollow in Hollows)if(V.DistanceSquared(p,hollow)<2.44f*2.44f)return true;
        return false;
    }
    public const int Interval=295, Chorus=2400, Boarding=660, Ride=870;
    public static int Duration(int n)=>Math.Max(54,99-21*(n-1));
    public static int Phase(int now)=>now%Interval;
    public static float Force(int now)
    {
        int f=Phase(now);
        return f is <139 or >274?0:Min(1,Min((f-139)/15f,(274-f)/17f));
    }
    public static V Wind(V p,int now)
    {
        if(!Valley(p) || Shelter(p))return default;
        return Force(now)*new V(-6.43f,.62f)/60;
    }
    public static float ShadowX(int now)=>-108+((now+2470)%8100)*.417f;
    public static V Shadow(int now)
    {
        float x=ShadowX(now);
        return Province.OnRoad(x,3.8f*Sin(.031f*x));
    }
    public static string Note(int i)=>i switch {0=>"Bach",1=>"Regen",2=>"Meer",_=>"Über den Wolken"};
    public static bool Passing(V p,int now)=>p.Y<120 && !Ridge(p) && V.DistanceSquared(Shadow(now),p)<23*23;

    public long Id {get;set;}
    public int Notes {get;set;}
    public int End {get;set;}
    public int Launch {get;set;}
    public List<long> Singers {get;set;}=[];
    public List<long> Riders {get;set;}=[];
    // Only completed notes survive process restarts. Never persist a held key.
    [System.Text.Json.Serialization.JsonIgnore] public readonly List<Player> Playing=[];
    [System.Text.Json.Serialization.JsonIgnore] public int Started;
    public CloudView View(IEnumerable<Player> players)=>new(Id,Notes,End,Started,Launch,
        Playing.Select(p=>p.Body.Id).ToArray(),
        Riders.Count==0?[]:players.Where(x=>Riders.Contains(x.Data.Id)).Select(p=>p.Body.Id).ToArray());
}

public sealed partial class Realm
{
    public CloudSong? Whale=>Data.Song;
    bool InSky(Player p)=>Whale is {Launch:>0} c && c.Riders.Contains(p.Data.Id);
    void Unseat(Player p)
    {
        Whale?.Riders.Remove(p.Data.Id);
        p.Body.Rooted=0;p.Body.Invulnerable=false;
        p.Gesture=Gesture.None;p.Body.Input=default;p.Body.Queue=null;
        Dirty=true;
    }
    void StopNote(Player p)
    {
        if(Whale is not {} c || !c.Playing.Remove(p))return;
        if(c.Playing.Count==0)c.Started=0;
        p.Gesture=Gesture.None;
    }
    void MountainInput(Player p)
    {
        var u=p.Body;
        if(InSky(p))
        {
            if(p.Request.Verb==Verb.Resonate && p.Request.Index==4 ||
                (Whale!.Launch>Time && u.Input.HasAction))
            {
                Unseat(p);p.Request=default;p.Say(Time,"Wieder am Klangstein");return;
            }
            u.Invulnerable=true;u.Rooted=Whale!.End;
            p.Request=default;u.Input=default;u.Queue=null;return;
        }
        if(Whale is not {Launch:0} c || !u.Alive || p.Crossing!=null || !CloudSong.Ridge(u.At))return;
        if(u.Input.HasAction || p.Request.Verb!=Verb.None && p.Request.Verb!=Verb.Resonate)StopNote(p);
        if(c.Notes==0 || u.Invulnerable)return;
        var push=CloudSong.Wind(u.At,Time+1);
        if(push!=default)u.At=Terrain.Path(u,u.At,u.At+push);
    }

    void RingStone(Player p,Request r)
    {
        int i=r.Index;
        if(p.Bot || !Peace(p) || p.Casting!=null || p.Choir!=0 || p.Body.LastMove!=default || (Whale?.Id??0)!=r.Id)return;
        if(i==3)
        {
            if(Whale is not {Launch:>0} landed || Time>=landed.Launch ||
                !CloudSong.Nearby(p.Body.At,2) || landed.Riders.Contains(p.Data.Id))return;
            landed.Riders.Add(p.Data.Id);p.Gesture=Gesture.Sit;
            p.GestureStart=Time;p.GestureEnd=landed.End;
            p.Body.Rooted=landed.End;p.Body.Invulnerable=true;p.Body.Queue=null;
            p.Say(Time,"Aufgestiegen   ·   Mit V wieder absteigen");
            Change("board",p.Data.Id);return;
        }
        if(i!=(Whale?.Notes??0) || !CloudSong.Nearby(p.Body.At,i))return;
        var c=Data.Song??=new(){Id=Data.Id(),End=Time+CloudSong.Chorus};
        if(c.Playing.Contains(p))return;
        if(c.Playing.Count==0)c.Started=Time;
        c.Playing.Add(p);
        p.Gesture=Gesture.Pose;p.GestureStart=Time;p.GestureEnd=Time+114;
        p.Body.Face=Battle.Normal(CloudSong.Stones[i]-p.Body.At,-V.UnitY);
        p.Say(Time,"Klang halten   ·   Bewegung unterbricht",68);
    }

    void SkyStep()
    {
        var c=Whale;
        if(c!=null && Time>=c.End)
        {
            foreach(var p in Players.Values)
            {
                if(InSky(p)){Unseat(p);p.Say(Time,"Wieder festen Boden unter den Füßen");}
                if(c.Playing.Contains(p))StopNote(p);
            }
            Data.Song=null;Dirty=true;
            return;
        }
        if(c==null || c.Launch>0 || c.Playing.Count==0)return;
        for(int i=c.Playing.Count-1;i>=0;i--)
        {
            var p=c.Playing[i];
            if(!Peace(p) || !CloudSong.Nearby(p.Body.At,c.Notes))StopNote(p);
        }
        if(c.Playing.Count==0 || Time-c.Started<CloudSong.Duration(c.Playing.Count))return;
        int tone=c.Notes++;
        foreach(var p in c.Playing)
        {
            if(!c.Singers.Contains(p.Data.Id))c.Singers.Add(p.Data.Id);
            var page=Page(p,Kind.Whale);
            page.Seen=1;page.Counters++;page.Weathers|=1<<(int)Province.Sky(Time,Region.Ridge);
            p.Gesture=Gesture.None;
            Sim.Emit(Spark.Service,p.Body,CloudSong.Stones[tone],default,90+tone);
            Change("chord",p.Data.Id);
        }
        c.Started=0;c.Playing.Clear();c.End=Time+CloudSong.Chorus;
        if(c.Notes<3)return;
        c.Launch=Time+CloudSong.Boarding;c.End=c.Launch+CloudSong.Ride;
        var names=new List<string>();
        foreach(var d in Data.Heroes.Values)
        {
            if(!c.Singers.Contains(d.Id))continue;
            names.Add(d.Name);
            d.Bestiary[Kind.Whale].Kills++;
            d.Memories.Add("Wolkenlied");
            var p=Players.Values.FirstOrDefault(q=>q.Data==d);
            if(p!=null)Advance(p,Species.Get(Kind.Whale).XP);
            else d.Experience=Math.Min(Progress.Cap(d.Kind),d.Experience+Species.Get(Kind.Whale).XP);
        }
        Data.Add(c.Id,"Das Wolkenlied",string.Join(", ",names)+"   ·   Drei Klangsteine am Schiefergrat");
        Change("cloudsong",0,c.Id);
    }
    void ListenToSky(Player p)
    {
        if(p.Bot || !p.Body.Alive || p.InBattle || Time%12!=0)return;
        V at=p.Body.At;
        bool shadow=Whale==null && CloudSong.Passing(at,Time);
        if(!shadow && (!CloudSong.Ridge(at) || Whale==null || V.DistanceSquared(at,CloudSong.Bank)>29*29))return;
        var page=Page(p,Kind.Whale);
        int sky=1<<(int)Province.Sky(Time,Province.Zone(at));
        if((page.Weathers&sky)==0){page.Weathers|=sky;Dirty=true;}
        if(page.Seen!=0)return;
        page.Seen=1;
        Change("cloud",p.Data.Id);
        if(!p.Body.InCombat(Time) && shadow)p.Say(Time,"Ein Wal zieht nach Osten   ·   Folge seinem Lied bis zum Schiefergrat",243);
    }
}
