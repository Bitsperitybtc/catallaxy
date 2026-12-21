using Godot;
using System;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    Archive? theatre;
    Realm? show;
    Player? subject;
    Snapshot? reelFrame;
    void BeginWalk()
    {
        if(Options.Has("--horizon"))Lens.Size=31;
        theatre=new(":memory:");
        show=new Realm(theatre){GuideSolo=true};
        show.SeedProvince();
        subject=show.Enter(Guid.NewGuid().ToString("N"),Options.Hero.ToString(),Options.Hero);
        Sim=show.Sim;Hero=subject.Body;Demo=true;
        Hero.At=Hero.Prev=new V(-11.11f,-2.16f);
        show.Follower(subject)!.Body.At=new(-12.7f,.1f);
        Land=new Landscape(this);Land.Visit(Hero.At,0);
        reelFrame=Wire.Inspect(show,subject);Present(true);
    }
    void CountryWalk()
    {
        var scene=show!;
        Order order=default;
        if(Clock<260)
        {
            if(Clock==60)scene.Submit(subject!,new(new(default,default,Number:Clock),new(Verb.Emote,Index:(int)Gesture.Wave,Aim:new(0,4))));
            else if(Clock>=140)
            {
                V dest=new(-3.3f,.617f);
                if(Hero.At.X< -8)dest=new(-7.3f,.1f);
                if(V.Distance(Hero.At,dest)>.17f)order=new(dest-Hero.At,dest);
            }
            if(Clock!=60)scene.Submit(subject!,new(order with {Number=Clock}));
        }
        else
        {
            var auto=Tour(new(default,default,Number:Clock));
            scene.Submit(subject!,new(auto,Outgoing));Outgoing=default;
        }
        scene.Step();
        reelFrame=Wire.Inspect(scene,subject!);
        if(scene.Time<subject!.HintEnd && lastNotice!=subject.Notice)
        {
            lastNotice=subject.Notice;Note(subject.Hint,subject.HintEnd-Time);
        }
        Land!.Visit(Hero.At,Time);
        if(Options.Has("--horizon") && Clock is 189 or 191 or 193 or 480 or 481 or 482 or 488 or 718 or 719 or 720 or 728 or 1051 or 1052 or 1053 or 1061 or 1321)
            Snap($"Fern-{Clock:0000}");
        Land.Lesson(subject.Trial,Time);Present(false);
        if(Clock==Options.Number("--length",1310))
        {
            GD.Print($"SOUNDWALK_OK tick={Clock} hero={Hero.At} xp={subject.Data.Experience}");CloseGame();
        }
    }
}
