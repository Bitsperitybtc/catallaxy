#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static Trial SwordAt(float distance,Loadout? build=null)
    {
        var t=new Trial(Kind.Kael,build,distance);
        t.Victim.Stunned=1800;
        return t;
    }

    static void ReleaseHook()
    {
        int cases=0;
        foreach(float distance in new[]{3.5f,5.6f,7,9.4f})
        {
            var baseline=SwordAt(distance);
            baseline.Press(Slot.E);
            while(baseline.Sim.Now<38 && baseline.Hero.LinkEnd==0)baseline.Wait(1);
            int hit=baseline.Sim.Now;
            Test(baseline.Hero.Link==baseline.Victim.Id,"baseline chain");
            for(int lead=1;lead<=12;lead++)
            {
                if(hit-lead<2)continue;
                var t=SwordAt(distance);
                t.Press(Slot.E);t.Time(hit-lead);
                t.Press(Slot.E);
                var u=t.Hero;
                if(lead<=Battle.Buffer)Test(u.LastAttempt.Result==Outcome.Buffered,"early follow acknowledged");
                t.Time(hit+1);
                Test((u.Action is {Slot:Slot.E,Step:ActionStep.Follow})==(lead<=Battle.Buffer),
                    $"one input window before connection {distance}/{lead} at {hit} {u.LastAttempt}");
                Test(u.Queue==null,"no third hook");
                cases++;
            }
        }
        foreach(string variant in new[]{"miss","stop","parry","shooter stunned","victim dodges"})
        {
            var t=SwordAt(7);
            t.Press(Slot.E,variant=="miss"?-V.UnitX:V.UnitX);
            t.Time(17);t.Press(Slot.E);
            Test(t.Hero.Queue.HasValue,"hook was in flight");
            if(variant=="stop")t.Hero.Input=new(default,default,Edge:InputEdge.Stop);
            if(variant=="parry")t.Press(Slot.W);
            if(variant=="shooter stunned")t.Sim.Disable(t.Victim,t.Hero,5);
            if(variant=="victim dodges")t.Victim.Safe=45;
            t.Time(46);
            Test(t.Hero.Queue==null && t.Hero.At==default,"early hook is not guaranteed "+variant);
            if(variant=="miss")Test(t.Hero.LastAttempt.Result==Outcome.Expired,"explain missed hook");
        }
        for(int delay=1;delay<=13;delay++)
        {
            var t=SwordAt(7);var u=t.Hero;
            t.Press(Slot.E);t.Time(24);t.Press(Slot.E);
            t.Time(24+delay);
            t.Press(Slot.Q);
            t.Time(43);
            bool bonus=delay is >=3 and <=11;
            Test(bonus==(u.Action.Slot==Slot.Q && u.Action.Charge==100 && u.Action.Impact==43),
                $"rush timing {delay} {u.Action.Slot}/{u.Action.Charge}/{u.Action.Impact}");
            Test((t.Victim.Hp==2907)==bonus,"first sword contact after landing");
        }
        var stop=SwordAt(7,Loadout.Template(2));
        stop.Press(Slot.E);stop.Time(24);stop.Press(Slot.E);stop.Wait(3);stop.Press(Slot.Q);
        Test(stop.Hero.Queue!=null,"before brake");
        stop.Hero.Input=new(V.UnitY,default);
        stop.Wait(21);
        Test(stop.Hero.Queue==null && stop.Hero.At.X<4 && stop.Victim.Hp==2968,"braking cancels rush");
        var fake=SwordAt(2);
        fake.Hero.Input=new(default,V.UnitX,Slot.Q,Charge:100);fake.Wait(7);
        Test(fake.Hero.Action.Charge==0 && fake.Victim.Hp==3000,"orders cannot invent landing time");
        Console.WriteLine($"STEEL_HOOK ranges=4 early={cases} rush=13 interrupted=6");
    }

    static void Countershot()
    {
        foreach(bool catchKey in new[]{false,true})
        foreach(string target in new[]{"hit","miss","dodge","late","spent","other"})
        {
            var b=new Battle();
            var me=b.Spawn(Kind.Kael,1,default);
            var archer=b.Spawn(Kind.Liora,2,new(7,0));
            var other=b.Spawn(Kind.Iven,2,new(0,-6));
            var key=catchKey?Slot.F:Slot.W;
            int capture=0,reply=0,contact=0;
            for(int tick=1;tick<=210;tick++)
            {
                if(tick==1)archer.Input=new(default,me.At,Slot.Q);
                if(tick==15)me.Input=new(default,archer.At,key);
                if(tick==27 && target=="spent")me.Timers[(int)Slot.E]=210;
                if(tick==34 && target!="late")
                    me.Input=new(default,target=="miss"?V.UnitY:target=="other"?other.At:archer.At,key);
                if(tick==47 && target=="dodge")archer.Input=new(V.UnitY,archer.At+V.UnitY,Slot.Dodge);
                b.Advance();
                foreach(var f in b.Events)
                {
                    if(f.Spark==Spark.Capture)capture++;
                    if(f.Spark==Spark.Cast && f.Actor==me.Id)reply++;
                    if(f.Spark==Spark.Contact && f.Actor==me.Id)
                    {
                        Test(f.Slot==key && f.Target==(target=="other"?other.Id:archer.Id),"player chooses recipient");
                        contact++;
                    }
                }
                if(tick==24)
                    Test(b.Next(me,key)==ActionStep.Follow && me.ReturnKey==key && me.At==default && me.Stats.Damage==0,
                        $"armed, no imaginary sword swing {key}/{me.LastAttempt}");
                if(tick==63)
                {
                    Test((me.LinkEnd>tick)==(target is "hit" or "other"),"return uses chain cooldown "+target);
                    if(me.LinkEnd>tick)Test(me.Timers[(int)Slot.E]>tick+200,"hook spent after successful return");
                }
            }
            Test(capture==1 && me.Hp==me.MaxHp && b.Next(me,key)==ActionStep.First,"one catch and no instant return");
            Test(reply==(target=="late"?0:1) && contact==(target is "hit" or "spent" or "other"?1:0),
                $"physical blade {key}/{target} {reply}/{contact}");
        }
        var p=new Trial(Kind.Kael,range:4.6f);
        p.Press(Slot.W);p.Sim.Hit(p.Victim,p.Hero,52);
        Test(p.Hero.Action.Step==ActionStep.Counter && p.Hero.ReturnKey==Slot.None,"near edge keeps melee parry");
    }

    static void Lateral()
    {
        foreach(int sign in new[]{-1,1})
        foreach(int late in new[]{0,5,21,39,47,48,53})
        {
            var t=SwordAt(2);
            var u=t.Hero;
            t.Press(Slot.Q);t.Time(21);t.Press(Slot.Q);t.Time(31+late);
            Test(u.At.Y==0 && u.StepWindow==79,"without move stay on line");
            int lunge=0;
            for(int i=1;i<=10;i++)
            {
                u.Input=new(V.UnitY*sign,t.Victim.At);
                t.Wait(1);
                lunge+=t.Sim.Events.Count(e=>e.Spark==Spark.Crossstep);
            }
            Test((lunge==1)==(late<47) && lunge<2,"one step on command");
            Test((u.At.Y*sign>1.3f)==(late<47),"lateral window "+late);
        }
        var b=new Battle();
        var red=b.Spawn(Kind.Kael,1,new(-2,0));
        var blue=b.Spawn(Kind.Kael,1,new(2,0));
        var victim=b.Spawn(Kind.Trainer,2,default);
        victim.Stunned=300;
        for(int t=1;t<=32;t++)
        {
            if(t is 1 or 22){red.Input=new(default,default,Slot.Q);blue.Input=red.Input;}
            b.Advance();
            if(t==12)Test(b.Fields.Count(f=>f.Kind==FieldKind.Cutmark)==2,"one cut per owner");
        }
        Test(red.StepWindow>32 && blue.StepWindow>32 && red.Stats.Damage==140 && blue.Stats.Damage==140,
            "allied sword marks have independent owners");
    }
    static void Judgement()
    {
        foreach(string variant in new[]{"full","no extra","evade","slip","empty"})
        {
            var t=SwordAt(6);
            var u=t.Hero;var v=t.Victim;
            u.Gauge=100;t.Press(Slot.R);t.Time(9);
            Test(u.Empowered==489 && u.Seals==0 && t.Sim.Next(u,Slot.R)==ActionStep.Follow,"awaken");
            if(variant!="empty")
            {
                t.Time(19);t.Press(Slot.E);t.Time(41);
                Test(u.Seals==Battle.ChainSeal,"chain notch");
                t.Press(Slot.E);t.Time(46);t.Press(Slot.Q);t.Time(60);
                Test(u.Seals==(Battle.ChainSeal|Battle.BladeSeal),"landing also earns cut");
                if(variant!="no extra")
                {
                    t.Press(Slot.W);t.Sim.Hit(v,u,65);
                    Test(u.Seals==7 && Battle.Notches(u.Seals)==3,"guard when struck");
                }
            }
            t.Time(111);
            int before=v.Hp;
            t.Press(Slot.R);
            Test(u.Action.Slot==Slot.R && u.Action.Step==ActionStep.Follow && u.Action.Impact==138 &&
                u.Seals==0 && u.Empowered<=112 && t.Sim.Next(u,Slot.R)==ActionStep.First,"commit final cut");
            v.At=u.At+new V(6,variant=="evade"?Battle.VerdictWidth+.002f:Battle.VerdictWidth-.002f);
            float reserve=u.Gauge;
            t.Time(137);Test(v.Hp==before,"no early damage");
            t.Wait(1);
            int expected=variant switch {"evade"=>0,"no extra"=>168,"empty"=>102,_=>201};
            Test(v.Hp==before-expected,$"first judgment {variant} {before-v.Hp}");
            bool connected=variant!="evade";
            Test(!Battle.FreeFeet(u,140) && Battle.FreeFeet(u,141)==connected,"footwork requires a hit and three steps");
            Test(u.Action.End==138+(connected?Battle.JudgmentRecovery:21),"rebound or long recovery");
            if(variant=="slip")v.At+=V.UnitY*1.35f;
            t.Time(154);Test(v.Hp==before-expected,"second warning");
            t.Wait(2);
            Test(v.Hp==before-expected-(variant=="full"?94:0),"standing in the second rupture "+variant);
            Test(u.Gauge==reserve,"the finisher cannot fuel the next oath");
            t.Time(165);t.Press(Slot.R);
            Test(u.LastAttempt.Result==Outcome.Cooldown,"one final per blade");
        }
    }

    static void OpeningAfterJudgment()
    {
        foreach(bool contact in new[]{true,false})
        foreach(bool move in new[]{true,false})
        {
            var t=SwordAt(6);
            var u=t.Hero;var v=t.Victim;
            u.Gauge=100;t.Press(Slot.R);t.Time(55);
            // A selected target is not a contact. The authority must validate
            // the actual position and the cut before accepting the next input.
            t.Press(Slot.R,contact?v.At:new V(0,-6),v.Id);t.Time(82);
            Test((u.Action.Target==v.Id)==contact,"target is earned");
            int until=contact?90:103;
            if(move)
            {
                for(int tick=83;tick<=90;tick++)
                {
                    t.Press(Slot.None,v.At,v.Id,V.UnitY);
                    Test((u.At.Y>0)==(tick>=85 && contact),"actual movement after judgment");
                }
            }
            else
            {
                t.Time(84);
                t.Press(Slot.Q);
                Test(u.LastAttempt.Result==(contact?Outcome.Buffered:Outcome.Locked),"ready to cancel on connection");
                t.Time(90);
                Test((u.Action.Slot==Slot.Q)==contact,"buffered recovery fires");
            }
            if(!contact)
            {
                t.Time(until-1);t.Press(Slot.Q);
                Test(u.Action.Slot==Slot.Q && u.Action.Start==until,"miss recovers at full duration");
            }
        }
    }

    static void Warden()
    {
        var t=SwordAt(6,Loadout.Template(1));var u=t.Hero;
        t.Press(Slot.D);t.Wait(15);
        Test(t.Sim.Owned(u,FieldKind.Standard) is {A.X:0} && t.Sim.Next(u,Slot.D)==ActionStep.Follow,"place flag unassisted");
        for(int i=1;i<=53;i++){u.Input=new(V.UnitY,default);t.Wait(1);}
        Test(u.At.Y>4,"moved");
        t.Press(Slot.D);t.Wait(7);
        Test(u.At.Length()<.01f && t.Sim.Owned(u,FieldKind.Standard)==null && u.Timers[(int)Slot.D]>230,"one return");
        t.Time(90);t.Press(Slot.F);t.Wait(11);
        Test(u.Rooted>t.Sim.Now && u.Guard>t.Sim.Now,"braced");
        t.Press(Slot.F);t.Wait(1);
        Test(u.Guard<=t.Sim.Now && u.Rooted<=t.Sim.Now,"voluntary release");
        t=SwordAt(5,Loadout.Template(1));u=t.Hero;
        t.Press(Slot.D);t.Wait(15);u.At=new(10,0);t.Press(Slot.D);
        Test(u.LastAttempt.Result==Outcome.Gap && u.At.X==10,"too far to swap");
        t.Wait(244);
        Test(t.Sim.Next(u,Slot.D)==ActionStep.First,"flag expires");
    }

    static void SwordWire()
    {
        using var db=new Archive(":memory:");
        var world=new Realm(db);
        var p=world.Enter(Identity(),"Gerda",Kind.Kael);
        var u=p.Body;
        u.ReturnKey=Slot.W;u.ReturnEnd=150;u.Seals=6;u.StepWindow=11;u.StepUntil=81;u.StepAxis=new(1,0);
        var entry=Wire.Read(Wire.Public(world,world.Sim.Events).Concat(Wire.Private(p)).ToArray());
        var copy=entry.Me;
        Test(copy.Seals==u.Seals && copy.ReturnKey==u.ReturnKey && copy.ReturnEnd==150 && copy.StepWindow==11 &&
             copy.StepUntil==81 && copy.StepAxis==u.StepAxis,"steel wire");
        copy.Reset(default,1,false);
        Test(copy.Seals==0 && copy.ReturnKey==Slot.None && copy.ReturnEnd==0 && copy.StepWindow==0 && copy.StepUntil==0,"reset");
        var pad=new Controls(new()){Preview=true};
        var skill=world.Sim.Description(u,Slot.W,world.Sim.Next(u,Slot.W));
        var down=pad.Down(new("W"),V.UnitY*3,40,u.Kit!,u.Build,current:skill);
        Test(!down.Started && pad.Aiming==Slot.W && pad.Next(default,V.UnitX).Cast==Slot.None,"return can be aimed");
        pad.Up("W",V.UnitX*5,54);
        var order=pad.Next(default,V.UnitY);
        Test(order.Cast==Slot.W && order.Aim==V.UnitX*5,"release direction retained");
    }

    internal static void Steel()
    {
        int initial=checks;
        ReleaseHook();
        Countershot();
        Lateral();
        Judgement();
        OpeningAfterJudgment();
        Warden();
        SwordWire();
        Console.WriteLine($"STEEL_OK checks={checks-initial} counters=12 angles=14 ruptures=5");
    }
}
