#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    void IvenHit(Unit u)
    {
        var cast=u.Action;
        switch(cast.Slot)
        {
            case Slot.Q when cast.Step==ActionStep.Follow:
                // The echo is a separate aimed projectile. It has no bounce,
                // no automatic target selection and cannot spawn another echo.
                if(!Reachable(u,cast.Origin))
                {
                    Emit(Spark.Obstructed,u,cast.Origin,cast.Direction);return;
                }
                Fire(u,ShotKind.EchoShard,cast.Origin,cast.Direction,EchoSpeed,EchoRange,.52f,cast.Charge);
                Emit(Spark.Reprise,u,cast.Origin,cast.Direction,cast.Charge);
                break;
            case Slot.Q:
                var ray=V.DistanceSquared(cast.Origin,cast.Goal)>1?
                    Normal(cast.Goal-u.At,cast.Direction):cast.Direction;
                var shard=Fire(u,ShotKind.Shard,u.At,ray,ShardSpeed,ShardRange,.55f,cast.Charge==2?99:76);
                if(u.TagEnd>Now)
                {
                    u.TagEnd=0;
                    shard.Prismatic=true;
                    // With no stone in our path the fan opens at the staff.
                    // An earlier shard still in flight cannot steal this charge.
                    if(!CrossesRune(u,u.At,u.At+ray*ShardRange))Fan(u,shard,ray);
                }
                break;
            case Slot.W:
                var point=cast.Goal;
                var rune=Carve(u,point);
                bool clash=false;
                int spread=Crowd(u,rune,44);
                foreach(var v in Actors)
                    if(Enemies(u,v) && rune.Contains(v.At) && Hit(u,v,Scale(38,spread),!Contest(u)) && v.Player)clash=true;
                if(clash && spread==100 && Contest(u) && V.DistanceSquared(point,u.At)<2.78f*2.78f)
                    Protect(u,u,u.Build.B==4?47:26,52);
                Emit(Spark.Cast,u,point,u.Face);
                break;
            case Slot.E:
                if(cast.Step==ActionStep.Follow)
                {
                    if(Stone(u,1) is {} shifted)shifted.A=shifted.B=cast.Goal;
                }
                else
                {
                    if(cast.Charge<2)Carve(u,cast.Goal);
                    if(u.Build.A>=3 && Pair(u,out _,out _))u.AltEnd=Now+137;
                }
                if(ActiveThread(u) is {} old)old.End=Now;
                Make(u,FieldKind.Strand,cast.Origin,cast.Goal,ThreadWidth(cast.Charge),148,
                    cast.Charge==2?88:cast.Charge==1?71:52);
                Emit(Spark.Chain,u,cast.Origin,cast.Goal-cast.Origin,cast.Charge);
                break;
            case Slot.R:
                Shatter(u,cast);
                break;
            default:
                WeaveTechnique(u,cast);
                break;
        }
    }

    public Field? ActiveThread(Unit u)
    {
        foreach(var f in Fields)
            if(f.Kind==FieldKind.Strand && f.Source==Slot.E && f.Owner==u.Id && f.Active(Now))return f;
        return null;
    }
    void Shatter(Unit u,ActionState cast)
    {
        if(cast.Step==ActionStep.Follow)
        {
            if(Owned(u,FieldKind.Dome) is not {} ward)
            {
                Emit(Spark.Break,u,cast.Origin);return;
            }
            int power=112+Math.Clamp(DomeHealth-ward.Health,0,DomeHealth)/2;
            ward.End=Now;
            Make(u,FieldKind.Convergence,ward.A,ward.A,ward.Radius,2,power);
            Emit(Spark.Collapse,u,ward.A,default,power);
            return;
        }
        var from=cast.Origin;var to=cast.Goal;var center=(from+to)/2;
        float width=Weave(u).Radius;
        int Power(int full)=>Scale(full,cast.Charge==2?100:cast.Charge==1?79:57);
        if(u.Build.A==4)
            Make(u,FieldKind.Convergence,center,center,width,2,Power(305),26);
        else if(u.Build.B==4)
        {
            V n=WaveDirection(from,to,cast.Direction);
            var f=Make(u,FieldKind.Surge,from,to,width,46,Power(148));
            f.Move=n*.178f;
        }
        else if(u.Build.C==4)
            Make(u,FieldKind.Dome,center,center,width,310,Power(64)).Health=DomeHealth;
        else Make(u,FieldKind.Strand,from,to,width,2,Power(228));
        // A stone which expired during a warning was already committed.
        // Leave unrelated stones beyond sight and later placements alone.
        foreach(var f in Fields)
            if(f.Owner==u.Id && f.Kind==FieldKind.Rune && f.CommittedAt==cast.Start)f.End=Now;
        u.AltEnd=0;
        Emit(Spark.Burst,u,from,to-from);
    }
    public static V WaveDirection(V from,V to,V facing)
    {
        V dir=Normal(Side(to-from),facing);
        return V.Dot(dir,facing)<0?-dir:dir;
    }

    void WeaveTechnique(Unit u,ActionState cast)
    {
        switch(u.Build.Technique(cast.Slot))
        {
            case 0:
                u.TagEnd=Now+340;Emit(Spark.Cast,u,u.At);break;
            case 1:
                var a=Stone(u);var b=Stone(u,1);
                if(a==null)Carve(u,cast.Goal);
                else
                {
                    a.A=a.B=Ground.Path(u,a.A,Limit(a.A,cast.Goal,4.2f));
                    if(b!=null)b.A=b.B=Ground.Path(u,b.A,Limit(b.A,cast.Goal,4.2f));
                }
                Make(u,FieldKind.Convergence,cast.Goal,cast.Goal,2.1f,2,a==null?48:78);
                break;
            case 2:
                Make(u,FieldKind.Crosswind,cast.Goal,cast.Goal,1.7f,350).Move=Side(cast.Direction);
                Emit(Spark.Shunt,u,cast.Goal,Side(cast.Direction));break;
            case 3:
                if(ActiveThread(u) is {} strand)
                {
                    strand.Flipped=true;strand.Seen.Clear();strand.Power=57;
                    // The returning sweep can reach a target pushed off by
                    // the outward tide. The thread is spent after the return.
                    strand.Radius=2.24f;strand.End=Math.Min(strand.End,Now+3);
                    Emit(Spark.Chain,u,strand.B,strand.A-strand.B,-1);
                }
                else
                {
                    foreach(var v in Actors)
                        if(Enemies(u,v) && V.DistanceSquared(u.At,v.At)<=9 &&
                           Hit(u,v,37))Push(u,v,Normal(v.At-u.At,u.Face)*1.95f);
                    Emit(Spark.Shunt,u,u.At,default,3);
                }
                break;
            case 4:
                var ward=Make(u,FieldKind.Ward,cast.Goal,cast.Goal,2.1f,155);
                foreach(var mate in Actors)
                    if(mate.Alive && (mate==u || Ally(u,mate)) && ward.Contains(mate.At))Protect(u,mate,38,95);
                Emit(Spark.Deflect,u,cast.Goal,cast.Direction);break;
            case 5:
                var origin=u.At;
                Field? pick=null;
                foreach(var f in Fields)
                    if(f.Id==cast.Target && f.Kind==FieldKind.Rune && f.Owner==u.Id && f.Active(Now))pick=f;
                if(pick!=null){pick.End=Now;u.AltEnd=0;}
                else Carve(u,origin,214);
                u.At=cast.Goal;
                Emit(Spark.Fold,u,origin,u.At-origin,pick==null?0:1);
                break;
        }
    }

    void SeedEcho(Unit u,Shot shot,V anchor,V direction,int power)
    {
        var old=Owned(u,FieldKind.Prism);
        if(shot.EchoSeeded)
        {
            if(old==null || old.Target!=shot.Id || old.Power>=power)return;
            old.A=old.B=anchor;old.Move=direction;old.Power=power;
        }
        else
        {
            if(old!=null)old.End=Now;
            shot.EchoSeeded=true;
            int life=Math.Min(PrismLifetime,u.Timers[(int)Slot.Q]-Now);
            if(life<=2)return;
            var echo=Make(u,FieldKind.Prism,anchor,anchor,.64f,life,power);
            echo.Target=shot.Id;echo.Move=direction;
        }
        Emit(Spark.Refraction,u,anchor,direction,power,-1,Slot.Q);
    }
    void BindEcho(Unit u,Unit victim)
    {
        if(ActiveThread(u) is {} line && line.Contains(victim.At) && Disable(u,victim,32,true))
            Emit(Spark.Pin,u,victim.At,Normal(line.B-line.A,u.Face),victim.Rooted-Now,victim.Id,Slot.Q);
    }
    void WardReturn(Unit u,Field ward,Shot s)
    {
        // A catch is independent of the cooldown of the ordinary shard.
        if(Owned(u,FieldKind.Prism) is {} old)old.End=Now;
        var echo=Make(u,FieldKind.Prism,ward.A,ward.A,.64f,PrismLifetime,65);
        echo.Move=Normal(-s.Velocity,u.Face);
        echo.Source=ward.Source;
        Emit(Spark.Refraction,u,ward.A,echo.Move,65,-1,Slot.Q);
    }
    bool CrossesRune(Unit u,V from,V to)
    {
        foreach(var f in Fields)
            if(f.Kind==FieldKind.Rune && f.Owner==u.Id && f.Active(Now) && LineDistance(f.A,from,to)<=f.Radius)return true;
        return false;
    }
    void Fan(Unit u,Shot shot,V d)
    {
        shot.Prismatic=false;
        for(int s=-1;s<=1;s+=2)
            Fire(u,ShotKind.Shard,shot.At,Rotate(d,s*.48f),.375f,7,.42f,42,child:true,slot:Slot.Q);
    }

    public static V WindShift(Field f,V position,V incoming)
    {
        V normal=Side(Normal(incoming,V.UnitX));
        // Moving the centre to the other side of a shot changes the sign.
        if(V.Dot(normal,f.A-position)<-.035f)normal=-normal;
        return normal*1.6f;
    }

    void Refract(Unit u,Shot shot)
    {
        if(shot.Child)return;
        // An echo appends a field, so walk only the original stones.
        int count=Fields.Count;
        for(int i=0;i<count;i++)
        {
            var f=Fields[i];
            if(!f.Active(Now) || f.Owner!=u.Id || f.Kind is not (FieldKind.Rune or FieldKind.Crosswind) ||
               !f.Contains(shot.At) || !shot.Visited.Add(f.Id))continue;
            var d=Normal(shot.Velocity,u.Face);
            if(f.Kind==FieldKind.Crosswind)
            {
                var off=WindShift(f,shot.At,d);
                if(!Ground.Visible(shot.At,shot.At+off))continue;
                shot.At+=off;
                f.End=Now;
                Emit(Spark.Shunt,u,shot.At-off,off,1,-1,Slot.Q);
                SeedEcho(u,shot,f.A,d,53);
                continue;
            }
            shot.Bounces++;
            if(u.Build.A>=1)
            {
                d=StoneDirection(u,f,shot.At,d,shot.Bounces);
                shot.Velocity=d*.42f;
                shot.End+=8;
                if(u.Build.A>=2 && shot.Bounces==2)shot.Power+=42;
            }
            bool fixedStone=u.Action is {Slot:Slot.E or Slot.R,Landed:false} a && a.Start==f.CommittedAt;
            if(u.Build.B>=2 && shot.Bounces==1 && !fixedStone)
                f.A=f.B=Ground.Path(u,f.A,f.A+d*1.15f);
            if(u.Build.C>=2)f.End=Math.Min(f.Born+960,f.End+120);
            if(shot.Prismatic)Fan(u,shot,d);
            SeedEcho(u,shot,f.A,d,shot.Bounces>=2?79:52);
        }
    }
}
