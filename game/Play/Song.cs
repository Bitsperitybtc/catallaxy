using Godot;
using System;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// Original short scores. A bar on this 90-BPM clock is 160 simulation ticks.
// The accompaniment, wildlife and water have separate volume envelopes.
internal sealed partial class Song
{
    const int Rate=22050;
    readonly Playfield world;
    readonly AudioStreamPlayer[] beds=new AudioStreamPlayer[6], tunes=new AudioStreamPlayer[6];
    readonly AudioStreamPlayer stream,mill,step,shower,gust,flame,chimes,whale,flute;
    readonly AudioStreamWav boots,soil;
    readonly float[] level=new float[6];
    float pace;
    V old;

    public Song(Playfield game)
    {
        world=game;
        var music=Library;
        for(int i=0;i<6;i++)
        {
            beds[i]=Voice(music.Winds[i].Stream());tunes[i]=Voice(music.Themes[i].Stream());
        }
        world.meter?.Load("musik");
        stream=Voice(ReadVoice(River));mill=Voice(ReadVoice(Wheel));
        shower=Voice(ReadVoice(Rainfall));gust=Voice(ReadVoice(Gusts));flame=Voice(ReadVoice(Kindling));chimes=Voice(ReadVoice(Answer));
        whale=Voice(ReadVoice(CloudCall));flute=Voice(ReadVoice(StoneMusic));
        for(int i=0;i<3;i++)choir[i]=Voice(music.Airs[i].Stream());
        step=new AudioStreamPlayer();world.AddChild(step);
        boots=Heel(true);soil=Heel(false);
        old=world.Hero.At;
        StillLife();
        world.meter?.Load("atmosphaere");
    }
    AudioStreamPlayer Voice(AudioStreamWav wav)
    {
        var player=new AudioStreamPlayer{Stream=wav,VolumeDb=-80};
        world.AddChild(player);return player;
    }
    static void Gain(AudioStreamPlayer p,float volume,int time)
    {
        if(volume<.00014f){if(p.Playing)p.Stop();return;}
        p.VolumeDb=Mathf.LinearToDb(volume);
        if(!p.Playing)p.Play((float)((time/60.0)%p.Stream.GetLength()));
    }
    public void Stop()
    {
        CloseWater(true);
        foreach(var source in sources)source.Stop(true);
        rustle?.Stop();fold?.Stop();
        foreach(var chime in copper)if(chime!=null){chime.Stop();chime.Stream=null;}
        foreach(var voice in choir){voice.Stop();voice.Stream=null;}
        foreach(var voice in tunes){voice.Stop();voice.Stream=null;}
        foreach(var voice in beds){voice.Stop();voice.Stream=null;}
        foreach(var voice in new[]{stream,mill,step,shower,gust,flame,chimes,whale,flute}){voice.Stop();voice.Stream=null;}
    }

    public void Visit(Unit hero,int now)
    {
        if(world.Muted)
        {
            CloseWater(false);
            foreach(var source in sources)source.Stop(false);
            rustle?.Stop();fold?.Stop();
            foreach(var chime in copper)chime?.Stop();
            foreach(var voice in choir)if(voice.Playing)voice.Stop();
            foreach(var voice in tunes)if(voice.Playing)voice.Stop();
            foreach(var voice in beds)if(voice.Playing)voice.Stop();
            stream.Stop();mill.Stop();shower.Stop();gust.Stop();flame.Stop();chimes.Stop();step.Stop();whale.Stop();flute.Stop();return;
        }
        var c=world.Config;
        Nearby(hero,now,c.Ambience);
        HearWater(hero,now);
        int area=(int)Province.Zone(hero.At);
        float alert=(hero.InCombat(now)?.56f:1)*Voices(hero,now);
        float avoid=hero.Action.Slot==Slot.R?.59f:1;
        for(int i=0;i<level.Length;i++)
        {
            level[i]=Mathf.MoveToward(level[i],area==i?1:0,.009f);
            Gain(tunes[i],.44f*c.Music*level[i]*alert*avoid,now);
            Gain(beds[i],.54f*c.Ambience*level[i]*avoid,now);
        }
        float dist=Min(Bellvale.StreamEdge(hero.At),Bellvale.Pond(hero.At))+1.68f;
        if(area==2)dist=Min(dist,Abs(hero.At.X-Province.Ravine(hero.At.Y))*.51f);
        if(area is 1 or 3)dist=Min(dist,3+Min(Abs(hero.At.X-129),Abs(hero.At.X-804))*.613f);
        float near=Lake.Surface(hero.At)?1-Mathf.SmoothStep(1,13,dist):0;
        if(area==(int)Region.Foundry && hero.At.X< -6)near=1-Mathf.SmoothStep(1,6,Abs(hero.At.Y-Foundry.Canal(hero.At.X)));
        if(hero.At.Y>300)near=1-Mathf.SmoothStep(4,17,Abs(hero.At.X-Citadel.Water));
        Gain(stream,near*c.Ambience*.53f,now);
        V wheel=hero.At.Y>300?Citadel.Origin(hero.At)+Citadel.Hidden:Province.Mill;
        Gain(mill,(1-Mathf.SmoothStep(1,18,V.Distance(wheel,hero.At)))*c.Ambience*.63f,now);
        Belfry(hero,now,c.Ambience);
        Outdoors(hero,now,area);
        float delta=V.Distance(old,hero.At);old=hero.At;
        if(!hero.Action.Ready || !hero.Alive || delta>1)return;
        pace+=delta;
        if(pace>1.91f)
        {
            pace%=1.91f;
            bool hard=Lake.Below(hero.At) || hero.At.Y< -31 && hero.At.Y> -118 && Bellvale.Part(hero.At)==Ward.Source;
            step.Stream=hard?(echoes??=StoneHeel()):dist<2.8f || area is 0 or 4?boots:soil;
            step.PitchScale=.94f+.12f*Sin(now*1.77f);
            step.VolumeDb=Mathf.LinearToDb(Max(.0001f,c.Ambience*.169f));
            step.Play();
        }
    }

    static AudioStreamWav Clip(float[] data,bool loop=true)=>Record(data,loop).Stream();
    static Recording Record(float[] data,bool loop=true)
    {
        int n=data.Length;
        byte[] raw=new byte[2*n];
        for(int i=0;i<n;i++)
        {
            float volume=Min(1,Min(i,n-i)/128f);
            short value=(short)(Math.Clamp(data[i],-.97f,.97f)*volume*32760);
            raw[2*i]=(byte)value;raw[2*i+1]=(byte)(value>>8);
        }
        return new(raw,loop);
    }

    static void Pluck(float[] data,float when,float hz,float length,float level,int voice)
    {
        int begin=(int)(when*Rate);
        float phase=0;
        for(int j=0;j<(int)(length*Rate);j++)
        {
            float t=(float)j/Rate,x=t/length;
            phase+=Tau*hz/Rate*(1+(voice==1?.0045f*Sin(31*t):0));
            float sound=voice switch {
                1=>Sin(phase)+.16f*Sin(2*phase)+.119f*Sin(phase*3.013f),
                2=>Sin(phase)+.56f*Sin(phase*2.013f)+.292f*Sin(phase*3.826f),
                3=>Sin(phase)*.72f+Sin(phase*1.001f)*.38f+.25f*Sin(phase*2.003f),
                _=>Sin(phase)+.42f*Sin(2*phase)*Exp(-t*7)+.185f*Sin(3*phase+.3f)*Exp(-t*3)
            };
            float env=voice is 1 or 3?Min(1,t*9)*Min(1,3*(1-x)):Min(1,t*133)*Exp(-4.84f*x);
            data[(begin+j)%data.Length]+=level*sound*env;
        }
    }
    static float Pitch(int note)=>440*Pow(2,(note-69)/12f);
    static Recording Hymn(int zone)
    {
        const float beat=2f/3;
        float[] data=new float[Rate*32]; // twelve 4/4 bars
        int[] root=zone switch {
            0=>[50,45,47,43,50,45,43,45,47,43,45,50],
            1=>[55,50,52,48,55,50,48,52,55,52,48,55],
            2=>[45,41,43,40,45,43,48,40,41,38,40,45],
            3=>[47,43,50,45,47,45,42,38,40,43,45,47],
            4=>[38,39,34,36,38,34,36,37,38,41,39,38],
            _=>[45,50,41,43,45,43,41,40,41,43,45,45]
        };
        int[] song=zone switch {
            0=>[74,76,78,81,83,81,76,73,71,74,78,76,71,69,67,69],
            1=>[79,86,83,81,79,74,76,78,79,83,81,79,76,74,72,76],
            2=>[69,72,71,76,77,76,74,72,67,71,74,72,68,71,74,76],
            3=>[71,78,83,81,79,76,74,71,69,74,78,81,76,74,73,69],
            4=>[62,65,69,70,67,63,62,60,58,65,62,58,60,67,63,62],
            _=>[69,76,81,83,81,77,74,77,72,77,81,84,83,79,74,71]
        };
        for(int bar=0;bar<12;bar++)
        {
            int bass=root[bar];
            float t=4*bar*beat;
            bool rest=bar is 4 or 5 or 11;
            Pluck(data,t,Pitch(bass-12),beat*4.4f,zone>=4?.108f:.083f,3);
            if(rest)continue;
            Pluck(data,t,Pitch(bass+7),beat*3.94f,.035f,3);
            for(int j=0;j<4;j++)
            {
                if((j+bar)%5==3 || (zone==3 && j==3))continue;
                int a=(bar*4+j)%16;
                bool down=j==0;
                float shift=j==2&&bar%2==0?.5f:0;
                if(bar<4 || bar is 8 or 10)
                    Pluck(data,t+beat*(j-shift),Pitch(song[a]),beat*(down?1.86f:.93f),down?.129f:.081f,
                        zone switch {1 or 3=>1,2 or 4=>2,_=>0});
                if(zone!=3 || j%2==0)
                    Pluck(data,t+beat*j+.31f,Pitch(bass+(j%2==0?12:19)),beat*1.51f,.076f,0);
            }
            if(zone==5 || zone==4)
            for(int j=0;j<8;j++)
            {
                if(j%2==1 && bar<6)continue;
                int pos=(int)((t+j*beat/2)*Rate);
                for(int i=0;i<Rate/4;i++)
                {
                    float d=i/(float)Rate;
                    data[(pos+i)%data.Length]+=.214f*Sin(Tau*(115*d-165*d*d))*Exp(-21*d);
                }
            }
        }
        return Record(data);
    }
    static Recording Breeze(int index)
    {
        var r=new Random(3812+index);
        float[] bed=new float[Rate*12];
        float low=0;
        for(int i=0;i<bed.Length;i++)
        {
            float t=(float)i/Rate;
            float q=.019f+.028f*index;
            low+=(r.NextSingle()*2-1-low)*.032f;
            bed[i]=low*(.387f+q+.249f*Sin(t*2.1f));
            if(index==4)bed[i]+=.077f*Sin(288*t+1.93f*Sin(t*3));
        }
        if(index<3)
        for(int j=0;j<9;j++)
        {
            float pitch=(index==2?673:1284)+r.Next(440);
            int k=r.Next(Rate*11);
            for(int i=0;i<Rate/4;i++)
            {
                float t=(float)i/Rate;
                bed[k+i]+=.059f*Sin(Tau*t*(pitch+1400*t+43*Sin(71*t)))*Sin(PI*4*t);
            }
        }
        if(index==0)
        {
            for(int j=0;j<9;j++)Pluck(bed,1.3f+j*.225f+r.NextSingle()*.23f,Pitch(new[]{86,93,97,90,100}[j%5]),1.62f,.063f,2);
            Pluck(bed,7.44f,293.66f,4,.178f,2);
        }
        if(index==5)Pluck(bed,1,147,4,.217f,2);
        return Record(bed);
    }
    static Recording River()
    {
        var r=new Random(479);float[] data=new float[Rate*6];float low=0,slow=0;
        for(int j=0;j<data.Length;j++)
        {
            float d=r.NextSingle()-.5f;
            low+=.269f*(d-low);slow+=.027f*(low-slow);
            data[j]=(low-slow)*(.379f+.087f*Sin(3f*j/Rate));
        }
        for(int i=0;i<177;i++)
            Pluck(data,r.NextSingle()*6,460+r.Next(1633),.119f,.023f,0);
        return Record(data);
    }
    static Recording Wheel()
    {
        float[] data=new float[Rate*6];
        for(int j=0;j<8;j++)
        {
            Pluck(data,j*.75f,113+(j*13%9),.61f,.191f,0);
            Pluck(data,j*.75f+.083f,222,.291f,.084f,2);
        }
        return Record(data);
    }
    static AudioStreamWav Heel(bool boots)
    {
        float[] data=new float[Rate/5];
        var r=new Random(218);float wind=0;
        for(int j=0;j<data.Length;j++)
        {
            float t=(float)j/data.Length;
            wind+=(r.NextSingle()*2-1-wind)*(boots?.35f:.23f);
            data[j]=(.85f*wind+Sin(t*(boots?196:141))*.34f)*Exp(-8*t);
        }
        return Clip(data,false);
    }
}
