#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Collections.Generic;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static class SiegeBench
{
    static string Round(int seed,bool small,Strategy attack,Strategy defense,int reverse,bool verbose)
    {
        using var store=new Archive(":memory:");
        var play=new SiegeReplay(store,seed,small,attack,defense,reverse);
        var realm=play.World;var war=play.War;var fort=war.Fort!;
        var left=play.Left;var right=play.Right;
        int n=left.Length;
        if(!verbose && war.Entries.Count!=2)throw new Exception("seats");
        var clock=Stopwatch.StartNew();
        int last=0,idle=0;
        var walking=new Dictionary<int,(V At,int Since)>();
        while(realm.Match!=null)
        {
            play.Next();
            int t=realm.Time-war.Start;
            if(t<0 || realm.Match==null)continue;
            if(verbose && fort.View().LastEvent>last)
            {
                last=fort.View().LastEvent;
                Console.WriteLine($"{t/60.0,6:F1}s  {fort.View().News}");
            }
            foreach(var p in war.Entries)
            {
                var u=p.Body;
                if(!realm.Terrain.CanStand(u.At))
                    throw new Exception($"outside {u.Kind} side={u.Side} #{p.Seat} t={t} seed={seed} size={n} plan={attack}/{defense}/{reverse} action={u.Action.Slot} from {u.Prev} goal={u.Action.Goal} dir={u.Action.Direction} at {u.At}");
                if(t%120!=0)continue;
                if(!u.Alive || !walking.TryGetValue(u.Id,out var prior) || !Siege.Close(u.At,prior.At,.9f) || u.Contact>realm.Time-150)
                    walking[u.Id]=(u.At,t);
                else if(t-prior.Since>=60*20)
                {
                    if(u.At.X<-20 && fort.Open!=Access.None || u.At.X<-60)
                    {
                        idle++;
                        if(verbose)Console.WriteLine($"WAIT {t} {u.Kind}/{u.Side}/{p.Seat} at {u.At} intent {u.LastMove} prev {prior.At} since {prior.Since}");
                    }
                }
            }
            if(verbose && t%1800==0)
            {
                var s=fort.View();
                Console.WriteLine($"{t/60,4}s  ram {s.Ram*100/Siege.Run}% locks {s.Turned} north {s.North.Owner}/{s.North.Change} south {s.South.Owner}/{s.South.Change} stalled {idle} elapsed {clock.Elapsed.TotalSeconds:F2}s");
                foreach(int side in new[]{War.West,War.East})
                    Console.WriteLine(string.Join(' ',war.Entries.Where(x=>x.Body.Side==side).OrderBy(x=>x.Seat).Select(x=>x.Body.Alive?$"{x.Body.At.X:F0},{x.Body.At.Y-360:F0}":"†")));
            }
            if(t>Siege.Limit)throw new Exception("late");
        }
        var result=realm.Report!;
        var tree=result.Fort!;
        if(result.Lines.Length!=n*2 || result.Lines.Count(p=>p.Bot)!=n*2-2)throw new Exception("roster");
        var a=result.Lines.Where(p=>p.Team==War.West).ToArray();
        var b=result.Lines.Where(p=>p.Team==War.East).ToArray();
        return string.Join(',',n,seed,reverse,attack,defense,result.Winner,result.Ticks,tree.RamAt,tree.LocksAt,tree.FirstTower,
            tree.Captures,tree.Retakes,tree.Attempts,tree.Broken,tree.PeakBell,tree.DeathsAtSpawn,tree.TotalWaves,idle,
            a.Sum(x=>x.Goal),b.Sum(x=>x.Goal),a.Sum(x=>x.Deaths),b.Sum(x=>x.Deaths),a.Sum(x=>x.Saves),b.Sum(x=>x.Saves),
            string.Join('+',left),string.Join('+',right));
    }

    public static void Run(string[] args)
    {
        CourtPath.WarmUp();
        const string header="players,seed,swapped,attack,defense,winner,ticks,gate,locks,tower,captures,retakes,attempts,breaks,bell,spawn,waves,stuck,redGoal,blueGoal,redDeaths,blueDeaths,redSaves,blueSaves,red,blue";
        if(args.Length<5 || args.Length==5 && args[4]=="reverse")
        {
            var line=Round(args.Length>0?int.Parse(args[0]):83,args.Length>1 && args[1]=="4",
                args.Length>2?(Strategy)int.Parse(args[2]):Strategy.Split,args.Length>3?(Strategy)int.Parse(args[3]):Strategy.Split,args.Length==5?1:0,true);
            Console.WriteLine(header);Console.WriteLine(line);return;
        }
        string path=args[0];
        int seed=int.Parse(args[1]),samples=int.Parse(args[2]),size=int.Parse(args[3]),modes=int.Parse(args[4]);
        var jobs=(from i in Enumerable.Range(seed,samples)
            from count in new[]{4,16} where size==0 || size==count
            from tactic in Enumerable.Range(0,modes)
            from reverse in new[]{0,1}
            select(i,count,tactic,reverse)).ToArray();
        string[] results=new string[jobs.Length];
        var time=Stopwatch.StartNew();
        Parallel.For(0,jobs.Length,new ParallelOptions{MaxDegreeOfParallelism=Math.Min(12,Environment.ProcessorCount)},i=>
        {
            var (key,n,k,flip)=jobs[i];
            results[i]=Round(key,n==4,(Strategy)(k%3),(Strategy)(k/3),flip,false);
            Console.WriteLine($"{i+1,4}/{jobs.Length} {time.Elapsed.TotalSeconds:F1}  {results[i]}");
        });
        File.WriteAllLines(path,results.Prepend(header));
    }
}
