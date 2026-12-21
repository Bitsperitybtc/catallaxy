using Godot;
using System;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    internal Signature? Example;
    internal bool Shooting;
    internal int WasBlocked;
    Order? needle;
    bool advancePose;

    void BeginExample()
    {
        Demo=true;
        Shooting=Options.Has("--aim") || Options.Has("--aim-test");
        _=new Grove(this);
        if(Options.Has("--zoom"))Lens.Size=Math.Clamp(Options.Number("--zoom",14),7,31);
        StartTake(Options.Hero,Options.Has("--counter"),Options.Has("--screen"));
    }

    void StartTake(Kind kind,bool counter,bool screen)
    {
        ClearView();audio.Stop();
        Example=new Signature(kind,counter,screen && kind==Kind.Fenna);
        Sim=Example.Sim;Hero=Shooting?Example.Archer:Example.Hero;
        Aim=Shooting?Example.Hero.At:Example.Archer.At;
        WasBlocked=0;Paused=false;needle=null;advancePose=false;
        Present(true);
    }

    void ExampleInput(InputEvent e)
    {
        var scene=Example!;
        if(e is InputEventMouseMotion m){PointerAt(m.Position);return;}
        bool shoot=false;
        if(e is InputEventMouseButton{Pressed:true} press)
        {
            if(press.ButtonIndex is MouseButton.WheelDown or MouseButton.WheelUp)
                Lens.Size=Math.Clamp(Lens.Size+(press.ButtonIndex==MouseButton.WheelUp?-1.5f:1.5f),7,31);
            else
            {
                PointerAt(press.Position);
                shoot=press.ButtonIndex==MouseButton.Left ||
                    Pad.Keys.Find(new(Mouse(press.ButtonIndex),press.ShiftPressed))==Button.F;
            }
        }
        if(e is InputEventKey{Pressed:true,Echo:false} k)
        {
            var code=k.PhysicalKeycode==Key.None?k.Keycode:k.PhysicalKeycode;
            if(code==Key.Escape){FinishLesson();return;}
            if(Shooting && Pad.Keys.Find(new(code.ToString(),k.ShiftPressed))==Button.F)shoot=true;
            else switch(code)
            {
                case Key.Space:
                    if(Time>=Signature.End)StartTake(scene.Hero.Kind,scene.Counter,scene.Screen);
                    else {Paused=!Paused;ui.QueueRedraw();}
                    return;
                case Key.Period:Paused=true;advancePose=true;return;
                case Key.Up:Slowdown=Math.Max(Slowdown/2,1);ui.QueueRedraw();return;
                case Key.Down:Slowdown=Math.Min(Slowdown*2,4);ui.QueueRedraw();return;
                case Key.Right:case Key.Left:
                    var next=(int)scene.Hero.Kind+(code==Key.Right?1:-1);
                    StartTake((Kind)((next+Catalog.Available)%Catalog.Available),scene.Counter,scene.Screen);return;
                case Key.R:StartTake(scene.Hero.Kind,scene.Counter,scene.Screen);return;
                case Key.Tab:Shooting=false;StartTake(scene.Hero.Kind,!scene.Counter,scene.Screen);return;
                case Key.Enter:Shooting=!Shooting;StartTake(scene.Hero.Kind,scene.Counter,scene.Screen);return;
                case Key.L:
                    if(scene.Hero.Kind==Kind.Fenna)StartTake(Kind.Fenna,true,!scene.Screen);
                    return;
            }
        }
        if(Shooting && shoot && Time<Signature.End && Hero.Timers[(int)Slot.F]<=Time+1)
        {
            needle=new(default,Aim,Slot.F,Number:Time+1);
            GD.Print($"NEEDLE_AIM t={Time} x={Aim.X:0.00} y={Aim.Y:0.00}");
        }
    }

    void ExampleStep()
    {
        var scene=Example!;
        if(Time>=Signature.End || !advancePose && (Paused || Clock%Slowdown!=0))return;
        advancePose=false;
        if(Options.Has("--aim-test") && Time+1==scene.Shot)
        {
            // Enter through the same screen-space hit test as the player.
            var spot=Screen(scene.Hero.At,1.04f);
            if(Options.Has("--key-test"))
            {
                var key=Pad.Keys.Keys[Button.F];
                ExampleInput(new InputEventMouseMotion{Position=spot});
                ExampleInput(new InputEventKey{Pressed=true,Keycode=Enum.Parse<Key>(key.Code),ShiftPressed=key.Shift});
            }
            else ExampleInput(new InputEventMouseButton{Position=spot,Pressed=true,ButtonIndex=MouseButton.Left});
        }
        scene.Next(Shooting?needle??new Order():null);
        needle=null;
        foreach(var f in Sim.Events)
            if(f.Spark==Spark.Break && Sim.At(f.Target)?.Kind==Kind.Lynx)WasBlocked=Time;
        if(!Shooting)Aim=scene.Archer.At;
        Present(false);
        if(Options.Has("--cues"))
        {
            foreach(var e in Sim.Events)
            {
                string PoseAt(int id)
                {
                    if(!Figures.TryGetValue(id,out var puppet) || !puppet.Parent.Visible)return "hidden";
                    if(puppet.Body==null)return puppet.Kind.ToString();
                    return $"{puppet.Body.Clip}/{puppet.Body.ClipTime:0.00}";
                }
                GD.Print($"MOMENT {Time} {e.Tick} {e.Actor} {e.Target} {e.Slot} {e.Spark} {PoseAt(e.Actor)} {PoseAt(e.Target)}");
            }
        }
        if(Time is 32 or 58 or 100 or 167 or 232 or 240 or 251 or 279 or 302 or 350 or 395 or 430 ||
            Time==scene.Planned || scene.Interrupted>0 && (Time==scene.Interrupted || Time==scene.Interrupted+6))
            Snap($"Probe-{Time:000}");
        if(Time==Signature.End)
        {
            Paused=true;
            GD.Print($"TAKE_OK {scene.Hero.Kind} counter={scene.Counter} screen={scene.Screen} shots={scene.Contacts} "
                +$"release={scene.Released} stop={scene.Interrupted} block={WasBlocked} goal={scene.Planned}");
            if(Options.Has("--aim-test") && (scene.Screen?WasBlocked==0:scene.Interrupted==0))
            {GD.PushError("Nadel ohne Abbruch");GetTree().Quit(1);return;}
            if(Movie || Options.Has("--once") || Options.Has("--aim-test"))CloseGame();
        }
    }
}

internal partial class Overlay
{
    void ExampleHud(Signature scene)
    {
        var caster=scene.Hero;
        bool play=Game.Shooting;
        bool broken=scene.Interrupted>0,blocked=Game.WasBlocked>0;
        string title=caster.Kind+"   ·   "+caster.Kit!.Skills[3].Name;
        string detail=play?"Mit Liora unterbrechen":scene.Counter?"Nadelpfeil im Zauber":"Nadelpfeil vor dem Zauber";
        Color hue=new(caster.Kit.Color);
        if(broken){hue=mint;detail=caster.Kind==Kind.Sera?"Nach dem ersten Takt unterbrochen":"Zauber unterbrochen";}
        else if(blocked){hue=gold;detail="Der Luchs fängt den Pfeil ab";}
        else if(scene.Released>0)detail=caster.Kind==Kind.Sera?(Now<scene.Planned+84?"Glockenchor läuft":"Alle drei Takte"):"Zauber ausgelöst";
        Box(new(24,22,374,76),Fade(ink,.91f),border);
        Diamond(new(42,43),5,hue);
        LabelAt(title,55,43,20,pale,true);
        LabelAt(detail,42,76,16,hue);
        if(Options.Has("--once") || Game.Movie)return;
        string state=Game.Paused?Now==Signature.End?"Ende":"Pause":Game.Slowdown switch {4=>"¼×",2=>"½×",_=>"1×"};
        Box(new(985,22,431,caster.Kind==Kind.Fenna?139:111),Fade(ink,.91f),border);
        LabelAt($"← →   Klasse    ·    ↑ ↓   Tempo    ·    {state}",1201,45,17,pale,true,1);
        LabelAt("Leertaste   Pause    ·    Punkt   1 Bild    ·    R   neu",1201,76,16,muted,false,1);
        LabelAt("Tab   Vergleich    ·    Enter   "+(play?"zusehen":"mitspielen")+"    ·    Esc",1201,106,16,muted,false,1);
        if(caster.Kind==Kind.Fenna)LabelAt("L   "+(scene.Screen?"Luchs auf die Flanke":"Luchs in die Schusslinie"),1201,136,16,gold,false,1);
        if(play && Now<Signature.End)
        {
            string key=Keys.Variant==Layout.Reference?"Linksklick":Keys.Label(Button.F)+" oder Linksklick";
            string line=Me.Timers[(int)Slot.F]>Now?"R   Noch ein Versuch":key+"   Nadelpfeil zum Zeiger";
            TextAt(line,new(720,635),18,pale,true,1,640,true);
        }
        if(Now==Signature.End)TextAt("Leertaste   Erneut spielen",new(720,635),19,pale,true,1,560,true);
    }
}
