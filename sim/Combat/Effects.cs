#nullable enable
using System;
using static System.MathF;
using V = System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    // A projectile may land while its owner is already casting another spell.
    int effectActor=-1;
    Slot effectSource;
    Slot Source(Unit u)=>effectActor==u.Id?effectSource:u.Action.Slot;
    public Field Make(Unit u,FieldKind kind,V a,V b,float radius,int duration,int power=0,int delay=0)
    {
        var f=new Field{Kind=kind,Source=Source(u),Id=++nextEffect,Owner=u.Id,Born=Now,Start=Now+delay,End=Now+delay+duration,
            A=a,B=b,Radius=radius,Power=power};
        Fields.Add(f);
        return f;
    }
    Shot Fire(Unit u,ShotKind kind,V origin,V dir,float speed,float distance,float radius,int power,
        bool pierces=false,bool child=false,int cmdTarget=-1,Slot slot=Slot.None)
    {
        var s=new Shot{Kind=kind,Source=slot!=Slot.None?slot:kind==ShotKind.Manual && At(u.Owner) is Unit handler?handler.Action.Slot:Source(u),Id=++nextEffect,Owner=u.Id,At=origin,Velocity=dir*speed,Start=Now,
            End=Now+(int)Ceiling(distance/speed),Radius=radius,Power=power,Pierces=pierces,Child=child,Target=cmdTarget};
        Shots.Add(s);
        Emit(Spark.Cast,u,origin,dir,power,slot:slot);
        return s;
    }

    bool Intercept(Shot s,Unit source)
    {
        for(int i=Fields.Count-1;i>=0;i--)
        {
            var f=Fields[i];
            if(!f.Active(Now) || !Live(f.Owner,out var caster) || !Enemies(source,caster))continue;
            if(WallStops(f,caster,source,s))return true;
            if(StopWall(f,caster,source,s.Power,s.At-s.Velocity,s.At))return true;
            if(f.Kind==FieldKind.Footprints && f.Power>0 && !s.Pierces &&
                LineDistance(LurePoint(f,Now),s.At-s.Velocity,s.At)<=f.Radius)
            {
                f.End=Now;
                caster.Stats.Absorbed+=s.Power;
                Emit(Spark.Absorbed,source,s.At,s.Velocity,s.Power,caster.Id,s.Source);
                Emit(Spark.Break,caster,s.At,slot:f.Source);
                return true;
            }
            if(f.Kind==FieldKind.Cover && Crosses(f,s.At-s.Velocity,s.At))
            {
                caster.Stats.Absorbed+=s.Power;
                f.Health-=s.Power;
                if(f.Health<=0 || f.Power==0)f.End=Now;
                Emit(Spark.Guard,caster,s.At,f.Move,s.Power,source.Id);
                return true;
            }
            if(f.Kind is FieldKind.Shadow or FieldKind.Mirage && f.Contains(s.At))
            {
                Dispel(caster,source,f);return true;
            }
            if(f.Kind==FieldKind.Ward && f.Contains(s.At))
            {
                f.End=Now;Emit(Spark.Absorbed,source,s.At,s.Velocity,s.Power,caster.Id,s.Source);
                caster.Stats.Absorbed+=s.Power;
                if(caster.Kind==Kind.Iven)WardReturn(caster,f,s);
                Emit(Spark.Break,caster,s.At);return true;
            }
            if(f.Kind==FieldKind.Dome && V.DistanceSquared(s.At,f.A)<1.17f)
            {
                Emit(Spark.Absorbed,source,s.At,s.Velocity,Math.Min(f.Health,s.Power),caster.Id,s.Source);
                f.Health-=s.Power;
                if(f.Health<=0){f.End=Now;Emit(Spark.Break,caster,f.A);}
                return true;
            }
        }
        foreach(var u in Actors)if(u.Stones>0 && Enemies(source,u) && Shielded(u,source,s))return true;
        foreach(var u in Actors)
        {
            if(!Enemies(source,u) || u.Catch<=Now || V.DistanceSquared(u.At,s.At)>2.89f)continue;
            if(u.Kind==Kind.Orren)
            {
                if(!Holding(u) || !Facing(u.Face,-s.Velocity) || V.Dot(u.Face,s.At-u.At)<-.11f)continue;
                Blocked(u,u,source,s.Power);
            }
            u.Catch=0;Emit(Spark.Break,u,s.At);
            if(u.Kind==Kind.Kael)
                ArmReturn(u,u.Build.First==1?Slot.D:Slot.F,source.At);
            return true;
        }
        return false;
    }

    void StepShots()
    {
        for(int i=Shots.Count-1;i>=0;i--)
        {
            var s=Shots[i];
            if(!Live(s.Owner,out var u)){Shots.RemoveAt(i);continue;}
            if(s.Kind is ShotKind.Crescent or ShotKind.Homing)
            {
                effectActor=u.Id;effectSource=s.Source;
                if(FlyBlade(u,s))Shots.Remove(s);
                continue;
            }
            if(s.Kind==ShotKind.Thread)
            {
                effectActor=u.Id;effectSource=s.Source;
                if(FlyThread(u,s))Shots.Remove(s);
                continue;
            }
            if(Now>=s.End)
            {
                if(s.Kind==ShotKind.Ember){effectActor=u.Id;effectSource=s.Source;Explode(u,s,s.At);}
                if(u.Player && s.Seen.Count==0 && s.Grazed==null && s.Kind is not (ShotKind.Fan or ShotKind.Cinder or ShotKind.Magma) &&
                   !(s.Child && s.Kind==ShotKind.Shard))
                    Emit(Spark.Miss,u,s.At,s.Velocity,0,-1,s.Source);
                Shots.RemoveAt(i);continue;
            }
            effectActor=u.Id;effectSource=s.Source;
            Home(s);
            var last=s.At;
            s.At+=s.Velocity;
            if(!Ground.Visible(last,s.At))
            {
                if(u.Player && s.Kind!=ShotKind.Fan)Emit(Spark.Obstructed,u,last,s.Velocity,0,-1,s.Source);
                if(s.Kind==ShotKind.Ember)Explode(u,s,last);
                Shots.RemoveAt(i);continue;
            }
            if(Intercept(s,u)){Shots.RemoveAt(i);continue;}
            if(Kindle(u,s,last)){Shots.RemoveAt(i);continue;}
            if(s.Kind==ShotKind.Shard)Refract(u,s);
            if(s.Kind==ShotKind.Bell && u.Kind==Kind.Sera)RingFlower(u,last,s.At);
            if(u.Kind==Kind.Liora && u.Build.B>=3)TriggerHunt(u,s,last);
            bool hook=s.Kind==ShotKind.Chain;
            if(hook && u.Build.C>=2 && Ground.Hook(last,s.At,out var anchor))
            {
                Attach(u,-1,anchor);
                Shots.RemoveAt(i);continue;
            }
            for(int j=0;j<Actors.Count;j++)
            {
                var v=Actors[j];
                if(v==u || !v.Alive || s.Seen.Contains(v.Id) || Seeks(s) && s.Target!=v.Id)continue;
                bool allyHook=hook && u.Build.B>=3 && s.Target==v.Id && Ally(u,v);
                bool relay=s.Kind==ShotKind.Dart && s.Child && v.Player && Ally(u,v);
                if(!allyHook && !relay && !Enemies(u,v))continue;
                if(LineDistance(v.At,last,s.At)>s.Radius+Max(0,v.Radius-.48f))continue;
                if(v.Safe>Now || v.Glide>Now && High(s))
                {
                    if(Seeks(s))s.End=Now+1;
                    if(!allyHook && !relay && v.Player && (v.Action.Slot==Slot.Dodge || v.Glide>Now) &&
                        (s.Grazed??=[]).Add(v.Id))
                    {
                        Emit(Spark.Slipped,v,v.At,v.Face,s.Power,u.Id,s.Source);
                        if(v.Kind==Kind.Liora && v.Glide>Now)
                        {
                            v.Gauge=Min(72,v.Gauge+36);
                            v.Quick=Math.Max(v.Quick,Now+39);
                        }
                    }
                    continue;
                }
                s.Seen.Add(v.Id);
                if(relay)
                {
                    Protect(u,v,82,151);s.Child=false;Emit(Spark.Chain,u,v.At,s.Velocity,82,v.Id);
                    continue;
                }
                var feather=u.Kind==Kind.Liora?CrossingShot(u,v,s):null;
                int plus=feather==null?0:CrossBonus(v);
                bool basic=s.Kind is ShotKind.Basic or ShotKind.Mote;
                bool shard=s.Kind is ShotKind.Shard or ShotKind.EchoShard or ShotKind.Bell;
                bool landed=basic?BasicDamage(u,v,s.Power+plus,true):s.Kind==ShotKind.Orb?OrbHit(u,v,s):s.Kind==ShotKind.Magma?Splinter(u,v,s.Power,s.Critical):
                    s.Kind==ShotKind.Ember?Spell(u,v,Kindled(u,v,s.Power),s.Critical,last):allyHook ||
                    HitFrom(u,v,Arrival(u,s)+plus,true,true,shard?last:u.At,shard?s.At-last:null,
                        shard?s.Kind==ShotKind.EchoShard?(int)ActionStep.Follow:0:-1);
                if(landed && feather!=null)Crosscut(u,v,s,feather);
                if(landed && s.Kind==ShotKind.Mote)Load(u);
                if(!basic && landed)
                {
                    if(u.Kind==Kind.Orren && s.Kind==ShotKind.Spear && v.Alive)Disable(u,v,42,true);
                    if(hook && v.Alive)Attach(u,v.Id,v.At);
                    if(s.Kind==ShotKind.EchoShard && v.Alive)BindEcho(u,v);
                    if(u.Kind==Kind.Kael && s.Kind==ShotKind.Riposte)ChainReturn(u,v);
                    if(s.Kind==ShotKind.Javelin && v.Alive)MarkHunt(u,v);
                    if(s.Kind==ShotKind.Dart)Prime(u,v);
                    if(s.Kind==ShotKind.Cinder)Make(u,FieldKind.Blast,v.At,v.At,2.1f,2,70,42);
                    if(u.Kind==Kind.Liora && v.Alive)ArrowHit(u,s,v);
                    if(u.Kind==Kind.Sera && v.Alive && s.Kind==ShotKind.Bell)Discord(u,v);
                }
                if(s.Kind==ShotKind.Shard && Contest(u) && v.Pet)continue;
                if(s.Kind==ShotKind.Ember){if(!s.Pierces || s.Prompt)Explode(u,s,s.At);else{Sear(v);if(s.Heat>=.5f)Steam(u,s.At,1);}}
                if(s.Prismatic)Fan(u,s,Normal(s.Velocity,u.Face));
                if(s.Pierces)
                {
                    if(s.Kind==ShotKind.Bell && Contest(u) && v.Player)s.Power=Scale(s.Power,55);
                    if(s.Kind==ShotKind.Pierce && Contest(u) && v.Player && s.Seen.Count==1)s.Power=Scale(s.Power,134);
                    continue;
                }
                Shots.RemoveAt(i);break;
            }
        }
    }
    void StepFields()
    {
        for(int i=Fields.Count-1;i>=0;i--)
        {
            var f=Fields[i];
            if(!Live(f.Owner,out var u) || f.End<=Now){Fields.RemoveAt(i);continue;}
            effectActor=u.Id;effectSource=f.Source;
            if(f.Silenced>Now)continue;
            if(Now<f.Start)
            {
                if(f.Kind is FieldKind.Thorns or FieldKind.Pollen && (u.Action.Ready || u.Action.Start!=f.Born))Fields.RemoveAt(i);
                continue;
            }
            if(u.Kind is Kind.Newt or Kind.Founder && FoundryEffect(u,f))continue;
            if(u.Awake && HillEffect(u,f))continue;
            if(u.Kind==Kind.Iven && f.Kind==FieldKind.Prism)continue;
            if(u.Kind==Kind.Kael && SwordField(u,f))continue;
            if(u.Kind==Kind.Nyra && NightField(u,f))continue;
            if(u.Kind==Kind.Thessa && SpellField(u,f))continue;
            if(u.Kind==Kind.Fenna && FennaEffect(u,f))continue;
            if(u.Kind==Kind.Tamo && GearEffect(u,f))continue;
            if(f.Kind==FieldKind.Escort)
            {
                foreach(var escort in Actors)
                    if(Ally(u,escort) && escort.Player && escort.Prev!=escort.At && f.Contains(escort.At) &&
                       f.Seen.Add(escort.Id))Protect(u,escort,f.Power,83);
                continue;
            }
            if(f.Kind==FieldKind.Wall)continue;
            if(u.Kind==Kind.Liora && StepHunt(u,f))continue;
            if(u.Kind==Kind.Sera && StepSong(u,f))continue;
            if(f.Kind==FieldKind.Convergence && f.Start==Now)
                Emit(Spark.Burst,u,f.A,default,f.Power,slot:f.Source);
            if(f.Kind is FieldKind.Surge or FieldKind.Thorns){f.A+=f.Move;f.B+=f.Move;}
            int share=f.Kind is FieldKind.Strand or FieldKind.Surge or FieldKind.Convergence?Crowd(u,f,58):100;
            foreach(var v in Actors)
            {
                if(!v.Alive)continue;
                bool enemy=Enemies(u,v);
                switch(f.Kind)
                {
                    case FieldKind.Thorns when enemy:
                        if(f.Contains(v.At) && f.Seen.Add(v.Id) && Hit(u,v,f.Power))Disable(u,v,31,true);
                        break;
                    case FieldKind.Rune when enemy:
                        float dist=V.Distance(v.At,f.A);
                        // One pulse per rim, distinct from the alarm inside
                        // the stone. Negative keys keep the two visits separate.
                        if(u.Build.B>0 && Abs(dist-f.Radius)<.49f && f.Seen.Add(~v.Id))
                            v.Slow=Math.Max(v.Slow,Now+24);
                        if(u.Build.C>=3 && dist<=f.Radius && f.Seen.Add(v.Id))
                        {
                            v.Revealed=Now+132;Emit(Spark.Alert,u,f.A,default,0,v.Id);
                        }
                        break;
                    case FieldKind.Snare when enemy:
                        if(f.Contains(v.At)!=f.Contains(v.Prev) && f.Seen.Add(v.Id))Disable(u,v,47,true);
                        break;
                    case FieldKind.Strand:
                    case FieldKind.Surge:
                    case FieldKind.Convergence:
                        if(!f.Contains(v.At) || !f.Seen.Add(v.Id))break;
                        if(!enemy)
                        {
                            if(f.Kind==FieldKind.Strand && u.Build.C>=1 && u.Side==v.Side)Protect(u,v,63,105);
                            break;
                        }
                        if(Hit(u,v,Scale(f.Power,share)))
                        {
                            var d=Normal(f.B-f.A,u.Face);
                            if(f.Kind==FieldKind.Strand && (u.Build.B>=3 || f.Flipped))
                                Push(u,v,Side(d)*(f.Flipped?-1.85f:1.85f));
                            if(f.Kind==FieldKind.Surge)Push(u,v,f.Move*15);
                        }
                        break;
                    case FieldKind.Dome:
                        if(!enemy && f.Contains(v.At) && (Now-f.Start)%75==0)Protect(u,v,f.Power,76);
                        if(enemy && v.Player && v.Kit!.Reach<=4 && v.Action.Slot==Slot.Basic &&
                           v.Action.Impact==Now && Arc(v.At,v.Face,f.A,v.Kit.Reach,1.06f))
                        {
                            f.Health-=v.Kit.Attack;
                            if(f.Health<=0){f.End=Now;Emit(Spark.Break,u,f.A); }
                        }
                        break;
                }
            }
        }
    }
}
