using Godot;
using System;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    internal bool Singing;
    int? joinVoice;
    internal void Part(int part)
    {
        if(Options.Has("--trace"))GD.Print($"STIMMWAHL t={Time} wahl={part}");
        if(part==-3){Config.SilentChoir=!Config.SilentChoir;return;}
        if(part==-1 || part==-2 || show!.Offers.Any(o=>o.Kind==Service.Chorus))joinVoice=part;
    }
    void SingInput(InputEvent evt)
    {
        if(evt is InputEventMouseMotion m){Pointer=m.Position;return;}
        if(evt is InputEventMouseButton{Pressed:true} mouse)
        {
            Pointer=mouse.Position;
            if(mouse.ButtonIndex==MouseButton.Left)ui.Click(Pointer);
            else if(mouse.ButtonIndex is MouseButton.WheelDown or MouseButton.WheelUp)
                Lens.Size=Math.Clamp(Lens.Size+(mouse.ButtonIndex==MouseButton.WheelUp?-1:1),13.75f,28);
            return;
        }
        if(evt is not InputEventKey{Pressed:true,Echo:false} k)return;
        switch(k.Keycode)
        {
            case Key.Key1:case Key.Kp1:Part(0);break;
            case Key.Key2:case Key.Kp2:Part(1);break;
            case Key.Key3:case Key.Kp3:Part(2);break;
            case Key.K:Part(-1);break;
            case Key.X:Part(-2);break;
            case Key.M:Part(-3);break;
            case Key.Escape:FinishLesson();break;
        }
    }

    void Rehearse(Offer? offer)
    {
        int bar=Clock%(Realm.Bar*24);
        if(Options.Has("--choir-test"))
        {
            var key=bar switch {130=>Key.K,370=>Key.Key3,676=>Key.M,748=>Key.M,
                820=>Key.Key1,1020=>Key.X,1155=>Key.Key2,_=>Key.None};
            if(key!=Key.None)SingInput(new InputEventKey{Keycode=key,Pressed=true});
        }
        var crew=choristers!;
        void Act(int i,Verb what,int part)
        {
            var p=crew[i];V aim=p.Body.At+p.Body.Face;
            show!.Submit(p,new(new(default,aim,Number:Clock),new(what,offer?.Id??0,part,aim)));
        }
        switch(bar)
        {
            case 37:Act(0,Verb.Service,1);break;
            case 165:Act(2,Verb.Inspect,0);break;
            case 200:Act(2,Verb.Accept,1);break;
            case 407:Act(3,Verb.Emote,(int)Gesture.Wave);break;
            case 555:Act(3,Verb.Emote,(int)Gesture.Sit);break;
            case 1900:Act(2,Verb.Voices,-2);break;
            case 2066:Act(3,Verb.Inspect,0);break;
            case 2114:Act(3,Verb.Accept,2);break;
        }
        if(joinVoice is int part && (part<0 || crew[1].VoiceNext<=Time))
        {
            if(part==-1)Act(1,Verb.Emote,(int)Gesture.Sit);
            else Act(1,Verb.Voices,part);
            joinVoice=null;
        }
        show!.Step();
        reelFrame=Wire.Inspect(show,subject!);
        Land!.Visit(Hero.At,Time);Present(false);
        if(!Options.Has("--choir-test"))
        {
            if(Options.Has("--trace") && (Clock is 200 || Clock%60==0))
            {
                GD.Print($"PROBE t={Time} Aktion={crew[1].Gesture} Stimme={crew[1].Part} ab={crew[1].Beat} stumm={Config.SilentChoir}");
                if(Clock==200)Snap("Probe-Start");
            }
            return;
        }
        if(Clock is 108 or 172 or 403 or 561 or 719 or 803 or 901 or 1006 or 1119 or 1329)
        {
            var p=crew[1];
            int voices=regionMusic?.Polyphony??-1;
            var expected=Clock switch {108 or 719=>0,172=>1,561 or 803=>3,_=>2};
            if(Muted || Config.Music<=0)expected=0;
            int choice=Clock switch {>=403 and <901=>2,901 or 1006=>0,1329=>1,_=>-1};
            GD.Print($"STIMME {Time} Hand={p.Gesture} Stimme={p.Part} Einstieg={p.Beat} hörbar={voices} stumm={Config.SilentChoir} LP={Hero.Hp}");
            if(p.Part!=choice || (voices>=0 && expected!=voices) ||
                (Clock==172 && p.Gesture!=Gesture.Sit) || (Clock==403 && p.Beat!=480) ||
                (Clock==1119 && p.Choir!=0))GD.PushError($"Einsatz bei {Time} falsch");
            Snap("Stimme-"+Clock);
        }
        if(Clock==1341){GD.Print("CHORPROBE_OK");CloseGame();}
    }
}

internal partial class Overlay
{
    void Rehearsal(Snapshot scene)
    {
        var p=scene.People.Players.First(x=>x.Id==Me.Id);
        var song=scene.People.Offers.FirstOrDefault(o=>o.Kind==Service.Chorus);
        bool sitting=p.Gesture==Gesture.Sit;
        float seconds=Realm.RestTime(Me,song!=null && (sitting || p.Part>=0),Now)/60f;
        Box(new(24,22,319,87),Fade(ink,.91f),border);
        LabelAt("Am Mühlrad",46,47,22,pale,true);
        LabelAt(seconds>0?$"Kael   ·   Voll erholt in {seconds:0.0} s":"Kael   ·   Voll erholt",46,76,16,mint);
        Meter(new(46,91,275,5),Me.Hp/(float)Me.MaxHp,mint);
        Btn(1113,25,186,42,Config.SilentChoir?"M   Chor hören":"M   Chor aus",()=>Game.Part(-3),Config.SilentChoir);
        Btn(1311,25,101,42,Game.ActiveLesson>=0?"Esc   Zurück":"Esc   Ende",Game.FinishLesson);

        Framed(new(281,671,878,121));
        string headline=song==null?"Sera holt Luft":p.Part>=0?
            p.Beat>Now?$"Dein Einsatz in {(p.Beat-Now)/60f:0.0} s":"Du singst mit":sitting?"Stille Rast":"Stimme wählen oder zuhören";
        LabelAt(headline,307,699,19,pale,true,0,290);
        LabelAt($"Im Dorf öffnet {Keys.Label(Button.Use)} den Abendchor.",1129,698,16,muted,false,-1);
        for(int i=0;i<4;i++)
        {
            float phase=(Now%Realm.Bar)/40f;
            Diamond(new(673+32*i,699),i==(int)phase?9:6,song!=null && phase>=i?gold:slate);
        }
        Btn(308,729,146,42,"K   Rasten",()=>Game.Part(-1),sitting);
        string[] names=["Melodie","Gegenstimme","Bass"];
        for(int i=0;i<3;i++)
        {
            int v=i;float x=464+176*i;
            bool singing=song!=null && scene.People.Players.Any(a=>a.Choir==song.Id && a.Part==v && a.Beat<=Now);
            Btn(x,729,166,42,$"  {v+1}   {names[v]}",()=>Game.Part(v),p.Part==v,16,song==null);
            Diamond(new(x+14,750),6,singing?Landscape.Colours[i]:border);
        }
        Btn(992,729,139,42,"X   Aufhören",()=>Game.Part(-2),false,16,p.Part<0 && !sitting);
    }
}
