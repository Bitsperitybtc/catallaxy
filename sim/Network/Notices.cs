#nullable enable
using System;

namespace Catallaxy.World;

// Last rendered time is not an acknowledgement. Playback advances the
// local frame between received snapshots, so track the packet tick here.
internal sealed class Notices
{
    int accepted=-1,side=-1,identity=-1;
    long arena=-1;
    internal Snapshot Receive(Snapshot next)
    {
        int now=next.Sim.Now;
        bool transfer=next.Arena!=arena || next.Me.Side!=side || next.Me.Id!=identity || now<accepted;
        int previous=transfer?now-1:Math.Max(accepted,now-Wire.FlashTicks);
        var events=next.Sim.Events;
        int n=0;
        for(int i=0;i<events.Count;i++)
        {
            var f=events[i];
            if(f.Tick<=previous || f.Tick>now || next.Sim.At(f.Actor)==null)continue;
            events[n++]=f;
        }
        if(n<events.Count)events.RemoveRange(n,events.Count-n);
        accepted=now;arena=next.Arena;identity=next.Me.Id;side=next.Me.Side;
        return next;
    }
}
