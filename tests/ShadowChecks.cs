#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void ShadowTests()
    {
        int start=checks;
        for(int i=0;i<=4;i++)
        {
            var t=new Trial(Kind.Nyra,PathAt(0,i));
            var u=t.Hero;var v=t.Victim;
            v.NextThink=int.MaxValue; // Keep a fixed bearing for the front/back comparison.
            t.Press(Slot.Basic);t.Wait(19);
            Test((u.FlankEnd>0)==(i>=1),"A1 mark");
            Observed(t.Hero,0,u.FlankEnd>0);
            Test((t.Sim.Owned(u,FieldKind.Scent)!=null)==(i>=3),"A3 prints");
            Observed(t.Hero,2,t.Sim.Owned(u,FieldKind.Scent)!=null);
            int hp=v.Hp;
            t.Press(Slot.Q);t.Wait(10);
            Test(hp-v.Hp==(i>=2?132:88),"A2 double");
            Observed(t.Hero,1,hp-v.Hp==132);
            Test(u.Gauge==0,"no flat gain");
            t.Wait(12);u.At=new(3.84f,0);t.Press(Slot.Basic);t.Wait(12);
            Test(u.Gauge==44 && (u.FlankEnd>t.Sim.Now)==(i==1),$"angle matters {i} focus {u.Gauge} ends {u.FlankEnd} last {u.Bearing} v {v.Face} {v.At} u {u.At} t={t.Sim.Now} hp={v.Hp}");
            t.Wait(16);
            v.Hp=1150;var other=t.Sim.Spawn(Kind.Kael,2,v.At+new V(0,1.26f));
            t.Press(Slot.R);t.Wait(31);
            Test(t.Hero.Gauge==0 && (v.Hp<935 && other.Hp==other.MaxHp)==(i==4),"A4 single target "+i);
            Observed(t.Hero,3,v.Hp<935 && other.Hp==other.MaxHp);
            t=new(Kind.Nyra,PathAt(0,i));
            t.Press(Slot.R);t.Victim.At=new(4.5f,0);t.Wait(31);
            Test(t.Victim.Hp==3000 && (t.Hero.Timers[(int)Slot.E]>t.Sim.Now)==(i==4),"A4 cost");
        }
        for(int i=0;i<=4;i++)
        {
            var t=new Trial(Kind.Nyra,PathAt(1,i),4);
            var u=t.Hero;
            u.Input=new(V.UnitY,default);t.Wait(1);
            t.Press(Slot.W,new(4,1));t.Wait(16);
            var shade=t.Sim.Shadow(u,new(4,1))!;
            Test((shade.A.Y>1.3f)==(i>=1),"B1 echo course");
            Observed(t.Hero,4,shade.A.Y>1.3f);
            t.Press(Slot.W,new(0,-4));t.Wait(16);
            Test((t.Sim.Owned(u,FieldKind.Shadow,1)!=null)==(i>=4),"B4 second");
            Observed(t.Hero,7,t.Sim.Owned(u,FieldKind.Shadow,1)!=null);
            if(i==4)
            {
                Test(t.Sim.Owned(u,FieldKind.Shadow,1)!.End==shade.End,"B4 shared deadline");
                u.At=new(-4.2f,0);
                t.Press(Slot.E,shade.A);
                Test(u.LastAttempt.Result==Outcome.NoTarget,"B4 reduced reach");
                u.At=default;
            }
            t.Press(Slot.E,shade.A);t.Wait(4);t.Press(Slot.E,shade.A);t.Wait(17);
            Test((u.At.X<1)==(i>=2),"B2 feint "+i);
            Observed(t.Hero,5,u.At.X<1);
            var attacker=t.Sim.Spawn(Kind.Kael,2,shade.A+new V(1.7f,0));
            attacker.Input=new(default,shade.A,Slot.Basic);t.Wait(11);
            Test(shade.End<t.Sim.Now && (attacker.Revealed>t.Sim.Now)==(i>=3),"B3 reveal");
            Observed(t.Hero,6,attacker.Revealed>t.Sim.Now);
        }
        for(int i=0;i<=4;i++)
        {
            var t=new Trial(Kind.Nyra,PathAt(2,i));
            var u=t.Hero;var v=t.Victim;
            var trap=new Field{Kind=FieldKind.Trap,Owner=v.Id,A=new(2,1.4f),B=new(2,1.4f),End=666,Radius=.4f};
            t.Sim.Fields.Add(trap);
            t.Press(Slot.Q);t.Wait(22);
            Test((v.Slow>t.Sim.Now)==(i>=1),"C1 near trap");
            Observed(t.Hero,8,v.Slow>t.Sim.Now);
            t.Press(Slot.W,new(4,1));t.Wait(16);
            Test((trap.Exposed>t.Sim.Now)==(i>=2),"C2 expose");
            Observed(t.Hero,9,trap.Exposed>t.Sim.Now);
            t.Press(Slot.E,new(4,1));t.Wait(22);
            Test(v.Blind==0,"C3 delayed");
            t.Wait(18);
            Test((v.Blind>t.Sim.Now && !t.Sim.Sight(v,u))==(i>=3),"C3 reduced sight");
            Observed(t.Hero,10,v.Blind>t.Sim.Now && !t.Sim.Sight(v,u));
            t.Press(Slot.R,v.At,v.Id);t.Wait(30);
            Test((trap.Silenced>t.Sim.Now)==(i==4),"C4 disable");
            Observed(t.Hero,11,trap.Silenced>t.Sim.Now);
        }
        var a=new Trial(Kind.Nyra);
        a.Press(Slot.D);a.Wait(26);Test(a.Hero.At.X>a.Victim.At.X && a.Victim.Hp<3000,"switch sides");
        a.Press(Slot.F);a.Wait(14);Test(a.Victim.Injured>0,"wound");
        Test(a.Sim.Heal(a.Victim,a.Victim,40)==20 && a.Sim.Heal(a.Victim,a.Victim,40)==40,"one heal");
        a=new(Kind.Nyra,Loadout.Template(1),5);
        a.Press(Slot.D,new(2.4f,0));a.Wait(29);
        Test(!a.Sim.Sight(a.Hero,a.Victim) && !a.Sim.Sight(a.Victim,a.Hero),"mutual smoke");
        a.Press(Slot.R);Test(a.Hero.LastAttempt.Result==Outcome.NoTarget,"smoke denies lock");
        a.Hero.Input=new(V.UnitX,default);a.Wait(1);a.Press(Slot.F,new(-3.2f,0));a.Wait(27);
        Test(a.Sim.Owned(a.Hero,FieldKind.Mirage)!.A.X>1 && a.Hero.At.X<-3,"copied retreat");
        a.Wait(150);
        Test(a.Sim.Sight(a.Hero,a.Victim) && a.Sim.Owned(a.Hero,FieldKind.Mirage)==null,"smoke clears");
        a=new(Kind.Nyra,Loadout.Template(2),5);
        var ward=new Field{Kind=FieldKind.Ward,Owner=a.Victim.Id,A=new(2,0),B=new(2,0),End=150,Radius=.7f};
        a.Sim.Fields.Add(ward);
        a.Press(Slot.D,new(2,0));a.Wait(22);Test(!ward.Active(a.Sim.Now) && ward.Silenced>120,"interrupt");
        a.Press(Slot.F,new(3,0));a.Wait(25);
        var next=a.Sim.Spawn(Kind.Kael,2,new(3,.4f));a.Victim.At=new(3,0);a.Wait(4);
        Test(a.Victim.Slow>0 && a.Victim.Revealed>0 && next.Slow==0,"one warning");
        a.Wait(86);Test(ward.Active(a.Sim.Now),"temporary");
        Console.WriteLine($"OK  {checks-start} Nyra checks");
    }
}
