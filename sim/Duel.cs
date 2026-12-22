using System;
using System.Collections.Generic;
using System.Numerics;
using static System.MathF;
using V = System.Numerics.Vector2;

namespace Catallaxy;

public enum Mode { Ready, Fighting, Won, Lost }
public enum Ability { None, Q, Guard, Chain, Awaken, Dash }
public enum Act
{
    Idle, Basic, Cut, Reverse, Lift, Parry, Counter, Hook, Pull, Dash, Awaken,
    Thrust, Sweep, Smash, Feint, Step, Stun, Down
}
public enum Cue { Hurl, Ricochet, Lodge, Homing, Barb, Nightfall, Riposte, Pilfer, Venom, Inferno, Thunder, Suction, Icebound, Shards, Kickoff, Execute, Phase, Slash, Dash, Cast, Hit, Hurt, Slam, Down, Win, Parry, Awaken, Tether, Warn, Bow, Gale, Chime, Cadence, Footsteps, Hush, Lullaby, Horn, Stone, Avalanche, Toll, Smith, Turn, Hiss, Barrage, Buckler, Ebony, Fold, Crescent, Whistle, Twin, Claw, Latch, Muzzle, Rotor, Blowoff, Timber, Breach, Pulley, Beacon, Summons, Coda, Hold, Clasp, RuneRise, RuneFall, Draw, FirstBell, Plate, Veil, Signal, Fracture, Cables, Unready, StepOrder, Challenge, Feint, Anchor, Crack, Slip, Shell, Sand, Heart, Pin, Cross, Vault, Vane, Flock, Loose, Loop, Bearing, Bird,
    Sweep, Reap, Upstroke, Pierce, Rebound, Windlass, Inlay, Uphold, Backlash, Riven, Splinter, Banner, Fetters, Brace, Strafe,
    Quartz, Stylus, Prism, Rain, Reserve, Echo, String, Spool, Gemlock, Gather, Glass, Descent, Tide, Helix, Dome, Breaking, Rift,
    Baton, Breath, Choir, Magnolia, Chandelier, Bronze, Peal, Overtone, Measure, Answer, ChoirBass, StrikeBell,
    Vow, Cantor, Antiphon, Pilgrim, Benediction, Rest, Release, Discord, Wingbeats, Lintel, PathChime,
    Nectar, Sneeze, Trot, Basket, Rattle, Snapper, Bobber, Harpoon, Satchel, Pearl, Clink,
    Stitch, Knot, Rip, Critical, Moonset,
    Ignite, Blast, Geyser, Quake, Whirl, Overture, Comet, Shield, Mote }
public readonly record struct Effect(Cue Cue,V At,V Direction,int Value=0);
public readonly record struct Command(V Move,V Aim,Ability Key=Ability.None,bool Attack=false);
public readonly record struct Motion(int Impact,int Duration,float Range=0,float Angle=0,int Damage=0);
public sealed class Fighter(V position,V face,int hp)
{
    public V Position=position, Face=face, Start=position, End=position;
    public readonly int MaxHp=hp;
    public int Health=hp, Frame, Flash;
    public Act Action;
    public Motion Motion;
    public float Phase => Frame/(float)Math.Max(Motion.Duration,1);
    public float Height => Action==Act.Stun ? Lift*Sin(PI*Phase) : 0;
    public float Lift;
    public bool Winding => Motion.Damage>0 && Frame<Motion.Impact;
    public void Begin(Act action,Motion motion,V direction,V end)
    {
        Action=action;
        Motion=motion;
        Face=direction;
        Frame=0;
        Start=Position;
        End=end;
    }
    public void Idle()=>Begin(Act.Idle,default,Face,Position);
}

public sealed class Duel(int seed=83)
{
    public const int Hz=60, GuardCd=162, ChainCd=228, DashCd=132, UltDuration=480;
    public readonly Fighter Kael=new(new(-4,.65f),V.Normalize(new(1,.35f)),560);
    public readonly Fighter Veyra=new(new(4,-.65f),V.Normalize(new(-1,.35f)),1350);
    public readonly List<Effect> Events=[];
    public readonly int[] Cooldown=new int[6];
    public int Combo,Window,Ult,Link,HookLife,Stop,Tick,Parries;
    public float Momentum;
    public Mode Mode;
    public V Hook,HookDir;
    public bool Empowered=>Ult>0;
    public bool Dodging=>Kael.Action is Act.Dash or Act.Pull && Kael.Frame<10;
    public bool Guarding=>Kael.Action==Act.Parry && Kael.Frame<(Empowered?19:13);
    public int QDelay=>Combo==0?105:21;
    readonly Random rng=new(seed);
    int wait=19,retreat,evadeLock,attacks,side=1,buffer,attackLock;
    V observed, queuedAim,queuedMove,velocity;
    Ability queued;

    public static V Bound(V p)=>p/Max(1,(p/new V(10.9f,8.5f)).Length());
    public static V Unit(V p,V fallback)=>p.LengthSquared()<.0001f?fallback:V.Normalize(p);
    static V Across(V v)=>new(-v.Y,v.X);
    static float Ease(float x)=>x*x*(3-2*x);
    void Emit(Cue cue,Fighter f,int amount=0)=>Events.Add(new(cue,f.Position,f.Face,amount));
    void Gain(float value) { if(!Empowered) Momentum=Min(100,Momentum+value); }

    void Strike(Act a,Motion m,V aim,float distance)
    {
        var k=Kael;
        if(Empowered)m=m with { Range=m.Range+.77f, Damage=(int)(m.Damage*1.35f) };
        k.Begin(a,m,aim,Bound(k.Position+aim*distance));
    }
    bool Use(Ability key,V aim,V move)
    {
        var k=Kael;
        int i=(int)key;
        if(key==Ability.None || Cooldown[i]>0 && !(key==Ability.Chain && Link>0))return false;
        if(k.Action!=Act.Idle)
        {
            // Cancel recovery with a skill, or trade the pending hit for an emergency defense.
            if(k.Action is Act.Dash or Act.Pull or Act.Awaken or Act.Parry or Act.Stun)return false;
            if(key is not (Ability.Guard or Ability.Dash) && k.Frame<=k.Motion.Impact+3)return false;
        }
        switch(key)
        {
            case Ability.Q:
                if(Combo==0)Strike(Act.Cut,new(10,26,3.15f,1.31f,61),aim,.49f);
                if(Combo==1)Strike(Act.Reverse,new(9,24,3.3f,1.55f,68),aim,.38f);
                if(Combo==2)Strike(Act.Lift,new(17,36,3.42f,1,92),aim,.84f);
                Combo=(Combo+1)%3;
                Window=Combo==0?0:100;
                Cooldown[i]=QDelay;
                break;
            case Ability.Guard:
                k.Begin(Act.Parry,new(0,30),aim,k.Position);
                Cooldown[i]=GuardCd;
                Emit(Cue.Cast,k);
                break;
            case Ability.Chain:
                if(Link>0)
                {
                    Link=0;
                    var dir=Unit(Veyra.Position-k.Position,k.Face);
                    var end=Veyra.Position-dir*Min(1.52f,V.Distance(k.Position,Veyra.Position));
                    k.Begin(Act.Pull,new(0,13),dir,Bound(end));
                    Emit(Cue.Dash,k);
                }
                else
                {
                    k.Begin(Act.Hook,new(5,18),aim,k.Position);
                    Cooldown[i]=Empowered?126:ChainCd;
                }
                break;
            case Ability.Awaken:
                if(Momentum<100 || Empowered)return false;
                Momentum=0; Ult=UltDuration; Combo=Window=0;
                Cooldown[(int)Ability.Q]=0;
                k.Begin(Act.Awaken,new(0,18),aim,k.Position);
                Emit(Cue.Awaken,k);
                break;
            case Ability.Dash:
                var d=Unit(move,aim);
                k.Begin(Act.Dash,new(0,14),d,Bound(k.Position+d*3.48f));
                Cooldown[i]=DashCd;
                Emit(Cue.Dash,k);
                break;
        }
        return true;
    }

    void Player(Command cmd)
    {
        var k=Kael;
        var aim=Unit(cmd.Aim-k.Position,k.Face);
        if(buffer>0 && Use(queued,Unit(queuedAim-k.Position,k.Face),queuedMove))buffer=0;
        else if(buffer>0)buffer--;
        // A move order after contact cancels the backswing, never the attack timer.
        if(k.Action==Act.Basic && k.Frame>=k.Motion.Impact+4 && cmd.Move!=default)k.Idle();
        if(k.Action!=Act.Idle)return;
        if(cmd.Attack && attackLock==0)
        {
            Strike(Act.Basic,new(9,25,2.77f,1.06f,38),aim,.16f);
            attackLock=33;
        }
        else if(cmd.Move!=default)
        {
            k.Face=Unit(cmd.Move,k.Face);
            var p=Bound(k.Position+k.Face*(Empowered?.118f:.098f));
            Gain(V.Distance(k.Position,p)*1.32f);
            k.Position=p;
        }
    }

    // Decisions use periodic observations of motion and the public combat state.
    // Once committed, the opponent cannot retarget a strike.
    void Rival()
    {
        var f=Veyra;
        if(f.Action!=Act.Idle)return;
        var delta=Kael.Position-f.Position;
        float range=delta.Length();
        bool low=f.Health<450;
        V dir=Unit(delta,f.Face);
        f.Face=dir;
        if(wait>0)wait--;
        if(retreat>0)
        {
            retreat--;
            var away=Bound(f.Position+(.75f*Across(dir)*side-dir)*.074f);
            if(V.Distance(away,Kael.Position)>range)f.Position=away;
            return;
        }
        if(Tick%7==0 && evadeLock==0 && range<6.4f &&
            (HookLife>0 || Kael.Action==Act.Lift && Kael.Frame>=6) && rng.Next(4)!=0)
        {
            V target=Bound(f.Position+Across(dir)*side*2.7f-dir*.94f);
            f.Begin(Act.Step,new(0,14),dir,target);
            Emit(Cue.Dash,f);
            evadeLock=188;
            return;
        }
        if(wait>0 || range>7.5f)
        {
            float approach=range>4.1f?1:range<2.8f?-.3f:.14f;
            f.Position=Bound(f.Position+(.081f*approach*dir+.047f*side*Across(dir)));
            return;
        }
        attacks++;
        side=rng.Next(2)==0?1:-1;
        V lead=Unit(delta+velocity*(low?13:7),dir);
        if(attacks>1 && range<4 && rng.Next(4)==0)
            f.Begin(Act.Feint,new(0,22),dir,Bound(f.Position+Across(dir)*side*1.4f));
        else if(range>4.2f || attacks%4==1)
        {
            float length=Math.Clamp(range+.24f,3.4f,7.8f);
            f.Begin(Act.Thrust,new(low?26:32,low?48:57,length,.82f,92),lead,Bound(f.Position+lead*(length-1.42f)));
        }
        else if(range>3.1f || attacks%3==0)
        {
            V target=Bound(Kael.Position+velocity*9);
            f.Begin(Act.Smash,new(low?38:45,75,2.5f,PI,138),lead,target);
        }
        else f.Begin(Act.Sweep,new(low?18:23,47,3.75f,2.28f,78),dir,f.Position);
        if(f.Action!=Act.Feint)Emit(Cue.Warn,f);
    }

    static void Advance(Fighter f)
    {
        if(f.Action==Act.Idle)return;
        f.Frame++;
        int impact=f.Motion.Impact;
        float blend=f.Action switch {
            Act.Thrust=>Math.Clamp(1+(f.Frame-impact)/8f,0,1),
            Act.Smash=>Math.Clamp(1+(f.Frame-impact)/20f,0,1),
            Act.Feint or Act.Step or Act.Pull or Act.Dash or Act.Stun=>f.Phase,
            _=>Math.Clamp(f.Frame/(float)Math.Max(impact,1),0,1)
        };
        f.Position=V.Lerp(f.Start,f.End,Ease(blend));

        if(f.Frame>=f.Motion.Duration)f.Idle();
    }

    public static bool Covers(Fighter attacker,V target)
    {
        var m=attacker.Motion;
        if(attacker.Action==Act.Smash)return V.Distance(target,attacker.End)<=m.Range;
        if(attacker.Action==Act.Thrust)
        {
            var v=target-attacker.Start;
            float along=V.Dot(v,attacker.Face);
            return along>=0 && along<=m.Range && Abs(V.Dot(v,Across(attacker.Face)))<=m.Angle;
        }
        var delta=target-attacker.Position;
        return delta.Length()<=m.Range && V.Dot(Unit(delta,attacker.Face),attacker.Face)>=Cos(m.Angle);
    }

    void Inflict(int damage,bool lift=false)
    {
        var f=Veyra;
        f.Health=Math.Max(0,f.Health-damage);
        f.Flash=8;
        Gain(damage*.27f);
        Emit(Cue.Hit,f,damage);
        Stop=lift?5:3;
        if(lift)
        {
            f.Lift=1.38f;
            f.Begin(Act.Stun,new(0,35),f.Face,Bound(f.Position+Kael.Face*.86f));
            wait=6;
        }
    }

    void Resolve()
    {
        var k=Kael;
        var f=Veyra;
        if(k.Frame==k.Motion.Impact && k.Action==Act.Hook)
        {
            Hook=k.Position; HookDir=k.Face; HookLife=24;
            Emit(Cue.Cast,k);
        }
        if(HookLife>0)
        {
            HookLife--; Hook+=HookDir*.4f;
            if(V.Distance(Hook,f.Position)<.75f)
            {
                Inflict(Empowered?65:32); HookLife=0; Link=97;
                Emit(Cue.Tether,f);
            }
        }
        if(k.Frame==k.Motion.Impact && k.Motion.Damage>0)
        {
            Emit(Cue.Slash,k);
            if(Covers(k,f.Position))Inflict(k.Motion.Damage,k.Action==Act.Lift);
        }
        if(f.Health==0 || f.Frame!=f.Motion.Impact || f.Motion.Damage==0)return;
        Emit(f.Action==Act.Smash?Cue.Slam:Cue.Slash,f);
        if(!Covers(f,k.Position) || Dodging)return;
        if(Guarding)
        {
            Parries++; Gain(30); Stop=6;
            Emit(Cue.Parry,k);
            f.Lift=0;
            f.Begin(Act.Stun,new(0,46),f.Face,f.Position);
            var dir=Unit(f.Position-k.Position,k.Face);
            Strike(Act.Counter,new(9,26,3.95f,1.6f,102),dir,Min(1.25f,Max(0,V.Distance(k.Position,f.Position)-1.4f)));
            return;
        }
        int hit=f.Motion.Damage;
        k.Health=Math.Max(0,k.Health-hit);
        Emit(Cue.Hurt,k,hit); k.Flash=10; Stop=4;
    }

    public void Step(Command cmd)
    {
        Events.Clear();
        if(Mode is Mode.Won or Mode.Lost)return;
        if(Mode==Mode.Ready)
        {
            if(cmd.Move==default && !cmd.Attack && cmd.Key==Ability.None)return;
            Mode=Mode.Fighting;
            observed=Kael.Position;
        }
        if(cmd.Key!=Ability.None)
        {
            queued=cmd.Key; queuedAim=cmd.Aim; queuedMove=cmd.Move; buffer=9;
        }
        if(Stop>0){Stop--;return;}
        Tick++;
        for(int i=1;i<Cooldown.Length;i++)if(Cooldown[i]>0)Cooldown[i]--;
        if(Kael.Flash>0)Kael.Flash--;
        if(Veyra.Flash>0)Veyra.Flash--;
        if(attackLock>0)attackLock--;
        if(evadeLock>0)evadeLock--;
        if(Ult>0)Ult--;
        if(Link>0)Link--;
        if(Window>0 && --Window==0)Combo=0;
        if(Tick%8==0)
        {
            velocity=(Kael.Position-observed)/8;
            observed=Kael.Position;
        }
        var last=Veyra.Action;
        Advance(Kael);
        Advance(Veyra);
        // Keep the full predicted lane, but stop the body a weapon length before
        // contact. A dodge through the line lets the attacker pass.
        var f=Veyra;
        if(f.Action==Act.Thrust && f.Winding && f.Motion.Impact-f.Frame<=8 &&
            !Dodging && Covers(f,Kael.Position))
        {
            float reach=Max(0,V.Dot(Kael.Position-f.Start,f.Face)-1.75f);
            if(reach<V.Distance(f.Start,f.End))
                f.End=Bound(f.Start+f.Face*reach);
        }
        if(last!=Act.Idle && Veyra.Action==Act.Idle)
        {
            wait=last==Act.Feint?1:rng.Next(8,24);
            retreat=last is Act.Sweep or Act.Smash?15:0;
        }
        Player(cmd);
        Rival();
        if(Kael.Action==Act.Idle && Veyra.Action is not (Act.Smash or Act.Thrust))
        {
            var v=Kael.Position-Veyra.Position;
            if(v.Length()<1.25f)Kael.Position=Bound(Veyra.Position+Unit(v,-Kael.Face)*1.25f);
        }
        Resolve();
        if(Kael.Health>0 && Veyra.Health>0)return;
        Mode=Kael.Health==0?Mode.Lost:Mode.Won;
        var fallen=Mode==Mode.Won?Veyra:Kael;
        fallen.Begin(Act.Down,new(0,1),fallen.Face,fallen.Position);
        Emit(Mode==Mode.Won?Cue.Win:Cue.Down,fallen);
    }
}
