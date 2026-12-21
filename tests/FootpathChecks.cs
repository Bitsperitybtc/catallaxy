using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    public static void RoadSigns()
    {
        var clock=Stopwatch.StartNew();
        var paths=new Footpath();
        var total=0;var expected=0;
        var land=new Province();
        var walker=new Unit(0,Kind.Kael,1,default,Loadout.Template(1));
        void Path(V a,V b,bool print=false)
        {
            expected++;
            Test(paths.Plan(a,b),$"find trail {a} -> {b}");
            float distance=0;var last=a;
            foreach(var next in paths.Steps)
            {
                Test(Footpath.Clear(last,next),"each arrow walkable");
                distance+=V.Distance(last,next);last=next;
            }
            Test(last==b,"path reaches destination");
            if(print)
            {
                V q=a;
                int moves=0;
                while(V.Distance(q,b)>.19f && moves++<50000)
                {
                    var aim=paths.Toward(q,b);
                    var future=land.Path(walker,q,Battle.Limit(q,aim,.087f));
                    if(V.DistanceSquared(q,future)<.000001f)throw new Exception($"stuck {q} at {aim} to {b}");
                    q=future;
                }
                Test(moves<50000,"walk to destination");
                Console.WriteLine($"DIRECTIONS {a.X:0}/{a.Y:0} to {b.X:0}/{b.Y:0}   {distance:0.0} m  {moves} walking steps");
            }
            total++;
        }
        foreach(var span in Province.Crossings)
        {
            Test(!Footpath.Clear(span.Left,span.Right),"chasm blocks direct line");
            Path(span.Left,span.Right,true);Path(span.Right,span.Left,true);
        }
        Console.WriteLine($"DIRECTIONS cold incl. building grid, six routes {clock.Elapsed.TotalMilliseconds:0.0} ms");
        clock.Restart();
        var stations=Province.Places.Where(s=>Province.StoneEnabled(s.Id)).ToList();
        foreach(var a in stations)
        foreach(var b in stations)
            if(a!=b)Path(a.At,b.At,true);
        foreach(var rock in Province.Outcrops)
        {
            Path(rock-V.UnitX*5,rock+V.UnitX*5,true);
            Path(rock+V.UnitY*5,rock-V.UnitY*5,true);
        }
        foreach(var home in Province.Homes)
        {
            var a=home.Center+V.UnitX*(home.Half.X+1.1f);
            var b=home.Center-V.UnitX*(home.Half.X+1.1f);
            if(Province.Open(a) && Province.Open(b))Path(a,b,true);
        }
        var r=new Random(47196);
        for(int i=0;i<80;i++)
        {
            V a;
            do a=Province.OnRoad(r.Next(-24,1170),r.Next(-20,21));while(!Province.Open(a));
            Path(a,stations[i%stations.Count].At);
        }
        Test(!paths.Plan(Province.Place(Stone.Town).At,Province.Place(Stone.Keep).At),"no walking instruction into instance");
        Console.WriteLine($"OK  {total}/{expected} walking directions in {clock.Elapsed.TotalSeconds:0.00} s after grid warm-up");
    }
}
