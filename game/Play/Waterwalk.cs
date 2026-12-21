#nullable enable
using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    LakeWalk? pilgrimage;
    int previousPoint=-1;
    float lakePace;

    void StartDive()
    {
        bool close=Options.Has("--vault-test");
        sightIndex=0;
        var q=subject!;
        if(close){q.Data.Sound=show!.Data.Water!.Id;q.HintEnd=0;}
        Hero.At=Hero.Prev=close?Lake.Seat:Bellvale.Mouth;
        pilgrimage=new(stumble:Options.Has("--mistake"),takeFish:!Options.Has("--skip-paper"),inVault:close);
        pilgrimage.Log=s=>GD.Print("LAKE "+Clock+" "+s);
        reelFrame=Wire.Inspect(show!,q);
        Land!.Visit(Hero.At,Time);Present(true);
    }

    void DiveView()
    {
        var route=pilgrimage!;
        var p=subject!;
        int delay=Options.Number("--wait",45);
        var m=Clock<=delay?default:route.Decide(reelFrame!);
        V before=Hero.At;
        show!.Submit(p,m with{Command=m.Command with{Number=Clock}});
        show.Step();reelFrame=Wire.Inspect(show,p);
        if(p.Notice!=lastNotice && p.HintEnd>show.Time)
        {
            lastNotice=p.Notice;
            Note(p.Hint,p.HintEnd-show.Time);
        }
        float step=V.Distance(before,Hero.At);
        if(step<15)lakePace+=step;
        Land!.Visit(Hero.At,Time);Present(step>=15);
        var lake=reelFrame.People.Lake;
        var aria=lake?.Iria??default;
        if(!Options.Has("--no-snaps"))
        {
            if(route.Stage!=previousPoint && route.Stage!=28)
                Snap("Lauf-"+route.Stage.ToString("00")+"-"+Clock);
            if(aria.Active || aria.Phase==Tide.Clear)
            {
                int age=Time-aria.Since;
                if((aria.Turn==0 || aria.Phase==Tide.Clear || aria.Phase==Tide.Gills) &&
                  (age is 9 or 44 or 97 or 137 or 234 or 291 ||
                  aria.Phase==Tide.Dive && age is 1 or 14 or 21 or 27 ||
                  aria.Phase==Tide.Clear && age is 3 or 36 or 59 or 81 or 106 or 142 or 189 ||
                  aria.Phase==Tide.Ebb && age==159))
                    Snap(aria.Phase+"-"+aria.Turn+"-"+age);
            }
            if(route.Stage==26 && Clock%27==19 || route.Stage==27 && Clock%21==18)
                Snap("Ruf-"+Clock);
            if(Clock is 15 or 83)Snap("Abstieg-"+Clock);
        }
        previousPoint=route.Stage;
        if(!route.Done && Clock<19041)return;
        if(!route.Done || !p.Data.Memories.Contains(Lake.Homecoming) || !p.Data.Bag.Has(Trinket.Bell,true) ||
           !Options.Has("--vault-test") && !Options.Has("--skip-paper") && !p.Data.Memories.Contains(Lake.Fold))
        {
            GD.PushError($"PILGRIMAGE_FAIL {route.Stage} {Clock} hp={p.Body.Hp} {p.Hint}");
            GetTree().Quit(1);return;
        }
        GD.Print($"PILGRIMAGE_OK {Clock} {Hero.Kind} steps={lakePace:F1} strokes={route.Rings} losses={route.Wipes} hp={p.Body.Hp} {p.Data.Bag.Latest}");
        CloseGame();
    }
}
