using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    int kiteChecks;
    void InspectKite()
    {
        void Require(bool ok,string detail)
        {
            GD.Print($"KITE {Clock} {(ok?"pass":"fail")} {detail}");
            kiteChecks++;
            if(!ok)GetTree().Quit(1);
        }
        void Tap(Key k)
        {
            foreach(bool down in new[]{true,false})
            {
                using var ev=new InputEventKey{Keycode=k,PhysicalKeycode=k,Pressed=down};
                GetViewport().PushInput(ev,true);
            }
        }
        var foe=Room!.Rival;
        void AimNear()
        {
            using var e=new InputEventMouseMotion{Position=Screen(foe.At+new V(.51f,1.66f))};
            GetViewport().PushInput(e,true);
            Require(Focus<0,"ground, no direct target");
            Tap(Key.A);
        }
        void Walk(float y)
        {
            foreach(bool down in new[]{true,false})
            {
                using var e=new InputEventMouseButton{Position=Screen(new V(-2.8f,y)),ButtonIndex=MouseButton.Right,Pressed=down};
                GetViewport().PushInput(e,true);
            }
        }
        switch(Clock)
        {
            case 5:case 38:case 77:case 116:AimNear();break;
            case 10:case 43:case 82:case 121:
                Require(Hero.Action is {Slot:Slot.Basic,Landed:false} a && a.Target==foe.Id && Victim==foe.Id,"target by cursor");
                if(Clock==43)Snap("Anlegen");break;
            case 12:Walk(3.0f);break;
            case 15:Require(Steps!.Feints==1 && Hero.At.Y>0 && Sim.Shots.Count==0,"early feint");
                Snap("Finte");break;
            case 36:Require(foe.Hp==foe.MaxHp,"no damage");break;
            case 47:Walk(-2.5f);break;
            case 48:Require(Sim.Shots.Count==1 && Hero.Action.Landed,"projectile committed");Snap("Loesen");break;
            case 70:case 109:case 153:
                var count=(Clock-30)/39;
                Require(Steps!.Good==count && Steps.Delta<=15,$"kite count={Steps.Good} after={Steps.Delta} ticks");
                Require(foe.Hp==foe.MaxHp-Hero.Kit!.Attack*count,"exactly one hit each");
                if(Clock==153)Snap("Serie");break;
            case 88:Walk(2.5f);break;
            case 131:Walk(-2.5f);break;
            case 160:Tap(Key.F8);break;
            case 162:Require(Steps==null && Hero.Kind==Kind.Liora,"return to free practice");break;
            case 182:Train(Kind.Kael,Exercise.Free);break;
            case 188:AimNear();break;
            case 196:Require(Hero.At.X>-2.25f && Victim==-1 && searching,"approach out of range");break;
            case 231:
                Require(foe.Hp<foe.MaxHp && Victim==foe.Id && V.Distance(Hero.At,foe.At)<=Hero.Kit!.Reach,"acquire on approach");
                Tap(Key.S);break;
            case 235:Require(Destination==null && Victim==-1 && !searching,"stop all orders");break;
            case 255:GD.Print($"KITE_OK checks={kiteChecks}");CloseGame();break;
        }
    }
}
