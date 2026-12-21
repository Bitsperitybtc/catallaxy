#nullable enable
using System;
using System.IO;
using System.Numerics;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    public static void Rivals()
    {
        int initial=checks;int slow=0,fast=100;
        // Hold one enemy out of view, change its order, cooldowns and position.
        // Another scene has no enemy at all. No difference until perception has caught up.
        for(int i=0;i<48;i++)
        {
            var a=new Battle();var b=new Battle();
            var hero=(Kind)(i%8);
            var me=a.Spawn(hero,11,V.Zero);var copy=b.Spawn(hero,11,V.Zero);
            var u=a.Spawn(Kind.Nyra,12,new(4,0));u.Invisible=500;
            var style=(Approach)((i/8)%2);
            var eyes=new Rival(3100+i,style);var other=new Rival(3100+i,style);
            slow=Math.Max(slow,eyes.Reaction);fast=Math.Min(fast,eyes.Reaction);
            for(int t=0;t<45;t++)
            {
                if(t==19)u.Invisible=0;
                u.Timers[1]=t+131;u.Input=new(V.UnitX,V.Zero);
                u.At=new(3.8f+t*.05f,0);
                var cmd=eyes.Next(a,me);var control=other.Next(b,copy);
                if(t<19+eyes.Reaction)Test(cmd==control && eyes.LastTarget<0 && eyes.FirstRecognition<0,"hidden information");
                me.Input=cmd;copy.Input=control;a.Advance();b.Advance();
            }
            Test(eyes.FirstRecognition>=19+eyes.Reaction && eyes.FirstRecognition<=21+eyes.Reaction,"reaction");
        }
        Test(fast==9 && slow==18,"range of visual delays");
        // A visible hostile strip calls for a lateral exit. Its nearer end
        // is far away and the middle is close. An allied strip is safe.
        for(int i=0;i<32;i++)
        {
            var a=new Battle();var b=new Battle();
            var me=a.Spawn(Kind.Tamo,11,V.Zero);var copy=b.Spawn(Kind.Tamo,11,V.Zero);
            var foe=a.Spawn(Kind.Iven,12,new(7,0));b.Spawn(Kind.Iven,12,new(7,0));
            float y=i%2==0?1.52f:-1.52f;
            Field Strip(int owner)=>new(){Owner=owner,Kind=FieldKind.Strand,End=72,Radius=.47f,
                A=new(-6,y),B=new(6,y),Id=4,Power=52,Source=Slot.E};
            a.Fields.Add(Strip(foe.Id));b.Fields.Add(Strip(copy.Id));
            var eyes=new Rival(555+i,Approach.Read);var other=new Rival(555+i,Approach.Read);
            bool arrived=false;
            for(int t=0;t<=20;t++)
            {
                var cmd=eyes.Next(a,me);var control=other.Next(b,copy);
                if(t<eyes.Reaction)Test(cmd==control,"no advance knowledge of a new field");
                if(cmd.Cast==Slot.Dodge)
                {
                    Test(t>=eyes.Reaction && t<=eyes.Reaction+2 && cmd.Move.Y*y<0,"leave the danger after reaction time");
                    Test(control.Cast!=Slot.Dodge,"an allied line is safe");arrived=true;break;
                }
                me.Input=cmd;copy.Input=control;a.Advance();b.Advance();
            }
            Test(arrived,"sees the middle of the visible strip");
        }
        var sim=new Battle();
        var archer=sim.Spawn(Kind.Liora,11,V.Zero);
        sim.Spawn(Kind.Orren,12,new(8,0));
        archer.Input=new(default,new(8,0),Slot.Q);
        bool landing=false;
        for(int t=0;t<30;t++)
        {
            if(t==12)archer.Input=new(default,new(0,-6),Slot.W);
            sim.Advance();
            foreach(var e in sim.Events)
                if(e.Spark==Spark.Contact)landing=e.Slot==Slot.Q && archer.Action.Slot==Slot.W;
        }
        Test(landing,"arrow retains release skill during next windup");
        var duel=new TrialDuel(new(Kind.Iven,Loadout.Template(2),Approach.Read,14),
            new(Kind.Nyra,Loadout.Template(1),Approach.Press,47),true);
        while(!duel.Over)duel.Step();
        var replay=new TrialDuel(duel.Tape!);
        while(!replay.Over)replay.Step();
        Test(duel.State==replay.State && duel.Sim.Now>30 && duel.Tape!.Changes.Count>15,"replay");
        var tape=duel.Tape!;
        tape.Samples[0]=tape.Samples[0] with{West=-1};
        var tampered=new TrialDuel(tape);bool caught=false;
        try{while(!tampered.Over)tampered.Step();}
        catch(InvalidDataException){caught=true;}
        Test(caught,"detect divergence");
        Console.WriteLine($"OK  {checks-initial} sense, delay, source and playback checks. Delay {fast}..{slow} ticks.");
    }
}
