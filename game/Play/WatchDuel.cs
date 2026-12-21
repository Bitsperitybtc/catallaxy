using Godot;
using System;
using Catallaxy.World;

namespace Catallaxy.Play;

internal partial class Playfield
{
    internal TrialDuel? Replay;
    internal bool Paused;
    internal int Slowdown=1;
    internal bool Second;
    int tapeEnd;
    bool tapeScreen;
    internal string ResultText="";
    static DuelTape FreshTape()
    {
        var opponent=Enum.TryParse<Kind>(Options.Value("--enemy"),true,out var other) && Catalog.Playable(other)?other:Kind.Nyra;
        int n=Math.Clamp(Options.Number("--preset",1),1,3);
        var west=new Challenger(opponent,Loadout.Template(0),Approach.Read,1005002);
        var east=new Challenger(Options.Hero,Loadout.Template(n-1),Approach.Read,1005001);
        var trial=new TrialDuel(west,east,true);
        while(!trial.Over)trial.Step();
        return trial.Tape!;
    }

    void OpenTape()
    {
        tapeScreen=true;Demo=true;
        try
        {
            var file=Options.Value("--tape");
            var tape=file=="aktuell"?FreshTape():DuelTape.Read(file);
            // Validate before the first image so an older recording never
            // gets presented as though it happened under today's rules.
            var test=new TrialDuel(tape);
            while(!test.Over)test.Step();
            Slowdown=Math.Clamp(Options.Number("--slow",1),1,4);
            Second=Options.Has("--east");
            Land=new Landscape(this);Land.SetupArena(WarMode.Duel);
            Lens.Size=20;
            Review(tape,0);
            GD.Print($"CATALLAXY_TAPE_READY {test.West.Kind} / {test.East.Kind} ticks={test.Sim.Now} changes={tape.Changes.Count} checks={tape.Samples.Count}");
        }
        catch(Exception ex)
        {
            Connecting="Aufzeichnung passt nicht zum Spielstand. Esc schließt.";
            GD.PrintErr("REPLAY_REJECTED "+ex.Message);
            if(Options.Has("--reel") || DisplayServer.GetName()=="headless")GetTree().Quit(1);
        }
    }
    void Review(DuelTape tape,int to)
    {
        tapeEnd=0;ResultText="";
        Replay=new(tape);Sim=Replay.Sim;
        Hero=Second?Replay.East:Replay.West;
        while(!Replay.Over && Sim.Now<to)Replay.Step();
        if(Replay.Over)Caption();
        Sim.Events.Clear();
        ClearView();Land!.Visit(Hero.At,Time);Present(true);
    }
    void Caption()
    {
        if(Replay==null)return;
        ResultText=Replay.Winner==0?"Unentschieden":(Replay.Winner==1?Replay.West:Replay.East).Name+" gewinnt";
        if(Replay.Timeout)ResultText+=" nach Zeit";
    }
    void Cinema()
    {
        if(Clock==1 && Options.Has("--tape-check"))CheckCinema();
        if(Replay==null || Paused)return;
        if(!Replay.Over)
        {
            if((Clock-1)%Slowdown!=0)return;
            Replay.Step();
            Land!.Visit(Hero.At,Time);Present(false);
            if(Time is 7 or 68 or 141 or 212 or 367 or 522)Snap("duell-"+Time);
            if(!Replay.Over)return;
        }
        if(tapeEnd++==0)
        {
            Caption();
            GD.Print($"CATALLAXY_TAPE_OK {ResultText} {Replay.State}");
            ui.QueueRedraw();
        }
        if(tapeEnd>=70 && (Options.Has("--reel") || DisplayServer.GetName()=="headless"))CloseGame();
    }
    void CheckCinema()
    {
        if(Replay?.Tape==null)return;
        var start=Replay.State;
        int end=Replay.Tape.Samples[^1].Tick;
        void Tap(Key k,bool shift=false)
        {
            using var input=new InputEventKey{Keycode=k,PhysicalKeycode=k,ShiftPressed=shift,Pressed=true};
            _UnhandledInput(input);
        }
        void Check(bool success,string msg)
        {
            if(!success)throw new InvalidOperationException("Filmsteuerung "+msg);
        }
        Tap(Key.Space);Check(Paused,"Pause");
        Tap(Key.Right);var frame=Replay!.State;Check(Paused && Time==120,"Sprung");
        Tap(Key.Left,true);Check(Time==119,"Einzelbild zurück");
        Tap(Key.Right,true);Check(Replay.State==frame,"Einzelbild");
        Tap(Key.Left);Check(Replay.State==start,"Rücklauf");
        Tap(Key.Tab);Check(Hero==Replay.East,"Sicht");
        Tap(Key.Down);Tap(Key.Down);Tap(Key.Down);Check(Slowdown==4,"Viertel");
        Tap(Key.Up);Tap(Key.Up);Check(Slowdown==1,"Tempo");
        for(int i=0;i<end/120+1;i++)Tap(Key.Right);
        Check(Time==end && Paused && ResultText.Length>0,"Ende");
        Tap(Key.Space);Check(!Paused && Time==0 && ResultText=="","Nochmal");
        Tap(Key.Tab);Tap(Key.Right);Tap(Key.R);
        Check(Hero==Replay.West && Replay.State==start && !Paused,"Zurücksetzen");
        GD.Print("REPLAY_INPUT_OK");
    }
    void CinemaInput(InputEvent evt)
    {
        if(evt is not InputEventKey {Pressed:true} key)return;
        if(key.Keycode==Key.Escape){CloseGame();return;}
        if(Replay==null || key.Echo && key.Keycode is not (Key.Right or Key.Left))return;
        switch(key.Keycode)
        {
            case Key.Space:
                if(Replay.Over){Review(Replay.Tape!,0);Paused=false;}
                else Paused=!Paused;
                break;
            case Key.Home:
            case Key.R:Review(Replay.Tape!,0);Paused=false;break;
            case Key.Tab:
                Second=!Second;
                Hero=Second?Replay.East:Replay.West;
                break;
            case Key.Up:Slowdown=Math.Max(1,Slowdown/2);break;
            case Key.Down:Slowdown=Math.Min(4,Slowdown*2);break;
            case Key.Right:
            case Key.Left:
                int seek=key.ShiftPressed?1:120;
                if(key.Keycode==Key.Left)seek=-seek;
                Review(Replay.Tape!,Math.Max(0,Time+seek));
                Paused=true;
                break;
        }
        ui.QueueRedraw();
    }
}

internal partial class Overlay
{
    void FilmStrip(TrialDuel bout)
    {
        var card=Fade(ink,.94f);
        Box(new(328,17,784,83),card,border);
        var tape=bout.Tape!;
        void Dossier(Unit u,Challenger start,int x)
        {
            Color hue=u==Me?mint:rose;
            Diamond(new(x,42),6,hue);
            LabelAt(u.Name,x+16,42,21,pale,true,0,140);
            LabelAt($"{u.Hp} / {u.MaxHp}",x+269,42,17,hue,false,-1);
            Meter(new(x+2,61,267,5),u.Hp/(float)u.MaxHp,hue);
            int k=u.Build.A==4?0:u.Build.B==4?1:2;
            string state=u.Stunned>Now?"Betäubt":u.Rooted>Now?"Gefesselt":
                u.Action.Ready?u.DrawFrom>0?"Spannen":u.Kit!.Paths[k].Name:Sim.Description(u,u.Action.Slot,u.Action.Step).Name;
            LabelAt(state,x,82,15,white,false,0,171);
            LabelAt(start.Style==Approach.Press?"Druck":"Abwarten",x+269,82,14,muted,false,-1);
        }
        Dossier(bout.West,tape.West,353);Dossier(bout.East,tape.East,815);
        string pace=Game.Paused?"Pause":Game.Slowdown switch {4=>"¼×",2=>"½×",_=>"1×"};
        LabelAt($"{Now/60.0:F2} s",720,43,22,gold,true,1);
        LabelAt($"#{Now}   ·   "+pace,720,74,16,muted,false,1);
        int last=tape.Samples[^1].Tick;
        Meter(new(342,97,756,4),Now/(float)last,gold);
        if(Game.ResultText!="")
        {
            Box(new(500,548,440,55),card,gold);
            LabelAt(Game.ResultText,720,575,24,pale,true,1,405);
        }
        if(!Game.Movie)
        {
            Box(new(357,110,726,31),Fade(ink,.86f),border,4);
            LabelAt("Leertaste   Pause    ·    ← →   2 s    ·    mit Umschalt   1 Schritt    ·    ↑ ↓   Tempo    ·    Tab   Sicht    ·    R   neu    ·    Esc",720,125,14,muted,false,1,702);
        }
    }
}
