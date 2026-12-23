#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public enum Approach:byte { Press,Read }
public readonly record struct TaskPoint(V At,float Radius=0,bool Rush=false);

// A player-order controller. Perception runs at 20 Hz and is held for three
// to six samples. No opponent cooldown, command, impact tick or future
// position crosses this boundary. Enemy velocity comes from successive looks.
public sealed partial class Rival
{
    readonly record struct Seen(int Id,Kind Kind,V At,V Motion,V Face,float Life,Slot Action,bool Disabled,bool Guard,V Feather=default)
    {
        public bool Valid=>Id>=0;
        public static Seen Empty=>new(-1,default,default,default,default,0,default,false,false);
    }
    readonly record struct Scan(int Tick,Seen Foe,Seen Friend,V Incoming,bool Projectile,bool Equipment,V Device,V Hazard=default);
    readonly Scan[] memory=new Scan[7];
    readonly Approach style;
    readonly int delay,offset;
    readonly Random dice;
    int count,nextLook,responded=-1,side,turn,feint;
    int firstThreat=-1,alertUntil;
    float error;
    Order held;
    Scan look,prior;
    int lastSpotted=-100,dodgeSeen=-300,dodger=-1;
    V oldSpot;
    // Objective carrier, highlighted to both sides by the siege UI.
    // Even this target must enter the usual sight and reaction queue.
    public int Priority {get;set;}=-1;
    public int Reaction=>delay*3;
    public Approach Style=>style;
    public int Passage {get;private set;}
    public int FirstRecognition {get;private set;}=-1;
    public int LastTarget=>look.Foe.Id;
    public Rival(int seed,Approach style)
    {
        this.style=style;dice=new Random(seed);
        delay=dice.Next(3,7);offset=dice.Next(0,3);
        side=dice.Next(2)==0?-1:1;
        look=prior=new(-1,Seen.Empty,Seen.Empty,default,false,false,default);
    }

    Scan Observe(Battle sim,Unit self)
    {
        var foe=Seen.Empty;var mate=Seen.Empty;
        float best=9999,weak=9999;
        V incoming=default,device=default,avoid=default;
        bool shot=false,gear=false;
        foreach(var v in sim.Actors)
        {
            if(v==self || !v.Alive || !v.Player && !v.Pet || V.DistanceSquared(self.At,v.At)>18.2f*18.2f ||
               !sim.Sight(self,v))continue;
            bool friend=self.Side==v.Side;
            float range=V.Distance(self.At,v.At);
            float life=v.Hp/(float)v.MaxHp;
            if(v.Kind==Kind.Turret && !friend && range<7.3f){gear=true;device=v.At;}
            var last=friend?prior.Friend:prior.Foe;
            V move=default;
            if(v.Id==last.Id && sim.Now>prior.Tick)
                move=Battle.Limit(V.Zero,(v.At-last.At)/(sim.Now-prior.Tick),.117f);
            var view=new Seen(v.Id,v.Kind,v.At,move,v.Face,life,v.Action.Slot,
                v.Stunned>sim.Now || v.Rooted>sim.Now,v.Parry>sim.Now || v.Guard>sim.Now,
                !friend && self.Kind==Kind.Liora?sim.Feather(self,v)?.Move??default:default);
            if(friend)
            {
                if(!v.Player || range>9.6f)continue;
                float need=life*12+range*.28f;
                if(need<weak){mate=view;weak=need;}
            }
            else
            {
                // Commit to an opponent for a few looks. A device in the way
                // can be struck by ordinary projectile collisions.
                float cost=range+life*(style==Approach.Press?3.7f:1.55f)+(v.Pet?10:0)-
                    (prior.Foe.Id==v.Id?1.52f:0);
                // The mobile pair can go around a front liner. Penalise a
                // distant choice for the shield and favour an exposed caster
                // for a flanker. No resistance, exact gear or timer is read.
                if(v.Player)
                {
                    bool flank=self.Kind is Kind.Nyra or Kind.Fenna;
                    bool exposed=v.Kit!.Reach>4 && !view.Guard;
                    if(exposed)cost-=flank?3.6f:self.Kit!.Reach>4?1.6f:.85f;
                    if(view.Action==Slot.R)cost-=flank?2.1f:1.04f;
                    if(life<.47f)cost-=1.4f;
                    if(view.Guard)cost+=1.84f;
                    if(v.Id==Priority)cost-=18;
                }
                if(cost<best){best=cost;foe=view;}
                if(!v.Action.Ready && !v.Action.Landed && v.Action.Slot!=Slot.Dodge &&
                    (range<3.86f || v.Action.Slot==Slot.R || v.Action.Slot==Slot.E && v.Kind==Kind.Orren) &&
                    V.Dot(v.Face,self.At-v.At)>-.27f)incoming=v.Face;
            }
        }
        foreach(var s in sim.Shots)
        {
            if(sim.At(s.Owner)?.Side==self.Side || !sim.Ground.Visible(self.At,s.At) ||
               V.DistanceSquared(self.At,s.At)>12*12)continue;
            V ahead=s.At+s.Velocity*27;
            if(Battle.LineDistance(self.At,s.At,ahead)>s.Radius+.71f)continue;
            incoming=Battle.Normal(s.Velocity,V.UnitX);shot=true;break;
        }
        foreach(var f in sim.Fields)
        {
            if(f.End<=sim.Now || sim.At(f.Owner)?.Side==self.Side || !sim.Ground.Visible(self.At,f.A))continue;
            if(self.Kind==Kind.Tamo)avoid+=KeepClear(self,f);
            if(f.Kind is FieldKind.Cover or FieldKind.Dome or FieldKind.Wall or FieldKind.Mender &&
               V.DistanceSquared(self.At,f.A)<7.3f*7.3f){gear=true;device=f.A;}
            if(f.Kind is FieldKind.Convergence or FieldKind.Surge or FieldKind.Blast or FieldKind.Overload or FieldKind.Fissure &&
               f.Contains(self.At))incoming=Battle.Normal(f.A-self.At,V.UnitX);
        }
        return new(sim.Now,foe,mate,incoming,shot,gear,device,avoid);
    }

    // Only the input order leaves the controller. Even a failed cast must
    // pass through the same cooldown, buffering, sight and range checks.
    public Order Next(Battle sim,Unit self,TaskPoint task=default)
    {
        int now=sim.Now;Passage=0;
        if(!self.Alive){Reset();return new(default,default,Number:now+1);}
        if(now<nextLook)return held with {Number=now+1};
        if(count==0 && offset>0 && nextLook==0)
        {
            nextLook=now+offset;return new(default,self.At,Number:now+1);
        }
        nextLook=now+3;
        prior=Observe(sim,self);
        memory[count%memory.Length]=prior;
        if(count>=delay)look=memory[(count-delay)%memory.Length];
        count++;
        if(look.Foe.Valid)
        {
            if(FirstRecognition<0)FirstRecognition=now;
            oldSpot=look.Foe.At;lastSpotted=now;
            if(look.Foe.Action==Slot.Dodge){dodgeSeen=now;dodger=look.Foe.Id;}
        }
        if(look.Incoming!=default && firstThreat<0)
        {
            firstThreat=now;
            alertUntil=now+12;
        }
        else if(look.Incoming==default)firstThreat=-1;
        if(now>=turn)
        {
            side=dice.Next(4)==0?side:-side;turn=now+dice.Next(37,103);
            error=(dice.NextSingle()-.5f)*(style==Approach.Press?.89f:.59f);
        }
        var cmd=Decide(sim,self,task);
        held=cmd with {Cast=Slot.None,Attack=cmd.Cast==Slot.None && cmd.Attack,Held=cmd.Cast is Slot.None or Slot.Dodge || me.Kind==Kind.Liora && cmd.Cast==Slot.E?cmd.Held:Slot.None};
        return cmd with {Number=now+1};
    }
    void Reset()
    {
        if(count==0)return;
        dodger=-1;
        count=nextLook=0;lastSpotted=-100;held=default;
        firstThreat=responded=-1;alertUntil=0;
        look=prior=new(-1,Seen.Empty,Seen.Empty,default,false,false,default);
    }

    // Cached personal and terrain state. The tactical routines below use
    // only this actor, its own constructs and the delayed Scan.
    Unit me=null!;
    Battle arena=null!;
    Seen enemy,ally;
    V axis,edge,aim;
    TaskPoint duty;
    int now;
    float range,hp;
    bool urgent;
    bool Cautious=>style==Approach.Read;
    readonly int[] retry=new int[(int)Slot.Basic+1];
    int lastReport=-1;
    bool Free(Slot s)=>now>=retry[(int)s] &&
        (me.Timers[(int)s]<=now+1 || arena.Next(me,s)==ActionStep.Follow);
    bool Technique(int k,out Slot key)
    {
        key=me.Build.First==k?Slot.D:me.Build.Second==k?Slot.F:Slot.None;
        return key!=Slot.None && Free(key);
    }
    V Anticipate(float steps)
    {
        float travel=enemy.Disabled?0:Min(steps+Reaction*(Cautious?.87f:.58f),34f);
        return enemy.At+enemy.Motion*travel+edge*error*Min(1,range*.22f);
    }
    Order Cast(Slot key,V? at=null,V move=default,int target=-2)=>
        new(move,at??aim,key,Selected:target==-2?enemy.Id:target);
    Order Friend(Slot s)=>ally.Valid?Cast(s,ally.At,target:ally.Id):Cast(s,me.At,target:me.Id);

    V AvoidEdge(V wish,float horizon)
    {
        if(wish.LengthSquared()<.0001f)return V.Zero;
        wish=V.Normalize(wish);
        V spot=me.At+wish*horizon;
        if(arena.Ground is not Province world || world.CanStand(spot))return wish;
        V alternate=Battle.Side(wish)*side;
        if(world.CanStand(me.At+alternate*horizon))return alternate;
        if(world.CanStand(me.At-alternate*horizon))return -alternate;
        return -wish;
    }

    Order Decide(Battle sim,Unit actor,TaskPoint task)
    {
        me=actor;arena=sim;now=sim.Now;
        var report=me.LastAttempt;
        if(lastReport!=report.Number)
        {
            lastReport=report.Number;
            if(report.Result is Outcome.Gap or Outcome.Invalid or Outcome.NoTarget or Outcome.Disabled or Outcome.Locked or
                Outcome.Consent or Outcome.Overheat or Outcome.MissingPet or Outcome.NeedRunes or Outcome.NoPower)
                retry[(int)report.Slot]=now+24;
        }
        duty=task;enemy=look.Foe;ally=look.Friend;
        bool objective=task.Radius>0;
        V goal=objective?task.At:oldSpot;
        bool far=objective && V.Distance(me.At,goal)>task.Radius;
        urgent=task.Rush && far;
        if(!enemy.Valid)
        {
            if(!objective && arena.Ground is Province {Arena:WarMode.Duel})
            {
                // Look around the corner where the enemy went, then search.
                V place=(now-lastSpotted<150 && V.DistanceSquared(me.At,oldSpot)>1?oldSpot-War.Center:Court.Patrol(now));
                return new(Court.Toward(me.At-War.Center,place)+War.Center-me.At,place+War.Center);
            }
            if(!objective && now-lastSpotted>42)return default;
            V target=far?goal:now-lastSpotted<51?oldSpot:goal;
            return V.DistanceSquared(me.At,target)>.26f?new(target-me.At,target):default;
        }
        range=V.Distance(me.At,enemy.At);
        axis=Battle.Normal(enemy.At-me.At,me.Face);
        edge=Battle.Side(axis)*side;
        hp=me.Hp/(float)me.MaxHp;
        aim=Anticipate(4);
        if(me.Stunned>now)return default;
        if(me.Free(now) && me.Rooted<=now && me.Queue==null && arena.PadAt(me) is Field pad &&
            (pad.Owner==me.Id && range<4.7f && (objective || V.Distance(pad.B,enemy.At)>range+1.4f) ||
             urgent && V.Distance(pad.B,goal)<V.Distance(me.At,goal)-2.4f))
        {
            Passage=pad.Id;
            return new(default,pad.B);
        }
        if(me.Kind==Kind.Kael && SwordPath.Landing(me,now,Anticipate(7)) is Order rush)return rush;
        if(me.Kind==Kind.Sera && me.Action.Slot==Slot.R)
        {
            V destination=ally.Valid && ally.Life<hp && V.Distance(ally.At,me.At)<6?ally.At:me.At;
            V stride=far?goal-me.At:range>2.35f?axis:range<1.46f?-axis:edge;
            return SongPath.Direct(me,now,Anticipate(14),destination,stride,Cautious);
        }
        if(me.Kind==Kind.Liora && !me.Action.Ready)
        {
            if(WindPath.Release(me,now,Anticipate(range*1.78f)) is Order draw)return draw;
            if(Battle.CanReaim(me,now+1) && now-me.Action.Start>=15)
            {
                V change=Anticipate(me.Action.Impact-now+range*1.65f);
                if(V.Dot(me.Action.Direction,Battle.Normal(change-me.At,axis))<.998f)
                    return Cast(Slot.R,change);
            }
        }
        // The circle still follows her while she hangs in the moon.
        if(me.Kind==Kind.Nyra && Battle.Casting(me)==Art.Rift && !me.Action.Landed)return new(default,Anticipate(Battle.LeapTime-Battle.MoonAim));
        if(!me.Action.Ready && me.Action.Slot is Slot.R or Slot.Dodge && !Battle.FreeFeet(me,now))return default;
        if(!me.Action.Ready && me.Kind==Kind.Liora && me.Action.Slot==Slot.Q &&
            (me.MobileUntil>=now || me.Build.C==4) && !me.Action.Landed)
            return new(objective?goal-me.At:range<4.2f?-axis:edge,aim);
        if(Defense() is Order blocked)return blocked;
        if(me.Kind==Kind.Sera && me.Action.Slot is Slot.Q or Slot.W &&
           (me.Queue!=null || !me.Action.Landed || now<me.Action.Impact+3))
            return new(CantorStep(),aim);
        if(me.Kind==Kind.Iven && me.Action.Slot is Slot.Q or Slot.W &&
           (me.Queue!=null || !me.Action.Landed || now<me.Action.Impact+3))
            return new(objective && far?goal-me.At:WeaveStep(),aim);
        if(me.Kind==Kind.Tamo && !objective && Battle.FreeFeet(me,now) &&
           (!me.Action.Ready && now<me.Action.Impact+3 || me.Queue!=null))
            return new(ForgeStep(),aim);
        if(me.Queue!=null)return default;
        if(!me.Action.Ready && (!me.Action.Landed || now<me.Action.Impact+3))return default;
        if(urgent && range>5.8f)return new(goal-me.At,aim);
        if(objective && far && me.Kind==Kind.Liora && V.Distance(me.At,goal)>3.75f)
        {
            V target=goal+edge*1.7f;
            if(Free(Slot.E) && me.Rooted<=now)return Cast(Slot.E,target);
            if(!urgent && range<11.2f && Free(Slot.Q) && me.Gauge>=65)return Cast(Slot.Q,Anticipate(16));
            return new(goal-me.At,aim);
        }
        // Cut the last metres to a contested point instead of casting from outside forever.
        if(urgent && range>3.18f && V.Distance(me.At,goal)>4.4f)return new(goal-me.At,aim);
        bool defending=enemy.Guard && !urgent && range<4.2f;
        if(defending && (Cautious || me.Kind==Kind.Nyra))return new(edge,aim);
        Order? cast=me.Kind switch {
            Kind.Kael=>Sword(),Kind.Iven=>Runes(),Kind.Liora=>Bow(),Kind.Sera=>Music(),
            Kind.Orren=>Shield(),Kind.Nyra=>Shade(),Kind.Fenna=>Hunt(),Kind.Tamo=>Forge(),Kind.Thessa=>Elements(),_=>null
        };
        if(cast.HasValue)return cast.Value;
        float reach=me.Kit!.Reach;
        bool ranged=reach>4;
        bool attack=range<reach-(ranged?.54f:.12f) && Free(Slot.Basic) && !defending;
        bool closing=sim.Ground is Province {Arena:WarMode.Duel} && now-sim.ContestStart>2100 && hp<=enemy.Life+.05f;
        V step=axis;
        if(!ranged && range<Min(reach-.42f,2.4f))step=me.Kind==Kind.Nyra?edge:edge*.6f+axis*.38f;
        // Between two bursts she stays out of a front liner's arm and lets the
        // blades work. She only walks in with a step or a moon ready.
        if(me.Kind==Kind.Nyra && !closing && !objective && !enemy.Disabled && enemy.Kind is Kind.Kael or Kind.Orren or Kind.Tamo &&
            me.Build.Key(Art.Hook) is var hook && (hook==Slot.None || !Free(hook)) && me.Invisible<=now && range<4.6f)step=-axis+edge*.7f;
        if(ranged)
        {
            float keep=Cautious?reach*.84f:reach*.59f;
            if(me.Kind==Kind.Liora)keep=Cautious?9.74f:7.35f;
            if(me.Kind==Kind.Tamo)keep=Cautious?6.28f:5.19f;
            if(closing)keep=2.48f;
            step=range>keep+.35f?axis:range<keep-.63f?-axis+.29f*edge:edge;
        }
        if(closing && look.Equipment && range>2.8f)
            step=axis+edge*(Battle.LineDistance(look.Device,me.At,aim)<1.1f?1.9f:.55f);
        if(far && (task.Rush || range>=2.3f || V.Distance(me.At,goal)>8))step=goal-me.At;
        else if(objective && V.Distance(me.At+step*1.1f,goal)>task.Radius)step=goal-me.At;
        if(!objective && ranged && now%277>211 && range<reach)step=edge;
        if(!objective && look.Projectile && range>4.4f && me.Kind!=Kind.Tamo)
        {
            V strafe=Battle.Side(look.Incoming)*side;
            if(V.Dot(strafe,edge)<0)strafe=-strafe;
            step=strafe+(V.Dot(step,axis)>.1f?.55f:-.3f)*axis;
        }
        V walk=!objective && !closing && me.Kind==Kind.Tamo?ForgeStep():AvoidEdge(step,1.08f);
        return new(walk,ranged?Anticipate(7+range*1.71f):aim,Attack:attack,Selected:enemy.Id);
    }

    Order? Defense()
    {
        if(firstThreat<0 || now>alertUntil || responded==firstThreat || me.DrawFrom>0 && me.Gauge>80)return null;
        bool danger=look.Projectile || enemy.Action==Slot.R || hp<.36f;
        if(me.Kind==Kind.Kael)
        {
            if(me.Guard>now || me.Catch>now || me.Parry>now || me.Queue!=null ||
               me.Action is {Slot:Slot.E,Step:ActionStep.Follow})return null;
            if(look.Projectile && me.ReturnEnd<=now && Technique(1,out var catchKey)){responded=firstThreat;return Cast(catchKey);}
            if(me.ReturnEnd<=now && Free(Slot.W) && (range<4.5f || danger)){responded=firstThreat;return Cast(Slot.W);}
        }
        if(me.Kind==Kind.Orren && Free(Slot.W))
        {
            responded=firstThreat;
            if(me.Build.C>0 && ally.Valid && ally.Life<.63f && V.Distance(ally.At,me.At)<5.4f)return Friend(Slot.W);
            return Cast(Slot.W);
        }
        if(me.Kind==Kind.Iven && look.Projectile && Technique(4,out var ward))
        {responded=firstThreat;return Cast(ward,me.At+axis*.7f);}
        if(me.Kind==Kind.Liora && look.Projectile && Technique(4,out var slide))
        {responded=firstThreat;return Cast(slide,me.At+edge*3.71f);}
        if(me.Kind==Kind.Fenna && look.Projectile && Technique(4,out var call))
        {responded=firstThreat;return Cast(call);}
        if(Free(Slot.Dodge) && me.Rooted<=now && (danger || Cautious && range<3.68f && dice.Next(5)==0))
        {
            responded=firstThreat;
            V bearing=Battle.Side(look.Incoming)*side;
            V dodge=me.Kit!.Reach>4?bearing-axis*.82f:range>4?axis+bearing:axis+edge*.68f;
            if(duty.Radius>0 && (urgent || !Cautious && range>4) && V.Distance(me.At+dodge*3.48f,duty.At)>3.3f)dodge=duty.At-me.At+bearing*.92f;
            return Cast(Slot.Dodge,aim,AvoidEdge(dodge,3.52f));
        }
        return null;
    }
}
