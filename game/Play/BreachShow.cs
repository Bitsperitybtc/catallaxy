using System;
using System.Linq;
using System.Security.Cryptography;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    Breach? breach;
    bool findPassage,still;
    int seenCasts;
    IncrementalHash? proofHash;
    ulong decision;

    void BeginBreach()
    {
        bool repeat=breach!=null;
        if(repeat){ClearView();theatre?.Dispose();audio.Stop();dangerUntil=0;}
        ResetReading(repeat);
        theatre=new(":memory:");
        breach=new Breach(theatre);
        show=breach.World;
        subject=breach.Players[0];
        Demo=true;Sim=show.Sim;Hero=subject.Body;
        if(readingSeat<=0 && Options.Has("--audible"))Config.Quiet=false;
        if(Options.Has("--digest") || readingSeat>0)proofHash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Land??=new Landscape(this);reelFrame=Wire.Inspect(show,subject);
        Land.SetupArena(WarMode.Siege);Land.Visit(Hero.At,Time);
        Focus=breach.Players[18].Body.Id;
        Aim=breach.Players[18].Body.At;
        findPassage=Options.Has("--read") || readingSeat>0;
        if(readingSeat>0)Note($"Probe {readingRound+1} von 3    ·    Im Standbild zuerst den Einschlag und dann den sicheren Weg wählen",196);
        else if(findPassage)Note("Wo bleibt zwischen den Runen Platz?   ·   Beim Standbild auf den Boden klicken",215);
        Present(true);
    }

    void BreachInput(InputEvent evt)
    {
        if(evt is InputEventKey {Pressed:true,Keycode:Key.Escape}){FinishLesson();return;}
        if(readingRound>=3 || !still || evt is not InputEventMouseButton {ButtonIndex:MouseButton.Left,Pressed:true} click)return;
        if(decision==0)return;
        var point=WorldAt(click.Position);
        var lines=breach!.Players.Skip(16).Take(2).Select(p=>Battle.Weave(p.Body)).ToArray();
        if(readingSeat>0){ChoosePassage(lines,point);return;}
        if(point.X<lines[0].A.X || point.X>lines[0].B.X ||
            point.Y<lines[0].A.Y-lines[0].Radius || point.Y>lines[1].A.Y+lines[1].Radius)
        {
            Note("Klick zwischen den beiden Runenpaaren auf der Brücke",90);
            ui.QueueRedraw();return;
        }
        bool safe=lines.All(a=>!a.Contains(point));
        Note(safe?"Hier ist die Lücke. Achte auf Lioras Pfeil!":"Der Musterbruch trifft hier. Schau auf die beiden Innenkanten.",203);
        GD.Print($"PASSAGE hit={(!safe)} time_ms={Godot.Time.GetTicksMsec()-decision}");
        still=false;
    }

    void BreachStep()
    {
        if(still){if(Options.Has("--read-check"))ReadExample();return;}
        var replay=breach!;
        var w=replay.World;
        replay.Next();
        int n=replay.Frame;
        proofHash?.AppendData(Wire.Public(w,Sim.Events));
        reelFrame=Wire.Inspect(w,subject!);
        Land!.Visit(Hero.At,Time);Present(false);
        if(n>=Breach.Overlap && n<232)
        {
            var charging=replay.Charging();
            int visible=charging.Count(k=>replay.Players.Any(p=>{
                var u=p.Body;
                if(u.Kind!=k || u.Action.Slot!=Slot.R || u.Action.Impact<=Time ||
                    !Figures.TryGetValue(u.Id,out var model) || !model.Parent.Visible)return false;
                var screen=Screen(u.At,1.05f);
                return screen.X>0 && screen.X<1440 && screen.Y>100 && screen.Y<695;
            }));
            if(visible==8)seenCasts++;
            if(n==225)GD.Print($"GASSE_CASTING visible={visible} heroes={string.Join(",",charging)}");
        }
        if(n==230 && findPassage)
        {
            decision=0;still=true;
            RenderingServer.FramePostDraw+=StartReadingClock;
            Note(readingSeat>0?"1   ·   Wo trifft Ivens Musterbruch?    Auf den Boden klicken":
                "Wo bist du vor dem Musterbruch sicher?    ·    Linksklick auf den Boden",130);
        }
        if(n is 63 or 169 or 217 or 225 or 230 or 240 or 251 or 252 or 257 or 266 or 288 or 366 or 433)
            Snap((readingSeat>0?$"Probe-{readingRound+1}-":"Gasse-")+n.ToString("000"));
        if(n>=Breach.End)
        {
            string stamp=proofHash==null?"-":Convert.ToHexString(proofHash.GetHashAndReset());
            proofHash?.Dispose();proofHash=null;
            if(seenCasts!=8){GD.PushError($"BREACH_MISSING frames={seenCasts}");GetTree().Quit(1);return;}
            GD.Print($"BREACH_OK ticks={n} overlap={seenCasts} reduced={Config.Reduced} muted={Muted} state={stamp}");
            if(readingSeat>0 && NextReading(stamp))return;
            FinishLesson();
        }
    }
}
