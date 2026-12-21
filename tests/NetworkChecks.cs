#nullable enable
using System;
using System.Linq;
using System.IO;
using System.Threading;
using System.Diagnostics;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    public static void WireContract()
    {
        using var r=new Route();
        var p=r.Host;var twin=r.Rider;
        var o=r.Open(p);
        r.Act(twin,Verb.Inspect,o.Id);
        r.Act(p,Verb.None,slot:Slot.Q);r.Wait(11);
        var world=r.World;
        var packet=Wire.Public(world,world.Sim.Events).Concat(Wire.Private(twin)).ToArray();
        var copy=Wire.Read(packet);
        Test(copy.Sim.Now==world.Time && copy.Sim.Actors.Count==world.Sim.Actors.Count,"snapshot at tick");
        Test(copy.People.Offers.Single().Id==o.Id && copy.Sim.Shots.Single().Velocity==world.Sim.Shots.Single().Velocity,"effects roundtrip");
        Test(copy.Me.At==twin.Body.At && copy.You.Preview==o.Id && copy.You.Data.Name=="Kael","private profile roundtrip");
        Test(packet.AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes(r.First))==-1,"ticket is private");
        var msg=new Message(new(V.UnitX,V.UnitY,Slot.Q,Number:43),new(Verb.Chat,71,1,new(-2,3),Loadout.Template(2),"Brückenhain"));
        Test(Wire.ReadOrder(Wire.Submit(msg))==msg,"command roundtrip");
        var scoped=Wire.ReadOrder(Wire.Submit(msg,103),out long id);
        Test(scoped==msg && id==103,"command carries round number");
        var visual=new Playback();visual.Receive(copy);visual.Step(new(V.UnitX,default,Number:24),true);
        Test(visual.Frame!.Me.At.X>twin.Body.At.X,"predicted move");
        var again=Wire.Read(packet);again.Me.At=new(1,1);
        visual.Receive(again);
        Test(V.Distance(visual.Frame.Me.At,new(1,1))<.2f,"correct after jump");
        var walk=new Playback();
        var delayed=Wire.Read(packet);
        var here=delayed.Me.At;
        walk.Receive(delayed);
        int sequence=delayed.You.Ack;
        var goal=here+V.UnitY*6;
        for(int i=1;i<=75;i++)
            walk.Step(new(V.UnitY,goal,Number:sequence+i),i==1);
        Test(V.Distance(here,delayed.Me.At) is >.3f and <1.2f,"prediction stops short of speculative arrival");
        var restore=Wire.Read(packet);
        walk.Receive(restore);
        Test(V.Distance(restore.Me.At,here)<1.2f,"reconciliation cannot replay a long gap");
        var shore=Wire.Read(packet);
        shore.Me.At=Lake.Landing;
        walk.Receive(shore);
        Test(shore.Me.At==Lake.Landing,"old steps cannot transfer between shores");
        Console.WriteLine($"OK  protocol v{Wire.Version}, {packet.Length} bytes, independent private and shared state");
    }

    // The client has not heard that a duel ended. It is still sending
    // motion AND an action edge for the old map, with a pending prediction.
    // The host and the renderer must independently retire that last input.
    public static void LeaveArena()
    {
        using var db=new Archive(":memory:");
        var realm=new Realm(db){LobbyTicks=4};
        using var host=new Host(realm,0);
        using var client=new Client(host.Port,new Login(Wire.Version,Identity(),"Aduin",Kind.Kael));
        void Until(Func<bool> ready,bool pump=true)
        {
            for(int i=0;i<400 && !ready();i++)
            {
                host.Step();
                if(pump)client.Pump();
                Thread.Sleep(1);
            }
            Test(ready(),"network deadline for arena");
        }
        Until(()=>client.Latest!=null);
        var p=realm.Players[client.Latest!.Me.Id];
        V hearth=p.Body.At;
        client.Push(new(new(default,default,Number:1),new(Verb.Duel,Index:War.West)));
        Until(()=>realm.Match?.Launched==true && client.Latest!.Arena!=0);
        long old=realm.Match!.Id;
        var visual=new Playback();visual.Receive(client.Latest!);
        var drift=new Order(V.UnitX,V.UnitX,Number:2);
        visual.Step(drift,true);client.Push(new(drift));
        Until(()=>p.Ack>=2,false);
        // End on the next step so the last held movement would still repeat.
        realm.Match!.Entries.Single(x=>x.Bot).Body.Hp=0;
        host.Step();
        Test(!p.InBattle && realm.Match==null && client.Latest!.Arena==old,"round ended before notification");
        host.Step();
        Test(p.Body.At==hearth,"previous repeated input stays on old map");
        client.Push(new(new(V.UnitX,V.UnitX,Slot.Q,Number:3),new(Verb.Duel,Index:War.West)));
        Until(()=>p.Ack>=3,false);
        Test(p.Body.At==hearth && !p.InBattle && p.Body.Action.Ready && realm.Match==null,"stale cast, join and movement neutralized");
        Until(()=>client.Latest!.Arena==0 && client.Latest!.You.Ack>=3);
        var next=client.Latest!;
        next=next with {You=next.You with {Ack=1}};
        visual.Receive(next);
        visual.Step(new(default,default,Number:4),true);
        Test(visual.Frame!.Me.At==hearth,"do not replay unacknowledged movement into town");
        client.Push(new(new(V.UnitX,V.UnitX,Number:5)));
        Until(()=>p.Ack==5);
        Test(p.Body.At.X>hearth.X,"fresh movement accepted immediately");
        // Queue three commands before the next host step. The short attack
        // and its stop must both survive ordinary movement coalescing.
        client.Push(new(new(default,hearth+V.UnitX*5,Attack:true,Number:6,Edge:InputEdge.Attack)));
        client.Push(new(new(default,hearth,Number:7,Edge:InputEdge.Stop)));
        client.Push(new(new(-V.UnitX,hearth,Number:8)));
        Until(()=>p.Ack>=6);
        Test(p.Ack==6 && p.Body.Action.Slot==Slot.Basic,"tap survives a newer movement packet");
        Until(()=>p.Ack>=7);
        Test(p.Ack==7 && p.Body.Action.Ready,"explicit stop before coalescible motion");
        V before=p.Body.At;
        Until(()=>p.Ack>=8);
        Test(p.Body.At.X<before.X,"walk after cancellation");
        Console.WriteLine($"TRANSFER_OK arena={old} home={hearth} ack={p.Ack} v={Wire.Version}");
    }

    public static void NetworkRound()
    {
        LeaveArena();
        MovingWhileWriting();
        SendWhileWriting();
        using var db=new Archive(":memory:");
        var realm=new Realm(db);
        using var host=new Host(realm,0);
        var kael=new Login(Wire.Version,Identity(),"Aduin",Kind.Kael);
        var iven=new Login(Wire.Version,Identity(),"Eira",Kind.Iven);
        var loss=new Conditions(73);
        using var a=new Client(host.Port,kael,loss);
        using var b=new Client(host.Port,iven,new Conditions(37));
        int seq=0;
        var timer=Stopwatch.StartNew();
        var motion=new Playback();
        void Tick(Slot slot=Slot.None,Request command=default,Request other=default,V move=default)
        {
            seq++;
            var input=new Order(move,V.UnitX,slot,Number:seq);
            a.Push(new(input,command));b.Push(new(new(default,default,Number:seq),other));
            host.Step();
            bool changed=a.Pump();
            if(changed)motion.Receive(a.Latest!);
            motion.Step(input,changed);
            b.Pump();
            int ms=(int)(seq*1000L/60-timer.ElapsedMilliseconds);
            if(ms>0)Thread.Sleep(ms);
        }
        for(int i=0;i<43;i++)Tick();
        Test(realm.Connected==2 && a.Latest!=null && b.Latest!=null,"two clients");
        int uid=a.Latest!.You.Id;
        int start=realm.Time;
        Tick(Slot.W);
        for(int i=0;i<24;i++)Tick();
        var accepted=a.Latest!.Me.LastAttempt;
        Test(accepted.Result==Outcome.Started && accepted.Started-accepted.Arrived<=1,"reaction on receipt");
        Test(accepted.Started>start,"link latency is separate");
        Console.WriteLine($"Guard: submit={start} authority={accepted.Arrived} action={accepted.Started}, half-trip {(accepted.Arrived-start)*1000.0/60:F1} ms");
        // Whichever socket joins first gets the western spawn. Walk across
        // the plaza beside the other player in either case, inside the 4m offer.
        V walk=V.UnitY;
        var origin=a.Latest.Me.At;
        for(int i=0;i<20;i++)Tick(move:walk);
        for(int i=0;i<43;i++)Tick();
        Test(V.Distance(a.Latest!.Me.At,realm.Players[uid].Body.At)<.01f,"prediction converges");
        Test(b.Latest!.Sim.At(uid)!.At==realm.Players[uid].Body.At,"remote movement converges");
        var visitor=realm.Players[uid].Body;
        var artist=realm.Players[b.Latest!.You.Id].Body;
        float gap=V.Distance(visitor.At,artist.At);
        Test(V.Distance(visitor.At,origin)>.65f && gap<4,"traveller moved into range");
        Console.WriteLine($"Offer distance {gap:F3}m from {artist.At} to {visitor.At}");
        Tick(other:new(Verb.Service));
        for(int i=0;i<150;i++)Tick();
        var id=a.Latest!.People.Offers.Single().Id;
        Tick(command:new(Verb.Inspect,id));for(int i=0;i<20;i++)Tick();
        Test(a.Latest!.You.Preview==0 && a.Latest.You.Hint.Contains("Kampf"),"no travel while recently in combat");
        for(int i=0;i<83;i++)Tick();
        Tick(command:new(Verb.Inspect,id));for(int i=0;i<23;i++)Tick();
        Test(a.Latest!.You.Preview==id,"remote preview: "+a.Latest.You.Hint);
        Tick(command:new(Verb.Accept,id));for(int i=0;i<42;i++)Tick();
        Test(V.Distance(a.Latest!.Me.At,default)<.01f && a.Latest!.People.Offers.Single().Places==4,"accepted once");
        Test(loss.Dropped>0 && host.Rejected==0,"actual impaired messages");
        a.Dispose();
        for(int i=0;i<10;i++){host.Step();Thread.Sleep(10);}
        Test(realm.Connected==1,"drop");
        using var back=new Client(host.Port,kael);
        for(int i=0;i<13;i++){host.Step();Thread.Sleep(10);back.Pump();}
        Test(realm.Connected==2 && back.Latest?.You.Id==uid && back.Latest.Me.At==V.Zero,"same hero after fresh socket");
        // Simulate a renderer compiling shaders while full snapshots keep coming.
        int last=back.Latest!.Sim.Now;
        for(int i=0;i<270;i++){host.Step();Thread.Sleep(1);}
        Test(!back.Closed && back.Lag<=60,"bounded during long load");
        for(int i=0;i<12;i++){host.Step();Thread.Sleep(6);back.Pump();b.Pump();}
        Test(realm.Connected==2 && !back.Closed && back.Latest!.Sim.Now>last+260 && realm.Time-back.Latest.Sim.Now<8,
            "latest complete state after stall");
        Console.WriteLine($"NETWORK_OK 60Hz, {host.Broadcasts} frames, {a.Packets} packets, {a.Bytes} bytes, 100±20 ms, loss 1% ({loss.Dropped}/{loss.Sent}, retried={loss.Retried}), max queues {host.MaxBacklog}/{host.MaxOutput}");
    }
}
