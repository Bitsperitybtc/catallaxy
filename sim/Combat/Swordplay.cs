#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    // One notch per distinct technique. A large pack or a multi-hit field
    // must not fill a whole blade from a single action.
    public const int BladeSeal=1,ChainSeal=2,GuardSeal=4;
    public const float VerdictLength=9.6f,VerdictWidth=1.04f;
    public const int ReturnTicks=141,JudgmentRecovery=8;
    public static int Notches(int mask)=>(mask&1)+((mask>>1)&1)+((mask>>2)&1);
    public Reach VerdictLine(V at,V dir)=>FlightPath(at,dir,.3f,VerdictLength,VerdictWidth);
    void Seal(Unit u,int bit)
    {
        if(u.Empowered<=Now || (u.Seals&bit)!=0 || u.Action is {Slot:Slot.R,Step:ActionStep.Follow})return;
        u.Seals|=bit;
        Emit(Spark.Seal,u,u.At,u.Face,bit,-1,Slot.R);
    }
    bool HookInFlight(Unit u)
    {
        if(u.Action is {Slot:Slot.E,Step:ActionStep.First,Landed:false})return true;
        foreach(var s in Shots)
            if(s.Owner==u.Id && s.Kind==ShotKind.Chain && s.End>=Now)return true;
        return false;
    }

    static Skill SwordFollow(Unit u,Slot slot,Skill spec)
    {
        if(slot==Slot.E)return spec with {Name="Nachzug",Action="Zur Kette ziehen. Im Flug den nächsten Hieb zielen.",
            Shape=Shape.Dash,Impact=11,Duration=13,Reach=u.Build.C==4?6.2f:9};
        if(slot==Slot.R)return new("Urteil","Mit drei Siegeln bricht die Linie zweimal auf. Nach einem Treffer früher weiterlaufen.",
            Shape.Ray,26,47,0,VerdictLength,VerdictWidth,"Seitlich aus dem Spalt treten");
        if(u.Build.Technique(slot)==2)return new("Rückkehr","Zur eigenen Standarte zurück. Nur mit freiem Weg.",
            Shape.Dash,7,14,0,9,.68f,"Am Wimpel abfangen");
        if(u.Build.Technique(slot)==3)return new("Lösen","Standhalten beenden, um sofort zu laufen.",
            Shape.Self,0,1,0,0,0,"Erneut angreifen",true);
        return new("Gegenschneide","Gezielt zurückwerfen. Hängt die Kette ein, wenn sie frei ist.",
            Shape.Ray,7,20,0,12.6f,.57f,"Quer zur fliegenden Klinge laufen");
    }

    public V SwordFoot(Unit u,V dir,ActionStep step)
    {
        float stride=step switch {ActionStep.Second=>.38f,ActionStep.Third=>.84f,ActionStep.Follow=>1.15f,_=>.49f};
        return u.Rooted>Now?u.At:Ground.Path(u,u.At,u.At+dir*stride);
    }
    public V HookFoot(Unit u)
    {
        var p=Live(u.Link,out var foe)?foe.At:u.LinkAt;
        var dir=Normal(p-u.At,u.Face);
        float dist=Max(0,V.Distance(p,u.At)-(foe==null?0:1.52f));
        return Ground.Path(u,u.At,u.At+dir*Min(dist,u.Build.C==4?6.2f:9f));
    }

    public static bool CanCrossstep(Unit u,V dir,int now)=>u.Kind==Kind.Kael &&
        u.StepWindow>now && Abs(V.Dot(Side(u.StepAxis),dir))>=.66f;
    public static float StepPace(Unit u,V dir,int now)=>
        u.Pace(now)*(u.Kind==Kind.Sera && u.Action is {Slot:Slot.Q or Slot.W,Landed:false}?.8f:
            u.Kind==Kind.Iven && u.Action is {Slot:Slot.Q or Slot.W,Landed:false}?.67f:
            u.StepUntil>now && Abs(V.Dot(Side(u.StepAxis),dir))>=.66f || CanCrossstep(u,dir,now)?2.58f:1);

    Field? CutOn(Unit u,Unit v)
    {
        foreach(var f in Fields)
            if(f.Kind==FieldKind.Cutmark && f.Owner==u.Id && f.Target==v.Id && f.Active(Now))return f;
        return null;
    }
    void Cutmark(Unit u,Unit v)
    {
        if(CutOn(u,v) is {} prior)prior.End=Now;
        var mark=Make(u,FieldKind.Cutmark,v.At,v.At,0,105);
        mark.Target=v.Id;
        v.MarkedBy=u.Id;v.MarkEnd=mark.End;
        Emit(Spark.Reveal,u,v.At,default,0,v.Id);
    }

    void ArmReturn(Unit u,Slot key,V at)
    {
        u.ReturnKey=key;u.ReturnEnd=Now+ReturnTicks;
        Emit(Spark.Capture,u,u.At,Normal(at-u.At,u.Face),ReturnTicks,-1,key);
        Seal(u,GuardSeal);
    }
    void LaunchReturn(Unit u)
    {
        Fire(u,ShotKind.Riposte,u.At,u.Action.Direction,.6f,12.6f,.57f,81,slot:u.Action.Slot);
        Emit(Spark.Cut,u,u.At,u.Action.Direction);
    }
    void ChainReturn(Unit u,Unit target)
    {
        if(!target.Alive || u.LinkEnd>Now || u.Timers[(int)Slot.E]>Now || HookInFlight(u))return;
        // A successful return takes the place of throwing a chain, including
        // its normal recovery. It never gives a free second hook.
        u.Timers[(int)Slot.E]=Now+(u.Empowered>Now?126:u.Kit!.SkillAt(Slot.E,u.Build).Rest);
        Attach(u,target.Id,target.At);
    }

    void Judge(Unit u)
    {
        var a=u.Action;
        var line=VerdictLine(a.Origin,a.Direction);
        int seals=Notches(a.Charge);
        u.Empowered=Now;u.Seals=0;
        Emit(Spark.Verdict,u,line.A,line.B-line.A,seals,-1,Slot.R);
        int damage=Contest(u)?68+18*seals:102+33*seals;
        int struck=-1;
        foreach(var v in Actors)
            if(Enemies(u,v) && line.Contains(v.At) && Hit(u,v,damage))
                struck=v.Id;
        if(struck<0)Emit(Spark.Miss,u,line.B,a.Direction);
        else if(u.Action is {Slot:Slot.R,Step:ActionStep.Follow})
        {
            // No client-provided target can shorten recovery. The blade
            // rebounds only if the first cut connected, even in a crowd.
            u.Action.Target=struck;
            u.Action.End=Now+JudgmentRecovery;
        }
        if(seals==3)Make(u,FieldKind.Fissure,line.A,line.B,line.Radius,1,Contest(u)?48:94,17);
    }

    Outcome ValidateStandard(Unit u,Order cmd,ActionStep step)
    {
        if(step==ActionStep.Follow)
        {
            if(Owned(u,FieldKind.Standard) is not {} flag)return Outcome.NoTarget;
            if(V.Distance(u.At,flag.A)>9 || !Ground.Visible(u.At,flag.A) ||
               V.DistanceSquared(Ground.Path(u,u.At,flag.A),flag.A)>.04f)return Outcome.Gap;
            return Outcome.Started;
        }
        if(cmd.Selected<0 || cmd.Selected==u.Id || At(cmd.Selected) is { } foe && Enemies(u,foe))return Outcome.Started;
        if(!Live(cmd.Selected,out var v) || !v.Player || !Ally(u,v) || V.Distance(u.At,v.At)>6 || !Sight(u,v))return Outcome.NoTarget;
        return v.Partner?Outcome.Started:Outcome.Consent;
    }
    void Standard(Unit u)
    {
        var a=u.Action;
        if(a.Step==ActionStep.Follow)
        {
            if(Owned(u,FieldKind.Standard) is {} flag)flag.End=Now;
            Emit(Spark.Oath,u,u.At,u.At-a.Origin,0,-1,a.Slot);
            return;
        }
        if(a.Target<0 || a.Target==u.Id || At(a.Target) is {} foe && foe.Side!=u.Side)
        {
            Make(u,FieldKind.Standard,u.At,u.At,.66f,240);
            Emit(Spark.Oath,u,u.At,u.Face,240);
        }
        else if(Live(a.Target,out var partner) && Ally(u,partner) && partner.Partner &&
            V.Distance(u.At,partner.At)<=6 && Sight(u,partner) && u.Rooted<=Now && partner.Rooted<=Now)
        {
            Emit(Spark.Swap,u,u.At,partner.At-u.At,0,partner.Id);
            (u.At,partner.At)=(partner.At,u.At);
            partner.Action.To=partner.At;
            partner.Action.Origin=partner.At;
        }
        else Emit(Spark.Miss,u,u.At,u.Face);
    }

    bool SwordField(Unit owner,Field f)
    {
        switch(f.Kind)
        {
            case FieldKind.Cutmark:
                if(!Live(f.Target,out var target) || !Enemies(owner,target))f.End=Now;
                else f.A=f.B=target.At;
                return true;
            case FieldKind.Standard:return true;
            case FieldKind.Fissure:
                foreach(var v in Actors)
                    if(Enemies(owner,v) && f.Contains(v.At))Hit(owner,v,f.Power);
                Emit(Spark.Verdict,owner,f.A,f.B-f.A,4,-1,Slot.R);
                return true;
            default:return false;
        }
    }
}
