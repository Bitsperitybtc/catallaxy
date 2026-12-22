#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Tasks;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Tournament
{
    static int Seed(int series,int sample,int actor)
    {
        if(series is <0 or >999 || sample is <0 or >9999 || actor is <0 or >99)throw new ArgumentException();
        // One independent stream per contestant, stable across builds and sides.
        return 101+series*1000000+sample*100+actor;
    }
    static string Pair(Loadout l)=>$"{l.First+1}{l.Second+1}";
    static int PathFor(Loadout l)=>l.A==4?1:l.B==4?2:3;
    static readonly ParallelOptions Options=new(){MaxDegreeOfParallelism=Math.Min(16,Environment.ProcessorCount)};
    readonly record struct Fixture(int Sample,Challenger A,Challenger B,bool Swap)
    {
        public string Name=>$"{A.Kind}{PathFor(A.Build)}-{Pair(A.Build)}_{B.Kind}{PathFor(B.Build)}-{Pair(B.Build)}_{Sample}_{(Swap?1:0)}";
        public TrialDuel Start(bool record=false)=>new(Swap?B:A,Swap?A:B,record);
    }
    // Pre-registered outliers from 09-breite. Keep this panel unchanged on
    // fresh seeds even if another pair now wins the small screening sample.
    static Loadout ChallengerBuild(int k,bool weak=false)
    {
        string code=(weak?
            new[]{"246","335","234","345","312","156","245","135"}:
            new[]{"312","245","213","213","134","314","325","314"})[k];
        return Loadout.Template(code[0]-'1') with {First=(byte)(code[1]-'1'),Second=(byte)(code[2]-'1')};
    }
    static IEnumerable<Fixture> Fixtures(int series,int samples,string mode,string only)
    {
        var matchups=new List<(Kind,Loadout,Kind,Loadout)>();
        for(int i=0;i<Catalog.Available;i++)for(int x=0;x<3;x++)
        {
            var a=(Kind)i;var build=Loadout.Template(x);
            if(mode=="ref")
            {
                for(int j=i+1;j<Catalog.Available;j++)for(int y=0;y<3;y++)matchups.Add((a,build,(Kind)j,Loadout.Template(y)));
            }
            else if(mode is "focus" or "reserve")
            {
                if(x==0)
                    for(int j=0;j<8;j++)for(int y=0;y<3;y++)
                        matchups.Add((a,ChallengerBuild(i,mode=="reserve"),(Kind)j,Loadout.Template(y)));
            }
            else if(mode=="mirror")matchups.Add((a,build,a,build));
            else if(mode=="pairs")
            {
                for(byte u=0;u<6;u++)for(byte v=(byte)(u+1);v<6;v++)
                    foreach(var b in new[]{Kind.Kael,Kind.Liora,Kind.Orren})
                        matchups.Add((a,build with {First=u,Second=v},b,Loadout.Template(0)));
            }
            else throw new ArgumentException("ref, mirror, pairs");
        }
        foreach(var (a,x,b,y) in matchups)
        {
            if(only!="" && only!=a.ToString() && only!=b.ToString() && only!=$"{a}-{b}" && only!=$"{b}-{a}")continue;
            for(int i=0;i<samples;i++)
            {
                var left=new Challenger(a,x,i%4 is 0 or 2?Approach.Press:Approach.Read,Seed(series,i,0));
                var right=new Challenger(b,y,i%4 is 0 or 3?Approach.Press:Approach.Read,Seed(series,i,1));
                yield return new(i,left,right,false);
                yield return new(i,left,right,true);
            }
        }
    }

    sealed class Count
    {
        public int Lock,Longest,Streak,Root,Misses,Actions,Distance,Basics;
        public readonly int[] By=new int[(int)Slot.Basic+1];
        public void Track(Unit u,int t)
        {
            if(!u.Alive){Streak=0;return;}
            if(u.Stunned>t){Lock++;Streak++;Longest=Math.Max(Longest,Streak);}
            else Streak=0;
            if(u.Rooted>t)Root++;
            Distance+=(int)(V.Distance(u.At,u.Prev)*1000+.5f);
            if(!u.Action.Ready && u.Action.Start==t)
            {
                Actions++;
                By[(int)u.Action.Slot]++;
                if(u.Action.Slot==Slot.Basic)Basics++;
            }
        }
        public string Stats(Challenger c,Unit u)=>string.Join(',',c.Kind,PathFor(c.Build),Pair(c.Build),c.Style,c.Seed,
            u.Hp,u.MaxHp,u.Stats.Damage,u.Stats.Healing,u.Stats.Absorbed,Lock,Longest,Root,Misses,Distance,Actions,
            string.Join(',',By.Skip(1)));
    }
    static string Header(string prefix)=>string.Join(',',"hero,path,pair,style,seed,hp,max,dmg,heal,shield,lock,chain,root,miss,mm,casts,Q,W,E,R,D,F,A,S,dodge,basic"
        .Split(',').Select(s=>prefix+s));
    readonly record struct Result(Fixture Match,int Outcome,int Ticks,string Line);
    static Result Duel(Fixture fix)
    {
        var d=fix.Start();
        var a=new Count();var b=new Count();
        d.Sim.Trace=(u,t)=>{
            if(t.Result is not (Outcome.Started or Outcome.Buffered)) (u==d.West?a:b).Misses++;
        };
        while(!d.Over)
        {
            d.Step();
            a.Track(d.West,d.Sim.Now);b.Track(d.East,d.Sim.Now);
        }
        bool flip=fix.Swap;
        int n=(flip?-1:1)*d.Winner;
        int outcome=d.Timeout?2:n;
        var line=string.Join(',',fix.Name,fix.Sample,flip?1:0,d.Sim.Now,outcome,n,
            (flip?b:a).Stats(fix.A,flip?d.East:d.West),(flip?a:b).Stats(fix.B,flip?d.West:d.East));
        return new(fix,outcome,d.Sim.Now,line);
    }

    static void Archive(string folder,Result row)
    {
        string path=Path.Combine(folder,row.Match.Name+".json.gz");
        var d=row.Match.Start(true);
        while(!d.Over)d.Step();
        if(d.Sim.Now!=row.Ticks)throw new Exception("Abweichende Wiederholung");
        d.Tape!.Save(path);
        Watch(path,false);
    }
    static void Watch(string path,bool print)
    {
        var d=new TrialDuel(DuelTape.Read(path));
        var s=d.Sim;
        if(print)
        {
            Console.WriteLine($"{d.Left}   ↔   {d.Right}");
            s.Trace=(u,t)=>{if(t.Result!=Outcome.Started)Console.WriteLine($"{s.Now,4}   {u.Kind} {t.Slot} {t.Result}");};
        }
        while(!d.Over)
        {
            d.Step();
            if(!print)continue;
            if(s.Now%60==0)Console.WriteLine($"{s.Now,4}  {d.West.Hp,4}:{d.East.Hp,-4}   Δ {V.Distance(d.West.At,d.East.At),5:F2}   {d.West.At-War.Center}   {d.East.At-War.Center}");
            foreach(var e in s.Events)
            {
                if(e.Spark is Spark.Launch or Spark.Cast)continue;
                Console.WriteLine($"{s.Now,4}   {s.At(e.Actor)?.Kind,-6} {e.Spark,-8} {e.Slot,-6} {e.Amount,4}   {s.At(e.Target)?.Kind}");
            }
        }
        if(print)Console.WriteLine($"Geprüft bis {d.State}   {(d.Timeout?"Zeit":d.Winner==0?"Remis":d.Winner>0?"West":"Ost")}");
    }

    public static void Run(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        if(args is ["watch",var file]){Watch(file,true);return;}
        if(args is ["compare",var from,var into]){Compare(from,into);return;}
        if(args[0]=="record" || args[0]=="play")
        {BridgeReview(args);return;}
        if(args.Length<4)throw new ArgumentException("--balance ORDNER SERIE ANZAHL ref|pairs|mirror|focus|reserve|bridge|stack|draft|pick|formation|panel|aces|pursuit|rematch|squad [Klasse oder Paar]");
        var clock=Stopwatch.StartNew();
        var folder=args[0];var mode=args[3];
        int series=int.Parse(args[1]),samples=int.Parse(args[2]);
        Directory.CreateDirectory(folder);
        if(mode is "bridge" or "stack" or "draft" or "pick" or "formation" or "panel" or "aces" or "pursuit" or "rematch" or "squad")
        {
            Group(folder,series,samples,mode);
            Console.WriteLine($"{mode} {series}/{samples}   {samples*2} fights  {clock.Elapsed.TotalSeconds:F2}s  {Options.MaxDegreeOfParallelism} threads");
            return;
        }
        var batch=Fixtures(series,samples,mode,args.Length>4?args[4]:"").ToArray();
        if(batch.Length==0)throw new Exception("Leere Auswahl");
        var results=new Result[batch.Length];
        Parallel.For(0,batch.Length,Options,i=>results[i]=Duel(batch[i]));
        File.WriteAllLines(Path.Combine(folder,mode+".csv"),results.Select(r=>r.Line)
            .Prepend("name,sample,flip,ticks,result,official,"+Header("a_")+","+Header("b_")));
        string replays=Path.Combine(folder,mode);
        Directory.CreateDirectory(replays);
        int saved=0;
        foreach(var g in results.GroupBy(r=>(r.Match.A.Kind,r.Match.B.Kind)))
        {
            int wins=g.Count(r=>r.Outcome==1),loss=g.Count(r=>r.Outcome==-1),draw=g.Count(r=>r.Outcome==0),expired=g.Count(r=>r.Outcome==2);
            Console.WriteLine($"{g.Key,-16} {wins*100f/Math.Max(1,wins+loss),5:F1}%   {wins,5} {loss,5} {draw,4} {expired,4}    {g.Average(r=>r.Ticks)/60,5:F1}s");
            // Keep the median length fight for each result, including unfavorable outcomes.
            foreach(var q in g.GroupBy(r=>r.Outcome))
            {
                Archive(replays,q.OrderBy(r=>r.Ticks).ElementAt(q.Count()/2));saved++;
            }
        }
        Console.WriteLine($"{mode} {series}/{samples}   {batch.Length} fights   {saved} geprüfte Bänder    {clock.Elapsed.TotalSeconds:F2}s   {Options.MaxDegreeOfParallelism} threads");
    }
}
