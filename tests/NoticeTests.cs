#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void NoticesSequence()
    {
        int initial=checks;
        using var store=new Archive(":memory:");
        var realm=new Realm(store);
        var p=realm.Enter(Identity(),"Emme",Kind.Liora);
        var foe=realm.Enter(Identity(),"Juli",Kind.Iven);
        var fog=new Notices();
        // Keep equal pulses at a single time distinct. Several enemies or
        // repeated damage from the same volley really can share that tick.
        var window=new List<Flash>();int prior=0;
        var motion=new Playback();
        int received=0;
        foreach(int gap in new[]{1,1,1,2,3,7,9,12,8,2,16,1,1,2})
        {
            for(int j=0;j<gap;j++)
            {
                realm.Step();
                var f=new Flash(realm.Time,Spark.Contact,p.Body.Id,foe.Body.Id,default,V.UnitX,15,Slot.Q);
                window.Add(f);window.Add(f);
                if(realm.Time%2==0)window.Add(f with {Spark=Spark.Slipped});
                window.RemoveAll(f=>f.Tick<=realm.Time-Wire.FlashTicks);
            }
            byte[] data=Wire.Public(realm,window).Concat(Wire.Private(p)).ToArray();
            var next=fog.Receive(Wire.Read(data));
            var expected=window.Where(f=>f.Tick>prior).ToArray();
            Test(expected.SequenceEqual(next.Sim.Events),"pulses survived "+gap+" steps");
            Test(!fog.Receive(Wire.Read(data)).Sim.Events.Any(),"repeated state never replays cues");
            received+=expected.Length;
            motion.Receive(next);motion.Step(default,false);motion.Step(default,false);
            prior=realm.Time;
        }
        var previous=realm.Time;
        realm.Step();
        var changed=Wire.Read(Wire.Public(realm,window).Concat(Wire.Private(foe)).ToArray());
        Test(fog.Receive(changed).Sim.Events.All(f=>f.Tick>previous),"do not carry across a change of seat");
        Console.WriteLine($"NOTICES_OK checks={checks-initial} events={received} history={Wire.FlashTicks} ticks");
    }

    internal static void NoticesLoopback()
    {
        NoticesSequence();
        // Adding a ninth player changes the publication rate, not the
        // battle clock or the recipients' identities.
        using(var db=new Archive(":memory:"))
        {
            var realm=new Realm(db);
            using var host=new Host(realm,0);
            var clients=new List<Client>();
            try
            {
                void Join()
                {
                    clients.Add(new Client(host.Port,new Login(Wire.Version,Identity(),"Emme"+clients.Count,Kind.Kael)));
                }
                void Advance(int until)
                {
                    for(int i=0;i<120 && realm.Connected!=until;i++)
                    {
                        host.Step();
                        Thread.Sleep(2);
                        foreach(var client in clients)client.Pump();
                    }
                    Test(realm.Connected==until,"connection count "+until);
                }
                for(int i=0;i<8;i++)Join();
                Advance(8);Test(host.SendInterval==1,"full rate for a group");
                Join();Advance(9);Test(host.SendInterval==3,"large room");
                clients[^1].Dispose();clients.RemoveAt(8);Advance(8);
                Test(host.SendInterval==1 && host.Rejected==0,"return to a group");
                Console.WriteLine("CADENCE_OK players=8,9,8 output=60,20,60");
            }
            finally{foreach(var c in clients)c.Dispose();}
        }
        foreach(bool quick in new[]{true,false})
        {
            using var store=new Archive(":memory:");
            var realm=new Realm(store);
            using var host=new Host(realm,0,quick);
            using var reader=new Client(host.Port,new Login(Wire.Version,Identity(),"Emme",Kind.Kael));
            for(int i=1;i<=200 && reader.Latest==null;i++){host.Step();Thread.Sleep(2);reader.Pump();}
            Test(reader.Latest!=null,"initial frame");
            int prev=host.Broadcasts;
            var p=realm.Players[reader.Latest!.Me.Id];
            var expected=new List<Flash>();
            int packets=reader.Packets;
            for(int n=0;n<12;n++)
            {
                if(n==0)reader.Push(new(new(default,V.UnitX,Attack:true,Number:1,Edge:InputEdge.Attack)));
                if(n==2)reader.Push(new(new(default,V.UnitX,Number:2)));
                Thread.Sleep(3);
                host.Step();
                expected.AddRange(realm.Sim.Events);
            }
            int fresh=host.Broadcasts-prev;
            Test(fresh==(quick?12:4),"actual publication rate");
            Test(SpinWait.SpinUntil(()=>reader.Lag>=fresh,350),"accumulated pictures");
            Test(reader.Pump() && reader.Packets>=packets+fresh,"read newest state");
            var frame=reader.Latest!;
            Test(expected.Any(f=>f.Spark==Spark.Windup) && expected.Any(f=>f.Spark==Spark.Cut),"real attack");
            Test(frame.Sim.Events.SequenceEqual(expected),"skipped pictures preserve all events");
            int reported=frame.Sim.Events.Count;
            for(int n=0;n<3;n++)host.Step();
            Thread.Sleep(15);
            Test(reader.Pump() && reader.Latest.Sim.Events.All(f=>f.Tick>frame.Sim.Now),"no second contact");
            Test(p.Ack==2,"all commands accepted");
            Console.WriteLine($"COALESCE_OK rate={60/host.SendInterval} packets={fresh} actual={reported} expected={expected.Count} ack={p.Ack} version={Wire.Version}");
        }
    }
}
