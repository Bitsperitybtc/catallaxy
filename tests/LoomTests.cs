#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static Trial LoomAt(float x=4.6f,Loadout? build=null)
    {
        var t=new Trial(Kind.Iven,build??new Loadout(0,0,0,2,3),x);
        t.Victim.Stunned=1800;
        return t;
    }

    static void ThreadEdge()
    {
        foreach(float side in new[]{-1f,1f})
        foreach(float edge in new[]{-.002f,0f,.002f})
        foreach(bool immune in new[]{true,false})
        {
            var t=LoomAt();
            var v=t.Victim;var u=t.Hero;
            if(immune)v.Immune=200;
            v.At=new(v.At.X,side*(.71f+edge));
            t.Press(Slot.E,new(7,0));
            t.Time(25);
            Test(v.Hp==(edge<=0?2948:3000),"straight thread boundary");
            t.Press(Slot.Q,new(8,0));
            t.Time(49);
            Test(t.Sim.Next(u,Slot.Q)==ActionStep.Follow,"remote shot prepared");
            int hp=v.Hp;
            t.Press(Slot.Q,v.At);
            Test(u.Action.Origin==new V(7,0) && u.Action.Direction.X<-.9f && u.Action.Impact==55,"aim from the stone");
            t.Time(55);
            Test(t.Sim.Shots.Any(s=>s.Kind==ShotKind.EchoShard && s.Source==Slot.Q && s.Velocity.X<0),"real second shot");
            while(t.Sim.Now<69 && v.Hp==hp)t.Wait(1);
            Test(hp-v.Hp==52,"echo damage");
            bool pin=edge<=0 && !immune;
            Test((v.Rooted==t.Sim.Now+32)==pin,"bind only a target touching the thread");
            Test(t.Sim.Events.Any(e=>e.Spark==Spark.Pin && e.Target==v.Id)==pin,"pin feedback");
            Test(t.Sim.Next(u,Slot.Q)==ActionStep.First && u.Timers[(int)Slot.Q]==81,"one echo, original cooldown");
        }
        foreach(string escape in new[]{"dodge","out","expired","spent","evaded"})
        {
            var t=LoomAt();var u=t.Hero;
            t.Victim.At=new(4.6f,.68f);
            t.Press(Slot.E,new(7,0));t.Time(25);t.Press(Slot.Q,new(9,0));t.Time(51);
            int hp=t.Victim.Hp;
            if(escape=="expired")
            {
                t.Time(81);
                Test(t.Sim.Next(u,Slot.Q)==ActionStep.First && t.Sim.Owned(u,FieldKind.Prism)==null,"no stale follow");
                continue;
            }
            if(escape=="out")u.At=new(-7.01f,0);
            t.Press(Slot.Q);
            if(escape=="dodge")t.Victim.Safe=85;
            if(escape=="evaded")t.Victim.At=new(4.6f,-.5f);
            if(escape=="out")Test(u.LastAttempt.Result==Outcome.Gap && t.Sim.Next(u,Slot.Q)==ActionStep.Follow,"outside control, not spent");
            if(escape=="spent")u.At=new(-7.01f,0);
            t.Time(68);
            Test(t.Victim.Hp==hp && t.Victim.Rooted==0,$"escape echo {escape}");
        }
    }

    static void TwoHands()
    {
        var t=LoomAt();
        var u=t.Hero;
        Test(Battle.StoneCharges(u,0)==2,"two charges at rest");
        t.Press(Slot.W,new(3,2));t.Time(7);
        Test(Battle.StoneCharges(u,7)==1 && u.StoneRefill==99,"first charge");
        t.Press(Slot.W,new(6,-2));
        Test(u.LastAttempt.Result==Outcome.Buffered && u.Queue?.Earliest==17,"buffer second inscription");
        t.Time(17);
        Test(u.Action.Start==17 && u.Action.Slot==Slot.W && Battle.StoneCharges(u,17)==0,"spend buffered charge");
        t.Press(Slot.W,new(3,0));
        Test(u.LastAttempt.Result==Outcome.Cooldown && u.Queue==null,"cannot issue a third");
        t.Time(33);
        Test(t.Sim.Pattern(u,Slot.E,new(1,1))==new Loom(new(3,2),new(6,-2),2),"stable pair");
        for(int i=34;i<=210;i++)
        {
            t.Time(i);
            Test(Battle.StoneCharges(u,i)==(i<99?0:i<197?1:2),"sequential recharge");
        }

        foreach(var key in new[]{Slot.W,Slot.Q})
        {
            t=LoomAt(11);u=t.Hero;
            var target=new V(6,0);
            t.Press(key,target,move:V.UnitY);
            int impact=u.Action.Impact;
            while(t.Sim.Now<impact)
            {
                u.Input=new(V.UnitY,new(-3,4));
                t.Wait(1);
            }
            Test(u.At.Y>.5f && u.At.Y<.9f && Battle.FreeFeet(u,t.Sim.Now),"sidestep during windup");
            if(key==Slot.Q)
            {
                var shot=t.Sim.Shots.Single();
                Test(Battle.LineDistance(target,u.At,u.At+shot.Velocity*27)<.001f,"moving release traverses reserved aim point");
            }
            else Test(t.Sim.Stone(u)?.A==target,"inscribe at click, not release position");
        }
    }

    static void EchoBudget()
    {
        foreach(bool early in new[]{true,false})
        {
            var t=LoomAt(11,new(2,0,0,0,4));var u=t.Hero;
            t.Rune(new(2,0));t.Rune(new(8,0));
            t.Press(Slot.Q);t.Wait(14);
            Test(t.Sim.Owned(u,FieldKind.Prism) is {Power:52,A.X:2},"first bounce");
            if(early)t.Press(Slot.Q,new(2,-5));
            t.Wait(15);
            var p=t.Sim.Owned(u,FieldKind.Prism);
            Test(early?p==null:p is {Power:79,A.X:8},"fire now or wait for second bounce");
            Test(t.Sim.Owned(u,FieldKind.Prism,1)==null,"only one extra shot");
            t.Wait(9);
            Test(t.Victim.Hp==2859,"original shard remains independent");
        }
        foreach(int stones in new[]{0,1})
        {
            var t=LoomAt(11,new(0,0,0,0,1));var u=t.Hero;
            if(stones>0)t.Rune(new(8,0));
            t.Press(Slot.Q);t.Wait(12);t.Press(Slot.D);t.Wait(21);
            Test(u.TagEnd>t.Sim.Now && !t.Sim.Shots.Any(s=>s.Child),"previous shot cannot steal prism");
            t.Wait(24);t.Press(Slot.Q);t.Wait(stones==1?25:8);
            Test(u.TagEnd==0 && t.Sim.Shots.Count(s=>s.Child)==2,"fan from staff or stone");
        }
    }

    static void TwoCharges()
    {
        foreach(bool quick in new[]{true,false})
        {
            var t=LoomAt(10.3f,Loadout.Template(2));var u=t.Hero;
            t.Rune(new(7.7f,0));
            var enemy=t.Sim.Spawn(Kind.Iven,2,new(-4.65f,0));
            int start=t.Sim.Now;
            enemy.Input=new(default,u.At,Slot.Q);
            t.Press(Slot.Q);
            t.Time(start+9);
            t.Press(Slot.D,new(-1,0));
            t.Time(start+17);
            Test(t.Sim.Owned(u,FieldKind.Prism) is {Power:65} && u.Timers[(int)Slot.Q]>t.Sim.Now,"ward before refraction");
            if(quick)t.Press(Slot.Q,enemy.At);
            t.Time(start+28);
            Test(t.Sim.Owned(u,FieldKind.Prism) is {Power:52} && t.Sim.Owned(u,FieldKind.Prism,1)==null,
                "refraction reseeds or replaces the ward echo");
            t.Time(start+36);
            Test(enemy.MaxHp-enemy.Hp==(quick?65:0),"first echo power locked at windup");
            t.Press(Slot.Q);t.Time(start+50);
            Test(t.Victim.Hp==3000-76-52 && t.Sim.Next(u,Slot.Q)==ActionStep.First &&
                u.Timers[(int)Slot.Q]==start+56,"both echoes share the ordinary cooldown");
        }
    }

    static void OpenAngle()
    {
        foreach(float side in new[]{-1f,1f})
        {
            var t=LoomAt(8,Loadout.Template(2));var u=t.Hero;
            t.Victim.At=new(8,side*1.67f);
            t.Rune(new(4,0));t.Press(Slot.Q,new(9,0));
            t.Wait(24);
            Test(t.Victim.Hp==3000 && Math.Abs(t.Sim.Shots.Single().Velocity.Y)<.001f,
                "a lone stone cannot choose an opponent");
            t.Press(Slot.Q);t.Wait(16);
            Test(t.Victim.Hp==2948,"manually aiming from that stone can hit");
            t=LoomAt(5,Loadout.Template(2));u=t.Hero;
            var at=new V(5,side*1.28f);
            t.Press(Slot.W,at);t.Time(13);
            Test(t.Victim.Slow==37 && t.Victim.Revealed==145,"rim pulse and alarm independent");
            t.Time(37);
            Test(t.Victim.Slow==37,"rim cannot renew itself");
            t.Victim.At+=V.UnitX*5;t.Wait(20);t.Victim.At-=V.UnitX*5;t.Wait(21);
            Test(t.Victim.Slow==37 && t.Victim.Revealed==145,"re-entering the same stone is safe");
            t.Press(Slot.W,at);t.Wait(12);
            Test(t.Victim.Slow==t.Sim.Now+24 && t.Victim.Revealed==t.Sim.Now+132,"new stone arms both again");
        }
    }

    static void LoomShapes()
    {
        foreach(int n in new[]{0,1,2})
        foreach(var slot in new[]{Slot.E,Slot.R})
        foreach(var kit in new[]{new Loadout(0,0,0,0,1),Loadout.Template(0),Loadout.Template(1),Loadout.Template(2)})
        {
            var t=LoomAt(5,kit);var u=t.Hero;
            if(n>0)t.Rune(new(3,0));
            if(n>1)t.Rune(new(7,0));
            t.Victim.Hp=3000;
            V aim=new(7,0);
            if(n==0 && slot==Slot.R)aim=new(5,0);
            var plan=t.Sim.Pattern(u,slot,aim);
            t.Press(slot,aim);
            Test(u.Action.Charge==n && u.Action.Origin==plan.A && u.Action.Goal==plan.B,"preview is the committed shape");
            t.Time(u.Action.Impact);
            if(slot==Slot.E)
            {
                var f=t.Sim.ActiveThread(u)!;
                Test(t.Sim.Stones(u)==Math.Min(2,n+1) && f.A==plan.A && f.B==plan.B && f.Radius==Battle.ThreadWidth(n),"thread width");
                Test(3000-t.Victim.Hp==(n==0?52:n==1?71:88),"thread power");
                continue;
            }
            Test(t.Sim.Stones(u)==0,"committed stones spent");
            int full=kit.A==4?305:kit.B==4?148:kit.C==4?64:228;
            int force=(full*(n==0?57:n==1?79:100)+50)/100;
            if(kit.C==4)
            {
                var dome=t.Sim.Owned(u,FieldKind.Dome)!;
                Test(dome.Power==force && dome.Health==185 && dome.A==plan.Center,"shield power and shared core");
                t.Wait(35);t.Press(Slot.R,-aim);
                Test(u.Action.Step==ActionStep.Follow && u.Action.Origin==plan.Center,"early collapse commits core position");
                t.Wait(21);Test(t.Victim.Hp==3000,"22 ticks to evade");
                t.Wait(1);Test(t.Victim.Hp==2888 && t.Sim.Owned(u,FieldKind.Dome)==null,"empty core shatters");
                continue;
            }
            if(kit.A==4){t.Wait(25);Test(t.Victim.Hp==3000,"delayed impact");t.Wait(1);}
            if(kit.B==4)t.Wait(40);
            Test(3000-t.Victim.Hp==force,$"power {kit} stones {n} expected {force} got {3000-t.Victim.Hp}");
        }
        foreach(var slot in new[]{Slot.E,Slot.R})
        {
            var t=LoomAt(11,Loadout.Template(1));var u=t.Hero;
            var stone=t.Rune(new(7,0));
            t.Press(Slot.Q);t.Wait(13);
            t.Press(slot,new(7,6));var at=stone.A;
            t.Time(u.Action.Impact);
            Test(stone.A==at && at.X==7,"an older shard cannot move a committed inscription");
            Test(t.Sim.Stones(u)==(slot==Slot.E?2:0),"after reserved shot");
        }
    }
    sealed class Shutter : IGround
    {
        public bool Closed;
        public bool Visible(V from,V to)=>!Closed || (from.X<3)==(to.X<3);
        public V Path(Unit u,V from,V to)=>Visible(from,to)?to:from;
        public bool Hook(V at,out V anchor){anchor=default;return false;}
    }
    static void EchoSight()
    {
        var gate=new Shutter();
        var sim=new Battle(gate);
        var u=sim.Spawn(Kind.Iven,1,V.Zero,new(0,0,0,0,1));
        var v=sim.Spawn(Kind.Trainer,2,new(8,3));v.Stunned=200;
        u.Input=new(default,new(7,0),Slot.W);
        while(sim.Now<24)sim.Advance();
        u.Input=new(default,V.UnitX,Slot.Q);
        while(sim.Now<50)sim.Advance();
        Test(sim.Next(u,Slot.Q)==ActionStep.Follow,"stone found before gate closed");
        gate.Closed=true;
        Test(sim.Stones(u)==0 && sim.Pattern(u,Slot.E,new(8,0)).B==u.At,"wall occludes stone and aim");
        u.Input=new(default,v.At,Slot.Q);sim.Advance();
        Test(u.LastAttempt.Result==Outcome.Gap && sim.Next(u,Slot.Q)==ActionStep.Follow,"no remote shot through gate");
        gate.Closed=false;
        u.Input=new(default,v.At,Slot.Q);sim.Advance();
        while(sim.Now<57)sim.Advance();
        Test(sim.Shots.Any(s=>s.Kind==ShotKind.EchoShard),"echo released on far side");
        gate.Closed=true;
        int hp=v.Hp;
        while(sim.Now<72)sim.Advance();
        Test(hp-v.Hp==52,"sight from flying projectile, not caster");
    }

    static void OtherInks()
    {
        var t=LoomAt(6,Loadout.Template(2));var u=t.Hero;
        var stone=t.Rune(new(4.2f,0));
        t.Press(Slot.F,new(9,0));
        Test(u.At.X==3.2f && t.Sim.Stone(u)==stone && t.Sim.Stone(u,1)?.A==V.Zero,"short rift leaves a stone and never consumes a different one");
        t=LoomAt(6,Loadout.Template(2));u=t.Hero;
        t.Rune(new(6,2));t.Press(Slot.F,new(7.5f,2));
        Test(u.At==new V(6,2) && t.Sim.Stones(u)==0,"long rift consumes exact stone");
        t=LoomAt(2,Loadout.Template(0));u=t.Hero;
        t.Press(Slot.F);t.Wait(27);
        Test(t.Victim.Hp==2952 && t.Sim.Stones(u)==1,"verdichtung opens a lane without stones");
        t=LoomAt(2,Loadout.Template(1));u=t.Hero;
        t.Press(Slot.F);t.Wait(8);
        Test(t.Victim.Hp==2963 && t.Victim.At.X>3.9f,"reverse without prep is a close escape");
        foreach(float side in new[]{-1f,1f})
        {
            t=LoomAt(11,Loadout.Template(1));u=t.Hero;
            t.Press(Slot.D,new(3,side*.4f));t.Time(21);t.Press(Slot.Q);t.Wait(16);
            Test(t.Sim.Shots.Single().At.Y*side>1.5f && t.Sim.Next(u,Slot.Q)==ActionStep.Follow,"steer either way and bank shot");
        }
        t=LoomAt(5,Loadout.Template(2));u=t.Hero;
        var enemy=t.Sim.Spawn(Kind.Iven,2,new(-6,0));
        t.ThrowAt(enemy,default);
        t.Press(Slot.D,new(-1,0));t.Time(24);
        Test(u.Shield==38 && u.Hp==u.MaxHp && u.Stats.Absorbed==76,"ward protects now");
        Test(t.Sim.Next(u,Slot.Q)==ActionStep.Follow && t.Sim.Owned(u,FieldKind.Prism)?.Power==65,"catch gives echo with Q initially ready");
        t.Press(Slot.Q,enemy.At);t.Time(47);
        Test(enemy.Hp==enemy.MaxHp-65 && u.Timers[(int)Slot.Q]==0,"catch is extra shot");
        foreach(bool broken in new[]{true,false})
        {
            t=LoomAt(5,Loadout.Template(2));u=t.Hero;
            t.Press(Slot.R);t.Time(49);
            var core=t.Sim.Owned(u,FieldKind.Dome)!;
            int n=broken?3:1;
            for(int i=0;i<n;i++)
            {
                var caster=t.Sim.Spawn(Kind.Iven,2,new(5,i%2==0?6:-6));
                t.ThrowAt(caster,core.A);
                if(i==0)t.Time(82);
            }
            t.Time(84);
            Test(core.Health==109,"one shot absorbed before shatter");
            t.Press(Slot.R);t.Wait(22);
            Test(t.Victim.Hp==(broken?3000:2850),"destroying the core interrupts shatter, otherwise absorbed energy counts");
            Test(t.Sim.Owned(u,FieldKind.Dome)==null && t.Sim.Next(u,Slot.R)!=ActionStep.Follow,"cannot repeat shatter");
        }
    }

    static void LoomWire()
    {
        using var db=new Archive(":memory:");
        var world=new Realm(db);
        var p=world.Enter(Identity(),"Eibe",Kind.Iven);
        var u=p.Body;
        u.StoneRefill=60;u.TagEnd=402;u.Timers[(int)Slot.W]=11;
        world.Sim.Fields.Add(new(){Kind=FieldKind.Strand,Owner=u.Id,Source=Slot.E,End=65});
        world.Sim.Fields.Add(new(){Kind=FieldKind.Prism,Owner=u.Id,Source=Slot.D,End=35,Power=65,A=u.At});
        world.Sim.Shots.Add(new(){Kind=ShotKind.EchoShard,Source=Slot.Q,Owner=u.Id,Power=52,End=151});
        var entry=Wire.Read(Wire.Public(world,world.Sim.Events).Concat(Wire.Private(p)).ToArray());
        var copy=entry.Me;
        Test(copy.TagEnd==402 && copy.StoneRefill==60 && Battle.StoneCharges(copy,10)==0 &&
            Battle.StoneCharges(copy,11)==1 && Battle.StoneCharges(copy,60)==2,"wire and local recharge agree");
        Test(entry.Sim.ActiveThread(copy)!=null && entry.Sim.Owned(copy,FieldKind.Prism)?.Source==Slot.D &&
            entry.Sim.Shots.Any(s=>s.Source==Slot.Q && s.Kind==ShotKind.EchoShard),"sources survive server snapshot");
        copy.Reset(default,1,false);
        Test(copy.TagEnd==0 && copy.StoneRefill==0 && Battle.StoneCharges(copy,2)==2,"training reset");
    }

    static void RearGuard()
    {
        foreach(bool trained in new[]{false,true})
        foreach(bool watchingStone in new[]{false,true})
        {
            var t=LoomAt(11);var u=t.Hero;
            var at=new V(7,0);
            t.Rune(at);
            var orren=t.Sim.Spawn(Kind.Orren,2,new(3.2f,1.35f),new Loadout((byte)(trained?1:0),0,0,2,3));
            t.Press(Slot.Q,at);
            t.Time(76);
            orren.Input=new(default,watchingStone?at:u.At,Slot.W);
            t.Press(Slot.Q,orren.At);
            int loss=watchingStone?trained?0:13:52;
            bool matched=false;
            while(t.Sim.Now<102)
            {
                t.Wait(1);
                foreach(var e in t.Sim.Events)
                    if(e.Spark==Spark.Contact && e.Target==orren.Id)
                        matched=e.Direction.X<-.9f && e.Step==(int)ActionStep.Follow && e.Slot==Slot.Q;
            }
            Test(orren.MaxHp-orren.Hp==loss,$"Orren faces {(watchingStone?"echo":"mage")}, catch={trained}, loss={orren.MaxHp-orren.Hp}");
            Test(orren.Stats.Absorbed==52-loss,"guard faces the incoming ray");
            Test(matched==(loss!=0),"reaction pushes away from the actual impact");
        }
    }

    static void PredictBends()
    {
        var path=new PathPart[6];
        int contacts=0,angles=0,steps=0;
        foreach(float turn in new[]{-1.42f,-.79f,-.5f,-.18f,0,.24f,.46f,.65f,.91f,1.37f,1.81f,2.4f,2.78f,3.03f})
        foreach(var kit in new[]{new Loadout(0,0,0,2,3),Loadout.Template(0),Loadout.Template(1),Loadout.Template(2)})
        {
            var t=LoomAt(11,kit);var u=t.Hero;
            t.Victim.Hidden=true;
            var ray=Battle.Rotate(V.UnitX,turn);
            t.Rune(ray*3);t.Rune(ray*7+Battle.Side(ray)*2.1f);
            V aim=ray*9;
            int n=t.Sim.PredictShard(u,aim,path);
            Test(n>=2 && path[n-1].Lens==null && path[0].From==u.At,"at least one lens");
            var snapshot=t.Sim.Pattern(u,Slot.E,aim);
            Test(snapshot.Stones==2 && (snapshot.A-ray*3).Length()<.0001f,"aim never changes world state");
            t.Press(Slot.Q,aim);
            int pivot=0;
            while(t.Sim.Now<165)
            {
                t.Wait(1);
                if(t.Sim.Shots.Count==0)continue;
                var shot=t.Sim.Shots.Single();
                var segment=path[pivot];
                Test(Battle.LineDistance(shot.At,segment.From,segment.To)<.00015f,"point on forecast segment");
                steps++;
                if(segment.Lens!=null && V.DistanceSquared(segment.To,shot.At)<.0000001f)
                {
                    contacts++;
                    Test(V.Distance(segment.Pivot,t.Sim.Stone(u,pivot)!.A)<.0001f,"projected pivot");
                    pivot++;
                }
            }
            Test(pivot==n-1,"every predicted bend reached");
            angles++;
        }
        Console.WriteLine($"OPTICS_OK cases={angles} steps={steps} lenses={contacts} guards=4");
    }

    internal static void LoomTests()
    {
        int initial=checks;
        ThreadEdge();
        TwoHands();
        EchoBudget();
        TwoCharges();
        OpenAngle();
        LoomShapes();
        EchoSight();
        OtherInks();
        LoomWire();
        RearGuard();
        PredictBends();
        Console.WriteLine($"LOOM_OK checks={checks-initial}");
    }
}
