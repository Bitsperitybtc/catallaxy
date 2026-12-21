using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    int looked,drawnFrames;
    float worstAim=1;
    // Drive actual held movements and drawing while tracking a target with
    // the pointer. Neither the simulation nor its animation is paused.
    void ArcheryCheck()
    {
        void Press(Key key,bool down)
        {
            using var k=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down};
            GetViewport().PushInput(k,true);
        }
        var target=Room!.Rival;
        if(Clock==2 && Options.Has("--close"))
            for(int i=0;i<10;i++)
            {
                using var ev=new InputEventMouseButton{Position=new(720,405),ButtonIndex=MouseButton.WheelUp,Pressed=true};
                GetViewport().PushInput(ev,true);
            }
        using var e=new InputEventMouseMotion{Position=Screen(target.At,1.04f)};
        GetViewport().PushInput(e,true);
        if(Hero.DrawFrom>0)
        {
            var dot=V.Dot(Battle.Normal(target.At-Hero.At,Hero.Face),Hero.Face);
            drawnFrames++;if(dot>.999f)looked++;
            worstAim=Math.Min(dot,worstAim);
            if(Clock%8==0)GD.Print($"BOW_DRAW t={Clock} hero={Hero.At} aim={Aim} face={Hero.Face} cos={dot:0.0000} draw={Hero.Gauge} clip={Figures[Hero.Id].Body!.Clip}");
        }
        switch(Clock)
        {
            case 4:Press(Key.S,true);break;
            case 9:Press(Key.Q,true);break;
            case 22:Snap("Anlauf");break;
            case 46:Snap("Sehne");break;
            case 51:Press(Key.Q,false);break;
            case 57:Snap("Schuss");break;
            case 64:Snap("Auslauf");break;
            case 78:Press(Key.S,false);break;
            case 102:
                int damage=target.MaxHp-target.Hp;
                bool ok=damage>100 && looked==drawnFrames && looked==42 && Hero.At.Y>3;
                GD.Print($"BOW_VIEW {(ok?"pass":"fail")} aim={looked}/{drawnFrames} worst={worstAim} damage={damage} y={Hero.At.Y}");
                if(!ok)GetTree().Quit(1);
                else CloseGame();
                break;
        }
    }
}
