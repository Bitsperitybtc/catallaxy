#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    static bool Equipment(Field f)=>f.Kind is FieldKind.Trap or FieldKind.Tripwire or FieldKind.Wire or
        FieldKind.Ward or FieldKind.Dome or FieldKind.Cover or FieldKind.Charge or FieldKind.Mender or FieldKind.Crossing;
    public static bool Veiled(Field f,V p,V q)
    {
        float a=V.Dot(p-f.A,f.Move),b=V.Dot(q-f.A,f.Move);
        if(a*b>0)return f.Contains(p)||f.Contains(q);
        return f.Contains(V.Lerp(p,q,Math.Clamp(a/(a==b?1:a-b),0,1)));
    }
    void Angles(Unit u,Unit v)
    {
        if(u.Action.Slot==Slot.R)return;
        var bearing=Normal(u.At-v.At,-u.Face);
        float dot=V.Dot(v.Face,bearing);
        if(u.BearingId==v.Id && u.BearingUntil>Now && V.Dot(bearing,u.Bearing)<.59f)
        {
            u.Gauge=Min(100,u.Gauge+44);
            Emit(Spark.Ping,u,v.At,bearing,44,v.Id);
        }
        u.BearingId=v.Id;u.BearingUntil=Now+234;u.Bearing=bearing;
        if(u.Build.A<1 || dot>.4f)return;
        u.FlankId=v.Id;u.FlankEnd=Now+180;
        if(u.Build.A<3 || dot>-.51f)return;
        Field? trace=Owned(u,FieldKind.Scent);
        if(trace!=null && trace.Target!=v.Id){trace.End=Now;trace=null;}
        trace??=Make(u,FieldKind.Scent,v.At,v.At,.25f,180);
        trace.End=Now+180;trace.Target=v.Id;
    }
    public Field? Shadow(Unit u,V at)
    {
        Field? best=null;
        float min=float.MaxValue;
        foreach(var f in Fields)
        {
            if(f.Kind!=FieldKind.Shadow || f.Owner!=u.Id || !f.Active(Now))continue;
            float d=V.DistanceSquared(at,f.A);
            if(d<min){min=d;best=f;}
        }
        return best;
    }
    Unit? Prey(Unit u,V aim,int selected,float reach)
    {
        if(!Live(selected,out var v) || !Enemies(u,v))v=Nearest(u,aim,1.88f);
        return v!=null && V.Distance(u.At,v.At)<=reach && Sight(u,v)?v:null;
    }
    // The path tolerance handles numerical drift along a wall, but the
    // requested landing point itself still has to be walkable.
    bool Accessible(Unit u,V place)=>(Ground is not Province world || world.CanLand(u,place)) &&
        Ground.Visible(u.At,place) &&
        V.DistanceSquared(Ground.Path(u,u.At,place),place)<.05f;
    Outcome CheckNyra(Unit u,Order cmd,ActionStep step,int tech)
    {
        var spec=Description(u,cmd.Cast,step);
        V spot=Limit(u.At,cmd.Aim,spec.Reach);
        if(cmd.Cast==Slot.W && !Accessible(u,spot))return Outcome.NoTarget;
        if(cmd.Cast==Slot.E && step!=ActionStep.Follow)
        {
            var f=Shadow(u,cmd.Aim);
            if(f==null || V.Distance(u.At,f.A)>spec.Reach || !Accessible(u,f.A))return Outcome.NoTarget;
        }
        if(tech==0 || cmd.Cast==Slot.R && u.Build.C!=4)
        {
            var v=Prey(u,cmd.Aim,cmd.Selected,spec.Reach);
            if(v==null || !Accessible(u,v.At))return Outcome.NoTarget;
        }
        if(cmd.Cast==Slot.R && u.Rooted>Now)return Outcome.Locked;
        if((tech is 4 or 5 || cmd.Cast==Slot.R && u.Build.C==4) && !Accessible(u,spot))return Outcome.NoTarget;
        return Outcome.Started;
    }
    void StartNyra(Unit u,Order cmd)
    {
        ref var a=ref u.Action;
        int tech=a.Slot is Slot.D or Slot.F?u.Build.Technique(a.Slot):-1;
        // Two movement techniques share the short recovery of a leap.
        // Another evasive tool (Dodge or a prepared anchor) is still available.
        if(Contest(u) && tech is 0 or 3)
        {
            var other=a.Slot==Slot.D?Slot.F:Slot.D;
            if(u.Build.Technique(other) is 0 or 3)
                u.Timers[(int)other]=Math.Max(u.Timers[(int)other],Now+108);
        }
        if(a.Slot==Slot.E && a.Step!=ActionStep.Follow)
        {
            var f=Shadow(u,cmd.Aim)!;
            a.Target=f.Id;a.Goal=f.A;
            u.Face=a.Direction=Normal(f.A-u.At,u.Face);
            Emit(Spark.Chain,u,u.At,f.A-u.At);
        }
        if(a.Slot==Slot.R || tech==0)
        {
            var spec=Description(u,a.Slot,a.Step);
            var v=Prey(u,cmd.Aim,cmd.Selected,spec.Reach);
            a.Target=v?.Id??-1;
            if(v!=null)
            {
                a.Goal=v.At;a.Direction=u.Face=Normal(a.Goal-u.At,u.Face);
                if(tech==0)a.To=Ground.Path(u,u.At,v.At+u.Face*1.52f);
            }
            if(a.Slot==Slot.R){a.Charge=(int)u.Gauge;u.Gauge=0;}
        }
        if(tech==3)a.To=Ground.Path(u,u.At,a.Goal);
    }

    void Dispel(Unit u,Unit v,Field f)
    {
        f.End=Now;Emit(Spark.Break,u,f.A,u.Face,0,v.Id);
        if(u.Build.B>=3)
        {
            v.Revealed=Now+172;
            Emit(Spark.Reveal,u,v.At,u.Face,0,v.Id);
        }
    }
    void Interfere(Unit u,V at,float range,int duration,bool scan=false)
    {
        foreach(var f in Fields)
        {
            if(!Equipment(f) || f.End<=Now || !Live(f.Owner,out var owner) || !Enemies(u,owner) ||
               LineDistance(at,f.A,f.B)>range)continue;
            if(scan)f.Exposed=Now+205;
            else f.Silenced=Math.Max(f.Silenced,Now+duration);
            Emit(scan?Spark.Reveal:Spark.Break,u,f.A,u.Face,0,owner.Id);
        }
        foreach(var v in Actors)
        {
            if(v.Kind!=Kind.Turret || !Enemies(u,v) || V.Distance(v.At,at)>range)continue;
            if(scan)v.Revealed=Now+205;
            else{v.Muted=Math.Max(v.Muted,Now+duration);v.Action=default;}
            Emit(scan?Spark.Reveal:Spark.Break,u,v.At,u.Face,0,v.Id);
        }
    }
    void Shade(Unit u,ActionState a)
    {
        var sibling=Owned(u,FieldKind.Shadow);
        bool paired=a.Step==ActionStep.Follow && sibling!=null;
        if(!paired && sibling!=null)sibling.End=Now;
        var f=Make(u,FieldKind.Shadow,a.Goal,a.Goal,.59f,paired?sibling!.End-Now:251);
        f.Health=1;f.Move=u.Build.B>=1?u.Course*.057f:default;
        if(u.Build.C>=2)Interfere(u,f.A,4.6f,0,true);
        u.AltEnd=u.Build.B==4 && !paired?f.End:0;
        Emit(Spark.Ping,u,f.A,u.Face);
    }
    void Exchange(Unit u,ActionState a,Skill s)
    {
        if(a.Step==ActionStep.Follow)
        {
            u.Timers[(int)Slot.E]=Now+25;
            Emit(Spark.Miss,u,u.At,u.Face);return;
        }
        // Freeze during the visible fold. Never retarget another anchor if
        // the intended one expires, is popped, or ends up across a closed gate.
        var f=Fields.Find(x=>x.Id==a.Target && x.Kind==FieldKind.Shadow && x.Owner==u.Id);
        if(u.Rooted>Now || f==null || !f.Active(Now) || V.Distance(u.At,f.A)>s.Reach || !Accessible(u,f.A))
        {Emit(Spark.Miss,u,a.Goal,u.Face);return;}
        var old=u.At;u.At=f.A;f.A=f.B=old;f.Move=default;
        if(Contest(u) && u.Build.B==4)Protect(u,u,83,124);
        if(u.Build.C>=3)Make(u,FieldKind.Dark,old,old,2.1f,38,0,24);
        Emit(Spark.Swap,u,u.At,old-u.At);
    }
    bool NearTrap(V p)
    {
        foreach(var f in Fields)
            if(f.Kind is FieldKind.Trap or FieldKind.Tripwire or FieldKind.Wire or FieldKind.Charge &&
               f.Active(Now) && LineDistance(p,f.A,f.B)<2.54f)return true;
        return false;
    }
    void Nadir(Unit u,ActionState a,Skill s)
    {
        bool hit=false;
        if(u.Rooted<=Now && Accessible(u,a.Goal))
        {
            V entry=a.Goal-a.Direction*Min(.88f,V.Distance(a.Goal,u.At));
            u.At=Ground is Province terrain && !terrain.CanLand(u,entry)?Ground.Path(u,a.Goal,entry):entry;
            bool shared=false;
            if(u.Build.C==4)
            {
                Interfere(u,a.Goal,s.Width,255);
                // The sabotage strike trades burst for group disruption.
                // Decide once, before the first hit can remove a target.
                if(Contest(u))
                {
                    int inRange=0;
                    foreach(var v in Actors)
                        if(v.Player && Enemies(u,v) && v.Safe<=Now && V.Distance(v.At,a.Goal)<=s.Width && ++inRange==2)
                        {shared=true;break;}
                }
            }
            foreach(var v in Actors)
            {
                if(!Enemies(u,v) || V.Distance(v.At,a.Goal)>s.Width || u.Build.A==4 && v.Id!=a.Target)continue;
                int power=u.Build.A==4?145+(v.MaxHp-v.Hp)*145/v.MaxHp+a.Charge:
                    u.Build.C==4?92+a.Charge/2:136+(int)(a.Charge*.85f);
                if(shared)power=Scale(power,64);
                if(Hit(u,v,power))hit=true;
            }
        }
        if(!hit && u.Build.A==4)u.Timers[(int)Slot.E]=Math.Max(Now+188,u.Timers[(int)Slot.E]);
        Emit(Spark.Burst,u,a.Goal,a.Direction,a.Charge);
    }
    void NyraHit(Unit u)
    {
        var a=u.Action;
        var s=Description(u,a.Slot,a.Step);
        var d=a.Direction;
        switch(a.Slot)
        {
            case Slot.Q:
                Emit(Spark.Cut,u,u.At,d);
                foreach(var v in Actors)
                {
                    if(!Enemies(u,v) || !Arc(u.At,u.Face,v.At,s.Reach,s.Width))continue;
                    bool chase=u.Build.A>=2 && u.FlankId==v.Id && u.FlankEnd>Now;
                    if(!Hit(u,v,Contest(u) && u.Build.C==4 && v.Slow>Now?122:88))continue;
                    if(chase)
                    {
                        Hit(u,v,44,false);
                        u.FlankEnd=0;Emit(Spark.Cut,u,v.At,-d,44,v.Id);
                    }
                    if(u.Build.C>=1 && NearTrap(v.At))v.Slow=Now+68;
                }
                break;
            case Slot.W:Shade(u,a);break;
            case Slot.E:Exchange(u,a,s);break;
            case Slot.R:Nadir(u,a,s);break;
            case Slot.D or Slot.F:
                switch(u.Build.Technique(a.Slot))
                {
                    case 0:
                        if(Live(a.Target,out var prey) && V.Distance(u.At,prey.At)<s.Width+.3f)
                        {u.Face=Normal(prey.At-u.At,-d);Hit(u,prey,68);}
                        Emit(Spark.Cut,u,u.At,u.Face);break;
                    case 1:Fire(u,ShotKind.Dagger,u.At,d,.49f,s.Reach,s.Width,53);break;
                    case 2:
                        var smoke=Side(d)*s.Width;
                        Make(u,FieldKind.Shroud,a.Goal-smoke,a.Goal+smoke,.43f,140).Move=d;break;
                    case 3:
                        var copy=Make(u,FieldKind.Mirage,a.Origin,a.Origin,.6f,102);
                        copy.Health=1;copy.Move=Normal(u.Course,-d)*.086f;break;
                    case 4:
                        Interfere(u,a.Goal,s.Width,120);
                        if(Contest(u))
                            foreach(var enemy in Actors)
                                if(enemy.Player && Enemies(u,enemy) && V.Distance(a.Goal,enemy.At)<=s.Width)Hit(u,enemy,55);
                        Emit(Spark.Ping,u,a.Goal,d);break;
                    case 5:
                        var wire=Side(d)*s.Width;
                        Make(u,FieldKind.Wire,a.Goal-wire,a.Goal+wire,.36f,317,36,14);
                        Emit(Spark.Cast,u,a.Goal,d);break;
                }
                break;
        }
    }

    bool VeilEffect(Unit u,Field f)
    {
        if(f.Kind==FieldKind.Scent)
        {
            if(!Live(f.Target,out var prey)){f.End=Now;return true;}
            if((Now-f.Born)%16==0)
            {
                f.A=f.B;f.B=prey.At;
                Emit(Spark.Step,u,f.B,prey.Face);
            }
            return true;
        }
        if(f.Kind==FieldKind.Shroud)return true;
        bool shadow=f.Kind is FieldKind.Shadow or FieldKind.Mirage;
        if(!shadow && f.Kind is not (FieldKind.Wire or FieldKind.Dark))return false;
        if(shadow && f.Move!=default && (f.Kind==FieldKind.Mirage || Now-f.Born<29) &&
            (u.Action.Slot!=Slot.E || u.Action.Target!=f.Id))
            f.A=f.B=Ground.Path(u,f.A,f.A+f.Move);
        foreach(var v in Actors)
        {
            if(!Enemies(u,v))continue;
            if(shadow)
            {
                var swing=v.Action;
                if(v.Player && v.Kit!.Reach<=4 && swing.Slot is Slot.Basic or Slot.Q && swing.Impact==Now &&
                    swing.Landed && Arc(v.At,v.Face,f.A,v.Kit.Reach,1.06f))
                {Dispel(u,v,f);break;}
                continue;
            }
            if(!f.Contains(v.At) || v.Safe>Now)continue;
            if(f.Kind==FieldKind.Dark){v.Blind=Now+38;continue;}
            f.End=Now;v.Revealed=Now+154;v.Slow=Now+100;
            Emit(Spark.Alert,u,f.A,u.Face,0,v.Id);
            Hit(u,v,f.Power);break;
        }
        return true;
    }
}
