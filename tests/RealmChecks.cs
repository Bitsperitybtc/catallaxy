#nullable enable
using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static string Identity()=>Guid.NewGuid().ToString("N");
    internal static void AbortWrite(string file,string point)
    {
        using var store=new Archive(file);
        var history=store.Read();
        history.Tick=181;history.Banner="Glasfalken";
        store.Save(history,[new Journal(88,"crossing",1,181)],()=>{if(point=="before")Environment.Exit(37);});
        Environment.Exit(38);
    }
    static void CheckArchive()
    {
        var dir=Directory.CreateTempSubdirectory("catallaxy-recovery-");
        string file=Path.Combine(dir.FullName,"trial.sqlite");
        string backup=file+".bak";
        try
        {
            using(var db=new Archive(file))
            {
                var history=new History{Tick=49,Banner="Harz"};
                db.Save(history);
                // v1 had no event table or revision column.
                db.Exec("DROP TABLE journal; ALTER TABLE world DROP COLUMN revision; PRAGMA user_version=1;");
            }
            using(var db=new Archive(file))
            {
                Test(db.Schema==2 && db.Read().Tick==49,"migrate profile without losing data");
                db.Backup(backup);
                bool blocked=false;
                try {using var other=new Archive(file);}
                catch(IOException){blocked=true;}
                Test(blocked,"two worlds cannot write the same file");
            }
            foreach(string stage in new[]{"before","after"})
            {
                var proc=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false};
                if(Path.GetFileNameWithoutExtension(Environment.ProcessPath)=="dotnet")
                    proc.ArgumentList.Add(typeof(Checks).Assembly.Location);
                foreach(var arg in new[]{"--interrupt",file,stage})proc.ArgumentList.Add(arg);
                using var child=Process.Start(proc)!;
                Test(child.WaitForExit(15000) && child.ExitCode==(stage=="before"?37:38),"process exit at "+stage);
                using var db=new Archive(file);
                Test(db.Integrity=="ok","database integrity after "+stage);
                Test(db.Read().Tick==(stage=="before"?49:181) && db.Count==(stage=="before"?0:1),"atomic transition "+stage);
                Console.WriteLine($"Recovery {stage}: {db.Integrity}, tick={db.Read().Tick}, passages={db.Count}");
            }
            using(var db=new Archive(file))
            {
                var duplicate=db.Read();duplicate.Tick=320;
                try {db.Save(duplicate,[new Journal(88,"duplicate",1,320)]);throw new Exception("accepted duplicate journal ID");}
                catch(IOException){Test(db.Read().Tick==181 && db.Count==1,"duplicate rollback");}
            }
            using var restored=new Archive(backup);
            Test(restored.Integrity=="ok" && restored.Read().Tick==49 && restored.Count==0,"restore backup");
        }
        finally{dir.Delete(true);}
    }

    sealed class Route:IDisposable
    {
        public readonly Archive Store=new(":memory:");
        public readonly Realm World;
        public readonly Player Rider,Host;
        public readonly string First=Identity(),Second=Identity();
        public Route()
        {
            World=new Realm(Store);
            Host=World.Enter(First,"Iven",Kind.Iven);
            Rider=World.Enter(Second,"Kael",Kind.Kael);
            Set(new(63,0)); Wait(1);
        }
        public void Set(V p){Host.Body.At=p;Rider.Body.At=p+V.UnitY*2;}
        public void Wait(int ticks){for(int i=0;i<ticks;i++)World.Step();}
        public void Act(Player p,Verb action,long id=0,int index=0,Slot slot=Slot.None,V move=default,Loadout build=default)
        {
            World.Submit(p,new(new(move,p.Body.At+V.UnitX,slot,Number:p.Ack+1),new(action,id,index,Build:build)));
        }
        public Offer Open(Player p,int index=0,Stone target=Stone.Town)
        {
            Act(p,Verb.Service,(int)target,index);
            Wait(1);
            Test(p.Casting!=null,$"{p.Data.Kind} service {index} denied · {p.Hint}");
            Wait(p.Complete-World.Time);
            return World.Offers.Last(o=>o.Owner==p.Body.Id && (int)o.Kind%3==index);
        }
        public void Confirm(Player p,long id)
        {
            Act(p,Verb.Inspect,id);Wait(1);Act(p,Verb.Accept,id);Wait(1);
        }
        public void Dispose()=>Store.Dispose();
    }

    static void Portals()
    {
        using var r=new Route();
        var w=r.World;var f=r.Host;var k=r.Rider;
        r.Act(f,Verb.Service,(int)Stone.Ridge);r.Wait(1);
        Test(f.Casting==null,"no opening to unknown stone");
        r.Act(f,Verb.Service);r.Wait(40);
        r.Act(f,Verb.None,move:V.UnitX);r.Wait(130);
        Test(w.Offers.Count==0 && f.Data.Services[0]==0,"movement interrupts");
        r.Wait(311);
        r.Act(f,Verb.Service);r.Wait(48);
        r.Act(f,Verb.None,slot:Slot.Q);r.Wait(92);
        Test(w.Offers.Count==0,"Q interrupts");
        r.Wait(311);
        r.Act(f,Verb.Service);r.Wait(118);
        var hazard=w.Sim.Spawn(Kind.Moss,2,f.Body.At+V.UnitX*4);
        w.Sim.Hit(hazard,f.Body,3);r.Wait(4);
        Test(w.Offers.Count==0 && f.Casting==null,"danger interrupts");
        r.Wait(311);
        var o=r.Open(f);
        Test(o.End-w.Time==1500 && o.Places==5 && f.Data.Services[0]-w.Time==5400,"exact portal values");
        var pos=k.Body.At;
        r.Act(k,Verb.Accept,o.Id);r.Wait(1);
        Test(k.Body.At==pos && o.Places==5,"explicit preview required");
        r.Act(k,Verb.Inspect,o.Id);r.Wait(1);r.Act(k,Verb.Decline);r.Wait(1);
        Test(k.Preview==0 && o.Places==5 && k.Body.At==pos,"rejection");
        r.Act(k,Verb.Inspect,o.Id);r.Wait(1);hazard.At=o.Goal;
        r.Act(k,Verb.Accept,o.Id);r.Wait(1);
        Test(k.Body.At==pos && o.Places==5,"unsafe landing after preview");
        hazard.Hidden=true;
        r.Act(k,Verb.Inspect,o.Id);r.Wait(1);r.Act(k,Verb.Accept,o.Id+1);r.Wait(1);
        Test(k.Preview==0 && k.Body.At==pos,"changed target");
        for(int i=0;i<4;i++)
        {
            var next=w.Enter(Identity(),"Gast",Kind.Kael);next.Body.At=o.At+new V(1,1);
            r.Confirm(next,o.Id);Test(next.Body.At==o.Goal,"passage");
        }
        r.Act(k,Verb.Inspect,o.Id);r.Act(f,Verb.Inspect,o.Id);r.Wait(1);
        Test(f.Preview==o.Id && k.Preview==o.Id && o.Places==1,"two previews");
        int count=r.Store.Count;
        r.Act(k,Verb.Accept,o.Id);r.Act(f,Verb.Accept,o.Id);r.Wait(1);
        Test(r.Store.Count==count+1 && o.Places==0 && (f.Body.At==o.Goal)!=(k.Body.At==o.Goal),"exactly one last seat");
        r.Act(k,Verb.Accept,o.Id);r.Act(f,Verb.Accept,o.Id);r.Wait(1);
        Test(r.Store.Count==count+1,"no duplicate transfer");
        w.Leave(f);r.Wait(1);
        var back=w.Enter(r.First,"Andere",Kind.Kael);
        Test(back==f && back.Ack==0 && f.Data.Services[0]>w.Time && f.Body.Kind==Kind.Iven,"same session reconnect");
        var reboot=new Realm(r.Store);var loaded=reboot.Enter(r.First,"Iven",Kind.Iven);
        Test(reboot.Offers.Count==0 && loaded.Data.Services[0]==f.Data.Services[0] &&
            loaded.Body.At==f.Body.At && loaded.Data.Experience==f.Data.Experience,"new world retains cooldown and position");
    }
static void WorldHelp()
    {
        using var r=new Route();
        var f=r.Host;var k=r.Rider;var w=r.World;
        var o=r.Open(k); r.Confirm(f,o.Id);
        Test(f.Body.Split && f.Group==-1,"strangers can accept field service");
        r.Act(f,Verb.DropEffect);r.Wait(1);Test(!f.Body.Split,"remove");
        r.Act(k,Verb.Invite,f.Body.Id);r.Wait(1);
        r.Act(f,Verb.Accept,-2,k.Body.Id);r.Wait(1);
        Test(f.Group>=0 && f.Group==k.Group,"party");
        r.Act(f,Verb.Leave);r.Wait(1);
        Test(f.Group<0 && k.Group<0,"leave disbands pair");
        w.Advance(k,155);
        r.Set(Province.Place(Stone.Meadow).At);
        r.Act(k,Verb.Learn,index:2);r.Wait(1);
        Test(k.Trial!=null && k.TravelMask==1,"rank opens lesson, no free skill");
        w.Submit(k,new(new(default,default,Number:k.Ack+1),new(Verb.Pin,Aim:k.Trial!.At)));r.Wait(1);
        Test(k.TravelMask==5,"pin the shore to learn");
        r.Set(Province.Crossings[0].Left);
        var bridge=r.Open(k,2);r.Wait(bridge.End-w.Time-4);r.Confirm(f,bridge.Id);r.Wait(43);
        Test(f.Crossing.HasValue && f.Body.At.X>127 && f.Body.At.X<131,"crossing in progress");r.Wait(57);
        Console.WriteLine($"bridge {bridge.At} to {bridge.Goal} actual {f.Body.At} state {f.Hint} at {w.Time}, expiry {bridge.End}");
        Test(!w.Offers.Contains(bridge) && f.Body.At==bridge.Goal && Province.Open(f.Body.At),"safe crossing after expiry");
        r.Set(Province.Place(Stone.Meadow).At);r.Wait(2);
        r.Act(k,Verb.Build,build:new(1,1,1,2,3));r.Wait(1);
        Test(k.Body.Build.Points==3 && (k.Data.Learned&12)==12,"PvE build");
        k.Body.Hp=0;k.Body.LostAt=w.Time;k.Body.Timers[1]=w.Time+90;
        r.Act(k,Verb.Respawn);r.Wait(1);
        Test(k.Body.Alive && k.Body.At==Province.Place(Stone.Meadow).At && k.Body.Timers[1]>w.Time,"respawn retains skills and cooldown");
        var restored=new Realm(r.Store).Enter(r.Second,"Kael",Kind.Kael);
        Test(restored.Data.Build==k.Data.Build && restored.Data.Visited.Contains(Stone.Meadow),"save and restore mastery");
    }
    static void BroadEdge()
    {
        foreach(bool active in new[]{false,true})
        foreach(bool pair in new[]{false,true})
        foreach(bool boss in new[]{false,true})
        {
            var sim=new Battle{Adventure=true};
            var u=sim.Spawn(Kind.Kael,1,default);
            var first=sim.Spawn(boss?Kind.Willow:Kind.Moss,2,new(2,0));
            var other=sim.Spawn(Kind.Moss,2,new(2,2));
            other.Target=pair?u.Id:-1;other.Contact=0;
            u.Split=active;
            u.Input=new(default,first.At,Attack:true);
            for(int i=0;i<10;i++)sim.Advance();
            int amount=u.Kit!.Attack;
            Test(first.MaxHp-first.Hp==(active&&!boss?amount*7/10:amount),"sharpen solo");
            Test(other.MaxHp-other.Hp==(active&&pair&&!boss?amount/2:0),"only engaged monsters get secondary hit");
        }
    }
    public static void WorldTests()
    {
        int start=checks;
        CheckArchive();Portals();WorldHelp();BroadEdge();
        Console.WriteLine($"OK  {checks-start} world checks: migration, WAL recovery, backup, portals, rivalry for last seat, reconnect and buffs");
    }
}
