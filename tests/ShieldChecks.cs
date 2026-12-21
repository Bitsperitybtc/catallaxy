#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static Loadout PathAt(int path,int count,int technique=0)
        =>new Loadout(0,0,0,(byte)technique,(byte)(technique+1)).Spend(path,count);
    static void ShieldTests()
    {
        int start=checks;
        for(int i=0;i<=4;i++)
        {
            var t=new Trial(Kind.Orren,PathAt(0,i));
            var u=t.Hero;var v=t.Victim;
            var ally=t.Sim.Spawn(Kind.Kael,1,new(-2.2f,.25f));
            var shot=t.Sim.Spawn(Kind.Iven,2,new(5,0));
            t.Press(Slot.W);t.ThrowAt(shot,u.At);t.Wait(27);
            Test((u.Hp==u.MaxHp)==(i>=1),"Bollwerk A1 intercept "+i);
            Observed(t.Hero,0,u.Hp==u.MaxHp);
            Test(!t.Sim.Shots.Any(),"shot removed");
            t.Sim.Hit(v,ally,100);
            Test(ally.Hp==ally.MaxHp-(i>=2?50:100),"A2 cone");
            Observed(t.Hero,1,ally.Hp==ally.MaxHp-50);
            Test((u.NoPush>t.Sim.Now)==(i>=3),"A3 benefit");
            Observed(t.Hero,2,u.NoPush>t.Sim.Now);
            u.Input=new(-V.UnitX,V.UnitX);t.Wait(1);
            Test((-u.At.X>.07f)==(i>=3),"A3 movement");
            t.Wait(17);
            t.Press(Slot.R);t.Wait(25);
            var wall=t.Sim.Fields.Where(f=>f.Kind==FieldKind.Wall).OrderBy(f=>f.Power).ToList();
            Test(wall.Count==5 && wall.Count(f=>f.Active(t.Sim.Now))==1,"one opening");
            int hp=u.Hp;
            Test(!t.Sim.Hit(shot,u,71) && u.Hp==hp && wall[2].Health==101,"wall catches");
            Test(!Battle.Crosses(wall[2],new(5,1.08f),new(0,1.08f)) &&
                !Battle.Crosses(wall[3],new(5,1.08f),new(0,1.08f)),"gap");
            Test(!Battle.Crosses(wall[2],u.At,shot.At),"rear cannot catch");
            t.Wait(10);Test(wall.All(f=>f.Active(t.Sim.Now)),"unfolded");
            var old=wall[2].A;t.Wait(14);u.Input=new(V.UnitX,V.UnitX);t.Wait(1);
            Test((old!=wall[2].A)==(i==4) && (u.Pace(t.Sim.Now)<4)==(i==4),"A4 pace and formation");
            Observed(t.Hero,3,old!=wall[2].A && u.Pace(t.Sim.Now)<4);
            t.Wait(216);Test(t.Sim.Owned(u,FieldKind.Wall)==null,"lifetime");
        }
        for(int i=0;i<=4;i++)
        {
            var t=new Trial(Kind.Orren,PathAt(1,i),2.2f);
            var u=t.Hero;var v=t.Victim;
            t.Press(Slot.Basic);t.Wait(28);Test(u.FlankId==v.Id,"pre-mark");
            t.Press(Slot.Q);t.Wait(13);
            Test((v.At.X>4)==(i>=1),"B1 displacement");
            Observed(t.Hero,4,v.At.X>4);
            t=new(Kind.Orren,PathAt(1,i),3.7f);
            t.Press(Slot.E,new(6.6f,0));t.Wait(23);
            Test((t.Hero.At.X<3.7f && t.Victim.Hp<3000)==(i>=2),"B2 stop "+i);
            Observed(t.Hero,5,t.Hero.At.X<3.7f && t.Victim.Hp<3000);
            t=new(Kind.Orren,PathAt(1,i));
            t.Hero.At=new(9,0);t.Victim.At=new(11.87f,0);
            t.Press(Slot.Basic);t.Wait(29);t.Press(Slot.Q);t.Wait(12);
            Test((t.Victim.Stunned>t.Sim.Now+8)==(i>=3),"B3 wall stun");
            Observed(t.Hero,6,t.Victim.Stunned>t.Sim.Now+8);
            t=new(Kind.Orren,PathAt(1,i),4);
            var ward=new Field{Owner=t.Victim.Id,Kind=FieldKind.Dome,A=new(3,0),B=new(3,0),End=500,Radius=2};
            t.Sim.Fields.Add(ward);
            t.Sim.Protect(t.Victim,t.Victim,200,111);
            t.Press(Slot.R);t.Wait(33);
            Test((ward.End<60 && t.Victim.Shield==0 && t.Victim.Hp<3000)==(i==4),"B4 breach");
            Observed(t.Hero,7,ward.End<60 && t.Victim.Shield==0 && t.Victim.Hp<3000);
            Test(t.Sim.Owned(t.Hero,FieldKind.Wall)==null==(i==4),"B4 trade");
        }
        for(int i=0;i<=4;i++)
        {
            var t=new Trial(Kind.Orren,PathAt(2,i));
            var u=t.Hero;var v=t.Victim;
            var ally=t.Sim.Spawn(Kind.Kael,1,new(1.7f,1.72f));
            t.Press(Slot.W,ally.At,ally.Id);
            Test((u.LinkEnd>0 && u.Link==ally.Id)==(i>=1),"C1 link");
            Observed(t.Hero,8,u.LinkEnd>0 && u.Link==ally.Id);
            t.Sim.Hit(v,ally,100);
            Test((u.Hp==u.MaxHp-40 && ally.Hp==ally.MaxHp-60)==(i>=4),"C4 share");
            Observed(t.Hero,11,u.Hp==u.MaxHp-40 && ally.Hp==ally.MaxHp-60);
            t.Wait(43);t.Press(Slot.Q);t.Wait(13);
            Test((v.At.Y<-1)==(i>=3),"C3 peel");
            Observed(t.Hero,10,v.At.Y<-1);
            t.Wait(14);v.At=new(-5,0);
            t.Press(Slot.E,ally.At,ally.Id);ally.At=new(0,5.1f);t.Wait(21);
            Test((u.At.Y>3.1f)==(i>=2),"C2 moving partner");
            Observed(t.Hero,9,u.At.Y>3.1f);
            ally.At=new(0,-8);t.Wait(1);
            Test(u.LinkEnd<=t.Sim.Now,"distance snaps");
        }
        var a=new Trial(Kind.Orren);
        a.Press(Slot.D);Test(!a.Sim.Push(a.Victim,a.Hero,-V.UnitX),"earth anchor");a.Wait(14);
        a.Victim.Action=new(){Slot=Slot.Q,Step=ActionStep.Lunge,Start=15,Impact=21,End=31,Direction=-V.UnitX,
            Origin=a.Victim.At,To=a.Victim.At,Goal=a.Hero.At};
        a.Press(Slot.F);a.Wait(1);
        Test(a.Victim.Stunned>a.Sim.Now && a.Hero.Stats.Parries==1,"edge");
        a=new(Kind.Orren,Loadout.Template(1));a.Press(Slot.D);a.Wait(16);
        Test(a.Victim.At.X>4,"scatter");a.Wait(12);a.Press(Slot.F);a.Wait(28);
        Test(a.Victim.Rooted>a.Sim.Now,"spear root");
        a=new(Kind.Orren,Loadout.Template(2));var mate=a.Sim.Spawn(Kind.Kael,1,new(3,1.1f));
        a.Press(Slot.D,new(6,0));a.Wait(12);
        Test(mate.Shield==0,"shield before crossing");
        for(int i=0;i<5;i++){mate.Input=new(-V.UnitY,default);a.Wait(1);}
        Test(mate.Shield==94,"crossing shield");a.Sim.Disable(a.Victim,mate,100,true);
        a.Press(Slot.F,mate.At,mate.Id);Test(mate.Rooted<=a.Sim.Now,"free partner");
        Console.WriteLine($"OK  {checks-start} Orren checks");
    }
}
