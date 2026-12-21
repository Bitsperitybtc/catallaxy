#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    static bool Facing(V dir,V delta,float threshold=.47f)=>V.Dot(dir,Normal(delta,-dir))>=threshold;
    static V TurnBy(V dir,V aim,float max)
    {
        if(aim.LengthSquared()<.0001f)return dir;
        float angle=Atan2(V.Dot(Side(dir),aim),V.Dot(dir,aim));
        return Rotate(dir,Math.Clamp(angle,-max,max));
    }
    static bool Holding(Unit u)=>u.Kind==Kind.Orren && u.Action.Slot==Slot.W;
    bool Behind(Unit u,Unit v)
    {
        if(u.Build.A<2 || !Ally(u,v))return false;
        var d=v.At-u.At;
        float depth=-V.Dot(d,u.Face);
        return depth is >0 and <3.76f && Abs(V.Dot(Side(u.Face),d))<1.12f+.31f*depth;
    }
    bool CanShare(Unit u,Unit v)=>u.LinkEnd>Now && v.Id==u.Link && Ally(u,v) &&
        V.DistanceSquared(u.At,v.At)<=36 && Ground.Visible(u.At,v.At);
    Unit? Mate(Unit u,V aim,int selected,float radius)
    {
        if(!Live(selected,out var v) || !Ally(u,v))v=Nearest(u,aim,1.34f,true);
        return v is {Player:true} && V.Distance(u.At,v.At)<=radius && Sight(u,v)?v:null;
    }

    void StartOrren(Unit u,Order cmd)
    {
        ref var a=ref u.Action;
        var s=Description(u,a.Slot,a.Step);
        if(a.Slot==Slot.W)
        {
            if(u.Build.C>=1 && Mate(u,cmd.Aim,cmd.Selected,6) is {} ally)
            {
                u.Link=ally.Id;u.LinkEnd=Now+1200;
                // The reticle can designate a partner behind the shield.
                // Keep facing the threat in front of the caster.
                a.Direction=u.Face=u.Bearing;
                Emit(Spark.Chain,u,u.At,ally.At-u.At,0,ally.Id);
            }
            u.Catch=u.Build.A>=1?a.End:0;
            Emit(Spark.Guard,u,u.At,u.Face);
        }
        else if(a.Slot==Slot.E)
        {
            a.Target=-1;
            if(u.Build.C>=2 && Live(u.Link,out var mate) && CanShare(u,mate) &&
                (cmd.Selected==u.Link || V.DistanceSquared(cmd.Aim,mate.At)<1.9f))
            {
                a.Target=mate.Id;
                a.Goal=mate.At;
            }
            a.To=Ground.Path(u,u.At,a.Goal);
            a.Goal=a.To;
            Emit(Spark.Lunge,u,a.To,a.Direction);
        }
        else if(a.Slot==Slot.R)
        {
            a.Goal=u.At+a.Direction*s.Reach;
            if(u.Build.B==4)a.Step=ActionStep.Smash;
        }
    }

    void ChargeOrren(Unit u)
    {
        ref var a=ref u.Action;
        if(a.Landed || u.Rooted>Now)return;
        if(Live(a.Target,out var mate) && Ally(u,mate))
        {
            if(Sight(u,mate))
            {
                var goal=Limit(a.Origin,mate.At,6.65f);
                a.To=a.Goal=Ground.Path(u,a.Origin,goal);
                u.Face=a.Direction=TurnBy(a.Direction,a.To-u.At,.17f);
            }
        }
        else if(u.Build.B>=2 && a.Target<0)
        {
            // Check the swept part of the charge before the contact pass.
            float t=Math.Clamp((Now-a.Start)/(float)Math.Max(1,a.Impact-a.Start),0,1);
            var proposed=V.Lerp(a.Origin,a.To,t*t*(3-2*t));
            Unit? first=null;
            float best=2.06f;
            foreach(var v in Actors)
            {
                if(!Enemies(u,v) || v.Safe>Now || V.Dot(v.At-u.At,a.Direction)<0 ||
                   LineDistance(v.At,u.At,proposed)>1.24f || !Ground.Visible(u.At,v.At))continue;
                float d=V.Distance(u.At,v.At);
                if(d<best){best=d;first=v;}
            }
            if(first!=null)
            {
                a.Target=first.Id;a.To=a.Goal=u.At;a.Impact=Now;a.End=Now+13;
            }
        }
    }
    void BraceStep(Unit u,Order cmd)
    {
        if(u.Stunned>Now)return;
        if(u.Action.Slot==Slot.W)
        {
            if(cmd.Move==default || u.Rooted>Now)return;
            V move=Normal(cmd.Move,u.Face);
            bool fallingBack=V.Dot(move,u.Face)<-.4f;
            if(!fallingBack)u.Face=u.Action.Direction=TurnBy(u.Face,move,.036f);
            float speed=fallingBack && u.RetreatUntil>Now?.97f:.41f;
            u.At=Ground.Path(u,u.At,u.At+move*(u.Pace(Now)*speed/Hz));
        }
    }
    void Blocked(Unit u,Unit v,Unit from,int saved)
    {
        u.Gauge=Min(100,u.Gauge+.56f*saved);
        u.Stats.Absorbed+=saved;
        if(v!=u && v.Hp<=saved)u.Stats.Saves++;
        if(u.Build.A>=3 && Holding(u))
        {
            u.RetreatUntil=Now+91;
            u.NoPush=Math.Max(u.NoPush,u.RetreatUntil);
        }
        Emit(Spark.Guard,u,u.At,u.Face,saved,from.Id,Slot.W);
    }
    // A formation has a front and five discrete, breakable segments. Each
    // intercept tests the crossing of the actual plane, including edge gaps.
    public static bool Crosses(Field f,V p,V q)
    {
        float a=V.Dot(p-f.A,f.Move),b=V.Dot(q-f.A,f.Move);
        if(a<0 || b>0 || a-b<.00001f)return false;
        var meet=V.Lerp(p,q,a/(a-b));
        return LineDistance(meet,f.A,f.B)<=f.Radius;
    }
    bool StopWall(Field f,Unit u,Unit from,int damage,V p,V q)
    {
        if(f.Kind!=FieldKind.Wall || !Crosses(f,p,q))return false;
        int saved=Math.Min(f.Health,damage);
        u.Gauge=Min(100,u.Gauge+.42f*saved);
        u.Stats.Absorbed+=saved;
        f.Health-=damage;
        Emit(f.Health<=0?Spark.Break:Spark.Guard,u,(f.A+f.B)*.5f,f.Move,damage,from.Id,Slot.R);
        if(f.Health<=0)f.End=Now;
        return true;
    }

    int ReduceByGuard(Unit from,Unit v,int amount,bool shot,V incoming)
    {
        // A rune is drawn on the floor, out of reach of a front shield.
        if(Contest(from) && from.Kind==Kind.Iven && Source(from)==Slot.W)return amount;
        if(!shot)
            foreach(var f in Fields)
                if(f.Kind==FieldKind.Wall && f.Active(Now) && Live(f.Owner,out var caster) &&
                    caster.Side==v.Side && StopWall(f,caster,from,amount,from.At,v.At))return 0;
        foreach(var guard in Actors)
        {
            if(!Holding(guard) || !guard.Alive || guard.Side!=v.Side || guard.Stunned>Now)continue;
            bool front=Facing(guard.Face,incoming-guard.At);
            if(front && (guard==v || Behind(guard,v)))
            {
                int saved=amount*(guard==v?3:2)/4;
                Blocked(guard,v,from,saved);
                return amount-saved;
            }
            if(guard.Build.C==4 && CanShare(guard,v))
            {
                // Shared damage never enters another guard link.
                int share=amount*2/5;
                guard.Contact=Now;
                ApplyLoss(from,guard,share,incoming);
                Emit(Spark.Chain,guard,guard.At,v.At-guard.At,share,v.Id,Slot.W);
                if(v.Hp<=amount && v.Hp>amount-share)guard.Stats.Saves++;
                return amount-share;
            }
        }
        return amount;
    }
    void WallPosition(Field f,Unit u,V dir)
    {
        var right=Side(dir);
        var center=u.At+dir*(1.54f-.075f*f.Power*f.Power)+right*(f.Power*2.18f);
        f.A=center-right*.66f;f.B=center+right*.66f;f.Move=dir;
    }
    void HoldLine(Unit u)
    {
        if(u.LinkEnd>Now && (!Live(u.Link,out var partner) || !CanShare(u,partner)))u.LinkEnd=0;
        if(!Holding(u))u.Catch=0;
        if(u.Formation>Now)
        {
            if(Owned(u,FieldKind.Wall)==null)u.Formation=0;
            else foreach(var f in Fields)
                if(f.Kind==FieldKind.Wall && f.Owner==u.Id)
                    WallPosition(f,u,TurnBy(f.Move,u.Face,.036f));
        }
        if(u.Parry<=Now || u.Stunned>Now)return;
        foreach(var v in Actors)
        {
            var a=v.Action;
            if(!Enemies(u,v) || a.Ready || a.Landed || a.Slot==Slot.Dodge ||
                !(a.Step==ActionStep.Lunge || a.To!=a.Origin) ||
                !Arc(u.At,u.Face,v.At,2.37f,1.07f) || V.Dot(a.Direction,u.Face)>-.4f)continue;
            if(!Disable(u,v,39))continue;
            Hit(u,v,56);u.Parry=0;u.Stats.Parries++;
            Emit(Spark.Counter,u,u.At,u.Face,39,v.Id);break;
        }
    }
    void Shove(Unit u,Unit v,V dir,float strength)
    {
        var before=v.At;
        if(!Push(u,v,dir*strength))return;
        if(u.Build.B>=3 && V.Distance(v.At,before)<strength-.16f)
        {
            int extra=v.Elite?7:16;
            v.Stunned+=extra;u.Stats.Controls+=extra;
            Emit(Spark.Stagger,v,v.At,dir,extra,u.Id);
        }
    }
    void BreakLine(Unit u,V end)
    {
        foreach(var f in Fields)
        {
            if(f.End<=Now || !Live(f.Owner,out var owner) || !Enemies(u,owner) ||
                f.Kind is not (FieldKind.Wall or FieldKind.Ward or FieldKind.Dome or FieldKind.Cover or FieldKind.Escort))continue;
            if(LineDistance((f.A+f.B)*.5f,u.At,end)>1.69f+f.Radius)continue;
            f.End=Now;Emit(Spark.Break,u,f.A,u.Face);
        }
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || LineDistance(v.At,u.At,end)>1.69f || !Sight(u,v) || v.Safe>Now)continue;
            v.Shield=0;Hit(u,v,151);
        }
    }
    void OrrenHit(Unit u)
    {
        var a=u.Action;
        var d=a.Direction;
        var spec=Description(u,a.Slot,a.Step);
        switch(a.Slot)
        {
            case Slot.Q:
            {
                var tip=u.At+d*spec.Reach;
                int power=92+(int)(u.Gauge*.68f);
                u.Gauge=0;
                Emit(Spark.Cut,u,u.At,d,power);
                foreach(var v in Actors)
                {
                    if(!Enemies(u,v) || LineDistance(v.At,u.At,tip)>spec.Width || !Hit(u,v,power))continue;
                    if(u.Build.C>=3 && Live(u.Link,out var partner) && CanShare(u,partner) &&
                        V.DistanceSquared(v.At,partner.At)<10)
                        Shove(u,v,Normal(v.At-partner.At,d),2.65f);
                    else if(u.Build.B>=1 && u.FlankId==v.Id && u.FlankEnd>Now)
                    {
                        u.FlankEnd=0;Shove(u,v,d,2.29f);
                    }
                }
                break;
            }
            case Slot.E:
                Emit(Spark.Burst,u,u.At,d);
                foreach(var v in Actors)
                    if(Enemies(u,v) && V.Distance(v.At,u.At)<spec.Width && Hit(u,v,79))
                    {
                        u.FlankId=v.Id;u.FlankEnd=Now+213;
                        if(u.Build.B>=2 && a.Target==v.Id)Shove(u,v,d,1.39f);
                    }
                break;
            case Slot.R:
                Emit(Spark.Burst,u,u.At,d);
                if(u.Build.B==4){BreakLine(u,u.At+d*spec.Reach);break;}
                for(int i=-2;i<=2;i++)
                {
                    var f=Make(u,FieldKind.Wall,u.At,u.At,.18f,216-5*Math.Abs(i),i,5*Math.Abs(i));
                    f.Health=172;WallPosition(f,u,d);
                }
                if(u.Build.A==4)u.Formation=Now+216;
                foreach(var v in Actors)
                    if(Enemies(u,v) && Arc(u.At,d,v.At,3.8f,1.55f))Hit(u,v,98);
                break;
            case Slot.D or Slot.F:
                switch(u.Build.Technique(a.Slot))
                {
                    case 0:u.NoPush=Now+120;Emit(Spark.Guard,u,u.At,d);break;
                    case 1:u.Parry=Now+12;Emit(Spark.Guard,u,u.At,d);break;
                    case 2:
                        foreach(var v in Actors)
                            if(Enemies(u,v) && V.Distance(v.At,u.At)<=spec.Width && Hit(u,v,67))
                                Shove(u,v,Normal(v.At-u.At,d),2.55f);
                        Emit(Spark.Burst,u,u.At,d);break;
                    case 3:Fire(u,ShotKind.Spear,u.At,d,.39f,spec.Reach,spec.Width,84);break;
                    case 4:Make(u,FieldKind.Escort,u.At,a.Goal,spec.Width,165,94);break;
                    case 5:
                        var chosen=Mate(u,a.Goal,a.Target,spec.Reach)??u;
                        chosen.Rooted=Now;Emit(Spark.Break,u,chosen.At,d,0,chosen.Id);break;
                }
                break;
        }
    }
}
