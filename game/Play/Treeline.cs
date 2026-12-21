using Godot;
using System;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Song
{
    AudioStreamPlayer? rustle,fold;
    void EdgeVoice(Unit hero,int now,float mix)
    {
        float d=V.Distance(hero.At,Windshift.Den);
        int age=Windshift.Age(now);
        if(d>32 || age<76 || age>287)
        {
            if(rustle?.Playing==true)rustle.Stop();
            if(fold?.Playing==true)fold.Stop();
            return;
        }
        bool quiet=false;
        foreach(var animal in world.Sim.Actors)
            if(animal.At.X is >541 and <559 && Windshift.Quiet(animal,now) && !animal.Hidden){quiet=true;break;}
        rustle??=Voice(Bracken());
        fold??=Voice(Pleats());
        Gain(rustle,.68f*mix*(1-Mathf.SmoothStep(4,29,d)),age-76);
        Gain(fold,quiet?.942f*mix*(1-Mathf.SmoothStep(3,14,d)):0,age-76);
    }

    // A broad gust drives tiny irregular flutters in the dry fern fronds.
    static AudioStreamWav Bracken()
    {
        var dice=new Random(416);
        float[] data=new float[Rate*4];
        float low=0,high=0,drift=0;
        for(int i=0;i<data.Length;i++)
        {
            float t=(float)i/Rate;
            float n=dice.NextSingle()-.5f;
            low+=(n-low)*.041f;
            high+=(n-high)*.347f;
            drift+=Tau/Rate*(208+48*Sin(1.34f*t)+7*Sin(11*t));
            float gust=Mathf.SmoothStep(.01f,.85f,t)*(1-Mathf.SmoothStep(1.49f,3.52f,t));
            float body=(1+.239f*Sin(t*12)+.164f*Sin(t*7.31f))*gust;
            data[i]=(low*2.35f+.242f*(high-low)+Sin(drift)*.021f*gust)*body;
        }
        for(int j=0;j<147;j++)
        {
            int k=(int)((.41f+1.93f*dice.NextSingle())*Rate);
            float strength=dice.NextSingle()*.37f;
            for(int i=0;i<992;i++)data[k+i]+=(dice.NextSingle()-.5f)*strength*Exp(-i*.0041f);
        }
        return Clip(data);
    }
    static AudioStreamWav Pleats()
    {
        var dice=new Random(81);
        float[] data=new float[Rate*4];
        foreach((float at,float h,float volume) in new[]{(.897f,518f,.37f),(.984f,355f,.287f),(2.09f,468f,.35f),(2.21f,836f,.153f)})
        {
            int start=(int)(at*Rate);float wave=0;
            for(int i=0;i<Rate/3;i++)
            {
                float t=(float)i/Rate;
                wave+=Tau*(h+.69f*h*Exp(-t*48))/Rate;
                float rattle=(dice.NextSingle()-.5f)*.71f*Exp(-t*66);
                data[start+i]+=(Sin(wave)+.443f*Sin(1.51f*wave)+rattle)*volume*
                    Mathf.SmoothStep(0,.004f,t)*Exp(-t*23);
            }
        }
        return Clip(data);
    }
}

internal partial class Overlay
{
    void AutumnLeaves(float danger)
    {
        int age=Windshift.Age(Now);
        if(age<76 || age>315 || V.DistanceSquared(Me.At,Windshift.Den)>39*39)return;
        float direction=Windshift.Direction(Now);
        float gust=Windshift.Gust(Now);
        for(int i=0;i<44;i++)
        {
            float seed=i*9.382f;
            float t=(age-76-(i*11%54))/(143f+i%9*7);
            if(t is <=0 or >=1)continue;
            float arc=Sin(PI*t);
            float angle=seed+t*13.4f;
            float x=direction*(-9+18*t+i*13%9-4);
            float z=-4.2f+1.37f*(i%9)+.79f*Sin(angle)+.35f*Cos(angle*.364f);
            float y=arc*(.54f+gust*.787f+Cos(angle)*.293f+(i%6)*.426f);
            var point=Point(Windshift.Den+new V(x,z),y);
            var edge=Vector2.Right.Rotated(.41f*Cos(angle)+.691f*Sin(angle*.33f))*
                Game.Zoom*(.072f+.026f*(i%4))*arc;
            var rib=edge.Orthogonal()*(.56f*Sin(1.65f*angle));
            if(rib.LengthSquared()<.068f || edge.LengthSquared()<.67f)continue;
            var color=(i%3) switch {0=>new Color("d98c3f"),1=>new Color("fbd461"),_=>new Color("bacc45")};
            DrawColoredPolygon([point-edge,point+rib,point+edge],Fade(color,danger*.923f));
            DrawColoredPolygon([point-edge,point-rib,point+edge],Fade(color.Darkened(.29f),danger*.914f));
        }
    }
}
