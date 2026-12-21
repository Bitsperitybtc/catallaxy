using System;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;

internal sealed partial class Joinery
{
    // One planked half, the other in rib frames. The keel is lifted onto
    // horses and rests above the same footprint the visitor can walk round.
    void Hull(Vector3 p)
    {
        const int steps=18;
        Vector3 Edge(float t,float v,int side)
        {
            float u=2*t-1;
            float rocker=.211f*u*u+.104f*Pow(t,5);
            float width=.043f+(.572f-.087f*u)*(1-u*u)*Pow(v,.582f);
            return p+P(side*width,.219f+rocker+v*.469f,1.203f*u);
        }
        foreach(int s in new[]{-1,1})
        {
            var foot=p+P(0,.041f,.651f*s);
            g.Box(foot,P(1.054f,.106f,.182f),walnut);
            for(int j=-1;j<2;j+=2)
            {
                Beam(foot+P(j*.402f,0,0),foot+P(j*.165f,.314f,0),.141f,cedar);
                Nail(foot+P(.327f*j,.069f,.096f),.031f,brass);
            }
            for(int i=0;i<steps;i++)
            {
                float a=i/(float)steps,b=(i+1f)/steps;
                for(int j=0;j<6;j++)
                {
                    if(s<0 && j>=2 && i is >4 and <13)continue;
                    float h=j/6f,k=(j+.976f)/6;
                    var m=Edge(a,h,s);var n=Edge(b,h,s);var q=Edge(b,k,s);var r=Edge(a,k,s);
                    var dir=P(s,-.536f,2*a-1);
                    g.Quad(m,n,q,r,Tint(j==5?turquoise:j==4?cream:cedar,R(.82f,1.066f)),dir);
                    g.Quad(m,n,q,r,Tint(j==5?wine:oak,R(.859f,.999f)),-dir);
                    Line(r,q,.0076f,j==5?brass:shaft,4);
                }
                Line(Edge(a,1,s),Edge(b,1,s),.037f,walnut,6);
                Line(Edge(a,1,s)+P(0,.017f,0),Edge(b,1,s)+P(0,.017f,0),.024f,oak,6);
            }
            for(int i=1;i<steps;i+=2)
            {
                float t=i/(float)steps;
                for(int j=0;j<4;j++)Beam(Edge(t,j*.25f,s),Edge(t,(j+1)*.25f,s),.057f,pine);
                Beam(Edge(t,0,s),Edge(t,0,-s),.086f,oak);
            }
        }
        for(int i=0;i<steps;i++)
        {
            var a=Edge(i/(float)steps,0,0);var b=Edge((i+1f)/steps,0,0);
            Beam(a,b,.148f,shaft);
        }
        for(int i=0;i<3;i++)
        {
            var t=i*.298f+.218f;
            var a=Edge(t,.683f,1);var b=Edge(t,.683f,-1);
            g.Box((a+b)*.5f,P(a.X-b.X,.054f,.178f),i==0?brickred:pine);
        }
        var pole=p+P(-.401f,.263f,-1.23f);
        var end=p+P(.088f,1.41f,-.7f);
        Line(pole,end,.033f,pine);
        Line(end,end+P(.209f,.344f,.175f),.094f,oak);
        Line(end+P(.209f,.344f,.175f),end+P(.264f,.403f,.22f),.076f,brass);
    }

    void Creels(Vector3 a)
    {
        var b=a+P(0,.146f,-.061f);
        g.Box(b,P(1.551f,.192f,.41f),walnut);
        g.Box(b+Vector3.Up*.107f,P(1.582f,.069f,.449f),cedar);
        for(int i=-2;i<3;i++)
        {
            var q=b+P(.276f*i,.159f,0);
            if(i%2==0)Basket(q,.288f,.353f+.117f*Cos(i));
            else Barrel(q,.122f,.235f);
        }
        var pivot=P(-1.271f,1.838f,-1.355f);
        Line(pivot-P(.536f,0,0),pivot+P(.523f,0,0),.032f,cedar);
        Vector3 Net(int i,int j)
        {
            float u=(i-5+.416f*(j%2))*.095f;
            return pivot+P(u,-.055f-j*.078f-.101f*Cos(6*u),.094f+.043f*Sin(j*.43f));
        }
        for(int i=0;i<=10;i++)
        {
            Line(Net(i,0),pivot+P((i-5)*.095f,0,0),.012f,oak,5);
            for(int j=1;j<=9;j++)
            {
                Line(Net(i,j),Net(i,j-1),.0084f,pine,4);
                if(i!=0 && j%2==0)Line(Net(i,j),Net(i-1,j-1),.006f,silk,4);
                if(i!=10 && j%2==1)Line(Net(i,j),Net(i+1,j-1),.006f,silk,4);
            }
            if(i%2==0)Nail(Net(i,9),.041f,i%4==0?brass:slate);
        }
        for(int i=0;i<3;i++)
        {
            var q=P(1.072f+i*.273f,1.438f,-1.312f);
            for(int j=0;j<14;j++)
            {
                float t=j*Tau/14,u=(j+1)*Tau/14;
                Line(q+P(.126f*Cos(t),.27f*Sin(t),.02f),q+P(.126f*Cos(u),.27f*Sin(u),.02f),.03f,i%2==0?oak:brass);
            }
            Nail(q+P(0,.255f,0),.062f,walnut);
        }
    }

    void Floats(Vector3 a)
    {
        Barrel(a+P(-.097f,0,-.344f),.276f,.657f);
        var tub=a+P(.034f,0,.261f);
        Basket(tub,.726f,.312f);
        for(int j=0;j<6;j++)
        {
            var p=tub+P(.191f*Cos(j*1.047f),.324f+.06f*Sin(7*j),.206f*Sin(j*1.047f));
            var c=j%2==0?brickred:turquoise;
            g.Ball(p,P(.127f,.168f,.124f),c);
            Band(p-P(0,.016f,0),.129f,.053f,silk,11);
            Band(p+P(0,.137f,0),.043f,.087f,brass,8);
        }
        Lantern(a+P(-.106f,.691f,-.359f),.746f,wine);
    }
}
