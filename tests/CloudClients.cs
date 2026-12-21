#nullable enable
using System;
using System.Linq;
using System.Threading;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    // Accelerated real sockets. Inputs come exclusively from each received
    // snapshot. Reconnect once between notes and once in mid-flight.
    public static void CloudClients()
    {
        using var store=new Archive(":memory:");
        var data=store.Read();
        var first=new Login(Wire.Version,Identity(),"Mira",Kind.Liora);
        var second=new Login(Wire.Version,Identity(),"Nacht",Kind.Kael);
        foreach(var login in new[]{first,second})
            data.Heroes[login.Ticket]=new(){Id=data.Id(),Name=login.Name,Kind=login.Kind,Health=900,
                Position=login==first?new V(981,5):CloudSong.Hollows[0]};
        store.Save(data,[]);
        var world=new Realm(store);world.SeedProvince();
        using var host=new Host(world,0);
        Client? a=new(host.Port,first),b=null;
        var lead=new CloudWalk();var helper=new CloudWalk();
        int dropped=0,returned=0,uid=-1,joins=0,stamp=0;
        bool began=false,resumed=false;
        try
        {
            for(int t=1;t<=4600;t++)
            {
                host.Step();
                if(t%Wire.Interval!=0)continue;
                void Step(Client? actor,CloudWalk plan)
                {
                    if(actor==null)return;
                    Test(!actor.Closed,"no unexpected disconnect");
                    if(!SpinWait.SpinUntil(()=>actor.Pump(),8))return;
                    var view=actor.Latest!;
                    var v=plan.Decide(view);
                    actor.Push(v with {Command=v.Command with {Number=t}});
                }
                Step(a,lead);Step(b,helper);
                if(a?.Latest!=null && uid<0)uid=a.Latest.Me.Id;
                var song=b?.Latest?.People.Whale??a?.Latest?.People.Whale;
                if(song==null)
                {
                    if(lead.Done && helper.Done)break;
                    continue;
                }
                if(song.Notes==1 && b==null)
                {
                    b=new(host.Port,second);joins++;
                    Console.WriteLine($"CLOUD_JOIN late guest t={t} song={song.Id} note=1");
                }
                if(b?.Latest==null)continue;
                if(joins==1 && b.Latest.People.Players.Length==2 && !began)
                {
                    Test(b.Latest.People.Players.All(p=>p.Group==-1),"natural help");
                    began=true;
                    a!.Dispose();a=null;dropped=t;
                }
                if(a==null && song.Notes==2 && joins==1)
                {
                    a=new(host.Port,first);lead=new();joins++;returned=t;
                }
                if(a?.Latest!=null && joins==2 && stamp==0)
                {
                    Test(a.Latest.Me.Id==uid && a.Latest.People.Whale?.Notes==2,"return to a later note");
                    stamp=t;
                    Console.WriteLine($"CLOUD_REJOIN same-player={uid} gone={returned-dropped} t={t} note=2");
                }
                if(joins==2 && a!=null && song.Flying(t) && t>song.Launch+93)
                {
                    Test(song.Riders.Length==2 && song.Riding(uid),"both aboard");
                    a.Dispose();a=null;joins++;dropped=t;
                }
                if(joins==3 && t-dropped>=126)
                {
                    a=new(host.Port,first);lead=new();joins++;
                }
                if(joins==4 && a?.Latest!=null && !resumed)
                {
                    var x=a.Latest.People.Whale;
                    Test(x!=null && x.Flying(t) && x.Riding(uid) && a.Latest.Me.Id==uid,"resume flight");
                    resumed=true;
                    Console.WriteLine($"CLOUD_REJOIN same-player={uid} gone={t-dropped} t={t} riders={x!.Riders.Length} in flight");
                }
            }
            Test(lead.Done && helper.Done && joins==4 && resumed && stamp>0 && host.Rejected==0,"complete two-client route");
            foreach(var x in new[]{a,b})
            {
                var report=x!.Latest!;
                Test(report.People.Stories.Length==1 && report.You.Data.Bestiary[Kind.Whale].Kills==1 && report.You.Data.Experience==102,
                    "both profiles credited once");
            }
            Console.WriteLine($"CLOUD_CLIENTS_OK t={world.Time} notes=3 disconnected=2 awards=2 stories=1 rejected={host.Rejected}");
        }
        finally {a?.Dispose();b?.Dispose();}
    }
}
