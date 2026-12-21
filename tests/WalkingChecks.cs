#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void Walking()
    {
        int initial=checks;
        ClickRoute route=new();
        int journeys=0;
        var samples=new List<double>();
        var timer=new Stopwatch();
        void Travel(string name,V a,V b,WarMode mode=WarMode.Peace,Access access=Access.All,bool adjusted=false,bool verbose=true)
        {
            var land=new Province{Arena=mode,Doors=access};
            var battle=new Battle(land);
            var me=battle.Spawn(Kind.Kael,mode==WarMode.Peace?1:War.West,a);
            Test(land.CanLand(me,a),name+" start "+a);
            timer.Restart();
            bool ok=route.Plan(land,me,b);
            timer.Stop();
            if(!verbose)samples.Add(timer.Elapsed.TotalMilliseconds);
            Test(ok && route.Adjusted==adjusted,$"{name} plan {a} -> {b} got {route.End} nodes={route.Expanded}");
            for(int i=1;i<=1100 && V.DistanceSquared(me.At,route.End)>.018f;i++)
            {
                V before=me.At;
                me.Input=new(route.Turn(land,me)-me.At,b,Number:i);
                battle.Advance();
                Test(land.CanLand(me,me.At) && V.Distance(me.At,before)<me.Pace(i)/60+.0001f,name+" illegal step");
            }
            Test(V.DistanceSquared(me.At,route.End)<=.018f,$"{name} blocked between {a} and {b} at {me.At} via {string.Join(" | ",route.Steps)}");
            if(verbose)Console.WriteLine($"WALK {name}: {battle.Now} steps, {route.Steps.Count} corners, miss {V.Distance(me.At,b):F3} m");
            journeys++;
        }
        Travel("Steinweg",new(0,0),new(14,1));
        Travel("Mueller",new(-2,6),new(-13,6));
        Travel("Ostgiebel",new(0,-11),new(15,-11));
        Travel("Dach",new(0,-10),Province.Homes[1].Center,adjusted:true);
        Travel("Weidenpfad",new(124,-7),new(134,-7));
        Travel("Schreinpfad",new(124,-20),new(134,-20));
        Travel("Schieferbruch",Province.OnRoad(798,12),Province.OnRoad(810,12));
        Travel("Westtor",new(-29,360),new(-15,360),WarMode.Siege,Access.Gate);
        Travel("Verriegelt",new(-29,360),new(-15,360),WarMode.Siege,Access.None,true);
        Test(route.End.X<Citadel.Gate-1.23f,"the gate remains shut");
        Travel("Mahlstrom",new(-48,369),new(-30,370),WarMode.Siege,Access.All);
        Travel("Trainer",new(-9,368),new(10,368),WarMode.Bridge);
        Travel("Duell",new(0,360),new(21,375),WarMode.Duel,Access.All,true);

        // Independent clicks across every bank. Use collision and velocity
        // from the real world, with no teleport to an ideal corner.
        var random=new Random(3535);
        for(int i=0;i<120;i++)
        {
            V a,b;
            do
            {
                float x=(float)random.NextDouble()*51-22;
                float z=(float)random.NextDouble()*33-17;
                a=new(x,z);
                b=a+new V((float)random.NextDouble()*36-18,(float)random.NextDouble()*24-12);
            }while(!Province.Open(a) || !Province.Open(b));
            Travel("Brückenhain "+i,a,b,verbose:false);
        }
        var invalid=new Battle().Spawn(Kind.Kael,1,default);
        Test(!route.Plan(new Ring(),invalid,new(float.NaN,2)),"reject invalid target");
        Test(!route.Plan(new Province(),invalid,new(700,0)),"no distant travel from a click");
        samples.Sort();
        Console.WriteLine($"WALK_OK routes={journeys} checks={checks-initial} p95_ms={samples[113]:F4} slowest_ms={samples[^1]:F4}");
    }
}
