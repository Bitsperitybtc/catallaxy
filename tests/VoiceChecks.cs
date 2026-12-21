#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static Loadout Branching(byte a,byte b,byte c,byte first=0,byte second=1)=>new(a,b,c,first,second);
    static void DrawTicks(Trial t,int n,V motion=default)
    {
        for(int i=0;i<n;i++)
        {
            t.Hero.Input=new(motion,t.Victim.At,Drawing:true);
            t.Sim.Advance();
        }
    }

    static void LioraChecks()
    {
        // The local timer must not buy an immediate full draw.
        var t=new Trial(Kind.Liora,Branching(0,0,0),4);
        t.Hero.Input=new(default,new(8,0),Slot.Q,Charge:120);t.Sim.Advance();
        Test(t.Hero.Action.Charge==0,"charge is authoritative");
        t.Wait(17);
        Test(t.Victim.Hp==2930,"snap shot");
        var over=new Trial(Kind.Liora,Branching(1,0,0),4);
        DrawTicks(over,58);over.Press(Slot.Q);over.Wait(19);
        Test(over.Victim.Slow==0 && over.Victim.Hp<2930,"late release loses precision");
        var move=new Trial(Kind.Liora,Branching(0,0,0));
        for(int i=0;i<20;i++){move.Hero.Input=new(V.UnitY,default);move.Sim.Advance();}
        var gap=move.Hero.At.Y;
        DrawTicks(move,20,V.UnitY);
        Test(gap>2 && move.Hero.At.Y-gap<gap*.5f && move.Hero.Gauge>55,"tension and movement");
        for(byte k=0;k<=4;k++)
        {
            t=new(Kind.Liora,Branching(k,0,0),4);
            var rear=t.Sim.Spawn(Kind.Iven,2,new(6,0));
            DrawTicks(t,42);
            t.Press(Slot.Q);
            Test(t.Hero.Action.Charge==100,"full draw");
            t.Wait(25);
            Test(rear.Hp<rear.MaxHp && t.Victim.Hp==2839,"charged pass-through");
            Test((t.Victim.Slow>0)==(k>=1),"slow A1");
            Test((t.Victim.MarkEnd>0)==(k>=2),"mark A2");
            rear.Invisible=t.Sim.Now+190;
            Test(!t.Sim.Sight(t.Hero,rear),"hidden before revealing");
            t.Wait(1);
            Test(t.Sim.Sight(t.Hero,rear)==(k>=3),"cover A3");
            int hp=rear.Hp;
            t.Press(Slot.R);
            Test(t.Hero.Action.Impact-t.Sim.Now==(k==4?69:51),"long windup A4");
            t.Wait(80);
            Test((rear.Hp<hp)==(k==4),"long pass-through A4");
        }

        t=new(Kind.Liora,Branching(0,1,0),5);
        t.Press(Slot.W);t.Wait(30);
        Test(t.Victim.Rooted==0,"trap shows before armed");
        t.Wait(1);
        Test(t.Victim.Revealed>t.Sim.Now && t.Victim.Rooted>t.Sim.Now,"signal B1");
        t=new(Kind.Liora,Branching(0,2,0),6);t.Hero.Gauge=66;t.Press(Slot.E,new(1,2));
        Test(t.Sim.Owned(t.Hero,FieldKind.Footprints)!=null && t.Hero.Gauge==0,"false trail B2");
        t=new(Kind.Liora,Branching(0,3,0),5.87f);t.Press(Slot.W,new(4,0));t.Wait(34);
        t.Press(Slot.Q,new(9,0));t.Wait(16);
        Test(t.Victim.Rooted>t.Sim.Now,"remote spring B3");
        t=new(Kind.Liora,Branching(0,4,0),5);t.Press(Slot.W,new(5,3));t.Wait(24);t.Press(Slot.W,new(5,-3));
        t.Wait(26);Test(t.Sim.Owned(t.Hero,FieldKind.Tripwire)!=null && t.Victim.Rooted==0,"visible tripwire");
        t.Wait(2);Test(t.Victim.Rooted>t.Sim.Now && t.Hero.Timers[2]>t.Sim.Now && t.Hero.AltEnd==0,"linked B4");
        t=new(Kind.Liora,Branching(0,0,2),5);t.Hero.Gauge=66;t.Press(Slot.E,new(0,1));t.Wait(16);
        Test(t.Hero.Gauge==66,"keep C1");t.Press(Slot.Q);t.Wait(5);
        t.Hero.Input=new(V.UnitY,default);t.Wait(1);
        Test(t.Hero.At.Y>1.5f,"stride C2");
        t=new(Kind.Liora,Branching(0,0,3),3.7f);
        t.Hero.Input=new(V.UnitX,default);t.Wait(1);
        t.Hero.Input=new(-V.UnitX,default);t.Wait(1);
        t.Press(Slot.Q);int until=t.Hero.Action.End;t.Wait(14);
        Test(t.Hero.Action.End<until && t.Hero.Turn==0,"turn C3");
        t=new(Kind.Liora,Branching(0,0,4),4);
        var far=t.Sim.Spawn(Kind.Kael,2,new(6,0));
        var north=t.Sim.Spawn(Kind.Sera,2,new(0,-4));
        t.Press(Slot.Q);t.Wait(16);t.Press(Slot.Q,north.At);t.Wait(16);t.Press(Slot.Q);t.Wait(16);
        Test(north.Hp<north.MaxHp && t.Victim.Hp==2874 && far.Hp==far.MaxHp && t.Hero.Timers[1]>t.Sim.Now+80,"mobile triple C4");

        t=new(Kind.Liora,Branching(0,0,0),4);
        t.Victim.Invisible=100;t.Press(Slot.D);
        Test(t.Sim.Owned(t.Hero,FieldKind.Sightline)!=null && !t.Sim.Sight(t.Hero,t.Victim),"wind vane is not vision");
        t.Wait(12);
        var singer=t.Sim.Spawn(Kind.Sera,2,new(4,2));
        singer.Input=new(default,default,Slot.R);
        t.Press(Slot.F,singer.At);t.Wait(15);
        Test(singer.Stunned>t.Sim.Now && singer.Action.Ready,"needle interrupts");
        t=new(Kind.Liora,Branching(0,0,0,2,3),4);t.Press(Slot.D);t.Wait(5);
        Test(t.Sim.Events.Any(x=>x.Spark==Spark.Step),"bait");
        t.Wait(14);t.Victim.Invisible=999;t.Press(Slot.F);t.Wait(13);
        Test(t.Sim.Sight(t.Hero,t.Victim),"fan reveal");
        t=new(Kind.Liora,Branching(0,0,0,4,5),3);
        var ranger=t.Sim.Spawn(Kind.Iven,2,new(-2,0));
        ranger.Input=new(default,V.UnitX,Attack:true);t.Wait(9);
        t.Press(Slot.D,new(2,0));t.Wait(14);
        Test(t.Hero.Hp==t.Hero.MaxHp && t.Hero.At.X>1,"slide under high shot");
        float before=t.Victim.At.X;t.Press(Slot.F);t.Wait(15);
        Test(t.Victim.At.X>before+2,"shove");
    }
static void SeraChecks()
    {
        for(byte k=0;k<=4;k++)
        {
            var c=new Trial(Kind.Sera,Branching(k,0,0),5);
            var mate=c.Sim.Spawn(Kind.Kael,1,new V(0,2));mate.Hp=500;
            c.Press(Slot.W,new V(0,1));c.Wait(13);
            Test(mate.Hp==593 && c.Victim.Hp==3000,"W heal excludes enemies");
            Test((c.Hero.Shield>0)==(k>=2),"overheal A2");
            c.Wait(69);Test(mate.Hp==(k==0?593:632),"healing echo A1");
            var d=new Trial(Kind.Sera,Branching(k,0,0),6);
            var other=d.Sim.Spawn(Kind.Kael,1,new V(4,0));other.Hp=500;
            d.Press(Slot.W,new V(0,0));d.Wait(33);d.Press(Slot.E,other.At);d.Wait(56);
            Test(other.Hp==(k>=3?539:500),"moved echo A3");
            d.Press(Slot.R);int n=0,first=-1;
            for(int i=1;i<=145;i++)
            {
                d.Wait(1);
                if(d.Sim.Events.Any(x=>x.Spark==Spark.Burst && x.Slot==Slot.R))
                {if(first<0)first=i;n++;}
            }
            Test(n==(k==4?2:3) && first==(k==4?63:36),"delayed rescue A4");
            Test(other.Hp+other.Stats.Received==500+(k>=3?39:0)+(k==4?368:285) && d.Hero.Stats.Healing>=246,$"ring pulse heals at resonance {k} hp={other.Hp} heal={d.Hero.Stats.Healing} taken={other.Stats.Received}");
        }
        var t=new Trial(Kind.Sera,Branching(0,2,0),6);
        t.Press(Slot.Q);t.Wait(30);
        Test(t.Victim.Hp==2914 && t.Sim.Owned(t.Hero,FieldKind.Mistune)!=null,"mistune B1");
        t.Wait(42);t.Press(Slot.Q);t.Wait(30);
        Test(t.Victim.Hp==2740 && t.Sim.Owned(t.Hero,FieldKind.Mistune)==null,"cadence and burst B2");
        t=new(Kind.Sera,Branching(0,3,0),2);
        var next=t.Sim.Spawn(Kind.Iven,2,new V(1,6));
        t.Press(Slot.Q);t.Wait(28);t.Press(Slot.E,next.At);t.Wait(10);
        Test(t.Sim.Owned(t.Hero,FieldKind.Mistune)?.Target==next.Id,"transfer B3");
        t=new(Kind.Sera,Branching(0,4,0),6);
        var rival=t.Sim.Spawn(Kind.Sera,2,new V(1,0));t.Hero.Hp=450;
        t.Press(Slot.R);t.Wait(23);rival.Input=new(default,default,Slot.R);
        t.Wait(14);Test(rival.Stunned>t.Sim.Now && rival.Action.Ready && t.Hero.Hp==450,"silent center B4");

        t=new(Kind.Sera,Branching(0,0,3),6);
        var runner=t.Sim.Spawn(Kind.Liora,1,new V(2,0));runner.Slow=266;runner.Hp=500;
        t.Press(Slot.E,new V(5,0));t.Wait(10);
        Test(runner.Quick>t.Sim.Now && runner.Slow==0,"pilgrim trail C1 C3");
        t.Wait(15);t.Press(Slot.W,runner.At);t.Wait(15);
        int healed=runner.Hp;
        for(int i=0;i<13;i++){runner.Input=new(V.UnitY,default);t.Wait(1);}
        Test(runner.Hp==healed+46,"travelling echo C2");
        t=new(Kind.Sera,Branching(0,0,4),5);t.Press(Slot.R);
        for(int i=0;i<48;i++){t.Hero.Input=new(V.UnitY,default);t.Wait(1);}
        var circle=t.Sim.Owned(t.Hero,FieldKind.Song)!;
        Test(t.Hero.At.Y>3 && circle.A==t.Hero.At && circle.Radius<3.2f,"small moving choir C4");
        var archer=t.Sim.Spawn(Kind.Liora,2,new V(2,t.Hero.At.Y),Loadout.Template(0));
        archer.Input=new(default,t.Hero.At,Slot.F);
        t.Wait(13);
        Test(t.Hero.Action.Ready && t.Sim.Owned(t.Hero,FieldKind.Song)==null,"break channel after first pulse");
        int after=t.Hero.Stats.Healing;t.Wait(91);Test(t.Hero.Stats.Healing==after,"no late pulse");

        t=new(Kind.Sera,Branching(0,0,0),4);
        var ally=t.Sim.Spawn(Kind.Kael,1,new V(-2,1));ally.Slow=500;
        t.Press(Slot.D,ally.At,ally.Id);Test(ally.Slow==0,"breath");
        t.Wait(13);t.Press(Slot.F,ally.At,ally.Id);t.Wait(5);
        Test(ally.Quick>t.Sim.Now && t.Hero.Quick==0,"upbeat");
        t=new(Kind.Sera,Branching(0,0,0,2,3),7);
        var caster=t.Sim.Spawn(Kind.Liora,2,new V(4,0));
        caster.Input=new(default,t.Hero.At,Slot.R);t.Press(Slot.D,caster.At);t.Wait(9);
        Test(caster.Action.Ready && caster.Stunned>t.Sim.Now,"break voice");
        t.Wait(19);t.Press(Slot.F,caster.At);t.Wait(9);
        Test(t.Sim.Owned(t.Hero,FieldKind.Echo)?.A==caster.At,"memory");
        t=new(Kind.Sera,Branching(0,0,1,4,5),6);
        t.Press(Slot.D);t.Wait(11);
        Test(MathF.Abs(t.Hero.At.X-2.73f)<.001f && t.Hero.Shield==0,"free short step away from the trail");
        t=new(Kind.Sera,Branching(0,0,1,4,5),6);
        t.Hero.Hp=500;t.Press(Slot.E,new V(4,0));t.Wait(24);t.Press(Slot.F);t.Wait(18);
        var waiting=t.Sim.Spawn(Kind.Kael,1,new V(-1,0));waiting.Hp=400;
        t.Press(Slot.D,new V(4,0));t.Wait(14);
        Test(t.Hero.At.X>3 && waiting.Hp==486,"time change and refrain");
    }
    public static void Voices()
    {
        int start=checks;
        LioraChecks();
        Console.WriteLine($"OK  {checks-start} Liora checks");
        start=checks;SeraChecks();
        Console.WriteLine($"OK  {checks-start} Sera checks");
    }
}
