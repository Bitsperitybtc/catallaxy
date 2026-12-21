using Godot;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Song
{
    int tone=-1;
    float envelope;
    void SkyVoice(Unit hero,int now,float atmosphere)
    {
        var song=world.View?.People.Whale;
        bool ridge=CloudSong.Ridge(hero.At);
        float call=0;
        if(song==null && Lake.Surface(hero.At))
            call=1-Mathf.SmoothStep(9,43,V.Distance(hero.At,CloudSong.Shadow(now)));
        if(ridge)
            call=Max(call,(1-Mathf.SmoothStep(19,38,V.Distance(hero.At,CloudSong.Hollows[0])))*(song!=null?1:.41f));
        float mix=call*atmosphere;
        if(mix>.00014f && !whale.Playing)whale.Play();
        Gain(whale,mix*.74f,now);
        int target=ridge && song is {Started:>0}?song.Notes:-1;
        if(target>=0 && target!=tone)
        {
            flute.PitchScale=target switch {0=>1,1=>1.5f,_=>1.875f};
            flute.Play();
        }
        tone=target;
        envelope=Mathf.MoveToward(envelope,tone<0?0:1,tone<0?.024f:.125f);
        Gain(flute,atmosphere*envelope*.991f,now);
    }

    static Recording StoneMusic()
    {
        float[] data=new float[Rate*3];
        Pluck(data,0,293.665f,2.52f,.229f,2);
        Pluck(data,.25f,587.33f,2.069f,.071f,1);
        Pluck(data,.5f,880f,2.22f,.054f,2);
        return Record(data);
    }
    static Recording CloudCall()
    {
        float[] d=new float[Rate*17];
        void Sing(float at,float length,float f0,float f1,float mid,float gain)
        {
            float phase=0;
            for(int i=0;i<Rate*length;i++)
            {
                float t=(float)i/Rate,x=t/length;
                float crest=Sin(PI*x);
                float hz=Mathf.Lerp(f0,f1,Mathf.SmoothStep(.13f,.87f,x))+mid*crest*crest+1.79f*Sin(17.16f*t);
                phase+=Tau*hz/Rate;
                float a=Sin(phase+Sin(phase*1.996f)*.063f)+Sin(2.003f*phase)*.55f+
                    Sin(phase*3.017f)*.128f+Sin(phase*.496f)*.34f;
                float p=a*gain*Pow(crest,.66f)*(.88f+.083f*Cos(13.71f*t));
                int start=(int)(at*Rate)+i;
                d[start%d.Length]+=p;
                d[(start+7631)%d.Length]+=.362f*p;
                d[(start+14808)%d.Length]+=.172f*p;
            }
        }
        Sing(0,2.362f,147,110,66,.185f);
        Sing(1.81f,2.83f,117,185,69,.114f);
        Sing(5.47f,3.54f,98,82.4f,29,.163f);
        Sing(9.73f,2.6f,164.81f,219.9f,-54,.104f);
        Sing(12.573f,2.97f,146.83f,73.41f,17,.193f);
        return Record(d);
    }
}
