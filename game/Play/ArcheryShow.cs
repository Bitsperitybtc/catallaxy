using System;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    // One sequence of key edges, run through both input and combat code.
    // No target lock. The rival aims at the archer's location on cast.
    int flanks,aims,bowDamage,extraArrows;
    void BeginArchery()
    {
        Sim=new();
        Hero=Sim.Spawn(Kind.Liora,1,new(-2.7f,-1.7f),new(2,2,3,0,3));
        Sim.Spawn(Kind.Iven,2,new(2.6f,-1.7f),new(0,0,0,1,2)).Face=-V.UnitX;
        if(Options.Has("--close"))Lens.Size=11.2f;
        Demo=true;
        Pad=new(new Keymap(Profile.Wasd,Layout.Direct));
        ClearView();Present(true);
    }

    void ArcheryShow()
    {
        int t=Sim.Now+1;
        var rival=Sim.Actors[1];
        Aim=rival.At;Pointer=Screen(Aim);
        void Key(Button button,bool start)
        {
            var key=Pad.Keys.Keys[button];
            GD.Print($"WIND_KEY {t} {key.Code} {(start?"down":"up")} cursor={Aim}");
            if(start)Pad.Down(key,Aim,t,Hero.Kit!,Hero.Build,rival.Id);
            else Pad.Up(key.Code,Aim,t,rival.Id);
        }
        void Tap(Button button){Key(button,true);Key(button,false);}
        switch(t)
        {
            case 8:Tap(Button.W);break;
            case 35:case 202:Key(Button.Q,true);break;
            case 69:Key(Button.Down,true);Tap(Button.E);break;
            case 70:Key(Button.Down,false);break;
            case 79:case 221:Key(Button.Q,false);break;
            case 95:Key(Button.Up,true);break;
            case 140:Key(Button.Up,false);break;
            case 147:Tap(Button.Basic);break;
            case 184:Tap(Button.D);break;
            case 272:Tap(Button.F);break;
            case 315:case 337:Tap(Button.R);break;
        }
        Hero.Input=Pad.Next(Pad.Direction,Aim);
        if(t is 54 or 186)rival.Input=new(default,Hero.At,Attack:true,Number:t);
        if(t is 107 or 255)rival.Input=new(default,Hero.At,Slot.Q,Number:t);
        if(t is >=300 and <=329)rival.Input=new(V.UnitY,Hero.At,Number:t);
        if(Hero.Input.Ordered)GD.Print($"WIND_ORDER {t} {Hero.Input.Cast} {Hero.Input.Edge} move={Hero.Input.Move} aim={Aim}");
        Sim.Advance();
        foreach(var f in Sim.Events)
        {
            if(f.Spark==Spark.Crosscut)flanks++;
            if(f.Spark==Spark.Reaim)aims++;
            if(f.Spark==Spark.Cast && f.Slot==Slot.E)extraArrows++;
            if(f.Spark==Spark.Contact && f.Actor==Hero.Id)bowDamage+=f.Amount;
            GD.Print($"WIND {t} {f.Spark} {f.Slot} {f.Actor}>{f.Target} amount={f.Amount} hp={rival.Hp}");
        }
        Present(false);
        string? still=t switch
        {
            29=>"Schlinge",57=>"Spannen",76=>"Sprung",83=>"Pfeil",95=>"Winkel",137=>"Flanke",172=>"Kreuzen",
            216=>"Richtung",231=>"Gold",289=>"Faecher",343=>"Drehen",363=>"Feder",370=>"Flug",379=>"Schlag",_=>null
        };
        if(still!=null)Snap(still);
        if(t<421)return;
        bool pass=flanks==2 && aims==1 && extraArrows==0 && bowDamage>720 && bowDamage==rival.MaxHp-rival.Hp;
        GD.Print($"WIND_END {(pass?"pass":"fail")} flanks={flanks} adjust={aims} unwanted={extraArrows} damage={bowDamage} hp={rival.Hp}");
        if(pass)CloseGame();else GetTree().Quit(1);
    }
}
