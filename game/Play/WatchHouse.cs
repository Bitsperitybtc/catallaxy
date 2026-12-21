using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Joinery
{
    // A cut model of the actual survey. It includes the branches of the
    // river, all four approaches and the twin ruined piers at the gorge.
    void ReliefMap(Vector3 baseP)
    {
        var p=Table(baseP,1.501f,.861f,.634f);
        g.Box(p+P(0,.026f,0),P(1.472f,.049f,.801f),walnut);
        g.Box(p+P(0,.051f,0),P(1.414f,.014f,.749f),parchment);
        var origin=p+P(-.056f,.062f,.034f);
        Vector3 Plan(V pos)=>origin+P(pos.X*.00415f,0,pos.Y*.00327f);
        var outline=Bellvale.Outline.Points;
        for(int i=0;i<outline.Length;i++)
        {
            var a=Plan(outline[i]);var b=Plan(outline[(i+1)%outline.Length]);
            g.Tri(origin,a,b,Tint(Paint("9baf60",.29f),R(.916f,1.031f)),Vector3.Up);
            Line(a,b,.006f,brass,4);
        }
        foreach(var gate in Bellvale.Gates)Line(origin,Plan(2.44f*gate.At),.009f,straw,5);
        var blue=Paint("2c899d",.343f);
        for(int z=-90;z<80;z+=10)
        {
            var f=Bellvale.Bank(z);var e=Bellvale.Bank(z+10);
            Line(Plan(new(f.X,z)),Plan(new(e.X,z+10)),.009f,blue,5);
            Line(Plan(new(f.Z,z)),Plan(new(e.Z,z+10)),.009f,blue,5);
        }
        for(int i=0;i<8;i++)
        {
            var a=Plan(Bellvale.Corners[i]);
            var b=Plan(Bellvale.Corners[(i+1)%8]);
            Line(a+P(0,.018f,0),b+P(0,.018f,0),.02f,quartz,4);
            Band(a,.022f,.051f,brick,6);
            g.Pole(a+P(0,.052f,0),a+P(0,.083f,0),.029f,.002f,i%2==0?blueTile:brickred,6);
        }
        Band(origin,.047f,.082f,shell,8);
        g.Pole(origin+P(0,.081f,0),origin+P(0,.161f,0),.058f,.003f,blueTile,8);
        Nail(origin+P(0,.172f,0),.017f,brass);
        for(int i=-3;i<=3;i++)
        {
            var q=Plan(new(i*18,-71f+R(-6,6)));
            float height=R(.051f,.115f);
            g.Pole(q,q+P(0,height,0),.051f,.008f,slate,6);
            g.Pole(q+P(0,.712f*height,0),q+P(0,height+.019f,0),.028f,0,cream,6);
        }
        foreach(var target in new[]{Bellvale.Press,Bellvale.Mouth,Bellvale.Jetty,Province.Willow})
        {
            var pin=Plan(target);
            Line(pin,pin+P(0,.132f,0),.009f,brass);
            Nail(pin+P(0,.139f,0),.023f,wine);
        }
        foreach(int s in new[]{-1,1})
        {
            float x=.649f*s;
            var a=p+P(x,.081f,-.373f);
            var b=p+P(x,.081f,.323f);
            Line(a,b,.047f,silk,12);
            Line(a,a-P(0,0,.03f),.054f,brass);
            Line(b,b+P(0,0,.045f),.053f,brass);
        }
    }

    void Library(Vector3 at)
    {
        g.Box(at+P(-.166f,.695f,0),P(.071f,1.391f,2.035f),walnut);
        for(int j=-1;j<=1;j++)
        {
            float z=j*.984f;
            g.Box(at+P(0,.741f,z),P(.461f,1.431f,.069f),shaft);
            g.Box(at+P(.235f,.742f,z),P(.027f,1.343f,.047f),pine);
        }
        for(int j=0;j<=4;j++)
        {
            var shelf=at+P(0,.109f+j*.331f,0);
            g.Box(shelf,P(.488f,.067f,2.07f),cedar);
            g.Box(shelf+P(.247f,.026f,0),P(.027f,.022f,2.075f),oak);
            if(j==4)break;
            float z=-.942f;
            for(int i=0;z<.91f;i++)
            {
                float w=R(.059f,.097f),h=R(.166f,.257f);
                if(z+w>.946f)break;
                if(z<.062f && z+w>-.053f)z=.06f;
                var b=shelf+P(.041f,.035f+h*.5f,z+.5f*w);
                var tone=((i+3*j)%7) switch{0=>wine,1=>fern,2=>brickred,3=>turquoise,4=>slate,5=>crest,_=>lintel};
                g.Box(b,P(.283f,h,w-.006f),Tint(tone,R(.747f,1.12f)));
                g.Box(b+P(.027f,h*.5f+.003f,0),P(.211f,.009f,w*.794f),cream);
                foreach(var t in new[]{-.29f,.22f})
                    g.Box(b+P(.142f,t*h,0),P(.008f,.016f,w-.009f),brass);
                z+=w;
            }
        }
        foreach(int s in new[]{-1,1})
        {
            var q=at+P(.017f,1.502f,.842f*s);
            Band(q,.104f,.081f,walnut);
            Band(q+P(0,.079f,0),.117f,.029f,brass);
            Nail(q+P(0,.208f,0),.119f,brass);
        }
    }
    void Cabinet(Vector3 at)
    {
        var a=at+P(0,0,-.061f);
        g.Box(a+P(0,.763f,0),P(.707f,1.492f,.438f),walnut);
        foreach(float h in new[]{.114f,.936f,1.603f})
        {
            g.Box(a+P(0,h,0),P(.884f,.126f,.674f),cedar);
            g.Box(a+P(0,h+.047f,0),P(.903f,.037f,.701f),oak);
        }
        g.Box(a+P(0,.541f,.226f),P(.551f,.744f,.07f),black);
        foreach(int s in new[]{-1,1})
        {
            var q=a+P(s*.316f,.152f,.257f);
            Band(q,.071f,1.441f,oak,8);
            for(int j=0;j<4;j++)Band(q+P(0,.419f*j,0),.078f,.059f,brass,8);
            float drop=s>0?.451f:.536f;
            Line(q+P(-s*.104f,.767f,0),q+P(-s*.104f,drop,0),.011f,brass);
            Band(q+P(-s*.104f,drop-.128f,0),.041f,.137f,straw,7);
        }
        Band(a+P(0,1.671f,0),.156f,.068f,shaft,8);
        Nail(a+P(0,1.764f,0),.107f,brass);
        var top=a+P(0,1.274f,.26f);
        Line(top,top+P(0,0,.053f),.331f,walnut,24);
    }
    internal void SwingingBob()
    {
        Line(P(0,0,0),P(0,-.54f,0),.013f,brass);
        var a=P(0,-.521f,.01f);
        Line(a,a+P(0,0,.037f),.108f,brass,12);
        Line(a+P(0,0,.043f),a+P(0,0,.054f),.087f,blueTile,12);
        Nail(a+P(0,0,.072f),.045f,straw);
    }
    internal void SmallClock()=>RoseLight(P(0,clockY,0),.594f);
}
