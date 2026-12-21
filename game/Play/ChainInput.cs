using System;
using System.Linq;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    internal bool ScriptedTechnique=>Options.Has("--tech-check");
    bool movedInTrial;
    void CompareTechniques()
    {
        void Require(bool ok,string detail)
        {
            if(ok)return;
            GD.PushError($"TECH_FAIL {detail} clock={Clock} step={Time} layer={Pad.Panel} listening={Listening}");
            GetTree().Quit(1);
        }
        void SendKey(Key code,bool pressed,bool shift=false)
        {
            using var k=new InputEventKey{Keycode=code,PhysicalKeycode=code,Pressed=pressed,ShiftPressed=shift};
            Input.ParseInputEvent(k);
            Input.FlushBufferedEvents();
        }
        void KeyTap(Key code,bool shift=false)
        {
            if(shift)SendKey(Key.Shift,true,true);
            SendKey(code,true,shift);
            if(shift)SendKey(Key.Shift,false);
            SendKey(code,false);
        }
        void MouseTap(Vector2 spot,MouseButton button=MouseButton.Left)
        {
            foreach(bool down in new[]{true,false})
            {
                using var click=new InputEventMouseButton{Position=spot,ButtonIndex=button,Pressed=down};
                GetViewport().PushInput(click,true);
            }
        }
        var side=Options.Has("--side-test");
        if(Clock<55)
        {
            if(side)switch(Clock)
            {
                case 3:KeyTap(Key.Escape);break;
                case 8:MouseTap(new(935,112));break;
                case 12:MouseTap(new(433,387));break;
                case 16:Require(Listening==Button.D,"select 1");KeyTap(Key.W);break;
                case 19:
                    Require(Listening==Button.D && Pad.Keys.Find(new("W"))==Button.Up &&
                        Pad.Keys.Find(new("Key1"))==Button.D,"report conflict");
                    Snap("Konflikt");break;
                case 23:MouseTap(new(443,387),MouseButton.Xbutton1);break;
                case 28:Require(Listening==Button.None,"clear 1");MouseTap(new(432,425));break;
                case 32:Require(Listening==Button.F,"select 2");MouseTap(new(443,425),MouseButton.Xbutton2);break;
                case 36:
                    Require(Pad.Keys.Find(new("MouseXbutton1"))==Button.D && Pad.Keys.Find(new("MouseXbutton2"))==Button.F &&
                        Pad.Keys.Find(new("Key1"))==Button.None && Pad.Keys.Find(new("Key2"))==Button.None,"side bindings");
                    Snap("Maustasten");break;
                case 40:MouseTap(new(1096,116));break;
                case 46:Require(Pad.Panel==Layer.Game && Room!.Commands.Count==0,"no click through");KeyTap(Key.Tab);break;
                case 49:
                    Require(Pad.Keys.Profile==Profile.Mouse && Pad.Keys.Find(new("MouseXbutton1"))==Button.None,"mouse retained");
                    KeyTap(Key.Tab);break;
                case 52:Require(Pad.Keys.Profile==Profile.Wasd && Pad.Keys.Find(new("MouseXbutton2"))==Button.F,"WASD retained");break;
            }
            return;
        }
        bool preview=Options.Has("--tech-preview");
        bool slow=Options.Has("--tech-slow");
        if(Clock==55)
        {
            KeyTap(Key.F7);
            if(slow)KeyTap(Key.F8);
            Require(LessonSlow==slow && Engine.TimeScale==1,"speed");
            if(preview)Config.Preview=Pad.Preview=true;
        }
        var room=Room!;
        var lesson=room.Chain!;
        int t=Time+1;
        V aim=room.Rival.At;
        if(t is >322 and <444)aim=lesson.Caster.At;
        Vector2 there=Screen(aim,1.04f);
        using var motion=new InputEventMouseMotion{Position=there};
        GetViewport().PushInput(motion,true);
        if(Pad.Keys.Profile==Profile.Wasd)
        {
            // Moving away and back uses the same keys that previously
            // triggered a parry and stopped a pursuit in the mouse profile.
            if(t==8)SendKey(Key.W,true);
            if(t==16){movedInTrial=Hero.At.Y<-.5f;SendKey(Key.W,false);SendKey(Key.S,true);}
            if(t==24){SendKey(Key.S,false);Require(movedInTrial && Math.Abs(Hero.At.Y)<.01f,"free movement");}
        }
        else if(t==16)Require(Hero.At.Y==0,"stationary");
        if(t==35 && Pad.Keys.Profile==Profile.Wasd && side)
        {
            KeyTap(Key.Key1);KeyTap(Key.Key2);
            Require(Pad.Aiming==Slot.None && room.Commands.Count==0,"discarded keys");
        }
        if(preview && t is 26 or 30)
        {
            SendKey(Key.E,true);
            Require(Pad.Aiming==Slot.E,"early aim");
            if(t==26)MouseTap(there,MouseButton.Right);else KeyTap(Key.Escape);
            SendKey(Key.E,false);
            Require(Pad.Aiming==Slot.None && Destination==null && Pad.Panel==Layer.Game,"cancel");
        }
        if(preview && t is 53 or 116 or 169 or 249 or 287)
        {
            Button which=t switch{53 or 116=>Button.E,249=>Button.D,_=>Button.Q};
            var binding=Pad.Keys.Keys[which];
            if(binding.Shift)SendKey(Key.Shift,true,true);
            SendKey(Enum.Parse<Key>(binding.Code),true,binding.Shift);
            if(binding.Shift)SendKey(Key.Shift,false);
            Require(Pad.Aiming==(Slot)which,"held press");
        }
        var button=t switch {
            56 or 119=>Button.E,172 or 290=>Button.Q,215=>Button.W,
            252=>Button.D,384=>Button.F,_=>Button.None
        };
        if(button!=Button.None)
        {
            var key=Pad.Keys.Keys[button];
            if(preview && button is Button.D or Button.Q or Button.E)SendKey(Enum.Parse<Key>(key.Code),false);
            else if(key.Code.StartsWith("Mouse",StringComparison.Ordinal))
                MouseTap(there,Enum.Parse<MouseButton>(key.Code[5..]));
            else KeyTap(Enum.Parse<Key>(key.Code),key.Shift);
            GD.Print($"TECH_PRESS {t} code={key.Code} shift={key.Shift} button={button} focus={Focus}");
        }
        if(t is 74 or 151 or 217 or 237 or 259 or 269 or 298 or 392 or 407)Snap($"Kombi-{t:D3}");
        if(t==480)
        {
            foreach(var input in room.Commands)GD.Print($"TECH_CAST {input.Arrived} slot={input.Slot} allowed={input.Allowed} start={input.Started} target={input.Target} result={input.Result}");
            Require(room.Commands.Select(a=>a.Slot).SequenceEqual(new[]{Slot.E,Slot.E,Slot.Q,Slot.W,Slot.D,Slot.Q,Slot.F}),"order");
            Require(room.Commands.All(a=>a.Result==Outcome.Started && a.Arrived==a.Allowed && a.Started==a.Allowed),"immediate");
            Require(lesson.Step==Beat.Clear && lesson.Since==399 && Hero.Stats.Parries==1 &&
                Hero.Hp==Hero.MaxHp && !lesson.Flying,"outcome "+lesson.Step+" "+lesson.Message);
            GD.Print($"TECH_OK {Config.Profile} {Config.Variant} side={side} taps={room.Commands.Count} win={lesson.Since} loss={Hero.MaxHp-Hero.Hp} damage={Hero.Stats.Damage}");
            Require(Clock-55==(slow?958:479),"exercise cadence");
            GD.Print($"TECH_CLOCK t={Time} elapsed={Clock-55} rate={(slow?30:60)}");
            if(slow)
            {
                KeyTap(Key.F5);
                Require(!LessonSlow && Engine.TimeScale==1 && Room!.Mode==Exercise.Free,"normal speed restored");
            }
            CloseGame();
        }
    }
}
