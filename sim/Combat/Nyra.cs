#nullable enable
using System;
using System.Collections.Generic;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Nyra owns two moonblades, a shadow and a thread. Thrown blades bounce off
// anything solid, stay where they land and fly home through whoever stands in
// between. The shadow repeats what her blades do and trades places with her.
// The thread turns every wall, every lying blade and the shadow into a
// slingshot. Every kind of hit adds one phase to the moon above its victim, never the same kind twice.
public sealed partial class Battle
{
    // What fed the moon. One bit each.
    [Flags] enum Feed:byte { Throw=1,Return=2,Hook=4,Dance=8,Parry=16,Venom=32,Shade=64,Ambush=128 }

    // Share of life below which the leap kills outright.
    public static float Verdict(Unit u,Unit? v=null,int phase=0)=>
        (.07f+.006f*u.Build.Rank(Art.Rift)+.004f*u.Build.Rank(Art.Thread)+.025f*phase)*(v is {Elite:true}?.5f:v is {Boss:true}?0:1);

    // Range of the next swing. Chasing, the range ring and the hit share it.
    public static float SwingReach(Unit u,int now)=>u.Kind==Kind.Nyra?u.Traits.Reach+(u.Ambush>now?1.7f:0):u.Kind==Kind.Thessa?u.Traits.Reach:
        u.Kit!.Reach+(u.Kind==Kind.Kael && u.Empowered>now?.77f:0);
    static bool Touch(Unit v,V a,V b,float width)=>LineDistance(v.At,a,b)<=width+v.Radius;

    // ------------------------------------------------ the bar of both sheets
    public static Art Skilled(Unit u,Slot slot)=>u.Build.On(slot);
    public static int RankOf(Unit u,Slot slot)=>slot is Slot.Dodge or Slot.Basic || !u.Build.Sheet?1:u.Build.Rank(Skilled(u,slot));
    // The art behind the running action.
    public static Art Casting(Unit u)=>Skilled(u,u.Action.Slot);
    static bool Does(Unit u,Kind kind,Art art)=>u.Kind==kind && Casting(u)==art;
    static int Rested(Unit u,Art art)=>u.Build.Key(art) is not Slot.None and var key?u.Timers[(int)key]:int.MaxValue;
    static void Hasten(Unit u,Art art,int at)
    {
        if(u.Build.Key(art) is not Slot.None and var key)u.Timers[(int)key]=Math.Min(u.Timers[(int)key],at);
    }
    // Moving an art to another key takes its cooldown along.
    public static void Rearrange(Unit u,Loadout next)
    {
        if(u.Build.Sheet && next.Sheet)
        {
            var old=(int[])u.Timers.Clone();
            for(int i=1;i<=Loadout.Keys;i++)
                u.Timers[i]=next.On((Slot)i) is not Art.None and var art && u.Build.Key(art) is not Slot.None and var from?old[(int)from]:0;
        }
        u.Build=next;
    }
    public int Price(Unit u,Slot slot)=>Cost(u,slot,Next(u,slot));
    public static int Cost(Unit u,Slot slot,ActionStep step=ActionStep.First)
    {
        if(!Catalog.Sheeted(u.Kind) || step==ActionStep.Follow)return 0;
        var art=Skilled(u,slot);
        if(u.Kind==Kind.Thessa)return MageCost(u,art);
        return NightTable.Row(art).Cost;
    }

    // ---------------------------------------------------------------- state
    // Blades are counted where they are. Nothing can get out of step.
    public int InHand(Unit u)
    {
        int n=Hands;
        foreach(var f in Fields)if(f.Kind==FieldKind.Moonblade && f.Owner==u.Id && f.End>Now)n--;
        foreach(var s in Shots)if(s.Owner==u.Id && s.Kind is ShotKind.Crescent or ShotKind.Homing && !s.Child)n--;
        return Math.Max(0,n);
    }
    Field? Marked(Unit u,Unit v,FieldKind kind)
    {
        foreach(var f in Fields)
            if(f.Kind==kind && f.Owner==u.Id && f.Target==v.Id && f.End>Now)return f;
        return null;
    }
    public Field? Phase(Unit u,Unit v)=>Marked(u,v,FieldKind.Phase);
    public Field? Venom(Unit u,Unit v)=>Marked(u,v,FieldKind.Venom);
    // The shadow that already stands somewhere.
    public Field? Shadow(Unit u)=>Owned(u,FieldKind.Shadow) is {} f && f.Active(Now)?f:null;
    public Field? Dusk(V at)
    {
        foreach(var f in Fields)if(f.Kind==FieldKind.Dusk && f.Active(Now) && f.Contains(at))return f;
        return null;
    }
    // The dome cuts every line of sight except hers.
    bool Dimmed(Unit a,Unit b)
    {
        foreach(var f in Fields)
            if(f.Kind==FieldKind.Dusk && f.Active(Now) && f.Owner!=a.Id && f.Contains(a.At)!=f.Contains(b.At))return true;
        return false;
    }
    // Hauled along a thread. Hands are free, feet are not.
    public static bool Flying(Unit u)=>u.Kind==Kind.Nyra && u.Action is {Landed:false,Step:ActionStep.Lunge or ActionStep.Swat or ActionStep.Retreat} && Casting(u)==Art.Hook;
    static bool Dancing(Unit u)=>Does(u,Kind.Nyra,Art.Dance);
    static bool Leaping(Unit u)=>Does(u,Kind.Nyra,Art.Rift);
    static bool Aloft(Unit u)=>Flying(u) || Leaping(u);
    ActionStep NextNight(Unit u,Slot slot)=>Skilled(u,slot) switch
    {
        Art.Cut when InHand(u)==0=>ActionStep.Follow,
        Art.Shade when u.AltEnd>Now && Owned(u,FieldKind.Shadow)!=null=>ActionStep.Follow,
        Art.Hook when u.Window>Now=>ActionStep.Follow,
        Art.Rift when u.Empowered>Now=>ActionStep.Follow,
        _=>ActionStep.First
    };

    Skill NightSkill(Unit u,Slot slot,ActionStep step,Skill spec)
    {
        float haste=u.Traits.Haste;
        int Rest(int ticks)=>(int)(ticks*haste);
        int Lead(int ticks)=>Math.Max(3,(int)Round(ticks*u.Traits.Windup));
        if(slot==Slot.Basic)
        {
            int interval=(int)Round(u.Traits.Interval);
            return spec with {Reach=SwingReach(u,Now),Rest=interval,Impact=Math.Min(Lead(6),interval/3),Duration=interval};
        }
        // Her legs are the dodge. The roll itself is rare.
        if(slot==Slot.Dodge)return spec with {Rest=330-9*u.Build.Rank(Art.Paws)};
        int n=RankOf(u,slot);var art=Skilled(u,slot);var row=NightTable.Row(art);
        if(step==ActionStep.Follow && art==Art.Cut)
            return spec with {Name="Heimruf",Action="Beide Klingen fliegen zu dir zurück und schneiden alles auf dem Weg.",Shape=Shape.Self,Impact=2,Duration=16,Holds=false};
        if(step==ActionStep.Follow && art==Art.Shade)
            return spec with {Name="Platztausch",Action="Du und dein Schatten tauscht die Plätze.",Impact=2,Duration=12,Reach=40,Shape=Shape.Self,Holds=false};
        spec=spec with {Reach=row.Reach.At(n),Width=row.Width.At(n),Rest=Rest((int)row.Rest.At(n))};
        return art switch
        {
            // On the thread there is no time to hold anything. A press throws.
            Art.Cut=>spec with {Impact=Lead(5),Holds=!Flying(u)},
            Art.Shade=>spec with {Impact=Lead(4),Holds=!Flying(u)},
            Art.Hook=>spec with {Impact=Lead(4)},
            Art.Rift=>spec with {Impact=LeapTime,Duration=LeapTime+16},
            Art.Dance=>spec with {Duration=12+DanceHits(n)*DanceGap},
            Art.Dark=>spec with {Impact=Lead(6)},
            Art.Parry=>spec with {Duration=ParryTime(n)},
            Art.Steal=>spec with {Impact=Lead(5)},
            _=>spec
        };
    }

    // ---------------------------------------------------------------- terrain
    // The first thing solid enough to bounce from or to hold a hook. A wall or
    // a boulder raised by a Thessa counts as well.
    public bool Surface(V from,V dir,float reach,out V at,out V normal)
    {
        const float step=.12f;
        at=from;normal=-dir;
        int n=(int)Ceiling(reach/step);
        for(int i=1;i<=n;i++)
        {
            var p=from+dir*Min(reach,i*step);
            foreach(var f in Fields)
            {
                if(f.Kind==FieldKind.Boulder && f.Active(Now) && V.Distance(p,f.A)<f.Radius && V.Distance(at,f.A)>=f.Radius)
                {
                    normal=Normal(at-f.A,-dir);
                    return true;
                }
                if(!Rampart(f) || !f.Active(Now) || !Pierced(f,at,p))continue;
                normal=V.Dot(f.Move,dir)>0?-f.Move:f.Move;
                return true;
            }
            if(Ground.Solid(p))
            {
                V sum=default;
                for(int k=0;k<16;k++)
                {
                    float a=Tau*k/16;
                    V d=new(Cos(a),Sin(a));
                    if(!Ground.Solid(at+d*.45f))sum+=d;
                }
                normal=Normal(sum,-dir);
                if(V.Dot(normal,dir)>-.05f)normal=-dir;
                return true;
            }
            at=p;
        }
        return false;
    }

    // What the thread would find and where that takes her. The preview, the
    // bots and the flight read the same answer.
    public enum Snag:byte { Ground,Wall,Foe,Prey,Blade,Shade }
    public readonly record struct Route(Snag Grip,V Anchor,V Stand,V End,int Target);
    public Route Stride(Unit u,V aim)
    {
        var bare=Bare(u,aim);
        V at=bare.Anchor,dir=Normal(aim-u.At,u.Face);
        Unit? prey=null;float near=V.Distance(u.At,at);
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || v.Safe>Now || LineDistance(v.At,u.At,at)>.42f+v.Radius-.3f || !Sight(u,v))continue;
            float d=V.Distance(u.At,v.At);
            if(d<near){near=d;prey=v;}
        }
        if(prey!=null)
        {
            var stop=prey.At-dir*1.25f;
            return Small(prey)?new(Snag.Prey,prey.At,u.At,u.At,prey.Id):new(Snag.Foe,prey.At,stop,stop,prey.Id);
        }
        return bare;
    }
    // The same way without anybody on it. Its end is fixed with the press.
    Route Bare(Unit u,V aim)
    {
        float reach=ThreadReach(u.Build.Rank(Art.Hook));
        V dir=Normal(aim-u.At,u.Face);
        bool wall=Surface(u.At,dir,reach,out var at,out _);
        if(Anchored(u,u.At,wall?at:u.At+dir*reach) is {} own)
        {
            var hold=Ground.Path(u,u.At,own.A);
            return new(own.Kind==FieldKind.Shadow?Snag.Shade:Snag.Blade,own.A,hold,Onward(u,hold,aim),-1);
        }
        if(!wall)
        {
            var end=Landing(u,u.At+dir*(reach*.68f));
            return new(Snag.Ground,u.At+dir*reach,end,end,-1);
        }
        var stand=Ground.Path(u,u.At,at);
        return new(Snag.Wall,at,stand,Swing(u,stand,aim,out _),-1);
    }
    // Her own steel or shadow, the first one the line passes.
    Field? Anchored(Unit u,V from,V to)
    {
        Field? best=null;float near=float.MaxValue;V dir=Normal(to-from,u.Face);
        foreach(var f in Fields)
        {
            if(f.Owner!=u.Id || f.Kind is not (FieldKind.Moonblade or FieldKind.Shadow) || !f.Active(Now) ||
                V.Distance(f.A,u.At)<1.2f || LineDistance(f.A,from,to)>AnchorSnap)continue;
            float along=V.Dot(f.A-from,dir);
            if(along<near){near=along;best=f;}
        }
        return best;
    }
    // Pointing at the anchor means staying there, pointing past it flying on.
    V Onward(Unit u,V hold,V aim)=>V.Distance(hold,aim)<AnchorStop?hold:Swing(u,hold,aim,out _);
    static bool Small(Unit v)=>v.Wild && !v.Elite && !v.Boss;
    // From a wall she flies on towards the pointer. Pointing beyond the wall
    // means over it, everything else is open ground.
    V Swing(Unit u,V from,V aim,out bool over)
    {
        float length=Math.Clamp(V.Distance(from,aim),2.2f,SwingLength(u.Build.Rank(Art.Hook)));
        V dir=Normal(aim-from,-u.Face);
        over=false;
        if(Surface(from,dir,length+.4f,out var at,out var normal))
        {
            float gap=V.Distance(from,at);
            for(float d=gap+.5f;d<=gap+VaultDepth;d+=.15f)
            {
                var p=from+dir*d;
                if(Ground.Solid(p) || !Ground.Vault(u,from,p) || Stoned(p))continue;
                over=true;return p;
            }
            // Too thick. She pushes off and leaves the wall at an angle.
            if(gap<1.2f)dir=Normal(dir-1.6f*V.Dot(dir,normal)*normal,normal);
        }
        return Ground.Path(u,from,from+dir*length);
    }
    bool Stoned(V p)
    {
        foreach(var f in Fields)
            if(f.Active(Now) && (Rampart(f) && LineDistance(p,f.A,f.B)<.45f || f.Kind==FieldKind.Boulder && V.Distance(p,f.A)<f.Radius+.3f))return true;
        return false;
    }

    public Unit? Prey(Unit u,V aim,int selected,float reach)
    {
        if(!Live(selected,out var v) || !Enemies(u,v))v=Nearest(u,aim,1.88f);
        return v!=null && V.Distance(u.At,v.At)<=reach+v.Radius && Sight(u,v)?v:null;
    }
    // The path tolerance handles numerical drift along a wall, but the
    // requested landing point itself still has to be walkable.
    bool Accessible(Unit u,V place)=>(Ground is not Province world || world.CanLand(u,place)) &&
        Ground.Visible(u.At,place) &&
        V.DistanceSquared(Ground.Path(u,u.At,place),place)<.05f;
    // A click on a wall or behind a rock takes the last good spot on the way
    // instead of refusing the cast.
    public V Landing(Unit u,V place,bool over=false)
    {
        for(int i=0;i<=8;i++)
        {
            var p=V.Lerp(place,u.At,i/8f);
            if(Accessible(u,p) || over && !Ground.Solid(p) && Ground.Vault(u,u.At,p))return p;
        }
        return u.At;
    }

    // ---------------------------------------------------------------- moon
    void Feeding(Unit u,Unit v,Feed kind,int amount=1)
    {
        if(!v.Alive || v.Pet)return;
        var f=Phase(u,v);
        if(f==null)
        {
            f=Make(u,FieldKind.Phase,v.At,v.At,.5f,PhaseTime(u));
            f.Target=v.Id;f.Sort=0;
        }
        if(f.Health>=FullMoon || (f.Sort&(byte)kind)!=0)return;
        f.Sort|=(byte)kind;f.Health=Math.Min(FullMoon,f.Health+amount);f.End=Now+PhaseTime(u);
        f.Exposed=Now;
        Emit(Spark.Knit,u,v.At,default,f.Health,v.Id);
    }
    // A strike at arm's length breaks the full moon.
    bool Eclipse(Unit u,Unit v)
    {
        if(Phase(u,v) is not {Health:>=FullMoon} f)return false;
        f.End=Now;
        int n=u.Build.Rank(Art.Twin);
        float missing=(v.MaxHp-v.Hp)/(float)v.MaxHp;
        int power=(int)(Power(u,Art.Twin)*(1+missing));
        Emit(Spark.Knot,u,v.At,u.Face,n,v.Id);
        HitFrom(u,v,power,false,false,u.At);
        Refund(u,18);
        if(n>=5)Hasten(u,Art.Hook,Now+1);
        if(n>=10)
            foreach(var w in Actors)
                if(w!=v && Enemies(u,w) && V.Distance(w.At,v.At)<3.2f)Feeding(u,w,Feed.Ambush);
        return true;
    }
    // Every kill by her own hand. Creatures count for the reset, only a real
    // opponent leaves a soul.
    void Reap(Unit u,Unit v)
    {
        if(u.Kind!=Kind.Nyra || v.Pet)return;
        int n=u.Build.Rank(Art.Thread);
        if(v.Player || v.Elite || v.Boss || v.Kind==Kind.Trainer)u.Souls=(byte)Math.Min(SoulCap,u.Souls+1);
        if(n>0)Heal(u,u,(int)(u.MaxHp*.006f*n));
        if(n>=5)Refund(u,30);
        if(n>=10)Hasten(u,Art.Hook,Now+1);
        if(Skilled(u,Source(u))==Art.Rift)
        {
            u.Empowered=Now+600;
            if(u.Build.Rank(Art.Rift)>=10)u.Invisible=u.Quick=u.Hush=u.Ambush=Now+90;
        }
        Emit(Spark.Reap,u,v.At,default,u.Souls,v.Id);
    }

    // ----------------------------------------------------------------- venom
    void Envenom(Unit u,Unit v,int stacks)
    {
        if(!v.Alive || v.Pet || stacks<=0)return;
        int n=u.Build.Rank(Art.Venom);
        var f=Venom(u,v);
        if(f==null)
        {
            f=Make(u,FieldKind.Venom,v.At,v.At,.5f,240);
            f.Target=v.Id;f.Source=u.Build.Key(Art.Venom);
        }
        int before=f.Health;
        f.Health=Math.Min(VenomCap,before+stacks);f.End=Now+240;
        if(f.Health==before)return;
        f.Exposed=Now;
        Emit(Spark.Envenom,u,v.At,default,f.Health,v.Id);
        if(f.Health==VenomCap && n>=10)Feeding(u,v,Feed.Venom);
    }
    void Coat(Unit u,Unit v,int stacks=1){if(u.Coated>Now)Envenom(u,v,stacks);}
    void Fester(Unit u,Field f,Unit v)
    {
        int n=u.Build.Rank(Art.Venom);
        f.A=f.B=v.At;
        if(n>=4 && f.Health>=VenomCap)v.Slow=Math.Max(v.Slow,Now+4);
        if((Now-f.Born)%VenomBeat!=0 || v.Safe>Now || v.Invulnerable)return;
        V at=v.At;int stacks=f.Health;
        v.Contact=u.Contact=Now;
        ApplyLoss(u,v,Math.Max(1,(int)(ContestPower(u,v,(int)(Power(u,Art.Venom)*stacks))*(1-v.Traits.Defence))),v.At);
        if(v.Alive)return;
        f.End=Now;
        if(n<7)return;
        foreach(var w in Actors)if(Enemies(u,w) && V.Distance(w.At,at)<3.4f)Envenom(u,w,stacks);
    }

    // ---------------------------------------------------------------- casting
    // A swing may follow any landed technique except the storm, a roll and R.
    bool Loose(Unit u)=>u.Action is {Landed:true,Slot:>=Slot.Q and <=Slot.S} a && Now>a.Impact && !Dancing(u) &&
        !(Casting(u)==Art.Rift);

    // Techniques that overlap. While the thread carries her, blades, shadow,
    // poison, mist and darkness all work in mid-air.
    bool Weave(Unit u,Order cmd,ActionStep step,Skill spec,int arrival)
    {
        var slot=cmd.Cast;var art=Skilled(u,slot);
        // The hook lands where it was aimed. Pressed again before the wall is
        // reached, it takes the new pointer for the way on.
        if(art==Art.Hook && Steering(u) && u.Stunned<=Now)
        {
            u.LinkAt=Exit(u,cmd.Aim);
            Report(u,cmd,arrival,Now,Outcome.Started);
            return true;
        }
        if(!Flying(u) || u.Stunned>Now || art is not (Art.Cut or Art.Shade or Art.Veil or Art.Venom or Art.Dark or Art.Steal))return false;
        if(step!=ActionStep.Follow && u.Timers[(int)slot]>Now || Validate(u,cmd,step)!=Outcome.Started)return false;
        if(step==ActionStep.Follow && art==Art.Shade && Shadow(u)==null)return false;
        var held=u.Action;
        V dir=Normal(cmd.Aim-u.At,u.Face);
        u.Action=new(){Slot=slot,Step=step,Target=cmd.Selected,Start=Now,Impact=Now,End=Now+1,Landed=true,
            Direction=dir,Origin=u.At,To=u.At,Goal=Limit(u.At,cmd.Aim,spec.Reach),Charge=cmd.Charge};
        if(step!=ActionStep.Follow)u.Timers[(int)slot]=Now+spec.Rest;
        u.Contact=Now;u.LastCast=slot;
        Flicker(u);
        effectActor=u.Id;effectSource=slot;
        StartNyra(u,cmd);NyraHit(u);
        effectActor=-1;
        // A swap takes her off the thread. Everything else rides along.
        u.Action=art==Art.Shade && step==ActionStep.Follow?default:held;
        Report(u,cmd,arrival,Now,Outcome.Started);
        return true;
    }
    public static bool Steering(Unit u)=>Flying(u) && u.Action.Step==ActionStep.Swat;
    // Where she would land if she left the wall she is flying to that way.
    public V Exit(Unit u,V aim)=>u.Action.Target==OwnAnchor?Onward(u,u.Action.To,aim):Swing(u,u.Action.To,aim,out _);
    const int OwnAnchor=-2;
    // Mist does not end with a blow. It only shows her for a moment.
    void Flicker(Unit u,int ticks=30)
    {
        if(u.Invisible>Now)u.Revealed=Math.Max(u.Revealed,Now+ticks);
    }
    // Leaving in the middle of a throw lets the blade go at once.
    void Release(Unit u)
    {
        if(u.Action.Landed || Casting(u)!=Art.Cut)return;
        u.Action.Landed=true;
        effectActor=u.Id;effectSource=u.Action.Slot;
        NyraHit(u);
        effectActor=-1;
    }

    Outcome CheckNyra(Unit u,Order cmd,ActionStep step)
    {
        if(cmd.Cast is Slot.Dodge or Slot.Basic)return Outcome.Started;
        var art=Skilled(u,cmd.Cast);
        if(RankOf(u,cmd.Cast)==0)return Outcome.Unlearned;
        if(u.Gauge<Cost(u,cmd.Cast,step))return Outcome.NoPower;
        if(art is Art.Rift or Art.Hook && u.Rooted>Now)return Outcome.Locked;
        if(art==Art.Steal && Prey(u,cmd.Aim,cmd.Selected,Description(u,cmd.Cast,step).Reach)==null)return Outcome.NoTarget;
        if(art==Art.Cut && step==ActionStep.Follow && Owned(u,FieldKind.Moonblade)==null &&
            !Shots.Exists(s=>s.Owner==u.Id && s.Kind==ShotKind.Crescent && !s.Child))return Outcome.NoTarget;
        if(art==Art.Shade && step==ActionStep.Follow)
        {
            if(u.Rooted>Now)return Outcome.Locked;
            if(Shadow(u) is not {} shade || !Swappable(u,shade.A))return Outcome.NoTarget;
        }
        return Outcome.Started;
    }
    bool Swappable(Unit u,V at)=>Accessible(u,at) || !Ground.Solid(at) && Ground.Vault(u,u.At,at);

    void StartNyra(Unit u,Order cmd)
    {
        ref var a=ref u.Action;
        u.Gauge-=Cost(u,a.Slot,a.Step);
        switch(Casting(u))
        {
            case Art.Cut when a.Step!=ActionStep.Follow:a.Goal=Limit(u.At,cmd.Aim,14);Hurry(ref a);return;
            case Art.Shade when a.Step!=ActionStep.Follow:
                bool mirrored=a.Charge>=TapTime;
                if(mirrored)u.Anchor=Centre(u,cmd.Aim);
                a.Goal=Landing(u,mirrored?2*u.Anchor-u.At:a.Goal,true);Hurry(ref a);
                return;
            case Art.Hook:
                var way=Bare(u,cmd.Aim);
                u.Window=0;a.Goal=way.Anchor;u.LinkAt=way.End;return;
            case Art.Steal:
                if(Prey(u,cmd.Aim,cmd.Selected,Description(u,a.Slot,a.Step).Reach) is {} prey)
                {
                    a.Target=prey.Id;a.Goal=prey.At;a.Direction=u.Face=Normal(prey.At-u.At,u.Face);
                }
                return;
            case Art.Parry:u.Parry=Now+ParryTime(RankOf(u,a.Slot));return;
            case Art.Rift:
                a.Goal=a.To=Landing(u,a.Goal,true);a.Target=-1;
                u.Safe=Now+LeapTime;u.Empowered=0;
                Emit(Spark.Moonfall,u,a.Goal,a.Direction,RankOf(u,a.Slot));
                return;
        }
    }
    // The time a key was down has been wind-up already. A quick tap leaves the
    // hand exactly as early as if the press itself had thrown.
    void Hurry(ref ActionState a){if(a.Charge>0)a.Impact=Math.Max(Now+2,a.Impact-a.Charge);}
    // The point a mirrored shadow keeps between itself and her.
    public V Centre(Unit u,V aim)=>Limit(u.At,aim,NightTable.Row(Art.Shade).Reach.At(u.Build.Rank(Art.Shade))*.5f);
    // While she hangs in the moon the circle follows the pointer.
    void Seek(Unit u)
    {
        ref var a=ref u.Action;
        if(Now-a.Start>MoonAim || !u.Input.Finite || u.Input.Aim==default)return;
        float reach=NightTable.Row(Art.Rift).Reach.At(RankOf(u,a.Slot));
        a.Goal=a.To=Landing(u,Limit(a.Goal,Limit(a.Origin,u.Input.Aim,reach),MoonTrack),true);
    }
    // Everything of hers that will join a fall at this place.
    public List<Field> Answering(Unit u,V at)
    {
        var all=new List<Field>();
        foreach(var f in Fields)
            if(f.Owner==u.Id && f.Kind is FieldKind.Moonblade or FieldKind.Shadow && f.Active(Now) && V.Distance(f.A,at)<=CallReach)all.Add(f);
        return all;
    }
    public static float AnswerRadius(Field f)=>f.Kind==FieldKind.Shadow?ShadeFall:BladeLeap;
    // She hangs in the moon first, then falls. On the thread the start is soft
    // and the end is fast, so arriving feels like a snap.
    static V Arcing(ActionState a,int now,bool leap)
    {
        float t=(now-a.Start)/(float)Math.Max(1,a.Impact-a.Start);
        if(leap)t=Math.Clamp((now-a.Start-MoonAim)/(float)(LeapTime-MoonAim-6),0,1);
        else t=Math.Clamp(t,0,1)*(.72f+.28f*Math.Clamp(t,0,1));
        return V.Lerp(a.Origin,a.To,Math.Clamp(t,0,1));
    }

    void NyraHit(Unit u)
    {
        ref var a=ref u.Action;
        var s=Description(u,a.Slot,a.Step);
        int n=RankOf(u,a.Slot);
        V d=a.Direction;
        switch(Casting(u))
        {
            case Art.Cut when a.Step==ActionStep.Follow:Recall(u);break;
            case Art.Cut:
                if(InHand(u)==0)break;
                bool placed=a.Charge>=TapTime;
                float slant=placed?Slant(u.At,u.Lead,a.Goal):0;
                Throw(u,u.At,placed?Curve(u.At,a.Goal,slant,s.Reach):new(d,0,0),s,Power(u,Art.Cut),false);
                // The shadow bends the other way, so both close on one spot.
                if(Shadow(u) is {} twin)
                    Throw(u,twin.A,placed?Curve(twin.A,a.Goal,-slant,s.Reach):new(Normal(a.Goal-twin.A,d),0,0),s,Power(u,Art.Cut)*ShadeShare(u.Build.Rank(Art.Shade)),true);
                // The throw resets the hand. Strike, throw, strike is one motion.
                u.Timers[(int)Slot.Basic]=Math.Min(u.Timers[(int)Slot.Basic],Now+1);
                break;
            case Art.Shade when a.Step==ActionStep.Follow:Trade(u,n);break;
            case Art.Shade:
            {
                if(Owned(u,FieldKind.Shadow) is {} old)old.End=Now;
                int run=(int)Ceiling(V.Distance(u.At,a.Goal)/ThreadSpeed);
                var shade=Make(u,FieldKind.Shadow,a.Goal,a.Goal,.59f,ShadeTime(n),0,run);
                shade.Health=1;shade.Move=default;shade.B+=d*.05f;shade.Sort=(byte)(a.Charge>=TapTime?1:0);u.AltEnd=shade.End;
                Emit(Spark.Ping,u,a.Goal,a.Goal-u.At,run);
                break;
            }
            case Art.Hook:
                if(a.Step is ActionStep.First or ActionStep.Follow)
                {
                    // Thrown along the line that was shown, whatever her feet did since.
                    Emit(Spark.Beckon,u,u.At,d,n,step:1);
                    Fire(u,ShotKind.Thread,a.Origin,d,ThreadSpeed,V.Distance(a.Origin,a.Goal)+.3f,.42f,(int)Power(u,Art.Hook),slot:a.Slot);
                }
                else Arrive(u,n);
                break;
            case Art.Rift:Crash(u,s,n);break;
            case Art.Dance:Whirl(u);break;
            case Art.Veil:
                u.Invisible=u.Quick=u.Ambush=u.Hush=Now+VeilTime(n);u.Revealed=0;
                if(n>=4)u.Rooted=u.Slow=0;
                if(n>=7)
                {
                    var copy=Make(u,FieldKind.Mirage,u.At,u.At,.6f,110);
                    copy.Health=1;copy.Move=Normal(u.Course,d)*(u.Speed/Hz);
                }
                Emit(Spark.Unveil,u,u.At,d,n);
                break;
            case Art.Dark:
                if(Owned(u,FieldKind.Dusk) is {} dome)dome.End=Now;
                var dusk=Make(u,FieldKind.Dusk,a.Goal,a.Goal,s.Width,DuskTime(n));
                dusk.Health=n;
                Emit(Spark.Nightfall,u,a.Goal,d,n);
                break;
            case Art.Steal:Snatch(u,n);break;
            case Art.Venom:
                u.Coated=Now+CoatTime(n);
                Emit(Spark.Coat,u,u.At,d,n);
                if(Shadow(u) is not {} poison)break;
                Emit(Spark.Coat,u,poison.A,d,n,step:1);
                foreach(var v in Actors)if(Enemies(u,v) && v.Safe<=Now && V.Distance(v.At,poison.A)<=CoatRange+v.Radius)Envenom(u,v,1);
                break;
        }
    }

    // ---------------------------------------------------------------- blades
    // How a blade leaves the hand. A held throw turns by the same small angle
    // every tick and stays lying where the pointer was.
    public readonly record struct Arcs(V Direction,float Bend,int Ticks);
    // The angle between the way to the goal and the point first aimed at.
    public static float Slant(V from,V lead,V goal)
    {
        V axis=Normal(goal-from,V.UnitX),first=Normal(lead-from,axis);
        float a=Atan2(V.Dot(first,Side(axis)),V.Dot(first,axis));
        return Abs(a)<.06f?0:Math.Clamp(a,-BladeSweep,BladeSweep);
    }
    public static Arcs Curve(V from,V goal,float slant,float reach)
    {
        V axis=Normal(goal-from,V.UnitX);
        float longer=slant==0?1:slant/Sin(slant),far=Math.Clamp(V.Distance(from,goal),NearThrow,reach/longer);
        int n=Math.Max(2,(int)Round(far*longer/BladeSpeed));
        float bend=-2*slant/n;
        return new(Rotate(axis,slant+bend*.5f),bend,n);
    }
    // The way of a throw, tick by tick, as FlyBlade will take it.
    public List<V> Flight(Unit u,V from,Arcs arc,float reach)
    {
        var line=new List<V>{from};
        V at=from,way=arc.Direction*BladeSpeed;
        int bounces=0,most=Bounces(u.Build.Rank(Art.Cut)),turns=arc.Bend==0?0:arc.Ticks,left=arc.Ticks>0?arc.Ticks:(int)Ceiling(reach/BladeSpeed);
        for(;left>0 && line.Count<90;left--)
        {
            V dir=Normal(way,arc.Direction);
            if(Surface(at,dir,BladeSpeed,out var hit,out var normal))
            {
                line.Add(at=hit);
                if(bounces++>=most)break;
                way=(dir-2*V.Dot(dir,normal)*normal)*BladeSpeed;turns=0;left=Math.Max(left,12);
                continue;
            }
            line.Add(at+=way);
            if(--turns>0)way=Rotate(way,arc.Bend);
        }
        return line;
    }
    void Throw(Unit u,V from,Arcs arc,Skill s,float power,bool echo)
    {
        Emit(Spark.Cut,u,from,arc.Direction,u.Build.Rank(Art.Cut));
        var shot=Fire(u,ShotKind.Crescent,from,arc.Direction,BladeSpeed,s.Reach,s.Width,(int)power,true,echo,slot:u.Action.Slot);
        if(arc.Ticks==0)return;
        shot.Bend=arc.Bend;shot.Turns=arc.Bend==0?0:arc.Ticks;shot.End=Now+arc.Ticks;
    }
    void Recall(Unit u)
    {
        foreach(var f in Fields)
        {
            if(f.Kind!=FieldKind.Moonblade || f.Owner!=u.Id || f.End<=Now)continue;
            f.End=Now;Home(u,f.A);
        }
        // A blade still in the air turns around on the spot.
        for(int i=Shots.Count-1;i>=0;i--)
        {
            var s=Shots[i];
            if(s.Owner!=u.Id || s.Kind!=ShotKind.Crescent || s.Child)continue;
            Shots.RemoveAt(i);Home(u,s.At);
        }
        Emit(Spark.Beckon,u,u.At,u.Face,u.Build.Rank(Art.Cut),step:0);
    }
    void Home(Unit u,V from)=>Fire(u,ShotKind.Homing,from,Normal(u.At-from,-u.Face),HomeSpeed,120,.42f,(int)ReturnPower(u),true,slot:u.Build.Key(Art.Cut));
    void Stick(Unit u,Shot s,V at,bool wall)
    {
        if(s.Child)return;
        if(u.Build.Rank(Art.Dark)>=10 && Dusk(at) is {} night && night.Owner==u.Id){Home(u,at);return;}
        var f=Make(u,FieldKind.Moonblade,at,at,.5f,BladeRest);
        f.Move=Normal(s.Velocity,u.Face);f.Flipped=wall;
        Emit(Spark.Stick,u,at,f.Move,wall?1:0);
    }
    void Catch(Unit u,V at,bool air)
    {
        Hasten(u,Art.Cut,Now+1);
        Refund(u,air?12:7);
        if(air || u.Build.Rank(Art.Paws)>=10)u.Quick=Math.Max(u.Quick,Now+54);
        Emit(Spark.Grasp,u,at,u.Face,air?1:0);
    }
    // One tick of a blade. True once it has left the air.
    bool FlyBlade(Unit u,Shot s)
    {
        int n=u.Build.Rank(Art.Cut);
        var last=s.At;
        if(s.Kind==ShotKind.Homing)
        {
            V way=u.At-s.At;
            float left=way.Length();
            if(left<.8f){Catch(u,u.At,false);return true;}
            s.Velocity=Normal(way,s.Velocity)*Min(HomeSpeed,left);
            s.At+=s.Velocity;
            // Creatures are swept along with the blade and end up at her feet.
            foreach(int id in s.Seen)
                if(Live(id,out var mob) && Small(mob) && V.Distance(mob.At,u.At)>1.7f)
                    mob.At=Ground.Path(mob,mob.At,Limit(mob.At,s.At,HomeSpeed));
        }
        else
        {
            if(Now>=s.End){Stick(u,s,s.At,false);return true;}
            V dir=Normal(s.Velocity,u.Face);
            float speed=s.Velocity.Length();
            if(n>=10 && s.Bounces>0)
            {
                Unit? goal=null;float best=.55f;
                foreach(var v in Actors)
                {
                    if(!Enemies(u,v) || s.Seen.Contains(v.Id) || V.Distance(v.At,s.At)>6 || !Sight(u,v))continue;
                    float turn=1-V.Dot(Normal(v.At-s.At,dir),dir);
                    if(turn<best){best=turn;goal=v;}
                }
                if(goal!=null)dir=Normal(dir+Normal(goal.At-s.At,dir)*.12f,dir);
            }
            if(Surface(s.At,dir,speed,out var at,out var normal))
            {
                s.At=at;
                if(s.Bounces>=Bounces(n)){Stick(u,s,at,true);return true;}
                s.Bounces++;
                s.Velocity=(dir-2*V.Dot(dir,normal)*normal)*speed;
                s.End=Math.Max(s.End,Now+11);s.Turns=0;
                if(n>=7)s.Power=Scale(s.Power,125);
                s.Seen.Clear();
                Emit(Spark.Ricochet,u,at,s.Velocity,s.Bounces);
                return false;
            }
            s.Velocity=dir*speed;s.At+=s.Velocity;
            if(--s.Turns>0)s.Velocity=Rotate(s.Velocity,s.Bend);
            // Whoever reads the angle takes the blade out of the air.
            if(s.Bounces>0 && !s.Child && V.Distance(s.At,u.At)<.95f){Catch(u,s.At,true);return true;}
        }
        if(Intercept(s,u)){Stick(u,s,last,false);return true;}
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || s.Seen.Contains(v.Id) || LineDistance(v.At,last,s.At)>s.Radius+.2f+Max(0,v.Radius-.48f))continue;
            if(v.Safe>Now)
            {
                if(v.Player && v.Action.Slot==Slot.Dodge && (s.Grazed??=[]).Add(v.Id))
                    Emit(Spark.Slipped,v,v.At,v.Face,s.Power,u.Id,s.Source);
                continue;
            }
            s.Seen.Add(v.Id);
            if(!HitFrom(u,v,s.Power,true,true,last,s.Velocity))continue;
            Refund(u,4);
            // The steel carries what it met from one body to the next.
            Coat(u,v);
            if(s.Venom>0)Envenom(u,v,s.Venom);
            s.Venom=Math.Max(s.Venom,Venom(u,v)?.Health??0);
            Feeding(u,v,s.Kind==ShotKind.Homing?Feed.Return:s.Child && u.Build.Rank(Art.Shade)>=10?Feed.Shade:Feed.Throw);
            if(s.Kind==ShotKind.Homing && v.Alive && !v.Wild)
                Push(u,v,Limit(v.At,u.At,Min(1.1f,Max(0,V.Distance(u.At,v.At)-1.3f)))-v.At);
        }
        return false;
    }

    // ---------------------------------------------------------------- thread
    // One tick of the hook. True once it holds something or falls down.
    bool FlyThread(Unit u,Shot s)
    {
        V last=s.At,dir=Normal(s.Velocity,u.Face);
        float speed=s.Velocity.Length();
        // A step taken since the throw must not catch her on a corner the line
        // itself has cleared. Only a swap changes where the way begins.
        V root=last-s.Velocity*(Now-s.Start);
        bool straight=V.Distance(root,u.At)<1.5f;
        if(!straight)root=u.At;
        bool wall=Surface(s.At,dir,speed,out var at,out _);
        s.At=wall?at:s.At+s.Velocity;
        if(Intercept(s,u))return true;
        Unit? caught=null;float near=float.MaxValue;
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || LineDistance(v.At,last,s.At)>s.Radius+Max(0,v.Radius-.48f))continue;
            if(v.Safe>Now)
            {
                if(v.Player && v.Action.Slot==Slot.Dodge && (s.Grazed??=[]).Add(v.Id))Emit(Spark.Slipped,v,v.At,v.Face,s.Power,u.Id,s.Source);
                continue;
            }
            float d=V.DistanceSquared(last,v.At);
            if(d<near){near=d;caught=v;}
        }
        if(caught!=null)
        {
            bool landed=HitFrom(u,caught,s.Power,true,true,last,s.Velocity);
            Emit(Spark.Hooked,u,caught.At,dir,(int)(Small(caught)?Snag.Prey:Snag.Foe),caught.Id);
            if(!landed)return true;
            Refund(u,5);Coat(u,caught);Feeding(u,caught,Feed.Hook);
            if(!caught.Alive)return true;
            if(Small(caught))
            {
                Disable(u,caught,20);
                var reel=Make(u,FieldKind.Reel,caught.At,u.At,.4f,40);
                reel.Target=caught.Id;
                return true;
            }
            caught.Slow=Math.Max(caught.Slow,Now+45);
            Haul(u,s.Source,ActionStep.Lunge,caught.At-dir*1.25f,caught.At,caught.Id);
            return true;
        }
        var own=Anchored(u,last,s.At);
        if(own!=null || wall)
        {
            V hold=own?.A??at;
            Emit(Spark.Hooked,u,hold,dir,(int)(own==null?Snag.Wall:own.Kind==FieldKind.Shadow?Snag.Shade:Snag.Blade));
            if(u.Build.Rank(Art.Hook)>=4)u.Timers[(int)s.Source]=Now+Math.Max(0,(u.Timers[(int)s.Source]-Now)/2);
            Haul(u,s.Source,ActionStep.Swat,Ground.Path(u,root,hold),hold,own==null?-1:OwnAnchor);
            return true;
        }
        if(Now<s.End-1)return false;
        var end=straight?u.LinkAt:Landing(u,u.LinkAt);
        Emit(Spark.Hooked,u,end,dir,(int)Snag.Ground);
        Haul(u,s.Source,ActionStep.Retreat,end,end,-1);
        return true;
    }
    void Haul(Unit u,Slot key,ActionStep step,V to,V anchor,int target)
    {
        if(u.Stunned>Now || u.Rooted>Now || Leaping(u) || Skilled(u,key)!=Art.Hook)return;
        Release(u);
        float far=V.Distance(u.At,to);
        V dir=Normal(to-u.At,u.Face);
        int time=Math.Max(3,(int)Ceiling(far/HaulSpeed));
        u.Action=new(){Slot=key,Step=step,Start=Now,Impact=Now+time,End=Now+time+5,Origin=u.At,To=to,Goal=anchor,Direction=dir,Target=target};
        u.Face=dir;
    }
    void Arrive(Unit u,int rank)
    {
        var a=u.Action;
        u.At=a.To;
        if(rank>=7)
            foreach(var v in Actors)
                if(v.Id!=a.Target && Enemies(u,v) && Touch(v,a.Origin,u.At,.3f) && HitFrom(u,v,(int)(Power(u,Art.Hook)*.6f),false,false,v.At))
                {
                    Coat(u,v);Feeding(u,v,Feed.Hook);
                }
        u.Timers[(int)Slot.Basic]=Math.Min(u.Timers[(int)Slot.Basic],Now+1);
        if(a.Step!=ActionStep.Swat){Emit(Spark.Step,u,u.At,a.Direction,rank);return;}
        // The anchor gives everything back. She flies on to the marked spot.
        var end=u.LinkAt;
        bool over=V.Distance(Ground.Path(u,u.At,end),end)>.2f;
        if(over && (Ground.Solid(end) || Stoned(end) || !Ground.Vault(u,u.At,end) || V.Distance(u.At,end)>SwingLength(rank)+VaultDepth))
            end=Swing(u,u.At,end,out over);
        if(rank>=10)u.Window=Now+110;
        Emit(Spark.Vault,u,u.At,end-u.At,rank,step:over?1:0);
        if(V.Distance(end,u.At)<.4f)return;
        Haul(u,a.Slot,ActionStep.Retreat,end,end,-1);
        if(over)u.Safe=Math.Max(u.Safe,u.Action.Impact+1);
    }

    // ----------------------------------------------------------- close quarters
    // Whoever strikes the raised blade finds her behind them.
    bool Riposte(Unit u,Unit from)
    {
        if(u.Kind!=Kind.Nyra || u.Parry<=Now || u.Stunned>Now || !Enemies(u,from))return false;
        u.Parry=0;
        int n=u.Build.Rank(Art.Parry);
        V old=u.At,back=from.At-from.Face*(from.Radius+1.05f);
        bool near=V.Distance(u.At,from.At)<5.5f && u.Rooted<=Now;
        V spot=near?Landing(u,back,true):u.At;
        var key=u.Build.Key(Art.Parry);
        u.Stats.Parries++;
        u.At=spot;u.Safe=Now+9;
        V dir=Normal(from.At-u.At,u.Face);u.Face=dir;
        u.Action=new(){Slot=key,Step=ActionStep.Counter,Start=Now,Impact=Now,End=Now+15,Landed=true,Direction=dir,Origin=old,To=u.At,Goal=from.At,Target=from.Id};
        Emit(Spark.Riposte,u,u.At,old-u.At,n,from.Id,key,(int)ActionStep.Counter);
        u.Timers[(int)Slot.Basic]=Math.Min(u.Timers[(int)Slot.Basic],Now+4);
        if(n>=7)u.Timers[(int)key]=Now+Math.Max(0,(u.Timers[(int)key]-Now)/2);
        if(n>=10)for(int i=1;i<=Loadout.Keys;i++)if(i!=(int)key)u.Timers[i]=Math.Max(Math.Min(u.Timers[i],Now),u.Timers[i]-60);
        if(!near || V.Distance(u.At,from.At)>3)return true;
        var (actor,source)=(effectActor,effectSource);
        effectActor=u.Id;effectSource=key;
        if(HitFrom(u,from,(int)Power(u,Art.Parry),false,false,u.At))
        {
            Coat(u,from);Feeding(u,from,Feed.Parry);
            if(n>=4 && from.Alive)Disable(u,from,18);
        }
        (effectActor,effectSource)=(actor,source);
        return true;
    }
    void Snatch(Unit u,int rank)
    {
        if(!Live(u.Action.Target,out var v) || !Enemies(u,v) || !Sight(u,v) || V.Distance(u.At,v.At)>Description(u,u.Action.Slot,u.Action.Step).Reach+1.2f)
        {
            Emit(Spark.Miss,u,u.At+u.Face*2,u.Face);return;
        }
        if(v.Safe>Now){Emit(Spark.Slipped,v,v.At,v.Face,0,u.Id,u.Action.Slot);return;}
        int time=StealTime(rank),shield=v.Shield;
        v.Shield=0;
        Protect(u,u,30+4*rank+shield,time+60);
        if(rank>=4){float sp=Min(20,v.Gauge);if(Catalog.Sheeted(v.Kind))v.Gauge-=sp;Refund(u,20);}
        var taken=v.LastCast;
        if(v.Player && taken!=Slot.None)v.Timers[(int)taken]=Math.Max(v.Timers[(int)taken],Now)+StealRest(rank);
        else if(v.Wild)v.NextThink=Math.Max(v.NextThink,Now+90);
        Emit(Spark.Steal,u,v.At,Normal(u.At-v.At,-u.Face),(int)taken,v.Id);
        u.Quick=Math.Max(u.Quick,Now+time);
        void Rob(Unit w)
        {
            w.Slow=Math.Max(w.Slow,Now+time);
            if(HitFrom(u,w,(int)Power(u,Art.Steal),false,false,u.At))Coat(u,w);
        }
        Rob(v);
        if(rank<10)return;
        Feeding(u,v,Feed.Ambush);
        foreach(var w in Actors)if(w!=v && Enemies(u,w) && w.Safe<=Now && V.Distance(w.At,v.At)<2.4f)Rob(w);
    }
    void Crash(Unit u,Skill s,int rank)
    {
        ref var a=ref u.Action;
        u.At=a.To;u.Safe=0;
        Emit(Spark.Burst,u,u.At,a.Direction,rank);
        float power=Power(u,Art.Rift);
        bool any=false;
        // Blades leap up and return to her hand, the shadow falls with her and
        // is spent. Whatever lies outside the circle stays for the way out.
        var anchors=Answering(u,u.At);
        foreach(var f in anchors)
        {
            f.End=Now;
            Emit(Spark.Answer,u,f.A,Normal(u.At-f.A,a.Direction),rank,step:f.Kind==FieldKind.Shadow?1:0);
            if(f.Kind==FieldKind.Shadow)u.AltEnd=0;else Catch(u,f.A,false);
        }
        foreach(var v in Actors)
        {
            if(!Enemies(u,v))continue;
            float d=V.Distance(v.At,u.At),share=0;
            bool below=d<=s.Width+v.Radius;
            // The middle of the moon hits hardest.
            if(below)share=d<.95f?MoonCore:1;
            int phase=Phase(u,v)?.Health??0,answers=0;
            foreach(var f in anchors)
            {
                if(V.Distance(v.At,f.A)>AnswerRadius(f)+v.Radius)continue;
                answers++;share+=f.Kind==FieldKind.Shadow?ShadeAnswer*ShadeShare(u.Build.Rank(Art.Shade)):BladeAnswer;
            }
            if(share<=0)continue;
            if(HitFrom(u,v,(int)(power*Min(MoonCap,share)),false,false,u.At))
            {
                any=true;Coat(u,v,1+answers);
                // Every answer is a phase of its own. Three of them fill the moon.
                if(answers>0)Feeding(u,v,default,answers);
                if(rank>=4)v.Slow=Math.Max(v.Slow,Now+60);
                if(rank>=7 && v.Alive && d>1.2f)Push(u,v,Limit(v.At,u.At,d-1)-v.At);
            }
            if(!below)continue;
            if(!v.Alive || v.Safe>Now || v.Invulnerable || v.Guard>Now || v.Hp>v.MaxHp*Verdict(u,v,phase))continue;
            Emit(Spark.Doom,u,v.At,a.Direction,v.Hp,v.Id);
            ApplyLoss(u,v,v.Hp+v.Shield,u.At);
        }
        if(any)Refund(u,10);
        u.Timers[(int)Slot.Basic]=Math.Min(u.Timers[(int)Slot.Basic],Now+1);
    }
    void Trade(Unit u,int rank)
    {
        if(Shadow(u) is not {} shade || u.Rooted>Now || !Swappable(u,shade.A)){Emit(Spark.Miss,u,u.At,u.Face);return;}
        V old=u.At;
        u.At=shade.A;u.Safe=Math.Max(u.Safe,Now+3);
        if(rank>=4)
            foreach(var v in Actors)
                if(Enemies(u,v) && v.Safe<=Now && Min(V.Distance(v.At,old),V.Distance(v.At,u.At))<2+v.Radius)v.Slow=Math.Max(v.Slow,Now+66);
        // An expert's shade waits at the old place for exactly one way back.
        if(rank>=7 && !shade.Flipped)
        {
            shade.A=shade.B=old;shade.Flipped=true;shade.End=Now+130;u.AltEnd=shade.End;
        }
        else {shade.End=Now;u.AltEnd=0;}
        Emit(Spark.Swap,u,u.At,old-u.At,rank);
    }
    void Whirl(Unit u)
    {
        ref var a=ref u.Action;
        int since=Now-a.Impact,n=RankOf(u,a.Slot),hits=DanceHits(n),i=since/DanceGap;
        if(since%DanceGap!=0 || i>=hits)return;
        Whirl(u,u.At,u.Face,n,i,i==hits-1,1);
        if(Shadow(u) is {} shade)Whirl(u,shade.A,u.Face,n,i,i==hits-1,ShadeShare(u.Build.Rank(Art.Shade)));
    }
    void Whirl(Unit u,V at,V face,int n,int i,bool last,float share)
    {
        float power=Power(u,Art.Dance)*(last && n>=4?2.5f:1)*share,reach=Description(u,u.Action.Slot,u.Action.Step).Reach;
        bool own=share==1;
        Emit(Spark.Cut,u,at,face,n,own?-1:-2,Slot.None,i);
        bool any=false;
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || !Arc(at,face,v.At,reach+v.Radius-.48f,1.25f) || !HitFrom(u,v,(int)power,i==0,false,at))continue;
            any=true;
            if(i%2==0)Coat(u,v);
            if(!last || !v.Alive)continue;
            Feeding(u,v,own?Feed.Dance:Feed.Shade,own && n>=10?2:1);
            if(n<7 || !own)continue;
            // Thrown against something hard, the victim stays there.
            bool wall=Surface(v.At,face,2.2f,out _,out _);
            if(Push(u,v,face*1.7f) && wall){v.Stunned=Math.Max(v.Stunned,Now+42);Emit(Spark.Pinned,u,v.At,face,n,v.Id);}
        }
        if(any)Refund(u,2);
    }

    bool NightField(Unit u,Field f)
    {
        switch(f.Kind)
        {
            case FieldKind.Phase or FieldKind.Venom:
                if(!Live(f.Target,out var marked)){f.End=Now;return true;}
                if(f.Kind==FieldKind.Venom)Fester(u,f,marked);else f.A=f.B=marked.At;
                return true;
            case FieldKind.Moonblade:
                if(Now>f.Start+12 && V.Distance(u.At,f.A)<1.05f && u.Safe<=Now){f.End=Now;Catch(u,f.A,Flying(u));}
                return true;
            case FieldKind.Reel:
                if(!Live(f.Target,out var mob) || V.Distance(mob.At,u.At)<1.55f){f.End=Now;return true;}
                mob.At=Ground.Path(mob,mob.At,Limit(mob.At,u.At,.55f));
                f.A=mob.At;f.B=u.At;
                return true;
            case FieldKind.Dusk:
                if(f.Health>=4 && f.Contains(u.At))u.Quick=Math.Max(u.Quick,Now+3);
                if(f.Health>=7)foreach(var v in Actors)if(Enemies(u,v) && v.Safe<=Now && f.Contains(v.At))v.Slow=Math.Max(v.Slow,Now+3);
                return true;
            case FieldKind.Shadow or FieldKind.Mirage:
                if(f.Sort==1 && !Leaping(u))
                {
                    // Always on the far side of the centre. Walls do not stop
                    // it, but it never stands inside one.
                    V next=Limit(f.A,2*u.Anchor-u.At,ShadePace);
                    f.Move=Ground.Solid(next)?default:next-f.A;f.A+=f.Move;f.B+=f.Move;
                }
                if(f.Kind==FieldKind.Mirage)f.A=f.B=Ground.Path(u,f.A,f.A+f.Move);
                foreach(var v in Actors)
                {
                    if(!Enemies(u,v))continue;
                    var swing=v.Action;
                    if(v.Player && v.Kit!.Reach<=4 && swing.Slot is Slot.Basic or Slot.Q && swing.Impact==Now &&
                        swing.Landed && Arc(v.At,v.Face,f.A,v.Kit.Reach,1.06f)){Dispel(u,v,f);break;}
                }
                return true;
        }
        return false;
    }
    void Dispel(Unit u,Unit v,Field f)
    {
        f.End=Now;Emit(Spark.Break,u,f.A,u.Face,0,v.Id);
        if(f.Kind==FieldKind.Shadow)u.AltEnd=0;
    }
    void Refund(Unit u,float amount)=>u.Gauge=Min(u.Traits.Sp,u.Gauge+amount);

    // Attribute meters. A basic attack always finishes on the target it was
    // started for unless that target dodges or leaves by a real distance.
    void NightStrike(Unit u)
    {
        var a=u.Action;
        float reach=u.Traits.Reach;
        Unit? target=null;
        if(Live(a.Target,out var chosen) && Enemies(u,chosen) && Sight(u,chosen) && V.Distance(u.At,chosen.At)<=reach+1.1f)target=chosen;
        else
        {
            float best=float.MaxValue;
            foreach(var v in Actors)
            {
                if(!Enemies(u,v) || !Arc(u.At,u.Face,v.At,reach,1.06f))continue;
                float d=V.DistanceSquared(u.At,v.At);
                if(d<best){best=d;target=v;}
            }
        }
        Emit(Spark.Cut,u,u.At,u.Face,u.Build.Rank(Art.Edge));
        if(target==null){Emit(Spark.Miss,u,u.At+u.Face*reach,u.Face);return;}
        u.Face=Normal(target.At-u.At,u.Face);
        bool ambush=u.Ambush>Now,veiled=u.Hush>Now;
        if(!Strike(u,target,ambush,veiled?.25f:0))return;
        u.Ambush=u.Hush=0;
        Coat(u,target);
        if(!Eclipse(u,target) && ambush)Feeding(u,target,Feed.Ambush,veiled && u.Build.Rank(Art.Veil)>=10?2:1);
    }
    bool Strike(Unit u,Unit v,bool sure,float extra=0)
    {
        bool crit=sure || u.CritMeter+u.Traits.Crit>=100;
        float power=Edge(u,u.Kit!.Attack)*(crit?u.Traits.CritPower+extra:1);
        if(!BasicDamage(u,v,(int)power))return false;
        if(!sure)u.CritMeter=crit?u.CritMeter+u.Traits.Crit-100:u.CritMeter+u.Traits.Crit;
        if(crit)Emit(Spark.Critical,u,v.At,u.Face,(int)power,v.Id);
        Refund(u,3);
        return true;
    }
    // True when a full FLEE meter turns this attack into a miss.
    bool Eludes(Unit from,Unit v)
    {
        if(!Catalog.Sheeted(v.Kind) || from.Boss || v.Stunned>Now || from.Player && Source(from)!=Slot.Basic)return false;
        v.FleeMeter+=v.Traits.Flee;
        if(v.FleeMeter<100)return false;
        v.FleeMeter-=100;
        if(v.Kind==Kind.Nyra && v.Build.Rank(Art.Paws)>=5)Refund(v,15);
        Emit(Spark.Elude,v,v.At,v.Face,0,from.Id);
        return true;
    }
    // Once per tick, before input.
    void Breathe(Unit u)
    {
        Refund(u,u.Traits.Regen);
        // The thread follows whoever it holds.
        if(Flying(u) && u.Action.Step==ActionStep.Lunge && Live(u.Action.Target,out var v) && V.Distance(v.At,u.Action.Goal)<4)
        {
            u.Action.To=Ground.Path(u,u.At,v.At-Normal(v.At-u.At,u.Action.Direction)*1.25f);
            u.Face=Normal(v.At-u.At,u.Face);
        }
    }
}
