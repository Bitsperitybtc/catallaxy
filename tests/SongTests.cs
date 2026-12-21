#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static Trial Cantor(float distance,Loadout? build=null)
    {
        var t=new Trial(Kind.Sera,build??new Loadout(0,0,0,0,1),distance);
        t.Victim.Stunned=2000;
        return t;
    }

    static void BeatWindow()
    {
        foreach(float side in new[]{-1f,1f})
        foreach(float edge in new[]{-.002f,0f,.002f})
        foreach(int delta in new[]{-1,0,1,14,15,47,48,62,63,95,96,110,111})
        {
            var t=Cantor(4);var u=t.Hero;var v=t.Victim;
            v.At=new(4,side*(Battle.BellWidth+edge));
            var friend=t.Sim.Spawn(Kind.Kael,1,new(2,0));
            t.Press(Slot.E,new(8,0));t.Time(48+delta);
            bool strong=delta>=0 && delta%48<15;
            int beat=Battle.BeatIn(u,t.Sim.Now+1);
            Test((beat==0)==strong && Battle.OnBeat(u,49+delta)==strong,"preview of a golden beat");
            Test(t.Sim.Next(u,Slot.E)==ActionStep.Follow,"recall window");
            t.Press(Slot.E,new(-2,6));
            Test(u.Action.Goal==new V(8,0) && u.Action.Origin==V.Zero && u.Action.Step==ActionStep.Follow,
                "position sets the return, not the mouse");
            Test(u.Action.Charge==(strong?2:delta<0?0:1),"three tempo states");
            t.Wait(12);
            Test(v.Hp==3000 && v.Rooted==0 && friend.Shield==0,"telegraph precedes contact");
            t.Wait(1);
            int raw=delta<0?58:84;
            Test(v.Hp==(edge>0?3000:3000-raw),"width of the bell's return");
            Test((v.Rooted==t.Sim.Now+34)==(strong && edge<=0),"only a precise return binds");
            Test(t.Sim.Events.Any(f=>f.Spark==Spark.PerfectReturn)==(strong && edge<=0),"root cue follows contact");
            Test(u.Quick>t.Sim.Now==strong && u.Shield==friend.Shield && u.Shield==(strong?69:44),"shield line and cadence");
            Test(t.Sim.Owned(u,FieldKind.Resonance)==null && t.Sim.Next(u,Slot.E)==ActionStep.First &&
                u.Timers[(int)Slot.E]==168,"spent, no extra reload");
        }
        foreach(string miss in new[]{"immune","step","late","blocked","wall","distance","expired"})
        {
            var t=Cantor(4);var u=t.Hero;var v=t.Victim;
            var gate=new Shutter();t.Sim.Ground=gate;
            t.Press(Slot.E,new(8,0));t.Time(51);
            if(miss=="expired")
            {
                t.Time(10+Battle.ReturnWindow);Test(t.Sim.Next(u,Slot.E)==ActionStep.First && t.Sim.SongCenter(u)==new V(8,0),"bell still anchors song");
                continue;
            }
            if(miss=="distance")u.At=new(-5.001f,0);
            gate.Closed=miss=="blocked";
            t.Press(Slot.E);
            if(miss is "blocked" or "distance")
            {
                Test(u.LastAttempt.Result==Outcome.Gap && t.Sim.Next(u,Slot.E)==ActionStep.Follow &&
                    t.Sim.SongCenter(u)==u.At,"unreachable anchor does not spend the return");
                continue;
            }
            if(miss=="step")v.Safe=80;
            if(miss=="immune")v.Immune=80;
            if(miss=="wall")gate.Closed=true;
            if(miss=="late")v.At+=V.UnitY*1.065f;
            t.Wait(13);
            Test(v.Hp==(miss=="immune"?2916:3000) && v.Rooted==0,"avoid or resist a return");
            Test((u.Shield==0)==(miss=="wall"),"closed gate stops both halves");
        }
    }

    static void Sunburst()
    {
        foreach(float side in new[]{-1f,1f})
        foreach(float edge in new[]{-.002f,0f,.002f})
        foreach(bool returning in new[]{false,true})
        {
            var t=Cantor(4);var u=t.Hero;
            var ally=t.Sim.Spawn(Kind.Kael,1,new(4,side*1.74f));ally.Hp=400;
            var flower=new V(4,side*(Battle.FlowerCenter+edge));
            t.Press(Slot.W,flower);t.Wait(13);
            Test(ally.Hp==493 && t.Victim.Hp==2962 && ally.Shield==0,"seed has value on its own");
            int blooms=0;
            t.Time(27);
            if(returning)
            {
                t.Press(Slot.E,new(8,0));t.Time(49);t.Press(Slot.E);
            }
            else t.Press(Slot.Q,new(8,0));
            for(;t.Sim.Now<92;)
            {
                t.Wait(1);
                foreach(var f in t.Sim.Events)
                {
                    if(f.Spark==Spark.Daybreak){blooms++;Test(f.Slot==Slot.W && f.At==flower,"owner and center");}
                    if(f.Spark==Spark.Contact && f.Amount==69)Test(f.Slot==Slot.W,"W owns flower damage");
                }
            }
            Test(blooms==(edge>0?0:1) && (ally.Shield==58)==(edge<=0),"center opens once and protects allies");
            Test(t.Victim.Hp==2962-(returning?58:86)-(edge<=0?69:0),"flower plus crossing note");
        }
        var c=Cantor(5,new(0,2,0,2,3));
        c.Press(Slot.F,new(0,1));c.Time(23);c.Press(Slot.W);c.Time(50);c.Press(Slot.Q);
        c.Time(61);
        Test(c.Sim.Shots.Count==2 && c.Sim.Shots.Count(s=>s.Child)==1,"echo projects second voice");
        int opened=0,consumed=0;
        while(c.Sim.Now<94)
        {
            c.Wait(1);
            opened+=c.Sim.Events.Count(f=>f.Spark==Spark.Daybreak);
            consumed+=c.Sim.Events.Count(f=>f.Spark==Spark.Harmony);
        }
        Test(opened==1 && consumed==1 && c.Victim.Hp==3000-38-69-86-48-62,"canon converges, one blossom, one harmony");
        Test(c.Sim.Owned(c.Hero,FieldKind.Echo)==null && c.Sim.Owned(c.Hero,FieldKind.Blossom)==null,"no phantom charges");
        c=Cantor(5);c.Press(Slot.W);c.Time(192);
        Test(c.Sim.Owned(c.Hero,FieldKind.Blossom)==null && c.Victim.Hp==2962,"no free late explosion");
    }
static void DirectChoir()
    {
        int cases=0;
        foreach(var kit in new[]{Loadout.Template(0),Loadout.Template(1),Loadout.Template(2),new Loadout(0,0,0,2,3)})
        foreach(int lead in new[]{8,9,10,16,24,25,30})
        foreach(float side in new[]{1f,-1f})
        {
            var t=Cantor(2.6f,kit);var u=t.Hero;var v=t.Victim;
            t.Press(Slot.R,V.Zero);
            int first=u.Action.Impact;int interval=kit.A==4?61:42;
            int n=kit.A==4?2:3;
            int count=0;
            bool strong=lead is >=9 and <=24;
            int raw=(kit.B==4?82:kit.A==4?62:45)+(strong?43:0);
            for(int i=0;i<n;i++)
            {
                int target=first+i*interval;
                t.Time(target-lead-1);
                Test(Battle.NextPulse(u,target-lead)==target && Battle.StrongCue(u,target-lead)==strong,"preview of conductor window");
                var cursor=new V((i%2==0?1:-1)*10*side,0);
                var center=t.Sim.ConductPoint(u,cursor);
                t.Press(Slot.R,cursor);
                bool late=lead<9;
                Test(u.LastAttempt.Result==(late?Outcome.BeatLate:Outcome.Started),"late command never replays next beat");
                Test(u.Action.Slot==Slot.R && u.Action.Start==1 && u.Timers[(int)Slot.R]==1041,"never pay twice");
                if(late)center=V.Zero;
                if(kit.C!=4 && !late)Test(MathF.Abs(center.X-(i%2==0?1.85f*side:0))<.0001f,"one shift per pulse");
                Test(u.Action.Goal==center,"chosen point held");
                t.Press(Slot.R,-cursor);
                Test(u.Action.Goal==center && u.LastAttempt.Result==(late?Outcome.BeatLate:Outcome.BeatSet),
                    "no stacking, no correction after lock");
                v.At=center+V.UnitX*2.35f;
                t.Time(target-1);
                Test(v.Hp==3000-raw*i,"one frame left to step aside");
                t.Wait(1);
                if(t.Sim.Events.Any(f=>f.Spark==Spark.Burst && f.Slot==Slot.R && f.At==center))count++;
                Test(t.Sim.Events.Any(f=>f.Spark==Spark.Anthem)==strong,"enhanced chime only when earned");
                Test(v.Hp==3000-raw*(i+1),"strength of chord");
            }
            t.Time(144);
            Test(count==n && t.Sim.Owned(u,FieldKind.Song)==null && Battle.NextPulse(u,144)==0,"last pulse exhausted");
            cases++;
        }
        foreach(bool cancel in new[]{false,true})
        {
            var t=Cantor(3);var u=t.Hero;
            t.Press(Slot.R,V.Zero);t.Time(62);t.Press(Slot.R,t.Victim.At);
            if(cancel)u.Input=new(default,u.At,Edge:InputEdge.Stop);
            else Test(t.Sim.Interrupt(t.Victim,u,28),"enemy interruption during refrain");
            t.Wait(1);
            Test(u.Action.Ready && t.Sim.Owned(u,FieldKind.Song)==null,"channel cut after the first beat");
            t.Time(144);
            Test(t.Victim.Hp==2955 && u.Timers[(int)Slot.R]==1041,"no free late pulse or refund");
        }
        Console.WriteLine($"CONDUCT_OK angles={cases} interrupted=2");
    }

    static void SongSteps()
    {
        foreach(bool cadence in new[]{true,false})
        {
            var t=Cantor(5,new(0,0,0,0,1));var u=t.Hero;
            t.Press(Slot.D);Test(u.Shield==32 && u.SnareGuard==61,"breath before incoming slow");
            t.Time(13);t.Press(Slot.F);t.Time(cadence?24:38);
            t.Press(Slot.Q,move:V.UnitY);
            Test(u.Action.Charge==(cadence?2:1),"upbeat opens a short accent");
            for(int i=0;i<10;i++){u.Input=new(V.UnitY,u.At);t.Wait(1);}
            var s=t.Sim.Shots.Single();
            Test(u.At.Y>.74f && Battle.LineDistance(t.Victim.At,s.At,s.At+24*s.Velocity)<.001f,
                "move while singing through reserved point");
        }
        foreach(bool slide in new[]{true,false})
        {
            var t=Cantor(2,new(0,0,1,4,5));var u=t.Hero;
            u.Hp=500;t.Press(Slot.E,new(0,7));t.Time(25);t.Press(Slot.F);t.Time(48);
            t.Press(Slot.D,slide?new(0,6):new(0,-6));t.Wait(15);
            Test((u.At.Y>4)==slide && (u.Shield==55)==slide,"long step must land on the trail");
            Test(u.Hp==(slide?556:500) && (t.Victim.At.X>3)==slide,"departing refrain heals and repels only on exit");
            t.Time(218);Test(t.Victim.Hp==2949 && u.Hp==(slide?556:586),"one release only");
        }
        var c=Cantor(5,new(0,0,0,2,3));
        c.Press(Slot.D);c.Wait(7);
        Test(c.Victim.Hp==2961,"voice break still hits if there is no cast");
    }

    static void ChoirParry()
    {
        foreach(bool reverse in new[]{false,true})
        {
            var sim=new Battle();
            var u=sim.Spawn(Kind.Sera,1,default,Loadout.Template(0));
            var first=sim.Spawn(reverse?Kind.Iven:Kind.Kael,2,new(3,0),new(0,0,0,0,1));
            var other=sim.Spawn(reverse?Kind.Kael:Kind.Iven,2,new(3,1.35f),new(0,0,0,0,1));
            var guard=reverse?other:first;
            var victim=reverse?first:other;
            u.Input=new(default,new(3,.675f),Slot.E,Number:1);
            while(sim.Now<9)sim.Advance();
            guard.Input=new(default,u.At,Slot.W,Number:10);
            sim.Advance();
            Test(u.Stunned>sim.Now && u.Action.Ready && guard.Stats.Parries==1,"Kael parried the opening bell");
            Test(sim.Events.Any(f=>f.Actor==u.Id && f.Spark==Spark.Burst && f.Slot==Slot.E),"bell still sounds after a counter");
            Test(sim.Events.Any(f=>f.Actor==u.Id && f.Target==victim.Id && f.Spark==Spark.Contact && f.Slot==Slot.E),
                "the second contact retains its source");
            Test(sim.Owned(u,FieldKind.Resonance)?.Source==Slot.E && u.AltEnd==sim.Now+Battle.ReturnWindow,
                "same recall window despite stagger");
        }
    }

    static void ChoirContest()
    {
        foreach(bool arena in new[]{true,false})
        {
            var sim=new Battle();
            int team=arena?War.West:1;
            var u=sim.Spawn(Kind.Sera,team,default,new(0,0,0,0,1));
            var ally=sim.Spawn(Kind.Kael,team,new(1.63f,0));
            var foe=sim.Spawn(Kind.Iven,arena?War.East:2,new(.8f,1.56f));
            u.Hp=ally.Hp=294;
            u.Input=new(default,new(.8f,.55f),Slot.W,Number:1);
            while(sim.Now<14)sim.Advance();
            Test(foe.MaxHp-foe.Hp==(arena?19:38),"contest flower and wild flower");
            Test(u.Hp-294==(arena?37:93),"own healing when singing");
            Test(ally.Hp-294==(arena?60:93),"partner hearing the same note");
            while(sim.Now<27)sim.Advance();
            u.Input=new(default,new(8,0),Slot.Q,Number:2);
            while(sim.Now<51)sim.Advance();
            Test(u.Shield==(arena?29:58) && ally.Shield==58,"only the caster's own flower ward is smaller in contest");
            sim.Protect(ally,ally,63,90);
            Test(ally.Shield==63,"partner retains own barrier");
        }
    }

    static void ChoirWire()
    {
        using var db=new Archive(":memory:");
        var world=new Realm(db);
        var p=world.Enter(Identity(),"Esche",Kind.Sera);var u=p.Body;
        u.DirectedBeat=u.StrongBeat=51;u.QuietUntil=71;u.BeatEnd=200;u.SongBeat=3;
        u.Action=new(){Slot=Slot.R,Start=15,Impact=51,End=157,Goal=u.At+V.UnitY};
        world.Sim.Fields.Add(new(){Kind=FieldKind.Blossom,Owner=u.Id,Source=Slot.W,End=178,A=u.At,B=u.At});
        var frame=Wire.Read(Wire.Public(world,world.Sim.Events).Concat(Wire.Private(p)).ToArray());
        var copy=frame.Me;
        Test(copy.DirectedBeat==51 && copy.StrongBeat==51 && copy.SongBeat==3 &&
            copy.Action.Goal==u.Action.Goal && !Battle.Conductible(copy,29),"conductor survives network snapshot");
        Test(frame.Sim.Owned(copy,FieldKind.Blossom)?.End==178 && Battle.OnBeat(copy,71),"flower, rhythm on client");
        copy.Reset(default,1,false);
        Test(copy.DirectedBeat==0 && copy.StrongBeat==0 && Battle.BeatIn(copy,71)==-1,"training reset");
    }

    internal static void SongTests()
    {
        int initial=checks;
        BeatWindow();Sunburst();DirectChoir();SongSteps();ChoirWire();ChoirParry();ChoirContest();
        Console.WriteLine($"SONG_OK checks={checks-initial}");
    }
}
