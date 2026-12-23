#nullable enable
using System;
using System.IO;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    // A sheet that is valid by construction: raise the art and whatever it needs.
    static Loadout Knows(params (Art Art,int Rank)[] arts)
    {
        var kit=Sheet.Novice(Kind.Nyra);
        void Raise(Art art,int rank)
        {
            foreach(var (need,level) in Sheet.Spec(kit,art).Needs)Raise(need,level);
            if(kit.Rank(art)<rank)kit=kit.With(art,rank);
            if(!Sheet.Spec(kit,art).Passive && kit.Key(art)==Slot.None && Sheet.Veteran(Kind.Nyra).Key(art) is not Slot.None and var key && kit.On(key)==Art.None)kit=kit.Put(key,art);
        }
        foreach(var (art,rank) in arts)Raise(art,rank);
        Test(kit.Valid(),"test sheet "+kit);
        return kit;
    }
    // The technique under test on D, whatever else is learned.
    static Loadout OnD(Loadout kit,Art art)=>kit.Put(Slot.D,art);
    static Trial Yard(Loadout? kit=null,float range=2,bool ruins=false)
    {
        var t=new Trial(Kind.Nyra,kit,range);t.Victim.NextThink=int.MaxValue;
        if(ruins)((Ring)t.Sim.Ground).Ruins=[new(new(5,0),new(.4f,3))];
        return t;
    }
    static int Moon(Trial t)=>t.Sim.Phase(t.Hero,t.Victim)?.Health??0;
    static bool Has(Trial t,FieldKind kind)=>t.Sim.Fields.Any(f=>f.Kind==kind && f.Active(t.Sim.Now));
    static bool Saw(Trial t,Spark spark,int ticks)
    {
        bool seen=t.Sim.Events.Any(e=>e.Spark==spark);
        for(int i=0;i<ticks;i++){t.Wait(1);seen|=t.Sim.Events.Any(e=>e.Spark==spark);}
        return seen;
    }

    public static void ShadowTests()
    {
        int start=checks;
        SheetRules();
        Blades();
        BarRules();
        Shades();
        Hooks();HookPromise();
        Arcs();Mirrors();Anchorage();NightNumbers();
        Overlap();
        Parries();
        Venoms();
        Domes();
        Thefts();
        Phases();
        Falls();
        Arts();
        Meters();
        Precision();
        SheetTravels();
        Console.WriteLine($"OK  {checks-start} Nyra checks");
    }

    static void SheetRules()
    {
        Test(Sheet.Base(0)==1 && Sheet.Job(0)==1 && Sheet.Base(Sheet.XpCap)==99 && Sheet.Job(Sheet.XpCap)==50,"level range");
        int last=0;
        for(int xp=0;xp<=Sheet.XpCap;xp++)
        {
            int level=Sheet.Base(xp);
            Test(level-last is 0 or 1,"no skipped level");last=level;
            Test(Sheet.BaseProgress(xp) is >=0 and <=1,"progress");
        }
        Test(Sheet.StatPoints(99)==1273 && Sheet.StatCost(99)<=628 && Sheet.Price(1)==2 && Sheet.Price(11)==3,"attribute prices");
        Test(Sheet.Valid(Sheet.Novice(Kind.Nyra),1,1) && Sheet.Valid(Sheet.Veteran(Kind.Nyra)) && Sheet.Spent(Sheet.Veteran(Kind.Nyra))==Sheet.ArtPoints(50),$"starting sheets {Sheet.Spent(Sheet.Veteran(Kind.Nyra))} {Sheet.StatsSpent(Sheet.Veteran(Kind.Nyra))}");
        Test(Sheet.Learn(Sheet.Novice(Kind.Nyra),Art.Rift,1,99,50)==null,"needs its roots");
        Test(Sheet.Learn(Sheet.Novice(Kind.Nyra),Art.Cut,1,1,1)==null && Sheet.Learn(Sheet.Novice(Kind.Nyra),Art.Cut,1,1,2)!=null,"needs a point");
        var deep=Knows((Art.Rift,1));
        Test(Sheet.Learn(deep,Art.Twin,-1,99,50) is null && Sheet.Learn(deep,Art.Parry,-1,99,50) is null,"a root cannot be pulled");
        Test(Sheet.Learn(Knows((Art.Cut,10)),Art.Cut,1,99,50)==null,"ten is the end");
        Test(!Sheet.Novice(Kind.Nyra).With(Stat.Str,100).Valid() && !Sheet.Novice(Kind.Nyra).With(Art.Twin,11).Valid(),"tampered sheet");
        Test(Sheet.Raise(Sheet.Novice(Kind.Nyra),Stat.Agi,10,1,1) is {} quick && Sheet.StatsSpent(quick)<=48,"partial raise");
        for(int xp=0;xp<=Sheet.XpCap;xp+=240)
            Test(Sheet.Valid(Sheet.Suggest(Sheet.Novice(Kind.Nyra),xp),Sheet.Base(xp),Sheet.Job(xp)),"suggested sheet is affordable");
        var weak=new Trial(Kind.Nyra,Sheet.Novice(Kind.Nyra)).Hero;
        foreach(Stat stat in Enum.GetValues<Stat>())
        {
            var strong=new Trial(Kind.Nyra,Sheet.Novice(Kind.Nyra).With(stat,60)).Hero.Traits;
            Test(strong!=weak.Traits,"attribute does something "+stat);
        }
        foreach(var spec in Sheet.ArtBook)Test(spec.Stages.Length>=2 && spec.Stages[^1].Rank==10,"stages of "+spec.Name);
    }

    static void Blades()
    {
        int before=0;
        for(int n=1;n<=10;n++)
        {
            var t=Yard(Knows((Art.Cut,n)));
            t.Press(Slot.Q);t.Wait(10);
            Test(3000-t.Victim.Hp>before,$"throw of rank {n} is stronger");before=3000-t.Victim.Hp;
            Test(t.Sim.InHand(t.Hero)==1,"one hand is empty");
            t.Wait(20);
            Test(t.Sim.Owned(t.Hero,FieldKind.Moonblade) is {} lying && lying.A.X>6,"blade stays where it lands");
            // Into the wall and back through the same body.
            t=Yard(Knows((Art.Cut,n)),3,true);
            t.Press(Slot.Q);
            int hits=0,bounces=0;
            for(int i=0;i<40;i++){t.Wait(1);hits+=t.Sim.Events.Count(e=>e.Spark==Spark.Contact);bounces+=t.Sim.Events.Count(e=>e.Spark==Spark.Ricochet);}
            Test(hits>=2 && bounces>=1,$"ricochet hits twice at {n}: {hits}");
        }
        foreach(var (n,most) in new[]{(1,1),(4,2)})
        {
            var t=Yard(Knows((Art.Cut,n)),11);((Ring)t.Sim.Ground).Ruins=[new(new(2,0),new(.4f,9)),new(new(-2,0),new(.4f,9))];
            t.Hero.At=new(0,-3);t.Press(Slot.Q,new(3,-1.4f));
            int bounces=0;
            for(int i=0;i<60;i++){t.Wait(1);bounces+=t.Sim.Events.Count(e=>e.Spark==Spark.Ricochet);}
            Test(bounces==most,$"rank {n} bounces {bounces}");
            Test(t.Sim.Owned(t.Hero,FieldKind.Moonblade) is {Flipped:true},"then sticks in the wall");
        }
        // Both out, then home. Whoever stands on the way back is cut again.
        var r=Yard(null,3);var u=r.Hero;
        r.Press(Slot.Q);r.Wait(30);r.Press(Slot.Q);r.Wait(32);
        Test(r.Sim.InHand(u)==0 && r.Sim.Next(u,Slot.Q)==ActionStep.Follow,"hands empty");
        int hp=r.Victim.Hp;float x=r.Victim.At.X;
        r.Press(Slot.Q);r.Wait(24);
        Test(r.Victim.Hp<hp && r.Victim.At.X<x-.4f,"recall cuts and drags");
        Test(r.Sim.InHand(u)==2 && u.Timers[1]<=r.Sim.Now+1,"both caught");
        // Creatures come along the whole way.
        var herd=new Battle{Adventure=true,Ground=new Ring()};
        var me=herd.Spawn(Kind.Nyra,1,default);
        var mob=herd.Spawn(Kind.Moss,2,new(5,0));mob.Hp=mob.MaxHp=5000;
        foreach(int press in new[]{1,60,120})
        {
            while(herd.Now<press){mob.NextThink=int.MaxValue;herd.Advance();}
            me.Input=new(default,new(8,0),Slot.Q,Number:press);herd.Advance();
        }
        for(int i=0;i<24;i++){mob.NextThink=int.MaxValue;herd.Advance();}
        Test(V.Distance(mob.At,me.At)<2.6f,"creature swept along "+mob.At);
        // Walking over a blade picks it up.
        r=Yard(null,11);r.Press(Slot.Q,new(8,0));r.Wait(40);
        r.Hero.At=r.Sim.Owned(r.Hero,FieldKind.Moonblade)!.A;r.Wait(2);
        Test(r.Sim.InHand(r.Hero)==2,"picked up");
        r=Yard(null,11);r.Press(Slot.Q,new(8,0));r.Wait(Battle.BladeRest+40);
        Test(r.Sim.InHand(r.Hero)==2,"a forgotten blade returns");
    }
    static void BarRules()
    {
        var kit=Sheet.Veteran(Kind.Nyra);
        Test(kit.On(Slot.Q)==Art.Cut && kit.On(Slot.S)==Art.Parry && kit.Key(Art.Steal)==Slot.None,"eight keys");
        var moved=kit.Put(Slot.A,Art.Cut);
        Test(moved.On(Slot.A)==Art.Cut && moved.On(Slot.Q)==Art.Veil && moved.Valid(),"two arts trade keys");
        var other=kit.Put(Slot.S,Art.Steal);
        Test(other.Valid() && other.Key(Art.Parry)==Slot.None && other.Key(Art.Steal)==Slot.S,"an art from the book takes the key");
        Test(!kit.Put(Slot.S,Art.Edge).Valid() && !Sheet.Novice(Kind.Nyra).Put(Slot.S,Art.Rift).Valid(),"passive and unknown arts have no key");
        Test(kit.Clear(Slot.S).Valid(),"a key may be empty");
        // The key moves, the cooldown stays with the technique.
        var t=Yard(null,11);t.Press(Slot.Q,new(8,0));t.Wait(8);
        int ready=t.Hero.Timers[(int)Slot.Q];
        Battle.Rearrange(t.Hero,t.Hero.Build.Put(Slot.S,Art.Cut));
        Test(t.Hero.Timers[(int)Slot.S]==ready && t.Hero.Timers[(int)Slot.Q]==0,"cooldown follows the art");
        t.Wait(30);t.Press(Slot.S,new(8,3));t.Wait(6);
        Test(t.Sim.InHand(t.Hero)==0,"and it is cast from there");
        t.Hero.Build=t.Hero.Build.Clear(Slot.F);t.Press(Slot.F);
        Test(!t.Hero.Action.Ready==false || t.Hero.LastAttempt.Result!=Outcome.Started,"an empty key does nothing");
    }
    static void Shades()
    {
        foreach(int n in new[]{1,4,7,10})
        {
            // The shadow throws too.
            var t=Yard(Knows((Art.Shade,n)),11);t.Press(Slot.W,new(0,4));t.Wait(14);
            Test(t.Sim.Shadow(t.Hero) is {} s && V.Distance(s.A,new(0,4))<.05f,"shadow stands "+n);
            t.Victim.At=new(4,4);
            t.Press(Slot.Q,new(4,4));t.Wait(7);
            Test(t.Sim.Shots.Count(x=>x.Kind==ShotKind.Crescent)==2 && t.Sim.InHand(t.Hero)==1,"two throws, one blade");
            t.Wait(12);Test(t.Victim.Hp<3000,"the copy cuts");
            t.Victim.At=new(1.5f,4);
            t.Press(Slot.W);t.Wait(4);
            Test(V.Distance(t.Hero.At,new(0,4))<.05f,"swap");
            Test((t.Victim.Slow>t.Sim.Now)==(n>=4),"swap slows from four");
            Test((t.Sim.Shadow(t.Hero)!=null)==(n>=7),"a way back from seven");
            if(n<7)continue;
            t.Wait(10);t.Press(Slot.W);t.Wait(4);
            Test(V.Distance(t.Hero.At,default)<.1f && t.Sim.Shadow(t.Hero)==null,"exactly one way back");
        }
        // It walks through walls and carries her over.
        var w=Yard(null,11,true);w.Hero.At=new(3,0);w.Press(Slot.W,new(6.6f,0));w.Wait(14);
        w.Press(Slot.W);w.Wait(4);
        Test(w.Hero.At.X>5.4f,"over the wall by swapping "+w.Hero.At);
    }
    static void Hooks()
    {
        foreach(int n in new[]{1,4,7,10})
        {
            // Into the wall, then on to the pointer without another key.
            var t=Yard(Knows((Art.Hook,n)),11,true);t.Hero.At=new(-1,0);t.Victim.At=new(-20,0);
            t.Press(Slot.E,new(4.6f,1));
            for(int i=0;i<50;i++)
            {
                bool turn=Battle.Flying(t.Hero) && t.Hero.Action.Step==ActionStep.Swat && t.Hero.LinkAt!=t.Sim.Exit(t.Hero,new(1,6));
                t.Hero.Input=new(default,new(1,6),turn?Slot.E:Slot.None,Number:t.Sim.Now+1);t.Sim.Advance();
            }
            Test(t.Hero.At.Y>3 && t.Hero.At.X>1.5f,$"a second press turns the exit {n} {t.Hero.At}");
            Test((t.Hero.Window>t.Sim.Now)==(n>=10),"second hook at ten");
            // Straight on means over it.
            t=Yard(Knows((Art.Hook,n)),11,true);t.Hero.At=new(-1,0);
            t.Press(Slot.E,new(9,0));bool safe=false;
            for(int i=0;i<30;i++){t.Hero.Input=new(default,new(9,0),Number:t.Sim.Now+1);t.Sim.Advance();safe|=t.Hero.Safe>t.Sim.Now;}
            Test(t.Hero.At.X>5.4f && safe,"over the wall "+t.Hero.At);
            // To an opponent
            t=Yard(Knows((Art.Hook,n)),7);t.Press(Slot.E);t.Wait(24);
            Test(V.Distance(t.Hero.At,t.Victim.At)<1.6f && t.Victim.Hp<3000 && Moon(t)==1 && t.Victim.Slow>t.Sim.Now,"pulled to the enemy "+t.Hero.At);
            // Nothing there: still a dash.
            t=Yard(Knows((Art.Hook,n)),20);t.Press(Slot.E,new(0,9));t.Wait(34);
            Test(t.Hero.At.Y is >4 and <8,"an empty hook still carries "+t.Hero.At);
            // Everybody on the way is cut from seven on.
            t=Yard(Knows((Art.Hook,n)),2.5f,true);t.Victim.At=new(2,.7f);
            t.Press(Slot.E,new(9,0));t.Wait(30);
            Test((t.Victim.Hp<3000)==(n>=7),"cut in passing "+n);
        }
        var herd=new Battle{Adventure=true,Ground=new Ring()};
        var me=herd.Spawn(Kind.Nyra,1,default);var mob=herd.Spawn(Kind.Moss,2,new(6,0));mob.Hp=mob.MaxHp=5000;
        me.Input=new(default,mob.At,Slot.E,Number:1);
        for(int i=0;i<40;i++){mob.NextThink=int.MaxValue;herd.Advance();me.Input=default;}
        Test(V.Distance(mob.At,me.At)<2 && me.At.Length()<.5f,"small creatures come to her "+mob.At);
        var held=Yard(null,6);held.Hero.Rooted=200;held.Press(Slot.E);
        Test(held.Hero.LastAttempt.Result==Outcome.Locked,"roots hold the hook");
    }
    // Wherever the preview ends, the hook has to end. The pointer rests on
    // the screen while the view follows her, so it drifts over the ground.
    static void HookPromise()
    {
        var dice=new Random(41);
        var gaps=new System.Collections.Generic.List<(float Gap,Battle.Snag Grip,string Case)>();
        for(int i=0;i<600;i++)
        {
            int n=new[]{1,4,7,10}[i%4];bool drift=i%2==0,walk=i%3!=0;
            var t=Yard(Knows((Art.Hook,n)),2);((Ring)t.Sim.Ground).Ruins=Ring.Yard;
            t.Victim.At=new(-11,-8.4f);t.Victim.Safe=int.MaxValue;
            V at;do at=new(dice.NextSingle()*20-10,dice.NextSingle()*15-7.5f);while(t.Sim.Ground.Solid(at) || Ring.Yard.Any(r=>Barrier.Any([r],at+V.UnitX*.5f)||Barrier.Any([r],at-V.UnitX*.5f)||Barrier.Any([r],at+V.UnitY*.5f)||Barrier.Any([r],at-V.UnitY*.5f)));
            t.Hero.At=t.Hero.Prev=at;
            // Every third time one of her blades lies on the way.
            V aim=new(dice.NextSingle()*24-12,dice.NextSingle()*18-9);
            if(i%3==0)Lay(t,at+Battle.Rotate(Battle.Normal(aim-at,V.UnitX),(dice.NextSingle()-.5f)*.3f)*(2+dice.NextSingle()*6));
            V stroll=walk?new V(dice.NextSingle()-.5f,dice.NextSingle()-.5f):default;
            for(int k=0;k<12;k++){t.Hero.Input=new(stroll,aim,Number:t.Sim.Now+1);t.Sim.Advance();}
            var way=t.Sim.Stride(t.Hero,aim);V from=t.Hero.At;
            t.Hero.Input=new(stroll,aim,Slot.E,Number:t.Sim.Now+1);t.Sim.Advance();
            V last=t.Hero.At;bool flew=false;
            for(int k=0;k<70;k++)
            {
                t.Hero.Input=new(default,drift?aim+t.Hero.At-from:aim,Number:t.Sim.Now+1);t.Sim.Advance();
                if(Battle.Flying(t.Hero)){flew=true;last=t.Hero.Action.To;}
            }
            gaps.Add((V.Distance(last,way.End),way.Grip,$"rank {n} drift {drift} walk {walk} {way.Grip} from {from} aim {aim} shown {way.End} landed {last} flew {flew}"));
        }
        // Grazing a corner at the very start may differ, nothing else.
        var off=gaps.Where(x=>x.Gap>.35f).OrderByDescending(x=>x.Gap).ToArray();
        Test(off.Length<=3 && off.All(x=>x.Case.Contains("walk True") || x.Gap<.6f),$"the hook lands where the preview ends {off.Length} {off.FirstOrDefault().Case}");
    }
    static Field? Lay(Trial t,V at)
    {
        if(t.Sim.Ground.Solid(at))return null;
        var f=new Field{Kind=FieldKind.Moonblade,Id=9000+t.Sim.Fields.Count,Owner=t.Hero.Id,A=at,B=at,Radius=.5f,Born=t.Sim.Now,Start=t.Sim.Now,End=t.Sim.Now+600,Move=V.UnitX,Target=-1};
        t.Sim.Fields.Add(f);return f;
    }
    // A key held from one point to another, as the hand does it.
    static void Hold(Trial t,Slot slot,V from,V to,int ticks,V move=default)
    {
        for(int i=0;i<ticks;i++)
        {
            t.Hero.Input=new(move,i==0?from:V.Lerp(from,to,i/(float)Math.Max(1,ticks-1)),Held:slot,Number:t.Sim.Now+1);t.Sim.Advance();
        }
        t.Hero.Input=new(move,to,slot,Charge:ticks,Number:t.Sim.Now+1);t.Sim.Advance();
    }
    static void Arcs()
    {
        // Where the drawn line runs, the blade runs, and it stays at the pointer.
        var dice=new Random(7);float worst=0,miss=0;int bent=0;
        for(int i=0;i<400;i++)
        {
            int n=new[]{1,4,7,10}[i%4];
            var t=Yard(Knows((Art.Cut,n)),2);t.Victim.At=new(-11.4f,-8.4f);t.Victim.Safe=int.MaxValue;
            if(i%2==1)((Ring)t.Sim.Ground).Ruins=Ring.Yard;
            V from=new(dice.NextSingle()*6-3,dice.NextSingle()*5-2.5f);t.Hero.At=t.Hero.Prev=from;
            V goal=from+Battle.Rotate(V.UnitX,dice.NextSingle()*6.28f)*(1.6f+dice.NextSingle()*3.4f);
            V lead=from+Battle.Rotate(Battle.Normal(goal-from,V.UnitX),(dice.NextSingle()-.5f)*2.4f)*3;
            Hold(t,Slot.Q,lead,goal,16);
            float slant=Battle.Slant(from,t.Hero.Lead,goal),reach=t.Sim.Description(t.Hero,Slot.Q,ActionStep.First).Reach;
            if(slant!=0)bent++;
            var line=t.Sim.Flight(t.Hero,from,Battle.Curve(from,goal,slant,reach),reach);
            for(int k=0;k<60 && t.Sim.Owned(t.Hero,FieldKind.Moonblade)==null;k++)
            {
                t.Wait(1);
                foreach(var s in t.Sim.Shots)worst=MathF.Max(worst,line.Min(p=>V.Distance(p,s.At)));
            }
            Test(t.Sim.Owned(t.Hero,FieldKind.Moonblade)!=null || t.Sim.InHand(t.Hero)==2,"the blade comes down");
            if(i%2==0 && t.Sim.Owned(t.Hero,FieldKind.Moonblade) is {} f)miss=MathF.Max(miss,V.Distance(f.A,goal));
        }
        Test(worst<.05f && miss<.4f && bent>300,$"curve is what was drawn, off {worst} from the pointer {miss} bent {bent}");
        // Around a wall that stops a straight throw.
        foreach(bool held in new[]{false,true})
        {
            var t=Yard(null,6);((Ring)t.Sim.Ground).Ruins=[new(new(3,0),new(.4f,1))];
            if(held)Hold(t,Slot.Q,new(3,3.4f),t.Victim.At,14);else t.Press(Slot.Q,t.Victim.At);
            t.Wait(26);
            Test((t.Victim.Hp<3000)==held,"around the corner "+held);
        }
        // Tapping must not cost time: press to release of the blade is the same.
        int Leave(int ticks)
        {
            var t=Yard(null,8);int start=t.Sim.Now;
            if(ticks==0)t.Press(Slot.Q,t.Victim.At);else Hold(t,Slot.Q,t.Victim.At,new(0,8),ticks);
            for(int k=0;k<20 && t.Sim.Shots.Count==0;k++)t.Wait(1);
            Test(t.Sim.Shots.Count==1 && Battle.Normal(t.Sim.Shots[0].Velocity,V.UnitY).X>.99f,"a tap flies where the key went down");
            return t.Sim.Now-start;
        }
        Test(Leave(2)<=Leave(0)+1 && Leave(4)<=Leave(0)+3,$"a tap is as quick as before {Leave(0)} {Leave(2)} {Leave(4)}");
        // The dodge and the thread do not drop what the hand holds.
        var b=Yard(null,20,true);b.Hero.At=new(-1,0);
        for(int i=0;i<30;i++){b.Hero.Input=new(default,new(4.6f,1),i==4?Slot.E:Slot.None,Held:Slot.Q,Number:b.Sim.Now+1);b.Sim.Advance();}
        Test(b.Hero.Holding==Slot.Q && b.Hero.At.X>2,"held on the thread "+b.Hero.At);
        b.Hero.Input=new(default,b.Hero.At+new V(3,2),Slot.Q,Charge:30,Number:b.Sim.Now+1);b.Sim.Advance();
        b.Wait(4);
        Test(b.Sim.Shots.Any(s=>s.Kind==ShotKind.Crescent) && b.Hero.Holding==Slot.None,"and thrown from there");
    }
    static void Mirrors()
    {
        var t=Yard(null,11);t.Victim.At=new(-11,-8);var u=t.Hero;V centre=new(2.5f,0);
        Hold(t,Slot.W,centre,centre,Battle.TapTime+1);t.Wait(16);
        Test(t.Sim.Shadow(u) is {Sort:1},"mirrored shadow");
        for(int i=0;i<60;i++)
        {
            u.Input=new(i<30?V.UnitY:new(1,-1),centre,Number:t.Sim.Now+1);t.Sim.Advance();
            Test(V.Distance((t.Sim.Shadow(u)!.A+u.At)*.5f,centre)<.2f,"always opposite "+t.Sim.Shadow(u)!.A);
        }
        // Two blades from both sides meet in the middle.
        t.Victim.At=centre;t.Victim.Hp=3000;t.Press(Slot.Q,centre);
        int hits=0;for(int i=0;i<16;i++){t.Wait(1);hits+=t.Sim.Events.Count(e=>e.Spark==Spark.Contact && e.Target==t.Victim.Id);}
        Test(hits==2,"caught between both "+hits);
        V old=u.At,other=t.Sim.Shadow(u)!.A;t.Press(Slot.W);t.Wait(4);
        Test(V.Distance(u.At,other)<.3f && t.Sim.Shadow(u) is {} s && V.Distance(s.A,old)<.3f,"trading keeps the mirror");
        // It never stands inside a wall.
        t=Yard(null,11,true);u=t.Hero;u.At=new(1,0);Hold(t,Slot.W,new(3,0),new(3,0),Battle.TapTime+1);
        for(int i=0;i<60;i++){u.Input=new(-V.UnitX,new(3,0),Number:t.Sim.Now+1);t.Sim.Advance();if(t.Sim.Shadow(u) is {} m)Test(!t.Sim.Ground.Solid(m.A),"not inside the wall");}
        t=Yard(null,11);t.Press(Slot.W,new(0,4));t.Wait(14);V stay=t.Sim.Shadow(t.Hero)!.A;
        for(int i=0;i<20;i++){t.Hero.Input=new(V.UnitX,default,Number:t.Sim.Now+1);t.Sim.Advance();}
        Test(t.Sim.Shadow(t.Hero)!.A==stay,"a tapped shadow stays");
    }
    static void Anchorage()
    {
        foreach(int n in new[]{1,4,10})
        {
            // Pointing at the blade: there and no further, and it is in her hand.
            var t=Yard(Knows((Art.Hook,n)),20);Lay(t,new(6,0));
            Test(t.Sim.Stride(t.Hero,new(6,0)).Grip==Battle.Snag.Blade && t.Sim.InHand(t.Hero)==1,"shown");
            t.Press(Slot.E,new(6,0));t.Wait(34);
            Test(V.Distance(t.Hero.At,new(6,0))<.2f && t.Sim.InHand(t.Hero)==2,$"to the blade {t.Hero.At}");
            // Pointing past it: on with full speed, turned by a second press.
            t=Yard(Knows((Art.Hook,n)),20);Lay(t,new(5,0));
            t.Press(Slot.E,new(9,1));t.Wait(40);
            Test(t.Hero.At.X>8 && t.Sim.InHand(t.Hero)==2,$"and on {t.Hero.At}");
            // The shadow holds as well and stays where it is.
            t=Yard(Knows((Art.Hook,n)),20);t.Press(Slot.W,new(0,5));t.Wait(20);
            t.Press(Slot.E,new(0,5));t.Wait(30);
            Test(V.Distance(t.Hero.At,new(0,5))<.2f && t.Sim.Shadow(t.Hero)!=null,$"to the shadow {t.Hero.At}");
            // Somebody standing in between is caught instead.
            t=Yard(Knows((Art.Hook,n)),3);Lay(t,new(6,0));t.Press(Slot.E,new(6,0));t.Wait(24);
            Test(V.Distance(t.Hero.At,t.Victim.At)<1.6f && t.Victim.Hp<3000,"a body in the way");
        }
    }
    // Leitplanken: whatever is changed in the table, these have to hold.
    static void NightNumbers()
    {
        foreach(Art art in new[]{Art.Cut,Art.Shade,Art.Hook,Art.Rift,Art.Dance,Art.Veil,Art.Dark,Art.Parry,Art.Steal,Art.Venom})
        {
            var row=NightTable.Row(art);
            Test(row.Cost>0 && row.Rest.At(10)>=20,"costs and rests "+art);
            for(int n=2;n<=10;n++)
                Test(row.Power.At(n)>=row.Power.At(n-1) && row.Reach.At(n)>=row.Reach.At(n-1) && row.Rest.At(n)<=row.Rest.At(n-1) &&
                    (row.Power.Step>0 || row.Reach.Step>0 || row.Rest.Step<0),$"every rank gives something {art} {n}");
        }
        Test(Battle.LeapTime-Battle.MoonAim>=24,"the fall is announced");
        Test(Battle.MoonCore+2*Battle.BladeAnswer+Battle.ShadeAnswer*Battle.ShadeShare(10)>=Battle.MoonCap,"the limit can be reached");
    }
    static void Overlap()
    {
        // Hands stay free on the thread.
        var t=Yard(null,20,true);t.Hero.At=new(-3,0);t.Press(Slot.E,new(4.6f,3));
        for(int i=0;i<40 && !Battle.Flying(t.Hero);i++)t.Wait(1);
        Test(Battle.Flying(t.Hero),"on the thread");
        t.Press(Slot.Q,new(3,-4));
        Test(t.Hero.LastAttempt.Result==Outcome.Started && t.Sim.Shots.Any(s=>s.Kind==ShotKind.Crescent) && Battle.Flying(t.Hero),"throw in flight");
        t.Press(Slot.F,new(3,-4));
        Test(t.Hero.Coated>t.Sim.Now && Battle.Flying(t.Hero),"poison in flight");
        // A shadow placed before trades places in mid-air.
        t=Yard(null,20,true);t.Hero.At=new(-3,0);t.Press(Slot.W,new(-3,5));t.Wait(16);
        t.Press(Slot.E,new(4.6f,1));
        for(int i=0;i<40 && !Battle.Flying(t.Hero);i++)t.Wait(1);
        t.Press(Slot.W);t.Wait(2);
        Test(V.Distance(t.Hero.At,new(-3,5))<.3f && !Battle.Flying(t.Hero),"swapped off the thread "+t.Hero.At);
    }
    static void Parries()
    {
        foreach(int n in new[]{1,4,7,10})
        {
            var t=Yard(OnD(Knows((Art.Parry,n)),Art.Parry),11);
            var foe=t.Sim.Spawn(Kind.Kael,2,new(1.7f,0));foe.Face=-V.UnitX;
            t.Press(Slot.D);
            int hp=t.Hero.Hp;bool met=false;
            for(int i=0;i<20;i++){foe.Input=new(default,default,Attack:true,Selected:t.Hero.Id,Number:i+1);t.Sim.Advance();met|=t.Sim.Events.Any(e=>e.Spark==Spark.Riposte);t.Hero.Input=default;if(met)break;}
            Test(met && t.Hero.Hp==hp && t.Hero.At.X>foe.At.X+.5f && foe.Hp<foe.MaxHp,$"behind the attacker {n} {t.Hero.At}");
            Test((foe.Stunned>t.Sim.Now)==(n>=4),"interrupts from four");
        }
        var idle=Yard(null,11);idle.Press(Slot.S);idle.Wait(60);
        Test(idle.Hero.Parry<=idle.Sim.Now && idle.Hero.At.Length()<.1f && idle.Hero.Timers[(int)Slot.S]>idle.Sim.Now,"an empty parry is lost");
    }
    static void Venoms()
    {
        foreach(int n in new[]{1,4,7,10})
        {
            var t=Yard(OnD(Knows((Art.Venom,n)),Art.Venom),1.6f);t.Press(Slot.D);
            for(int i=0;i<7;i++){t.Hero.Timers[(int)Slot.Basic]=0;t.Hero.Input=new(default,t.Victim.At,Attack:true,Selected:t.Victim.Id,Number:t.Sim.Now+1);t.Sim.Advance();t.Wait(40);}
            Test(t.Sim.Venom(t.Hero,t.Victim)?.Health==Battle.VenomCap,"five stacks "+t.Sim.Venom(t.Hero,t.Victim)?.Health);
            Test((t.Victim.Slow>t.Sim.Now)==(n>=4),"full poison slows from four");
            int hp=t.Victim.Hp;t.Wait(Battle.VenomBeat+1);Test(t.Victim.Hp<hp,"it gnaws");
            // The blade carries it to the next body.
            var next=t.Sim.Spawn(Kind.Trainer,2,new(4,0));next.NextThink=int.MaxValue;
            t.Hero.Coated=0;t.Press(Slot.Q,new(4,0));t.Wait(16);
            Test(t.Sim.Venom(t.Hero,next)?.Health==Battle.VenomCap,"carried on "+n);
            var third=t.Sim.Spawn(Kind.Trainer,2,next.At+new V(0,2.6f));third.NextThink=int.MaxValue;
            next.Hp=1;t.Wait(Battle.VenomBeat+2);
            Test(!next.Alive && (t.Sim.Venom(t.Hero,third)!=null)==(n>=7),"spreads from the dead at seven "+n);
        }
    }
    static void Domes()
    {
        foreach(int n in new[]{1,7})
        {
            var t=Yard(OnD(Knows((Art.Dark,n)),Art.Dark),2);var u=t.Hero;
            var far=t.Sim.Spawn(Kind.Kael,2,new(9,0));
            t.Press(Slot.D,new(1,0));t.Wait(12);
            Test(t.Sim.Dusk(u.At)!=null && !t.Sim.Sight(far,u) && t.Sim.Sight(t.Victim,u) && t.Sim.Sight(u,far) && !t.Sim.Sight(t.Victim,t.Sim.Spawn(Kind.Kael,1,new(9,1))),"nobody sees in or out, she does");
            Test((t.Victim.Slow>t.Sim.Now)==(n>=7),"slow within from seven");
            t.Wait(Battle.DuskTime(n));Test(t.Sim.Sight(far,u),"it lifts");
        }
    }
    static void Thefts()
    {
        foreach(int n in new[]{1,4,7,10})
        {
            var t=Yard(OnD(Knows((Art.Steal,n)),Art.Steal),11);
            var foe=t.Sim.Spawn(Kind.Kael,2,new(3,0));
            foe.Input=new(default,new(3,5),Slot.W,Number:1);t.Sim.Advance();t.Wait(30);
            foe.Shield=90;foe.ShieldEnd=t.Sim.Now+300;int rest=Math.Max(foe.Timers[(int)foe.LastCast],t.Sim.Now);
            Test(foe.LastCast==Slot.W,"last skill is known");
            t.Press(Slot.D,foe.At,foe.Id);t.Wait(9);
            Test(foe.Shield==0 && t.Hero.Shield>=90 && t.Hero.Quick>t.Sim.Now && foe.Slow>t.Sim.Now,"shield and pace change hands "+n);
            Test(foe.Timers[(int)Slot.W]>=rest+Battle.StealRest(n)-9,"its last skill rests longer");
        }
        var none=Yard(OnD(Knows((Art.Steal,1)),Art.Steal),11);none.Press(Slot.D);
        Test(none.Hero.LastAttempt.Result==Outcome.NoTarget,"needs somebody in reach");
    }
    static void Phases()
    {
        var t=Yard(null,3);var u=t.Hero;
        t.Press(Slot.Q);t.Wait(30);
        Test(Moon(t)==1,"first phase");
        t.Press(Slot.Q);t.Wait(32);
        Test(Moon(t)==1,"the same hit never counts twice");
        t.Press(Slot.Q);t.Wait(24);
        Test(Moon(t)==2,"the way back counts");
        t.Press(Slot.E);t.Wait(24);
        Test(Moon(t)==3,"full moon "+Moon(t));
        u.At=t.Victim.At-V.UnitX*1.6f;u.Timers[3]=t.Sim.Now+200;
        u.Input=new(default,t.Victim.At,Attack:true,Selected:t.Victim.Id);
        Test(Saw(t,Spark.Knot,14) && Moon(t)==0,"torn by the next strike");
        Test(u.Timers[3]<=t.Sim.Now+1,"step is ready again");
        int Tear(int life)
        {
            var q=Yard(null,1.6f);var f=q.Sim.Make(q.Hero,FieldKind.Phase,q.Victim.At,q.Victim.At,.5f,200);
            f.Target=q.Victim.Id;f.Health=3;q.Victim.Hp=life;
            q.Hero.Input=new(default,q.Victim.At,Attack:true,Selected:q.Victim.Id);q.Wait(12);
            return life-q.Victim.Hp;
        }
        Test(Tear(900)>Tear(3000)+30,"the weaker the target the deeper the tear");
    }
    static void Falls()
    {
        foreach(int n in new[]{1,4,7,10})
        {
            var t=Yard(Knows((Art.Rift,n)),4);
            t.Press(Slot.R);
            Test(t.Hero.Safe>t.Sim.Now+20 && !t.Sim.Hit(t.Victim,t.Hero,50),"cannot be hit in the moon");
            t.Wait(Battle.LeapTime);
            Test(V.Distance(t.Hero.At,new(4,0))<1.4f && t.Victim.Hp<3000,"lands "+t.Hero.At);
            Test((t.Victim.Slow>t.Sim.Now)==(n>=4) && t.Victim.Alive,"slow from four");
            t=Yard(Knows((Art.Rift,n)),4);t.Victim.Hp=(int)(3000*Battle.Verdict(t.Hero))+60;
            t.Press(Slot.R);bool doom=Saw(t,Spark.Doom,Battle.LeapTime);
            Test(doom && !t.Victim.Alive,"execution "+n);
            Test(t.Hero.Souls==1 && t.Sim.Next(t.Hero,Slot.R)==ActionStep.Follow,"one more fall");
            Test((t.Hero.Invisible>t.Sim.Now)==(n>=10),"unseen after it at ten");
        }
        // The circle follows the pointer, then it stands still.
        var seek=Yard(null,20);seek.Press(Slot.R,new(3,0));
        void Point(V at,int ticks){for(int i=0;i<ticks;i++){seek.Hero.Input=new(default,at,Number:seek.Sim.Now+1);seek.Sim.Advance();}}
        Point(new(1,4),Battle.MoonAim);V chosen=seek.Hero.Action.To;
        Test(V.Distance(chosen,new(1,4))<.3f && seek.Hero.At==default,"it follows "+chosen);
        Point(new(-5,0),Battle.LeapTime-Battle.MoonAim);
        Test(V.Distance(seek.Hero.At,chosen)<.1f,"and then stands "+seek.Hero.At);
        // Also when the key was pressed right on herself.
        seek=Yard(null,20);seek.Press(Slot.R,default);Point(new(4,0),Battle.LeapTime);
        Test(V.Distance(seek.Hero.At,new(4,0))<.3f,"from her own feet "+seek.Hero.At);
        // What lies there answers, what lies elsewhere stays.
        int Fall(int blades,bool shade,out Trial t)
        {
            t=Yard(null,4);
            if(shade){t.Press(Slot.W,new(4,1));t.Wait(16);}
            for(int i=0;i<blades;i++)Lay(t,new(4,i==0?.8f:-.8f));
            t.Press(Slot.R,new(4,0));t.Wait(Battle.LeapTime+1);
            return 3000-t.Victim.Hp;
        }
        int bare=Fall(0,false,out _),one=Fall(1,false,out var single),all=Fall(2,true,out var full);
        Test(one>bare*1.2f && all>one*1.2f && all<=bare*(Battle.MoonCap/Battle.MoonCore)+3,$"answers add up to a limit {bare} {one} {all}");
        Test(single.Sim.Phase(single.Hero,single.Victim)?.Health==1 && full.Sim.Phase(full.Hero,full.Victim)?.Health==Battle.FullMoon,"three answers fill the moon");
        Test(full.Sim.InHand(full.Hero)==2 && full.Sim.Shadow(full.Hero)==null,"they are spent");
        var kept=Yard(null,4);Lay(kept,new(-4,0));kept.Press(Slot.R,new(4,0));kept.Wait(Battle.LeapTime+1);
        Test(kept.Sim.InHand(kept.Hero)==1,"a blade outside stays as the way out");
        var away=Yard(Knows((Art.Rift,10)),4);
        away.Press(Slot.R,away.Victim.At);away.Wait(Battle.MoonAim+2);away.Victim.At=new(4,2.8f);away.Wait(50);
        Test(away.Victim.Hp==3000,"walking out avoids the fall");
        var poor=Yard();poor.Hero.Gauge=20;poor.Press(Slot.R);
        Test(poor.Hero.LastAttempt.Result==Outcome.NoPower,"needs its SP");
        poor=Yard(Sheet.Novice(Kind.Nyra));poor.Press(Slot.R);
        Test(poor.Hero.LastAttempt.Result==Outcome.Unlearned,"must be learned");
        var u=poor.Hero;u.Souls=8;u.Reset(default,1,false);Test(u.Souls==4,"death costs half the souls");
    }
    static void Arts()
    {
        foreach(int n in new[]{1,4,7,10})
        {
            var t=Yard(OnD(Knows((Art.Dance,n)),Art.Dance));
            ((Ring)t.Sim.Ground).Ruins=[new(new(4,0),new(.4f,3))];
            t.Press(Slot.D);
            int hits=0,held=0;
            for(int i=0;i<45;i++){hits+=t.Sim.Events.Count(e=>e.Spark==Spark.Contact && e.Actor==0);held=Math.Max(held,t.Victim.Stunned-t.Sim.Now);t.Wait(1);}
            Test(hits==Battle.DanceHits(n),$"dance rank {n} hits {hits}");
            Test(held>30==(n>=7) && Moon(t)==(n>=10?2:1),"dance finish");

            t=Yard(OnD(Knows((Art.Veil,n)),Art.Veil),6);
            var u=t.Hero;u.Rooted=500;
            t.Press(Slot.D);t.Wait(2);
            Test(!t.Sim.Sight(t.Victim,u) && u.Quick>t.Sim.Now,"veiled");
            Test((u.Rooted<=t.Sim.Now)==(n>=4),"cleanse from four");
            Test(Has(t,FieldKind.Mirage)==(n>=7),"decoy from seven");
            u.At=new(4.2f,0);u.Rooted=0;
            u.Input=new(default,t.Victim.At,Attack:true,Selected:t.Victim.Id);
            Test(Saw(t,Spark.Critical,12),"ambush is critical");
            Test(Moon(t)==(n>=10?2:1),"ambush feeds the moon");
        }
        // Three seconds of mist survive blows given and taken. They only flicker.
        var m=Yard(OnD(Knows((Art.Veil,1)),Art.Veil),1.6f);var me=m.Hero;
        m.Press(Slot.D);m.Wait(2);
        m.Sim.Hit(m.Victim,me,20);m.Wait(1);
        Test(me.Invisible>m.Sim.Now+100 && m.Sim.Sight(m.Victim,me),"a hit shows her");
        m.Wait(40);Test(me.Invisible>m.Sim.Now && !m.Sim.Sight(m.Victim,me),"and she is gone again");
        me.Input=new(default,m.Victim.At,Attack:true,Selected:m.Victim.Id);m.Sim.Advance();m.Wait(14);
        Test(m.Victim.Hp<3000 && m.Sim.Sight(m.Victim,me),"striking shows her as well");
        m.Wait(40);Test(me.Invisible>m.Sim.Now && !m.Sim.Sight(m.Victim,me),"but does not end the mist");
        m.Wait(Battle.VeilTime(1));Test(me.Invisible<=m.Sim.Now,"not for ever");
        // Nothing strikes on its own out of the mist.
        m=Yard(OnD(Knows((Art.Veil,1)),Art.Veil),1.6f);m.Press(Slot.D);m.Wait(90);
        Test(m.Victim.Hp==3000,"no attack nobody asked for");
    }
    static void Meters()
    {
        var a=new Trial(Kind.Nyra,Knows((Art.Paws,5)).With(Stat.Agi,90));
        a.Hero.Gauge=10;
        var foe=a.Sim.Spawn(Kind.Kael,2,new(0,1.8f));
        int evaded=0,taken=0;
        for(int i=0;i<900;i++)
        {
            a.Hero.Hp=a.Hero.MaxHp;foe.Input=new(default,a.Hero.At,Attack:true,Selected:0);a.Sim.Advance();
            evaded+=a.Sim.Events.Count(e=>e.Spark==Spark.Elude);
            taken+=a.Sim.Events.Count(e=>e.Spark==Spark.Contact && e.Target==0);
        }
        float share=evaded/(float)(evaded+taken);
        Test(Math.Abs(share-a.Hero.Traits.Flee/100)<.05f,$"flee is a promise, not luck: {share}");
        int slow=(int)MathF.Round(new Trial(Kind.Nyra,Sheet.Novice(Kind.Nyra)).Hero.Traits.Interval),
            fast=(int)MathF.Round(new Trial(Kind.Nyra,Sheet.Novice(Kind.Nyra).With(Stat.Agi,99)).Hero.Traits.Interval);
        Test(fast<slow*.76f,$"AGI speeds the hand {slow} to {fast}");
    }
    static void Precision()
    {
        // Edge of the body, not of its centre.
        foreach(var (offset,hit) in new[]{(.52f,true),(.6f,false)})
        {
            var t=Yard(Sheet.Novice(Kind.Nyra));t.Victim.At=new(2,offset);
            t.Press(Slot.Q,new(4,0));t.Wait(9);
            Test(t.Victim.Hp<3000==hit,$"blade edge {offset}");
        }
        // Moving never stops a cut and a cut never stops moving.
        var m=new Trial(Kind.Nyra);
        for(int i=0;i<12;i++){m.Hero.Input=new(V.UnitY,new(5,0),i==0?Slot.Q:Slot.None,Number:i+1);m.Sim.Advance();}
        Test(m.Hero.At.Y>12*m.Hero.Speed/60*.95f,"no lost step while cutting "+m.Hero.At);
        // Every early press inside the window is honoured on the first legal tick.
        for(int early=1;early<=Battle.NightBuffer-1;early++)
        {
            var t=new Trial(Kind.Nyra,null,8);
            t.Hero.Rooted=0;t.Press(Slot.W,new(3,0));
            int impact=t.Hero.Action.Impact;
            if(impact+1-early<=t.Sim.Now)break;
            t.Time(impact-early);
            t.Press(Slot.R,new(6,0));
            t.Time(impact+1);
            Test(t.Hero.Action.Slot==Slot.R && t.Hero.Action.Start==impact+1,$"buffer {early}");
            Test(V.Distance(t.Hero.At,t.Hero.Action.Origin)<.001f,"leap starts where she stands");
        }
        // A basic attack that was started in range lands on a runner.
        var r=new Trial(Kind.Nyra,null,2.3f);r.Victim.NextThink=int.MaxValue;
        r.Hero.Input=new(default,r.Victim.At,Attack:true,Selected:r.Victim.Id);r.Sim.Advance();
        for(int i=0;i<8;i++){r.Victim.At+=new V(.1f,0);r.Sim.Advance();}
        Test(r.Victim.Hp<3000,"committed hand hits");
        // Stutter step: after the hit the feet are free at once.
        r=new(Kind.Nyra);r.Victim.NextThink=int.MaxValue;
        r.Hero.Input=new(default,r.Victim.At,Attack:true,Selected:r.Victim.Id);r.Sim.Advance();
        r.Time(r.Hero.Action.Impact+1);V spot=r.Hero.At;
        r.Hero.Input=new(-V.UnitX,default);r.Sim.Advance();r.Hero.Input=new(-V.UnitX,default);r.Sim.Advance();
        Test(r.Hero.At.X<spot.X-.05f,"immediate step after the hit");
        // Two runs of the same input are identical.
        string Run()
        {
            var t=new Trial(Kind.Nyra);
            for(int i=0;i<600;i++)
            {
                var slot=(i%37) switch {0=>Slot.Q,9=>Slot.E,17=>Slot.W,22=>Slot.A,26=>Slot.D,29=>Slot.F,31=>Slot.R,34=>Slot.S,_=>Slot.None};
                t.Hero.Input=new(new(MathF.Sin(i*.1f),MathF.Cos(i*.07f)),t.Victim.At,slot,i%2==0,i+1,t.Victim.Id);t.Sim.Advance();
            }
            return $"{t.Hero.At} {t.Victim.Hp} {t.Hero.Gauge} {t.Sim.Fields.Count}";
        }
        Test(Run()==Run(),"deterministic");
    }
    static void SheetTravels()
    {
        using var store=new Archive(":memory:");
        var world=new Realm(store);
        var p=world.Enter(Identity(),"Nyra",Kind.Nyra);
        Test(p.Data.Build==Sheet.Novice(Kind.Nyra) && p.Data.Versus==Sheet.Veteran(Kind.Nyra),"new character");
        world.Advance(p,300);
        var better=Mastery.Suggest(p.Data,0);
        Test(better!=p.Data.Build && Mastery.CanLearn(p.Data,better,out _),"points to spend");
        world.Submit(p,new(new(default,default,Number:1),new(Verb.Build,Build:better)));world.Step();
        Test(p.Body.Build==better && p.Data.Build==better,"learned in town");
        world.Submit(p,new(new(default,default,Number:2),new(Verb.Build,Build:Sheet.Veteran(Kind.Nyra))));world.Step();
        Test(p.Body.Build==better,"cannot claim more than earned");
        var copy=Wire.Read([..Wire.Public(world,[]),..Wire.Private(p)]);
        Test(copy.Me.Build==better && copy.Me.Traits==p.Body.Traits && copy.Me.MaxHp==p.Body.MaxHp,"sheet over the wire");
        var submitted=Wire.ReadOrder(Wire.Submit(new(new(default,default,Number:3),new(Verb.Build,Build:better))));
        Test(submitted.Request.Build==better,"sheet in a request");
        store.Save(world.Data);
        var saved=store.Read().Heroes.Values.First(h=>h.Kind==Kind.Nyra);
        Test(saved.Build==better && saved.Experience==300,"sheet in a save");
    }
}
internal static partial class Checks
{
    // Damage per second of a scripted fight outside the arena. Early and
    // grown sheets have to stay inside the range of the other classes.
    internal static void FieldPower()
    {
        float Rate(Kind kind,Loadout kit)
        {
            var sim=new Battle{Adventure=true};
            var u=sim.Spawn(kind,1,default,kit);
            var v=sim.Spawn(Kind.Trainer,2,new(4,0));v.Hp=v.MaxHp=1000000;
            const int time=2400;
            for(int i=0;i<time;i++)
            {
                v.NextThink=int.MaxValue;u.Hp=u.MaxHp;
                u.Input=Tactics.Fight(sim,u,v) with {Number=i+1};
                sim.Advance();
            }
            return (v.MaxHp-v.Hp)*60f/time;
        }
        float weakest=float.MaxValue,strongest=0;
        foreach(var kind in new[]{Kind.Kael,Kind.Iven,Kind.Liora,Kind.Orren,Kind.Fenna,Kind.Tamo})
        {
            float early=Rate(kind,new(0,0,0,0,1)),grown=Rate(kind,Loadout.Template(0));
            Console.WriteLine($"{kind,-6} {early,6:F1} {grown,6:F1}");
            weakest=MathF.Min(weakest,early);strongest=MathF.Max(strongest,grown);
        }
        for(int xp=0;xp<=Sheet.XpCap;xp+=xp<720?120:680)
            Console.WriteLine($"Nyra {xp,5} L{Sheet.Base(xp),-3} {Rate(Kind.Nyra,Sheet.Suggest(Sheet.Novice(Kind.Nyra),xp)),6:F1}");
        float first=Rate(Kind.Nyra,Sheet.Novice(Kind.Nyra)),last=Rate(Kind.Nyra,Sheet.Veteran(Kind.Nyra));
        Console.WriteLine($"FIELD_POWER {weakest:F1}..{strongest:F1}  Nyra {first:F1}..{last:F1}");
    }
}
