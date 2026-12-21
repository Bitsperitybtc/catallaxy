using System;
using System.Linq;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// Two natural results on the same save. Cut from the town to the final
// channel of the second battle, then back to the same bystander in town.
internal partial class Playfield
{
    const int Interlude=288,LeadIn=646;
    const string Villager="a36de834fc70a34676da7d343dd2e143";
    bool homeFilm;
    Player? inTown;
    int secondAt=-1;

    void VictoryScene(bool next)
    {
        if(!next)
        {
            CourtPath.WarmUp();theatre=new(":memory:");homeFilm=true;Demo=true;
            Land=new Landscape(this);
        }
        else{show!.Save();ClearView();}
        string attack=next?"Distelfalken":"Wolkenschilde";
        string defense=next?"Wolkenschilde":"Distelfalken";
        var story=storyboard=new SiegeReplay(theatre!,201,false,Strategy.Wheels,Strategy.Bridge,1,attack,defense);
        show=story.World;
        while(!story.War.Launched)story.Next();
        inTown=show.Enter(Villager,"Aki",Kind.Sera);
        int target=next?2114-LeadIn:2114;
        while(show.Match!=null && story.Age<target)
        {
            V spot=new(5.74f,-.89f);
            V dir=spot-inTown.Body.At;
            show.Submit(inTown,new(new(dir.Length()<.12f?default:dir,spot,Number:inTown.Ack+1)));
            story.Next();
        }
        if(story.Age!=target || next!=(show.Match!=null) || show.Data.Banner!="Wolkenschilde")
            throw new InvalidOperationException($"Unerwartete Vorgeschichte {story.Age} {show.Data.Banner}");
        Sim=show.Sim;
        subject=next && !Options.Has("--home-only")?
            story.War.Entries.Single(p=>p.Body.Side==War.West && p.Seat==5):inTown;
        Hero=subject.Body;
        if(!next)GD.Print($"VICTORY 0 {show.Data.Banner} bell={show.Data.BellTick} t={Time} voice={Livery.Voice(show.Data.Banner)} Aki={inTown.Body.At}");
        else GD.Print($"BACK_TO_WAR frame={Clock} hero={Hero.Kind} world={Time} elapsed={story.Age}");
        VictoryPaint(true);
    }

    void VictoryPaint(bool reset)
    {
        reelFrame=Wire.Inspect(show!,subject!);
        Land!.SetupArena(InMatch?WarMode.Siege:WarMode.Peace);
        Land.Visit(Hero.At,Time);
        if(Options.Has("--close"))Lens.Size=InMatch?17:14.5f;
        Present(reset);
    }

    void VictoryTick()
    {
        if(Clock==Interlude+1){VictoryScene(true);return;}
        storyboard!.Next();
        bool after=Clock>Interlude;
        if(after && show!.Match==null && secondAt<0)
        {
            secondAt=Clock;
            subject=inTown;Hero=subject!.Body;
            feedback.Clear();
            if(Time!=4526 || Time!=show.Data.BellTick || show.Data.Defenders!="Distelfalken" || show.Report?.Ticks!=2114 ||
                show.Report?.Fort is not {PeakBell:480} || show.Data.Stories.Count(x=>x.Title==War.Name(WarMode.Siege))!=2)
                throw new InvalidOperationException("Die Glocke wurde nicht übernommen.");
            GD.Print($"VICTORY {Clock} {show.Data.Banner} bell={show.Data.BellTick} t={Time} voice={Livery.Voice(show.Data.Banner)} Aki={Hero.At}");
        }
        VictoryPaint(false);
        if(Clock is 10 or 79 or 174 or 282 or 354 or 487 or 637 or 857 or 903 or 931 ||
            secondAt>=0 && Clock-secondAt is 1 or 24 or 79 or 174 or 282)Snap("Ratsplatz-"+Clock);
        if(secondAt>=0 && Clock-secondAt==Interlude)
        {
            if(reelFrame!.People.BellTick!=Time-Interlude || Hero.InCombat(Time) || Hero.Name!="Aki")
                throw new InvalidOperationException("Rückkehr zur Beobachterin fehlt.");
            GD.Print($"HOME_OK {Clock} stories={show!.Data.Stories.Count} voice={Livery.Voice(show.Data.Banner)}");
            CloseGame();
        }
        if(Clock>Interlude*2+LeadIn+5)throw new InvalidOperationException("Später Glockenwechsel");
    }
}
