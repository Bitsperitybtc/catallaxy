#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void VisitLake(Kind kind=Kind.Liora,int count=1,string trial="miss",bool trace=true)
    {
        using var house=new Archive(":memory:");
        var world=new Realm(house){GuideSolo=trial=="guide"};
        if(trial=="full")world.SeedProvince();
        var party=new Player[count];
        var runs=new LakeWalk[count];
        for(int i=0;i<count;i++)
        {
            Kind k=i==0?kind:Kind.Sera;
            var p=party[i]=world.Enter(Guid.NewGuid().ToString("N"),k.ToString(),k);
            p.Body.At=p.Body.Prev=Bellvale.Mouth+V.UnitX*i;
            runs[i]=new(count,i,trial=="miss",trial!="short",trial=="basic");
            if(trace)runs[i].Log=Console.WriteLine;
        }
        int samples=0;float distance=0;
        for(int i=0;i<19600&&!runs.All(a=>a.Done);i++)
        {
            V old=party[0].Body.At;
            bool packet=(i%21)==0;
            var shared=packet?Wire.Public(world,[]):null;
            for(int j=0;j<count;j++)
            {
                var p=party[j];
                var snapshot=packet?Wire.Read([..shared!,..Wire.Private(p)]):Wire.Inspect(world,p);
                if(packet)
                {
                    if(((Province)snapshot.Sim.Ground).LakePaths!=world.Terrain.LakePaths || snapshot.People.Lake!=world.Reservoir ||
                        snapshot.You.Data.Sound!=p.Data.Sound)throw new InvalidOperationException("water state "+i);
                    samples++;
                }
                var m=runs[j].Decide(snapshot);
                m=m with{Command=m.Command with{Number=i+1}};
                world.Submit(p,packet?Wire.ReadOrder(Wire.Submit(m)):m);
            }
            world.Step();
            if(V.Distance(old,party[0].Body.At)<25)distance+=V.Distance(old,party[0].Body.At);
            foreach(var p in world.Players.Values)
                if(!world.Terrain.CanStand(p.Body.At))throw new InvalidOperationException("fell "+world.Time+" "+p.Body.Name+" "+Lake.Plan(p.Body.At));
        }
        for(int i=0;i<count;i++)
        {
            var a=runs[i];var p=party[i];
            if(!a.Done)throw new InvalidOperationException($"lake stopped at {a.Stage}, {Lake.Plan(p.Body.At)}, {p.Hint}, {world.Reservoir}");
            Test((a.Mask&190)==190 && a.Rings>=3 && a.Wipes==0,"all notes in one try");
            Test(p.Data.Memories.Contains(Lake.Fold)==(trial!="short") && p.Data.Memories.Contains(Lake.Homecoming) &&
                p.Data.Memories.Contains(Lake.Victory) && p.Data.Bag.Latest==Trinket.Bell && p.Data.Bag.Has(Trinket.Bell,true) &&
                p.Data.Bag.Valid() && p.Data.Bestiary[Kind.Iria].Kills==1,"one gift and wet paper");
            Test(V.Distance(p.Body.At,Lake.MillBank)<.01f && p.Data.Sound==0,"return to mill");
        }
        Test(world.Reservoir==null && world.Terrain.LakePaths==0 && world.Data.Stories.Count(x=>x.Title=="Der hängende See")==1,"drained");
        Console.WriteLine($"LAKE_WALK_OK hero={kind} people={count} trial={trial} path={distance:F2} rings={runs[0].Rings} hp={party[0].Body.Hp} ticks={world.Time} packets={samples}");
    }
}
