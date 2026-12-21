using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Catallaxy.World;

namespace Catallaxy.Play;

internal partial class Playfield
{
    internal Drill? recorder;
    internal DrillLine[]? DrillSummary;
    internal bool DrillPrompt;
    internal int SeriesId;
    internal int SeriesPosition;
    internal bool ScriptedDrill;
    internal string TrialFile="";
    internal string StorageError="";
    internal bool MoreRounds=>SeriesId>0 && SeriesPosition<2;
    internal readonly List<(Layout Layout,int Hits,float? Median,bool Valid)> previousRounds=[];
    readonly string seriesKey=Guid.NewGuid().ToString("N");
    bool tracing;
    internal int DrawnSignal;
    ulong drillStart;
    long SinceStart=>(long)(Godot.Time.GetTicksUsec()-drillStart);
    internal bool TrialPage=>DrillPrompt || DrillSummary!=null;
    internal bool DrillValid=>recorder!=null && !recorder.Changed && recorder.FocusLost.Count==0 &&
        recorder.Warnings.Count==10 && DrillSummary!=null && DrillSummary.All(r=>!r.Success || r.RenderToKeyMs!=null) &&
        Room?.SelectionTicks.Count>=4 && DrillSummary.Where(r=>r.Index is 2 or 4 or 7 or 9).All(r=>r.Selection);

    void SetUpTrial()
    {
        if(!Options.Has("--guard"))return;
        ScriptedDrill=Options.Has("--drill-check");
        int number=Options.Number("--series",0);
        if(number is <1 or >8)return;
        SeriesId=number;
        // Two AB and two BA sequences in each block. Each movement profile
        // has one of each order. Only the local, numbered seat is retained.
        Config.Profile=(number-1)%4<2?Profile.Mouse:Profile.Wasd;
        Config.Variant=Layout.Reference;
    }
    void RecordDrill()
    {
        DrillSummary=null;DrillPrompt=false;
        recorder=null;TrialFile=StorageError="";DrawnSignal=0;
        if(Room?.Mode!=Exercise.Guard)return;
        if(!tracing && DisplayServer.GetName()!="headless")
        {
            RenderingServer.FramePostDraw+=DrawnWarning;
            tracing=true;
        }
        DrillPrompt=SeriesId>0;
        StartClock();
    }
    void StartClock()
    {
        recorder=new(Room!,Pad.Keys);drillStart=Godot.Time.GetTicksUsec();
    }

    void DrawnWarning()
    {
        if(recorder==null || TrialPage || Room==null)return;
        var rival=Room.Rival;
        var action=rival.Action;
        int cue=action.Slot!=Slot.None && action.Start>0 && Time<action.Impact?action.Start:0;
        bool visible=cue>0 && DrawnSignal==cue && Pad.Panel is Layer.Game or Layer.Placement or Layer.Wheel;
        recorder.Image(cue,Time,SinceStart,visible);
    }
    void RecordPress(Press press,Layer before)
    {
        if(recorder==null || TrialPage || press.Button==Button.None)return;
        recorder.Presses.Add(new(Time,Pad.Sequence+1,press.Button,before,SinceStart));
    }
    void FinishDrill()
    {
        recorder!.ObserveKeys(Pad.Keys);
        DrillSummary=recorder.Lines();
        TrialFile="";Open(Layer.Game);Until=0;
        Report("guard");
        Snap($"Paraden-{SeriesPosition}-{Config.Profile}-{Config.Variant}");
    }

    internal void DrillContinue()
    {
        if(DrillPrompt)
        {
            StartClock();
            DrillPrompt=false;Pad.Clear();ui.Reset();ui.QueueRedraw();
            return;
        }
        if(!MoreRounds)
        {
            if(SeriesId>0)CloseGame();
            else Train(Kind.Kael,Exercise.Hunt,Hero.Build);
            return;
        }
        previousRounds.Add((Config.Variant,DrillSummary!.Count(r=>r.Success),
            Drill.Median(DrillSummary!.Where(r=>r.Success).Select(r=>r.RenderToKeyMs)),DrillValid));
        SeriesPosition++;
        bool directFirst=SeriesId%2==1;
        Config.Variant=(SeriesPosition==1)==directFirst?Layout.Direct:Layout.Shift;
        Pad=new(Config.Map()){Preview=Config.Preview};
        Train(Kind.Kael,Exercise.Guard);
    }
    internal void DrillAgain()=>Train(Kind.Kael,Exercise.Guard);

    void DrillInput(InputEvent evt)
    {
        if(evt is InputEventMouseMotion motion){PointerAt(motion.Position);ui.QueueRedraw();return;}
        if(evt is InputEventMouseButton {ButtonIndex:MouseButton.Left,Pressed:true} click)
        {ui.Click(click.Position);return;}
        if(evt is not InputEventKey {Pressed:true,Echo:false} k)return;
        Key code=k.Keycode!=Key.None?k.Keycode:k.PhysicalKeycode;
        if(code is Key.Enter or Key.KpEnter){DrillContinue();return;}
        if(code==Key.F3)DrillAgain();
        if(code==Key.F6 && DrillSummary!=null){Report("guard");ui.QueueRedraw();}
        if(code==Key.Escape)CloseGame();
    }

    internal void Report(string name)
    {
        if(Room==null)return;
        recorder?.ObserveKeys(Pad.Keys);
        var timings=DrillSummary??recorder?.Lines()??[];
        var successes=Room.Results.Where(x=>x.Success).ToArray();
        string source=ScriptedDrill?"automatic":DisplayServer.GetName()=="headless"?"headless":"interactive";
        string variant=Config.Variant.ToString(),profile=Config.Profile.ToString();
        var data=new{ Format=2,Source=source,Series=SeriesId,SeriesPosition,Group=seriesKey,Qualified=DrillValid && source=="interactive",Complete=DrillValid,
            Seed=83,Hertz=Battle.Hz,Room.Mode,Config.Variant,Config.Profile,Hero.Kind,Hero.Build,
            VariantName=variant,ProfileName=profile,Config.Preview,Config.Quality,Config.Reduced,Config.NoShake,Config.Quiet,
            Bindings=Pad.Keys.Keys.ToDictionary(p=>p.Key.ToString(),p=>p.Value),
            Room.Commands,Room.Results,Room.SelectionTicks,Successes=successes.Length,
            MedianMs=Drill.Median(successes.Select(x=>x.Milliseconds)),Missed=Room.Results.Count(x=>x.Input<0),
            MedianDrawnMs=Drill.Median(timings.Where(x=>x.Success).Select(x=>x.RenderToKeyMs)),
            Events=recorder?.Presses,Drawn=recorder?.Warnings,FocusLost=recorder?.FocusLost,
            Hidden=recorder?.Hidden,Changed=recorder?.Changed,Images=recorder?.Images,FrameRate=recorder?.Fps,
            Timing=timings};
        try
        {
            string root=ScriptedDrill && Options.Value("--trace") is {Length:>0} trace?
                trace:Path.Combine(Preferences.Folder,"practice");
            if(ScriptedDrill)root=Path.Combine(root,"automatic");
            Directory.CreateDirectory(root);
            string file=Path.Combine(root,$"{DateTime.UtcNow:yyyyMMdd-HHmmssfff}-{seriesKey[..8]}-{name}-{profile}-{variant}.json");
            var buffer=JsonSerializer.SerializeToUtf8Bytes(data,new JsonSerializerOptions{IncludeFields=true});
            using(var output=new FileStream(file,FileMode.CreateNew,System.IO.FileAccess.Write))output.Write(buffer);
            TrialFile=file;StorageError="";
            Note("Übung gespeichert   ·   "+Path.GetFileName(file));
            GD.Print($"EXERCISE_REPORT {file}");
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
        {
            StorageError="Speichern fehlgeschlagen   ·   Mit F6 erneut versuchen";
            Note(StorageError);GD.PushWarning(ex.Message);
        }
    }
}
