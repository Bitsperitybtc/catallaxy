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
    Tempo, Sow, Daybreak, RecallBell, PerfectReturn, Canon, Harmony, Conduct, Anthem, RestNote, BreakVoice, March, Refrain,
    Sew, Knit, Knot, Rend, Critical, Twin, Elude, Slide, Unveil, Moonfall,
    Explode, Erupt, Raise, Strike, Whirl, Spring, Chord, Crumble, Gust, Roll, Orb, Orbhit, Shiver, Freeze, Thaw, Steam, Splash,
    Ricochet, Stick, Grasp, Beckon, Vault, Doom, Reap, Pinned, Hooked, Riposte, Steal, Coat, Envenom, Nightfall,
    Kindle, Zap, Suck, Encase, Release,
    Gird, Sunder, Sip, Discharge, Answer
}

public readonly record struct Flash(int Tick,Spark Spark,int Actor,int Target,V At,V Direction,
    int Amount=0,Slot Slot=Slot.None,int Step=0);

public enum FieldKind : byte
{
    Snare, Rune, Strand, Convergence, Prism, Crosswind, Ward, Surge, Dome,
    Trap, Heal, Echo, Song, Wall, Banner, Shadow, Brush, Pool, Flame, Tremor, Thorns, Steam,
    Tripwire, Footprints, Sightline, Beacon, Telltale, Resonance, Trail, Refrain, Mistune, Shockwave, Lullaby, Pollen, Rockfall, Harmonic,
    Escort, Screen, Shroud, Dark, Wire, Mirage, Scent, Search, Perch, Cover, Charge, Mender, Crossing, Overload, Missile, Scout, Flight, Refuge, Tracks, Latch, Veil, Blast, Volley, Feather, Cutmark, Standard, Fissure, Blossom, Seam, Knot, Slash,
    Essence, Eruption, Concord, Boulder, Ice, Mist,
    Moonblade, Phase, Venom, Reel, Dusk,
    Blaze, Scorch, Vortex, Shell, Current, Shock
}
public sealed class Field
{
    public FieldKind Kind;
    public Slot Source;
    public int Id,Owner,Born,End,Start,Power,Target=-1;
    public V A,B,Move;
    public float Radius;
    public int Health,Silenced,Exposed;
    internal int CommittedAt,Host; // Host: the field a current rests on
    public bool Flipped,Critical;
    public byte Sort; // element
    public Element Element=>(Element)Sort;
    public readonly HashSet<int> Seen=[];
    public bool Contains(V where)=>Battle.LineDistance(where,A,B)<=Radius;
    public bool Active(int tick)=>tick>=Start && tick<End && tick>=Silenced;
}
public enum ShotKind : byte { Basic, Chain, Shard, Arrow, Pierce, Longshot, Bell, Dagger, Spear, Bolt, Stone, Needle, Retreat, Fan, Javelin, Dart, Cinder, Turret, Manual, Riposte, EchoShard, Moonwave, Stitch, Ember, Magma, Mote, Orb, Crescent, Homing, Thread }
public sealed class Shot
{
    public ShotKind Kind;
    public Slot Source;
    public int Id,Owner,Target=-1,Power,End,Start,Bounces;
    internal int Venom; // stacks this blade carries on
    internal float Bend; // a held blade turns this much per tick
    internal int Turns;
    public V At,Velocity;
    public float Radius;
    public bool Pierces,Child,Critical;
    internal float Heat;
    internal bool Prompt,Fanned,Chipped;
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
    Loadout build;
    // Attributes are resolved once per change. A class without a sheet keeps
    // its plain loadout and an empty derived block.
    public Loadout Build
    {
        get=>build;
        set
        {
            build=value;
            if(!Catalog.Sheeted(Kind) || Kit==null)return;
            build=Sheet.Belongs(value,Kind)?value:Sheet.Veteran(Kind);
            int full=MaxHp;
            Traits=Derived.From(build,Kit);
            MaxHp=Traits.Health;Speed=Traits.Speed;
            Hp=full>0 && Hp>0?Math.Clamp((int)((long)Hp*MaxHp/full),1,MaxHp):Hp;
        }
    }
    public Derived Traits {get;private set;}
    // Nyra. Meters run to 100 and then guarantee one event. Nothing is rolled.
    public float CritMeter,FleeMeter;
    // Nyra and Thessa. The key held since DrawFrom and where it went down.
    public Slot Holding;
    public V Lead;
    // Up to five orbs, two bits each, the oldest in the lowest bits. The next
    // one takes the element of the last spell.
    public byte OrbCount,OrbFirst;
    public ushort OrbRow;
    public Element Attuned;
    // A target that was clicked out of reach. It is struck on arrival.
    public int WishTarget=-1,WishEnd;
    internal Slot WishSlot;
    internal bool WishAll,Igniting;
    internal int VolleyTarget,VolleyLeft,VolleyNext;
    internal Element? Encore;
    // Stones circling her, the pool her held key called up, and a drunk
    // flame that shortens the next charge.
    public byte Stones;
    public int StonesEnd,Well;
    public bool Eager;
    internal V Pointer;
    // Nyra. One soul per slain opponent. Death costs half of them.
    public byte Souls;
    public int Ambush,Hush,Coated,KnotUntil,KnotHits;
    // The key of the last technique. A thief makes exactly that one wait.
    internal Slot LastCast;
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
    public int[] Timers=new int[(int)Slot.Basic+1]; // Absolute end ticks, including basic and dodge.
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
    public int Stunned,Rooted,Slow,Quick,Safe,Revealed,Invisible,Immune,ControlHits,ControlReset,ShoveHits,ShoveReset,Jolt;
    public int Wet,WetFrom,ChillEnd,Frozen;
    internal int Brushed;
    public byte Chill;
    // Somebody else's ice keeps a figure sliding along this step.
    public V Drift;
    internal bool OnIce;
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
        Id=id;Side=team;this.build=build;At=Prev=Home=at;Name=Catalog.Name(kind);Kind=kind;
        if(Catalog.Playable(kind))
        {
            Kit=Catalog.Get(kind);
            Hp=MaxHp=Kit.Health;Speed=Kit.Speed;Build=build;
            if(Catalog.Sheeted(kind))Gauge=Traits.Sp;
        }
        else {Hp=MaxHp=1000;Speed=4;}
    }
    public bool Free(int t)=>Alive && Stunned<=t && Action.Ready;
    public bool InCombat(int t)=>t-Contact<300;
    public float Pace(int t)=>Speed*Stride*(Formation>t?.54f:1)*(DrawFrom>0?Kind==Kind.Nyra?t-DrawFrom<Battle.TapTime?1:.8f:Kind==Kind.Thessa?.7f:.47f:1)*MathF.Max(TravelBoost,Quick>t?1.26f:1)*
        MathF.Min(Slow>t?SnareGuard>t?.91f:.61f:1,ChillEnd>t?1-.15f*Chill:1);
    public void Reset(V position,int now,bool fresh)
    {
        At=Prev=Home=position;
        Hp=MaxHp; Hidden=false;PhaseFloor=0;
        Action=default;Input=default;Queue=null;
        Duty=Duty.Free;TaskUntil=Supply=Interceptor=Renew=Recall=HeatRise=StepUp=SnareGuard=0;
        Swing=0;ScorchUntil=Injured=Blind=Muted=RetreatUntil=Formation=0;
        BearingId=FlankId=-1;BearingUntil=FlankEnd=0;Bearing=Course=default;
        Combo=Window=LinkEnd=Empowered=Parry=Catch=Guard=NoPush=Shield=ShieldEnd=0;
        Stunned=Rooted=Slow=Quick=Safe=Revealed=Invisible=Immune=ControlHits=ControlReset=ShoveHits=ShoveReset=Jolt=Wet=WetFrom=Brushed=ChillEnd=Frozen=0;Chill=0;Drift=default;OnIce=false;
        MarkEnd=Tag=TagEnd=AltEnd=Expiry=0;
        Stride=TravelBoost=NoticeScale=1;DecoyEnd=0;LureOwner=LureGuest=-1;Gauge=Catalog.Sheeted(Kind)?Traits.Sp:0;Holding=Slot.None;Lead=default;OrbCount=OrbFirst=0;OrbRow=0;Attuned=Element.Fire;WishTarget=-1;WishEnd=VolleyLeft=0;WishSlot=Slot.None;Encore=null;Stones=0;StonesEnd=Well=0;Eager=false;Pointer=default;Clock=0;
        CritMeter=FleeMeter=0;LastCast=Slot.None;Ambush=Hush=Coated=KnotUntil=KnotHits=0;Souls=(byte)(fresh?0:Souls/2);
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
    // Something hard to bounce from, cling to or hide beside. Water and
    // chasms block walking but are not solid.
    bool Solid(V at)=>false;
    // Whether a leap may cross what lies between and land there.
    bool Vault(Unit u,V from,V to)=>false;
    // Water that stops feet, and any place where feet get wet.
    bool Deep(V at)=>false;
    bool Damp(V at)=>false;
}

// Empty training ground, optional hook posts and a soft rectangular boundary.
public sealed class Ring(float halfWidth=Ring.SideLimit,float halfDepth=Ring.EndLimit) : IGround
{
    public const float SideLimit=12,EndLimit=9,PostRangeSquared=.72f;
    public V[] Posts=[new(-8,-5),new(8,5)];
    // Broken walls of the yard. Empty for lessons that need a clear floor.
    public Barrier[] Ruins=[];
    // Shallow water. It wets whoever stands in it and can be frozen.
    public Reach[] Ponds=[];
    public static readonly Reach[] YardPonds=[new(new(4.6f,2.1f),new(6.3f,2.7f),1.5f)];
    public bool Damp(V p)
    {
        foreach(var pond in Ponds)if(pond.Contains(p))return true;
        return false;
    }
    public static readonly Barrier[] Yard=
    [
        new(new(-.4f,-5.3f),new(2.3f,.45f)),new(new(1.6f,5.6f),new(1.9f,.45f)),
        new(new(-8.2f,.6f),new(.45f,1.7f)),new(new(8.4f,-1.4f),new(.45f,1.9f))
    ];
    bool Inside(V p)=>Barrier.Any(Ruins,p);
    public bool Solid(V p)=>MathF.Abs(p.X)>halfWidth || MathF.Abs(p.Y)>halfDepth || Inside(p);
    public bool Vault(Unit u,V from,V to)=>!Solid(to);
    public V Path(Unit u,V from,V to)
    {
        V Clamp(V p)=>V.Clamp(p,new(-halfWidth,-halfDepth),new(halfWidth,halfDepth));
        if(Ruins.Length==0)return Clamp(to);
        int n=Math.Clamp((int)MathF.Ceiling(V.Distance(from,to)/.2f),1,200);
        V p=from,step=(to-from)/n;
        for(int i=0;i<n;i++)
        {
            var next=Clamp(p+step);
            if(!Inside(next))p=next;
            else if(!Inside(new(next.X,p.Y)))p.X=next.X;
            else if(!Inside(new(p.X,next.Y)))p.Y=next.Y;
            else break;
        }
        return p;
    }
    public bool Visible(V from,V to)=>!Barrier.Blocks(Ruins,from,to);
    public bool Hook(V at,out V anchor)=>Hook(at,at,out anchor);
    public bool Hook(V from,V to,out V anchor)=>Reach.FirstPost(Posts,PostRangeSquared,from,to,out anchor);
}
