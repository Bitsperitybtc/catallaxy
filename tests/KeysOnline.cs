#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    // One world and the same two avatars throughout. No teleport, timer
    // refill or shortcut for the repeated sharpen / guard cancellation.
    public static void KeysOnline(int seed)
    {
        int initial=checks;
        using var store=new Archive(":memory:");
        var world=new Realm(store);
        using var host=new Host(world,0);
        Conditions[] path=[new(seed),new(seed+121)];
        Client Join(int i)=>new(host.Port,new(Wire.Version,Identity(),"Ader "+i,Kind.Kael),path[i]);
        using var first=Join(0);using var second=Join(1);
        Client[] party=[first,second];
        Controls[] pads=[new(new()),new(new())];
        List<(string Description,int Actor,int Submitted,Order Input)> sent=[];
        Dictionary<(int,int),Attempt> arrivals=[];
        var began=Stopwatch.StartNew();
        Player[] joined=[];
        world.Sim.Trace+=(actor,attempt)=>arrivals.Add((actor.Id,attempt.Number),attempt);
        void Step(Request request=default,Button tap=Button.None,string label="")
        {
            for(int i=0;i<2;i++)
            {
                var pad=pads[i];
                var point=party[i].Latest?.Me.At??V.Zero;
                int side=(sent.Count/6%2==0?1:-1)*(i==0?1:-1);
                var aim=point+V.UnitY*side*3.46f;
                if(tap!=Button.None)
                {
                    if(tap==Button.W)
                    {
                        Test(joined[i].Casting!=null,"Feldschliff active at press "+label+" "+joined[i].Hint);
                        pad.Open(i==0?Layer.Placement:Layer.Wheel);
                    }
                    var chord=pad.Keys.Keys[tap];
                    var pressed=pad.Down(chord,aim,world.Time,Catalog.Get(Kind.Kael),joined[i].Body.Build,joined[1-i].Body.Id);
                    if(chord.Shift)pad.Up("Shift",point,world.Time);
                    pad.Up(chord.Code,point,world.Time);
                    Test(pressed.Button==tap && pad.Panel==Layer.Game,"key retained and overlay closed");
                }
                var cmd=pad.Next(default,-aim);
                if(tap!=Button.None)
                {
                    Test(cmd.Cast==(Slot)tap && cmd.Aim==aim && cmd.Selected==joined[1-i].Body.Id,"target and step");
                    sent.Add((label,joined[i].Body.Id,world.Time,cmd));
                }
                party[i].Push(new(cmd,request));
            }
            host.Step();
            foreach(var p in party)p.Pump();
            int ms=(int)(world.Time*1000L/60-began.ElapsedMilliseconds);
            if(ms>0)Thread.Sleep(ms);
        }
        void Wait(int n){for(int j=0;j<n;j++)Step();}
        Wait(48);
        Test(world.Connected==2 && party.All(p=>p.Latest!=null),"two arrivals");
        joined=party.Select(c=>world.Players[c.Latest!.You.Id]).ToArray();
        foreach(var p in joined){p.Data.Learned=63;p.Data.Experience=720;}
        var outgoing=new List<int>();
        var returnTime=new List<int>();
        void Verify(Button key,string label)
        {
            Step(tap:key,label:label);
            int start=world.Time;
            int[] heard=[-1,-1];
            for(int k=0;k<37;k++)
            {
                Step();
                for(int i=0;i<2;i++)
                    if(heard[i]<0 && party.All(c=>c.Latest!.Sim.At(joined[i].Body.Id)!.LastAttempt.Number==sent[^(2-i)].Input.Number))
                        heard[i]=world.Time;
            }
            for(int i=0;i<2;i++)
            {
                var trial=sent[^(2-i)];
                var cmd=trial.Input;
                var result=arrivals[(trial.Actor,cmd.Number)];
                Test(result.Aim==cmd.Aim && result.Slot==cmd.Cast && result.Target==cmd.Selected,"same target at arrival");
                Test(result.Started==result.Allowed && result.Arrived==result.Started && result.Result==Outcome.Started,"start on receipt "+result);
                Test(heard[i]>=start && party.All(p=>p.Latest!.Sim.At(trial.Actor)!.LastAttempt==result),"both see authority");
                Test(joined[i].Casting==null && world.Offers.Count==0,"no benefit after interruption");
                int ticks=result.Arrived-trial.Submitted;
                outgoing.Add(ticks);returnTime.Add(heard[i]-result.Started);
                Console.WriteLine($"KEY {label} {i} {cmd.Number} {cmd.Cast} send={trial.Submitted} allowed={result.Allowed} start={result.Started} both={heard[i]} target={cmd.Selected}");
            }
        }
        foreach(Profile profile in Enum.GetValues<Profile>())
        foreach(Layout layout in Enum.GetValues<Layout>())
        foreach(bool sideButtons in profile==Profile.Wasd && layout==Layout.Direct?new[]{false,true}:new[]{false})
        {
            string label=$"{profile}-{layout}"+(sideButtons?"-Seite":"");
            foreach(var pad in pads)
            {
                var map=new Keymap(profile,layout);
                if(sideButtons)Test(map.TrySet(Button.D,new("MouseXbutton1"),out _) &&
                    map.TrySet(Button.F,new("MouseXbutton2"),out _),"alternate mouse keys");
                Test(pad.Switch(map,false),"neutral switch");
            }
            Step(new(Verb.Service));Wait(21);
            Verify(Button.W,label);
            Verify(layout==Layout.Reference?Button.Q:Button.D,label);
            Verify(layout==Layout.Reference?Button.E:Button.F,label);
            Wait(316);
            Test(party.All(p=>p.Latest!.Me.At==world.Players[p.Latest!.You.Id].Body.At),"settled at rest");
        }
        Test(sent.Count==42 && arrivals.Count==sent.Count,"exactly one action per key");
        Test(path.Sum(p=>p.Dropped)>0 && host.Rejected==0,"impaired connection");
        string Stats(List<int> t){t.Sort();return $"{t[0]}/{t[t.Count/2]}/{t[(int)(.95*t.Count)]}/{t[^1]}";}
        Console.WriteLine($"KEYS_ONLINE_OK seed={seed} checks={checks-initial} casts={sent.Count} cancelled=14 min/median/p95/max in={Stats(outgoing)} out={Stats(returnTime)} extra=0 drops={path.Sum(p=>p.Dropped)} retries={path.Sum(p=>p.Retried)} max_queue={host.MaxBacklog}");
    }
}
