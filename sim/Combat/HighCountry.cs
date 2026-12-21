#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    // At a distance the moth dances beside the traveller's light. Turning
    // towards it and closing the last few metres provokes an attack.
    bool Lantern(Unit u)
    {
        if(u.InCombat(Now))return false;
        var seen=Nearest(u,u.At,11.8f);
        if(seen==null || !seen.Player || V.DistanceSquared(seen.At,u.Home)>144)return false;
        var face=Normal(seen.At-u.At,u.Face);
        float s=Sin((Now+u.Id*61)*.033f);
        var goal=seen.At-face*(5.95f+s*.43f)+Side(face)*s*1.76f;
        u.Face=face;
        if(u.Rooted<=Now)u.At=Ground.Path(u,u.At,Limit(u.At,goal,1.31f/Hz));
        return true;
    }

    public static bool Armoured(Unit u,V attacker)=>u.Kind==Kind.Cairn &&
        V.Dot(u.Face,Normal(attacker-u.At,u.Face))>-.06f;
    public static bool Exposed(Unit u,V attacker)=>u.Kind==Kind.Cairn && u.Action.Step==ActionStep.Smash &&
        !u.Action.Ready && V.Dot(u.Face,Normal(attacker-u.At,u.Face))<-.23f;

    // A charge ends at the first obstruction. A normal walking slide along
    // the rock would turn a warned line into a curved hit.
    V HornPath(Unit u,V face,float length,out bool crash)
    {
        V next=u.At;
        crash=false;
        if(u.Rooted>Now)return next;
        for(float t=.125f;t<length+.124f;t+=.125f)
        {
            V goal=u.At+face*Min(t,length);
            if(Ground is Province && Province.Rock(goal,.28f)){crash=true;break;}
            if(V.DistanceSquared(Ground.Path(u,next,goal),goal)>.00025f)break;
            next=goal;
        }
        return next;
    }

    bool HillAttack(Unit u,Species s)
    {
        ref var a=ref u.Action;
        int wait=s.Wait;
        switch(u.Kind)
        {
            case Kind.Moth:
            {
                a.Step=ActionStep.Warning;
                var cloud=Make(u,FieldKind.Pollen,a.Goal,a.Goal,s.Area,85,s.Hit,s.Windup);
                float breeze=Province.Sky(Now,Province.Zone(u.At)) switch
                {
                    Weather.Showers=>1.2f,Weather.Fog=>-1.6f,Weather.Stars=>2.79f,_=>.31f
                };
                cloud.Move=Rotate(V.UnitX,breeze)*.0465f;
                break;
            }
            case Kind.Stag:
            case Kind.Ram:
            {
                bool stag=u.Kind==Kind.Stag;
                bool second=(u.Clock&1)==0;
                a.Step=second?ActionStep.Follow:ActionStep.Lunge;
                float reach=V.Distance(u.At,a.Goal);
                a.To=a.Goal=HornPath(u,a.Direction,s.Reach+.97f,out bool crash);
                if(!stag && !second)
                {
                    // Tap the ground before the target, then wind up towards
                    // them again. Crossing them here would reverse the push.
                    a.Goal=Limit(a.Origin,a.Goal,reach+.17f);
                    a.To=Limit(a.Origin,a.Goal,Max(0,reach-1.68f));
                }
                if(second && stag){a.Impact-=12;a.End-=12;}
                if(stag && crash)
                {
                    a.Charge=1;
                    a.End=a.Impact+93;
                    if(!second)u.Clock++;
                }
                else if(!second){a.End=a.Impact+14;wait=8;}
                break;
            }
            case Kind.Cairn:break;
            case Kind.Matriarch:
                a.Goal=a.To=u.Rooted<=Now?a.Goal:u.At;
                break;
            default:return false;
        }
        u.NextThink=a.End+wait;
        u.Contact=Now;
        if(Live(a.Target,out var target))target.Contact=Now;
        Emit(Spark.Windup,u,a.Goal,a.Direction);
        return true;
    }

    bool HillHit(Unit u,Species s)
    {
        var a=u.Action;
        switch(u.Kind)
        {
            case Kind.Moth:
                Emit(Spark.Cast,u,a.Goal,a.Direction);return true;
            case Kind.Stag:
            case Kind.Ram:
            {
                bool ram=u.Kind==Kind.Ram,second=a.Step==ActionStep.Follow;
                int damage=ram && !second?s.Hit/2:s.Hit;
                V end=ram && !second && V.DistanceSquared(a.To,u.At)<.032f?a.Goal:u.At;
                foreach(var v in Actors)
                {
                    if(!Enemies(u,v) || LineDistance(v.At,a.Origin,end)>s.Area)continue;
                    if(Hit(u,v,damage) && ram && second)Push(u,v,a.Direction*4.12f);
                }
                if(u.Alive && a.Charge==1 && V.Distance(u.At,a.Goal)<.61f)
                {
                    u.Stunned=a.End;
                    Emit(Spark.Break,u,a.Goal,a.Direction);
                }
                else Emit(Spark.Burst,u,u.At,a.Direction,damage);
                return true;
            }
            case Kind.Matriarch:
            {
                // Warn all the landing sites when the hooves hit the ground.
                // The delayed fall persists through ordinary interruptions.
                V center=a.Goal;
                V ledge=center+Side(a.Direction)*3.79f;
                float best=110;
                foreach(var rock in Province.Outcrops)
                {
                    float d=V.DistanceSquared(rock,center);
                    if(d>=best)continue;
                    ledge=rock+Normal(rock-center,a.Direction)*2.1f;
                    best=d;
                }
                V trail=Live(a.Target,out var v)?v.At:center-a.Direction*3;
                if(V.DistanceSquared(trail,center)<4)trail=center-a.Direction*3.86f;
                for(int i=0;i<3;i++)
                {
                    V p=i==0?center:i==1?ledge:trail;
                    Make(u,FieldKind.Rockfall,p,p,1.84f,9,134,48+13*i);
                }
                return false;
            }
            default:return false;
        }
    }

    bool HillEffect(Unit u,Field f)
    {
        if(f.Kind==FieldKind.Pollen){f.A+=f.Move;f.B=f.A;}
        else if(f.Kind==FieldKind.Rockfall)
        {
            if(f.Start==Now)Emit(Spark.Burst,u,f.A,V.UnitY,f.Power);
        }
        else return false;
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || !f.Contains(v.At) || !f.Seen.Add(v.Id))continue;
            if(Hit(u,v,f.Power))Disable(u,v,f.Kind==FieldKind.Pollen?64:24);
        }
        return true;
    }
}
