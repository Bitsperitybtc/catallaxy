#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static int Through(Camp c,Player p,V destination,int dir)
    {
        int baseTime=c.World.Time;
        float actual=0;
        int still=0;
        while(dir*(destination.X-p.Body.At.X)>.28f)
        {
            var a=p.Body.At;
            var target=Province.RoadTarget(a,dir);
            c.Act(p,move:target-a);
            actual+=V.Distance(p.Body.At,a);
            still=a==p.Body.At?still+1:0;
            if(!Province.Open(p.Body.At) || still>=38 || c.World.Time-baseTime>22000)
                throw new InvalidOperationException($"blocked {p.Body.Kind} near {p.Body.At} to {target}");
        }
        int elapsed=c.World.Time-baseTime;
        Console.WriteLine($"ROAD {p.Body.Kind} {(dir==1?"east":"west")} {actual:F1} m {elapsed} ticks / {elapsed/60f:F2} s, {p.Data.Visited.Count} stones");
        Test(V.Distance(p.Body.At,destination)<1.65f,"destination");
        return elapsed;
    }

    public static void Hike()
    {
        foreach(var site in Province.Sites)
        {
            Test(Province.Open(site.At),site.Name+" site");
            Test(Province.Open(Province.Destination(site.Id)),site.Name+" arrival");
        }
        for(int i=0;i<Catalog.Available;i++)
        {
            using var c=new Camp();
            var u=c.Add((Kind)i,default);
            var ridge=Province.Place(Stone.Ridge).At;
            var t=Through(c,u,ridge,1);
            Test(t>=10800 && t<18000 && u.Data.Home==Stone.Ridge,"direct hike time and rest");
            Test(new[]{Stone.Town,Stone.Meadow,Stone.Pines,Stone.Quarry,Stone.Ridge}.All(k=>u.Data.Visited.Contains(k)),"all main stones");
            Through(c,u,default,-1);
            Test(u.Data.Home==Stone.Town,"on foot all the way home");
        }
        Campsites();
    }
    static void Campsites()
    {
        using var c=new Camp();
        var a=c.Add(Kind.Liora,Province.Stop(Site.VillageRail).At);
        void Ask(Verb v,Site key)=>c.Act(a,v,Province.Stop(key).Preview);
        Ask(Verb.Visit,Site.VillageRail);
        Test(a.Preview==0,"no rail before discovery");
        a.Data.Visited.Add(Stone.Ridge);
        Ask(Verb.Visit,Site.VillageRail);Ask(Verb.Decline,Site.VillageRail);Ask(Verb.Accept,Site.VillageRail);
        Test(a.Body.At.X<0,"decline");
        Ask(Verb.Visit,Site.VillageRail);a.Body.Contact=c.World.Time;Ask(Verb.Accept,Site.VillageRail);
        Test(a.Body.At.X<0,"danger");
        c.Steps(306);
        Ask(Verb.Visit,Site.VillageRail);Ask(Verb.Accept,Site.VillageRail);
        Test(a.Body.At==Province.Place(Stone.Ridge).At,"rail");
        a.Body.At=Province.Stop(Site.MoonGate).At;Ask(Verb.Visit,Site.MoonGate);
        Test(a.Preview==0,"no shortcut before finding the shrine");
        a.Body.At=Province.Stop(Site.Antlers).At;Ask(Verb.Visit,Site.Antlers);
        Test(a.Data.Memories.Count>=2,"secret unlocked");
        var b=c.Add(Kind.Iven,a.Body.At);
        c.Act(b,Verb.Visit,Province.Stop(Site.Antlers).Preview);
        Test(c.World.Data.Stories.Single().Detail.Contains("Liora und Iven"),"shared chronicle");
        a.Body.At=Province.Stop(Site.MoonGate).At;Ask(Verb.Visit,Site.MoonGate);Ask(Verb.Accept,Site.MoonGate);
        Test(a.Body.At==Province.Stop(Site.GladeGate).At,"old forest road");
        Test(Enumerable.Range(0,Province.Season).Select(t=>Province.Sky(t,Region.Ridge)).Distinct().Count()==4,"season");
        var rest=c.World.Data.Stories[0];
        c.World.Save();var fresh=new Realm(c.Record);
        Test(fresh.Data.Stories.Single()==rest && fresh.Data.Heroes.Values.Count(x=>x.Memories.Contains("Hirschpfad"))==2,"shared after restart");
        Console.WriteLine("CAMP_OK  hidden grove · uplink · refusal · combat block · shared memory");
    }
}
