#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static class SiegeLoad
{
    const string Dawn="Distelfalken",Dusk="Wolkenschilde";
    static void Check(bool ok,string detail)
    {
        if(!ok)throw new IOException(detail);
    }

    sealed class Seat:IDisposable
    {
        readonly int port;
        readonly Login profile;
        readonly MatchSample? received,presented;
        readonly int index;
        readonly Conditions link;
        readonly bool hold;
        readonly int first;
        Client client;
        Playback playback=new();
        SiegePilot? orders;
        Message previous;
        int packet,requests,last,round,seat=-1,id=-1;
        int openAgain,read;
        long transferred,matchId;
        public bool Joined;
        public long Complete;
        public int Lag=>client.Lag;
        public int Pending=>Math.Max(0,packet-playback.Acknowledged);
        public int Received=>read+client.Packets;
        public long Bytes=>transferred+client.Bytes;
        public int Sent=>link.Sent;
        public int Dropped=>link.Dropped;
        public int Retries=>link.Retried;
        public int Tick=>playback.LastServerTick;
        public bool IsHere=>!client.Closed && playback.Frame!=null;
        public bool Enlisted=>playback.Frame?.You.Data.Guild==Name;
        public bool Returning {get;private set;}
        public bool CameBack {get;private set;}
        public int Issued=>requests;
        public string Name=>index<16?Dawn:Dusk;
        public Snapshot? View=>playback.Frame;
        public Seat(int i,int port,string directory,bool holdFirst,int strategy)
        {
            this.port=port;index=i;first=strategy;hold=holdFirst;
            profile=new(Wire.Version,Guid.NewGuid().ToString("N"),"Wacht "+(i+1),(Kind)(i%8));
            link=new(3058+i*7717,50,10,1);
            client=new(port,profile,link);
            if(i%16==0)
            {
                string key=i==0?"a":"b";
                received=new(Path.Combine(directory,key+".gz"));
                presented=new(Path.Combine(directory,key+"-play.gz"));
            }
        }
        public void Drop(int frame)
        {
            Check(seat>=0 && matchId!=0,"rejoin requires a live match");
            read+=client.Packets;transferred+=client.Bytes;
            client.Dispose();openAgain=frame+90;
            Console.WriteLine($"DETACH client={index} tick={Tick} id={id} seat={seat}");
        }
        public void Advance(int frame,bool leaders,bool allowStart)
        {
            if(openAgain!=0)
            {
                if(frame<openAgain)return;
                playback=new();client=new(port,profile,link);
                previous=default;packet=0;openAgain=0;Returning=true;
            }
            Check(!client.Closed,$"Client {index} disconnected {client.Error} t={frame}");
            bool fresh=client.Pump();
            if(fresh)
            {
                var raw=client.Latest!;
                received?.Write(raw.Sim,raw.People.Arena?.Id??0,raw.People.Arena?.Fort);
                playback.Receive(raw);
            }
            var scene=playback.Frame;
            if(scene==null)return;
            var active=scene.People.Arena;
            var u=scene.Me;
            int now=scene.Sim.Now;
            if(id<0)id=u.Id;
            Check(id==u.Id && u.Kind==profile.Kind,"changed character");
            Message next=default;
            if(u.Side is War.West or War.East && active?.Fort is SiegeView keep)
            {
                if(matchId!=active.Id)
                {
                    round++;matchId=active.Id;
                    seat=scene.People.Players.Single(p=>p.Id==u.Id).Seat;
                    Check(seat>=0 && seat<16 && keep.Small==false,"missing seat");
                    Check((u.Side==War.West?active.LeftName:active.RightName)==Name,"guild split");
                    if(round>1)Check(active.RightName==scene.People.Defenders,"champion assignment lost");
                    int key=first>=0?first:((round+1)%3);
                    Strategy tactic=u.Side==War.West?(Strategy)key:Strategy.Split;
                    orders=new SiegePilot(16535+round*9437+index*791,
                        index%4<2?Approach.Press:Approach.Read,tactic,(round+index/16)&1);
                    Joined=true;previous=default;last=0;
                }
                if(Returning)
                {
                    Check(seat==scene.People.Players.Single(p=>p.Id==id).Seat,"rejoin lost seat");
                    Returning=false;CameBack=true;
                    Console.WriteLine($"REJOIN_OK client={index} tick={now} id={u.Id} seat={seat} match={matchId}");
                }
                if(now>=active.Start && !(hold && round==1 && u.Side==War.West))
                {
                    if(fresh)next=orders!.Decide(scene.Sim,u,seat,active.Id,active.Start,keep);
                    else next=new(previous.Command with {Cast=Slot.None,Charge=0,Edge=InputEdge.None});
                }
            }
            else
            {
                if(Joined && scene.People.Report is {Fort:{} result} report && report.Id==matchId)
                {
                    Check(report.Lines.Length==32 && !report.Lines.Any(x=>x.Bot),"expected 32 protocol clients");
                    Check(report.Winner is War.West or War.East && scene.People.Banner==scene.People.Defenders &&
                        scene.People.Banner==(report.Winner==War.West?result.Attack:result.Defense),"banner missing");
                    Joined=false;Complete=matchId;last=now;
                    if(index==0)
                        Console.WriteLine($"RESULT n={round} id={matchId} winner={report.Winner} ticks={report.Ticks} banner={scene.People.Banner} gate={result.RamAt} locks={result.LocksAt} towers={result.Captures} attempts={result.Attempts} deaths={report.Lines.Sum(f=>f.Deaths)}");
                }
                if(!Enlisted && (leaders || index%16==0) && (last==0 || now-last>=90))
                {
                    last=now;
                    next=new(default,new(index%16==0?Verb.CreateGuild:Verb.JoinGuild,Text:Name));
                }
                else if(allowStart && Enlisted && (last==0 || now-last>92))
                {
                    string holder=scene.People.Defenders;
                    int side=(holder==""?index>=16:holder==Name)?War.East:War.West;
                    last=now;
                    next=new(default,new(Verb.JoinSiege,Index:side,Build:Loadout.Template((index+round)%3)));
                }
            }
            next=next with {Command=next.Command with {Number=++packet}};
            if(next.Request.Verb!=Verb.None || next.Command.Cast!=Slot.None)requests++;
            client.Push(next);
            previous=next;
            playback.Step(next.Command,fresh);
            if(frame%3==0 || active==null || now<active.Start)
                presented?.Write(scene.Sim,active?.Id??0,active?.Fort);
        }
        public void Dispose()
        {
            client.Dispose();received?.Dispose();presented?.Dispose();
        }
    }

    public static void Run(int port,string dir,int seconds,string[] options)
    {
        Check(seconds>0 && seconds<=10800,"invalid duration");
        Directory.CreateDirectory(dir);
        bool rejoin=options.Contains("--rejoin"),finish=options.Contains("--finish") || seconds>=1800;
        bool holdFirst=options.Contains("--defend");
        int first=options.Contains("--bridge")?1:options.Contains("--wheels")?2:-1;
        CourtPath.WarmUp();
        var seats=new List<Seat>();
        long previous=-1,previousReady=0,stamp=0;
        int games=0,live=0,grace=-1,commands=0,cooling=0;
        int drops=0,latencyPeak=0,lagPeak=0;
        using var sample=new StreamWriter(new FileStream(Path.Combine(dir,"clients.csv"),FileMode.CreateNew,FileAccess.Write,FileShare.Read));
        sample.WriteLine("frame,stamp,hz,tick,online,enlisted,playing,depth,peak,lag,packets,bytes,sent,lost,retries,issued,load");
        bool enough=false,end=false;
        try
        {
            for(int i=0;i<32;i++)seats.Add(new(i,port,dir,holdFirst,first));
            long origin=Stopwatch.GetTimestamp();
            int clock=0;
            int deadline=(seconds+1300)*60;
            while(++clock<=deadline)
            {
                bool joined=seats[0].Enlisted && seats[16].Enlisted;
                bool ready=seats.All(s=>s.Enlisted && s.IsHere);
                if(!ready && clock>600 && !rejoin)throw new Exception("guilds not ready");
                if(ready && previousReady==0)
                {
                    previousReady=clock;
                    Console.WriteLine($"GUILDS t={clock} all={seats.Count} {Dawn} / {Dusk}");
                }
                var head=seats[0];
                var war=head.View?.People.Arena;
                bool active=war!=null && head.Tick>=war.Start;
                if(active)
                {
                    if(war!.Id!=previous)
                    {
                        previous=war.Id;games++;
                        Check(war.Parties.Length==32 && head.View!.People.Players.Count(x=>x.Seat>=0 && !x.Bot)==32,
                            "server filled a protocol slot with a bot");
                        Console.WriteLine($"ROUND n={games} id={war.Id} start={war.Start} {war.LeftName} / {war.RightName} clients=32");
                    }
                    if(rejoin && drops==0 && head.Tick-war.Start>355)
                    {
                        seats[21].Drop(clock);drops++;
                    }
                }
                if(head.Complete!=0 && head.Complete!=stamp)
                {
                    stamp=head.Complete;cooling=clock+138;
                }
                if(active && ready)live++;
                enough=live>=seconds*60+120 && (seconds<1800 || games>=2);
                if(enough && !finish){end=true;break;}
                if(enough && !active && stamp>0 && seats.All(s=>s.Complete==stamp))
                {
                    if(grace<0)grace=clock;
                    if(clock-grace>146){end=true;break;}
                }
                bool start=ready && previousReady!=0 && clock-previousReady>115 && !enough &&
                   clock>=cooling && (stamp==0 || seats.All(s=>s.Complete==stamp));
                long begin=Stopwatch.GetTimestamp();
                foreach(var s in seats)s.Advance(clock,joined,start);
                long now=Stopwatch.GetTimestamp();
                int online=seats.Count(s=>s.IsHere),playing=seats.Count(s=>s.Joined);
                int depth=seats.Sum(s=>s.Lag),peak=seats.Max(s=>s.Lag);
                int lag=seats.Max(s=>s.Pending);
                lagPeak=Math.Max(lagPeak,lag);
                latencyPeak=Math.Max(latencyPeak,peak);
                if(clock>850 && games==0)throw new IOException($"failed to form a full match {online}/{playing} {head.View?.You.Hint}");
                if(clock%6==0)
                {
                    commands=seats.Sum(s=>s.Issued);
                    sample.WriteLine($"{clock},{now},{Stopwatch.Frequency},{head.Tick},{online},{seats.Count(s=>s.Enlisted)},{playing},{depth},{peak},{lag},{seats.Sum(s=>s.Received)},{seats.Sum(s=>s.Bytes)},{seats.Sum(s=>s.Sent)},{seats.Sum(s=>s.Dropped)},{seats.Sum(s=>s.Retries)},{commands},{now-begin}");
                }
                if(clock%1800==0 || clock==600)
                {
                    sample.Flush();
                    Console.WriteLine($"PROGRESS frame={clock} live={live/60} s tick={head.Tick} seats={playing} queue={depth} maxQueue={latencyPeak} maxAck={lagPeak} actions={commands} ram={war?.Fort?.Ram} doors={war?.Fort?.Open} objectives={war?.Left} last={war?.Fort?.News}");
                }
                long due=origin+clock*Stopwatch.Frequency/60;
                int ms=(int)((due-Stopwatch.GetTimestamp())*1000/Stopwatch.Frequency);
                if(ms>0)Thread.Sleep(ms);
            }
            Check(end && enough && seats.All(s=>s.IsHere && s.Dropped>0),"probe did not complete");
            if(rejoin)Check(seats[21].CameBack,"participant did not return");
            int lost=seats.Sum(s=>s.Dropped),sent=seats.Sum(s=>s.Sent),retry=seats.Sum(s=>s.Retries);
            Console.WriteLine($"SIEGE_LOAD_OK games={games} frames={clock} active={live} seconds={(Stopwatch.GetTimestamp()-origin)/(double)Stopwatch.Frequency:F3} sockets=32 rejoin={drops} maxQueue={latencyPeak} maxAck={lagPeak} sent={sent} lost={lost} retried={retry} last={stamp}");
        }
        finally{foreach(var seat in seats)seat.Dispose();}
    }
}
