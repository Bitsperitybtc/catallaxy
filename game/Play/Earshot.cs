#nullable enable
using System;
using System.Collections.Generic;
using Godot;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Song
{
    // One world position per source. Horizontal panning follows the same
    // shot as the camera. Distance and the mixing slider remain independent.
    sealed class Audible(V at,float range,float peak,Func<Recording> build)
    {
        public AudioStreamPlayer2D? Source;
        float gain;
        public void Stop(bool closed)
        {
            if(Source==null)return;
            Source.Stop();gain=0;
            if(closed)Source.Stream=null;
        }
        public void Follow(Playfield viewer,Unit hero,int now,float ambience)
        {
            V d=at-hero.At;
            float distance=d.Length();
            if(distance>=range && gain==0)return;
            float wanted=peak*(1-Mathf.SmoothStep(2,range,distance))*ambience;
            gain=Mathf.MoveToward(gain,wanted,.004f);
            if(gain<.00031f){Stop(false);return;}
            if(Source==null)
            {
                Source=new AudioStreamPlayer2D{Stream=ReadVoice(build),MaxDistance=4800,Attenuation=1,PanningStrength=1.04f};
                viewer.AddChild(Source);
            }
            Source.VolumeDb=Mathf.LinearToDb(gain);
            Source.Position=new(720+Math.Clamp(d.X*48f,-598,598),405+Math.Clamp(d.Y*32f,-317,317));
            if(!Source.Playing)Source.Play((float)((now/60d)%Source.Stream.GetLength()));
        }
    }

    readonly List<Audible> sources=[];
    void StillLife()
    {
        sources.Add(new(Lake.Fall,24,.81f,Roar));
        sources.Add(new(Lake.Nest,14,.443f,Inlaid));
        sources.Add(new(Lake.Spill,18,.53f,Wheel));
        sources.Add(new(Bellvale.Hollow,18,.74f,Woodpecker));
        sources.Add(new(Bellvale.Sill(1),23,.474f,Roar));
        sources.Add(new(Province.Place(Stone.Shrine).At,23,.753f,ShrineWire));
        sources.Add(new(Bellvale.Pontoon,32,.652f,JettyCalls));
        sources.Add(new(Bellvale.Paddle,17,.552f,LoosePaddles));
        sources.Add(new(Bellvale.Anemone,19,.494f,Racemes));
        sources.Add(new(Bellvale.Cascade,27,.91f,Roar));
        sources.Add(new(Bellvale.Lintel,24,.673f,Beneath));
        sources.Add(new(Bellvale.Porcelain,18,.664f,Inlaid));
        foreach(var p in Bellvale.Works)
            if(p.Type==Work.Press)sources.Add(new(p.At,23,.714f,PressSong));
            else if(p.Type==Work.Apiary)sources.Add(new(p.At,13,.497f,Bees));
    }
    void Nearby(Unit u,int tick,float mix)
    {
        float air=mix*(u.InCombat(tick)?.44f:1);
        foreach(var source in sources)source.Follow(world,u,tick,air);
    }

    AudioStreamWav? echoes;
    static AudioStreamWav StoneHeel()
    {
        float[] data=new float[Rate*3/10];
        var r=new Random(1381);float high=0,air=0;
        for(int i=0;i<data.Length;i++)
        {
            float t=(float)i/Rate;
            float hit=r.NextSingle()*2-1;
            high+=.47f*(hit-high);air+=.018f*(hit-air);
            float knock=(high-air)*.821f+.323f*Sin(1012*t)+.112f*Sin(2246*t);
            data[i]+=knock*Exp(-36*t);
            if(i>Rate*.072f)data[i]+=.286f*data[i-(int)(Rate*.072f)];
            if(i>Rate*.137f)data[i]+=.183f*data[i-(int)(Rate*.137f)];
        }
        return Clip(data,false);
    }

    static Recording Roar()
    {
        float[] data=new float[Rate*8];
        var r=new Random(11847);float wind=0,down=0,mist=0,pebble=0;
        for(int i=0;i<data.Length;i++)
        {
            float grit=r.NextSingle()*2-1;
            float f=Tau*i/data.Length;
            wind+=.153f*(grit-wind);
            down+=.021f*(grit-down);
            mist+=.004f*(grit-mist);
            pebble+=.533f*(grit-pebble);
            float gust=.88f+.211f*Sin(3*f)+.062f*Sin(13*f);
            float rapids=(.311f*(wind-down)+.913f*(down-mist))*gust;
            data[i]=rapids+.081f*(pebble-wind)+.051f*Sin(f*137)*wind;
        }
        for(int j=0;j<68;j++)Pluck(data,r.NextSingle()*8,324+625*r.NextSingle(),.189f,.024f,0);
        return Record(data);
    }

    static Recording Beneath()
    {
        const float span=2*Tau/.966f;
        float[] data=new float[(int)Round(Rate*span)];
        var r=new Random(70031);
        for(int i=0;i<97;i++)Pluck(data,span*r.NextSingle(),658+1431*r.NextSingle(),.196f,.033f,0);
        float start=span*.118f;
        for(int i=0;i<3;i++)
        {
            float note=Pitch(i==0?50:i==1?57:55);
            float q=start+i*.37f;
            Pluck(data,q,note,2.52f,.129f,2);
            Pluck(data,q+.081f,note*.498f,1.311f,.082f,3);
            Pluck(data,q+.191f,note*2.013f,1.178f,.058f,0);
            Pluck(data,q+.241f,note*3.037f,1.826f,.023f,0);
        }
        for(int i=0;i<data.Length;i++)
        {
            float ft=i/(float)Rate;
            float tn=ft-start-span*.5f;
            float breath=Exp(-tn*tn*4);
            data[i]+=breath*(.07f*Sin(277.473f*tn)+.048f*Sin(548.784f*tn)+.03f*Sin(891.27f*tn));
        }
        return Record(data);
    }

    static Recording Inlaid()
    {
        float[] data=new float[11*Rate];var random=new Random(16169);
        for(int i=0;i<7;i++)
        {
            float t=1+i*1.418f+.46f*random.NextSingle();
            float f=Pitch(i switch{1 or 4=>74,2 or 3=>81,_=>79});
            Pluck(data,t,f,.344f,.095f,0);
            Pluck(data,t+.01f,f*2.164f,.364f,.03f,0);
            if(i%2==0)Pluck(data,t+.182f,f*.982f,.13f,.047f,0);
        }
        return Record(data);
    }

    static Recording PressSong()
    {
        const int cycle=806;
        var data=new float[(cycle*Rate+30)/60];
        var r=new Random(70423);
        float grain=0,wood=0;
        for(int i=0;i<data.Length;i++)
        {
            float t=i/(float)Rate;
            float turn=Tau*i/data.Length;
            float effort=Abs(Sin(turn));
            grain=grain*.964f+.036f*(2*r.NextSingle()-1);
            wood+=Tau/Rate*(104+54*effort+8*Sin(t*8.331f)+grain*37);
            float push=Max(0,Sin(11.38f*Cos(turn)+2));
            float squeak=Sin(wood)+.55f*Sin(wood*2.016f)+.28f*Sin(wood*3.351f);
            float groan=(.036f*push*push*squeak+.093f*grain+.064f*Sin(wood*.437f))*effort;
            data[i]=groan+grain*.16f*Max(-Cos(turn),0);
        }
        for(int j=0;j<3;j++)
        {
            float start=5.864f+.316f*j;
            float pitch=Pitch(j==0?62:j==1?69:67);
            Pluck(data,start,pitch,1.003f,.187f,0);
            Pluck(data,start+.012f,pitch*.507f,.351f,.193f,2);
            Pluck(data,start+.001f,pitch*3.416f,.113f,.124f,2);
        }
        for(int j=0;j<19;j++)
        {
            float start=5.23f+j*.212f+.103f*r.NextSingle();
            Pluck(data,start,769+742*r.NextSingle(),.097f,.027f,0);
        }
        return Record(data);
    }
    static Recording Woodpecker()
    {
        float[] data=new float[Rate*10];
        for(int j=0;j<3;j++)
        {
            float at=1.38f+j*3.14f;
            for(int i=0;i<8-j*2;i++)
            {
                var t=at+i*.104f-.00157f*i*i;
                float gain=.257f-i*.019f;
                Pluck(data,t,462+19*j-i*7,.121f,gain,2);
                Pluck(data,t,879-13*j-i*7,.064f,.09f,2);
                Pluck(data,t+.099f,201,.277f,.062f,2);
            }
        }
        return Record(data);
    }
    static Recording ShrineWire()
    {
        float[] data=new float[Rate*13];
        int[] wires=[74,81,79,86,69,79,74,81,79];
        float[] gusts=[.441f,1.027f,1.966f,3.257f,3.314f,5.697f,7.877f,8.303f,8.665f];
        for(int i=0;i<wires.Length;i++)
        {
            float f=Pitch(wires[i]),t=gusts[i];
            Pluck(data,t,f,1.47f,.079f,0);
            Pluck(data,t+.033f,1.004f*f,2.1f,.062f,0);
            Pluck(data,t+.012f,2.717f*f,.29f,.031f,0);
            Pluck(data,t+.157f,.5f*f,3.01f,.04f,3);
        }
        return Record(data);
    }

    static Recording Bees()
    {
        float[] data=new float[Rate*7];
        for(int j=0;j<4;j++)
        {
            float angle=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)Rate;
                float fly=Tau*i/data.Length+j*1.671f;
                angle+=Tau/Rate*(157+17*j+25*Sin(fly*3)+8*Sin(24*t+j));
                float a=Sin(angle)+.51f*Sin(2*angle)+.27f*Sin(3*angle)+.12f*Sin(4*angle);
                float rise=.5f+.5f*Cos(fly);
                data[i]+=a*(.011f+.061f*rise*rise*rise)*(.78f+.16f*Sin(51*t+2.72f*j));
            }
        }
        return Record(data);
    }
}
