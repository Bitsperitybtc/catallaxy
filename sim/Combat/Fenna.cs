#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    void Affinity(Unit attacker,Unit prey)
    {
        Unit u=attacker;
        if(attacker.Pet)
        {
            if(!Live(attacker.Owner,out var owner))return;
            u=owner;
        }
        var cat=Follower(u);
        int last=attacker.Pet?2:1;
        if(cat!=null && V.DistanceSquared(cat.At,u.At)<10*10 && u.ChainTime>Now &&
           u.Tag==prey.Id && u.ChainStep!=last)
        {
            u.Gauge=Min(100,u.Gauge+24);
            if(u.Build.C>=3)Heal(u,cat,37);
            Emit(Spark.Chain,u,u.At,cat.At-u.At,24,cat.Id);
        }
        u.ChainStep=last;u.ChainTime=Now+142;u.Tag=prey.Id;u.TagEnd=Now+228;
    }
    bool InBrush(Unit u,V spot)
    {
        if(Ground.Hook(spot,out _))return true;
        foreach(var f in Fields)
            if(f.Kind==FieldKind.Brush && f.Active(Now) && f.Contains(spot))return true;
        return false;
    }
    Outcome CheckFenna(Unit u,Order cmd,ActionStep step,int tech)
    {
        var cat=Follower(u);
        var spec=Description(u,cmd.Cast,step);
        V spot=Limit(u.At,cmd.Aim,spec.Reach);
        if(tech==3 && (!InBrush(u,u.At) || !InBrush(u,spot) || !Accessible(u,spot)))return Outcome.Gap;
        if(cmd.Cast is Slot.W or Slot.R && !Accessible(u,spot))return Outcome.NoTarget;
        if(cmd.Cast is Slot.R or Slot.E or Slot.W || tech is 0 or 4)
        {
            if(cat==null)return Outcome.MissingPet;
            if(cat.Duty is Duty.Scout or Duty.Shelter && cat.TaskUntil>Now ||
               cat.Action.Slot==Slot.R || cat.Stunned>Now)return Outcome.Locked;
            if(cmd.Cast==Slot.R && (cat.Rooted>Now || V.DistanceSquared(cat.At,spot)>12*12 ||
               !Ground.Visible(cat.At,spot) || V.DistanceSquared(Ground.Path(cat,cat.At,spot),spot)>.04f))
                return Outcome.NoTarget;
        }
        return Outcome.Started;
    }
    void StartFenna(Unit u,Order cmd)
    {
        ref var a=ref u.Action;
        int tech=a.Slot is Slot.D or Slot.F?u.Build.Technique(a.Slot):-1;
        if(tech==3)a.To=Ground.Path(u,u.At,a.Goal);
        if(a.Slot!=Slot.R || Follower(u) is not {} cat)return;
        a.Charge=(int)u.Gauge;
        if(u.Build.A==4 || u.Build.B!=4 && u.Build.C!=4)
        {
            a.To=Ground.Path(u,u.At,a.Goal);a.Goal=a.To;
            cat.Duty=Duty.Hunt;
            cat.TaskUntil=a.End+5;
            cat.Action=new()
            {
                Origin=cat.At,To=a.Goal,Goal=a.Goal,Direction=Normal(a.Goal-cat.At,u.Face),
                Start=Now,Slot=Slot.R,Target=u.Id,Impact=a.Impact+(u.Build.A==4?18:0),
                End=a.End,Charge=a.Charge
            };
            cat.Face=cat.Action.Direction;
            Emit(Spark.Windup,cat,a.Goal,cat.Face);
        }
        u.Gauge=0;
    }
    void StrikeTogether(Unit u,Unit actor,ActionState a)
    {
        Emit(Spark.Burst,actor,actor.At,a.Direction,a.Charge);
        foreach(var v in Actors)
        {
            if(!Enemies(actor,v) || LineDistance(v.At,a.Origin,actor.At)>HuntBand && V.DistanceSquared(v.At,actor.At)>HuntEndSquared)continue;
            int amount=(actor.Pet?68:74)+a.Charge/2+(u.Build.A==4?(Contest(u)?10:25):0);
            Hit(actor,v,amount);
        }
    }

    void FennaHit(Unit u)
    {
        var a=u.Action;
        var s=Description(u,a.Slot,a.Step);
        var cat=Follower(u);
        var dir=a.Direction;
        switch(a.Slot)
        {
            case Slot.Q:Fire(u,ShotKind.Javelin,u.At,dir,.458f,s.Reach,s.Width,92);break;
            case Slot.W:
                if(cat==null)return;
                Unit? prey=Prey(u,a.Goal,a.Target,s.Reach+s.Width);
                if(prey!=null && V.DistanceSquared(prey.At,a.Goal)>s.Width*s.Width)prey=null;
                cat.Action=default;
                cat.Duty=prey==null && u.Build.C>=2?Duty.Watch:Duty.Pounce;
                cat.Anchor=a.Goal;cat.Target=prey?.Id??-1;cat.TaskUntil=Now+223;
                cat.Bearing=Side(dir)*(V.Dot(Side(dir),cat.At-u.At)<0?-1:1);
                cat.Turn=Now+29;
                if(prey!=null){u.Tag=prey.Id;u.TagEnd=cat.TaskUntil;}
                if(u.Build.B>=1)Make(u,FieldKind.Search,a.Goal,a.Goal,3.8f,128);
                if(u.Build.First==3 || u.Build.Second==3)
                {
                    foreach(var patch in Fields)
                        if(patch.Owner==u.Id && patch.Kind==FieldKind.Brush)patch.End=Now;
                    Make(u,FieldKind.Brush,u.At,u.At,1.66f,212);
                    Make(u,FieldKind.Brush,a.Goal,a.Goal,1.66f,212);
                }
                Emit(Spark.Ping,u,a.Goal,dir,0,cat.Id);
                break;
            case Slot.E:
                if(cat==null)return;
                cat.Duty=Duty.Return;cat.Target=-1;cat.StepUp=cat.TaskUntil=Now+101;cat.Action=default;
                Emit(Spark.Chain,u,u.At,cat.At-u.At,0,cat.Id);
                break;
            case Slot.R:
                if(u.Build.B!=4 && u.Build.C!=4)
                {
                    StrikeTogether(u,u,a);break;
                }
                if(cat==null)return;
                cat.Duty=u.Build.B==4?Duty.Scout:Duty.Shelter;
                cat.TaskUntil=Now+276;cat.Target=-1;cat.Anchor=a.Goal;cat.Action=default;
                Make(u,cat.Duty==Duty.Scout?FieldKind.Scout:FieldKind.Perch,a.Goal,a.Goal,s.Width,276,54+a.Charge/2).Target=cat.Id;
                Emit(Spark.Burst,u,a.Goal,dir);
                break;
            case Slot.D or Slot.F:
                switch(u.Build.Technique(a.Slot))
                {
                    case 0:
                        if(cat==null)return;
                        var side=Side(dir);
                        var step=V.Dot(cat.At-a.Goal,side)>0?-1:1;
                        cat.Anchor=Ground.Path(cat,cat.At,a.Goal+side*2.35f*step);
                        cat.Target=-1;cat.Action=default;cat.Duty=Duty.Patrol;cat.TaskUntil=Now+83;
                        Emit(Spark.Alert,u,cat.Anchor,dir,0,cat.Id);break;
                    case 1:
                        foreach(var v in Actors)
                        {
                            if(!Enemies(u,v) || LineDistance(v.At,u.At,u.At+dir*s.Reach)>s.Width || !Hit(u,v,65))continue;
                            if(u.FlankId==v.Id && u.FlankEnd>Now){Disable(u,v,36,true);u.FlankEnd=0;}
                        }
                        Emit(Spark.Cut,u,u.At,dir);break;
                    case 2:Make(u,FieldKind.Tracks,u.At,u.At,s.Width,144);break;
                    case 3:Emit(Spark.Lunge,u,u.At,dir);break;
                    case 4:
                        if(cat==null)return;
                        cat.Action=default;cat.Duty=Duty.Return;cat.StepUp=0;cat.TaskUntil=Now+91;cat.Target=-1;
                        cat.Catch=Now+68;cat.Quick=Now+62;
                        Emit(Spark.Guard,u,u.At,dir,0,cat.Id);break;
                    case 5:Make(u,FieldKind.Refuge,a.Goal,a.Goal,s.Width,180);break;
                }
                break;
        }
    }
    void MarkHunt(Unit u,Unit v)
    {
        if(u.Build.A>=1)
        {
            u.FlankId=v.Id;u.FlankEnd=Now+204;
            Emit(Spark.Ping,u,v.At,u.Face,0,v.Id);
        }
        if(u.Build.B>=3)
        {
            var trace=Owned(u,FieldKind.Scent);
            if(trace!=null)trace.End=Now;
            Make(u,FieldKind.Scent,v.At,v.At,.32f,186).Target=v.Id;
            v.Revealed=Now+186;
        }
    }
void LynxStep(Unit u,Unit cat)
    {
        if(cat.TaskUntil<=Now && cat.Duty!=Duty.Free)
        {cat.Duty=Duty.Free;cat.Target=-1;}
        void Approach(V dest,float factor=1)
        {
            if(cat.Rooted>Now || V.DistanceSquared(dest,cat.At)<.02f)return;
            cat.Face=Normal(dest-cat.At,cat.Face);
            cat.At=Ground.Path(cat,cat.At,Limit(cat.At,dest,cat.Pace(Now)*factor/Hz));
        }
        if(cat.Duty==Duty.Return)
        {
            Approach(u.At,1.66f);
            if(V.DistanceSquared(cat.At,u.At)>2.43f || !Ground.Visible(cat.At,u.At))return;
            cat.Duty=Duty.Free;
            if(cat.StepUp>Now)
            {
                Protect(u,u,65,112);
                if(Contest(u))
                    foreach(var ally in Actors)
                        if(ally.Player && Ally(u,ally) && V.DistanceSquared(u.At,ally.At)<4.44f*4.44f && Ground.Visible(u.At,ally.At))
                            Protect(u,ally,91,112);
                if(u.Build.A>=3){u.ChainStep=2;u.ChainTime=Now+142;}
                if(u.Build.C>=1)u.Interceptor=Now+91;
            }
            cat.StepUp=0;
            return;
        }
        if(cat.Duty is Duty.Scout or Duty.Shelter or Duty.Patrol or Duty.Hunt)
        {
            if(cat.Duty!=Duty.Hunt)Approach(cat.Anchor,cat.Duty==Duty.Patrol?1.42f:1.26f);
            // The whistle holds the chosen flank until the command times out or is replaced.
            return;
        }
        bool watching=cat.Duty==Duty.Watch, hunting=cat.Duty==Duty.Pounce;
        V focus=watching?cat.Anchor:u.At;
        float reach=watching?3.43f:hunting?11.82f:5.7f;
        Unit? prey=null;
        float best=reach*reach;
        foreach(var v in Actors)
        {
            if(!Chases(u,v))continue;
            float d=V.DistanceSquared(v.At,focus);
            bool marked=u.TagEnd>Now && v.Id==u.Tag && !watching;
            if(d>=reach*reach || d>=best && !marked || !Sight(cat,v))continue;
            prey=v;best=d;
            if(marked)break;
        }
        cat.Target=prey?.Id??-1;
        if(prey==null)
        {
            V spot=watching || hunting?cat.Anchor:
                u.At+Side(u.Face)*1.51f-u.Face*.53f;
            if(!watching && !hunting && Ground is Province terrain && !u.InCombat(Now))
                spot=terrain.GuideVisitor(cat,u.At,spot);
            Approach(spot);
            if(!watching && !hunting && V.DistanceSquared(cat.At,spot)<.12f)cat.Face=u.Face;
            return;
        }
        if(hunting && u.Build.A>=2 && cat.Turn>Now)
        {
            Approach(prey.At+cat.Bearing*(1.36f+(cat.Turn-Now)*.061f),1.3f);
            return;
        }
        if(V.DistanceSquared(cat.At,prey.At)>2.65f){Approach(prey.At);return;}
        cat.Face=Normal(prey.At-cat.At,cat.Face);
        if(cat.NextThink>Now)return;
        cat.Action=new()
        {
            Start=Now,Slot=Slot.Basic,Impact=Now+9,End=Now+21,Target=prey.Id,
            Direction=cat.Face,Origin=cat.At,To=cat.At,Goal=prey.At
        };
        cat.NextThink=Now+55;
        Emit(Spark.Windup,cat,prey.At,cat.Face);
    }

    bool FennaEffect(Unit u,Field f)
    {
        if(f.Kind==FieldKind.Scent)
        {
            if(!Live(f.Target,out var prey)){f.End=Now;return true;}
            f.A=prey.At;f.B=prey.At-prey.Velocity*11;
            f.Move=Normal(prey.Velocity,prey.Face);
            return true;
        }
        if(f.Kind is FieldKind.Brush or FieldKind.Footprints)return true;
        if(f.Kind is FieldKind.Perch or FieldKind.Scout)
        {
            if(!Live(f.Target,out var cat)){f.End=Now;return true;}
            if(f.Kind==FieldKind.Perch && V.DistanceSquared(cat.At,cat.Anchor)>1)return true;
            f.A=f.B=cat.At;
        }
        else if(f.Kind is not (FieldKind.Search or FieldKind.Tracks or FieldKind.Refuge))return false;
        int age=Now-f.Start;
        if(f.Kind==FieldKind.Tracks && age%22!=0 || f.Kind==FieldKind.Perch && age%55!=0)return true;
        foreach(var v in Actors)
        {
            if(!v.Alive || !f.Contains(v.At) || !Ground.Visible(f.A,v.At))continue;
            switch(f.Kind)
            {
                case FieldKind.Refuge when v.Side==u.Side:v.SnareGuard=Now+26;break;
                case FieldKind.Perch when v.Side==u.Side:Protect(u,v,f.Power,76);break;
                case FieldKind.Scout or FieldKind.Search when Enemies(u,v):
                    v.Revealed=Math.Max(v.Revealed,Now+62);
                    if(f.Seen.Add(v.Id))Emit(Spark.Reveal,u,v.At,default,0,v.Id);
                    break;
                case FieldKind.Tracks when Enemies(u,v) && V.DistanceSquared(v.At,v.Prev)>.0009f:
                    var print=Make(u,FieldKind.Footprints,v.At,v.At,.32f,64);
                    if(u.Build.B>=2)print.Move=Normal(v.At-v.Prev,default);
                    break;
            }
        }
        return true;
    }
}
