#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Positions are fixed when the spell is committed. A moving or expiring
// stone cannot move the warning under another player at the last instant.
public readonly record struct Loom(V A,V B,int Stones)
{
    public V Center=>(A+B)*.5f;
}
public sealed partial class Battle
{
    public const float StoneRange=9.4f,ShardSpeed=.405f,EchoSpeed=.49f,EchoRange=9.31f,ShardRange=11.4f;
    public const int PrismLifetime=51,RuneLife=640,DomeHealth=185;

    public static int StoneCharges(Unit u,int t)=>u.StoneRefill<=t?2:u.Timers[(int)Slot.W]<=t?1:0;

    static void PayStone(Unit u,int now)
    {
        int rest=u.Kit!.SkillAt(Slot.W,u.Build).Rest;
        int next=u.StoneRefill;
        u.Timers[(int)Slot.W]=next<=now?0:next;
        u.StoneRefill=Math.Max(next,now)+rest;
    }

    bool Reachable(Unit u,V position)=>V.DistanceSquared(u.At,position)<=14*14 && Ground.Visible(u.At,position);

    public Field? Stone(Unit u,int index=0)
    {
        foreach(var f in Fields)
            if(f.Kind==FieldKind.Rune && f.Owner==u.Id && f.Active(Now) && Reachable(u,f.A) && index--==0)return f;
        return null;
    }
    public int Stones(Unit u)=>Stone(u,1)!=null?2:Stone(u)!=null?1:0;
    public bool Pair(Unit u,out V a,out V b)
    {
        var first=Stone(u);
        var second=Stone(u,1);
        a=first?.A??u.At;b=second?.A??u.At;
        return first!=null && second!=null;
    }
    public Field? RiftStone(Unit u,V cursor)
    {
        Field? nearest=null;
        float range=1.93f*1.93f;
        foreach(var f in Fields)
        {
            if(f.Kind!=FieldKind.Rune || f.Owner!=u.Id || !f.Active(Now) || !Reachable(u,f.A))continue;
            float d=V.DistanceSquared(f.A,cursor);
            if(d>range)continue;
            nearest=f;range=d;
        }
        return nearest;
    }
    public V Etch(Unit u,V cursor)=>Ground.Path(u,u.At,Limit(u.At,cursor,StoneRange));

    public Loom Pattern(Unit u,Slot slot,V cursor,ActionStep step=ActionStep.First)
    {
        if(slot==Slot.R && step==ActionStep.Follow && Owned(u,FieldKind.Dome) is {} dome)
            return new(dome.A,dome.A,0);
        var left=Stone(u);var right=Stone(u,1);
        if(left!=null && right!=null)
        {
            if(slot!=Slot.E || step!=ActionStep.Follow)return new(left.A,right.A,2);
            V pivot=left.A;
            var ray=Normal(cursor-pivot,u.Face);
            var tip=pivot+ray*V.Distance(pivot,right.A);
            return new(pivot,Ground.Path(u,pivot,tip),2);
        }
        var end=Etch(u,cursor);
        if(left!=null)return new(left.A,end,1);
        if(slot==Slot.E)return new(u.At,end,0);
        if(u.Build.B==4)
        {
            V side=Side(Normal(cursor-u.At,u.Face))*2.35f;
            return new(Ground.Path(u,u.At,u.At-side),Ground.Path(u,u.At,u.At+side),0);
        }
        return new(end,end,0);
    }

    public static float ThreadWidth(int count)=>count==2?.88f:count==1?.8f:.71f;

    Skill LoomSkill(Unit u,Slot slot,ActionStep step,Skill spec)
    {
        if(step==ActionStep.Follow)
        {
            if(slot==Slot.Q)return new("Nachbild","Zweiter Schuss vom leuchtenden Stein. Hält Gegner auf dem Faden fest.",
                Shape.Ray,5,16,0,EchoRange,.52f,"Im rechten Winkel zum Stein ausweichen");
            if(slot==Slot.E)return spec with {Name="Drehung",Action="Den zweiten Stein einmal um den ersten schwenken. Die neue Linie trifft erneut.",Impact=10,Duration=20};
            if(slot==Slot.R)return new("Kuppelbruch","Schutz aufgeben. Die Kuppel entlädt die Kraft abgefangener Treffer.",
                Shape.Self,22,34,0,4.2f,4.2f,"Den Kern zerstören oder die Kuppel verlassen");
        }
        if(slot is Slot.E or Slot.R)
        {
            int n=Stones(u);
            if(slot==Slot.E)return spec with {Action=n switch
            {
                0=>"Vom Stab zum Ziel ziehen. Setzt dort einen Stein.",
                1=>"Schließt den Faden vom Stein bis zum Ziel. Setzt dort den zweiten Stein.",
                _=>"Verbindet beide Steine. Ein Nachbild hält Gegner auf dem Faden fest."
            },Width=ThreadWidth(n)};
            if(u.Build.C==4)return spec with {Name="Schutzkuppel",Action="Schützt unter der Kuppel. Erneut drücken, um sie über den Gegnern zu brechen."};
            if(u.Build.B==4)return spec with {Name="Gezeitenfront",Action="Die Welle zieht quer zum Faden in Zielrichtung und schiebt Gegner mit."};
            if(n==0)return spec with {Name="Sternfall",Action="Direkter Einschlag am Ziel. Steine verstärken den Zauber."};
            if(n==1)return spec with {Action="Trifft vom Stein bis zum Ziel. Ein zweiter Stein erhöht den Schaden."};
        }
        return spec;
    }

    Outcome CheckWeave(Unit u,Order cmd,ActionStep step,int tech)
    {
        if(step==ActionStep.Follow && cmd.Cast==Slot.Q)
        {
            if(Owned(u,FieldKind.Prism) is not {} p)return Outcome.NoTarget;
            if(!Reachable(u,p.A))return Outcome.Gap;
        }
        if(step==ActionStep.Follow && cmd.Cast==Slot.R &&
           (Owned(u,FieldKind.Dome) is not {} dome || dome.End<=Now+22))return Outcome.Expired;
        if(tech==5 && RiftStone(u,cmd.Aim)==null && V.DistanceSquared(u.At,RiftPoint(u,cmd.Aim))<.09f)
            return Outcome.Gap;
        return Outcome.Started;
    }

    public V RiftPoint(Unit u,V cursor)=>RiftStone(u,cursor)?.A??Ground.Path(u,u.At,Limit(u.At,cursor,3.2f));

    void StartIven(Unit u,Order cmd)
    {
        ref var a=ref u.Action;
        int tech=u.Build.Technique(a.Slot);
        if(a.Slot==Slot.W)
        {
            PayStone(u,Now);
            a.Goal=Etch(u,cmd.Aim);
        }
        if(a.Slot is Slot.E or Slot.R)
        {
            var loom=Pattern(u,a.Slot,cmd.Aim,a.Step);
            for(int i=0;i<loom.Stones;i++)Stone(u,i)!.CommittedAt=Now;
            a.Origin=a.To=loom.A;a.Goal=loom.B;a.Charge=loom.Stones;
            if(a.Slot==Slot.E && a.Step==ActionStep.Follow)u.AltEnd=0;
        }
        if(a.Slot==Slot.Q)
        {
            if(a.Step==ActionStep.Follow && Owned(u,FieldKind.Prism) is {} echo)
            {
                a.Origin=a.To=echo.A;
                a.Direction=Normal(cmd.Aim-echo.A,echo.Move);
                a.Goal=echo.A+a.Direction*EchoRange;
                a.Charge=echo.Power;
                echo.End=Now;
            }
            else a.Charge=Stones(u);
        }
        if(tech==5)
        {
            var pick=RiftStone(u,cmd.Aim);
            a.Target=pick?.Id??-1;
            a.Goal=pick?.A??Ground.Path(u,u.At,Limit(u.At,cmd.Aim,3.2f));
        }
    }

    Field Carve(Unit u,V at,int lifetime=RuneLife)
    {
        var oldest=Owned(u,FieldKind.Rune);
        if(oldest!=null && Owned(u,FieldKind.Rune,1) is {} newer)
        {
            // Keep the reachable stone if one was left behind in another clearing.
            if(!Reachable(u,newer.A) && Reachable(u,oldest.A))newer.End=Now;
            else oldest.End=Now;
        }
        u.AltEnd=0;
        var rune=Make(u,FieldKind.Rune,at,at,1.55f,lifetime);
        Emit(Spark.Carve,u,at,u.Face,rune.Id);
        return rune;
    }
}
