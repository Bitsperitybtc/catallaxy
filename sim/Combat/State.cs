#nullable enable
using System;
using System.Collections.Generic;
using V = System.Numerics.Vector2;

namespace Catallaxy.World;

public enum Outcome : byte
{
    None, Started, Buffered, Locked, Cooldown, Expired, Invalid, NoPower, NeedRunes, NoTarget, Interrupted, Dead, Consent, Disabled, MissingPet, Overheat, Gap, Unlearned, BeatSet, BeatLate
}
public readonly record struct Attempt(int Number,int Arrived,int Allowed,int Started,Slot Slot,V Aim,int Target,Outcome Result);

public enum Spark : byte
{
    Windup, Contact, Miss, Guard, Launch, Lunge, Chain, Shield, Heal, Stagger, Dodge, Counter,
    Fall, Rise, Cast, Burst, Ping, Alert, Break, Cut, Step, Root, Swap, Reveal, Revive, Service, Cancel, Absorbed, Slipped, Obstructed, Feather, Crosscut, Tailwind, Lured, Reaim, Capture, Seal, Verdict, Crossstep, Rush, Oath,
    Carve, Refraction, Reprise, Pin, Fold, Collapse, Deflect, Shunt,
    Tempo, Sow, Daybreak, RecallBell, PerfectReturn, Canon, Harmony, Conduct, Anthem, RestNote, BreakVoice, March, Refrain
}

public readonly record struct Flash(int Tick,Spark Spark,int Actor,int Target,V At,V Direction,
    int Amount=0,Slot Slot=Slot.None,int Step=0);

public enum FieldKind : byte
{
    Snare, Rune, Strand, Convergence, Prism, Crosswind, Ward, Surge, Dome,
    Trap, Heal, Echo, Song, Wall, Banner, Shadow, Brush, Pool, Flame, Tremor, Thorns, Steam,
    Tripwire, Footprints, Sightline, Beacon, Telltale, Resonance, Trail, Refrain, Mistune, Shockwave, Lullaby, Pollen, Rockfall, Harmonic,
    Escort, Screen, Shroud, Dark, Wire, Mirage, Scent, Search, Perch, Cover, Charge, Mender, Crossing, Overload, Missile, Scout, Flight, Refuge, Tracks, Latch, Veil, Blast, Volley, Feather, Cutmark, Standard, Fissure, Blossom
}
public sealed class Field
{
    public FieldKind Kind;
    public Slot Source;
    public int Id,Owner,Born,End,Start,Power,Target=-1;
    public V A,B,Move;
    public float Radius;
    public int Health,Silenced,Exposed;
    internal int CommittedAt;
    public bool Flipped;
    public readonly HashSet<int> Seen=[];
    public bool Contains(V where)=>Battle.LineDistance(where,A,B)<=Radius;
    public bool Active(int tick)=>tick>=Start && tick<End && tick>=Silenced;
}
public enum ShotKind : byte { Basic, Chain, Shard, Arrow, Pierce, Longshot, Bell, Dagger, Spear, Bolt, Stone, Needle, Retreat, Fan, Javelin, Dart, Cinder, Turret, Manual, Riposte, EchoShard }
public sealed class Shot
{
    public ShotKind Kind;
    public Slot Source;
    public int Id,Owner,Target=-1,Power,End,Start,Bounces;
    public V At,Velocity;
    public float Radius;
    public bool Pierces,Child;
    internal bool Feathers,EchoSeeded,Prismatic;
    // Avoid duplicate cues along a shot segment. This is separate from
    // Seen so a dodge does not change the projectile's hit rules.
    internal HashSet<int>? Grazed;
    public readonly HashSet<int> Seen=[];
    public readonly HashSet<int> Visited=[];
}

public enum Duty : byte { Free, Pounce, Return, Patrol, Watch, Hunt, Scout, Shelter, Station, BeforeShot, Salvo, Resupply, Cooling }
public enum ActionStep : byte { First, Second, Third, Follow, Counter, Retreat, Swat, Smash, Lunge, Warning, Loose, Airshot }
public struct ActionState
{
    public Slot Slot;
    public ActionStep Step;
    public int Start, Impact, End, Target, Charge;
    public V Origin,Direction,Goal,To;
    public bool Landed;
    public int Duration=>Math.Max(1,End-Start);
    public float Fraction(int now)=>Math.Clamp((now-Start)/(float)Duration,0,1);
    public bool Ready=>Slot==Slot.None;
}
public readonly record struct Waiting(Order Order,int Tick,int Earliest,ActionStep Step,bool Reactive);
public sealed class Scores
{
    public int Damage,Received,Healing,Absorbed,Kills,Deaths,Saves,Controls,GoalTicks,Parries;
    public void Clear()=>Damage=Received=Healing=Absorbed=Kills=Deaths=Saves=Controls=GoalTicks=Parries=0;
}

public sealed class Unit
{
    public readonly int Id;
    public Kind Kind;
    public int Side;
    public Hero? Kit;
    public Loadout Build;
    public string Name;
    public V At,Face=V.UnitX,Prev,Home,Velocity;
    public int Hp,MaxHp,PhaseFloor;
    public float Speed,Radius=.48f;
    public bool Hidden,Invulnerable,Partner;
    public bool Alive=>Hp>0 && !Hidden;
    public bool Player=>Kit!=null;
    public bool Pet=>Owner>=0;
    public bool Owns(int id)=>id>=0 && (id==Id || id==MateId);
    public bool Wild=>Kind is >=Kind.Moss and <=Kind.Newt || ValeHunts.Local(Kind);
    internal HashSet<int>? Trampled;
    public bool Elite=>Kind is Kind.Willow or Kind.Matriarch;
    public bool Boss=>Kind is Kind.Founder or Kind.Whale or Kind.Iria;
    public int Owner=-1,Target=-1,LostAt=-1,Slayer=-1,Contact=-10000,LastHit=-10000,Expiry,SpawnTick;
    public float Gauge;
    public int[] Timers=new int[9]; // Absolute end ticks, including basic and dodge.
    public ActionState Action;
    public Order Input;
    public Waiting? Queue;
    public Attempt LastAttempt;
    public Duty Duty;
    public int MateId=-1,TaskUntil,Supply,Interceptor,Renew,Recall,HeatRise,StepUp,SnareGuard;
    public int Swing;
    public int ScorchUntil,Injured,Blind,Muted,RetreatUntil,Formation;
    public int BearingId=-1,BearingUntil,FlankId=-1,FlankEnd;
    public V Bearing,Course;
    public int Combo,Window,Link=-1,LinkEnd,Empowered,Parry,Catch,Guard,NoPush,Shield,ShieldEnd;
    public int Stunned,Rooted,Slow,Quick,Safe,Revealed,Invisible,Immune,ControlHits,ControlReset;
    public int MarkedBy=-1,MarkEnd,Tag,TagEnd,AltEnd,LastAction,Clock,NextThink;
    public V LinkAt,Anchor,LastMove;
    public int DrawFrom,Peak,Glide,Turn,ChainStep,ChainTime,MobileUntil,QuietUntil,SongBeat,BeatEnd;
    public V LastRun;
    internal int CrossReward;
    public int StoneRefill;
    public int DirectedBeat,StrongBeat;
    public Slot ReturnKey;
    public int ReturnEnd,Seals,StepWindow,StepUntil;
    public V StepAxis;
    public V Patrol,Decoy;
    public float NoticeScale=1;
    public bool Burrow;
    public int DecoyEnd,LureOwner=-1,LureGuest=-1;
    public float TravelBoost=1,Stride=1;
    public bool Split,Awake,Passive,Companion;
    public Scores Stats=new();
    public Unit(int id,Kind kind,int team,V at,Loadout build)
    {
        Id=id;Side=team;Build=build;At=Prev=Home=at;Name=Catalog.Name(kind);Kind=kind;
        if(Catalog.Playable(kind))
        {
            Kit=Catalog.Get(kind);
            Hp=MaxHp=Kit.Health;Speed=Kit.Speed;
        }
        else {Hp=MaxHp=1000;Speed=4;}
    }
    public bool Free(int t)=>Alive && Stunned<=t && Action.Ready;
    public bool InCombat(int t)=>t-Contact<300;
    public float Pace(int t)=>Speed*Stride*(Formation>t?.54f:1)*(DrawFrom>0?.47f:1)*MathF.Max(TravelBoost,Quick>t?1.26f:1)*(Slow>t?SnareGuard>t?.91f:.61f:1);
    public void Reset(V position,int now,bool fresh)
    {
        At=Prev=Home=position;
        Hp=MaxHp; Hidden=false;PhaseFloor=0;
        Action=default;Input=default;Queue=null;
        Duty=Duty.Free;TaskUntil=Supply=Interceptor=Renew=Recall=HeatRise=StepUp=SnareGuard=0;
        Swing=0;ScorchUntil=Injured=Blind=Muted=RetreatUntil=Formation=0;
        BearingId=FlankId=-1;BearingUntil=FlankEnd=0;Bearing=Course=default;
        Combo=Window=LinkEnd=Empowered=Parry=Catch=Guard=NoPush=Shield=ShieldEnd=0;
        Stunned=Rooted=Slow=Quick=Safe=Revealed=Invisible=Immune=ControlHits=ControlReset=0;
        MarkEnd=Tag=TagEnd=AltEnd=Expiry=0;
        Stride=TravelBoost=NoticeScale=1;DecoyEnd=0;LureOwner=LureGuest=-1;Gauge=0;Clock=0;
        CrossReward=0;
        StoneRefill=DirectedBeat=StrongBeat=0;ReturnKey=Slot.None;ReturnEnd=Seals=StepWindow=StepUntil=0;StepAxis=default;
        DrawFrom=Peak=Glide=Turn=ChainStep=ChainTime=MobileUntil=QuietUntil=SongBeat=BeatEnd=0;LastRun=default;Target=Slayer=Link=MarkedBy=LostAt=-1;
        Contact=LastHit=now-10000;SpawnTick=now;NextThink=now;
        Velocity=LastMove=default;
        if(fresh){ Array.Clear(Timers);Stats.Clear(); }
    }
}

public interface IGround
{
    V Path(Unit u,V from,V to);
    bool Visible(V from,V to);
    bool Hook(V at,out V anchor);
    bool Hook(V from,V to,out V anchor)=>Hook(to,out anchor);
}

// Empty training ground, optional hook posts and a soft rectangular boundary.
public sealed class Ring(float halfWidth=Ring.SideLimit,float halfDepth=Ring.EndLimit) : IGround
{
    public const float SideLimit=12,EndLimit=9,PostRangeSquared=.72f;
    public V[] Posts=[new(-8,-5),new(8,5)];
    public V Path(Unit u,V from,V to)=>V.Clamp(to,new(-halfWidth,-halfDepth),new(halfWidth,halfDepth));
    public bool Visible(V from,V to)=>true;
    public bool Hook(V at,out V anchor)=>Hook(at,at,out anchor);
    public bool Hook(V from,V to,out V anchor)=>Reach.FirstPost(Posts,PostRangeSquared,from,to,out anchor);
}
