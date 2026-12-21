using System;
using Godot;
using static System.MathF;
namespace Catallaxy.Play;
internal sealed partial class Song
{
    static Recording JettyCalls()
    {
        float[] data=new float[Rate*19];
        var r=new Random(155421);float gust=0,sea=0;
        for(int i=0;i<data.Length;i++)
        {
            float t=Tau*i/data.Length;
            float reed=r.NextSingle()*2-1;
            gust+=(reed-gust)*.124f;sea+=(reed-sea)*.032f;
            float surf=Max(0,Sin(8*t+.43f*Sin(t*3)));
            data[i]=(gust-sea)*(.109f+.178f*surf)+sea*(.271f+.392f*surf*surf);
        }
        // Split harmonics with a steep final bend in the harbour calls.
        void Cry(float when,float f,float len,float gain)
        {
            float ph=0;
            for(int i=0;i<len*Rate;i++)
            {
                float t=i/(len*Rate);
                float rise=.473f*Min(1,t*6)-.511f*t*t;
                ph+=Tau/Rate*f*(.78f+rise+.027f*Sin(t*36.46f)+.011f*r.NextSingle());
                float w=Sin(ph)+.39f*Sin(ph*2.013f)+.167f*Sin(ph*3.13f);
                data[(int)(when*Rate)+i]+=gain*Min(1,t*15)*Min(1,(1-t)*4)*w;
            }
        }
        Cry(2.42f,767,.612f,.072f);
        Cry(3.14f,792,.447f,.059f);
        Cry(4.09f,734,.527f,.041f);
        Cry(13.71f,677,.738f,.051f);
        for(int i=0;i<9;i++)
        {
            float t=i*1.942f+r.NextSingle()*.314f;
            Pluck(data,t,116+r.NextSingle()*22,.41f,.105f,0);
            Pluck(data,t+.18f,162,.341f,.084f,2);
        }
        return Record(data);
    }

    static Recording LoosePaddles()
    {
        float[] data=new float[Rate*9];
        var r=new Random(28663);float phase=0,grit=0;
        for(int i=0;i<data.Length;i++)
        {
            float t=Tau*i/data.Length;
            grit+=.094f*((2*r.NextSingle()-1)-grit);
            float tilt=Sin(t*3+.68f*Sin(t));
            float voice=Max(0,tilt);
            phase+=Tau/Rate*(208+46*tilt+37*grit+11*Sin(29*t));
            data[i]=grit*.28f+(.048f*Sin(phase)+.036f*Sin(1.957f*phase))*voice*voice;
        }
        for(int j=0;j<3;j++)
        {
            float when=.831f+j*3;
            Pluck(data,when,91,.487f,.188f,2);
            Pluck(data,when+.23f,122,.24f,.071f,0);
        }
        return Record(data);
    }

    static Recording Racemes()
    {
        float[] data=new float[Rate*14];
        int[] scale=[86,93,91,79,81,76,83,91];
        for(int i=0;i<scale.Length;i++)
        {
            float hz=Pitch(scale[i]);
            float start=.319f+(i<3?i*.372f:2.13f+1.489f*(i-3));
            Pluck(data,start,hz,1.34f,.077f,0);
            Pluck(data,start+.014f,hz*2.124f,.841f,.039f,0);
            Pluck(data,start+.141f,hz*.499f,1.54f,.049f,3);
        }
        return Record(data);
    }
}
