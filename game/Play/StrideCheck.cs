using System;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    // One deterministic sequence of viewport events. Use the same moving
    // camera and ordinary hit test as the player. Never write into a unit.
    V requested;
    int checkedSteps;
    void InspectWalk()
    {
        void Require(bool ok,string detail)
        {
            GD.Print($"STEP {Clock} {(ok?"pass":"fail")} {detail}");
            checkedSteps++;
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
        void Move(Vector2 pixel)
        {
            using var ev=new InputEventMouseMotion{Position=pixel};
            GetViewport().PushInput(ev,true);
        }
        void Click(Vector2 pixel,MouseButton button=MouseButton.Right)
        {
            foreach(bool down in new[]{true,false})
            {
                using var ev=new InputEventMouseButton{Position=pixel,ButtonIndex=button,Pressed=down};
                GetViewport().PushInput(ev,true);
            }
        }
        V goal=new(6,4);
        var foe=Room!.Rival;
        float Remaining()=>V.Distance(Hero.At,goal);
        switch(Clock)
        {
            case 4:Click(Screen(goal));break;
            case 7:Snap("Start");break;
            case 11:
                requested=foe.At+new V(.45f,0);
                Move(Screen(requested,1.04f));Tap(Key.E);break;
            case 12:
                var attempt=Hero.LastAttempt;
                Require(attempt is {Slot:Slot.E,Result:Outcome.Started},"cast while moving");
                Require(MathF.Abs(attempt.Aim.X-requested.X)<.008f,"lead X="+(attempt.Aim.X-foe.At.X));
                break;
            case 38:Snap("Weiter");break;
            case 95:Require(Remaining()<2.17f,"walk after E, remaining="+Remaining());break;
            case 104:Train(Kind.Iven,Exercise.Free);break;
            case 108:Click(Screen(goal));break;
            case 118:case 121:Move(Screen(foe.At,1.04f));Tap(Key.Q);break;
            case 123:
                Require(Hero.LastAttempt is {Slot:Slot.Q,Result:Outcome.Cooldown},"legitimate rejection");
                Snap("Abklingzeit");break;
            case 170:Require(Remaining()<4.34f,"walk after failed second Q, remaining="+Remaining());break;
            case 178:Train(Kind.Kael,Exercise.Free);break;
            case 182:Click(Screen(foe.At,1.04f));break;
            case 190:Snap("Jagd");break;
            case 198:Move(Screen(foe.At,1.04f));Tap(Key.Q);break;
            case 253:
                Require(foe.Hp<foe.MaxHp,"pursue and auto after short Q, damage="+(foe.MaxHp-foe.Hp));
                Tap(Key.S);break;
            case 257:Click(Screen(new V(-6,3)));break;
            case 265:Move(Screen(Hero.At+new V(4,0)));Tap(Key.Space);break;
            case 266:Require(Hero.Action.Slot==Slot.Dodge && Hero.Action.Direction.X>.995f,"mouse dodge to cursor");break;
            case 292:Tap(Key.S);break;
            case 295:requested=Hero.At;break;
            case 309:Require(V.Distance(Hero.At,requested)<.03f,"stop releases movement");break;
            case 318:
                GD.Print($"STRIDE_OK checks={checkedSteps}");
                CloseGame();break;
        }
    }
}
