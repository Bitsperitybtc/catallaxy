#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void BellwalkChecks()
    {
        int initial=checks;
        using var store=new Archive(":memory:");
        var land=new Realm(store);
        string key=Identity();
        var a=land.Enter(key,"Sera",Kind.Sera);
        var b=land.Enter(Identity(),"Kael",Kind.Kael);
        land.Step();
        var seen=new HashSet<string>();
        Test(Bellwalk.Leaves.Length==8,"eight inland notes");
        foreach(var leaf in Bellwalk.Leaves)
        {
            var site=leaf.Site;
            Test(seen.Add(leaf.Memory) && site.Id==leaf.PlaceId && Province.Open(site.At),"place "+leaf.Memory);
            Test(Bellwalk.Nearby(site.At,.01f)==leaf && Bellwalk.Nearby(site.At+V.UnitY*4,3.8f)==null,"discover on the road "+site.Id);
            Test(!leaf.Known(a.Data) && !leaf.Known(b.Data),"blank page "+site.Id);
            a.Body.At=a.Body.Prev=site.At;land.Step();
            Test(leaf.Known(a.Data) && !leaf.Known(b.Data),"written by traveller "+site.Id);
            int after=store.Count;
            land.Step();
            Test(store.Count==after,"unique note "+site.Id);
        }
        Test(Bellwalk.Leaves.Count(l=>l.Known(Wire.Inspect(land,a).You.Data))==8,"world view holds all notes");
        land.Save();
        var second=new Realm(store);
        var guest=second.Enter(key,"Sera",Kind.Sera);
        foreach(var l in Bellwalk.Leaves)Test(l.Known(guest.Data),"return "+l.Memory);
        Test(Bellwalk.Nearby(Lake.West,80)==null,"different floor");
        Console.WriteLine($"FIELDWALK_OK places={seen.Count} personal=1 reload=1 checks={checks-initial}");
    }
}
