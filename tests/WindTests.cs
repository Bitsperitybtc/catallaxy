#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void Vault(Profile profile,bool preview,int delay)
    {
        var t=new Trial(Kind.Liora,Branching(0,0,0),5);
        var u=t.Hero;
        var pad=new Controls(new(profile)){Preview=preview};
        var aim=t.Victim.At;
        var vault=new V(0,4.42f);
        var bound=pad.Keys.Keys;
        void Down(Button key,V at)=>pad.Down(bound[key],at,t.Sim.Now,u.Kit!,u.Build);
        void Up(Button key,V at)=>pad.Up(bound[key].Code,at,t.Sim.Now);
        Order Step(V target)
        {
            // A mouse destination must never steer E away from the pointer.
            var move=profile==Profile.Mouse && pad.Aiming==Slot.Q && t.Sim.Now==40?V.UnitX:pad.Direction;
            var order=pad.Next(move,target);
            u.Input=order;t.Sim.Advance();
            return order;
        }
        Down(Button.Q,aim);
        for(int i=0;i<40;i++)Step(aim);
        Test(u.Gauge==100 && u.Peak==40,"peak under manual charge");
        if(profile==Profile.Wasd)Down(Button.Down,aim);
        Down(Button.E,profile==Profile.Wasd?aim:vault);
        Up(Button.E,vault);
        if(delay==0)Up(Button.Q,aim);
        var start=Step(aim);
        Test(start.Cast==Slot.E && start.Drawing && u.DrawFrom!=0,"vault preserves held key");
        Test(V.Distance(u.Action.To,vault)<.0001f && u.Action.Slot==Slot.E,"vault uses keyboard or pointer");
        int air=Math.Max(1,delay);
        for(int i=1;i<air;i++)Step(aim);
        if(delay!=0)Up(Button.Q,aim);
        var release=Step(new(2,-4));
        Test(release.Cast==Slot.Q && release.Aim==aim && !release.Drawing,"release target sampled at key-up");
        Test(t.Sim.Shots.Count==1,$"vault {profile}/{delay} expected one arrow, got {string.Join(",",t.Sim.Shots.Select(s=>$"{s.Kind} with {s.Source}"))}");
        var shot=t.Sim.Shots.Single();
        Test(shot.Start==t.Sim.Now && shot.Source==Slot.Q && shot.Power==(air<=13?161:148),"server draw window at release");
        Test(u.Action.Step==ActionStep.Airshot && u.Action.Slot==Slot.E && u.DrawFrom==0,"arrow and vault coexist");
        Test(V.Distance(shot.At-shot.Velocity,u.At)<.00001f && V.Dot(V.Normalize(shot.Velocity),V.Normalize(aim-u.At))>.99999f,
             "release from actual air position to selected target");
        Test(t.Sim.Events.Count(e=>e.Spark==Spark.Cast && e.Slot==Slot.Q)==1,"one release cue");
        Test(u.Timers[1]==t.Sim.Now+94 && u.Timers[3]==41+294,"separate timers");
        if(profile==Profile.Wasd)Up(Button.Down,aim);
        t.Time(56);
        Test(V.Distance(u.At,vault)<.0001f,"release preserves destination");
        t.Wait(33);
        Test(t.Victim.Hp==3000-shot.Power,"single airborne hit");
    }
    static void WindCrossings()
    {
        foreach(var profile in new[]{Profile.Mouse,Profile.Wasd})
        foreach(int delay in new[]{0,1,3,6,7,17,25})
        {
            var t=new Trial(Kind.Liora,Branching(0,0,0),5);
            var u=t.Hero;var v=t.Victim;v.NextThink=999;
            var pad=new Controls(new(profile));
            pad.Down(new("Q"),v.At,1,u.Kit!,u.Build);
            void Step()
            {
                u.Input=pad.Next(default,v.At);t.Wait(1);
            }
            for(int i=0;i<42;i++)Step();
            pad.Up("Q",v.At,t.Sim.Now);
            for(int i=0;i<delay;i++)Step();
            pad.Down(new("E"),new(0,6),t.Sim.Now,u.Kit!,u.Build);
            pad.Up("E",v.At,t.Sim.Now);
            for(int i=0;i<18;i++)Step();
            var feather=t.Sim.Feather(u,v);
            Test(feather!=null && v.Hp==2839 && u.At.Y>4,"Q then E launches once and pins");
            Test(V.Distance(feather!.Move,V.UnitX)<.001f,$"angle fixed before E, delay {delay}");
            Test(Battle.Flanks(feather,v.At-u.At),"side jump crosses threshold");
            int q=u.Timers[1],e=u.Timers[3];
            u.Input=new(default,v.At,Attack:true);
            int crosses=0;
            for(int i=0;i<36;i++){t.Wait(1);crosses+=t.Sim.Events.Count(f=>f.Spark==Spark.Crosscut);}
            Test(crosses==1 && t.Sim.Feather(u,v)==null && v.Hp==2839-43-52,"flanking basic consumes own mark");
            Test(u.Timers[1]==q-33 && u.Timers[3]==e-90 && u.Gauge==25,"reward once per hit");
        }
        foreach(float angle in new[]{-180,-90,-30.01f,-29.99f,-1,0,29.99f,30,30.01f,31,44,90,160})
        {
            var t=new Trial(Kind.Liora,Branching(0,0,0),4);
            var u=t.Hero;var v=t.Victim;v.NextThink=999;
            t.Press(Slot.W);t.Wait(32);
            var feather=t.Sim.Feather(u,v);
            Test(feather!=null && v.Rooted>0,"trap marks a pinned enemy");
            var dir=Battle.Rotate(V.UnitX,angle*MathF.PI/180);
            bool bonus=Math.Abs(angle)>=30;
            Test(Battle.Flanks(feather!,dir)==bonus,$"preview boundary {angle}");
            u.At=v.At-dir*4;
            u.Input=new(default,v.At,Attack:true);
            t.Wait(26);
            Test((t.Sim.Feather(u,v)==null)==bonus && v.Hp==2901-(bonus?52:0),$"physical angle {angle}");
            t.Time(feather!.End);
            Test(t.Sim.Feather(u,v)==null,"no expired marks");
        }
        for(int variant=0;variant<7;variant++)
        {
            var t=new Trial(Kind.Liora,Branching(0,0,0),4);
            var u=t.Hero;var v=t.Victim;v.NextThink=999;
            t.Press(Slot.W);t.Wait(32);
            u.At=v.At+V.UnitY*4;
            int hp=v.Hp;
            switch(variant)
            {
                case 0:v.Safe=100;break;
                case 1:v.Shield=105;v.ShieldEnd=200;break;
                case 2:v.Invulnerable=true;break;
                case 3:u=t.Sim.Spawn(Kind.Liora,1,u.At);t.Hero.At=default;break;
                case 4:u.At-=V.UnitX*5;t.Sim.Ground=new Divider();break;
                case 5:v.Glide=100;break;
                case 6:v.Interceptor=100;break;
            }
            u.Input=new(default,v.At,Attack:true);
            t.Wait(31);
            Test(v.Hp==hp-(variant==3?43:0) && t.Sim.Feather(t.Hero,v)!=null && u.Gauge==0,$"no false crossing {variant}");
        }
        {
            var t=new Trial(Kind.Liora,Branching(0,0,4),5);
            for(int i=0;i<3;i++)
            {
                t.Press(Slot.Q);t.Wait(15);
                Test((t.Sim.Feather(t.Hero,t.Victim)!=null)==(i==2),"mobile branch only pins on third arrow");
            }
        }
        {
            var t=new Trial(Kind.Liora,Branching(0,0,0),4);
            var u=t.Hero;var v=t.Victim;v.NextThink=999;
            t.Press(Slot.W);t.Wait(32);
            u.At=v.At+V.UnitY*4;
            u.Input=new(default,v.At,Attack:true);t.Wait(10);
            u.At=default;t.Wait(20);
            Test(v.Hp==2849,"arrow already in flight keeps firing angle even after archer returns");
        }
    }

    static void Windcraft()
    {
        foreach(byte a in new byte[]{0,4})
        foreach(float side in new float[]{-1,1})
        foreach(int early in new[]{26,27,42})
        {
            var t=new Trial(Kind.Liora,Branching(a,0,0),7);
            var u=t.Hero;var v=t.Victim;
            t.Press(Slot.R);int start=u.Action.Start,end=u.Action.Impact,rest=u.Timers[4];
            V dir=Battle.Rotate(V.UnitX,Battle.CorrectionArc*side);
            v.At=dir*7;
            t.Time(end-early-1);
            Test(Battle.CanReaim(u,t.Sim.Now+1)==(early>=27),"final deadline shown");
            t.Press(Slot.R,new(0,side));
            Test((u.LastAttempt.Result==Outcome.Started)==(early>=27),"only first part accepts second R");
            Test(u.Action.Start==start && u.Action.Impact==end && u.Timers[4]==rest,"correction does not reset channel");
            Test(V.Distance(u.Action.Direction,early>=27?dir:V.UnitX)<.00001f,"fifteen degree turn cap");
            t.Press(Slot.R,new(5,-3*side));
            Test(u.LastAttempt.Result!=Outcome.Started && u.Action.Impact==end,"no second turn");
            t.Time(end+12);
            Test((v.Hp<3000)==(early>=27),"adjusted trajectory resolves as shown");
        }
        foreach(bool into in new[]{false,true})
        {
            var t=new Trial(Kind.Liora,Branching(0,0,0),8);
            var ally=t.Sim.Spawn(Kind.Liora,1,new V(1,0));
            var enemy=t.Sim.Spawn(Kind.Kael,2,new V(3,0));
            t.Press(Slot.D);t.Wait(10);
            V dir=into?V.UnitX:-V.UnitX;
            for(int i=0;i<26;i++)
            {
                ally.Input=new(dir,dir*8,Drawing:true);
                t.Hero.Input=new(default,dir*8,Drawing:true);
                enemy.Input=new(V.UnitX,V.UnitX);t.Wait(1);
            }
            Test((t.Hero.Gauge==100)==into && (ally.Gauge==100)==into,"only aiming downwind shortens draw for allies");
            Test((ally.Quick>t.Sim.Now)==into && enemy.Quick==0,"one way group path");
        }
        foreach(int mode in new[]{0,1,2,3,4,5})
        {
            var t=new Trial(Kind.Liora,Branching(0,0,0,2,3),9);
            var u=t.Hero;
            var helper=t.Sim.Spawn(Kind.Kael,1,new(-2,0));
            var beast=t.Sim.Spawn(mode==3?Kind.Willow:Kind.Moss,2,new(3,2));
            beast.Awake=true;beast.Passive=true;beast.Target=mode==1?-1:mode==2?helper.Id:u.Id;
            if(mode!=4)beast.NextThink=50;
            t.Press(Slot.D,mode==5?new(-6,0):new(3,0));
            int tells=0;
            for(int i=0;i<31;i++)
            {
                t.Wait(1);
                tells+=t.Sim.Events.Count(e=>e.Spark==Spark.Lured);
            }
            Test(tells==(mode==0?1:0),$"lure does not steal pulls, cancel commitments or wake idle creatures {mode}");
            if(mode==0)
            {
                Test(beast.At.Y<1 && beast.At.X>3 && beast.Target==u.Id,"pursuer follows bird");
                t.Wait(65);
                Test(beast.Target==u.Id && !beast.Action.Ready,"pursuer attacks owner when distraction ends");
            }
        }
        foreach(bool through in new[]{false,true})
        {
            var t=new Trial(Kind.Liora,Branching(0,0,0,2,3),9);
            var u=t.Hero;
            t.Press(Slot.D,new(2,0));t.Wait(5);
            void Send()
            {
                t.Sim.Shots.Add(new(){At=new(4,0),Velocity=-V.UnitX*.5f,Radius=.4f,Power=37,
                    Kind=ShotKind.Bolt,Owner=t.Victim.Id,End=90,Pierces=through});
                t.Wait(10);
            }
            Send();
            Test(u.Hp==u.MaxHp-(through?37:0) && (t.Sim.Owned(u,FieldKind.Footprints)!=null)==through,
                "moving lure only intercepts simple projectiles");
            Send();
            Test(u.Hp==u.MaxHp-(through?74:37),"lure cannot block twice");
        }
        {
            var t=new Trial(Kind.Liora,Branching(0,0,0,4,5),2);
            t.Press(Slot.W,new(4.5f,0));t.Wait(35);t.Press(Slot.F);t.Wait(17);
            Test(t.Victim.At.X>4.1f && t.Victim.Rooted>t.Sim.Now && t.Sim.Feather(t.Hero,t.Victim)!=null,
                "shove into snare pins feather");
            t.Wait(15);t.Press(Slot.D,new(3,0));
            t.Sim.Shots.Add(new(){At=new(.8f,0),Velocity=-V.UnitX*.4f,Radius=.5f,Power=60,
                Kind=ShotKind.Bolt,Owner=t.Victim.Id,End=130});
            t.Wait(5);
            Test(t.Hero.Hp==t.Hero.MaxHp && t.Hero.Gauge==36 && t.Hero.Quick>t.Sim.Now,"sliding under a bolt builds draw");
        }
        {
            var t=new Trial(Kind.Liora,Branching(0,0,0),5);
            t.Victim.Input=default;t.Victim.Target=0;
            t.Press(Slot.F);t.Wait(15);
            Test(t.Victim.Stunned>t.Sim.Now && t.Sim.Feather(t.Hero,t.Victim)!=null,"interrupt marks its victim");
        }
        foreach(byte a in new byte[]{1,2})
        {
            var t=new Trial(Kind.Liora,Branching(a,0,0),4);
            var u=t.Hero;var v=t.Victim;v.NextThink=999;
            var near=t.Sim.Spawn(Kind.Trainer,2,new(5,-2));
            DrawTicks(t,40);t.Press(Slot.Q);t.Wait(26);
            var mark=t.Sim.Feather(u,v)!;
            Test(mark.End-mark.Born==Battle.FeatherLife+(a==2?72:0),"keen feather lasts longer");
            u.At=v.At+4*V.UnitY;
            u.Input=new(default,v.At,Attack:true);t.Wait(30);
            Test(near.Hp==near.MaxHp-(a==2?33:0),"keen crossing splinters");
        }
    }

    internal static void WindTests()
    {
        int start=checks;
        foreach(var profile in new[]{Profile.Mouse,Profile.Wasd})
        foreach(bool preview in new[]{true,false})
        for(int delay=0;delay<16;delay++)Vault(profile,preview,delay);
        for(byte tech=0;tech<6;tech++)
        {
            var j=new Trial(Kind.Liora,Branching(0,0,0,(byte)((tech+1)%6),tech),7);
            j.Press(Slot.E,new V(0,-4));
            j.Wait(13);
            Test(j.Hero.Build.Technique(Slot.E)==-1 && j.Sim.Shots.Count==0 && j.Sim.Fields.Count==0,
                $"E never dispatches equipped F technique {tech}");
        }
        var t=new Trial(Kind.Liora,Branching(0,0,0),4);
        DrawTicks(t,25);
        t.Hero.Input=new(V.UnitY,t.Victim.At,Slot.E,Drawing:true);t.Wait(1);
        DrawTicks(t,17);
        Test(t.Hero.Gauge==100 && t.Hero.Action.Ready && t.Hero.DrawFrom==1,"land without dropping bow");
        t.Press(Slot.Q);t.Wait(17);
        Test(t.Victim.Hp==2839,"landed release uses regular timing");
        t=new(Kind.Liora,Branching(0,0,0),4);DrawTicks(t,33);
        t.Hero.Input=new(V.UnitY,t.Victim.At,Slot.E,Drawing:true);t.Wait(1);
        t.Sim.Disable(t.Victim,t.Hero,26);
        t.Press(Slot.Q);t.Wait(44);
        Test(t.Victim.Hp==3000 && t.Hero.DrawFrom==0 && t.Hero.Timers[1]==0,"stun interrupts held release");
        t=new(Kind.Liora,Branching(0,0,0),4);DrawTicks(t,41);
        t.Hero.Input=new(V.UnitY,t.Victim.At,Slot.E,Drawing:true);t.Wait(1);
        t.Hero.Input=new(default,new(0,2),Edge:InputEdge.Stop);t.Wait(29);
        Test(t.Victim.Hp==3000 && t.Hero.DrawFrom==0 && t.Hero.Timers[1]==0,"explicit cancel never fires");
        WindCrossings();
        Windcraft();
        Console.WriteLine($"WIND_ARCHER_OK checks={checks-start} vaults=64");
    }
}
