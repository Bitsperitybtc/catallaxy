using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void Evening(bool pair,bool shrine,Kind first,bool verbose)
    {
        using var store=new Archive(":memory:");
        var realm=new Realm(store){GuideSolo=!pair};realm.SeedProvince();
        var id=Identity();var second=Identity();
        var a=realm.Enter(id,first.ToString(),first);
        var b=pair?realm.Enter(second,"Iven",Kind.Iven):realm.Follower(a)!;
        var one=new FirstEvening(pair,shrine);
        var two=new FirstEvening(pair,shrine);
        if(verbose){one.Log=Console.WriteLine;two.Log=Console.WriteLine;}
        void Pilot(Player p,FirstEvening journey)
        {
            var msg=journey.Decide(Wire.Inspect(realm,p));
            realm.Submit(p,new(msg.Command with {Number=p.Ack+1},msg.Request));
        }
        for(int i=1;i<=18000;i++)
        {
            Pilot(a,one);
            if(pair)Pilot(b,two);
            realm.Step();
            if(one.Done && (!pair || two.Done))break;
            if(verbose && i%800==0)
            {
                foreach(var p in new[]{a,b})Console.WriteLine($"  {i} {p.Data.Name} {p.Body.At} hp={p.Body.Hp} when={p.Body.Contact} split={p.Body.Split} · {p.Hint}");
                foreach(var u in realm.Fauna.Where(x=>x.Target!=-1 && x.Alive))Console.WriteLine($"     {u.Name} @ {u.At} {u.Hp} {u.Target}");
            }
        }
        Console.WriteLine($"TRIP pair={pair} shrine={shrine} {first} ticks={realm.Time} phase={one.Stage}/{two.Stage} hp={a.Body.Hp}/{b.Body.Hp} kills={a.Body.Stats.Kills}/{b.Body.Stats.Kills} xp={a.Data.Experience} split={one.Splits+two.Splits}");
        if(!one.Done || pair && !two.Done)
            throw new Exception($"abort at {one.Stage}/{two.Stage} [{a.Body.At}] [{b.Body.At}] · {a.Hint} / {b.Hint}");
        Test(a.Data.Level>=3 && a.Data.Learned!=0,"learn pair");
        Test(a.Data.WorldSkills==7 && a.Data.Visited.Contains(Stone.Meadow),"world skills from practical lessons");
        Test(one.UsedSharp || two.UsedSharp,"sharp service");
        if(first==Kind.Kael)Test(one.SawGuide,"escort");
        if(shrine)Test(a.Data.Visited.Contains(Stone.Shrine) && a.Data.Home==Stone.Shrine,"side path to sanctuary");
        else
        {
            Test(a.Data.Bestiary[Kind.Willow].Kills>0 && a.Data.Home==Stone.Town,"hunt and return to town");
            if(first==Kind.Kael)Test(one.Refused,"voluntary refusal");
            if(pair)Test(b.Data.Bestiary[Kind.Willow].Kills>0 && b.Data.Home==Stone.Town,"second player credited");
        }
        var homeBuild=a.Body.Build;
        if(!shrine)
        {
            void Fight(Player p,int side)
            {
                Request q=!p.InBattle?new(Verb.JoinBridge,Index:side,Build:Loadout.Template(2)):default;
                Order cmd=p.InBattle?Tactics.Objective(realm.Sim,p.Body,WarMode.Bridge,p.Seat,83):default;
                realm.Submit(p,new(cmd with {Number=p.Ack+1},q));
            }
            realm.LobbyTicks=125;
            for(int step=0;step<23000 && realm.Report==null;step++)
            {
                Fight(a,War.West);if(pair)Fight(b,War.East);
                realm.Step();
                if(step==4)Test(a.InBattle && a.Body.Build==Loadout.Template(2) && !a.Body.Split,"normalized after trip");
            }
            var report=realm.Report;
            Test(report!=null && report.Winner!=0 && report.Lines.Count(x=>x.Bot)==(pair?6:7),"bridge after journey");
            Test(a.Body.Build==homeBuild && !a.InBattle && a.Data.Versus==Loadout.Template(2),"distinct adventure and camp");
        }
        realm.Leave(a);if(pair)realm.Leave(b);realm.Save();
        var reboot=new Realm(store);
        var resumed=reboot.Enter(id,a.Data.Name,first);
        Test(reboot.Report?.Id==realm.Report?.Id && reboot.Report?.Winner==realm.Report?.Winner &&
            resumed.Data.Learned==a.Data.Learned && resumed.Data.Experience==a.Data.Experience,"chronicle, level and choices after restart");
        Console.WriteLine($"RESUME {first} {resumed.Body.Build} skills={resumed.Data.Learned} level={resumed.Data.Level} report={reboot.Report?.Winner} bots={reboot.Report?.Lines.Count(x=>x.Bot)}");
        Test(reboot.Offers.Count==0 && resumed.Body.At==a.Body.At && resumed.Body.Build==a.Body.Build &&
            resumed.Data.WorldSkills==7 && resumed.Data.Visited.SetEquals(a.Data.Visited),"restart trip");
    }
    public static void Journeys(bool verbose=false)
    {
        foreach(bool group in new[]{false,true})
        foreach(bool shrine in new[]{false,true})Evening(group,shrine,Kind.Kael,verbose);
        Evening(false,false,Kind.Iven,verbose);
    }
}
