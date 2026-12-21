#nullable enable
using System;
using System.IO;
using System.Threading;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void TravelSaves()
    {
        int initial=checks;
        var folder=Directory.CreateTempSubdirectory("catallaxy-quelle-");
        string path=Path.Combine(folder.FullName,"water.db"),key=Identity();
        try
        {
            foreach(bool fail in new[]{true,false})
            {
                using var store=new Archive(path);
                using var begin=new ManualResetEventSlim();
                using var finish=new ManualResetEventSlim();
                var realm=new Realm(store,backgroundTravel:true);
                var p=realm.Enter(key,"Liora",Kind.Liora);
                realm.Step();
                int prior=store.Count;
                void Press(V point,LakeKey use)
                {
                    p.Body.At=p.Body.Prev=point;
                    realm.Submit(p,new(new(default,point,Number:p.Ack+1),Lake.Touch(use,realm.Reservoir)));
                    realm.Step();
                }
                realm.BeforeCommit=()=>{
                    begin.Set();
                    if(!finish.Wait(10000))throw new TimeoutException("blocked travel write");
                    if(fail)throw new IOException("injected travel failure");
                };
                try
                {
                    Press(Bellvale.Mouth,LakeKey.Descend);
                    realm.BeforeCommit=null;
                    Test(begin.Wait(5000) && Lake.Below(p.Body.At),"writer paused after descent");
                    int tick=realm.Time;
                    Test(realm.SavingSince==tick,"pending state starts on change");
                    Press(Lake.Chime,LakeKey.Chime);
                    Press(Lake.Nest,LakeKey.Paper);
                    // No movement snapshot can overtake these two journal entries.
                    for(int i=0;i<290;i++)realm.Step();
                    Test(realm.Time==tick+292 && realm.Terrain.CanStand(Lake.At(0,30)),"stairs in play during slow storage");
                    Test(store.WaitingEvents==2 && realm.SavingSince==tick,"single waiting snapshot and both journal entries");
                    var scene=Wire.Read([..Wire.Public(realm,[]),..Wire.Private(p)]);
                    Test(scene.People.SavingSince==tick && scene.You.Data.Memories.Contains(Lake.Fold),"pending discovery on client");
                    var saved=Archive.Preview(path);
                    Test(saved.Water==null && !saved.Heroes[key].Memories.Contains(Lake.Fold),"no dirty read while paused");
                }
                finally{finish.Set();}
                if(fail)
                {
                    bool fault=false;
                    try{SpinWait.SpinUntil(()=>{store.Poll();return false;},4000);}
                    catch(IOException e) when(e.Message=="injected travel failure"){fault=true;}
                    Test(fault && !store.Writing && store.WaitingEvents==0,"failure abandons successor");
                    Test(store.Count==prior && store.Read().Water==null && store.Integrity=="ok","rollback preserves prior world");
                }
                else
                {
                    Test(SpinWait.SpinUntil(()=>{store.Poll();return !store.Writing;},5000),"quiet travel drains asynchronously");
                    realm.Step();
                    Test(realm.SavingSince==0 && store.Count==prior+3,"all three entries exactly once");
                    var saved=store.Read();
                    Test(saved.Water!.Chime>0 && saved.Heroes[key].Experience==21 &&
                        saved.Heroes[key].Memories.Contains(Lake.Fold) && saved.Heroes[key].Position==Lake.Nest,"latest snapshot with matching journal");
                    Press(Lake.Exit,LakeKey.Leave);
                    realm.Save();
                    Test(!store.Writing && realm.SavingSince==0 && store.Count==prior+4,"final save drains before return");
                }
            }
            using var reopened=new Archive(path);
            var arrival=reopened.Read();
            Test(arrival.Water==null && arrival.Heroes[key].Position==Bellvale.Mouth &&
                arrival.Heroes[key].Experience==21 && reopened.Integrity=="ok","exit and folded paper on reopen");
            Console.WriteLine($"TRAVEL_SAVES_OK checks={checks-initial} delay=292 rollback=1 followedBy=3 exit=1");
        }
        finally{folder.Delete(true);}
    }

    internal static void SendWhileWriting()
    {
        using var store=new Archive(":memory:");
        using var writing=new ManualResetEventSlim();
        using var resume=new ManualResetEventSlim();
        var world=new Realm(store,backgroundTravel:true);
        using var host=new Host(world,0,true);
        string key=Identity();
        using var client=new Client(host.Port,new Login(Wire.Version,key,"Liora",Kind.Liora));
        void Tick(){host.Step();Thread.Sleep(2);client.Pump();}
        for(int i=0;i<180 && client.Latest==null;i++)Tick();
        var p=world.Players[client.Latest!.You.Id];
        p.Body.At=p.Body.Prev=Bellvale.Mouth;
        world.BeforeCommit=()=>{
            writing.Set();
            if(!resume.Wait(10000))throw new TimeoutException("blocked lake entry");
        };
        try
        {
            client.Push(new(new(default,default,Number:1),Lake.Touch(LakeKey.Descend,null)));
            for(int i=0;i<80 && !writing.IsSet;i++)Tick();
            world.BeforeCommit=null;
            Test(writing.IsSet && Lake.Below(p.Body.At),"lake entry while online");
            // More commands than fit into the 180-packet upstream channel.
            // Simulate persistence blocking, never omit a key-up.
            for(int i=2;i<=310;i++)
            {
                var move=i<27?-V.UnitY:default;
                client.Push(new(new(move,Lake.Porch,Number:i,Edge:i==2?InputEdge.Move:i==27?InputEdge.Stop:InputEdge.None)));
                Tick();
            }
            for(int i=0;i<30;i++)Tick();
            Test(!client.Closed && client.Latest!.You.Ack==310 && p.Ack==310 && host.Rejected==0,"309 orders during disk wait");
            Test(client.Latest.People.SavingSince>0 && V.Distance(p.Body.At,Lake.Landing)>1.3f,"movement while saving is visible");
            Console.WriteLine($"TRAVEL_NETWORK_OK received={p.Ack} since={client.Latest.People.SavingSince} position={p.Body.At} backlog={host.MaxBacklog}");
        }
        finally{resume.Set();}
        world.Save();
        for(int i=0;i<15;i++)Tick();
        Test(client.Latest.People.SavingSince==0 && store.Read().Heroes[key].Position==p.Body.At,"commit and final position visible");
    }
}
