#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static Trial Workshop(Loadout kit,V at=default,float distance=6)
    {
        var t=CompanionTrial(Kind.Tamo,kit,distance);
        t.Press(Slot.W,at==default?new(1.45f,0):at);t.Wait(27);
        return t;
    }
    static void TurretChecks()
    {
        int start=checks;
        for(int i=0;i<5;i++)
        {
            var t=CompanionTrial(Kind.Tamo,PathAt(0,i));
            var u=t.Hero;var v=t.Victim;
            t.Press(Slot.Q);t.Wait(30);
            Test((u.FlankId==v.Id && u.FlankEnd>t.Sim.Now)==(i>=1),"Ballistik A1");
            Observed(t.Hero,0,u.FlankId==v.Id && u.FlankEnd>t.Sim.Now);
            var close=t.Sim.Spawn(Kind.Kael,2,new(4.2f,1.3f));
            t.Press(Slot.W,new(1,0));t.Wait(29);
            var p=t.Sim.Follower(u)!;
            Test(p.Action.Slot==Slot.Basic && p.Action.Target==(i>=2?v.Id:close.Id),"Ballistik A2");
            Observed(t.Hero,1,p.Action.Target==v.Id);
            t.Press(Slot.E,new(1,2.1f));t.Wait(23);
            Test((p.Bearing.Y>.95f)==(i>=3) && p.At==new V(1,2.1f),"Ballistik A3");
            Observed(t.Hero,2,p.Bearing.Y>.95f);
            int hp=v.Hp;
            t.Press(Slot.R);t.Wait(50);
            Test((p.Duty==Duty.Cooling)==(i==4),"Ballistik A4");
            Observed(t.Hero,3,p.Duty==Duty.Cooling);
            if(i==4)
            {
                Test(v.Hp==hp-237,"manual contact");
                t.Sim.Hit(v,p,100);
                Test(p.Hp==p.MaxHp-150,"vent vulnerability");
                t.Press(Slot.Q);t.Wait(9);
                Test(u.LastAttempt.Result==Outcome.Overheat,"cannot fire Q");
            }
            t.Wait(127);
            Test(p.Duty==(i==4?Duty.Station:Duty.Cooling),"exhaustion after salvo");
        }
        for(int i=0;i<5;i++)
        {
            var t=Workshop(PathAt(1,i,2));
            var u=t.Hero;var v=t.Victim;var p=t.Sim.Follower(u)!;
            var rail=t.Sim.Owned(u,FieldKind.Cover);
            Test((rail!=null)==(i>=1),"Pionier B1");
            Observed(t.Hero,4,rail!=null);
            t.Press(Slot.E,new(1.8f,0));t.Wait(21);
            rail=t.Sim.Owned(u,FieldKind.Cover);
            Test((rail?.Move.X<0)==(i>=2),"Pionier B2");
            Observed(t.Hero,5,rail?.Move.X<0);
            t.Press(Slot.Q);t.Wait(28);
            var fuse=t.Sim.Owned(u,FieldKind.Charge);
            Test((fuse!=null)==(i>=3),"Pionier B3");
            Observed(t.Hero,6,fuse!=null);
            t.Press(Slot.R);t.Wait(37);
            rail=t.Sim.Owned(u,FieldKind.Cover);
            Test((rail?.Power==1)==(i==4),"Pionier B4");
            Observed(t.Hero,7,rail?.Power==1);
            if(i==4)
            {
                V center=(rail!.A+rail.B)*.5f;
                Test(t.Sim.Walk(v,center-V.UnitX,center+V.UnitX).X<center.X,"barrier stops approach");
                Test(t.Sim.Walk(u,center-V.UnitX,center+V.UnitX).X>center.X,"friendly can pass");
                foreach(float sign in new[]{1,-1})
                {
                    V gap=center+V.UnitY*sign*4;
                    Test(t.Sim.Walk(v,gap-V.UnitX,gap+V.UnitX).X>gap.X,"open sides");
                }
                t.Sim.Hit(v,p,999);
                Test(t.Sim.Walk(v,center-V.UnitX,center+V.UnitX).X>center.X,"destroying device opens wall");
            }
        }
        for(int i=0;i<5;i++)
        {
            var t=CompanionTrial(Kind.Tamo,PathAt(2,i,4));
            var u=t.Hero;var v=t.Victim;
            var ally=t.Sim.Spawn(Kind.Kael,1,new(2.89f,0));ally.Hp=510;
            t.Press(Slot.W,new(1,0));t.Wait(27);
            Test(ally.Hp==(i>=2?578:510),"Versorgung C2");
            Observed(t.Hero,9,ally.Hp==578);
            var p=t.Sim.Follower(u)!;
            u.Gauge=52;u.HeatRise=t.Sim.Now;
            t.Press(Slot.E,new(1.12f,0));t.Wait(25);
            Test(u.Supply==(i>=1?1:0) && (u.Gauge<36)==(i>=1),"Versorgung C1");
            Observed(t.Hero,8,u.Supply==1 && u.Gauge<36);
            int hp=v.Hp;
            t.Press(Slot.Q);t.Wait(28);
            Test((ally.Shield==82)==(i>=3) && v.Hp<hp,"Versorgung C3 passes through");
            Observed(t.Hero,10,ally.Shield==82);
            t.Press(Slot.R);t.Wait(32);
            Test((p.Duty==Duty.Resupply)==(i==4),"Versorgung C4");
            Observed(t.Hero,11,p.Duty==Duty.Resupply);
            if(i==4)
            {
                int before=ally.Hp,enemy=v.Hp;
                t.Wait(130);
                Test(ally.Hp==before+104 && v.Hp==enemy,"two pulses no attacks");
                t.Sim.Hit(v,p,999);t.Wait(95);
                Test(ally.Hp==before+104,"destroyed station stops healing");
            }
        }

        foreach(string variant in new[]{"links","getroffen","abgebrochen","rechts","zerstört"})
        {
            var t=Workshop(Loadout.Template(0));var p=t.Sim.Follower(t.Hero)!;
            t.Press(Slot.R);t.Wait(18);
            if(variant=="zerstört")t.Sim.Hit(t.Victim,p,500);
            if(variant=="abgebrochen")t.Sim.Disable(t.Victim,t.Hero,42);
            if(variant is "links" or "rechts")t.Victim.At+=V.UnitY*(variant=="links"?-1:1);
            t.Wait(47);
            Console.WriteLine($"GUN {variant,-13} HP loss={3000-t.Victim.Hp} heat={t.Hero.Gauge:0.0} state={p.Duty}");
            Test(t.Victim.Hp==variant switch {"getroffen"=>2763,"abgebrochen"=>2968,_=>3000} && (p.Duty==Duty.Cooling)==(variant is "getroffen" or "links" or "rechts"),"manual beam "+variant);
        }
        var a=Workshop(Loadout.Template(1),new V(1,7));
        a.Press(Slot.R);
        Test(a.Hero.LastAttempt.Result==Outcome.Gap && a.Sim.Owned(a.Hero,FieldKind.Cover)?.Power==0,"no barrier beside wall");
        a=CompanionTrial(Kind.Tamo,Loadout.Template(1));
        a.Sim.Ground=new Province{Arena=WarMode.Bridge};
        a.Hero.At=War.StartAt(WarMode.Bridge,War.West,1);
        a.Press(Slot.W,a.Hero.At+V.UnitX*4);a.Wait(31);
        Test(a.Sim.Follower(a.Hero)!=null,"device near spawn");
        a.Press(Slot.R);
        Test(a.Hero.LastAttempt.Result==Outcome.Gap,"no barricade around spawn");
        a=CompanionTrial(Kind.Tamo,Loadout.Template(1));
        a.Sim.Ground=new Province{Arena=WarMode.Duel};
        a.Hero.At=War.StartAt(WarMode.Duel,War.West,0);
        a.Press(Slot.W,a.Hero.At+V.UnitX*5);a.Wait(31);
        a.Press(Slot.R);a.Wait(40);
        Test(a.Sim.Owned(a.Hero,FieldKind.Cover)?.Power>0,"duel has no respawn, both wings open");
        a=CompanionTrial(Kind.Tamo,Loadout.Template(0));
        a.Press(Slot.R);
        Test(a.Hero.LastAttempt.Result==Outcome.MissingPet,"needs a device");
        a.Press(Slot.D);a.Wait(29);
        Test(a.Victim.Hp==2951 && a.Sim.Owned(a.Hero,FieldKind.Blast)?.Start>a.Sim.Now,"fuse");
        a.Wait(41);Test(a.Victim.Hp==2881,"delayed blast");
        a=Workshop(Loadout.Template(2));var turret=a.Sim.Follower(a.Hero)!;
        a.Press(Slot.E,a.Hero.At);a.Wait(22);
        Test(!turret.Alive && a.Hero.Timers[(int)Slot.W]-a.Sim.Now<30,"refund");
        a.Wait(25);a.Press(Slot.W,new(0,1.3f));a.Wait(28);
        Test(turret==a.Sim.Follower(a.Hero) && !Battle.InCone(turret,a.Victim.At),"reuse, outside cone");
        a.Hero.Gauge=92;a.Press(Slot.D);a.Wait(6);
        a.Hero.Input=new(V.UnitY,a.Hero.At);a.Wait(35);
        Test(a.Hero.Gauge>79 && a.Hero.Action.Ready,"interrupt cooling on movement");
        a.Wait(267);a.Press(Slot.D);a.Wait(39);
        Test(a.Hero.Gauge==0,"vent");
        a.Wait(468);
        Test(!turret.Alive && a.Sim.Actors.Count==3,"temporary machine");
        a=Workshop(Loadout.Template(2));
        turret=a.Sim.Follower(a.Hero)!;
        a.Press(Slot.F);
        var archer=a.Sim.Spawn(Kind.Iven,2,new(-4,0));
        a.Hero.At=new(1,-2);a.ThrowAt(archer,turret.At);a.Wait(30);
        Test(turret.Hp==turret.MaxHp && turret.Catch==0,"single use deflector");
        a=CompanionTrial(Kind.Tamo,Loadout.Template(1),2);
        a.Press(Slot.F);a.Wait(32);Test(a.Victim.At.X>4.2f,"steam");
        a=CompanionTrial(Kind.Tamo,Loadout.Template(1));
        var mate=a.Sim.Spawn(Kind.Kael,1,new(.12f,.1f));
        a.Press(Slot.D,new(4,0));a.Wait(24);
        var pad=a.Sim.PadAt(mate)!;
        Test(pad!=null && mate.At==new V(.12f,.1f),"explicit activation");
        a.Victim.At=mate.At;
        Test(!a.Sim.Plate(a.Victim,pad!.Id),"no enemy");
        mate.Rooted=a.Sim.Now+4;
        Test(!a.Sim.Plate(mate,pad.Id),"rooted");
        a.Wait(8);
        Test(!a.Sim.Plate(mate,pad.Id+1) && a.Sim.Plate(mate,pad.Id) && mate.Safe==0,"ally activates, no protection");
        a.Wait(27);Test(mate.At==pad.B,"arrive");
        mate.At=pad.A;
        Test(!a.Sim.Plate(mate,pad.Id) && a.Sim.Plate(a.Hero,pad.Id),"once per person");
        a=CompanionTrial(Kind.Tamo,Loadout.Template(1));
        a.Sim.Ground=new Province();a.Hero.At=new(33,8);
        a.Press(Slot.D,new(38,8));Test(a.Hero.LastAttempt.Result==Outcome.Gap,"do not cross through water");
        Console.WriteLine($"OK  {checks-start} Tamo checks");
    }
}
