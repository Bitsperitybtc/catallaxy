using System;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    // Start and finish on the same pair of banks for both routes. Take the
    // inside edge of the permanent bridge, counting channel and consent time.
    static void Card(int slot)
    {
        var span=Province.Crossings[slot];
        var (start,end)=slot==1?(span.Right,span.Left):(span.Left,span.Right);
        float x=(start.X+end.X)/2;
        float z=Province.Trail(x)+(slot==2?2.36f:-2.34f);
        float w=slot==2?4.37f:3.14f;
        int direction=Math.Sign(end.X-start.X);
        var route=new V[]{new(x-direction*w,z),new(x+direction*w,z),end};
        using var r=new Route();
        var u=r.Host;var k=r.Rider;
        r.Set(start);k.Body.At=start;
        k.Data.WorldSkills=7;
        int initial=r.World.Time;
        var o=r.Open(k,2);
        r.Act(u,Verb.Inspect,o.Id);r.Wait(1);
        Test(o.Destination(u.Body.At)==end,"outward preview points to the far bank");
        r.Wait(36);
        r.Act(u,Verb.Accept,o.Id);r.Wait(1);
        Test(u.Crossing!=null,"consented entry");
        r.Wait(87);
        Test(V.Distance(u.Body.At,end)<.01f,"usable far bank");
        int shortTime=r.World.Time-initial;
        r.Act(u,Verb.Inspect,o.Id);r.Wait(1);
        V preview=o.Destination(u.Body.At);
        Console.WriteLine($"{span.Name} return from {u.Body.At} · shown {preview} · expected {start}");
        Test(u.Preview==o.Id && preview==start,"return must show the opposite bank");
        r.Act(u,Verb.None,move:new V(.1f,0));r.Wait(1);
        r.Act(u,Verb.Accept,o.Id);r.Wait(1);
        Test(u.Crossing==null && u.Preview==0,"a step cancels the last destination");
        r.Confirm(u,o.Id);
        Test(u.Crossing?.To==preview,"return uses the shown destination");
        r.Wait(87);
        Test(V.Distance(u.Body.At,start)<.01f,"return ends at the original bank");
        r.Act(u,Verb.Inspect,o.Id);r.Wait(1);r.Act(u,Verb.Decline);r.Wait(1);
        Test(u.Crossing==null && u.Body.At==start,"refusal leaves the normal route open");
        initial=r.World.Time;int index=0;
        while(index<route.Length && r.World.Time-initial<2400)
        {
            V target=route[index];
            if(V.Distance(u.Body.At,target)<.094f){index++;continue;}
            r.Act(u,Verb.None,move:target-u.Body.At);
            r.Wait(1);
        }
        int walk=r.World.Time-initial;
        Console.WriteLine($"{span.Name} {start} -> {end} · via {route[0]}, {route[1]} · walk {walk} ticks, short {shortTime} ticks incl. 36 preview, saved {(walk-shortTime)/60f:0.00}s");
        Test(index==3,$"permanent route legal at {slot} · {u.Body.At}");Test(walk>shortTime,"positive crossing benefit");
    }
    static void DeckApproach(int index,bool returnTrip,bool toDeadline)
    {
        var site=Province.Crossings[index];
        using var r=new Route();
        var u=r.Host;var k=r.Rider;
        var (entry,exit)=returnTrip?(site.Right,site.Left):(site.Left,site.Right);
        r.Set(site.Left);
        k.Data.WorldSkills=7;
        var bridge=r.Open(k,2);
        // From the outside edge of the usable area the first steps belong on
        // land, even with no further input and the original offer gone.
        var start=entry+new V(0,index==2?-3.81f:3.81f);
        Test(bridge.Near(start) && Province.Open(start),"open verge");
        u.Body.At=start;
        if(toDeadline)r.Wait(bridge.End-r.World.Time-3);
        r.Confirm(u,bridge.Id);
        Test(u.Crossing!=null && u.Crossing.Value.To==exit,"start at the chosen bank");
        var first=r.World.Time;
        float offset=0,turn=1;
        V previous=start;
        int over=0;
        for(int t=1;t<=87;t++)
        {
            r.Wait(1);
            if(t is 2 or 40 or 86 or 87)
            {
                var state=Wire.Read([..Wire.Public(r.World,[]),..Wire.Private(k)]);
                var actor=Array.Find(state.People.Players,p=>p.Id==u.Body.Id);
                Test(actor?.Bridge==(t==87?0:index+1),"the deck survives offer expiry on remote clients");
            }
            var position=u.Body.At;
            if(Province.Chasm(position))
            {
                over++;
                var heading=V.Normalize(exit-entry);
                var edge=position-entry;
                offset=Math.Max(offset,Math.Abs(heading.X*edge.Y-heading.Y*edge.X));
                turn=Math.Min(turn,V.Dot(u.Body.Face,heading));
            }
            if(t is 6 or 16 or 24 or 38 or 55 or 76 or 87)
                Console.WriteLine($"{site.Name} t+{r.World.Time-first} pos={position} aim={u.Body.Face} gap={Province.Chasm(position)}");
            Test(V.Distance(position,previous)<.207f,"smooth enough step from the edge");
            previous=position;
        }
        Console.WriteLine($"centering={offset:0.000}m · facing={turn:0.000} · {over} steps over ravine at {site.Name}");
        Test(over>20 && offset<.001f && turn>.999f,"feet follow deck all the way");
        Test(u.Body.At==exit && u.Crossing==null && u.Body.Rooted==0 && !u.Body.Invulnerable,"release on tick 87");
        if(toDeadline)Test(!r.World.Offers.Contains(bridge),"expired while crossing");
    }
    public static void CardTests()
    {
        for(int i=0;i<3;i++)Card(i);
        for(int i=0;i<3;i++)
        {
            DeckApproach(i,false,false);
            DeckApproach(i,true,true);
        }
    }
}
