#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void PressPair(Kind kind,Loadout kit)
    {
        foreach(var slot in new[]{Slot.D,Slot.F})
        {
            var t=new Trial(kind,kit,5);
            var mate=t.Sim.Spawn(Kind.Kael,1,new V(1,3));
            mate.Partner=true;
            switch(kind)
            {
                case Kind.Fenna:
                    if(kit.Technique(slot)==3){t.Press(Slot.W,mate.At);t.Wait(22);}
                    break;
                case Kind.Tamo:
                    if(kit.Technique(slot) is 1 or 5){t.Press(Slot.W,new V(3,0));t.Wait(30);}
                    break;
                case Kind.Sera:
                    if(kit.Technique(slot)==4)
                    {
                        t.Press(Slot.E,new V(3,0));t.Wait(22);
                    }
                    break;
                case Kind.Iven:
                    t.Rune(new V(2,0));t.Rune(new V(6,0));
                    t.Press(Slot.E);t.Wait(25);
                    break;
            }
            if(kind==Kind.Nyra && kit.Technique(slot)==0)
            {
                t.Victim.At=new V(3,0);
                t.Press(slot,t.Victim.At,t.Victim.Id);
            }
            else t.Press(slot,mate.At,mate.Id);
            Test(t.Hero.LastAttempt.Result==Outcome.Started && t.Hero.Action.Slot==slot,$"execute {kind} {kit} {slot}");
            t.Wait(75);
            Test(t.Hero.Action.Ready && t.Hero.Timers[(int)slot]>t.Sim.Now,$"complete {kind} {kit} {slot}");
        }
    }

    static void Reproduce(Kind kind)
    {
        var room=new Practice(kind,Loadout.Template(0));
        var again=new Practice(kind,Loadout.Template(0));
        int bursts=0;
        for(int i=0;i<320;i++)
        {
            var cmd=room.Demonstrate();
            room.Step(cmd);again.Step(cmd);
            foreach(var e in room.Battle.Events)
                if(e.Spark==Spark.Burst && e.Actor==0 && e.Slot==Slot.R)bursts++;
            Test(room.Battle.Events.SequenceEqual(again.Battle.Events) && room.Me.At==again.Me.At &&
                room.Rival.Hp==again.Rival.Hp && room.Me.Action.Slot==again.Me.Action.Slot &&
                room.Battle.Fields.Count==again.Battle.Fields.Count,$"training replay {kind} frame {i}");
        }
        Test(bursts>0 && room.Rival.Hp<room.Rival.MaxHp,"signature contact");
    }

    static void Training()
    {
        int start=checks;
        var yard=new Practice(Kind.Fenna,Loadout.Template(0));
        int contact=0;
        for(int i=1;i<=360;i++)
        {
            yard.Step(default);
            if(contact==0 && yard.Me.InCombat(i))contact=i;
        }
        Console.WriteLine($"YARD first contact={contact} at rest, damage={yard.Rival.MaxHp-yard.Rival.Hp}");
        Test(contact==0 && yard.Rival.Hp==yard.Rival.MaxHp && yard.Battle.Follower(yard.Me)?.Target==-1,
            "the lynx waits until practice begins");
        yard.Step(new(default,yard.Rival.At,Slot.Q,Number:1,Selected:yard.Rival.Id));
        for(int i=0;i<100;i++)yard.Step(default);
        Test(yard.Me.InCombat(yard.Battle.Now) && yard.Battle.Follower(yard.Me)?.Target==yard.Rival.Id,
            "practice lynx joins the attack");
        for(int i=0;i<600;i++)yard.Step(default);
        Test(!yard.Me.InCombat(yard.Battle.Now) && yard.Battle.Follower(yard.Me)?.Target==-1,
            "idle practice returns to world actions");
        for(int i=0;i<Catalog.Available;i++)
        {
            Reproduce((Kind)i);
            for(byte a=0;a<6;a++)
            for(byte b=0;b<6;b++)
            if(a!=b)
            for(int branch=0;branch<3;branch++)
                PressPair((Kind)i,Loadout.Template(branch) with {First=a,Second=b});
        }
        Reaction[]? baseline=null;
        foreach(Layout layout in Enum.GetValues<Layout>())
        foreach(Profile profile in Enum.GetValues<Profile>())
        {
            var practice=new Practice(Kind.Kael,Loadout.Template(0),Exercise.Guard,341);
            var keys=new Keymap(profile,layout);
            var control=new Controls(keys);
            for(int i=0;i<3400 && practice.Results.Count<10;i++)
            {
                var soon=practice.Rival.Action;
                if(!soon.Ready && soon.Impact==practice.Battle.Now+6)
                {
                    if(practice.Results.Count%2==1)control.Open(Layer.Placement);
                    var key=keys.Keys[Button.W];
                    control.Down(key,practice.Rival.At,i,practice.Me.Kit!,practice.Me.Build);
                    control.Up(key.Code,practice.Rival.At,i);
                }
                practice.Step(control.Next(default,practice.Rival.At));
            }
            Test(practice.Results.Count==10 && practice.Results.All(r=>r.Success),"same timed response");
            Test(practice.Commands.All(c=>c.Started==c.Arrived),"no input delay");
            baseline??=practice.Results.ToArray();
            Test(practice.Results.SequenceEqual(baseline),"same timing and signals between layouts");
        }
        Console.WriteLine($"OK  {checks-start} training checks, both slot orders, signature repeats, identical 10-strike exercise on all 6 layouts");
    }
}
