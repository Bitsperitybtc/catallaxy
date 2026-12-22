#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    // The client describes holding and releasing. Its local charge counter is
    // informative only. The world owns the draw time and the perfect window.
    void Draw(Unit u,ref Order cmd)
    {
        bool loose=u.Free(Now) || InVault(u) && u.Stunned<=Now || FreeFeet(u,Now);
        if(cmd.Drawing && !cmd.Attack && cmd.Cast is Slot.None or Slot.E && u.Build.C<4 &&
            loose && Now>=u.Timers[(int)Slot.Q])
        {
            if(u.DrawFrom==0)u.DrawFrom=Now;
            u.Face=Normal(cmd.Aim-u.At,u.Face);
            GainDraw(u,InTailwind(u,u.Face)?3.85f:2.55f);
            if(u.Peak>0 && Now-u.Peak>13)u.Gauge=86;
        }
        else
        {
            int tension=(int)u.Gauge;
            if(cmd.Cast==Slot.Q)cmd=cmd with {Charge=tension};
            if(u.DrawFrom!=0)u.Gauge=Min(72,u.Gauge);
            u.DrawFrom=u.Peak=0;
        }
    }

    static bool InVault(Unit u)=>u.Action is {Slot:Slot.E,Step:ActionStep.First};

    void LooseInFlight(Unit u,Order cmd)
    {
        // Keep E's movement curve, origin, impact time and hit vulnerability.
        // The release uses the actual location reached this tick, after Travel.
        u.Queue=null;
        ref var a=ref u.Action;
        a.Step=ActionStep.Loose;a.Charge=cmd.Charge;
        u.Face=Normal(cmd.Aim-u.At,u.Face);
        u.Gauge=0;u.LastAction=u.Contact=Now;
        u.Timers[(int)Slot.Q]=Now+Description(u,Slot.Q,ActionStep.First).Rest;
        Report(u,cmd,Now,Now,Outcome.Started);
    }

    void Tension(Unit u,V next)
    {
        V dir=Normal(next-u.At,default);
        if(dir==default)return;
        if(u.DrawFrom==0)
        {
            u.Gauge=Min(72,u.Gauge+4.63f*V.Distance(next,u.At));
            if(u.LastRun!=default && V.Dot(dir,u.LastRun)<.38f)u.Turn=Now+67;
        }
        u.LastRun=dir;
    }

    void StartLiora(Unit u,Order cmd)
    {
        ref var a=ref u.Action;
        int tech=cmd.Cast is Slot.D or Slot.F?u.Build.Technique(cmd.Cast):-1;
        switch(cmd.Cast)
        {
            case Slot.Q:
                if(u.Build.C==4)
                {
                    if(u.ChainTime<=Now)u.ChainStep=0;
                    if(++u.ChainStep==3)
                    {
                        u.ChainStep=u.ChainTime=0;
                        u.Timers[(int)Slot.Q]=Now+114;
                    }
                    else u.ChainTime=Now+100;
                }
                u.Gauge=0;
                break;
            case Slot.E:
                u.MobileUntil=u.Build.C>=2?Now+115:0;
                if(u.DrawFrom>0 && cmd.Drawing)
                {
                    if(cmd.Move!=default)
                    {
                        a.Direction=Normal(cmd.Move,a.Direction);
                        a.Goal=u.At+a.Direction*u.Kit!.SkillAt(Slot.E,u.Build).Reach;
                    }
                }
                else if(u.Build.C==0)u.Gauge=0;
                a.To=Ground.Path(u,u.At,a.Goal);
                if(u.Build.B>=2)Make(u,FieldKind.Footprints,u.At,Ground.Path(u,u.At,u.At-a.Direction*4.4f),.55f,61,-1);
                break;
            case Slot.R:
                a.Goal=u.At+a.Direction*18;
                break;
        }
        if(tech==4)
        {
            u.Glide=Now+15;
            a.To=Ground.Path(u,u.At,a.Goal);
        }
    }

    void LaunchWind(Unit u,V dir,int charge,bool flying)
    {
        bool mobile=u.Build.C==4;
        bool perfect=charge>=100 && !mobile;
        int damage=mobile?63+(int)(charge*.26f):70+(int)(charge*.91f);
        var s=Fire(u,perfect?ShotKind.Pierce:ShotKind.Arrow,u.At,dir,.52f,mobile?10.4f:12.4f,.55f,
            damage,!mobile && charge>=75,slot:Slot.Q);
        s.Feathers=perfect || mobile && u.ChainStep==0;
        s.Child=u.Turn>Now;
        if(!flying && (u.MobileUntil>Now || mobile))
        {
            var stride=Normal(u.LastMove,default);
            if(stride!=default)u.At=Ground.Path(u,u.At,u.At+stride*.61f);
            u.MobileUntil=0;
        }
    }

    void LioraHit(Unit u)
    {
        var a=u.Action;
        var origin=u.At;
        var dir=a.Direction;
        switch(a.Slot)
        {
            case Slot.Q:
                LaunchWind(u,dir,a.Charge,false);
                break;
            case Slot.W:
                var other=Owned(u,FieldKind.Trap);
                if(a.Step==ActionStep.Follow && other!=null)
                {
                    other.End=Now;u.AltEnd=0;
                    Make(u,FieldKind.Tripwire,other.A,Limit(other.A,a.Goal,10),.54f,370,76,15);
                }
                else
                {
                    if(other!=null)other.End=Now;
                    var wire=Owned(u,FieldKind.Tripwire);
                    if(wire!=null)wire.End=Now;
                    Make(u,FieldKind.Trap,a.Goal,a.Goal,1.26f,390,56,19);
                    if(u.Build.B==4)u.AltEnd=Now+227;
                }
                break;
            case Slot.R:
                bool focus=u.Build.A==4;
                Fire(u,ShotKind.Longshot,a.Origin,dir,ArrowStep,ArrowRange,Description(u,Slot.R,a.Step).Width,focus?316:280,focus);
                Emit(Spark.Burst,u,a.Origin,dir);
                break;
            case Slot.D or Slot.F:
                switch(u.Build.Technique(a.Slot))
                {
                    case 0:
                        var line=FlightPath(origin,dir,.25f,11,1.08f);
                        Make(u,FieldKind.Sightline,line.A,line.B,line.Radius,181);
                        break;
                    case 1:Fire(u,ShotKind.Needle,origin,dir,.69f,11,.39f,41);break;
                    case 2:
                        var lure=Ground.Path(u,origin,a.Goal);
                        Make(u,FieldKind.Footprints,lure,Ground.Path(u,lure,lure+dir*2.7f),.78f,111,1);
                        break;
                    case 3:
                        Make(u,FieldKind.Beacon,origin,origin+dir*7.5f,1.87f,112);
                        for(int i=-2;i<=2;i++)
                            Fire(u,ShotKind.Fan,origin,Rotate(dir,i*.131f),.44f,7.5f,.39f,18);
                        break;
                    case 5:Fire(u,ShotKind.Retreat,origin,dir,.46f,4.32f,.74f,62);break;
                }
                break;
        }
    }

    static bool High(Shot s)=>s.Kind is ShotKind.Basic or ShotKind.Needle or ShotKind.Arrow or ShotKind.Pierce
        or ShotKind.Fan or ShotKind.Retreat or ShotKind.Longshot or ShotKind.Bolt or ShotKind.Dagger or ShotKind.Riposte;

    public bool Interrupt(Unit u,Unit v,int delay)
    {
        var a=v.Action;
        if(a.Ready || a.Slot==Slot.Dodge || a.Landed && !(a.Slot==Slot.R && v.Kind is Kind.Sera or Kind.Nyra))return false;
        if(!Disable(u,v,delay))return false;
        foreach(var f in Fields)
            if(f.Owner==v.Id && f.Kind==FieldKind.Song)f.End=Now;
        Emit(Spark.Break,u,v.At,default,0,v.Id);
        return true;
    }

    void ArrowHit(Unit u,Shot s,Unit v)
    {
        if(s.Kind is ShotKind.Arrow or ShotKind.Pierce && u.Build.C>=3 && s.Child && u.Action.Slot==Slot.Q &&
            u.Action.Impact==s.Start)
        {
            u.Action.End=Math.Max(Now+1,u.Action.End-10);
            u.Turn=0;
        }
        if(s.Kind==ShotKind.Pierce)
        {
            if(u.Build.A>=1)v.Slow=Math.Max(v.Slow,Now+62);
            if(u.Build.A>=2)
            {
                v.MarkedBy=u.Id;v.MarkEnd=Now+200;
                if(u.Build.A>=3)Make(u,FieldKind.Telltale,v.At,v.At,2.38f,200).Target=v.Id;
                Emit(Spark.Reveal,u,v.At,default,0,v.Id);
            }
        }
        if(s.Feathers || s.Kind==ShotKind.Needle && Interrupt(u,v,21))
            PinFeather(u,v,s.Velocity,s.Kind==ShotKind.Pierce && u.Build.A>=2);
        if(s.Kind==ShotKind.Retreat)
            Push(u,v,PushIntoSnare(u,v,Normal(s.Velocity,u.Face)*2.77f));
    }

    void Spring(Unit u,Field f,bool remote)
    {
        var saved=effectSource;effectSource=Slot.W;
        bool called=false;
        f.End=Now;
        u.AltEnd=0;Emit(Spark.Burst,u,f.A,f.B-f.A,0,-1,Slot.W);
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || LineDistance(v.At,f.A,f.B)>f.Radius+(remote?1.18f:0))continue;
            if(Hit(u,v,f.Power))
            {
                Disable(u,v,remote?31:55,true);
                if(v.Alive)PinFeather(u,v,v.At-u.At);
                if((u.Build.B>=1 || Contest(u) && v.Player) && !called)
                {
                    called=true;
                    foreach(var ally in Actors)
                        if(ally.Player && (ally==u && u.Build.B>=1 || Ally(u,ally)) && V.DistanceSquared(ally.At,v.At)<31 && Ground.Visible(ally.At,v.At))
                            ally.Quick=Math.Max(ally.Quick,Now+124);
                }
            }
            if(u.Build.B>=1)
            {
                v.Revealed=Now+110;
                Emit(Spark.Alert,u,v.At,default,0,v.Id);
            }
        }
        effectSource=saved;
    }
    void TriggerHunt(Unit u,Shot s,V last)
    {
        if(s.Kind is not (ShotKind.Arrow or ShotKind.Pierce or ShotKind.Longshot))return;
        for(int i=Fields.Count-1;i>=0;i--)
        {
            var f=Fields[i];
            if(f.Owner==u.Id && f.Kind is FieldKind.Trap or FieldKind.Tripwire &&
                f.Active(Now) && (f.Contains(s.At) || LineDistance(f.A,last,s.At)<.67f))
                Spring(u,f,true);
        }
    }
    bool StepHunt(Unit u,Field f)
    {
        switch(f.Kind)
        {
            case FieldKind.Trap:
            case FieldKind.Tripwire:
                foreach(var v in Actors)
                    if(Enemies(u,v) && v.Safe<=Now && f.Contains(v.At)){Spring(u,f,false);break;}
                return true;
            case FieldKind.Feather:
                if(!Live(f.Target,out var prey) || !Enemies(u,prey))f.End=Now;
                else f.A=f.B=prey.At;
                return true;
            case FieldKind.Telltale:
                if(!Live(f.Target,out var marked) || !Enemies(u,marked)){f.End=Now;return true;}
                f.A=f.B=marked.At;
                if(f.Power==0 && (marked.Invisible>Now || !Ground.Visible(u.At,marked.At)))
                {
                    f.Power=1;f.End=Now+73;
                    Emit(Spark.Reveal,u,f.A,default,73,f.Target);
                }
                if(f.Power==0)return true;
                foreach(var v in Actors)
                    if(Enemies(u,v) && f.Contains(v.At))v.Revealed=Math.Max(v.Revealed,Now+45);
                return true;
            case FieldKind.Beacon:
                foreach(var v in Actors)
                    if(Enemies(u,v) && Arc(f.A,Normal(f.B-f.A,u.Face),v.At,7.88f,FanAngle) &&
                       Ground.Visible(f.A,v.At))v.Revealed=Math.Max(v.Revealed,Now+45);
                return true;
            case FieldKind.Footprints:
                if((Now-f.Born)%16==0)Emit(Spark.Step,u,LurePoint(f,Now));
                return true;
            case FieldKind.Sightline:
                foreach(var runner in Actors)
                    if(runner.Player && (u==runner || Ally(u,runner)) && Tailwind(f,runner,runner.At-runner.Prev))
                    {
                        if(f.Seen.Add(runner.Id))
                            Emit(Spark.Tailwind,u,runner.At,Normal(f.B-f.A,u.Face),0,runner.Id,f.Source);
                        runner.Quick=Math.Max(runner.Quick,Now+31);
                    }
                return true;
        }
        return false;
    }
}
