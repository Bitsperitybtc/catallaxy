using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;

internal sealed partial class Joinery
{
    static readonly Color ember=Paint("fe592c",.131f),firelit=Paint("ffc44c",.141f),
        china=Paint("e6ddbf",.259f),cobalt=Paint("356498",.355f),cranberry=Paint("ab324a",.249f);
    void Hearth(Vector3 p,bool hot)
    {
        float w=hot?1.091f:1.027f;
        var a=p+P(0,0,hot?.231f:.165f);
        g.Box(a+P(0,.121f,-.187f),P(w,.177f,hot?1.071f:.827f),oldwall);
        g.Box(a+P(0,.196f,-.184f),P(w+.062f,.073f,hot?1.096f:.856f),slate);
        g.Box(a+P(0,.537f,-.223f),P(w-.137f,.653f,.391f),umberShadow);
        g.Box(a+P(0,.391f,-.012f),P(.599f,.346f,.063f),black);
        // Fire box and the radial row of voussoirs above the grate.
        var centre=a+P(0,.483f,.125f);
        for(int i=0;i<13;i++)
        {
            float t=PI*(i+.5f)/13;
            var q=centre+P(.378f*Cos(t),.379f*Sin(t),.014f);
            g.Box(q,P(.22f,.102f,.441f),i==6?quartz:Tint(hot?brickred:sandrock,R(.717f,1.02f)),0,t);
            if(i%2==1)Nail(q+P(0,0,.228f),.024f,brass);
        }
        foreach(int sign in new[]{-1,1})
        {
            for(int j=0;j<3;j++)
                g.Box(a+P(.378f*sign,.211f+j*.094f,.151f),P(.226f,.091f,.434f),j==1?slate:brickred);
            for(int j=0;j<4;j++)
                g.Box(a+P(.37f*sign,.562f+j*.132f,-.049f),P(.264f,.12f,.592f),Tint(hot?shingle:brickred,R(.87f,1.096f)));
            Line(a+P(-.189f,.281f,.326f*sign+.021f),a+P(.153f,.293f,-sign*.257f+.083f),.055f,walnut,8);
        }
        for(int i=0;i<11;i++)
        {
            var q=a+P((i-5)*.045f,.244f,R(.051f,.244f));
            Nail(q,R(.039f,.069f),ember);
            var b=q+P(R(-.036f,.042f),.121f,.04f);
            g.Pole(q,b,.043f,.068f,ember,6);
            g.Pole(b,b+P(.048f,R(.085f,.243f),-.022f),.064f,.001f,i%2==0?ember:firelit,7);
            g.Pole(q+P(0,0,.048f),b+P(-.056f,.008f,.141f),.041f,.003f,firelit,6);
        }
        for(int i=-2;i<=2;i++)
            Line(a+P(i*.121f,.17f,.424f),a+P(i*.121f,.366f,.441f),.023f,ash,6);
        Line(a+P(-.269f,.294f,.455f),a+P(.269f,.294f,.455f),.024f,slate);
        for(int i=0;i<6;i++)
        {
            float t=i/6f;
            float y=1.09f+t*.963f;
            var tint=i==1?blueTile:Tint(hot?brickred:cream,R(.88f,1.06f));
            g.Box(a+P(0,y,-.211f-t*.107f),P(w-.511f*t,.166f,.634f-t*.347f),tint);
        }
        g.Box(a+P(0,1.01f,-.021f),P(w+.121f,.106f,.815f),walnut);
        g.Box(a+P(0,1.076f,-.018f),P(w+.153f,.051f,.843f),lintel);
        if(hot)
        {
            for(int j=-2;j<=2;j++)
            {
                float t=.11f*j;
                WallPlate(a+P(t*1.72f,1.312f-Abs(t)*.341f,.193f),.116f-Abs(t)*.189f,j%2==0?turquoise:cobalt);
            }
            WallPlate(a+P(0,1.724f,-.051f),.159f,cobalt);
        }
        else
        {
            var soup=a+P(.061f,1.124f,.178f);
            Bowl(soup,.206f,true,slate);
            Line(soup+P(.016f,.105f,0),soup+P(-.244f,.376f,-.047f),.024f,cedar);
            Jug(a+P(.361f,1.119f,.116f),.097f,.249f,cranberry);
            Loaf(a+P(-.321f,1.148f,.245f),.139f);
            Bar(a+P(0,1.671f,-.029f),3);
        }
    }

    void Bar(Vector3 at,int count)
    {
        Line(at-P(.436f,0,0),at+P(.436f,0,0),.029f,oak);
        for(int i=0;i<count;i++)
        {
            float x=(i-(count-1)*.5f)*.216f;
            var p=at+P(x,0,.046f);
            Line(p,p-P(0,.217f,0),.018f,brass);
            float r=i==1?.058f:.087f;
            Line(p-P(0,.212f,0),p+P(0,-.212f,.051f),r,slate,12);
            Line(p+P(0,-.212f,.05f),p+P(0,-.212f,.067f),r*.803f,i==0?cedar:brass,12);
        }
    }

    void Loaf(Vector3 p,float w)
    {
        var crust=Paint("e1a452",.32f);
        g.Ball(p,P(w,w*.395f,w*.584f),crust,12,6);
        for(int i=-1;i<=1;i++)
        {
            var c=p+P(i*w*.44f,w*(i==0?.366f:.318f),0);
            Line(c-P(.114f*w,0,w*.241f),c+P(w*.116f,0,w*.229f),w*.069f,silk);
        }
    }
    void Bowl(Vector3 p,float r,bool food,Color glaze)
    {
        var h=Vector3.Up*r;
        Band(p,r*.548f,r*.144f,glaze,12);
        g.Pole(p+h*.127f,p+h*.56f,r*.54f,r,glaze,13);
        Band(p+h*.551f,r,r*.084f,brass,14);
        Band(p+h*.633f,r*.931f,r*.028f,food?brickred:china,13);
        if(!food)return;
        for(int i=0;i<9;i++)
        {
            var q=p+h*.67f+P(R(-.533f,.472f),0,R(-.414f,.41f))*r;
            g.Box(q,P(.223f,.101f,.116f)*r,i%3==0?leaves:i%3==1?straw:lintel,i*1.3f);
        }
    }
    void WallPlate(Vector3 p,float r,Color line)
    {
        var a=Vector3.Back*r;
        Line(p-a*.134f,p+a*.026f,r,line,18);
        Line(p+a*.02f,p+a*.099f,r*.863f,china,18);
        Line(p+a*.098f,p+a*.121f,r*.575f,line,16);
        Line(p+a*.113f,p+a*.154f,r*.491f,cream,16);
        for(int i=0;i<6;i++)
        {
            float t=Tau*i/6;
            Nail(p+P(Cos(t),Sin(t),.16f)*r*.708f,r*.096f,line);
            Nail(p+P(Cos(t),Sin(t),.489f)*r*.331f,r*.109f,turquoise);
        }
    }
}
