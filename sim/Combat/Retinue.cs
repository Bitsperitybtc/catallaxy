#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    // At most one stable actor index per summoner. The ID survives a broken
    // machine or a banished lynx, never a transfer of ownership.
    public Unit? Follower(Unit u)=>Live(u.MateId,out var p) && p.Owner==u.Id?p:null;
    Unit Call(Unit u,Kind kind,V position)
    {
        if(At(u.MateId) is not {} p || p.Owner!=u.Id)
        {
            p=Spawn(kind,u.Side,position);p.Owner=u.Id;u.MateId=p.Id;
        }
        p.MaxHp=kind==Kind.Lynx?317:268;
        p.Radius=kind==Kind.Lynx?.47f:.62f;
        p.Speed=kind==Kind.Lynx?8.21f:0;
        p.Reset(position,Now,true);p.Face=u.Face;p.Side=u.Side;
        p.Duty=kind==Kind.Lynx?Duty.Free:Duty.Station;
        p.Invulnerable=false;
        return p;
    }
    void Depart(Unit p)
    {
        if(!Live(p.Owner,out var owner))return;
        if(p.Kind==Kind.Lynx)
        {
            owner.Recall=Now+435;owner.Gauge=0;owner.Interceptor=0;
        }
        if(p.Kind==Kind.Turret)ForgetCover(owner);
        Emit(Spark.Break,owner,p.At,p.Face,0,p.Id);
    }
    void Companions()
    {
        int count=Actors.Count;
        for(int i=0;i<count;i++)
        {
            var u=Actors[i];
            if(u.Kind is not (Kind.Fenna or Kind.Tamo) || !u.Alive || u.Invulnerable)continue;
            var p=Follower(u);
            if(u.Kind==Kind.Fenna)
            {
                if(p==null && Now>=u.Recall)
                {
                    p=Call(u,Kind.Lynx,u.At);
                    if(u.Recall!=0)Emit(Spark.Rise,u,p.At,u.Face,0,p.Id);
                    u.Recall=0;
                }
                if(p!=null && V.DistanceSquared(p.At,u.At)>16*16)
                {
                    p.At=p.Prev=u.At;p.Face=u.Face;p.Action=default;
                    p.Duty=Duty.Free;p.Target=-1;
                }
            }
            else if(p!=null && (p.Expiry<=Now || V.DistanceSquared(p.At,u.At)>18*18))
            {Depart(p);p.Hidden=true;}
        }
    }

    void PetStep(Unit p)
    {
        if(!Live(p.Owner,out var owner) || owner.Invulnerable || owner.Side!=p.Side)
        {p.Hidden=true;return;}
        if(p.Stunned>Now || p.Muted>Now || !p.Action.Ready)return;
        if(p.Kind==Kind.Lynx)LynxStep(owner,p);
        else if(p.Kind==Kind.Turret)MachineStep(owner,p);
    }

    // An idle lynx must not trap its handler in combat in the free practice yard.
    // Ask for another action every 5 s. Pet damage renews Contact, not LastAction.
    internal bool WaitForHandler;
    bool Chases(Unit owner,Unit v)=>Enemies(owner,v) &&
        (!WaitForHandler || owner.Kind!=Kind.Fenna || owner.LastAction>0 && Now-owner.LastAction<5*Hz) &&
        (!Adventure || owner.Side!=1 ||
        v.Target==owner.Id || v.Target==owner.MateId || v.InCombat(Now) && (v.Slayer==owner.Id || v.Slayer==owner.MateId) ||
        owner.LastAction>0 && Now-owner.LastAction<220 && owner.TagEnd>Now && v.Id==owner.Tag);

    void PetHit(Unit u)
    {
        if(!Live(u.Owner,out var owner) || u.Muted>Now || owner.Invulnerable)return;
        var a=u.Action;
        if(u.Kind==Kind.Lynx)
        {
            if(a.Slot==Slot.R)
            {
                StrikeTogether(owner,u,a);
                return;
            }
            Emit(Spark.Cut,u,u.At,a.Direction);
            if(Live(a.Target,out var prey) && Arc(u.At,a.Direction,prey.At,2.29f,1.08f))Hit(u,prey,33);
        }
        if(u.Kind==Kind.Turret)Mechanism(owner,u);
    }
}
