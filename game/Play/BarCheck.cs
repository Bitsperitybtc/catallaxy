using System;
using Catallaxy.World;
using Godot;
namespace Catallaxy.Play;

// Input passes through the same viewport and hit test as an ordinary click.
// Exercise edge pixels as well as button centres, with independent scales.
internal partial class Playfield
{
    int uiActions;
    void InspectBar()
    {
        int f=(Clock-1)%72,person=(Clock-1)/72;
        if(person==Catalog.Available)
        {
            GD.Print($"BAR_OK checked={uiActions} menu={Config.Interface:0.00} bar={Config.Scale:0.00}");
            CloseGame();return;
        }
        void Tap(Key k)
        {
            foreach(bool down in new[]{true,false})
            {
                using var key=new InputEventKey{Keycode=k,PhysicalKeycode=k,Pressed=down};
                GetViewport().PushInput(key,true);
            }
        }
        void Click(Vector2 p,MouseButton button=MouseButton.Left)
        {
            foreach(bool down in new[]{true,false})
            {
                using var ev=new InputEventMouseButton{Position=p,ButtonIndex=button,Pressed=down};
                GetViewport().PushInput(ev,true);
            }
        }
        void Require(bool ok,string detail)
        {
            if(!ok)
            {
                GD.PushError($"BAR_FAIL {Hero.Kind} step={f} {detail} panel={Pad.Panel} world={WorldSlot} hero={Hero.At} pointer={Pointer}");
                GetTree().Quit(1);
            }
            uiActions++;
        }
        Loadout BarKit()=>Catalog.Sheeted(Hero.Kind)?Sheet.Veteran(Hero.Kind):Loadout.Template(1);
        // Eight keys push the world shortcuts further out.
        float far=ui.Wing-259;
        Vector2 Bar(float x,float y)=>new(720+Config.Scale*(x>200?x+far:x),790+Config.Scale*y);
        Vector2 Center(float x,float y)=>new(720+Config.Interface*(x-720),405+Config.Interface*(y-405));
        if(f==0)
        {
            if(person>0)Tap(Key.F1);
            Require((int)Hero.Kind==person && Pad.Panel==Layer.Game,"hero");
        }
        if(f==2)
        {
            PointerAt(Bar(305,-38));
            Snap("Leiste");
        }
        if(f==3){Click(Bar(333,-30));Click(Bar(333,-30));}
        if(f==4)
        {
            Require(Pad.Panel==Layer.Game && !Hero.InCombat(Time) && Hero.Action.Ready && !Pad.AttackHeld,"no attack in gap");
            Click(Bar(336,-69),MouseButton.Right);
        }
        if(f==5)Require(Destination==null && !chasing,"no movement in gap");
        if(f>=6 && f<27)
        {
            int k=(f-6)/7,b=(f-6)%7;
            if(b==0)
            {
                Click(Bar(282+k*56,-25));
                Click(Bar(282+k*56,-25));
            }
            if(b==2)
            {
                Require(Pad.Panel==Layer.Placement && WorldSlot==k,"shortcut "+k);
                Tap(Key.Escape);
            }
            if(b==4)Require(Pad.Panel==Layer.Game && WorldSlot<0,"escape");
        }
        if(f>=27 && f<48)
        {
            int k=(f-27)/7,b=(f-27)%7;
            var spot=Center(720,405)+Vector2.Up.Rotated(Mathf.Tau*k/3)*132*Config.Interface;
            if(b==0)Click(Bar(432,-83));
            if(b==2)
            {
                Require(Pad.Panel==Layer.Wheel,"open wheel");
                PointerAt(spot);
                if(k==0)Snap("Weltrad");
            }
            if(b==3)Click(spot);
            if(b==4)
            {
                Require(Pad.Panel==Layer.Placement && WorldSlot==k,"segment "+k);
                Tap(Key.Escape);
            }
        }
        if(f==49)Click(Bar(282,-83));
        if(f==51)
        {
            Require(Pad.Panel==Layer.Book,"open book");
            ui.StudyDraft(BarKit());
        }
        if(f==53){PointerAt(Center(663,372));Snap("Buch");}
        if(f==55)Click(Center(1215,667));
        if(f==57)
        {
            Require(Pad.Panel==Layer.Game && Hero.Build==BarKit(),"apply draft");
            PointerAt(ui.SkillCenter(Slot.R));Snap("Signatur");
        }
        if(f==58)Require(ui.HoverSlot==Slot.R,"signature hint");
        if(f==59)Tap(Key.Escape);
        if(f==60 && person==0)Snap("Groesse");
        if(f==61)
        {
            Require(Pad.Panel==Layer.Menu,"settings");
            Click(Center(934,117));
        }
        if(f==63)
        {
            if(person==0)Snap("Tasten");
            Click(Center(433,265));
        }
        if(f==65)
        {
            Require(Listening==Button.W,"listen");
            Tap(Key.Escape);
        }
        if(f==67)Click(Center(1111,120));
        if(f==69)
        {
            Require(Pad.Panel==Layer.Game && Listening==Button.None && Room!.Commands.Count==0 && Hero.Action.Ready,
                "UI never issues combat actions");
            GD.Print($"BAR_REVIEWED {Hero.Kind} three icons, wheel, book, settings");
        }
    }
}
