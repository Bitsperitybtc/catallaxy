#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// These functions only use inputs already visible to both players. The
// overlay, field book and hit resolver share the exact same silhouette.
public static class ValeHunts
{
    public const int Stride=21,Recoil=39;
    public const float ClawGap=1.714f;
    public static bool Local(Kind kind)=>kind is Kind.Bumble or Kind.Boar or Kind.Crab or Kind.Heron;
    public static bool Echo(Unit u)=>u.Kind==Kind.Heron && u.Action.Step==ActionStep.Follow;
    public static int After(Unit u)=>Battle.Vines(u)?87:u.Kind switch{
        Kind.Heron=>Recoil,Kind.Moth=>85,Kind.Matriarch=>83,_=>0
    };

    // The full arc bends around the mark and returns through it. The second
    // short segment extends along the tangent beyond the mark. A blocked arc
    // is never announced. The animal tries the other side, then a short line.
    public static V Bend(ActionState a,float t)
    {
        if(a.Charge==0)return V.Lerp(a.Origin,a.To,t);
        const float turn=.739f;
        V span=a.Goal-a.Origin;
        float h=Min(1.861f,.36f*span.Length());
        if(t>turn)return V.Lerp(a.Goal,a.To,(t-turn)/(1-turn));
        float f=t/turn;
        return a.Origin+span*f+Battle.Side(a.Direction)*(a.Charge*4*h*f*(1-f));
    }
    public static float Step(ActionState a,int now)=>Math.Clamp(1-(a.Impact-now)/(float)Stride,0,1);
    public static V Claw(ActionState a,int index,bool tip)
    {
        // One pincer covers the initial mark. The other closes from the side.
        var side=Battle.Side(a.Direction)*a.Charge;
        float length=Species.Get(Kind.Crab).Reach+.364f;
        return a.Origin+a.Direction*(tip?length:.41f)+side*((1+index)*ClawGap);
    }
    public static bool Seam(Unit u,V from)
    {
        var a=u.Action;
        if(!a.Landed || a.Step!=ActionStep.Swat)return false;
        var axis=Battle.Normal(a.Direction*2.731f+Battle.Side(a.Direction)*a.Charge*ClawGap,a.Direction);
        return V.Dot(axis,Battle.Normal(from-u.At,V.Zero))>.834f;
    }
    public static bool Contains(Kind kind,ActionState a,V point)
    {
        var s=Species.Get(kind);
        if(kind==Kind.Bumble)
        {
            var d=point-a.Origin;
            return d.LengthSquared()<=s.Reach*s.Reach && V.Dot(d,a.Direction)>=Cos(s.Area)*d.Length();
        }
        if(kind==Kind.Crab)
        {
            for(int i=-1;i<=1;i+=2)
                if(Battle.LineDistance(point,Claw(a,i,false),Claw(a,i,true))<=s.Area)return true;
            return false;
        }
        return kind==Kind.Heron && V.DistanceSquared(point,a.Goal)<=s.Area*s.Area;
    }
}

public sealed partial class Battle
{
    bool BendClear(Unit u,in ActionState a)
    {
        V last=a.Origin;
        for(int i=1;i<=ValeHunts.Stride;i++)
        {
            V next=ValeHunts.Bend(a,i/(float)ValeHunts.Stride);
            if(V.DistanceSquared(Ground.Path(u,last,next),next)>.00017f)return false;
            last=next;
        }
        return true;
    }
    void PrepareVale(Unit u,Species s)
    {
        ref var a=ref u.Action;
        int side=u.Clock%2==0?1:-1;
        switch(u.Kind)
        {
            case Kind.Bumble:
                a.Step=ActionStep.Warning;
                a.Goal=a.Origin+a.Direction*s.Reach;
                break;
            case Kind.Crab:
                a.Step=ActionStep.Swat;
                a.Charge=side;
                V centre=a.Goal+Side(a.Direction)*(side*ValeHunts.ClawGap);
                if(V.DistanceSquared(Ground.Path(u,a.Goal,centre),centre)>.01f ||
                   !Ground.Visible(a.Origin,centre))a.Charge=-side;
                break;
            case Kind.Boar:
                a.Step=ActionStep.Lunge;
                (u.Trampled??=[]).Clear();
                if(u.Rooted>Now){a.To=a.Goal=a.Origin;break;}
                float span=V.Distance(a.Origin,a.Goal);
                for(int i=0;i<2;i++)
                {
                    a.Charge=i==0?side:-side;
                    var tangent=a.Direction*span-Side(a.Direction)*a.Charge*4*Min(1.861f,.36f*span);
                    a.To=a.Goal+Normal(tangent,a.Direction)*2.141f;
                    if(BendClear(u,a))return;
                }
                a.Charge=0;
                a.To=Ground.Path(u,a.Origin,a.Goal);
                break;
        }
    }

    void RunBend(Unit u)
    {
        var a=u.Action;
        var f=ValeHunts.Step(a,Now);
        if(f<=0)return;
        var p=ValeHunts.Bend(a,f);
        if(V.DistanceSquared(u.At,ValeHunts.Bend(a,ValeHunts.Step(a,Now-1)))>.04f)
        {
            u.Action=default;return;
        }
        u.Face=Normal(p-u.At,u.Face);
        u.At=Ground.Path(u,u.At,p);
        if(V.DistanceSquared(p,u.At)>.012f)u.Action=default;
    }

    void Gore(Unit u)
    {
        if(u.Prev==u.At || Now<=u.Action.Impact-ValeHunts.Stride || u.Rooted>Now)return;
        var s=Species.Get(Kind.Boar);
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || LineDistance(v.At,u.Prev,u.At)>s.Area || !u.Trampled!.Add(v.Id))continue;
            if(Hit(u,v,s.Hit))Push(u,v,u.Face*.86f);
            if(!u.Alive || u.Action.Ready)break;
        }
    }

    void ValeStrike(Unit u,Species s)
    {
        var a=u.Action;
        if(u.Kind==Kind.Boar){Emit(Spark.Burst,u,u.At,u.Face,s.Hit);return;}
        Emit(Spark.Burst,u,a.Goal,a.Direction,s.Hit);
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || !ValeHunts.Contains(u.Kind,a,v.At) || !Ground.Visible(a.Origin,v.At))continue;
            Hit(u,v,s.Hit);
        }
        // One new aim at the exact moment the beak retracts. Both rings are
        // fixed in the world. Stagger, parry or a lost sight line break the pair.
        if(u.Kind!=Kind.Heron || a.Step==ActionStep.Follow || !u.Alive || u.Action.Ready ||
           !Live(a.Target,out var mark) || !Enemies(u,mark) || !Sight(u,mark))return;
        u.Face=Normal(mark.At-u.At,a.Direction);
        int hit=Now+ValeHunts.Recoil;
        u.Action=new() {Start=Now,Slot=Slot.W,Step=ActionStep.Follow,Target=mark.Id,Direction=u.Face,
            Origin=u.At,Goal=Ground.Path(u,u.At,Limit(u.At,mark.At,s.Reach+.826f)),To=u.At,Impact=hit,End=hit+s.Recover};
        u.NextThink=u.Action.End+s.Wait;
        Emit(Spark.Windup,u,u.Action.Goal,u.Face);
    }
}
