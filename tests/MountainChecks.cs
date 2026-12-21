#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void MountainShots()
    {
        foreach(var k in new[]{Kind.Moth,Kind.Stag,Kind.Cairn,Kind.Ram,Kind.Matriarch})
        foreach(bool evade in new[]{false,true})
        {
            using var o=new Observation(k);
            int casts=0,hazards=0;V goal=default;
            for(int t=1;t<=o.Limit;t++)
            {
                o.Next(evade);
                if(o.Warned==t)goal=o.Subject.Action.Goal;
                if(t>o.Warned && o.Impact>=t && o.Warned>0)
                    Test(o.Subject.Action.Goal==goal,"unchanged warning");
                if(o.Subject.Action.Impact==t)casts++;
                hazards=Math.Max(hazards,o.World.Sim.Fields.Count);
            }
            Console.WriteLine($"{k,-11} avoid={evade,-5} cue={o.Warned,3} impact={o.Impact,3} loss={o.FirstLoss,4} HP={o.Me.Hp,4} foe={o.Subject.Hp,4} casts={casts} zones={hazards}");
            Test(o.Impact>o.Warned && o.Warned>0,"approach and wind-up");
            Test(evade?o.FirstLoss==0 || o.FirstLoss>o.Impact+15:o.FirstLoss==o.Impact,"match first damage to wind-up");
            if(k is Kind.Moth or Kind.Matriarch)Test(hazards==(k==Kind.Moth?1:3),"delayed effects");
        }
    }

    static void RockAndHorns()
    {
        foreach(bool blocked in new[]{true,false})
        {
            using var c=new Camp();
            V start=blocked?Observation.Nest(Kind.Stag):Province.OnRoad(284);
            var stag=c.World.PlaceBeast(Kind.Stag,start);
            var p=c.Add(Kind.Kael,start-V.UnitX*5.61f);
            stag.Target=p.Body.Id;
            c.Steps(1);
            int impact=stag.Action.Impact;
            V locked=stag.Action.Goal;
            Test(stag.Action.Charge==(blocked?1:0) && impact>0,"rock predicted");
            while(c.World.Time<impact)c.Act(p,move:c.World.Time>21?-V.UnitY:default);
            Test(V.Distance(stag.At,locked)<.02f && p.Body.Hp==p.Body.MaxHp,"dodged charge ends where warned");
            Test((stag.Stunned>impact)==blocked,"stagger requires rock");
            c.Steps(31);
            Test((stag.Action.Step==ActionStep.Follow)==!blocked,"second charge in open field");
            Console.WriteLine($"STAG rock={blocked} impact={impact} stun={stag.Stunned} next={stag.Action.Step}");
        }
        foreach(bool wall in new[]{true,false})
        {
            using var c=new Camp();
            V rock=Province.Outcrops[7];
            V start=wall?rock-V.UnitX*7.9f:Province.OnRoad(710);
            var ram=c.World.PlaceBeast(Kind.Ram,start);
            var p=c.Add(Kind.Kael,start+V.UnitX*5.57f);
            ram.Target=p.Body.Id;
            var at=p.Body.At;
            c.Steps(1);c.Steps(ram.Action.Impact-1);
            Test(p.Body.Hp<p.Body.MaxHp && V.Distance(at,p.Body.At)<.01f,"first contact no push");
            c.Steps(24);
            Test(ram.Action.Step==ActionStep.Follow,"second wind-up");
            var dir=ram.Action.Direction;
            c.Steps(ram.Action.Impact-c.World.Time);
            float push=V.Dot(p.Body.At-at,dir);
            Console.WriteLine($"RAM wall={wall} second push={push:0.00} m");
            Test(wall?push<2.6f:push>4,"back to rock limits displacement");
        }
    }

    static void WeatherAndArmour()
    {
        using var c=new Camp();
        var w=c.World;
        var guard=w.PlaceBeast(Kind.Cairn,Observation.Nest(Kind.Cairn));
        var player=c.Add(Kind.Kael,guard.At+V.UnitX*2.88f);
        var u=player.Body;
        guard.Target=u.Id;
        c.Steps();
        int life=guard.Hp;
        w.Sim.Hit(u,guard,100);
        int front=life-guard.Hp;
        u.At=guard.At-V.UnitX*2;
        life=guard.Hp;
        w.Sim.Hit(u,guard,100);
        int rear=life-guard.Hp;
        Test(front==25 && rear==150,"shield and glowing back");
        Console.WriteLine($"CAIRN normal=100 front={front} rear={rear}");
        using var tracker=new Camp();
        var moth=tracker.World.PlaceBeast(Kind.Moth,Observation.Nest(Kind.Moth));
        var key=Identity();
        var watcher=tracker.Add(Kind.Iven,moth.At+V.UnitX*8,key);
        tracker.Steps(71);
        Test(moth.Target<0 && moth.At.X-moth.Home.X>1,"lantern attraction");
        tracker.Steps(13320);
        var book=new Realm(tracker.Record).Enter(key,"Iven",Kind.Iven).Data.Bestiary[Kind.Moth];
        Test(book.Weathers==15,"all weathers persisted");
        var target=watcher.Body;
        target.At=moth.At+new V(3,0);
        tracker.Steps(43);
        var cloud=tracker.World.Sim.Fields.Single(f=>f.Kind==FieldKind.Pollen);
        var snap=Wire.Read(Wire.Public(tracker.World,tracker.World.Sim.Events).Concat(Wire.Private(watcher)).ToArray());
        var copy=snap.Sim.Fields.Single();
        Test(copy.Start==moth.Action.Impact && copy.Move==cloud.Move && copy.A==cloud.A,"shared wind drift");
        tracker.World.Sim.Disable(target,moth,45);
        tracker.Steps(1);
        Test(tracker.World.Sim.Fields.Count==0,"interrupted pollen");
        Console.WriteLine("MOTH lantern · four weather observations · shared wind drift · interruption");
    }

    public static void Mountain()
    {
        int initial=checks;
        MountainShots();RockAndHorns();WeatherAndArmour();
        Console.WriteLine($"OK  {checks-initial} high-country checks");
    }
}
