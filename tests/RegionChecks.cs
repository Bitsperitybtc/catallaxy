#nullable enable
using System;
using System.IO;
using System.Text.Json;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    // A compact plan is also used by the illustrator. It comes from the
    // actual server geometry, never from a second set of map coordinates.
    internal static void RegionData(string file)
    {
        var map=Bellvale.Map;
        var rivers=Enumerable.Range(-114,220).Select(y=>new{z=y,stage=Bellvale.Bank(y)});
        var home=Bellhouse.All.Select(h=>new{key=h.Id.ToString(),h.Name,h.At,h.Yaw,h.Scale,h.Apron});
        var gates=Bellvale.Gates.Select(g=>new{key=g.Ward.ToString(),g.Name,g.At,g.Span,g.Outward});
        var foes=new List<object>();
        using(var db=new Archive(":memory:"))
        {
            var realm=new Realm(db);realm.SeedProvince();
            foreach(var u in realm.Fauna)
                if(u.Home.X<Bellvale.Join && u.Home.Y<110)foes.Add(new{kind=u.Kind.ToString(),name=u.Name,at=u.Home});
        }
        var data=new{land=map.Rim.Points,roads=map.Roads,pins=map.Sights,bridges=map.Bridges,water=rivers,pools=Bellvale.Pools.Select(p=>p.Trace()),islet=Bellvale.Flowerbank.Trace(),piers=Bellvale.Piers,
            gates,home,foes,footprints=Bellvale.Works.Select(f=>new{kind=f.Type.ToString(),f.At,f.Half,f.Yaw,f.Variant}),walls=Bellvale.Corners,towers=Bellvale.Towers,tie=Bellvale.Forest};
        File.WriteAllText(file,JsonSerializer.Serialize(data,new JsonSerializerOptions{IncludeFields=true}));
    }

    internal static void RegionPaths()
    {
        int start=checks;
        var map=Bellvale.Map;
        var path=new Footpath();
        var land=new Province();
        var hero=new Unit(0,Kind.Sera,1,default,Loadout.Template(1));
        var ids=new HashSet<string>();
        var graph=new List<V>();
        foreach(var p in map.Sights)
        {
            Test(ids.Add(p.Id) && Province.Open(p.At),"unreachable landmark "+p.Name);
            graph.Add(p.At);
        }
        foreach(var h in Bellhouse.All)
        {
            Test(Province.Open(h.Apron) && Province.Open(h.Lane),"doorstep "+h.Name);
            graph.Add(h.Apron);
        }
        foreach(var b in map.Bridges)
        {
            var edge=V.UnitX*(b.Length*.5f+.02f);
            Test(Footpath.Clear(b.At-edge,b.At+edge),"whole deck "+b.Id);
            Test(!Province.Open(b.At+V.UnitY*(b.HalfWidth+.02f)) &&
                Province.Open(b.At-V.UnitY*(b.HalfWidth-.02f)),"rail "+b.Id);
            graph.Add(b.At);
        }
        foreach(var g in Bellvale.Gates)
        {
            V a=g.At-3*g.Outward,b=g.At+3*g.Outward;
            Test(Footpath.Clear(a,b) && land.Visible(a,b) && Province.Refuge(a) && !Province.Refuge(b+3*g.Outward),
                "gate into the wild "+g.Name);
            foreach(int sign in new[]{-1,1})
            {
                V q=g.Tangent*(g.Span+2.67f)*sign;
                Test(!land.Visible(a+q,b+q) && !Footpath.Clear(a+q,b+q),"side wall "+g.Name);
            }
            graph.Add(g.At);
        }
        foreach(var part in Bellvale.Works)
        {
            Test(!Province.Open(part.At) && Bellvale.Built(part.At),"open footing "+part.Type+" "+part.At);
            var step=part.Forward*(part.Half.Y+1.316f);
            Test(Bellvale.Occluded(part.At+step,part.At-step)==part.High,"sight at "+part.Type+" "+part.At);
        }
        foreach(var pier in Bellvale.Piers)Test(Footpath.Clear(pier.Start,pier.End),"through-pier "+pier);
        Test(!Bellvale.Outline.Contains(Bellvale.Pontoon) &&
            Footpath.Clear(Bellvale.Jetty,Bellvale.Pontoon) && !Province.Open(Bellvale.Pontoon+3*V.UnitY),"lake end");
        graph.Add(Bellvale.Pontoon);
        int paved=0;
        var gaps=new List<string>();
        foreach(var route in map.Roads)
        {
            for(int i=1;i<route.Points.Length;i++)
            {
                var a=route.Points[i-1];var b=route.Points[i];
                int n=(int)Ceiling(V.Distance(a,b)*12);
                for(int s=0;s<=n;s++)
                {
                    var q=V.Lerp(a,b,s/(float)n);
                    float width=route.Width+.412f;
                    if(Bellvale.Built(q,width)){gaps.Add("narrow "+route.Id+" "+q);break;}
                    if(!Province.Open(q)){gaps.Add(route.Id+" "+q);break;}
                    paved++;
                }
            }
        }
        Test(gaps.Count==0,"painted path obstructed "+string.Join(" | ",gaps));
        Test(Footpath.Clear(Bellvale.Forest.A,Bellvale.Forest.B),"two-way seam");
        graph.Add(Province.Place(Stone.Pines).At);
        int routes=0;
        foreach(var point in graph.Skip(1))
        foreach(int sign in new[]{1,-1})
        {
            V p=sign==1?default:point,end=sign==1?point:default;
            Test(path.Plan(p,end),$"unreachable {p} to {end}, steps {path.Steps.Count}");
            foreach(var q in path.Steps)
            {
                Test(Footpath.Clear(p,q),$"unsafe corner {point} {p} to {q}, via {string.Join(" | ",path.Steps)}");
                int budget=20000;
                while(q!=p && --budget>0)
                {
                    V next=land.Path(hero,p,Battle.Limit(p,q,.087f));
                    if(!Province.Open(next) || next==p)throw new Exception($"stuck {point} at {p} via {q}");
                    p=next;
                }
                Test(budget>0,"walk "+q);
            }
            Test(V.Distance(p,end)<.011f,"end "+end);
            routes++;
        }
        Console.WriteLine($"VALE_OK gates={Bellvale.Gates.Length} doors={Bellhouse.All.Length} bridges={map.Bridges.Length} paths={map.Roads.Length} samples={paved} trips={routes} checks={checks-start}");
    }
}
