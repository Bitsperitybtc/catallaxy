using System;
using System.Linq;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    SiegeReplay? storyboard;
    int storyEnd=-1;
    void BeginSiegeShow()
    {
        // Just like the world host, build all four paths before the
        // battle. A gate opening must not build the graph mid-frame.
        CourtPath.WarmUp();
        int seed=Options.Number("--seed",157);
        bool small=Options.Has("--practice");
        theatre=new(":memory:");
        var offense=(Strategy)Math.Clamp(Options.Number("--assault",1),0,2);
        var defense=(Strategy)Math.Clamp(Options.Number("--guard",0),0,2);
        int reverse=Options.Has("--flip")?1:0;
        storyboard=new SiegeReplay(theatre,seed,small,offense,defense,reverse);
        show=storyboard.World;
        int skip=Options.Number("--skip",0);
        while(show.Match!=null && storyboard.Age<skip)storyboard.Next();
        if(show.Match==null){GD.PushError("Runde schon zu Ende");GetTree().Quit(1);return;}
        int side=Options.Number("--side",War.West),seat=Options.Number("--seat",0);
        subject=storyboard.War.Entries.Single(p=>p.Body.Side==side && p.Seat==seat);
        Sim=show.Sim;Hero=subject.Body;Demo=true;
        Land=new Landscape(this);reelFrame=Wire.Inspect(show,subject);
        Land.SetupArena(WarMode.Siege);
        Land.Visit(Hero.At,Time);Present(true);
        GD.Print($"GRAUWACHT seed={seed} {offense}/{defense}/{reverse} seat={seat} side={side} hero={Hero.Kind} age={storyboard.Age} {Hero.At}");
    }
    void SiegeShow()
    {
        var story=storyboard!;
        var w=story.World;
        story.Next();
        reelFrame=Wire.Inspect(w,subject!);
        Land!.SetupArena(w.Match?.Mode??WarMode.Peace);
        Land.Visit(Hero.At,Time);
        if(w.Match!=null)
        {
            if(w.Time<subject!.HintEnd && lastNotice!=subject.Notice)
            {
                lastNotice=subject.Notice;Note(subject.Hint,subject.HintEnd-Time);
            }
            if(Clock==Options.Number("--map",-1))Open(Layer.Map);
            if(Clock==Options.Number("--map",-1)+140 && Pad.Panel==Layer.Map)Open(Layer.Game);
        }
        else if(storyEnd<0)
        {
            var report=w.Report!;
            storyEnd=Clock;
            GD.Print($"GRAUWACHT_RESULT winner={report.Winner} ticks={report.Ticks} {report.Fort}");
            Open(Layer.Results);Snap("Abschluss");
            var limit=Options.Number("--expect",report.Ticks);
            if(limit!=report.Ticks){GD.PushError("GRAUWACHT_REPLAY_DIVERGENCE");GetTree().Quit(1);}
        }
        Present(false);
        if(Clock%Math.Max(6,Options.Number("--every",217))==5)
        {
            GD.Print($"REPLAY_STEP {story.Age} {Hero.Kind} {Hero.At} {Hero.Hp} · {story.War.Fort!.View().News}");
            Snap("Feld-"+story.Age.ToString("00000"));
        }
        if(storyEnd>=0 && Clock-storyEnd>95 || Clock>=Options.Number("--length",72200))
        {
            if(Options.Has("--expect") && storyEnd<0){GD.PushError("GRAUWACHT_INCOMPLETE");GetTree().Quit(1);}
            else {GD.Print($"GRAUWACHT_OK tick={Clock} hero={Hero.Kind} age={story.Age}");CloseGame();}
        }
    }
}
