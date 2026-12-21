using System;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Song
{
    readonly AudioStreamPlayer[] choir=new AudioStreamPlayer[3];
    readonly float[] intensity=new float[3];
    public int Polyphony=>choir.Count(p=>p.Playing);

    // Every client enters the same bar of this eight-bar canon. Duplicate
    // singers brighten their voice without summing a stack of identical waves.
    float Voices(Unit hero,int now)
    {
        float strongest=0;
        Span<float> volume=stackalloc float[3];
        if(world.View is Snapshot view && !world.Config.SilentChoir)
            foreach(var p in view.People.Players)
            {
                if(p.Choir==0 || p.Part<0 || p.Beat>now || !view.Sim.Live(p.Id,out var singer))continue;
                float level=1-Mathf.SmoothStep(6,23,V.Distance(hero.At,singer.At));
                volume[p.Part]=Min(1.14f,Max(level,volume[p.Part])+Min(level,volume[p.Part])*.085f);
            }
        for(int i=0;i<3;i++)
        {
            intensity[i]=world.Config.SilentChoir?0:Mathf.MoveToward(intensity[i],volume[i],.058f);
            strongest=Max(strongest,intensity[i]);
            Gain(choir[i],intensity[i]*world.Config.Music*.79f,now);
        }
        return Max(.064f,1-strongest*.936f);
    }

    internal static void ExportCanon(string folder)
    {
        void Save(string name,AudioStreamWav sound)
        {
            using(sound)System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,$"{name}.{Rate}.s16le"),sound.Data);
        }
        for(int i=0;i<3;i++)Save("Kanon"+i,Library.Airs[i].Stream());
        Save("Fluss",ReadVoice(River));
        Save("Rad",ReadVoice(Wheel));
        Save("Glocke",BelfryVoice(0));
        for(int i=1;i<=4;i++)Save("Antwort"+i,BelfryVoice(i));
        Save("Boee",Bracken());Save("Hut",Pleats());
    }

    static Recording Air(int part)
    {
        // D major. Two half-bar lines over a slower descending bass.
        const int half=Rate*4/3;
        float[] data=new float[16*half];
        int[] line=part switch {
            0=>[66,69,71,73,74,71,69,66,67,71,69,66,64,61,62,0],
            1=>[62,66,67,69,66,62,64,62,62,64,66,62,61,57,57,0],
            _=>[50,50,43,45,47,47,45,50,43,43,42,47,45,45,38,38]
        };
        for(int n=0;n<16;n++)
        {
            if(line[n]==0)continue;
            int samples=(int)(half*(n==15?.79f:n%2==0?1.051f:.969f));
            float hz=Pitch(line[n]);
            float phase=0;
            for(int j=0;j<samples;j++)
            {
                float t=j/(float)Rate;
                float depth=Mathf.SmoothStep(.075f,.35f,t);
                float wavering=.0048f*Sin(31*t+n+part*1.13f);
                phase+=Tau*hz/Rate*(1+depth*wavering-.013f*Exp(-23*t));
                float vowel=.37f+.53f*Sin(t*2.7f+part);
                float sound=Sin(phase)+(.54f+.12f*vowel)*Sin(2*phase)
                    +(.24f+.1f*vowel)*Sin(3*phase+.3f)+.065f*Sin(4*phase)
                    +(.111f-.1f*vowel)*Sin(5*phase+.78f)+.059f*Sin(phase*6.002f);
                sound+=.295f*Sin(phase*1.004f+part+t*.75f);
                float env=Mathf.SmoothStep(0,.134f,t)*Mathf.SmoothStep(0,.268f,(samples-j)/(float)Rate);
                int pos=n*half+j;
                float v=sound*env*(part==0?.23f:part==1?.171f:.205f);
                data[pos]+=v;
                data[(pos+Rate/8)%data.Length]+=.146f*v;
                data[(pos+Rate/3)%data.Length]+=.087f*v;
            }
        }
        return Record(data);
    }
}

internal partial class Playfield
{
    Player[]? choristers;
    bool startedSilent;
    void ChorusPlay()
    {
        theatre=new(":memory:");show=new Realm(theatre);show.SeedProvince();
        Singing=Options.Has("--sing");
        startedSilent=Config.SilentChoir;
        if(Singing)Lens.Size=17.87f;
        choristers=new Player[4];
        V[] positions=[new(-4.3f,-1.7f),new(-8.1f,1.64f),new(-11.25f,-2.46f),new(-4.8f,2.4f)];
        for(int i=0;i<4;i++)
        {
            var kind=new[]{Kind.Sera,Kind.Kael,Kind.Liora,Kind.Iven}[i];
            var p=show.Enter(Guid.NewGuid().ToString("N"),kind+(Singing && i!=1?" Bot":""),kind);
            p.Body.At=p.Body.Prev=positions[i];
            p.Body.Face=Battle.Normal(new V(-7.09f,1)-p.Body.At,V.UnitY);
            p.Data.WorldSkills=7;p.Data.Experience=720;p.Data.Learned=63;p.Body.Build=p.Data.Build=Loadout.Template(0);
            choristers[i]=p;
        }
        subject=choristers[1];Sim=show.Sim;Hero=subject.Body;Hero.Hp=137;Hero.Contact=-186;
        if(Options.Has("--mill-view"))Lens.Size=13.75f;
        Land=new Landscape(this);Demo=true;
        reelFrame=Wire.Inspect(show,subject);Land.Visit(Hero.At,0);Present(true);
    }
    void EveningSong()
    {
        var scene=show!;
        var band=choristers!;
        var offer=scene.Offers.FirstOrDefault(o=>o.Kind==Service.Chorus);
        if(Singing){Rehearse(offer);return;}
        void Do(int i,Verb v,int idx=0)=>scene.Submit(band[i],new(new(default,band[i].Body.At+band[i].Body.Face,Number:Clock),
            new(v,offer?.Id??0,idx,band[i].Body.At+band[i].Body.Face)));
        switch(Clock)
        {
            case 181:Do(1,Verb.Emote,(int)Gesture.Sit);break;
            case 37:Do(0,Verb.Service,1);break;
            case 165:Do(2,Verb.Inspect);break;
            case 200:Do(2,Verb.Accept,1);break;
            case 308:Do(3,Verb.Emote,(int)Gesture.Wave);break;
            case 357:Do(3,Verb.Inspect);break;
            case 389:Do(3,Verb.Accept,2);break;
            case 786:Do(2,Verb.Voices,-2);break;
            case 865:Config.SilentChoir=true;break;
            case 945:Config.SilentChoir=startedSilent;break;
        }
        scene.Step();
        reelFrame=Wire.Inspect(scene,subject!);
        Land!.Visit(Hero.At,Time);Present(false);
        if(Clock is 42 or 108 or 202 or 340 or 508 or 820 or 900 or 1015)
        {
            int voices=regionMusic?.Polyphony??-1;
            GD.Print($"CHOR t={Time} LP={Hero.Hp} sitzend={subject!.Gesture} Rest={Realm.RestTime(Hero,subject.Gesture==Gesture.Sit,Time)/60f:0.0}s Stimmen={voices} stumm={Config.SilentChoir} Beat={band[2].Beat} still={band[1].Part}");
            int target=Clock switch {42 or 108 or 900=>0,202=>1,508=>3,_=>2};
            if(Config.SilentChoir || Muted || Config.Music<=0)target=0;
            if(voices>=0 && voices!=target)GD.PushError($"Klangfehler bei {Time}   ·   Erwartet {target}");
            if(Clock==202 && (subject.Gesture!=Gesture.Sit || subject.Part!=-1))GD.PushError("Stille Rast fehlt");
            Snap("chor-"+Clock);
        }
        if(Clock==Options.Number("--length",1062))CloseGame();
    }
}
