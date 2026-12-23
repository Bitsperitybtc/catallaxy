#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using static System.MathF;
using V = System.Numerics.Vector2;

namespace Catallaxy.World;

// All times are absolute simulation ticks. Effects are visual evidence of decisions,
// never an input to hit detection. No Godot dependencies and no global time scale.
public sealed partial class Battle
{
    public const int Hz=60, Buffer=9;
    public int Now {get; private set;}
    int nextEffect;
    public IGround Ground;
    public readonly List<Unit> Actors=[];
    public readonly List<Field> Fields=[];
    public readonly List<Shot> Shots=[];
    public readonly List<Flash> Events=[];
    public bool Adventure;
    public bool Training;
    public Action<Unit,Attempt>? Trace;
    public Func<Unit,Unit,bool>? Hostile;
    public Action<Unit,Unit,int>? Damaged;
    public Battle(IGround? ground=null,int tick=0){Ground=ground??new Ring();Now=tick;}
    public static V Normal(V value,V fallback)=>Duel.Unit(value,fallback);
    public static V Side(V d)=>new(-d.Y,d.X);
    public static V Rotate(V d,float a)=>d*Cos(a)+Side(d)*Sin(a);
    public static V Limit(V from,V to,float reach)
    {
        var d=to-from;
        return d.LengthSquared()<=reach*reach?to:from+Normal(d,default)*reach;
    }
    public static float LineDistance(V p,V a,V b)
    {
        var d=b-a;
        float frac=V.Dot(p-a,d)/Max(.000001f,d.LengthSquared());
        return V.Distance(p,a+d*Math.Clamp(frac,0,1));
    }
    public static bool Arc(V at,V face,V point,float reach,float radians)
    {
        var delta=point-at;
        return delta.LengthSquared()<=reach*reach && V.Dot(Normal(delta,face),face)>=Cos(radians);
    }

    public Unit Spawn(Kind kind,int team,V at,Loadout? build=null)
    {
        var chosen=build??Loadout.Template(0);
        if(!chosen.Valid())throw new ArgumentException("Invalid loadout");
        var u=new Unit(Actors.Count,kind,team,at,chosen){SpawnTick=Now};
        Actors.Add(u);
        return u;
    }
    public Unit? At(int id)=>id>=0 && id<Actors.Count?Actors[id]:null;
    public bool Live(int id,[NotNullWhen(true)] out Unit? actor)
    {
        actor=At(id);return actor is {Alive:true};
    }
    public bool Enemies(Unit a,Unit b)=>a.Id!=b.Id && a.Alive && b.Alive && (Hostile?.Invoke(a,b)??(a.Side!=b.Side));
    public bool Ally(Unit a,Unit b)=>a.Side==b.Side && b.Alive && a.Alive && a.Id!=b.Id;
    public bool Sight(Unit a,Unit b)
    {
        if(!b.Alive || !Ground.Visible(a.At,b.At))return false;
        if(!Enemies(a,b) || V.DistanceSquared(a.At,b.At)<2.25f)return true;
        if(a.Blind>Now || (b.Revealed<=Now && b.Invisible>Now) || Veiled(a,b) || Dimmed(a,b))return false;
        return true;
    }
    public Unit? Nearest(Unit u,V aim,float radius,bool ally=false,int exclude=-1)
    {
        Unit? best=null;
        float min=radius*radius;
        foreach(var v in Actors)
        {
            if(v.Id==exclude || v.Id==u.Id || !v.Alive || u.Awake && (v.Companion || v.Pet))continue;
            float d=V.DistanceSquared(aim,v.At);
            if(d>min || !(ally?Ally(u,v):Enemies(u,v)) || !Sight(u,v))continue;
            if(!ally && u.Awake && u.Wild && (v.NoticeScale<=0 || d>radius*radius*v.NoticeScale*v.NoticeScale))continue;
            best=v; min=d;
        }
        return best;
    }
    public Field? Owned(Unit owner,FieldKind kind,int index=0)
    {
        foreach(var f in Fields)
            if(f.End>Now && f.Owner==owner.Id && f.Kind==kind && index--==0)return f;
        return null;
    }
    public void Purge(Unit owner)
    {
        for(int i=Shots.Count-1;i>=0;i--)if(Shots[i].Owner==owner.Id || Shots[i].Owner==owner.MateId)Shots.RemoveAt(i);
        for(int i=Fields.Count-1;i>=0;i--)if(Fields[i].Owner==owner.Id || Fields[i].Owner==owner.MateId)Fields.RemoveAt(i);
        foreach(var v in Actors)if(v.Owner==owner.Id)v.Hidden=true;
    }
    public void Emit(Spark spark,Unit u,V at,V dir=default,int amount=0,int target=-1,
        Slot slot=Slot.None,int step=-1)
    {
        Events.Add(new(Now,spark,u.Id,target,at,dir,amount,
            slot==Slot.None?Source(u):slot,step<0?(int)u.Action.Step:step));
    }

    void Report(Unit u,Order cmd,int arrived,int allowed,Outcome result)
    {
        u.LastAttempt=new(cmd.Number,arrived,allowed,result==Outcome.Started?Now:0,cmd.Cast,cmd.Aim,cmd.Selected,result);
        Trace?.Invoke(u,u.LastAttempt);
    }

    public ActionStep Next(Unit u,Slot slot)
    {
        if(u.Kind==Kind.Kael)
        {
            if(slot==Slot.Q && u.Window>Now)return (ActionStep)u.Combo;
            if(slot==Slot.E && u.LinkEnd>Now || slot==Slot.R && u.Empowered>Now ||
               slot==u.ReturnKey && slot!=Slot.None && u.ReturnEnd>Now ||
               u.Build.Technique(slot)==2 && Owned(u,FieldKind.Standard)!=null ||
               u.Build.Technique(slot)==3 && u.Guard>Now)return ActionStep.Follow;
        }
        if(u.Kind==Kind.Liora && slot==Slot.W && u.AltEnd>Now && Owned(u,FieldKind.Trap)!=null)return ActionStep.Follow;
        if(u.Kind==Kind.Nyra)return NextNight(u,slot);
        if(u.Kind==Kind.Thessa && (u.AltEnd>Now && Skilled(u,slot)==Art.Gale || u.Stones>0 && Skilled(u,slot)==Art.Rock))return ActionStep.Follow;
        if(u.Kind==Kind.Sera && (slot==Slot.E && u.AltEnd>Now && Owned(u,FieldKind.Resonance)!=null ||
           slot==Slot.R && Conductible(u,Now)))return ActionStep.Follow;
        if(u.Kind==Kind.Iven && (slot==Slot.E && u.AltEnd>Now && Pair(u,out _,out _) ||
            slot==Slot.Q && Owned(u,FieldKind.Prism)!=null ||
            slot==Slot.R && Owned(u,FieldKind.Dome)!=null))return ActionStep.Follow;
        return ActionStep.First;
    }
    // How long an early press is kept. Nyra chains short casts, so her window
    // spans a whole dash and no input inside it is thrown away.
    public static int Grace(Kind kind)=>Catalog.Sheeted(kind)?NightBuffer:Buffer;
    public int ReadyAt(Unit u,Slot slot,bool reactive,ActionStep step)
    {
        var a=u.Action;
        int available=Math.Max(u.Stunned,Now);
        if(Catalog.Sheeted(u.Kind))
        {
            if(!a.Ready)
            {
                var art=Casting(u);
                bool hook=u.Kind==Kind.Nyra && Skilled(u,slot)==Art.Hook;
                int free=a.Slot switch
                {
                    Slot.Dodge=>a.Start+10,Slot.Basic when slot==Slot.Basic=>a.End,Slot.Basic=>a.Impact+1,
                    // Every other recovery ends one tick after the blade has landed.
                    _ when art==Art.Rift=>a.End,
                    _ when Flying(u)=>a.Impact+1,
                    _ when reactive && u.Kind==Kind.Nyra=>Now,
                    _ when Dancing(u) && !hook=>a.End,
                    // A throw is let go early by leaving on the thread.
                    _ when hook && art==Art.Cut=>Now,
                    _=>a.Impact+1
                };
                available=Math.Max(available,Math.Min(a.End,free));
            }
            if(step!=ActionStep.Follow || u.Kind==Kind.Nyra && Skilled(u,slot)==Art.Cut)return Math.Max(available,u.Timers[(int)slot]);
            // A shadow has to arrive before anybody can trade places with it.
            return u.Kind==Kind.Nyra && Skilled(u,slot)==Art.Shade && Owned(u,FieldKind.Shadow) is {} own?Math.Max(available,own.Start+2):available;
        }
        if(u.Kind==Kind.Sera && slot==Slot.R && step==ActionStep.Follow && Conductible(u,Now))return available;
        if(a.Slot!=Slot.None)
        {
            bool rigid=a.Slot==Slot.Dodge || a.Slot==Slot.R || a.Step==ActionStep.Follow ||
                a.Slot==Slot.W && u.Kind==Kind.Kael && a.Step!=ActionStep.Counter;
            int cancel=rigid?a.End:reactive?Now:Math.Min(a.End,a.Impact+4);
            available=Math.Max(available,cancel);
        }
        if(u.Kind==Kind.Kael && slot==Slot.Q && a is {Slot:Slot.E,Step:ActionStep.Follow})
            available=Math.Max(Math.Max(Now,u.Stunned),a.Impact+1);
        if(u.Kind==Kind.Kael && slot==Slot.R && step==ActionStep.Follow)
            available=Math.Max(available,u.Empowered-Duel.UltDuration+27);
        if(u.Kind==Kind.Iven && slot==Slot.R && step==ActionStep.Follow && Owned(u,FieldKind.Dome) is {} dome)
            available=Math.Max(available,dome.Born+36);
        if(step!=ActionStep.Follow)available=Math.Max(available,u.Timers[(int)slot]);
        return available;
    }
    public Skill Description(Unit u,Slot slot,ActionStep step)
    {
        var spec=u.Kit!.SkillAt(slot,u.Build);
        if(u.Kind==Kind.Nyra)return NightSkill(u,slot,step,spec);
        if(u.Kind==Kind.Thessa)return SpellSkill(u,slot,step,spec);
        if(slot==Slot.Basic)return spec with {Reach=u.Kit.Reach,Rest=u.Kit.Interval};
        if(u.Kind==Kind.Kael)
        {
            if(slot==Slot.Q)
            {
                spec=step switch {
                    ActionStep.Second=>spec with {Name="Rückschwung",Action=u.Build.A>=2?"Gezeichnetes Ziel treffen, dann seitlich laufen für einen schnellen Schritt.":u.Build.A>=1?"Öffnet den Schnitt für 11 zusätzlichen Grundschaden.":"Weit ausholen und die Flanken treffen.",Impact=9,Duration=24,Reach=3.3f,Width=1.55f},
                    ActionStep.Third=>spec with {Name="Aufstieg",Action=u.Build.A==4?"Treffer nach vorn. Ein kurzer Nachstoß ist möglich.":"Hebt getroffene Gegner kurz aus den Angeln.",Impact=17,Duration=36,Reach=3.42f,Width=1},
                    ActionStep.Follow=>spec with {Name="Nachstoß",Action="Stich weit nach vorn. Quer dazu ausweichen.",Impact=10,Duration=25,Reach=4.5f,Width=.78f,Shape=Shape.Ray},
                    _=>spec
                };
                if(u.Empowered>Now) spec=spec with {Reach=spec.Reach+.77f};
            }
            if(step==ActionStep.Follow && slot!=Slot.Q)return SwordFollow(u,slot,spec);
            if(slot==Slot.W && u.Build.B>=4)return spec with {Name="Schutzfront",Action="Breite Deckung für dich und Verbündete hinter dir. Blockt mehrfach und verzichtet auf den Konter."};
        }
        if(u.Kind==Kind.Iven)return LoomSkill(u,slot,step,spec);
        if(u.Kind==Kind.Liora)
        {
            if(slot==Slot.R && u.Build.A==4)return spec with {Impact=69,Duration=90,Width=.53f};
            if(slot==Slot.Q && u.Build.C==4)
                return spec with {Shape=Shape.Ray,Name=$"Flug {1+(u.ChainTime>Now?u.ChainStep:0)}",Reach=10.4f,Impact=5,Duration=15,Rest=14};
            if(slot==Slot.W && step==ActionStep.Follow)return spec with {Name="Stolperlinie"};
        }
        if(u.Kind==Kind.Fenna && slot==Slot.R)
        {
            if(u.Build.B==4)return spec with {Name="Sternensucher",Shape=Shape.Disc,Reach=9.6f,Width=9.76f};
            if(u.Build.C==4)return spec with {Name="Hainwache",Shape=Shape.Disc,Reach=8.22f,Width=3.78f};
        }
        if(u.Kind==Kind.Tamo && slot==Slot.R)
        {
            if(u.Build.A==4)return spec with {Name="Sonnenbohrer",Shape=Shape.Ray,Reach=13.36f,Width=.78f,Impact=39,Duration=58};
            if(u.Build.B==4)return spec with {Name="Schanzwerk",Width=3.25f};
            if(u.Build.C==4)return spec with {Name="Versorgungsstelle",Width=3.84f};
        }
        if(u.Kind==Kind.Orren && slot==Slot.R && u.Build.B==4)
            return spec with {Name="Bresche",Reach=7.65f,Width=1.69f,Impact=32};
        if(u.Kind==Kind.Sera)return SongSkill(u,slot,step,spec);
        return spec;
    }

    // Only buffer the tail of recovery. A stored follow-up is never treated as a fresh cast.
    void Choose(Unit u,Order order)
    {
        int arrival=Now;
        var cmd=order;
        bool queued=order.Cast==Slot.None;
        if(queued)
        {
            if(u.Queue is not Waiting w)return;
            cmd=w.Order;arrival=w.Tick;
            if(w is {Step:ActionStep.Follow,Order.Cast:Slot.E} && u.Kind==Kind.Kael &&
               u.LinkEnd<=Now && Now-arrival<Buffer && HookInFlight(u))return;
            if(Now-arrival>Grace(u.Kind) || Next(u,cmd.Cast)!=w.Step && !Catalog.Sheeted(u.Kind))
            {
                u.Queue=null; Report(u,cmd,arrival,w.Earliest,Outcome.Expired); return;
            }
            if(Now<w.Earliest)return;
        }
        var slot=cmd.Cast;
        if(!queued && u.Kind==Kind.Kael && slot==Slot.E && u.LinkEnd<=Now && u.Stunned<=Now &&
           u.Rooted<=Now && u.Queue is not {Reactive:true} && HookInFlight(u))
        {
            u.Queue=new(cmd,arrival,Now+1,ActionStep.Follow,false);
            Report(u,cmd,arrival,Now+1,Outcome.Buffered);
            return;
        }
        if(!queued && u.Kind==Kind.Thessa && Skilled(u,slot)==Art.Bolt && Owned(u,FieldKind.Current) is {} current)
        {
            bool free=u.Stunned<=Now;
            if(free)Discharge(u,current);
            Report(u,cmd,Now,Now,free?Outcome.Started:Outcome.Locked);
            return;
        }
        if(!queued && slot==Slot.R && u.Kind==Kind.Sera && u.Action.Slot==Slot.R)
        {
            var result=Conduct(u,cmd.Aim);
            Report(u,cmd,Now,Now,result);
            return;
        }
        if(!queued && slot==Slot.R && CanReaim(u,Now))
        {
            u.Queue=null;
            ref var a=ref u.Action;
            u.Face=a.Direction=AngleAfterAdjustment(u,cmd.Aim);
            a.Step=ActionStep.Follow;
            a.Goal=a.Origin+a.Direction*ArrowRange;
            Report(u,cmd,Now,Now,Outcome.Started);
            Emit(Spark.Reaim,u,a.Origin,a.Direction);
            return;
        }
        var step=Next(u,slot);
        var spec=Description(u,slot,step);
        if(!queued && u.Queue is {Reactive:true} && !spec.Reactive)
        {
            Report(u,cmd,Now,Now,Outcome.Locked);return;
        }
        if(u.Kind==Kind.Nyra && Weave(u,cmd,step,spec,arrival)){u.Queue=null;return;}
        u.Queue=null;
        int allowed=ReadyAt(u,slot,spec.Reactive,step);
        bool landing=u.Kind==Kind.Kael && slot==Slot.Q && u.Action is {Slot:Slot.E,Step:ActionStep.Follow} leap &&
                     arrival>=leap.Start+3 && arrival<=leap.Impact && allowed<=leap.Impact+1;
        if(allowed>Now)
        {
            bool secondRune=u.Kind==Kind.Iven && slot==Slot.W && u.Action.Slot==Slot.W &&
                u.Timers[(int)slot]<=Now && Now>=u.Action.Start+7;
            bool canWait=allowed-Now<=Grace(u.Kind) && (!queued || Catalog.Sheeted(u.Kind) && Now-arrival<Grace(u.Kind)) && (Catalog.Sheeted(u.Kind) || u.Stunned<=Now) &&
                (Catalog.Sheeted(u.Kind) || u.Action.Ready || u.Action.Landed || spec.Reactive || landing || secondRune);
            if(canWait)u.Queue=new(cmd,arrival,allowed,step,spec.Reactive);
            Report(u,cmd,arrival,allowed,canWait?Outcome.Buffered:
                allowed==u.Timers[(int)slot]?Outcome.Cooldown:Outcome.Locked);
            return;
        }
        Outcome check=Validate(u,cmd,step);
        Report(u,cmd,arrival,Now,check);
        if(check!=Outcome.Started)return;
        if(u.Kind==Kind.Kael && slot==Slot.Q)cmd=cmd with {Charge=landing?100:0};
        Begin(u,cmd,spec,step);
    }

    public Outcome Validate(Unit u,Order cmd,ActionStep step)
    {
        if(!u.Alive || u.Kit==null)return Outcome.Dead;
        if(!cmd.Finite || cmd.Cast==Slot.None)return Outcome.Invalid;
        var slot=cmd.Cast;
        if(u.Rooted>Now && Description(u,slot,step).Shape==Shape.Dash)return Outcome.Locked;
        if(slot is Slot.A or Slot.S && !u.Build.Sheet)return Outcome.Invalid;
        int tech=slot is Slot.D or Slot.F ? u.Build.Technique(slot):-1;
        switch(u.Kind)
        {
            case Kind.Kael:
                if(slot==Slot.R && step!=ActionStep.Follow && (u.Gauge<100 || u.Empowered>Now))return Outcome.NoPower;
                if(slot==Slot.E && step==ActionStep.Follow && u.Link>=0 && !Live(u.Link,out _))return Outcome.NoTarget;
                if(tech==2)return ValidateStandard(u,cmd,step);
                break;
            case Kind.Nyra:return CheckNyra(u,cmd,step);
            case Kind.Thessa:return CheckThessa(u,cmd,step);
            case Kind.Fenna:return CheckFenna(u,cmd,step,tech);
            case Kind.Tamo:return CheckTamo(u,cmd,step,tech);
            case Kind.Sera:
                if((tech is 0 or 1 || slot==Slot.W) && At(cmd.Selected) is Unit chosen && chosen.Side==u.Side &&
                    (!chosen.Alive || !Sight(u,chosen) || V.Distance(u.At,chosen.At)>Description(u,slot,step).Reach))
                    return Outcome.NoTarget;
                if(slot==Slot.E && step==ActionStep.Follow && !CanReturn(u))return Outcome.Gap;
                if(tech==4 && V.DistanceSquared(u.At,ChoirStep(u,cmd.Aim))<.0225f)return Outcome.Gap;
                break;
            case Kind.Iven:
                return CheckWeave(u,cmd,step,tech);
        }
        return Outcome.Started;
    }

    void Begin(Unit u,Order cmd,Skill spec,ActionStep step)
    {
        var slot=cmd.Cast;
        if(u.Kind==Kind.Liora && slot==Slot.E && u.Action is {Slot:Slot.Q,Landed:false} bow)
        {
            // Release then leap is the reverse of a vault shot. Send the
            // committed arrow along its original line before leaving ground.
            LaunchWind(u,bow.Direction,bow.Charge,false);
        }
        if(u.Kind==Kind.Nyra)Release(u);
        V dir=Normal(cmd.Aim-u.At,u.Face);
        // Everybody rolls where they run. Thessa is thrown back by her own wind.
        bool gust=slot==Slot.Dodge && u.Kind==Kind.Thessa;
        if(slot==Slot.Dodge && !gust)dir=Normal(cmd.Move,dir);
        var origin=u.At;
        var goal=Limit(origin,cmd.Aim,spec.Reach);
        u.Action=new() {Slot=slot,Step=step,Target=cmd.Selected,Start=Now,Impact=Now+spec.Impact,End=Now+spec.Duration,
            Direction=dir,Origin=origin,To=origin,Goal=goal,Charge=cmd.Charge};
        if(slot==Slot.Basic && (u.Swing++&1)!=0)u.Action.Step=ActionStep.Second;
        if(slot==Slot.Basic && u.Kind==Kind.Nyra)
        {
            bool pounce=u.Ambush>Now;
            if(pounce || u.CritMeter+u.Traits.Crit>=100)u.Action.Step=pounce?ActionStep.Lunge:ActionStep.Third;
            if(Live(cmd.Selected,out var prey) && Enemies(u,prey))
            {
                u.Action.Direction=dir=Normal(prey.At-origin,dir);
                float gap=V.Distance(prey.At,origin)-1.5f;
                if(pounce && gap>0 && gap<3 && u.Rooted<=Now)u.Action.To=Ground.Path(u,origin,origin+dir*gap);
            }
        }
        if(slot==Slot.Basic && u.Kind==Kind.Thessa && Live(cmd.Selected,out var mark) && Enemies(u,mark))
            u.Action.Direction=dir=Normal(mark.At-origin,dir);
        if(u.Kind==Kind.Orren)u.Bearing=u.Face;
        u.Face=dir;u.LastAction=Now;
        if(u.Kind!=Kind.Nyra)u.Invisible=0;else if(slot!=Slot.Dodge)Flicker(u);
        if(slot is not (Slot.Dodge or Slot.Basic))u.LastCast=slot;
        if(slot!=Slot.Dodge && slot!=Slot.Basic)u.Contact=Now;
        if(slot!=Slot.Dodge)u.Safe=0;
        if(step!=ActionStep.Follow)u.Timers[(int)slot]=Now+spec.Rest;
        if(slot==Slot.Dodge)
        {
            u.Action.To=Tread(u,origin,origin+(gust?-dir:dir)*spec.Reach);
            u.Safe=Now+10;Emit(Spark.Dodge,u,origin,gust?-dir:dir);
            if(gust)Gust(u,dir);
        }
        else
        {
            if(slot!=Slot.Basic)
            {
                if(u.Kind==Kind.Kael)StartKael(u,cmd);
                if(u.Kind==Kind.Iven)StartIven(u,cmd);
                if(u.Kind==Kind.Liora)StartLiora(u,cmd);
                if(u.Kind==Kind.Sera)StartSera(u,cmd);
                if(u.Kind==Kind.Orren)StartOrren(u,cmd);
                if(u.Kind==Kind.Nyra)StartNyra(u,cmd);
                if(u.Kind==Kind.Thessa)StartThessa(u,cmd);
                if(u.Kind==Kind.Fenna)StartFenna(u,cmd);
                if(u.Kind==Kind.Tamo)StartTamo(u,cmd);
            }
            Emit(Spark.Windup,u,u.Action.Goal,dir);
        }
    }

    void Travel(Unit u)
    {
        if(u.Kind==Kind.Orren && u.Action.Slot==Slot.E)ChargeOrren(u);
        if(!u.Action.Landed && Leaping(u))Seek(u);
        var a=u.Action;
        if(a.Ready || u.Rooted>Now || u.Stunned>Now || a.Origin==a.To)return;
        if(u.Kind==Kind.Kael && a.Slot==Slot.E && a.Step==ActionStep.Follow && u.Build.C>=3 &&
           Now-a.Start>2 && Abs(V.Dot(Side(a.Direction),Normal(u.Input.Move,default)))>.67f)
        {
            if(u.Queue is Waiting stop && stop.Order.Cast==Slot.Q)
            {
                u.Queue=null;Report(u,stop.Order,stop.Tick,stop.Earliest,Outcome.Interrupted);
            }
            u.Action=default;u.Safe=0;Emit(Spark.Step,u,u.At);return;
        }
        if(!a.Landed && Aloft(u)){u.At=Arcing(a,Now,Leaping(u));return;}
        float t=Math.Clamp((Now-a.Start)/(float)Math.Max(1,(a.Slot==Slot.Dodge && a.Step!=ActionStep.Lunge?a.End:a.Impact)-a.Start),0,1);
        if(a.Landed && a.Slot!=Slot.Dodge)return;
        if(u.Kind is Kind.Fenna or Kind.Lynx && a.Slot==Slot.R)t=Math.Clamp((t-.58f)/.42f,0,1);
        if(u.Kind==Kind.Boar){RunBend(u);return;}
        if(u.Kind is Kind.Otter or Kind.Newt)t=Math.Clamp((t-.725f)/.275f,0,1);
        if(u.Kind is Kind.Stag or Kind.Ram)t=Math.Clamp((t-.613f)/.387f,0,1);
        if(u.Kind is Kind.Moss or Kind.Matriarch)t=Math.Clamp((t-.52f)/.48f,0,1);
        // A dash covers the same ground every tick, so its arrival can be read.
        var next=V.Lerp(a.Origin,a.To,Catalog.Sheeted(u.Kind)?t:t*t*(3-2*t));
        // A leaping player clears a raised wall. The charge of a beast ends there.
        u.At=u.Player?Tread(u,u.At,next):Walk(u,u.At,next);
    }
    // A committed strike can keep its upper-body recovery and cooldown
    // while the player resumes walking. This never grants an early recast.
    public static bool FreeFeet(Unit u,int now)
    {
        if(!u.Alive || u.Rooted>now || u.Stunned>now)return false;
        var a=u.Action;
        if(a.Ready || now>=a.End)return true;
        if(u.Kind==Kind.Iven && a.Slot is Slot.Q or Slot.W)return true;
        if(u.Kind==Kind.Sera && a.Slot is Slot.Q or Slot.W)return true;
        if(u.Kind==Kind.Kael && a is {Slot:Slot.R,Step:ActionStep.Follow,Landed:true,Target:>=0})
            return now>=a.Impact+3;
        if(u.Kind==Kind.Nyra)return a.Slot switch
        {
            Slot.Basic=>a.Landed && now>a.Impact,Slot.Dodge=>false,
            _=>!Aloft(u)
        };
        if(u.Kind==Kind.Thessa)return a.Landed && a.Slot!=Slot.Dodge && now>a.Impact;
        if(!a.Landed || a.Slot is Slot.Dodge or Slot.R)return false;
        if(u.Kind==Kind.Kael && a.Slot==Slot.W && a.Step!=ActionStep.Counter)return false;
        if(a.Slot==Slot.Basic)return now>a.Impact;
        if(a.Step==ActionStep.Follow && a.To!=a.Origin)return false;
        if(u.Kit!.SkillAt(a.Slot,u.Build).Shape is Shape.Self or Shape.Dash)return false;
        return now>=a.Impact+3;
    }
    public static bool InterruptsBasic(Unit u,Order cmd,int now)=>
        u.Action is {Slot:Slot.Basic,Landed:false} a && now<a.Impact &&
        (cmd.Edge==InputEdge.Stop || cmd.Edge==InputEdge.Move && !cmd.Attack && cmd.Cast==Slot.None);

    void Player(Unit u)
    {
        var cmd=u.Input;
        if(!cmd.Finite){ Report(u,cmd,Now,Now,Outcome.Invalid);cmd=default; }
        if(cmd.Edge==InputEdge.Stop)
        {
            u.Queue=null;
            if(u.Kind==Kind.Sera && u.Action.Slot==Slot.R)EndSinging(u);
            cmd=new(default,u.At,Number:cmd.Number);
        }
        if(InterruptsBasic(u,u.Input,Now) && u.Input.Finite)
        {
            // Moving before release trades the shot for immediate footwork.
            // There is no projectile or damage. On release the interval is final.
            var strike=u.Action;
            Emit(Spark.Cancel,u,u.At,strike.Direction,0,strike.Target);
            u.Action=default;
            u.Timers[(int)Slot.Basic]=Math.Min(u.Timers[(int)Slot.Basic],Now+5);
        }
        if(u.Kind==Kind.Liora)
        {
            bool drawn=u.DrawFrom>0;
            Draw(u,ref cmd);
            if(drawn && cmd.Cast==Slot.Q && InVault(u) && u.Build.C<4 &&
               Now>=u.Timers[(int)Slot.Q] && u.Stunned<=Now)
            {
                LooseInFlight(u,cmd);
                return;
            }
        }
        if(u.Kind==Kind.Tamo)Cool(u,cmd);
        if(Catalog.Sheeted(u.Kind))Gather(u,ref cmd);
        Choose(u,cmd);
        if(u.Kind==Kind.Orren)BraceStep(u,cmd);
        if(u.Kind==Kind.Sera && u.Action.Slot==Slot.R && u.Build.C==4 && cmd.Move!=default && u.Rooted<=Now)
            u.At=Ground.Path(u,u.At,u.At+Normal(cmd.Move,u.Face)*(.72f*u.Pace(Now)/Hz));
        if(u.Action.Slot==Slot.Basic && Now>=u.Action.Impact+(Catalog.Sheeted(u.Kind)?1:4) && cmd.Move!=default)u.Action=default;
        bool facing=false;
        if(u.Kind==Kind.Nyra && !u.Action.Ready && u.Stunned<=Now)
        {
            ref var a=ref u.Action;
            // A throw keeps the blade on its line while the feet move. The
            // dance follows the cursor. A swing follows its target.
            var art=Casting(u);
            facing=art is not Art.None && (Now<a.Impact+4 || art==Art.Dance);
            if(art==Art.Dance && cmd.Aim!=default)a.Direction=Normal(cmd.Aim-u.At,a.Direction);
            if(a.Slot==Slot.Basic && !a.Landed && Live(a.Target,out var prey) && Enemies(u,prey))
                u.Face=a.Direction=Normal(prey.At-u.At,a.Direction);
            if(facing)u.Face=a.Direction;
        }
        if((u.Free(Now) || Catalog.Sheeted(u.Kind) && u.Stunned<=Now && Loose(u)) && cmd.Attack && u.Holding==Slot.None && u.Queue==null && Now>=u.Timers[(int)Slot.Basic])
        {
            Begin(u,cmd with {Cast=Slot.Basic},Description(u,Slot.Basic,ActionStep.First),ActionStep.First);
            return;
        }
        if(cmd.Move==default || !FreeFeet(u,Now))
        {
            // Standing still does not help on somebody else's ice.
            if(u.Drift!=default && FreeFeet(u,Now))u.At=Walk(u,u.At,u.At+Skid(u,default));
            return;
        }
        var walk=Normal(cmd.Move,u.Face);
        if(u.DrawFrom<=0 && !facing)u.Face=u.Kind==Kind.Orren?TurnBy(u.Face,walk,.11f):walk;
        if(u.Kind==Kind.Nyra)u.Course=walk;
        if(CanCrossstep(u,walk,Now))
        {
            u.StepWindow=0;u.StepUntil=Now+8;
            Emit(Spark.Crossstep,u,u.At,walk,8,-1,Slot.Q);
        }
        V next=Walk(u,u.At,u.At+Skid(u,walk*StepPace(u,walk,Now)/Hz));
        if(u.Kind==Kind.Kael && u.Empowered<=Now)u.Gauge=Min(100,u.Gauge+1.32f*V.Distance(next,u.At));
        if(u.Kind==Kind.Liora)
        {
            Tension(u,next);
            if(u.DrawFrom>0)u.Face=Normal(cmd.Aim-next,u.Face);
        }
        if(u.Holding!=Slot.None)u.Face=Normal(cmd.Aim-next,u.Face);
        u.At=next;
    }
    void Resolve(Unit u)
    {
        ref var a=ref u.Action;
        if(u.Kind==Kind.Liora && a is {Slot:Slot.E,Step:ActionStep.Loose} && u.Stunned<=Now)
        {
            a.Step=ActionStep.Airshot;
            LaunchWind(u,u.Face,a.Charge,true);
        }
        if(u.Kind==Kind.Boar && a.Step==ActionStep.Lunge && !a.Landed && u.Stunned<=Now)Gore(u);
        if(u.Kind==Kind.Nyra && a.Landed && u.Stunned<=Now && Dancing(u))Whirl(u);
        if(a.Slot==Slot.None || a.Landed || Now<a.Impact || u.Stunned>Now)return;
        a.Landed=true;
        if(!u.Player){CreatureHit(u);return;}
        if(a.Slot==Slot.Dodge)return;
        if(a.Slot==Slot.Basic){BasicHit(u);return;}
        switch(u.Kind)
        {
            case Kind.Kael:KaelHit(u);break;
            case Kind.Iven:IvenHit(u);break;
            case Kind.Liora:LioraHit(u);break;
            case Kind.Sera:SeraHit(u);break;
            case Kind.Orren:OrrenHit(u);break;
            case Kind.Nyra:NyraHit(u);break;
            case Kind.Thessa:ThessaHit(u);break;
            case Kind.Fenna:FennaHit(u);break;
            case Kind.Tamo:TamoHit(u);break;
        }
    }
    void SpaceOut()
    {
        // Only displace a moving character. A stationary player cannot be pushed
        // through a gate or out of a channel by somebody walking into them.
        for(int i=0;i<Actors.Count;i++)
        {
            var a=Actors[i];
            if(!a.Alive || a.Prev==a.At || a.Safe>Now || a.Rooted>Now)continue;
            for(int j=0;j<Actors.Count;j++)
            {
                var b=Actors[j];
                if(i==j || !b.Alive || b.Safe>Now || b.Owner==i || a.Owner==j)continue;
                if(a.Kind is Kind.Stag or Kind.Ram or Kind.Newt or Kind.Boar && !a.Action.Ready && Now<=a.Action.Impact && b.Player)continue;
                if(a.Pet || b.Pet || Adventure && a.Side==1 && b.Side==1 && a.Player && b.Player)continue;
                V delta=a.At-b.At;
                float radius=a.Radius+b.Radius+.31f;
                if(delta.LengthSquared()>=radius*radius)continue;
                var dir=Normal(delta,Normal(a.Prev-b.At,-a.Face));
                a.At=Ground.Path(a,a.At,b.At+dir*radius);
            }
        }
    }

    public void Advance()
    {
        Now++;Events.Clear();
        Companions();
        int n=Actors.Count;
        for(int i=0;i<n;i++)
        {
            var u=Actors[i];
            if(!u.Alive)continue;
            u.Prev=u.At;
            if(u.Window<=Now)u.Combo=0;
            if(u.ShieldEnd<=Now)u.Shield=0;
            if(!u.Action.Ready && u.Action.End<=Now)u.Action=default;
        }
        for(int i=0;i<n;i++)
        {
            var u=Actors[i];
            if(!u.Alive)continue;
            Travel(u);
            if(u.Kind==Kind.Nyra)Breathe(u);
            if(u.Kind==Kind.Thessa)Tend(u);
            Thaw(u);
            if(u.Player)Player(u);else CreatureStep(u);
            u.LastMove=u.Input.Move;
            u.Input=default;
        }
        foreach(var u in Actors)
            if(u.Kind==Kind.Orren && u.Alive)HoldLine(u);
        // Every player gets the chance to guard on the contact tick, irrespective of id.
        // Rotating the first resolver removes a permanent tie advantage.
        for(int i=0;i<n;i++)
        {
            var u=Actors[(Now+i)%n];
            if(!u.Alive)continue;
            // A counter can cancel the caster while the same impact is
            // still visiting victims. Keep the original damage source.
            effectActor=u.Id;
            effectSource=u.Action.Slot;
            Resolve(u);
            effectActor=-1;
        }
        StepShots();
        StepFields();
        effectActor=-1;
        SpaceOut();
        for(int i=0;i<n;i++)
        {
            var u=Actors[i];
            u.Velocity=u.At-u.Prev;
            if(u.Expiry!=0 && u.Expiry<=Now)u.Hidden=true;
        }
    }
}
