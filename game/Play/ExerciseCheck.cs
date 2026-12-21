using Godot;
using Catallaxy.World;
using System;

namespace Catallaxy.Play;

internal partial class Playfield
{
    // Show one complete sheet for each class. Include active and
    // unspent thresholds and a refund preview.
    void BookSamples()
    {
        int row=(Clock-1)/7;
        if(row>=Catalog.Available)
        {
            GD.Print($"BOOKS_OK {row} sheets");CloseGame();return;
        }
        int column=row%3;
        if(Clock%7==1)
        {
            Train((Kind)row,Exercise.Free,Loadout.Template((row/3)%3));
            ui.Book();
        }
        Pointer=new Vector2(308+362*column,228+(row is 2 or 4?2:3)*47);
        if(Clock%7==4)Snap("Talente");
        Present(false);
    }

    // Feed the window's event queue instead of directly calling a combat method.
    // The test is opt-in. It never writes the user's input preferences.
    void SimulateKeys()
    {
        void KeyTap(Key code,bool shift=false)
        {
            foreach(bool down in new[]{true,false})
            {
                using var key=new InputEventKey{Keycode=code,PhysicalKeycode=code,Pressed=down,ShiftPressed=shift};
                Input.ParseInputEvent(key);
            }
            Input.FlushBufferedEvents();
        }
        void Check(bool success,string action)
        {
            if(success){GD.Print($"ACTION_OK {Clock} {action}");return;}
            GD.PushError($"Action {action} failed on frame {Clock} · {Pad.Panel} · {Hero.LastAttempt}");
            GetTree().Quit(1);
        }

        switch(Clock)
        {
            case 2:KeyTap(Key.B);break;
            case 6:Check(Pad.Panel==Layer.Book,"book");KeyTap(Key.Escape);break;
            case 8:KeyTap(Key.C);break;
            case 12:Check(Pad.Panel==Layer.Wheel,"wheel");KeyTap(Key.W);break;
            case 14:
                Check(Hero.Action.Slot==Slot.W && Hero.LastAttempt.Started==Hero.LastAttempt.Arrived &&
                    Pad.Panel==Layer.Game,"instant guard through wheel");
                KeyTap(Key.F5);break;
            case 16:KeyTap(Key.F4);break;
            case 18:Check(Pad.Keys.Variant==Layout.Shift,"profile B");KeyTap(Key.Q,true);break;
            case 20:Check(Hero.Action.Slot==Slot.D,"modified technique");KeyTap(Key.F5);break;
            case 23:KeyTap(Key.Escape);break;
            case 27:Check(Pad.Panel==Layer.Menu,"settings");KeyTap(Key.Escape);break;
            case 30:KeyTap(Key.Tab);break;
            case 32:Check(Pad.Keys.Profile==Profile.Wasd,"wasd");KeyTap(Key.F);break;
            case 34:Check(Hero.Action.Slot==Slot.W,"WASD guard");KeyTap(Key.F1);break;
            case 37:Check(Hero.Kind==Kind.Iven,"class switch");KeyTap(Key.W);break;
            case 39:Check(Hero.Action.Ready,"W is movement only");KeyTap(Key.F);break;
            case 41:Check(Hero.Action.Slot==Slot.W,"Iven rune");break;
            case 55:Check(Sim.Owned(Hero,FieldKind.Rune)!=null,"rune contact");KeyTap(Key.F3);break;
            case 60:
                Check(Room!.Mode==Exercise.Guard && Hero.Kind==Kind.Kael,"timing room");
                GD.Print("INPUT_SCENE_OK");GetTree().Quit();break;
        }
    }
}
