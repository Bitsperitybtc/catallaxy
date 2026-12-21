#nullable enable
using System;
using System.IO;
using System.Threading;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void MovingWhileWriting()
    {
        using var store=new Archive(":memory:");
        using var writing=new ManualResetEventSlim();
        using var resume=new ManualResetEventSlim();
        var world=new Realm(store,backgroundPositions:true);
        using var host=new Host(world,0);
        string key=Identity();
        using var client=new Client(host.Port,new Login(Wire.Version,key,"Iven",Kind.Iven));
        void Tick(){host.Step();Thread.Sleep(2);client.Pump();}
        while(world.Time<239)Tick();
        Test(client.Latest!=null && world.Connected==1,"client in plaza");
        var p=world.Players[client.Latest!.You.Id];
        var start=p.Body.At;
        world.BeforeCommit=()=>{
            writing.Set();
            if(!resume.Wait(5000))throw new TimeoutException("blocked network checkpoint");
        };
        try
        {
            Tick();
            world.BeforeCommit=null;
            Test(writing.Wait(3000),"writer paused during online game");
            for(int i=1;i<=30;i++)
            {
                client.Push(new(new(V.UnitX,start+V.UnitX*5,Number:i,Edge:i==1?InputEdge.Move:InputEdge.None)));
                Tick();
            }
            client.Push(new(new(default,start,Number:31,Edge:InputEdge.Stop)));
            for(int i=0;i<36;i++)Tick();
            var point=p.Body.At;
            Test(point.X-start.X>1.8f && point.X-start.X<3.65f && p.Ack==31,"server saw walk and stop before commit");
            Test(client.Latest!.You.Ack==31 && V.Distance(client.Latest.Me.At,point)<.002f,"client sees authoritative stop");
            Test(world.Time==306 && !resume.IsSet,"66 more ticks during live commit");
            Console.WriteLine($"CHECKPOINT_NETWORK_OK v={Wire.Version} from={start} stop={point} ack={p.Ack} client={client.Latest.Me.At} ticks={world.Time-240}");
        }
        finally{resume.Set();}
        world.Save();
        Test(store.Read().Heroes[key].Position==p.Body.At,"freshest position at exit");
    }

    internal static void LiveCheckpoints()
    {
        var dir=Directory.CreateTempSubdirectory("catallaxy-writing-");
        string path=Path.Combine(dir.FullName,"live.sqlite");
        string key=Identity();
        int start=checks;
        try
        {
            V stopped;
            using(var store=new Archive(path))
            using(var writing=new ManualResetEventSlim())
            using(var resume=new ManualResetEventSlim())
            {
                var world=new Realm(store,backgroundPositions:true);
                var p=world.Enter(key,"Iven",Kind.Iven);
                while(world.Time<239)world.Step();
                V before=p.Body.At;
                world.BeforeCommit=()=>{
                    writing.Set();
                    if(!resume.Wait(5000))throw new TimeoutException("blocked checkpoint");
                };
                try
                {
                    world.Step();
                    world.BeforeCommit=null;
                    Test(writing.Wait(3000),"writer reached SQLite before COMMIT");
                    Test(Archive.Preview(path).Tick==1,"only the completed arrival is visible");
                    for(int i=1;i<=30;i++)
                    {
                        world.Submit(p,new(new(V.UnitX,V.UnitX,Number:i,Edge:i==1?InputEdge.Move:InputEdge.None)));
                        world.Step();
                    }
                    world.Submit(p,new(new(default,V.UnitX,Number:31,Edge:InputEdge.Stop)));
                    world.Step();stopped=p.Body.At;
                    Test(stopped.X-before.X>2.7f && stopped.X-before.X<3 && stopped.Y==before.Y,"30 uninterrupted movement ticks");
                    // More than a full checkpoint cycle passes. There is still
                    // exactly one immutable copy, never a stack of stale saves.
                    for(int i=0;i<240;i++)world.Step();
                    Test(p.Body.At==stopped && p.Ack==31 && world.Time==511,"stop while disk is blocked");
                    Test(world.Saves==2,"no growing queue");
                    Test(Archive.Preview(path).Heroes[key].Position==before,"no uncommitted position leaked");
                }
                finally{resume.Set();}
                var saved=store.Read();
                Test(saved.Tick==240 && saved.Heroes[key].Position==before,"tick 240 is immutable");
                Test(store.Checkpoint(world.Data),"second snapshot");
                world.Leave(p);world.Step();
                Test(store.Read().Tick==512 && store.Count==1,"event saved after checkpoint");
                Test(store.Checkpoint(world.Data),"dispose has work to join");
            }
            using(var reopened=new Archive(path))
            {
                var history=reopened.Read();
                Test(history.Tick==512 && history.Heroes[key].Position==stopped && reopened.Integrity=="ok",
                    "reopen gives final position");
                history.Tick=700;
                using var fault=new ManualResetEventSlim();
                Test(reopened.Checkpoint(history,()=>{fault.Set();throw new IOException("injected");}),"failed snapshot started");
                Test(fault.Wait(3000),"failed snapshot reached writer");
                bool failed=false;
                try{SpinWait.SpinUntil(()=>{reopened.Poll();return false;},3000);}
                catch(IOException ex) when(ex.Message=="injected"){failed=true;}
                Test(failed && reopened.Read().Tick==512 && reopened.Integrity=="ok","failure reaches host, transaction rolled back");
            }
        }
        finally{dir.Delete(true);}
        Console.WriteLine($"CHECKPOINT_OK {checks-start} checks. 30 movement ticks, stop, 240 more ticks while writer paused, reopen, rollback.");
    }
}
