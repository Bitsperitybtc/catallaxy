#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    public static void Places()
    {
        int initial=checks;
        var places=new HashSet<Region>();
        foreach(var site in Province.Sites.Where(s=>s.Hidden))
        {
            using var c=new Camp();
            var w=c.World;
            var at=site.At;
            var zone=Province.Zone(at);
            bool mine=site.Id==Site.Song;
            var a=c.Add(Kind.Liora,mine?Province.Sluice:at);
            var b=c.Add(Kind.Kael,mine?Province.Sluice+V.UnitY:at+V.UnitX*5);
            if(mine)
            {
                c.Act(a,Verb.Invite,b.Body.Id);c.Act(b,Verb.Accept,-2,a.Body.Id);
                long lift=Province.Stop(Site.Lift).Preview;
                c.Act(a,Verb.Visit,lift);c.Act(a,Verb.Accept,lift);
                c.Act(b,Verb.Visit,lift);c.Act(b,Verb.Accept,lift);
                Test(w.Dungeon?.Party.Count==2,"shared mine");
                a.Body.At=at;b.Body.At=Foundry.Cage;
            }
            c.Steps(5);
            string key=Province.Memory(site.Id);
            Test(a.Data.Memories.Contains(key) && !b.Data.Memories.Contains(key),"personal secret "+site.Name);
            c.Act(a,Verb.Visit,site.Preview);
            Test(w.Activity.Any(e=>e.Where==site.Id && e.With=="") && w.Data.Stories.Count==0,"solo first voice");
            c.Act(b,Verb.Visit,site.Preview);
            Test(w.Data.Stories.Count==0,"out of range");
            b.Body.At=b.Body.Prev=at;
            c.Act(b,Verb.Visit,site.Preview);
            Test(w.Data.Stories.Single().Detail.Contains("Liora") && w.Data.Stories[0].Detail.Contains("Kael"),"shared "+site.Name);
            Test(w.Activity.Single().With=="Kael","cooperative response");
            c.Steps(93);c.Act(b,Verb.Visit,site.Preview);
            Test(w.Data.Stories.Count==1,"one story only");
            var fresh=new Realm(c.Record);
            Test(fresh.Data.Stories.Count==1 && fresh.Data.Heroes.Values.All(h=>h.Memories.Contains(key)),"persisted");
            places.Add(zone);
            Console.WriteLine($"PLACES {Province.Name(zone)} · {site.Name} · secret solo / shared / restart");
        }
        Test(places.Count==6,"six distinct regions");
        Test(Species.All.Count==17 && Species.All.Keys.Count(ValeHunts.Local)==4 && Species.All.Keys.Count(k=>k>=Kind.Moss && k<=Kind.Newt)==8 &&
            new[]{Kind.Matriarch,Kind.Willow,Kind.Whale,Kind.Founder,Kind.Iria}.All(Species.All.ContainsKey),"8+4+2+3 species");
        Console.WriteLine($"OK  {checks-initial} region checks");
    }
}
