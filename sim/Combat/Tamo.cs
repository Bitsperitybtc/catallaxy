#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    const int MachineLife=720;
    public const float MechanismReach=8.78f,MechanismArc=.96f;
    public static bool InCone(Unit machine,V point)=>Arc(machine.At,machine.Bearing,point,MechanismReach,MechanismArc);

    Outcome CheckTamo(Unit u,Order cmd,ActionStep step,int tech)
    {
        var pet=Follower(u);
        var s=Description(u,cmd.Cast,step);
        V spot=Limit(u.At,cmd.Aim,s.Reach);
        if(tech==2)
        {
            if(!Accessible(u,spot) || V.DistanceSquared(spot,u.At)<1)return Outcome.Gap;
        }
        if(cmd.Cast==Slot.Q && u.Renew>Now)return Outcome.Overheat;
        if(cmd.Cast==Slot.W)
        {
            if(pet!=null)return Outcome.Locked;
            if(!Accessible(u,spot))return Outcome.NoTarget;
        }
        if(cmd.Cast is Slot.E or Slot.R || tech is 1 or 5)
        {
            if(pet==null)return Outcome.MissingPet;
            if(pet.Muted>Now || pet.Stunned>Now || !Ground.Visible(u.At,pet.At))return Outcome.Disabled;
            if(cmd.Cast==Slot.E)
            {
                if(V.DistanceSquared(spot,u.At)<.74f)return Outcome.Started;
                if(pet.Duty!=Duty.Station || !Accessible(u,spot))return Outcome.NoTarget;
            }
            if(cmd.Cast==Slot.R || tech==1)
            {
                if(u.Renew>Now)return Outcome.Overheat;
                if((pet.Duty!=Duty.Station && pet.Duty!=Duty.Cooling) || pet.Expiry<=Now+s.Impact)
                    return Outcome.Locked;
                if(cmd.Cast==Slot.R && u.Build.B==4 && !ClearWings(u,pet))return Outcome.Gap;
            }
        }
        return Outcome.Started;
    }

    void Cool(Unit u,Order cmd)
    {
        if(cmd.Move!=default && u.Action.Slot is Slot.D or Slot.F &&
           u.Build.Technique(u.Action.Slot)==4 && !u.Action.Landed)
        {
            u.Action=default;u.Queue=null;Emit(Spark.Break,u,u.At);
        }
        if(u.Renew>Now)u.Gauge=Max(0,u.Gauge-.79f);
        else if(Now>u.HeatRise+32)u.Gauge=Max(0,u.Gauge-.192f);
    }
    void Exhaust(Unit u,Unit? pet,int time=87)
    {
        u.Renew=Now+time;
        if(pet!=null && pet.Duty!=Duty.Resupply)
        {
            pet.Duty=Duty.Cooling;pet.TaskUntil=u.Renew;pet.Action=default;
            Emit(Spark.Alert,u,pet.At,pet.Face,time,pet.Id);
        }
    }
    void Heat(Unit u,float heat)
    {
        u.Gauge=Min(100,u.Gauge+heat);u.HeatRise=Now;
        if(u.Gauge>=100)Exhaust(u,Follower(u));
    }

    void StartTamo(Unit u,Order cmd)
    {
        ref var a=ref u.Action;
        int tech=cmd.Cast is Slot.D or Slot.F?u.Build.Technique(cmd.Cast):-1;
        if((cmd.Cast!=Slot.R && tech!=1) || Follower(u) is not {} p)return;
        a.Target=p.Id;
        a.Direction=Normal(cmd.Aim-p.At,p.Bearing);
        a.Goal=cmd.Cast==Slot.R && u.Build.A!=4?p.At:p.At+a.Direction*Description(u,a.Slot,a.Step).Reach;
        p.Face=a.Direction;p.Action=default;p.Duty=Duty.BeforeShot;p.TaskUntil=a.Impact+1;
        Emit(Spark.Windup,p,a.Goal,a.Direction,0,u.Id,a.Slot);
    }

    void Prime(Unit u,Unit victim)
    {
        if(u.Build.A>=1 && victim.Alive)
        {
            u.FlankId=victim.Id;u.FlankEnd=Now+240;
            Emit(Spark.Ping,u,victim.At,default,0,victim.Id);
        }
        if(u.Build.B<3 || Follower(u) is not {} p)return;
        var old=Owned(u,FieldKind.Charge);
        if(old!=null)old.End=Now;
        var at=p.At+p.Bearing*1.38f;
        Make(u,FieldKind.Charge,at,at,1.9f,168,75,14).Target=p.Id;
    }

    void ForgetCover(Unit u)
    {
        foreach(var f in Fields)
            if(f.Owner==u.Id && f.Kind is FieldKind.Cover or FieldKind.Charge or FieldKind.Mender)f.End=Now;
    }

    // Barricades leave two walkable strips around both endpoints. A second
    // barricade may not close either of them. A low parapet only catches a shot.
    static V RailCenter(Unit p)=>p.At+p.Course*.94f;
    bool ClearWings(Unit u,Unit p)
    {
        V center=RailCenter(p);
        if(Ground is Province terrain)
        {
            if(Province.Refuge(center))return false;
            if(terrain.Arena!=WarMode.Duel && center.Y is >300 and <462)
            {
                for(int seat=0;seat<16;seat++)
                    for(int side=War.West;side<=War.East;side++)
                        if(V.DistanceSquared(center,War.StartAt(terrain.Arena,side,seat))<9.5f*9.5f)return false;
            }
        }
        foreach(var f in Fields)
            if(f.Kind==FieldKind.Cover && f.Power>0 && f.End>Now &&
               V.DistanceSquared(center,(f.A+f.B)*.5f)<10*10)return false;
        for(int i=-18;i<=18;i++)
        {
            var spot=center+Side(p.Course)*(i*.25f);
            for(int j=-6;j<=6;j++)
            {
                var point=spot+p.Course*(j*.25f);
                if(V.DistanceSquared(Ground.Path(u,p.At,point),point)>.0005f || !Ground.Visible(p.At,point))return false;
            }
        }
        return true;
    }
    void PlaceRail(Unit u,Unit p,bool strong=false)
    {
        if(u.Build.B==0)return;
        var center=RailCenter(p);
        var edge=Side(p.Course)*(strong?3.25f:.94f);
        var rail=Make(u,FieldKind.Cover,center-edge,center+edge,.19f,
            strong?Math.Min(p.Expiry-Now,204):p.Expiry-Now,strong?1:0);
        rail.Move=p.Course;rail.Health=strong?308:1;rail.Target=p.Id;
    }
    public V Walk(Unit u,V from,V to)
    {
        var dest=Ground.Path(u,from,to);
        foreach(var f in Fields)
            if(f.Kind==FieldKind.Cover && f.Power>0 && f.Active(Now) && Crosses(f,from,dest) &&
                Live(f.Owner,out var caster) && Enemies(caster,u))
                return Ground.Path(u,from,dest-f.Move*V.Dot(dest-from,f.Move));
        return dest;
    }

    public Field? PadAt(Unit v)
    {
        if(!v.Player || !v.Alive)return null;
        foreach(var f in Fields)
            if(f.Kind==FieldKind.Crossing && f.Active(Now) && !f.Seen.Contains(v.Id) &&
                Live(f.Owner,out var u) && u.Side==v.Side && V.DistanceSquared(v.At,f.A)<=f.Radius*f.Radius &&
                Accessible(v,f.A) && Accessible(v,f.B))return f;
        return null;
    }
    public bool Plate(Unit v,long id)
    {
        if(!v.Free(Now) || v.Rooted>Now || v.Invulnerable || v.Queue!=null ||
           PadAt(v) is not {} f || f.Id!=id || !f.Seen.Add(v.Id))return false;
        v.Action=new(){Slot=Slot.Dodge,Step=ActionStep.Lunge,Start=Now,Impact=Now+18,End=Now+19,
            Origin=v.At,Goal=f.B,To=f.B,Direction=Normal(f.B-v.At,v.Face)};
        v.Face=v.Action.Direction;v.Safe=0;v.Input=default;
        Emit(Spark.Lunge,v,f.B,v.Face);
        return true;
    }

    void TamoHit(Unit u)
    {
        var a=u.Action;
        var spec=Description(u,a.Slot,a.Step);
        Unit? p=Follower(u);
        switch(a.Slot)
        {
            case Slot.Q:
                bool charged=u.Build.C>=3 && u.Supply>0;
                Fire(u,ShotKind.Dart,u.At,a.Direction,.44f,spec.Reach,spec.Width,90,child:charged);
                if(charged)u.Supply--;
                Heat(u,17);break;
            case Slot.W:
                if(p!=null || !Accessible(u,a.Goal))return;
                p=Call(u,Kind.Turret,a.Goal);p.Expiry=Now+MachineLife;
                p.Course=p.Face=p.Bearing=a.Direction;
                p.NextThink=Now+12;
                PlaceRail(u,p);
                if(u.Build.C>=2)
                {
                    foreach(var v in Actors)
                        if(v.Side==u.Side && V.DistanceSquared(p.At,v.At)<10 && Ground.Visible(p.At,v.At))Heal(u,v,68);
                    Emit(Spark.Heal,u,p.At,p.Bearing,68,p.Id);
                }
                Emit(Spark.Rise,u,p.At,p.Face,0,p.Id);
                if(u.Renew>Now)Exhaust(u,p,u.Renew-Now);
                break;
            case Slot.E:
                if(p==null || p.Muted>Now)return;
                if(u.Build.C>=1 && u.Gauge>=12){u.Supply=Math.Min(2,u.Supply+1);u.Gauge=Max(0,u.Gauge-30);}
                if(V.DistanceSquared(a.Goal,u.At)<.74f)
                {
                    Depart(p);p.Hidden=true;
                    u.Timers[(int)Slot.W]=Math.Min(u.Timers[(int)Slot.W],Now+32);break;
                }
                if(!Accessible(u,a.Goal) || p.Duty!=Duty.Station)return;
                ForgetCover(u);
                var former=p.At;
                if(u.Build.A>=3)p.Bearing=Normal(a.Goal-former,a.Direction);
                p.At=p.Prev=a.Goal;p.Face=p.Bearing;
                p.Action=default;p.NextThink=Now+16;
                p.Course=u.Build.B>=2?-p.Course:p.Bearing;
                PlaceRail(u,p);
                Emit(Spark.Swap,u,p.At,former-p.At,0,p.Id);
                break;
            case Slot.R:
                if(p==null || a.Target!=p.Id || p.Muted>Now || p.Stunned>Now || p.Duty!=Duty.BeforeShot)return;
                p.Duty=Duty.Station;
                if(u.Build.A==4)
                {
                    Fire(p,ShotKind.Manual,p.At,a.Direction,.83f,spec.Reach,spec.Width,237,true);
                    u.Gauge=100;Exhaust(u,p,109);
                }
                else if(u.Build.B==4)
                {
                    if(!ClearWings(u,p))return;
                    ForgetCover(u);PlaceRail(u,p,true);
                }
                else if(u.Build.C==4)
                {
                    p.Duty=Duty.Resupply;ForgetCover(u);
                    p.Expiry=Now+328;p.TaskUntil=p.Expiry;
                    Make(u,FieldKind.Mender,p.At,p.At,spec.Width,328,Contest(u)?43:52).Target=p.Id;
                }
                else
                {
                    p.Duty=Duty.Salvo;p.TaskUntil=Now+147;p.NextThink=Now;
                    p.Bearing=p.Face=a.Direction;
                }
                Emit(Spark.Burst,u,p.At,a.Direction,0,p.Id);
                break;
            case Slot.D or Slot.F:
                switch(u.Build.Technique(a.Slot))
                {
                    case 0:
                        Fire(u,ShotKind.Cinder,u.At,a.Direction,.42f,spec.Reach,spec.Width,49);
                        if(Contest(u))Heat(u,12);
                        break;
                    case 1:
                        if(p==null || p.Muted>Now || p.Stunned>Now || p.Duty!=Duty.BeforeShot)return;
                        p.Duty=Duty.Station;p.NextThink=Now+27;
                        Fire(p,ShotKind.Manual,p.At,a.Direction,.58f,spec.Reach,spec.Width,96);
                        Heat(u,15);break;
                    case 2:
                        if(!Accessible(u,a.Goal))return;
                        Make(u,FieldKind.Crossing,u.At,a.Goal,spec.Width,249).Move=a.Direction;
                        Emit(Spark.Alert,u,a.Goal,a.Direction);break;
                    case 3:
                        // Steam pressure spreads across the targets of the ring.
                        int caught=0;
                        if(Contest(u))foreach(var v in Actors)
                            if(v.Player && Enemies(u,v) && v.Safe<=Now && V.Distance(u.At,v.At)<=spec.Width)caught++;
                        foreach(var v in Actors)
                        {
                            if(!Enemies(u,v) || V.Distance(u.At,v.At)>spec.Width || !Hit(u,v,caught>=2?32:52))continue;
                            Push(u,v,Normal(v.At-u.At,a.Direction)*(caught>=2?1.39f:2.34f));
                        }
                        Emit(Spark.Burst,u,u.At,a.Direction);break;
                    case 4:
                        u.Gauge=0;u.Renew=0;
                        if(p?.Duty==Duty.Cooling)p.TaskUntil=Now;
                        Emit(Spark.Break,u,u.At,a.Direction);
                        break;
                    case 5:
                        if(p==null || p.Muted>Now)return;
                        p.Catch=Now+129;Emit(Spark.Guard,u,p.At,p.Face,0,p.Id);break;
                }
                break;
        }
    }
void MachineStep(Unit u,Unit p)
    {
        if(p.Duty==Duty.Resupply)return;
        if(p.TaskUntil<=Now)
        {
            if(p.Duty==Duty.Salvo){u.Gauge=100;Exhaust(u,p);return;}
            p.Duty=Duty.Station;
        }
        if(p.Duty is Duty.Cooling or Duty.BeforeShot || p.NextThink>Now)return;
        Unit? target=null;
        float best=9999;
        foreach(var v in Actors)
        {
            if(!Chases(u,v) || !InCone(p,v.At) || !Sight(p,v))continue;
            bool marked=u.Build.A>=2 && v.Id==u.FlankId && u.FlankEnd>Now;
            float score=V.DistanceSquared(p.At,v.At);
            if(!marked && score>=best)continue;
            target=v;best=score;
            if(marked)break;
        }
        if(target==null){p.Face=p.Bearing;return;}
        var dir=Normal(target.At-p.At,p.Bearing);
        p.Face=dir;p.Target=target.Id;
        bool fast=p.Duty==Duty.Salvo;
        p.Action=new()
        {
            Origin=p.At,To=p.At,Goal=target.At,Direction=dir,Target=p.Target,
            Start=Now,Slot=Slot.Basic,Impact=Now+(fast?6:11),End=Now+(fast?13:24)
        };
        p.NextThink=Now+(fast?22:47);
        Emit(Spark.Windup,p,target.At,dir);
    }
    void Mechanism(Unit u,Unit p)
    {
        if(p.Duty is not (Duty.Station or Duty.Salvo))return;
        Fire(p,ShotKind.Turret,p.At,p.Action.Direction,.395f,MechanismReach,.42f,32);
        Heat(u,p.Duty==Duty.Salvo?5:12);
    }
    bool GearEffect(Unit u,Field f)
    {
        if(f.Kind==FieldKind.Crossing)return true;
        if(f.Kind is FieldKind.Mender or FieldKind.Cover or FieldKind.Charge)
        {
            if(!Live(f.Target,out var pet)){f.End=Now;return true;}
            if(pet.Muted>Now || f.Kind==FieldKind.Cover)return true;
            if(f.Kind==FieldKind.Mender)
            {
                if((Now-f.Start)%55!=0)return true;
                foreach(var v in Actors)
                    if(v.Player && f.Contains(v.At) && Ground.Visible(f.A,v.At))Heal(u,v,f.Power);
                Emit(Spark.Heal,u,f.A,f.Move,f.Power,f.Target);
                return true;
            }
            foreach(var v in Actors)
                if(Enemies(u,v) && f.Contains(v.At))
                {
                    f.End=Now;
                    Make(u,FieldKind.Blast,f.A,f.A,2.1f,2,f.Power,19);break;
                }
            return true;
        }
        if(f.Kind!=FieldKind.Blast)return false;
        int power=Scale(f.Power,Crowd(u,f,64));
        foreach(var v in Actors)
            if(Enemies(u,v) && f.Contains(v.At) && Ground.Visible(f.A,v.At))Hit(u,v,power);
        f.End=Now;Emit(Spark.Burst,u,f.A,default,power);
        return true;
    }
}
