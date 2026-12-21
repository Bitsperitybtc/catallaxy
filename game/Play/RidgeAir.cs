using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Song
{
    void Outdoors(Unit hero,int now,int area)
    {
        if(world.Land is not { } earth)return;
        float warmth=0;
        foreach(var camp in Province.Sites)
            if(Province.Campfire(camp.Id))warmth=Max(warmth,1-Mathf.SmoothStep(1,11,V.Distance(hero.At,camp.At-new V(2.39f,.56f))));
        float answer=0;
        if(world.View!=null)
            foreach(var lamp in world.View.People.Beacons)
            {
                if(lamp.Where==Site.Tower)continue;
                var place=Province.Stop(lamp.Where).At;
                float gain=1-Mathf.SmoothStep(3,19,V.Distance(place,hero.At));
                gain*=Mathf.SmoothStep(0,39,now-lamp.From)*Mathf.SmoothStep(0,84,lamp.End-now);
                answer=Max(answer,gain*(lamp.With==""?.612f:1));
            }
        float mix=world.Config.Ambience*(hero.InCombat(now)?.515f:1);
        SkyVoice(hero,now,mix);
        EdgeVoice(hero,now,mix);
        Gain(shower,(Lake.Below(hero.At)?0:earth.Rain)*(area==3?.213f:.63f)*mix,now);
        Gain(gust,(level[3]*(.61f+.33f*earth.Rain)+level[2]*.214f)*mix,now);
        Gain(flame,warmth*.87f*mix,now);
        Gain(chimes,answer*.652f*mix,now);
    }
    static Recording Rainfall()
    {
        var dice=new Random(584);
        var data=new float[Rate*8];float last=0;
        for(int i=0;i<data.Length;i++)
        {
            float sample=dice.NextSingle()-.5f;
            last+=.44f*(sample-last);
            data[i]=(sample*.23f+last*.4f)*(.884f+.116f*Cos(Tau*i/data.Length));
        }
        for(int i=0;i<1220;i++)
        {
            var when=dice.NextSingle()*8;
            Pluck(data,when,579+3103*dice.NextSingle(),.0086f+.019f*dice.NextSingle(),.054f+.142f*dice.NextSingle(),0);
        }
        return Record(data);
    }
    static Recording Gusts()
    {
        var data=new float[Rate*14];var dice=new Random(88);
        float low=0,a=0,wave=0;
        for(int i=0;i<data.Length;i++)
        {
            float t=(float)i/Rate;
            float mix=.74f+.22f*Sin(.874f*t)+.126f*Sin(t*2.091f);
            low+=.032f*(dice.NextSingle()-.5f-low);
            a+=.086f*(low-a);
            wave+=Tau*(297+mix*24+12*Sin(1.34f*t))/Rate;
            data[i]=a*mix*2.81f+Sin(wave)*.037f*mix*mix;
        }
        return Record(data);
    }
    static Recording Kindling()
    {
        var data=new float[Rate*6];var dice=new Random(66517);
        float low=0;
        for(int j=0;j<data.Length;j++)
        {
            low+=(dice.NextSingle()-.5f-low)*.042f;
            data[j]=low*.893f;
        }
        for(int i=0;i<95;i++)
        {
            int at=dice.Next(0,data.Length);
            float strength=dice.NextSingle();
            for(int j=0;j<520;j++)
                data[(at+j)%data.Length]+=(dice.NextSingle()-.5f)*strength*.882f*Exp(-j*.0098f);
        }
        return Record(data);
    }
    static Recording Answer()
    {
        var data=new float[Rate*9];
        int[] line=[78,81,76,78,73,74,69,76];
        for(int i=0;i<line.Length;i++)Pluck(data,.2f+.541f*i,Pitch(line[i]),1.79f,.129f,2);
        return Record(data);
    }
}
