using Godot;
using System;
using Catallaxy.World;
namespace Catallaxy.Play;
internal partial class Playfield
{
    Trek? crossing;
    float nextPhoto=42;
    int nextRecord;
    Order OverThePass(Order input)
    {
        crossing??=new Trek{Log=s=>GD.Print(s)};
        var result=crossing.Decide(View!);
        if(Clock>46000 && !crossing.Done)
        {
            GD.PushError($"TREK_TIMEOUT {Hero.Kind} @ {crossing.Stage} pos {Hero.At} {View!.You.Hint}");
            GetTree().Quit(1);
        }
        if(Hero.At.X>=nextPhoto)
        {
            Snap("km-"+nextPhoto);nextPhoto+=56;
        }
        if(Time>nextRecord)
        {
            nextRecord=Time+1800;
            GD.Print($"TREK_AT {Hero.Kind} t={Time} pos {Hero.At} LP {Hero.Hp} {View!.You.Hint}");
        }
        if(stage!=crossing.Stage)
        {
            stage=crossing.Stage;entered=Time;
            Snap($"pass-{stage}");
            if(stage==7 && !ended)
            {
                var d=View!.You.Data;
                GD.Print($"TREK_OK {Hero.Kind} t={Time} EP {d.Experience} home {d.Home} species {d.Bestiary.Count} stones {d.Visited.Count} falls {crossing.Deaths}");
                ended=true;
            }
        }
        if(ended && Time-entered>62)CloseGame();
        Outgoing=result.Request;
        if(Outgoing.Verb==Verb.Visit)
        {Inspecting=Outgoing.Id;ActiveRequest=input.Number;PreviewUntil=Time+500;}
        else if(Outgoing.Verb==Verb.Accept){Inspecting=0;Open(Layer.Game);}
        return result.Command with {Number=input.Number};
    }

    FirstEvening? evening;
    int entered,stage;
    bool ended,tookGuide;
    Order Tour(Order input)
    {
        if(evening==null)
        {
            evening=new(Options.Has("--paired"),Options.Has("--shrine"));
            evening.Log=s=>GD.Print(s);
        }
        var result=evening.Decide(View!);
        if(Clock>11300 && !ended)
        {
            ended=true;GD.PushError($"TOUR_TIMEOUT {Hero.Kind} @ {evening.Stage} pos {Hero.At} {View!.You.Hint}");
            GetTree().Quit(1);
        }
        var q=result.Request;
        if(stage!=evening.Stage)
        {
            entered=Time;stage=evening.Stage;
            if(stage is 5 or 8 or 24 or 30 or 31 or 34 or 40)Snap($"reise-{stage}");
            if(stage==10 && !tookGuide)
            {
                tookGuide=true;Open(Layer.Guide);
            }
            if(stage==12)ui.Book();
            if(stage==13)Open(Layer.Game);
            if(stage==42 && !ended)
            {
                GD.Print($"TOUR_OK {Hero.Kind} {Time} xp {View!.You.Data.Experience} build {Hero.Build} home {View.You.Data.Home} rejected {evening.Refused} help {evening.SawGuide}");
                ended=true;
            }
        }
        if(stage==42 && Time-entered>(Options.Has("--shrine")?230:51))CloseGame();
        if(stage==10 && Time-entered is >=52 and <56 && Pad.Panel==Layer.Guide)
        {
            Snap("feldbuch");
        }
        if(stage==10 && Time-entered>=70 && Pad.Panel==Layer.Guide)Open(Layer.Game);
        if(stage==33 && Inspecting!=0 && View!.You.Preview==Inspecting && Time-entered==16)Snap("heimweg");
        if(q.Verb==Verb.Inspect)
        {
            Inspecting=q.Id;ActiveRequest=input.Number;PreviewUntil=Time+500;
        }
        else if(q.Verb!=Verb.None)
        {
            Inspecting=0;Open(Layer.Game);
        }
        Outgoing=q;
        return result.Command with {Number=input.Number};
    }
}
