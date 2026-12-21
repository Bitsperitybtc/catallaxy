using System;
using System.IO;
using System.Diagnostics;
using Catallaxy.World;

internal sealed class WorldMeter:IDisposable
{
    readonly StreamWriter log;
    readonly MatchSample audit;
    public WorldMeter(string directory)
    {
        Directory.CreateDirectory(directory);
        log=new(new FileStream(Path.Combine(directory,"server.csv"),FileMode.CreateNew,FileAccess.Write,FileShare.Read));
        audit=new(Path.Combine(directory,"world.gz"));
        log.WriteLine("tick,stamp,hz,world,total,online,id,age,seats,bots,depth,input,output,rejected,frames,saves");
    }
    public void Log(Host host,long start,long end)
    {
        var world=host.World;
        var match=world.Match;
        int n=0;
        if(match!=null)
            foreach(var p in match.Entries)if(p.Bot)n++;
        long id=match?.Id??0;
        int age=match==null?-1:world.Time-match.Start;
        log.WriteLine($"{world.Time},{end},{Stopwatch.Frequency},{host.WorldTicks},{end-start},{world.Connected},{id},{age},{match?.Entries.Count??0},{n},{host.Depth},{host.InputPeak},{host.OutputPeak},{host.Rejected},{host.Broadcasts},{world.Saves}");
        if(world.Time%Wire.Interval==0 && world.Connected>0)
            audit.Write(world.Sim,id,match?.Fort?.View());
        if(world.Time%60==0)log.Flush();
    }
    public void Dispose(){log.Dispose();audit.Dispose();}
}
