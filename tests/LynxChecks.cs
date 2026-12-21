#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static Trial CompanionTrial(Kind kind,Loadout spec,float distance=6)
    {
        var t=new Trial(kind,spec,distance);
        t.Victim.NextThink=int.MaxValue;
        t.Wait(1);
        return t;
    }
    public static void Retinue(){LynxChecks();TurretChecks();}
    static void LynxChecks()
    {
        int start=checks;
        for(int i=0;i<5;i++)
        {
            var t=CompanionTrial(Kind.Fenna,PathAt(0,i));
            var u=t.Hero;var prey=t.Victim;var cat=t.Sim.Follower(u)!;
            t.Press(Slot.Q);t.Wait(30);
            Test((u.FlankId==prey.Id && u.FlankEnd>t.Sim.Now)==(i>=1),"Rudel A1");
            Observed(t.Hero,0,u.FlankId==prey.Id && u.FlankEnd>t.Sim.Now);
            t.Press(Slot.W,prey.At,prey.Id);
            t.Wait(21);
            Test((cat.At.Y>1.49f)==(i>=2),$"Rudel A2 angle {i} {cat.At}");
            Observed(t.Hero,1,cat.At.Y>1.49f);
            t.Press(Slot.E);t.Wait(47);
            Test(u.Shield==65 && (u.ChainStep==2)==(i>=3),"Rudel A3 "+i);
            int gauge=(int)u.Gauge;
            t.Sim.Hit(u,prey,2);
            Test((u.Gauge==gauge+24)==(i>=3),"Rudel A3 alternation "+i);
            Observed(t.Hero,2,u.Gauge==gauge+24);
            t.Press(Slot.R,prey.At);
            Test(cat.Action.Slot==Slot.R && cat.Action.Impact-u.Action.Impact==(i==4?18:0),"Rudel A4 timeline");
            Observed(t.Hero,3,cat.Action.Impact-u.Action.Impact==18);
            int hp=prey.Hp;
            t.Wait(33);int cut=hp-prey.Hp;
            Test(cut==(i==4?99:142)+gauge+(i>=3?(i==4?12:24):0),$"Rudel A4 damage {cut}");
            t.Wait(18);Test(prey.Hp<hp-139,"two hits");
        }
        for(int i=0;i<=4;i++)
        {
            var t=CompanionTrial(Kind.Fenna,PathAt(1,i,2),5);
            var u=t.Hero;var v=t.Victim;var cat=t.Sim.Follower(u)!;
            v.Invisible=1000;
            t.Press(Slot.W,v.At);t.Wait(22);
            Test((v.Revealed>t.Sim.Now)==(i>=1),"Fährte B1");
            Observed(t.Hero,4,v.Revealed>t.Sim.Now);
            t.Press(Slot.D);t.Wait(25);
            Test(!t.Sim.Fields.Any(f=>f.Kind==FieldKind.Footprints),"stationary target leaves no print");
            var runner=t.Sim.Spawn(Kind.Kael,2,new(-4,-2));
            for(int j=0;j<25;j++){runner.Input=new(V.UnitY,default);t.Wait(1);}
            var print=t.Sim.Fields.First(f=>f.Kind==FieldKind.Footprints);
            Test(print.Target<0 && (print.Move.Y>.99f)==(i>=2),"Fährte B2");
            Observed(t.Hero,5,print.Move.Y>.99f);
            v.Invisible=0;t.Press(Slot.Q);t.Wait(30);
            Test((t.Sim.Owned(u,FieldKind.Scent)?.Target==v.Id)==(i>=3),"Fährte B3");
            Observed(t.Hero,6,t.Sim.Owned(u,FieldKind.Scent)?.Target==v.Id);
            cat.At=new(2,0);
            t.Press(Slot.R,v.At);t.Wait(36);
            Test((cat.Duty==Duty.Scout)==(i==4),"Fährte B4");
            Observed(t.Hero,7,cat.Duty==Duty.Scout);
            if(i==4)
            {
                var shade=t.Sim.Spawn(Kind.Nyra,2,new(9.68f,3.8f));shade.Invisible=999;
                int hp=v.Hp;
                t.Wait(120);
                Test(v.Hp==hp && shade.Revealed>t.Sim.Now && cat.Action.Ready,"Scout reveals and does not attack");
                t.Press(Slot.E);
                Test(u.LastAttempt.Result==Outcome.Locked,"scouting commitment");
            }
        }
        for(int i=0;i<=4;i++)
        {
            var t=CompanionTrial(Kind.Fenna,PathAt(2,i,4),8);
            var u=t.Hero;var v=t.Victim;var cat=t.Sim.Follower(u)!;
            t.Press(Slot.E);t.Wait(20);
            bool lost=t.Sim.Hit(v,u,86);
            Test(lost==(i==0),"Hain C1");
            Observed(t.Hero,8,!lost);
            t.Sim.Hit(v,u,90);
            Test(u.Hp==u.MaxHp-(i==0?111:25),"intercept exactly once");
            t.Press(Slot.W,new(-2,3));t.Wait(44);
            Test((cat.Duty==Duty.Watch)==(i>=2),"Hain C2");
            Observed(t.Hero,9,cat.Duty==Duty.Watch);
            cat.Hp=140;
            t.Sim.Hit(u,v,1);t.Sim.Hit(cat,v,1);
            Test(u.Gauge==24 && cat.Hp==(i>=3?177:140),"Hain C3");
            Observed(t.Hero,10,cat.Hp==177);
            t.Press(Slot.R,new(-1,1));t.Wait(91);
            Test((cat.Duty==Duty.Shelter && u.Shield>0)==(i>=4),"Hain C4");
            Observed(t.Hero,11,cat.Duty==Duty.Shelter && u.Shield>0);
            if(i==4)
            {
                v.At=cat.At+V.UnitX;
                var hp=v.Hp;t.Wait(88);
                Test(v.Hp==hp && cat.Action.Ready && u.ShieldEnd>t.Sim.Now,"ward does not chase");
            }
        }
        foreach(string variant in new[]{"beide","früh","spät","raus","vertrieben","unterbrochen"})
        {
            var t=CompanionTrial(Kind.Fenna,Loadout.Template(0));
            var u=t.Hero;var v=t.Victim;var cat=t.Sim.Follower(u)!;
            cat.At=new(5,5);u.Gauge=62;
            t.Press(Slot.R,v.At);t.Wait(14);
            Test(u.At==default && cat.At==new V(5,5),"warning precedes approach");
            if(variant=="vertrieben")t.Sim.Hit(v,cat,999);
            if(variant=="unterbrochen")t.Sim.Disable(v,u,45);
            var aim=v.At;
            if(variant is "spät" or "raus")v.At=new(-5,-5);
            t.Wait(19);
            int damage=3000-v.Hp;
            if(variant=="früh")v.At=new(-5,-5);
            if(variant=="spät")v.At=aim;
            t.Wait(18);
            int extra=3000-v.Hp-damage;
            Console.WriteLine($"LYNX {variant,-13} 33={damage} 51={extra} summoned={cat.Alive}");
            Test(damage==(variant is "spät" or "raus" or "unterbrochen"?0:130),"first warning "+variant);
            Test(extra==(variant is "früh" or "raus" or "vertrieben"?0:124),"second warning "+variant);
        }
        // A real dodge avoids the first pass, the second is a separately aimed hazard.
        foreach(int when in new[]{24,42})
        {
            var t=CompanionTrial(Kind.Fenna,Loadout.Template(0));
            t.Victim.Hidden=true;
            var target=t.Sim.Spawn(Kind.Kael,2,new(6,0));
            var cat=t.Sim.Follower(t.Hero)!;cat.At=new(6,5);
            t.Press(Slot.R,target.At);
            t.Wait(when-1);target.Input=new(V.UnitY,target.At+V.UnitY,Slot.Dodge);t.Wait(1);
            Test(target.Action.Slot==Slot.Dodge,"ordinary evasive input "+when);
            t.Wait(51-when);
            Console.WriteLine($"DODGE   tick={when} loss={target.MaxHp-target.Hp} final={target.At}");
            Test(target.MaxHp-target.Hp==(when==24?93:99),"real dodge chooses first or second hazard");
        }
        var a=CompanionTrial(Kind.Fenna,Loadout.Template(0),3);
        var pet=a.Sim.Follower(a.Hero)!;
        a.Sim.Hit(a.Victim,pet,345);
        Test(a.Victim.Stats.Kills==0 && !pet.Alive && a.Hero.Recall==a.Sim.Now+435,"banishment");
        a.Press(Slot.W);Test(a.Hero.LastAttempt.Result==Outcome.MissingPet,"no command while banished");
        a.Wait(433);Test(!pet.Alive,"no early return");
        a.Wait(1);Test(a.Sim.Actors.Count==3 && a.Sim.Follower(a.Hero)==pet && pet.Hp==pet.MaxHp,"same slot on return");
        a.Hero.At=new(-11,-7);pet.At=new(11,7);a.Wait(1);
        Test(V.Distance(a.Hero.At,pet.At)<.8f && pet.Action.Ready,"follow crossing");
        a.Sim.Hit(pet,a.Victim,9999);
        Test(a.Hero.Stats.Kills==1 && a.Hero.Stats.Damage==3000,"kill and credit");
        a=CompanionTrial(Kind.Fenna,Loadout.Template(0),4);
        a.Press(Slot.Q);a.Wait(26);a.Press(Slot.F);a.Wait(11);
        Test(a.Victim.Rooted>a.Sim.Now && a.Hero.FlankEnd==0,"Fangstoß spends Q mark");
        a=CompanionTrial(Kind.Fenna,Loadout.Template(1),5);
        a.Press(Slot.F);
        Test(a.Hero.LastAttempt.Result==Outcome.Gap && a.Hero.Timers[(int)Slot.F]==0,"no teleport without brush");
        a.Press(Slot.W);a.Wait(24);a.Press(Slot.F);a.Wait(15);
        Test(a.Hero.At.X>3.32f,"leap from brush to brush");
        a=CompanionTrial(Kind.Fenna,Loadout.Template(2));
        a.Press(Slot.F,default(V));a.Wait(17);
        a.Hero.Slow=a.Sim.Now+70;
        Test(a.Hero.Pace(a.Sim.Now)>.9f*a.Hero.Speed,"refuge softens slow");
        foreach(var type in new[]{Kind.Fenna,Kind.Tamo})
        {
            a=CompanionTrial(type,Loadout.Template(0),4);a.Sim.Adventure=true;
            if(type==Kind.Tamo)a.Press(Slot.W,new(1,0));
            a.Wait(180);Test(a.Victim.Hp==3000 && a.Victim.Target<0,"do not initiate a neutral pull "+type);
            a.Press(Slot.Q);a.Wait(100);pet=a.Sim.Follower(a.Hero)!;
            Test(pet.Stats.Damage>0,"follow explicit attack "+type);
            a.Sim.Purge(a.Hero);
            Test(!pet.Alive && a.Sim.Fields.Count==0 && !a.Sim.Shots.Any(),"purge at transition");
        }
        Console.WriteLine($"OK  {checks-start} Fenna checks");
    }
}
