using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    int readingSeat,readingRound,readingWait;
    bool quietInitially,reducedInitially;
    record Choice(int Round,string Task,bool Reduced,bool Muted,ulong Ms,V Position,float Clearance,bool OnBridge,bool Correct);
    readonly List<Choice> decisions=[];
    readonly List<string> passageStamps=[];

    void ResetReading(bool repeat)
    {
        if(!repeat)
        {
            readingSeat=Options.Number("--passage");
            quietInitially=Config.Quiet;reducedInitially=Config.Reduced;
        }
        seenCasts=0;decision=0;readingWait=0;heardMatch=0;
        if(readingSeat<=0)return;
        // The participant's accessibility settings take priority. If two
        // presentations coincide we mark the run as not comparable.
        int order=(readingSeat-1+(readingSeat<=4?readingRound:2*readingRound))%3;
        Config.Quiet=quietInitially || order==2;
        Config.Reduced=reducedInitially || order==1;
    }

    void StartReadingClock()
    {
        RenderingServer.FramePostDraw-=StartReadingClock;
        decision=Godot.Time.GetTicksMsec();
    }

    void ChoosePassage(Reach[] lines,V point)
    {
        bool onBridge=point.X>=lines[0].A.X && point.X<=lines[0].B.X &&
            point.Y>=lines[0].A.Y-lines[0].Radius && point.Y<=lines[1].A.Y+lines[1].Radius;
        bool strike=decisions.Count%2==0;
        float clearance=lines.Min(line=>line.Gap(point));
        bool correct=onBridge && (strike?clearance<=0:clearance>0);
        decisions.Add(new(readingRound+1,strike?"Einschlag":"Durchgang",Config.Reduced,Muted,
            Godot.Time.GetTicksMsec()-decision,point,clearance,onBridge,correct));
        if(strike)
        {
            decision=0;readingWait=0;
            Note("2   ·   Wo kommst du dazwischen durch?    Auf den Boden klicken",130);
            ui.QueueRedraw();
            RenderingServer.FramePostDraw+=StartReadingClock;
        }
        else
        {
            still=false;Until=0;
            if(Options.Has("--read-check"))Snap("Auswahl-"+(readingRound+1));
        }
    }

    void ReadExample()
    {
        if(decision==0 || ++readingWait<14)return;
        var waves=breach!.Players.Skip(16).Take(2).Select(p=>Battle.Weave(p.Body)).ToArray();
        var strike=V.Lerp(waves[0].A,waves[0].B,.41f);
        var safe=V.Lerp(strike,V.Lerp(waves[1].A,waves[1].B,.41f),.5f);
        bool askStrike=decisions.Count%2==0;
        V chosen=readingRound switch {
            0=>askStrike?strike:safe,1=>askStrike?safe:strike,
            _=>askStrike?strike-new V(0,6):safe};
        using var click=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Position=Screen(chosen),Pressed=true};
        GetViewport().PushInput(click,true);
    }

    bool NextReading(string stamp)
    {
        passageStamps.Add(stamp);
        if(++readingRound<3){BeginBreach();return true;}
        bool scripted=Options.Has("--read-check");
        int conditions=decisions.Select(d=>(d.Reduced,d.Muted)).Distinct().Count();
        bool same=passageStamps.Distinct().Count()==1 && stamp!="-";
        if(decisions.Count!=6 || !same || scripted && (!decisions.Select(d=>d.Correct).SequenceEqual(
            new[]{true,true,false,false,false,true}) || decisions[4].OnBridge))
        {
            GD.PushError($"READ_FAIL items={decisions.Count} same={same}");GetTree().Quit(1);return true;
        }
        var record=new{Format=1,Source=scripted?"automatic":"interactive",Seat=readingSeat,Playback=stamp,
            Comparable=conditions==3 && Config.Sound>0,Choices=decisions};
        try
        {
            string root=scripted && Options.Value("--trace") is {Length:>0} trace?trace:Path.Combine(Preferences.Folder,"practice");
            if(scripted)root=Path.Combine(root,"automatic");
            Directory.CreateDirectory(root);
            var file=Path.Combine(root,$"{DateTime.UtcNow:yyyyMMdd-HHmmssfff}-passage-{readingSeat}.json");
            using var output=new FileStream(file,FileMode.CreateNew,System.IO.FileAccess.Write);
            JsonSerializer.Serialize(output,record,new JsonSerializerOptions{IncludeFields=true});
            GD.Print($"READ_OK seat={readingSeat} screens={conditions} source={record.Source} choices={decisions.Count} {file}");
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning("Auswertung nicht gespeichert. "+ex.Message);
            return false;
        }
        if(scripted)return false;
        still=true;
        Note($"{decisions.Count(d=>d.Correct)} von 6 richtig   ·   "+(record.Comparable?"Lokal gespeichert":"Darstellungen nicht vergleichbar")+
            "   ·   Esc schließt",9999);
        ui.QueueRedraw();
        return true;
    }
}
