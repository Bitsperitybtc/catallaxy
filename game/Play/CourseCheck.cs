using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    int completedParts,courseResult,failedParts;
    bool courseStarted;
    void InspectCourse()
    {
        void Ensure(bool check,string why)
        {
            if(check)return;
            GD.PushError($"COURSE_FAIL {why} t={Time} step={Room?.Course?.Stage} profile={Pad.Keys.Profile} part={completedParts}");
            GetTree().Quit(1);
        }
        bool remap=Options.Has("--master-remap");
        bool wasd=Pad.Keys.Profile==Profile.Wasd;
        void Send(Key key,bool down)
        {
            if(remap)
                key=key switch
                {
                    Key.Q=>Key.U, Key.E=>Key.O, Key.R=>Key.Y, Key.V=>Key.F6,
                    Key.W when !wasd=>Key.I, Key.F when wasd=>Key.I, _=>key
                };
            using var k=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down};
            GetViewport().PushInput(k,true);
        }
        void Tap(Key key){Send(key,true);Send(key,false);}
        void Click(Vector2 p,MouseButton button=MouseButton.Left)
        {
            foreach(bool down in new[]{true,false})
            {
                using var mouse=new InputEventMouseButton{Position=p,ButtonIndex=button,Pressed=down};
                GetViewport().PushInput(mouse,true);
            }
        }
        void Point(V target,float high=0)
        {
            using var motion=new InputEventMouseMotion{Position=Screen(target,high)};
            GetViewport().PushInput(motion,true);
        }
        if(Clock<5)return;
        if(!courseStarted)
        {
            courseStarted=true;
            if(remap)
            {
                foreach(var (button,code) in new[]{(Button.W,"I"),(Button.Q,"U"),(Button.E,"O"),(Button.R,"Y"),(Button.Use,"F6")})
                    Ensure(Pad.Keys.TrySet(button,new(code),out _),"remap "+button);
                GD.Print($"COURSE_REMAP {Pad.Keys.Label(Button.Q)} {Pad.Keys.Label(Button.W)} {Pad.Keys.Label(Button.E)} {Pad.Keys.Label(Button.R)} {Pad.Keys.Label(Button.Use)}");
            }
            if(Room?.Course==null)Click(new(170,122));
            Ensure(Room?.Course is {Index:0},"start");
            if(Options.Has("--tech-preview"))Pad.Preview=true;
            if(Options.Has("--tech-slow"))Tap(Key.F8);
            Ensure(LessonSlow==Options.Has("--tech-slow"),"half speed");
        }
        if(Room?.Course is not CombatLesson course)
        {
            Ensure(completedParts==CombatLesson.Count && failedParts==1 && Room?.Mode==Exercise.Free && !LessonSlow,"return");
            GD.Print($"COURSE_END pass hero={Hero.Kind} mode={Pad.Keys.Profile} goals={completedParts} retry={failedParts}");
            CloseGame();return;
        }
        var target=Room.Rival;
        Point(target.At,1.04f);
        int part=course.Index;
        if(Time==7)Snap($"Teil{part+1}");
        if(course.Done)
        {
            if(courseResult++==0)
            {
                GD.Print($"COURSE_RESULT {Hero.Kind} part={part+1} {course.Passed} t={Time} {course.Message}");
                Ensure(course.Passed==(failedParts!=0),course.Message);
                Snap(course.Passed?$"Gelungen{part+1}":"Fehler");
            }
            if(courseResult<31)return;
            if(course.Passed)completedParts++;else failedParts++;
            if(completedParts==2 && DisplayServer.GetName()!="headless")Click(new(1291,38));
            else Tap(Key.V);
            Ensure(Room.Course!=course,"advance");
            courseResult=0;return;
        }
        int t=Time+1;
        if(t>300)Ensure(false,"time exceeded");
        if(Hero.Kind==Kind.Sera)
        {
            void Technique(Button button)
            {
                var bind=Pad.Keys.Keys[button];
                Key key=Enum.Parse<Key>(bind.Code);
                foreach(bool down in new[]{true,false})
                {
                    using var press=new InputEventKey{Keycode=key,PhysicalKeycode=key,ShiftPressed=bind.Shift,Pressed=down};
                    GetViewport().PushInput(press,true);
                }
            }
            Point(target.At);
            switch(part)
            {
                case 0:
                    if(t==12){Point(failedParts==0?Hero.At:new V(1.91f,-.57f));Tap(wasd?Key.F:Key.W);}
                    if(t==46)Snap("Links");
                    if(t==63)Tap(Key.Q);
                    break;
                case 1:
                    if(t==12){Point(new(3.84f,-1.7f));Tap(Key.E);}
                    if(t==24)
                    {
                        if(wasd)Send(Key.S,true);
                        else Click(Screen(new V(-4.46f,2.2f)),MouseButton.Right);
                    }
                    if(t==59 && wasd)Send(Key.S,false);
                    if(t==63)Snap("Abzug2");
                    if(t==67)Tap(Key.E);
                    break;
                case 2:
                    if(t==12){Point(new(1.07f,3.04f));Technique(Button.F);}
                    if(t==66)Technique(Button.D);
                    if(t==92)Tap(Key.Q);
                    if(t==104)Snap("Abzug3");
                    break;
                case 3:
                    if(t==12 || t==56 || t==117)Tap(Key.R);
                    if(t==114)Snap("Versatz");
                    break;
            }
            return;
        }
        if(Hero.Kind==Kind.Iven)
        {
            var place=new V(2.56f,-.57f);
            var first=part==2?new V(-1.62f,-2.27f):place-new V(0,3.68f);
            var second=part==2?new V(2.24f,-4.42f):place+new V(0,3.68f);
            if(part==0)
            {
                if(t==12){Point(failedParts==0?place+V.UnitY*4:place+V.UnitX*1.76f);Tap(Key.E);}
                return;
            }
            if(t==12){Point(first);Tap(wasd?Key.F:Key.W);}
            if(t==32)Snap("Links");
            if(t==39){Point(second);Tap(part==2?(wasd?Key.F:Key.W):Key.E);}
            if(t==74){Point(first);Tap(Key.Q);}
            if(t==107)Snap($"Abzug{part+1}");
            if(t==112){Point(target.At);Tap(Key.Q);}
            if(part==3)
            {
                if(t==171)Snap("Versatz");
                if(t==176){Point(target.At);Tap(Key.E);}
                if(t==211){Point(target.At);Tap(Key.R);}
            }
            return;
        }
        if(Hero.Kind==Kind.Kael)
        {
            // Test depth compensation through the archer's torso as well
            // as direct ground aim in the two control schemes.
            if(wasd)Point(target.At);
            switch(part)
            {
                case 0:case 3:
                    if(t==10)Tap(Key.R);
                    if(t==64 && failedParts>0)Tap(wasd?Key.F:Key.W);
                    if(part==0 && t==82)Snap("Links");
                    if(t==90)Tap(wasd?Key.F:Key.W);
                    if(part==3)
                    {
                        if(t==120)Tap(Key.E);
                        if(t==126)Tap(Key.Q);
                        if(t==181)Tap(Key.R);
                        if(t==198)Snap("Versatz");
                    }
                    break;
                case 1:
                    if(t is 12 or 45)Tap(Key.E);
                    if(t==51)Tap(Key.Q);
                    if(t==52)Snap("Abzug2");
                    break;
                case 2:
                    if(t is 12 or 49)Tap(Key.Q);
                    if(t==60)Snap("Abzug3");
                    if(t==61)
                    {
                        if(wasd)Send(Key.S,true);
                        else Click(Screen(course.Guide!.Value.a),MouseButton.Right);
                    }
                    if(t==72 && wasd)Send(Key.S,false);
                    break;
            }
            return;
        }
        bool keys=wasd;
        switch(part)
        {
            case 0:
                if(t==12)Tap(keys?Key.F:Key.W);
                if(t==51)Snap("Links");
                if(t==58 && failedParts!=0)
                {
                    if(keys)Send(Key.S,true);
                    else Click(Screen(Hero.At+V.UnitY*4.62f),MouseButton.Right);
                }
                if(t==96 && keys && failedParts!=0)Send(Key.S,false);
                if(t==104)Click(Screen(target.At,1.04f));
                break;
            case 1:case 2:
                if(part==2 && t==10)Tap(keys?Key.F:Key.W);
                int rise=t-(part==1?21:53);
                if(rise==0)Send(Key.Q,true);
                if(rise==33)
                {
                    if(keys)Send(Key.S,true);else Point(Hero.At+V.UnitY*5.2f);
                    Tap(Key.E);
                }
                if(rise==34 && keys)Send(Key.S,false);
                if(rise==40)Snap($"Abzug{part+1}");
                if(rise==44)Send(Key.Q,false);
                if(rise==63 && part==2)
                {
                    if(keys)Send(Key.W,true);
                    else Click(Screen(Hero.At-V.UnitY*5.1f),MouseButton.Right);
                }
                if(rise==102 && keys && part==2)Send(Key.W,false);
                if(rise==113 && part==2)Click(Screen(target.At,1.04f));
                break;
            case 3:
                if(t is 29 or 48)Tap(Key.R);
                if(t==45)Snap("Versatz");
                break;
        }
    }
}
