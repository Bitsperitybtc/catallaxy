#nullable enable
using System;
using System.IO;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void LakeSignal()
    {
        int begin=checks;
        using var db=new Archive(":memory:");
        var realm=new Realm(db);
        string key=Guid.NewGuid().ToString("N"),second=Guid.NewGuid().ToString("N");
        Player Pilot(string id)=>realm.Enter(id,id==key?"Amalie":"Freia",id==key?Kind.Sera:Kind.Liora);
        var a=Pilot(key);
        void Set(Player q,V at)=>q.Body.At=q.Body.Prev=at;
        void Wait(int n){for(int i=0;i<n;i++)realm.Step();}
        void Send(Player q,Request cmd)
        {
            var message=new Message(new(default,default,Number:q.Ack+1),cmd);
            realm.Submit(q,Wire.ReadOrder(Wire.Submit(message)));
            realm.Step();
        }
        void Hit(Player q,LakeKey k)=>Send(q,Lake.Touch(k,realm.Reservoir));
        Hit(a,LakeKey.Descend);
        Test(realm.Reservoir==null,"cannot descend remotely");
        Set(a,Lake.MillBank);Hit(a,LakeKey.Wheel);
        Test(realm.Reservoir==null,"mill requires second bell");
        Set(a,Bellvale.Mouth);Hit(a,LakeKey.Descend);
        Test(Lake.Below(a.Body.At) && realm.Reservoir!=null && a.Data.Sound==realm.Data.Water?.Id,"descent");
        long old=a.Data.Sound;
        Hit(a,LakeKey.Spill);Hit(a,LakeKey.Rope);Hit(a,LakeKey.Lotus);
        Test(realm.Iria==null && realm.Reservoir is {West.Moving:false} && Lake.Below(a.Body.At),"no remote actions");
        Set(a,Lake.Chime);
        Send(a,new(Verb.Dive,old+1,(int)LakeKey.Chime));
        Send(a,new(Verb.Dive,old,(int)LakeKey.Chime+256));
        Test(realm.Data.Water!.Chime==0,"bad ids");
        Hit(a,LakeKey.Chime);
        int start=realm.Time;Wait(3);Hit(a,LakeKey.Chime);Wait(Lake.StairTravel-5);
        Test(realm.Data.Water.Chime==start && !realm.Terrain.CanStand(Lake.At(0,30)),"ripples, no restart");
        Wait(1);
        Test(realm.Terrain.CanStand(Lake.At(0,30)),"on the beat");
        Set(a,Lake.Nest);Hit(a,LakeKey.Paper);int first=a.Data.Experience;Hit(a,LakeKey.Paper);
        Test(first==21 && a.Data.Experience==first,"private discovery once");
        Set(a,Lake.West);Hit(a,LakeKey.Lotus);Wait(Lake.First+2);
        Test(realm.Reservoir is {West.Moving:false,West.Missed:>0} && realm.Data.Water.West==0,"must move");
        var b=Pilot(second);Set(b,Bellvale.Mouth);Hit(b,LakeKey.Descend);
        var paper=Wire.Read([..Wire.Public(realm,[]),..Wire.Private(b)]);
        Test(paper.People.Lake?.Water.Id==old && !paper.You.Data.Memories.Contains(Lake.Fold) &&
            ((Province)paper.Sim.Ground).LakePaths==LakeWay.Steps,"shared path with private discovery");
        Set(b,Lake.West);Hit(a,LakeKey.Lotus);
        Set(a,Lake.West-V.UnitX*8.15f);
        Wait(Lake.First);
        Test(realm.Reservoir is {West.Beat:1,West.Moving:true},"first visitor answers first wave");
        realm.Leave(a);
        Wait(Lake.Second);
        Test(realm.Reservoir!.Water.West==realm.Time && realm.Reservoir.Water.East==0,"second visitor answers alone");
        Set(b,Lake.East);Hit(b,LakeKey.Porcelain);Wait(48);
        realm.Leave(b);realm.Save();
        realm=new Realm(db);
        a=Pilot(key);b=Pilot(second);
        Test(realm.Reservoir!.Water is {West:>0,East:0} && !realm.Reservoir.East.Moving &&
            realm.Terrain.LakePaths==LakeWay.Steps && b.Body.At==Lake.East,"only completed watercourses persist");
        Hit(b,LakeKey.Porcelain);
        var cue=Lake.Answer(1,realm.Reservoir!.East);
        Test(!cue.Safe(Lake.East) && cue.Safe(cue.Lead(Lake.East)) && !cue.Safe(Lake.East-V.UnitX*5),"first shard");
        Set(b,cue.Lead(b.Body.At));Wait(Lake.First);
        var change=Lake.Answer(1,realm.Reservoir!.East);
        Test(!change.Safe(b.Body.At) && change.Safe(change.Lead(b.Body.At)),"the gap turns");
        Set(b,change.Lead(b.Body.At));Wait(Lake.Second);
        Test(realm.Data.Water!.East==realm.Time && !realm.Terrain.CanStand(Lake.Seat),"flow before threshold");
        Wait(Lake.WingTravel);
        Test(realm.Terrain.CanStand(Lake.Seat) && !realm.Terrain.CanStand(Lake.Spill),"gallery");
        realm.Leave(b);
        Set(a,Lake.Rope);Hit(a,LakeKey.Rope);
        var fish=realm.Iria!;
        Test(fish is {Alive:true,Invulnerable:true,Boss:true} && realm.Reservoir!.Iria.Phase==Tide.Fin,"first dive");
        int life=fish.Hp;
        Test(!realm.Sim.Hit(a.Body,fish,150) && fish.Hp==life,"overhead cannot be damaged");
        Wait(Lake.FinTime);
        Test(a.Body.Hp<a.Body.MaxHp && realm.Reservoir!.Iria.Phase==Tide.Dive,"furrow damages player");
        Wait(Lake.PlungeTime+Lake.TorrentTime+Lake.EbbTime);
        Test(realm.Reservoir!.Iria.Phase==Tide.Gills && !fish.Invulnerable,"breathing window");
        Set(a,Lake.Seat);
        Test(!realm.Sim.Hit(a.Body,fish,80),"cannot snipe from the threshold");
        Set(a,Lake.Pool+V.UnitX*3);
        Test(realm.Sim.Hit(a.Body,fish,77) && fish.Hp<life,"live damage");
        realm.Save();realm=new Realm(db);
        a=Pilot(key);
        Test(a.Body.At==Lake.Seat && realm.Iria==null && realm.Reservoir!.Water.Returned==0 && !a.Data.Bag.Has(Trinket.Bell),
            "restart before victory opens neither reward nor spill");
        Wait(315);
        Set(a,Lake.Rope);Hit(a,LakeKey.Rope);
        int left=3900;
        while(a.Body.Alive && --left>0)Wait(1);
        Test(!a.Body.Alive,"standing still is fatal");
        Wait(150);
        Send(a,new(Verb.Respawn));
        Test(a.Body.Alive && a.Body.At==Lake.Seat && realm.Terrain.CanStand(Lake.Pool) && !realm.Reservoir!.Iria.Active,"local respawn");
        Set(a,Lake.Rope);Hit(a,LakeKey.Rope);
        Test(realm.Reservoir is {Iria.Phase:Tide.Fin} && realm.Iria!.Hp==realm.Iria.MaxHp,"new rope attempt");
        Set(a,Lake.Exit);Wait(355);Hit(a,LakeKey.Leave);
        Test(!Lake.Below(a.Body.At) && realm.Reservoir==null && realm.Iria!.Hidden,"last voluntary departure drains lake");
        Hit(a,LakeKey.Descend);Set(a,Lake.Chime);Send(a,new(Verb.Dive,old,(int)LakeKey.Chime));
        Test(realm.Data.Water!.Chime==0 && a.Data.Sound!=old && a.Data.Sound==realm.Data.Water.Id,"previous trip rejected");
        b=Pilot(second);
        Test(!Lake.Below(b.Body.At) && b.Data.Sound==0 && realm.Terrain.CanStand(b.Body.At),"old reservation returns to daylight");
        Console.WriteLine($"LAKE_SIGNAL_OK checks={checks-begin} guest=2 restarts=2 wipe=1");
        VisitLake(Kind.Liora,1,"miss",false);
        VisitLake(Kind.Kael,2,"normal",false);
    }
}
