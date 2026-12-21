using System;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;
internal sealed partial class Joinery
{
    // At arm's length the gap in the flume should be obvious. Under the
    // broken span the waterline in the model climbs on the far side.
    void Diorama(Vector3 p,float w,float d)
    {
        var top=Table(p,w,d,.469f);
        g.Box(top,P(w-.047f,.102f,d-.067f),walnut);
        g.Box(top+P(0,.064f,0),P(w-.122f,.045f,d-.113f),fern);
        var lane=top+P(.166f,.104f,.014f);
        g.Box(lane,P(.516f,.041f,d-.09f),turquoise);
        for(int i=0;i<14;i++)
        {
            var a=lane+P(R(-.194f,.157f),.029f,R(-.516f,.529f));
            Line(a,a+P(.054f,0,0),.005f,silk);
        }
        foreach(int s in new[]{-1,1})
        {
            var x=s<0?-.522f:.584f;
            for(int j=0;j<7;j++)
            {
                var origin=top+P(x+R(-.119f,.112f),.089f,j*.142f-.41f);
                var color=Tint(j%2==0?slate:brick,R(.873f,1.22f));
                g.Ball(origin,P(R(.135f,.211f),j<4?.119f:.075f,.172f),color,6,3);
                if(j%2==0)
                {
                    Band(origin,.02f,.171f,shaft,5);
                    g.Pole(origin+P(0,.177f,0),origin+P(0,.346f+.063f*Sin(j),0),.089f,.001f,fern,7);
                }
            }
        }
        var a0=top+P(-.739f,.129f,-.176f);
        for(int i=0;i<5;i++)
        {
            var bay=a0+P(.359f*i,0,0);
            float h=i>2?.324f:.476f;
            for(int j=0;j<5;j++)
                g.Box(bay+P(0,h*(j+.5f)*.2f,0),P(.116f,h*.192f,.232f),j==0?brick:j==3?lintel:sandrock);
            g.Box(bay+P(0,h,0),P(.149f,.064f,.252f),brick);
            if(i==2 || i==4)continue;
            var arc=bay+P(.1795f,h,.123f);
            Arch(arc,.121f,.046f,quartz,11);
            Arch(arc-P(0,0,.181f),.121f,.046f,quartz,11);
            var ridge=arc+P(0,.193f,-.112f);
            g.Box(ridge,P(.377f,.071f,.207f),sandrock);
            g.Box(ridge+P(0,.034f,0),P(.363f,.038f,.151f),skyBlue);
            foreach(int s in new[]{-1,1})
                g.Box(ridge+P(0,.063f,s*.093f),P(.376f,.066f,.047f),quartz);
        }
        for(int i=0;i<6;i++)
        {
            float u=i/5f;
            var bead=a0+P(.725f+.348f*u,.736f-.167f*u+.109f*Sin(PI*u),0);
            Nail(bead,.027f,i%2==0?skyBlue:honey);
        }
        var winch=top+P(-.634f,.149f,.394f);
        var end=winch+P(0,.472f,0);
        Line(winch,end,.029f,walnut,6);
        Line(end,end+P(.198f,.02f,0),.023f,oak);
        Line(end+P(.174f,0,0),end+P(.174f,-.172f,0),.011f,brass);
        g.Pole(end+P(.174f,-.149f,0),end+P(.174f,-.287f,0),.042f,.094f,brass,9);
        Nail(end+P(.174f,-.31f,0),.031f,lintel);
    }

    void Floodmarks(Vector3 a)
    {
        g.Box(a+P(0,.936f,0),P(1.034f,1.83f,.172f),walnut);
        for(int i=-1;i<=1;i++)
        {
            var p=a+P(i*.302f,0,.091f);
            int k=i==1?1:i==-1?2:0;
            g.Box(p+P(0,.936f,0),P(.23f,1.799f,.081f),cream);
            float stage=.793f+k*.316f;
            g.Box(p+P(0,stage*.5f,.044f),P(.166f,stage,.056f),i==0?cobalt:turquoise);
            for(int j=1;j<=20;j++)
            {
                float width=j%5==0?.14f:.059f;
                g.Box(p+P(.088f-width*.5f,.1f+j*.081f,.073f),P(width,j%5==0?.029f:.017f,.012f),j%5==0?wine:walnut);
            }
            var floatP=p+P(0,stage,.106f);
            g.Box(floatP,P(.203f,.067f,.097f),brass);
            Nail(floatP+P(0,.061f,.063f),.036f,cranberry);
        }
        var line=P(-1.301f,1.443f,-1.45f);
        for(int j=-1;j<2;j++)
        {
            g.Box(line+P(0,j*.184f,0),P(1.074f,.031f,.062f),j==0?cobalt:turquoise);
            Nail(line+P(.356f-j*.347f,j*.184f,.057f),.061f,j==0?wine:brass);
        }
    }

    void Callipers(Vector3 a,float w,float d)
    {
        var top=Table(a,w,d,.592f);
        g.Box(top+P(.09f,.022f,.041f),P(.621f,.013f,.486f),parchment,.073f);
        for(int i=-4;i<=4;i++)
            g.Box(top+P(.054f,.034f,i*.043f),P(.517f,.006f,.009f),brick,.077f);
        for(int j=0;j<2;j++)
            Line(top+P(-.213f-.101f*j,.069f,-.251f),top+P(-.211f-.126f*j,.069f,.231f),.036f,silk,9);
        var pin=top+P(.134f,.099f,.219f);
        foreach(int s in new[]{-1,1})
            Line(pin,pin+P(s*.101f,0,-.309f),.017f,brass,5);
        Nail(pin,.049f,oak);
        Jug(top+P(.323f,.022f,-.224f),.071f,.153f,blueTile);
    }
}
