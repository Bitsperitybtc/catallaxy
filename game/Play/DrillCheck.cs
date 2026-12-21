using Godot;
using System;
using System.Linq;
using Catallaxy.World;

namespace Catallaxy.Play;

internal partial class Playfield
{
    int pageTicks,openedWheel,guardTick,lateGuard;
    bool DriveDrill()
    {
        void KeyTap(Key code,bool shift=false)
        {
            foreach(bool down in new[]{true,false})
            {
                using var key=new InputEventKey{Keycode=code,PhysicalKeycode=code,Pressed=down,ShiftPressed=shift};
                Input.ParseInputEvent(key);
            }
            Input.FlushBufferedEvents();
        }
        void Tap(Button button)
        {
            var key=Pad.Keys.Keys[button];
            KeyTap(Enum.Parse<Key>(key.Code),key.Shift);
        }
        void Pick()
        {
            foreach(bool down in new[]{true,false})
            {
                using var click=new InputEventMouseButton{Position=new(720,273),ButtonIndex=MouseButton.Left,Pressed=down};
                GetViewport().PushInput(click,true);
            }
        }
        void Check(bool success,string detail)
        {
            if(success)return;
            GD.PushError($"DRILL_FAILED {detail} panel={Pad.Panel} t={Time} step={Clock}");
            GetTree().Quit(1);
        }

        bool errors=Options.Has("--drill-errors");
        if(TrialPage)
        {
            if(++pageTicks==6 && DrillPrompt)Snap("Bereit-"+SeriesPosition);
            if(pageTicks<23)return true;
            pageTicks=openedWheel=guardTick=lateGuard=0;
            if(DrillSummary is DrillLine[] rows)
            {
                Check(rows.Length==10 && Room!.SelectionTicks.Count==4 && TrialFile!="","not saved");
                Check(rows.Count(x=>x.Success)==(errors?7:10),"failed count");
                Check(rows.All(x=>x.Arrived==null || x.Arrived==x.KeyFrame+1),"arrival");
                Check(rows.Where(x=>x.Index is 2 or 4 or 7 or 9).All(x=>x.Selection),"selection");
                Check(rows.Where(x=>x.Success).All(x=>x.Started==x.Arrived),"extra delay");
                if(errors)Check(rows[1].Verdict=="Zu früh" && rows[3].Verdict=="Zu spät" &&
                    rows[4].Verdict=="Keine Eingabe","wrong reason");
                GD.Print($"DRILL_ROUND {SeriesPosition} {Config.Profile} {Config.Variant} hits={rows.Count(x=>x.Success)} " +
                    $"drawn={recorder!.Warnings.Count} presses={recorder.Presses.Count} fps={recorder.Fps:F2} complete={DrillValid}");
                if(!MoreRounds)
                {
                    GD.Print($"DRILL_INPUT_OK rounds={SeriesPosition+1} errors={errors}");
                    CloseGame();return true;
                }
            }
            KeyTap(Key.Enter);
            return true;
        }
        var room=Room!;
        if(room.SelectPrompt && openedWheel==0 && Pad.Panel==Layer.Game)
        {
            Tap(Button.Travel);
            Check(Pad.Panel==Layer.Wheel,"open");
            openedWheel=Time;
        }
        if(openedWheel>0 && Time==openedWheel+12)
        {
            Pick();Check(Pad.Panel==Layer.Placement && WorldSlot==0,"selection");
            openedWheel=0;Snap($"Schliff-{SeriesPosition}-{room.Results.Count}");
        }
        if(room.Rival.Action is {Ready:false} action && action.Start==Time)
        {
            int n=room.Results.Count;
            guardTick=errors?n switch {
                1=>Time+3,3=>action.Impact+3,4=>-1,6=>action.Impact-1,_=>action.Impact-6
            }:action.Impact-6;
            if(n==3)lateGuard=action.Impact;
        }
        if(guardTick>0 && guardTick==Time)
        {
            Tap(Button.W);Check(Pad.Panel==Layer.Game && WorldSlot==-1,"press through menu");
            guardTick=0;
        }
        if(lateGuard>0 && Time==lateGuard+4)Snap("Einschlag-"+SeriesPosition);
        Check(Time<3700,"late");
        return false;
    }
}
