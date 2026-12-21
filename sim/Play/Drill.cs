#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Catallaxy.World;

// All inputs are scoped to a single training run. Real-world times are
// relative to its start. Never log text entry, unbound keys or chat.
public record DrillPress(int Frame,int Number,Button Button,Layer Layer,long Microseconds);
public record DrawnCue(int Signal,int Frame,long Microseconds);
public record DrillLine(int Index,int Signal,int Impact,int Earliest,int? Drawn,int? KeyFrame,int? Arrived,
    int? Allowed,int? Started,string Verdict,bool Success,float? RenderToKeyMs,float? SimToStartMs,
    bool Selection,string Origin);

public sealed class Drill
{
    readonly Practice practice;
    readonly string controls;
    public readonly List<DrillPress> Presses=[];
    public readonly Dictionary<int,DrawnCue> Warnings=[];
    public readonly List<int> FocusLost=[];
    public readonly List<int> Hidden=[];
    public bool Changed {get;private set;}
    public int Images {get;private set;}
    public long FirstImage {get;private set;}
    public long LastImage {get;private set;}
    public float? Fps=>Images>1 && LastImage>FirstImage?1_000_000f*(Images-1)/(LastImage-FirstImage):null;

    public Drill(Practice room,Keymap map)
    {
        if(room.Mode!=Exercise.Guard || room.Me.Kind!=Kind.Kael)
            throw new ArgumentException("Kaels Paradeübung erforderlich");
        practice=room;
        controls=Bindings(map);
    }
    static string Bindings(Keymap k)=>k.Profile+"-"+k.Variant+"-"+
        string.Join("|",k.Keys.OrderBy(p=>p.Key).Select(p=>$"{p.Key}={p.Value}"));
    public void ObserveKeys(Keymap current)=>Changed|=controls!=Bindings(current);
    public void Image(int signal,int frame,long us,bool visible)
    {
        if(Images++==0)FirstImage=us;
        LastImage=us;
        if(signal<=0 || Warnings.ContainsKey(signal))return;
        if(!visible){if(!Hidden.Contains(signal))Hidden.Add(signal);return;}
        Warnings.Add(signal,new(signal,frame,us));
    }

    public DrillLine[] Lines()
    {
        var list=new List<DrillLine>();
        int last=0;
        foreach(var result in practice.Results)
        {
            // A key received after rendering step T first enters the battle at
            // T+1. Keep that distinction also for misses and interrupted casts.
            int signal=result.Signal,impact=result.Impact;
            int until=impact+24;
            var press=Presses.FirstOrDefault(x=>x.Frame>=signal && x.Frame<until && x.Button==Button.W);
            var prior=Presses.LastOrDefault(x=>x.Button==Button.W && x.Frame<signal && x.Frame>=Math.Max(signal-54,last));
            bool anticipated=press==null && prior!=null;
            press??=prior;
            Warnings.TryGetValue(signal,out var shown);
            var attempt=press==null?default:practice.Commands.LastOrDefault(
                x=>x.Slot==Slot.W && x.Number==press.Number);
            int? began=result.Input>=0?result.Input:attempt.Started>0?attempt.Started:null;
            int earliest=practice.Windows[list.Count];
            string reason=result.Success?"Pariert":anticipated?"Vor dem Signal":press==null?"Keine Eingabe":
                press.Frame>=impact?"Zu spät":attempt.Result==Outcome.None?"Verdrängt":
                attempt.Result!=Outcome.Started?attempt.Result switch{
                    Outcome.Cooldown=>"Lädt noch",Outcome.Locked=>"Gebunden",Outcome.Expired=>"Verfallen",
                    Outcome.Interrupted=>"Abgebrochen",_=>"Gesperrt"}:
                began<earliest?"Zu früh":began>impact?"Zu spät":"Außerhalb";
            float? ms=press!=null && shown!=null && press.Microseconds>=shown.Microseconds?
                (press.Microseconds-shown.Microseconds)/1000f:null;
            bool prepared=practice.SelectionTicks.Any(t=>t>=last && t<=impact);
            list.Add(new(list.Count+1,signal,impact,earliest,shown?.Frame,press?.Frame,
                attempt.Result!=Outcome.None?attempt.Arrived:null,
                attempt.Result!=Outcome.None?attempt.Allowed:null,began,reason,result.Success,
                ms,result.Milliseconds,prepared,press?.Layer.ToString()??""));
            last=until;
        }
        return list.ToArray();
    }
    public static float? Median(IEnumerable<float?> values)
    {
        float[] sorted=values.Where(x=>x.HasValue).Select(x=>x!.Value).Order().ToArray();
        int n=sorted.Length;
        return n==0?null:(sorted[(n-1)/2]+sorted[n/2])*.5f;
    }
}
