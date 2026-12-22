#nullable enable
using System;
using static System.MathF;
using V = System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    // Crowd control halves on repetition then grants a visible break period.
    public bool Disable(Unit u,Unit v,int ticks,bool root=false)
    {
        if(!Enemies(u,v) || v.Safe>Now || v.Immune>Now || v.Invulnerable || v.Boss || v.Guard>Now)return false;
        if(v.ControlReset<=Now)v.ControlHits=0;
        int duration=Math.Max(3,(int)((v.Elite?ticks/2:ticks)*(1-v.Traits.Tenacity))>>v.ControlHits);
        v.ControlReset=Now+200;
        if(++v.ControlHits>=3)v.Immune=Now+duration+100;
        if(root)v.Rooted=Math.Max(v.Rooted,Now+duration);
        else
        {
            v.Stunned=Math.Max(v.Stunned,Now+duration);
            Interrupt(v);
        }
        v.Contact=u.Contact=Now;
        u.Stats.Controls+=duration;
        Emit(root?Spark.Root:Spark.Stagger,v,v.At,v.Face,duration,u.Id,Source(u));
        return true;
    }

    void Interrupt(Unit v)
    {
        if(v.Kind==Kind.Sera && v.Action.Slot==Slot.R)EndSinging(v);
        v.Action=default;
        if(v.Queue is not Waiting next)return;
        Report(v,next.Order,next.Tick,next.Earliest,Outcome.Interrupted);v.Queue=null;
    }

    // Three grades of control. A shove breaks what somebody is doing and moves
    // them, cold takes their speed in steps, and only what really holds a
    // figure counts towards the break above. Repeated shoves lose their reach
    // instead, so nobody is juggled across the field.
    public const int ShoveMemory=120,ShoveStagger=8;
    public bool Swayed(Unit u,Unit v)=>Enemies(u,v) && !v.Boss && !v.Invulnerable && v.Safe<=Now && v.Immune<=Now && v.Guard<=Now && v.NoPush<=Now;
    public bool Push(Unit u,Unit v,V delta,int stagger=ShoveStagger)
    {
        if(!Swayed(u,v))return false;
        if(v.ShoveReset<=Now)v.ShoveHits=0;
        v.ShoveReset=Now+ShoveMemory;
        if(stagger>0 && v.Jolt<=Now)
        {
            v.Jolt=Now+ShoveMemory;
            v.Stunned=Math.Max(v.Stunned,Now+Math.Max(3,(int)(stagger*(1-v.Traits.Tenacity))));
            Interrupt(v);
            Emit(Spark.Stagger,v,v.At,v.Face,stagger,u.Id,Source(u));
        }
        delta*=(v.Elite?.5f:1)/(1<<Math.Min(v.ShoveHits++,3));
        v.Contact=u.Contact=Now;u.Stats.Controls+=stagger;
        v.At=Walk(v,v.At,v.At+delta);
        Emit(Spark.Lunge,v,v.At,delta);
        return true;
    }
    // Cold comes in three steps of fifteen per cent.
    public const int ChillSteps=3;
    void Chill(Unit u,Unit v,int steps,int duration)
    {
        if(!Enemies(u,v) || v.Safe>Now || v.Invulnerable || v.Immune>Now)return;
        if(v.ChillEnd<=Now)v.Chill=0;
        v.Chill=(byte)Math.Min(ChillSteps,v.Chill+steps);
        v.ChillEnd=Now+duration;v.Contact=u.Contact=Now;
    }
    public void Protect(Unit u,Unit v,int amount,int duration)
    {
        if(!v.Alive || u.Side!=v.Side || amount<=0 || duration<=0)return;
        int previous=v.Shield,end=v.ShieldEnd;
        v.Shield=Math.Max(previous,amount);
        v.ShieldEnd=Math.Max(end,Now+duration);
        // A shield replaces a smaller shield. Log only the increase,
        // with zero reserved for a real extension of the remaining time.
        if(v.Shield!=previous || v.ShieldEnd!=end)
            Emit(Spark.Shield,u,v.At,default,v.Shield-previous,v.Id,Source(u));
    }
    public int Heal(Unit u,Unit v,int amount)
    {
        if(!v.Alive || u.Side!=v.Side || amount<=0)return 0;
        if(v.Injured>Now && v.Hp<v.MaxHp){v.Injured=0;amount=(amount+1)/2;Emit(Spark.Break,v,v.At);}
        int value=Math.Min(amount,v.MaxHp-v.Hp);
        if(value>0)
        {
            if(v.Hp<v.MaxHp/5 && v.Hp+value>=v.MaxHp/5 && u!=v)u.Stats.Saves++;
            v.Hp+=value;u.Stats.Healing+=value;
            Emit(Spark.Heal,u,v.At,default,value,v.Id,Source(u));
        }
        return value;
    }
    bool Defended(Unit striker,Unit target,int amount,V incoming)
    {
        if(target.Parry>Now && target.Kind==Kind.Kael &&
           (!Contest(target) || target.Build.B<4 || V.Dot(target.Face,incoming-target.At)>=-.2f))
        {
            Counter(target,striker);return true;
        }
        foreach(var defender in Actors)
        {
            if(!Ally(target,defender) || defender.Parry<=Now || defender.Kind!=Kind.Kael ||
               defender.Build.B<2 || defender.Stunned>Now)continue;
            var d=target.At-defender.At;
            bool wide=defender.Build.B==4;
            if(wide && striker.Kind==Kind.Iven && V.Dot(defender.Face,incoming-defender.At)<-.2f)continue;
            if(d.LengthSquared()>(wide?20:9) || V.Dot(d,defender.Face)>.65f ||
               Abs(V.Dot(Side(defender.Face),d))>(wide?3.5f:1.45f))continue;
            defender.Stats.Absorbed+=amount;
            if(target.Hp<=amount)defender.Stats.Saves++;
            Counter(defender,striker);return true;
        }
        return false;
    }

    public bool Hit(Unit from,Unit v,int damage,bool canParry=true,bool shot=false)=>
        HitFrom(from,v,damage,canParry,shot,from.At);
    bool HitFrom(Unit from,Unit v,int damage,bool canParry,bool shot,V source,V? flight=null,int phase=-1)
    {
        if(damage<=0 || !Enemies(from,v) || v.Invulnerable)return false;
        if(v.Kind==Kind.Iria && !Lake.InPool(from.Pet && Live(from.Owner,out var handler)?handler.At:from.At))return false;
        if(!Ground.Visible(source,v.At))
        {
            if(from.Player)Emit(Spark.Obstructed,from,from.At,Normal(v.At-from.At,from.Face),0,-1,Source(from));
            return false;
        }
        if(v.Safe>Now)
        {
            if(v.Player && v.Action.Slot==Slot.Dodge)
                Emit(Spark.Slipped,v,v.At,v.Action.Direction,damage,from.Id,Source(from));
            return false;
        }
        v.Contact=from.Contact=Now;
        if(Riposte(v,from))return false;
        if(Eludes(from,v))return false;
        // A rune may turn the shot behind a shield while the caster stays
        // in front. Resolve armour, guard and recoil on the incoming ray.
        V incoming=flight is {} ray?v.At-Normal(ray,from.Face)*4:source;
        if(canParry && Defended(from,v,damage,incoming))return false;
        if(v.Interceptor>Now)
        {
            v.Interceptor=0;v.Stats.Absorbed+=damage;Emit(Spark.Guard,v,v.At,v.Face,damage,from.Id);
            return false;
        }
        if(v.Duty==Duty.Cooling && v.Kind==Kind.Turret)damage=damage*3/2;
        if(from.Kind==Kind.Kael)
        {
            if(from.Empowered>Now)damage=(int)(damage*(Contest(from)?1.24f:1.35f));
            else if(Source(from)!=Slot.R)from.Gauge=Min(100,from.Gauge+damage*.27f);
        }
        if(v.Kind==Kind.Cairn)
        {
            if(Armoured(v,incoming))damage=Math.Max(1,damage/4);
            else if(Exposed(v,incoming))damage=damage*3/2;
        }
        if(v.Kind==Kind.Crab && ValeHunts.Seam(v,incoming))damage=damage*4/3;
        damage=Break(from,v,ContestPower(from,v,damage));
        if(v.Traits.Defence>0)damage=Math.Max(1,(int)(damage*(1-v.Traits.Defence)));
        if(v.Guard>Now)
        {
            if(v.Kind==Kind.Kael)Seal(v,GuardSeal);
            damage=(damage+1)/2;
        }
        damage=ReduceByGuard(from,v,damage,shot,incoming);
        return ApplyLoss(from,v,damage,incoming,phase);
    }
    bool ApplyLoss(Unit from,Unit v,int damage,V incoming,int phase=-1)
    {
        if(v.Shield>0)
        {
            int shield=Math.Min(v.Shield,damage);
            v.Shield-=shield;damage-=shield;v.Stats.Absorbed+=shield;
            Emit(Spark.Absorbed,from,v.At,Normal(v.At-incoming,v.Face),shield,v.Id,Source(from),phase);
            if(v.Shield==0)Emit(Spark.Break,v,v.At);
        }
        if(damage<=0)return false;
        if(from.Owner>=0 && Live(from.Owner,out var owner))owner.Contact=Now;
        int lost=Math.Min(damage,v.Hp-v.PhaseFloor);
        if(lost<=0)return false;
        v.Hp-=lost;v.LastHit=Now;v.Stats.Received+=lost;from.Stats.Damage+=lost;
        if(from.Pet && Live(from.Owner,out var handler))handler.Stats.Damage+=lost;
        if(from.Kind is Kind.Fenna or Kind.Lynx)Affinity(from,v);
        if(v.Kind==Kind.Nyra)Flicker(v,22);else v.Invisible=0;
        v.Slayer=from.Id;
        if(!v.Player)v.Target=from.Id;
        if(from.Kind==Kind.Orren && from.Action.Slot==Slot.Basic)
        {from.FlankId=v.Id;from.FlankEnd=Now+213;}
        Emit(Spark.Contact,from,v.At,Normal(v.At-incoming,v.Face),lost,v.Id,Source(from),phase);
        Damaged?.Invoke(from,v,lost);
        if(v.Hp==0)
        {
            v.LostAt=Now;v.Stats.Deaths++;
            if(!v.Pet)
            {
                from.Stats.Kills++;
                if(from.Pet && Live(from.Owner,out var keeper))keeper.Stats.Kills++;
            }
            else Depart(v);
            v.Input=default;v.Action=default;v.Queue=null;v.Parry=v.Safe=v.Guard=0;
            Emit(Spark.Fall,v,v.At,v.Face,lost,from.Id);
            Reap(from,v);
            // Expire in place so a kill while traversing fields never invalidates an iterator.
            foreach(var f in Fields)if(f.Owner==v.Id)f.End=Now;
            foreach(var pet in Actors)if(pet.Owner==v.Id)pet.Hidden=true;
        }
        return true;
    }
    void BasicHit(Unit u)
    {
        if(u.Kind==Kind.Nyra){NightStrike(u);return;}
        if(u.Kind==Kind.Thessa){Mote(u);return;}
        var kit=u.Kit!;
        if(kit.Reach>4)
        {
            Fire(u,ShotKind.Basic,u.At,u.Action.Direction,.39f,kit.Reach+.38f,.46f,kit.Attack);
            return;
        }
        int damage=kit.Attack;
        var reach=SwingReach(u,Now);
        Unit? target=null;float best=float.MaxValue;
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || !Arc(u.At,u.Face,v.At,reach,1.06f))continue;
            if(v.Id==u.Action.Target && Sight(u,v)){target=v;break;}
            var dist=V.DistanceSquared(u.At,v.At);
            if(dist>=best)continue;
            target=v;best=dist;
        }
        Emit(Spark.Cut,u,u.At,u.Face);
        if(target!=null)BasicDamage(u,target,damage);
        else Emit(Spark.Miss,u,u.At+u.Face*reach,u.Face);
    }
    bool BasicDamage(Unit u,Unit v,int damage,bool shot=false)
    {
        if(!Adventure || !u.Split || !v.Wild)return Hit(u,v,damage,shot:shot);
        if(!Hit(u,v,damage*7/10,shot:shot))return false;
        Unit? nearest=null;
        float range=3.6f*3.6f;
        foreach(var w in Actors)
        {
            if(w==v || !w.Wild || w.Target!=u.Id || !w.InCombat(Now) || !Enemies(u,w))continue;
            float d=V.DistanceSquared(v.At,w.At);
            if(d>=range)continue;
            nearest=w;range=d;
        }
        if(nearest==null)return true;
        var saved=u.Gauge;
        Hit(u,nearest,damage/2,false);
        u.Gauge=saved;
        Emit(Spark.Chain,u,v.At,nearest.At-v.At,0,nearest.Id,Slot.Basic);
        return true;
    }

    // Non-player attacks use the same wind-up, footprint and impact schedule as the HUD.
    void CreatureHit(Unit u)
    {
        if(u.Pet){PetHit(u);return;}
        if(u.Kind==Kind.Founder){HammerHit(u);return;}
        if(u.Awake){BeastHit(u);return;}
        var a=u.Action;
        bool thrust=a.Step==ActionStep.Lunge;
        var end=a.Origin+a.Direction*6.9f;
        Emit(Spark.Cut,u,a.Origin,a.Direction);
        foreach(var v in Actors)
        {
            if(!Enemies(u,v))continue;
            bool inside=thrust?LineDistance(v.At,a.Origin,end)<.85f:Arc(u.At,a.Direction,v.At,3.8f,1.9f);
            if(inside)Hit(u,v,86);
        }
    }
    void CreatureStep(Unit u)
    {
        if(u.Pet){PetStep(u);return;}
        if(u.Awake){BeastStep(u);return;}
        if(!u.Free(Now) || u.Kind!=Kind.Trainer || u.NextThink>Now || !Live(u.Target,out var v))return;
        var dir=Normal(v.At-u.At,u.Face);u.Face=dir;
        if(V.Distance(u.At,v.At)>6.25f)
        {
            if(u.Rooted<=Now)Stalk(u,dir*(u.Pace(Now)/Hz));
            return;
        }
        int windup=25+(u.Clock++*17+u.Id*3)%23;
        u.Action=new() {Start=Now,Slot=Slot.Q,Step=ActionStep.Lunge,Impact=Now+windup,End=Now+windup+27,
            Direction=dir,Origin=u.At,Goal=u.At+dir*6.9f,To=u.At,Target=v.Id};
        u.NextThink=Now+177+u.Clock*29%66;
        if(v.Kind==Kind.Kael)u.NextThink=Math.Max(u.NextThink,v.Timers[(int)Slot.W]+20);
        Emit(Spark.Windup,u,u.Action.Goal,dir);
    }
}
