#nullable enable
using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Diagnostics;
namespace Catallaxy.World;

// Opt-in local measurements. No login, profile, name or chat content. Exact
// single-precision coordinates make any disagreement inspectable afterwards.
public sealed class MatchSample : IDisposable
{
    readonly StreamWriter log;
    readonly StringBuilder line=new(1600);
    public MatchSample(string path)
    {
        log=new(new GZipStream(new FileStream(path,FileMode.CreateNew,FileAccess.Write),CompressionLevel.Fastest));
    }
    static int Bits(float f)=>BitConverter.SingleToInt32Bits(f);
    public void Write(Battle sim,long id,SiegeView? fort)
    {
        long stamp=Stopwatch.GetTimestamp();
        line.Clear();
        line.Append(stamp).Append(' ').Append(sim.Now).Append(' ').Append(id).Append('|');
        if(fort!=null)
        {
            line.Append((int)fort.Open).Append(',').Append(fort.Ram).Append(',').Append(fort.Turned)
                .Append(',').Append(fort.North.Owner).Append(',').Append(fort.North.Change)
                .Append(',').Append(fort.South.Owner).Append(',').Append(fort.South.Change);
            for(int i=0;i<3;i++)
                line.Append(',').Append(fort.Work(i)?.Id??-1).Append(',').Append(fort.Work(i)?.End??0);
        }
        foreach(var u in sim.Actors)
        {
            if(!u.Player || u.Hidden)continue;
            line.Append('|').Append(u.Id).Append(',').Append(u.Side).Append(',').Append(Bits(u.At.X)).Append(',')
                .Append(Bits(u.At.Y)).Append(',').Append(u.Hp).Append(',').Append(u.Target).Append(',')
                .Append(u.Action.Ready?-1:u.Action.Target);
        }
        log.WriteLine(line);
    }
    public void Dispose()=>log.Dispose();
}
