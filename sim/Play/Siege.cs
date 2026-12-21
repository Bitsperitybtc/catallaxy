#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// All objective positions in this file are in world coordinates. The peaceful
// courtyard uses the same floor plan on a different page of the world.
public readonly record struct Hoist(int Id,int Team,int Start,int End,V At);
public readonly record struct BeaconView(int Owner,int Change,int West,int East);
public sealed record SiegeView(bool Small,Access Open,int Ram,int Push,int Stop,int Turned,
    BeaconView North,BeaconView South,Hoist? Upper,Hoist? Lower,Hoist? Bell,
    string Attack,string Defense,int RamAt,int LocksAt,int LastEvent,string News)
{
    public Hoist? Work(int key)=>key switch{0=>Upper,1=>Lower,2=>Bell,_=>null};
    public BeaconView Tower(int key)=>key==0?North:South;
    public bool Held(int side)=>North.Owner==side || South.Owner==side;
    public bool Latched(int key)=>(Turned&(1<<key))!=0;
}
public sealed record SiegeResult(bool Small,string Attack,string Defense,int RamAt,int LocksAt,
    int Captures,int Retakes,int Attempts,int Broken,int DeathsAtSpawn,int TotalWaves,int FirstTower,int PeakBell);

public sealed partial class Siege
{
    public const int Limit=20*60*60,PracticeLimit=8*60*60,Wave=15*60,Delay=4*60,Grace=3*60;
    public const int Ring=8*60,Wind=6*60,Run=96*60*2,Claim=6*60*2;
    public const float Radius=4.4f,Handle=2.79f,Reach=4.95f;
    public int TurnTime=>Small?4*60:Wind;
    public static V Cart(int progress)=>War.Center+new V(-56.7f+31.25f*Math.Clamp(progress,0,Run)/Run,0);
    public static V Target(int key)=>War.Center+(key==2?Citadel.Bell:Citadel.Windlass(key));
    public static V Tower(int key)=>War.Center+Citadel.Beacon(key);
    public static bool Close(V a,V b,float radius)=>V.DistanceSquared(a,b)<=radius*radius;
    public static string Point(int key)=>key switch{0=>"Nordwinde",1=>"Südwinde",_=>"Glocke"};
    public static string Flag(int key)=>key==0?"Nordturm":"Südturm";
    public static string Squad(int index)=>index switch {0=>"Luchs",1=>"Falke",2=>"Hirsch",_=>"Wolf"};
    public static int UntilWave(int now,int start,int death)
    {
        int soon=Math.Max(death+Delay,now+1)-start;
        return start+((soon+Wave-1)/Wave)*Wave-now;
    }
    public static bool CanTurn(int key,int side,Access open,int turned,bool ownTower)
    {
        if(key==2)return side==War.West && open!=Access.None && ownTower;
        return key is 0 or 1 && (open&Access.Locks)==0 && ((turned&(1<<key))==0)==(side==War.West);
    }
    public static int Near(V at)
    {
        for(int i=0;i<3;i++)if(Close(at,Target(i),Handle))return i;
        return -1;
    }
    public readonly bool Small;
    public string Attack="",Defense="";
    public Access Open {get;private set;}
    public int Ram {get;private set;}
    public int Turned {get;private set;}
    public int RamAt {get;private set;}=-1;
    public int LocksAt {get;private set;}=-1;
    public int FirstTower {get;private set;}=-1;
    int push,stop,atTime=-10000,total,retakes,attempts,broken,waves,spawnDeaths,peak;
    string notice="";
    readonly Hoist?[] work=new Hoist?[3];
    readonly BeaconView[] towers=[new(War.East,0,0,0),new(War.East,0,0,0)];
    readonly Dictionary<int,int> fallen=[];
    readonly Dictionary<int,int> arrivals=[];
    public Siege(bool small){Small=small;}
    public SiegeView View()=>new(Small,Open,Ram,push,stop,Turned,towers[0],towers[1],work[0],work[1],work[2],
                                  Attack,Defense,RamAt,LocksAt,atTime,notice);
    public SiegeResult Report(War war)=>new(Small,war.LeftName,war.RightName,RamAt,LocksAt,total,retakes,attempts,
                                               broken,spawnDeaths,waves,FirstTower,peak);
    public bool Held(int side)=>towers[0].Owner==side || towers[1].Owner==side;
    public bool Own(int key,int side)=>towers[key].Owner==side;
    public bool Latched(int key)=>(Turned&(1<<key))!=0;
    public Hoist? Working(int key)=>work[key];
    void News(int now,string message){notice=message;atTime=now;}
    static bool Available(Unit u,int now)=>u.Alive && u.Stunned<=now && u.Rooted<=now &&
        u.DrawFrom<=0 && u.Action.Ready && u.Queue==null;
    public void Begin(Player p,int now,int key)
    {
        var u=p.Body;
        if(key is <0 or >2 || !Available(u,now) || u.LastMove!=default || !Close(u.At,Target(key),Handle))return;
        if(work[key]!=null){p.Say(now,"Hier ist schon jemand beschäftigt",84);return;}
        if(!CanTurn(key,u.Side,Open,Turned,Held(War.West)))
        {
            p.Say(now,key==2?"Die Angreifer brauchen mindestens einen Signalturm":"Diese Winde hält schon",96);
            return;
        }
        u.Safe=0;
        work[key]=new(u.Id,u.Side,now,now+(key==2?Ring:TurnTime),u.At);
        if(key==2){attempts++;News(now,u.Name+" zieht das Seil");}
    }
    public void Interrupt(Player p,int now)
    {
        for(int i=0;i<3;i++)if(work[i]?.Id==p.Body.Id)
        {
            work[i]=null;
            if(i==2){broken++;News(now,"Das Glockenseil ist wieder frei");}
            p.Say(now,Point(i)+" unterbrochen",83);
        }
    }

    bool ProcessHandles(Realm realm,War war)
    {
        int now=realm.Time;
        for(int i=0;i<3;i++)
        {
            if(work[i] is not Hoist grip)continue;
            var p=realm.Players[grip.Id];var u=p.Body;
            if(!p.Online || !p.InBattle || !Available(u,now) || !Close(u.At,grip.At,.09f) ||
               !Close(u.At,Target(i),Handle) || !CanTurn(i,u.Side,Open,Turned,Held(War.West)))
            {Interrupt(p,now);continue;}
            if(i==2)peak=Math.Max(peak,now-grip.Start);
            if(now<grip.End)continue;
            if(i==2)return true;
            work[i]=null;
            Turned^=1<<i;
            News(now,u.Name+" hat die "+Point(i)+(u.Side==War.West?" geöffnet":" zurückgedreht"));
        }
        // Both levers commit on the same step. A concurrent reversal of
        // the opposite lever therefore also counts, regardless of its index.
        if(Turned==3 && (Open&Access.Locks)==0)
        {
            Open|=Access.Locks;LocksAt=now-war.Start;
            News(now,"Beide Seitentore am Mühlgraben sind offen");
        }
        return false;
    }

    static int Push(int friendly,int hostile)=>Math.Clamp(friendly-hostile+1,2,4);
    void Capture(int key,int red,int blue,int time,War war)
    {
        var flag=towers[key];
        int change=flag.Change;
        int attackers=flag.Owner==War.East?red:blue;
        int defenders=flag.Owner==War.East?blue:red;
        if(attackers>defenders)change+=Push(attackers,defenders);
        else if(attackers==0 || attackers<defenders)change=Math.Max(0,change-(defenders>0?4:1));
        if(change>=Claim)
        {
            int side=flag.Owner==War.East?War.West:War.East;
            towers[key]=new(side,0,red,blue);
            total++;
            if(side==War.East)retakes++;
            else if(FirstTower<0)FirstTower=time-war.Start;
            News(time,war.TeamName(side)+" hält den "+Flag(key));
        }
        else towers[key]=new(flag.Owner,change,red,blue);
    }
    public static V Base(int side,int seat)
    {
        int sign=side==War.West?-1:1;
        return War.Center+new V(sign*(69.15f+seat/4*1.63f),(seat%4-1.5f)*2.34f);
    }
    // Four staggered groups. Defenders start in the forecourt between
    // moat and closed gates. The split path around the bridge stays free.
    public static V Start(int side,int seat)
    {
        if(side==War.West)return Base(side,seat);
        float z=(seat/4) switch{1=>-Citadel.Stream,2=>Citadel.Stream,_=>0};
        return War.Center+new V(seat/4==3?-26.3f:-29.36f,z+(seat%4-1.5f)*1.79f);
    }
    public V Return(int side,int seat,int preferred)
    {
        if(preferred==3 && side==War.West)return Base(side,seat);
        // The voluntary fall-back line never spawns players into the bell
        // circle or a tower's scoring radius, even with 16 players per side.
        int lane=preferred switch{1=>0,2=>1,_=>(seat/4+seat)%2};
        float dz=(seat%4-1.5f)*1.67f;
        if(Open==Access.None)
        {
            if(side==War.West)return Base(side,seat);
            return Start(side,seat);
        }
        int squad=Small?seat:seat/4;
        if(side==War.East && (preferred==3 || preferred==0 && (squad%2==0 || Small && squad==3 && Held(War.West))))
            return War.Center+new V(48.5f+(seat/4)*1.75f,dz);
        if(!Own(lane,side))lane=1-lane;
        if(Own(lane,side))
            return Tower(lane)+new V((side==War.West?-1:1)*(6.41f+1.5f*(seat/4)),dz);
        if(side==War.East)
            return War.Center+new V(53.75f+(seat/4)*1.64f,dz);
        float bridge=(Open&Access.Gate)!=0?0:lane==0?-Citadel.Stream:Citadel.Stream;
        return War.Center+new V(-30.4f+(seat/4)*1.45f,bridge+dz);
    }
    void Revive(Realm realm,War war,int elapsed)
    {
        bool any=false;
        foreach(var p in war.Entries)
        {
            var u=p.Body;
            if(!p.Online || u.Alive)continue;
            if(!fallen.TryGetValue(u.Id,out int death) || death!=u.LostAt)
            {
                fallen[u.Id]=u.LostAt;
                if(arrivals.TryGetValue(u.Id,out int birth) && u.LostAt-birth<6*60)spawnDeaths++;
            }
            if(elapsed%Wave!=0 || realm.Time-u.LostAt<Delay)continue;
            var at=Return(u.Side,p.Seat,p.Reinforce);
            u.Reset(at,realm.Time,false);u.Safe=realm.Time+Grace;
            u.Face=u.Side==War.West?V.UnitX:-V.UnitX;
            arrivals[u.Id]=realm.Time;
            realm.Sim.Emit(Spark.Rise,u,u.At);
            any=true;
        }
        if(any)waves++;
    }
    public int Advance(Realm realm,War war)
    {
        int elapsed=realm.Time-war.Start;
        var point=Cart(Ram);
        push=stop=0;
        Span<int> at=stackalloc int[4];
        at.Clear();
        foreach(var p in war.Entries)
        {
            var u=p.Body;
            if(!p.Online || !u.Alive || u.Safe>realm.Time)continue;
            bool west=u.Side==War.West;
            bool contributing=false;
            if((Open&Access.Gate)==0 && u.At.X<Citadel.Gate && Close(point,u.At,Reach))
            {
                if(west)push++;else stop++;
                contributing=true;
            }
            if((Open&Access.Locks)==0)
                for(int i=0;i<2;i++)
                    if(Close(u.At,Target(i),Radius) && (west?!Latched(i):work[i]!=null || Latched(i)))
                        contributing=true;
            if(Open!=Access.None)
            {
                for(int i=0;i<2;i++)if(Close(u.At,Tower(i),Radius))
                {
                    at[i*2+(west?0:1)]++;contributing=true;
                }
                if(Held(War.West) && Close(u.At,Target(2),Radius+1))contributing=true;
            }
            if(contributing)u.Stats.GoalTicks++;
        }
        if(push>stop && (Open&Access.Gate)==0)
        {
            Ram=Math.Min(Run,Ram+Push(push,stop)*(Small?3:1));
            if(Ram==Run)
            {
                Open|=Access.Gate;RamAt=elapsed;
                News(realm.Time,"Der Rammbock hat das Haupttor geöffnet");
            }
        }
        for(int i=0;i<2;i++)Capture(i,at[i*2],at[i*2+1],realm.Time,war);
        bool rung=ProcessHandles(realm,war);
        realm.Terrain.Doors=Open;
        war.Left=(Own(0,War.West)?1:0)+(Own(1,War.West)?1:0);
        war.Right=2-war.Left;
        war.Control=work[2]!=null?War.West:0;
        if(rung)return War.West;
        if(elapsed>=war.Limit)return War.East;
        Revive(realm,war,elapsed);
        return 0;
    }
}
