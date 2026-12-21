using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Song
{
    readonly AudioStreamPlayer?[] copper=new AudioStreamPlayer?[5];
    int lastCelebration;
    int echo=int.MinValue;
    void Belfry(Unit hero,int now,float volume)
    {
        float a=0,b=0;
        int age=0,answer=1;
        if(hero.At.Y>462 && world.View!=null)
        {
            foreach(var eventAt in world.View.People.Beacons)
            {
                if(eventAt.Where!=Site.Tower)continue;
                age=now-eventAt.From;
                float mix=volume*Mathf.SmoothStep(0,116,eventAt.End-now);
                float rate=V.Distance(hero.At,Citadel.Peace+Citadel.Bell);
                a=mix*(1-.88f*Mathf.SmoothStep(12,75,rate));
                b=eventAt.With==""?0:a*.75f;
            }
        }
        if(world.InMatch && world.View?.People.Arena?.Fort?.Bell is Hoist rope)
        {
            age=now-rope.Start;
            a=volume*(1-.79f*Mathf.SmoothStep(11,55,V.Distance(hero.At,rope.At)));
            b=a*Mathf.SmoothStep(124,341,age);
        }
        else if(hero.At.Y<120 && Province.Zone(hero.At)==Region.Town)
        {
            // When the tower has no keeper its unanswered call comes later.
            var holder=world.View?.People.Banner??"";
            int rang=world.View?.People.BellTick??0;
            // Do not retrigger the victory at login. Seek to the actual
            // phase of the bells and let later services use the same interval.
            int elapsed=now-rang;
            bool celebrating=rang!=0 && elapsed is >=0 and <330;
            if(celebrating && lastCelebration!=rang)
            {
                foreach(var chime in copper)chime?.Stop();
                lastCelebration=rang;
            }
            age=celebrating?elapsed:(now+(holder==""?60*81:0))%(60*96);
            int length=celebrating?282:203;
            if(age<length)
            {
                a=volume*(celebrating?.541f:.397f)*Mathf.SmoothStep(0,76,length-age)*(1-Mathf.SmoothStep(31,48,hero.At.X));
                if(holder!=""){answer=Livery.Voice(holder);b=a*.91f;}
            }
        }
        else if(hero.At.Y<120 && hero.At.X is >=540 and <550)
        {
            // One low, distant reflection in the trees. The ridge cuts it off.
            if(echo==int.MinValue)echo=now;
            age=now-echo;
            if(age is >=0 and <124)a=volume*.267f*(1-Mathf.SmoothStep(542,549.77f,hero.At.X))*
                Mathf.SmoothStep(0,43,124-age);
        }
        if(hero.At.X is <526 or >573 || hero.At.Y>120)echo=int.MinValue;
        for(int i=0;i<copper.Length;i++)
        {
            float mix=i==0?a:i==answer?b:0;
            if(mix<=0 && copper[i]==null)continue;
            copper[i]??=Voice(BelfryVoice(i));
            Gain(copper[i]!,mix,age);
        }
    }

    static AudioStreamWav BelfryVoice(int index)=>Library.Bells[index].Stream();
    static Recording RingBelfry(int index)
    {
        float[] data=new float[Rate*10];
        for(int note=0;note<5;note++)
        {
            float hz=Pitch(index switch
            {
                0=>note is 2 or 4?50:45,
                1=>note%2==0?62:64,
                2=>note%2==0?60:57,
                3=>note%2==0?57:66,
                _=>note%2==0?67:60
            });
            int start=(int)(Rate*(note*2+(index==0?.021f:.921f)));
            for(int i=0;i<Rate*3;i++)
            {
                float t=(float)i/Rate;
                float f=hz*t*Tau;
                float r=(.69f*Sin(.503f*f)+.88f*Sin(f)+Sin(1.184f*f)*.46f+.47f*Sin(f*2.013f)+
                    (.343f*Sin(f*2.745f)+.274f*Sin(f*4.11f)+.245f*Sin(f*6.28f))*Exp(-2.659f*t));
                data[(start+i)%data.Length]+=.146f*r*Exp(-1.59f*t)*Mathf.SmoothStep(0,.01f,t);
            }
        }
        return Record(data);
    }
}

internal partial class Playfield
{
    CourtWalk? visit,escort;
    Player? friend;
    int seenGate=-1;
    void BeginVisit()
    {
        theatre=new(":memory:");show=new Realm(theatre);show.SeedProvince();
        var hero=Options.Hero;
        subject=show.Enter(Guid.NewGuid().ToString("N"),hero.ToString(),hero);
        friend=show.Enter(Guid.NewGuid().ToString("N"),"Sera",Kind.Sera);
        Sim=show.Sim;Hero=subject.Body;Demo=true;
        Hero.At=Hero.Prev=Province.Stop(Site.Fort).At;
        friend.Body.At=friend.Body.Prev=Hero.At+V.UnitY;
        foreach(var p in new[]{subject,friend})
        {
            p.Data.Experience=720;p.Data.WorldSkills=7;p.Data.Learned=63;
            p.Data.Build=p.Body.Build=Loadout.Template(0);
        }
        visit=new(true);escort=new(true);
        Land=new Landscape(this);reelFrame=Wire.Inspect(show,subject);
        Land.Visit(Hero.At,0);Present(true);
    }

    void RoundTrip()
    {
        var w=show!;
        void StepOne(Player p,CourtWalk pilot)
        {
            var cmd=pilot.Decide(Wire.Inspect(w,p));
            w.Submit(p,new(cmd.Command with {Number=Clock},cmd.Request));
        }
        StepOne(subject!,visit!);
        if(Clock>59)StepOne(friend!,escort!);
        w.Step();reelFrame=Wire.Inspect(w,subject!);
        if(Clock==94)Open(Layer.Map);
        if(Clock==147)Snap("Lageplan");
        if(Clock==220)Open(Layer.Game);
        Land!.Visit(Hero.At,Time);Present(false);
        if(visit!.Mark!=seenGate)
        {
            seenGate=visit.Mark;
            GD.Print($"CITADEL_SITE mark={seenGate} t={Clock} {Hero.At}");
            if(seenGate is 2 or 3 or 5 or 9 or 14 or 16)Snap("Rundgang-"+seenGate);
        }
        if(escort!.Done && visit.Done)
        {
            GD.Print($"CITADEL_VISIT_OK visitors=2 all={w.Data.Stories.Count} t={Clock}");
            CloseGame();
        }
        else if(Clock>4950){GD.PushError("VISIT_TIMEOUT");GetTree().Quit(1);}
    }
}
