#nullable enable
using System;
using static System.MathF;
using V = System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    public static int StanceDuration(Unit u)=>Contest(u)?48:64;
    public static int ParryDuration(Unit u,int now)=>(u.Empowered>now?19:13)+(u.Build.B==4?6:0);

    void StartKael(Unit u,Order cmd)
    {
        ref var a=ref u.Action;
        int tech=u.Build.Technique(a.Slot);
        if(a.Step==ActionStep.Follow && a.Slot is Slot.W or Slot.D or Slot.F)
        {
            if(tech==2 && Owned(u,FieldKind.Standard) is {} standard)
            {
                a.To=a.Goal=standard.A;a.Direction=u.Face=Normal(standard.A-u.At,u.Face);
            }
            else if(tech==3)
            {
                if(u.Rooted==u.Guard)u.Rooted=Now;
                if(u.NoPush==u.Guard)u.NoPush=Now;
                u.Guard=Now;
            }
            else {u.ReturnEnd=0;u.ReturnKey=Slot.None;}
            return;
        }
        switch(a.Slot)
        {
            case Slot.Q:
                if(a.Step<ActionStep.Third)
                {
                    u.Combo=(int)a.Step+1; u.Window=Now+100;
                    u.Timers[(int)Slot.Q]=Now+21;
                }
                else if(a.Step==ActionStep.Third && u.Build.A>=4){u.Combo=3;u.Window=Now+49;}
                else
                {
                    u.Combo=u.Window=0;
                    if(a.Step==ActionStep.Follow)u.Timers[(int)Slot.Q]=Now+96;
                }
                if(a.Charge==100)
                {
                    a.Impact-=4;a.End-=4;
                    Emit(Spark.Rush,u,u.At,a.Direction,4);
                }
                a.To=SwordFoot(u,a.Direction,a.Step);
                break;
            case Slot.R when a.Step==ActionStep.Follow:
                a.Goal=VerdictLine(a.Origin,a.Direction).B;
                a.Charge=u.Seals;a.Target=-1;
                u.Empowered=Now;u.Seals=0;
                break;
            case Slot.W:
                u.Parry=Now+ParryDuration(u,Now);
                if(u.Build.B>0)u.NoPush=Now+21;
                break;
            case Slot.E:
                if(a.Step==ActionStep.Follow)
                {
                    var p=Live(u.Link,out var foe)?foe.At:u.LinkAt;
                    var dir=Normal(p-u.At,u.Face);
                    a.Direction=u.Face=dir; a.Target=u.Link;
                    a.To=HookFoot(u);
                    u.LinkEnd=0;u.Safe=Now+9;
                    Emit(Spark.Lunge,u,u.At,dir);
                }
                else if(u.Empowered>Now)u.Timers[(int)Slot.E]=Now+126;
                break;
            case Slot.D or Slot.F when tech==0:
                a.To=Ground.Path(u,u.At,u.At+a.Direction*3.7f);
                break;
        }
    }

    void Counter(Unit u,Unit enemy)
    {
        u.Stats.Parries++;u.Gauge=Min(100,u.Gauge+30);
        Emit(Spark.Guard,u,u.At,u.Face,0,enemy.Id,Slot.W);
        if(u.Build.A>=3 && u.Window>Now)u.Window=Math.Max(u.Window,Now+110);
        Seal(u,GuardSeal);
        if(u.Build.B>=4)return;
        u.Parry=0;
        if(V.DistanceSquared(enemy.At,u.At)>4.6f*4.6f)
        {
            // The stance recovers quickly after catching a distant attack.
            // There is no melee swing until the player aims the return.
            ArmReturn(u,Slot.W,enemy.At);
            if(u.Action.Slot==Slot.W)u.Action.End=Math.Min(u.Action.End,Now+6);
            return;
        }
        var d=Normal(enemy.At-u.At,u.Face);
        u.Face=d;
        var to=u.At+d*Math.Clamp(V.Distance(u.At,enemy.At)-1.4f,0,1.25f);
        u.Action=new() {Slot=Slot.W,Step=ActionStep.Counter,Direction=d,Start=Now,Impact=Now+9,
            End=Now+26,Target=enemy.Id,Origin=u.At,Goal=enemy.At,To=Ground.Path(u,u.At,to)};
        if(V.Distance(u.At,enemy.At)<=4.6f)Disable(u,enemy,18);
        Emit(Spark.Counter,u,u.At,d,0,enemy.Id);
    }

    void KaelHit(Unit u)
    {
        var a=u.Action;
        var spec=Description(u,a.Slot,a.Step);
        if(a.Step==ActionStep.Follow && (a.Slot==Slot.W || u.Build.Technique(a.Slot)==1))
        {
            LaunchReturn(u);return;
        }
        if(a.Slot==Slot.R)
        {
            if(a.Step==ActionStep.Follow){Judge(u);return;}
            u.Seals=0;u.Gauge=0;u.Empowered=Now+Duel.UltDuration;u.Window=u.Combo=0;u.Timers[(int)Slot.Q]=0;
            Emit(Spark.Burst,u,u.At,u.Face);return;
        }
        if(a.Slot==Slot.E)
        {
            if(a.Step!=ActionStep.Follow)
                Fire(u,ShotKind.Chain,u.At,a.Direction,.4f,9.6f,.68f,u.Empowered>Now?48:32,cmdTarget:a.Target);
            else if(Live(a.Target,out var target) && Enemies(u,target) && V.Distance(u.At,target.At)<2.9f)
            {
                Seal(u,ChainSeal);
                if(u.Build.C==4)Push(u,target,a.Direction*1.95f);
            }
            return;
        }
        if(a.Slot is Slot.D or Slot.F)
        {
            KaelTechnique(u,a,spec);return;
        }
        if(a.Slot==Slot.W && a.Step!=ActionStep.Counter)return;
        int amount=a.Step switch {ActionStep.Second=>68, ActionStep.Third=>92,ActionStep.Counter=>102,ActionStep.Follow=>76,_=>61};
        Emit(Spark.Cut,u,u.At,a.Direction);
        bool step=false;
        bool Inside(Unit v)=>a.Step==ActionStep.Follow
            ?LineDistance(v.At,u.At,u.At+a.Direction*spec.Reach)<=spec.Width
            :Arc(u.At,a.Direction,v.At,spec.Reach,spec.Width);
        if(Contest(u))
        {
            int caught=0;
            foreach(var v in Actors)
                if(v.Player && Enemies(u,v) && v.Safe<=Now && Inside(v))caught++;
            if(caught>=2)amount=Scale(amount,caught==2?76:65);
        }
        bool connected=false;
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || !Inside(v))continue;
            connected=true;
            var mark=a.Step==ActionStep.Second?CutOn(u,v):null;
            if(!Hit(u,v,amount+(mark!=null?11:0)))continue;
            if(a.Slot==Slot.Q)Seal(u,BladeSeal);
            if(a.Step==ActionStep.First && u.Build.A>=1 && v.Alive)Cutmark(u,v);
            if(mark!=null)
            {
                mark.End=Now;
                if(v.MarkedBy==u.Id)v.MarkEnd=0;
                step|=u.Build.A>=2;
            }
            if(a.Step==ActionStep.Third && u.Build.A<4 && Disable(u,v,28))
            {
                v.At=Ground.Path(v,v.At,v.At+a.Direction*.78f);
                Emit(Spark.Launch,u,v.At,a.Direction,28,v.Id);
            }
        }
        if(!connected)Emit(Spark.Miss,u,u.At+a.Direction*spec.Reach,a.Direction);
        if(step)
        {
            u.StepWindow=Now+48;
            u.StepAxis=a.Direction;
        }
    }
    void KaelTechnique(Unit u,ActionState a,Skill spec)
    {
        int tech=u.Build.Technique(a.Slot);
        switch(tech)
        {
            case 0:
            case 4:
                var end=a.Origin+a.Direction*spec.Reach;
                Unit? closest=null;
                float min=float.MaxValue;
                foreach(var v in Actors)
                {
                    if(!Enemies(u,v) || LineDistance(v.At,a.Origin,end)>spec.Width)continue;
                    float d=V.DistanceSquared(v.At,a.Origin);
                    if(d>=min)continue;
                    min=d;closest=v;
                }
                if(closest!=null && Hit(u,closest,tech==0?47:42))
                    Push(u,closest,tech==0?Side(a.Direction)*1.95f:-a.Direction*1.72f);
                Emit(Spark.Cut,u,a.Origin,end-a.Origin);
                break;
            case 1:u.Catch=Now+48;Emit(Spark.Guard,u,u.At,u.Face);break;
            case 2:Standard(u);break;
            case 3:
                if(a.Step!=ActionStep.Follow)
                {
                    u.Guard=u.NoPush=Now+StanceDuration(u);
                    u.Rooted=Math.Max(u.Guard,u.Rooted);
                    Emit(Spark.Shield,u,u.At);
                }
                break;
            case 5:Make(u,FieldKind.Snare,a.Goal,a.Goal,spec.Width,180);break;
        }
    }

    void Attach(Unit owner,int target,V at)
    {
        owner.Link=target;owner.LinkAt=at;owner.LinkEnd=Now+97;
        if(Live(target,out var victim) && Enemies(owner,victim))
        {
            if(owner.Build.C>=1)victim.Revealed=Now+145;
            Seal(owner,ChainSeal);
        }
        Emit(Spark.Chain,owner,owner.At,at-owner.At,0,target,Slot.E);
    }
}
