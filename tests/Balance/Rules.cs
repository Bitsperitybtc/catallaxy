#nullable enable
using System;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void FreezeOut()
    {
        foreach(var monster in new[]{Kind.Willow,Kind.Matriarch,Kind.Founder,Kind.Whale})
        {
            using var store=new Archive(":memory:");
            var world=new Realm(store);
            var me=world.Enter(Identity(),"Ina",Kind.Kael);
            var at=Province.OnRoad(219);
            me.Body.At=at;me.Data.Sharpened=me.Data.BrewUntil=36000;
            var target=world.Sim.Spawn(monster,2,at+new V(11,0));
            target.Passive=true;target.Contact=world.Time;
            world.Submit(me,new(new(default,default,Number:1),new(Verb.Service,Index:0)));
            world.Step();
            Test(world.BossNear(me.Body) && me.Casting==null && !me.Body.Split &&
                 me.Body.TravelBoost==1,"no forging or food against "+monster);
            me.Data.Sharpened=0;me.Data.VeilUntil=36000;
            world.Step();
            Test(me.Body.Stride==1 && me.Body.NoticeScale==1,"no veil in "+monster);
        }
    }

    public static void Competition()
    {
        int initial=checks;
        FreezeOut();
        foreach(var mode in new[]{WarMode.Bridge,WarMode.Siege,WarMode.Duel})
        {
            int TestStrike(int targets,bool protectedFriend=false)
            {
                var sim=new Battle(new Province{Arena=mode});
                var n=sim.Spawn(Kind.Nyra,War.West,War.Center,new(2,1,4,0,4));
                var point=War.Center+V.UnitX*3;
                var first=sim.Spawn(Kind.Iven,War.East,point);
                Unit? second=null;
                if(targets>=2)
                {
                    second=sim.Spawn(Kind.Iven,War.East,point+V.UnitY*.7f);
                    if(protectedFriend)second.Safe=180;
                }
                n.Input=new(default,point,Slot.R);
                for(int tick=0;tick<36;tick++)sim.Advance();
                int actual=first.MaxHp-first.Hp;
                Test(actual>0,"Sabotage landed "+mode);
                if(second!=null)Test(second.MaxHp-second.Hp==(protectedFriend?0:actual),"landing order "+mode);
                return actual;
            }
            int solo=TestStrike(1);
            Test(solo>=137 && solo==TestStrike(2,true) && TestStrike(2)<=90,"split applies only to actual group "+mode);
        }
        foreach(var mode in new[]{WarMode.Duel,WarMode.Bridge,WarMode.Siege})
        {
            var b=new Battle(new Province{Arena=mode});
            var nyra=b.Spawn(Kind.Nyra,War.West,War.Center,new(2,1,4,0,3));
            var enemy=b.Spawn(Kind.Orren,War.East,War.Center+V.UnitX*2.2f);
            nyra.Input=new(default,enemy.At,Slot.D,Selected:enemy.Id);
            b.Advance();
            Test(nyra.Action.Slot==Slot.D && nyra.Timers[(int)Slot.F]==109 && nyra.Timers[(int)Slot.Dodge]==0,"partial shared recovery "+mode);
            for(int t=0;t<27;t++)b.Advance();
            nyra.Input=new(default,War.Center,Slot.F);
            b.Advance();
            Test(nyra.LastAttempt.Result==Outcome.Cooldown,"second leap too soon");
            while(b.Now<108)b.Advance();
            nyra.Input=new(default,War.Center,Slot.F);
            b.Advance();
            Test(nyra.LastAttempt.Result==Outcome.Started && nyra.Timers[(int)Slot.D]>=217,"both orders");
            int chain=0,safe=0,max=0;
            for(int t=0;t<2100;t++)
            {
                b.Disable(nyra,enemy,55);b.Advance();
                if(enemy.Stunned>b.Now){chain++;max=Math.Max(max,chain);}
                else {chain=0;safe++;}
            }
            Test(max<=55 && safe>950,"forced chain cannot repeat indefinitely");
            foreach(var kind in new[]{Kind.Kael,Kind.Iven,Kind.Liora,Kind.Sera,Kind.Nyra,Kind.Orren,Kind.Fenna,Kind.Tamo})
            {
                var sim=new Battle(new Province{Arena=mode});
                var x=sim.Spawn(kind,War.West,War.Center);var y=sim.Spawn(kind,War.East,War.Center+V.UnitX);
                sim.Hit(x,y,100);sim.Hit(y,x,100);
                Test(x.Hp==y.Hp && x.Hp<x.MaxHp,"same map rule on both sides");
            }
        }
        foreach(var mode in new[]{WarMode.Bridge,WarMode.Siege,WarMode.Duel})
        {
            var sim=new Battle(new Province{Arena=mode},5000){ContestStart=1400};
            var healer=sim.Spawn(Kind.Sera,War.West,War.Center);
            healer.Hp=350;
            const int value=100;
            Test(sim.Heal(healer,healer,100)==value,"aged heal on "+mode);
            sim.Protect(healer,healer,100,60);
            Test(healer.Shield==value,"aged shield on "+mode);
        }
        bool played=false;
        for(int i=1;i<=16 && !played;i++)
        {
            var bout=new TrialDuel(new(Kind.Tamo,new(4,2,1,2,4),Approach.Read,201*i),
                new(Kind.Fenna,Loadout.Template(2),Approach.Press,201*i+1),true);
            while(!bout.Over)bout.Step();
            if(!bout.Tape!.Changes.Exists(x=>x.Plate>0))continue;
            var copy=new TrialDuel(bout.Tape);
            while(!copy.Over)copy.Step();
            played=copy.State==bout.State;
        }
        Test(played,"explicit take-off survives playback");
        Console.WriteLine($"OK  {checks-initial} competitive checks. Both sides, leaps, pressure, aid locks, use key.");
    }
}
