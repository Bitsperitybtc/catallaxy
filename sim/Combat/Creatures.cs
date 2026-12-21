#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

public sealed partial class Battle
{
    // Wild attacks fix their destination on wind-up. The same goal is sent to
    // both renderers and used on impact, without subsequent target tracking.
    public static V PatrolSpot(Unit u,int time)=>u.Home+u.Patrol*Sin((time-u.SpawnTick+u.Id*48)*.0081f);

    void BeastStep(Unit u)
    {
        if(u.Burrow)
            u.Invisible=u.Target<0 && !u.InCombat(Now) && u.Action.Ready && u.DecoyEnd<=Now?Now+2:0;
        if(!u.Free(Now))return;
        var s=Species.Get(u.Kind);
        float leash=u.Elite?20:14;
        Unit? target;
        if(!Live(u.Target,out target) || !Enemies(u,target) ||
            V.DistanceSquared(u.Home,target.At)>leash*leash || !Sight(u,target) ||
            V.DistanceSquared(u.Home,u.At)>(leash+2)*(leash+2))
        {
            u.Target=-1;
            target=null;
        }
        if(u.DecoyEnd>Now)
        {
            if(target==null && !u.InCombat(Now))
            {
                if(u.Rooted<=Now)u.At=Ground.Path(u,u.At,Limit(u.At,u.Decoy,u.Speed/Hz));
                u.Face=Normal(u.Decoy-u.Prev,u.Face);u.Invisible=0;
                if(u.LureOwner<0 || V.DistanceSquared(u.At,u.Decoy)>.11f || !Live(u.LureOwner,out var caller))return;
                u.Target=caller.Id;u.TagEnd=Now+31;
                u.NextThink=Math.Max(u.NextThink,u.TagEnd);
                u.LureOwner=u.LureGuest=-1;u.DecoyEnd=0;
                Emit(Spark.Alert,u,u.At,default,0,caller.Id);
                return;
            }
            u.DecoyEnd=0;
        }
        if(target==null && !u.Passive && (Now+u.Id)%5==0)
        {
            var next=Nearest(u,u.At,s.Notice);
            if(next!=null && V.DistanceSquared(next.At,u.Home)<leash*leash && !Province.Refuge(next.At))
            {
                u.Target=next.Id;target=next;u.Invisible=0;
                u.NextThink=Math.Max(u.NextThink,Now+31);u.TagEnd=Now+31;
                Emit(Spark.Alert,u,u.At,default,0,next.Id);
            }
        }
        if(target==null)
        {
            if(u.Kind==Kind.Moth && Lantern(u))return;
            if(u.Patrol!=default && !u.InCombat(Now) && u.Hp==u.MaxHp)
            {
                var goal=PatrolSpot(u,Now);
                if(u.Rooted<=Now)u.At=Ground.Path(u,u.At,Limit(u.At,goal,u.Speed/Hz));
                u.Face=Normal(goal-u.Prev,u.Face);
                return;
            }
            var back=u.Home-u.At;
            if(back.LengthSquared()>.08f)
            {
                u.Face=Normal(back,u.Face);
                if(u.Rooted<=Now)u.At=Ground.Path(u,u.At,u.At+u.Face*u.Speed*1.1f/Hz);
            }
            else
            {
                if(Now-u.LastHit>165 && u.Hp<u.MaxHp)u.Hp=Math.Min(u.MaxHp,u.Hp+Math.Max(u.MaxHp/129,1));
                if(u.Kind==Kind.Bumble)u.Face=Normal(new(-.42f,1),V.UnitY);
                else if(Now%132==(u.Id*23)%132)u.Face=Rotate(V.UnitY,Sin((Now+u.Id*90)*.013f)*1.16f);
            }
            return;
        }
        if(target.Kind==Kind.Liora && !u.Elite && !u.Boss && DrawBeast(u,target))return;
        var dir=Normal(target.At-u.At,u.Face);
        float range=V.Distance(target.At,u.At);
        u.Face=dir;
        if(u.TagEnd>Now)return;
        if(range>s.Reach || u.NextThink>Now)
        {
            var chase=range>s.Reach?1:range>2.42f?.72f:0;
            if(u.Rooted<=Now && chase>0)u.At=Ground.Path(u,u.At,u.At+dir*(u.Pace(Now)*chase/Hz));
            return;
        }
        var dest=Ground.Path(u,u.At,Limit(u.At,target.At,s.Reach));
        u.Clock++;
        u.Action=new() {Start=Now,Slot=Slot.Q,Step=ActionStep.Smash,Target=target.Id,Direction=dir,
            Origin=u.At,Goal=dest,To=u.At,Impact=Now+s.Windup,End=Now+s.Windup+s.Recover};
        if(HillAttack(u,s))return;
        if(ValeHunts.Local(u.Kind))PrepareVale(u,s);
        switch(u.Kind)
        {
            case Kind.Newt:
            case Kind.Otter:
                u.Action.Step=ActionStep.Lunge;
                u.Action.Goal=u.Action.To=u.Rooted<=Now?
                    Ground.Path(u,u.At,u.At+dir*(s.Reach+.79f)):u.At;
                break;
            case Kind.Root:case Kind.Willow:
                if(u.Kind==Kind.Willow && u.Clock%2==0)
                {
                    u.Action.Slot=Slot.W;
                    u.Action.Impact=Now+50;u.Action.End=Now+81;
                    break;
                }
                u.Action.Step=ActionStep.Warning;
                Roots(u);
                break;
            case Kind.Moss:
                u.Action.To=u.Rooted<=Now?dest:u.At;
                u.Action.Goal=u.Action.To;
                break;
        }
        u.NextThink=u.Action.End+s.Wait;
        u.Contact=target.Contact=Now;
        Emit(Spark.Windup,u,u.Action.Goal,dir);
    }
    void BeastHit(Unit u)
    {
        var s=Species.Get(u.Kind);
        var a=u.Action;
        if(u.Kind==Kind.Newt){ScatterEmbers(u);return;}
        if(HillHit(u,s))return;
        if(ValeHunts.Local(u.Kind)){ValeStrike(u,s);return;}
        if(Vines(u)){Emit(Spark.Cast,u,a.Goal,a.Direction);return;}
        Emit(Spark.Burst,u,a.Goal,a.Direction,s.Hit);
        foreach(var v in Actors)
        {
            if(!Enemies(u,v))continue;
            bool struck=u.Kind==Kind.Otter?LineDistance(v.At,a.Origin,a.Goal)<=s.Area:
                V.DistanceSquared(v.At,a.Goal)<s.Area*s.Area;
            if(struck && Hit(u,v,s.Hit) && u.Kind==Kind.Willow)Push(u,v,Normal(v.At-u.At,u.Face)*1.6f);
        }
    }

    public static bool Vines(Unit u)=>u.Kind is Kind.Root or Kind.Willow && u.Action.Step==ActionStep.Warning;

    void Roots(Unit u)
    {
        var a=u.Action;
        bool king=u.Kind==Kind.Willow;
        int n=king?2:1;
        for(int i=0;i<n;i++)
        {
            var dir=i==0?a.Direction:Side(a.Direction);
            var side=Side(dir);
            int sign=(i+u.Clock)%2==0?1:-1;
            var center=a.Goal-dir*(king?2.3f:1.75f);
            var gap=center+side*(sign*1.94f);
            for(int j=-1;j<=1;j+=2)
            {
                float width=king?2.0f:1.91f;
                var field=Make(u,FieldKind.Thorns,gap+side*(j*width),center+side*(j*(king?8.6f:6.11f)),.47f,
                    84,king?146:118,a.Impact-Now);
                field.Move=dir*(king?.066f:.059f);
                field.Target=a.Target;
            }
        }
    }
}
