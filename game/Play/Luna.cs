using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;

internal sealed partial class Critter
{
    readonly Node3D[] mirror=new Node3D[2];
    static readonly Color moon=new("fff0b0"),lapis=new("304176"),indigo=new("352c60"),ice=new("b6f7ee"),
        lily=new("ffe8e2"),coral=new("f56573"),cirrus=new("d0dcff");
    void Moth()
    {
        var g=new Geometry();
        for(int i=0;i<6;i++)
        {
            float r=.325f-.029f*i;
            g.Ball(P(0,.01f-.022f*i,.036f-.137f*i),P(r,r,.31f),i%2==0?lapis:indigo);
        }
        g.Ball(P(0,-.013f,-.89f),P(.116f,.132f,.215f),moon);
        g.Build(hips);
        head.Position=P(0,.087f,.32f);
        g=new();
        g.Ball(P(0,0,.098f),P(.417f,.378f,.361f),lily,16,10);
        g.Ball(P(0,-.022f,.147f),P(.363f,.283f,.346f),indigo,13,9);
        g.Ball(P(0,-.114f,.474f),P(.043f,.038f,.04f),coral);
        for(int i=0;i<14;i++)
        {
            float a=Tau*i/14;
            g.Ball(P(Cos(a)*.312f,Sin(a)*.299f,-.138f),P(.163f,.152f,.171f),i%3==0?moon:glint);
        }
        for(int j=-1;j<=1;j++)
            g.Ball(P(j*.103f,.231f,.255f),P(.091f,.138f,.091f),lily);
        g.Build(head);
        Face(.165f,.103f,.144f,.458f,new("76e5ec"));
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            g=new();
            ears[i].Position=P(s*.132f,.218f,.107f);
            var p=P(0,0,0);
            for(int j=0;j<9;j++)
            {
                float t=j/8f;
                var q=P(s*(t*.254f+t*t*.27f),t*.815f-t*t*.31f,.126f*t);
                g.Pole(p,q,.028f,.024f,indigo,5);
                g.Pole(q,q+P(-s*.041f,.076f+.061f*Sin(t*PI),0),.026f,.004f,muzzle,5);
                p=q;
            }
            g.Ball(p,Vector3.One*.07f,moon);
            g.Build(ears[i]);
            g=new();
            for(int j=0;j<3;j++)
            {
                var a=P(s*.12f,0,-.144f*j);
                var b=a+P(s*.178f,-.214f,.066f);
                g.Pole(a,b,.055f,.036f,indigo);
                b+=P(s*.016f,-.042f,.013f);
                g.Ball(b,P(.06f,.087f,.08f),moon);
            }
            g.Build(feet[i]);
            arms[i].Position=P(s*.182f,.045f,-.015f);
            feet[2+i].Position=P(s*.179f,.004f,-.29f);
            MothFan(arms[i],s,true,i);
            MothFan(feet[2+i],s,false,i);
        }
    }

    void MothFan(Node3D joint,int s,bool top,int index)
    {
        // A scalloped silken membrane, with raised veins on both sides.
        var g=new Geometry();
        int n=48;
        Vector3 Edge(float a,float t)
        {
            float r=1-.039f*Sin(7*a)+.026f*Cos(a*4);
            float x=.645f+.723f*Cos(a)*r+.104f*Sin(a);
            float z=.515f*Sin(a)*r+.215f*x;
            float y=.105f*x-.096f*x*x+.06f*Sin(a);
            return top?P(s*x,y,z)*t:P(s*(.732f*x-.245f*z),y-.048f,-1.19f*z-.122f*x)*t;
        }
        Vector3 middle=top?P(s*.72f,.151f,.175f):P(s*.441f,.061f,-.273f);
        Vector3 Point(float a,float r)=>middle.Lerp(Edge(a,1),r);
        Color[] bands=top?[new("65dfcf"),new("61bcd4"),new("7786d3"),new("b4a1db"),lapis,indigo,moon]:
            [new("e6c6ee"),new("bca9f0"),new("837cd9"),new("5d73ba"),lapis,indigo,ice];
        float[] lines=[0,.42f,.56f,.71f,.827f,.934f,.974f,1];
        for(int j=0;j<n;j++)
        {
            float a=j*Tau/n,b=(j+1)*Tau/n;
            for(int k=0;k<bands.Length;k++)
            {
                float r=lines[k],q=lines[k+1];
                var tone=Tint(bands[k],.95f+.074f*Sin(8*a));
                g.Quad(Point(a,r),Point(a,q),Point(b,q),Point(b,r),tone,Vector3.Up);
                g.Quad(Point(a,r),Point(a,q),Point(b,q),Point(b,r),Tint(tone,.875f),Vector3.Down);
            }
            if(j%6==0)
            {
                g.Pole(Point(a,.09f),Point(a,.956f),.021f,.01f,lapis,5);
                g.Ball(Point(a,.888f),P(.044f,.031f,.036f),ice,7,5);
            }
        }
        if(!top)
        {
            var a=Point(.85f,.81f);
            var b=a+P(s*.231f,-.065f,-.7f);
            g.Pole(a,b,.123f,.019f,lapis,6);
            Leaf(g,b+P(0,0,.251f),b+P(-s*.104f,0,-.218f),.089f,ice,Vector3.Up);
        }
        else
        {
            var p=middle+P(s*.221f,.032f,.024f);
            g.Ball(p,P(.279f,.073f,.232f),indigo,16,7);
            g.Ball(p+Vector3.Up*.035f,P(.208f,.069f,.189f),coral,16,7);
            g.Ball(p+Vector3.Up*.064f,P(.162f,.066f,.153f),moon,16,7);
            g.Ball(p+Vector3.Up*.094f,P(.121f,.053f,.116f),lapis,15,7);
            joint.AddChild(mirror[index]=new());
            mirror[index].Position=p+Vector3.Up*.14f;
            var glow=new Geometry();
            for(int i=0;i<4;i++)
            {
                float a=i*PI/2;
                glow.Pole(P(0,0,0),P(Cos(a)*.219f,.037f,Sin(a)*.234f),.063f,.004f,glint);
            }
            glow.Ball(default,P(.083f,.047f,.083f),ice);
            glow.Build(mirror[index],false);
        }
        g.Build(joint);
    }

    void MothPose(Unit u,float time,float run,float alert,float cast,float hit,float hurt,float fall)
    {
        float chorus=Rise(0,.45f,cast)*(1-Rise(0,31,hit));
        float drift=Sin(time*.057f),wave=Sin(.311f*time+.284f*Sin(time*.15f));
        hips.Position=P(.18f*drift*(1-alert),1.44f+.19f*drift+.038f*wave+.34f*chorus-1.11f*fall,0);
        hips.Rotation=P(-.29f+.138f*drift+.13f*chorus+.37f*hurt+.24f*run,.14f*Sin(time*.038f),.105f*wave+1.83f*fall);
        head.Rotation=P(-.29f+.119f*wave-.116f*chorus,Sin(.079f*time)*.232f*(1-alert),.082f*drift);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            float wing=wave*(.72f-.64f*chorus)+.24f+.093f*drift-.072f*chorus-.48f*fall;
            arms[i].Rotation=P(.067f,-s*(.12f+.21f*chorus),s*wing);
            feet[i+2].Rotation=P(-.13f-.29f*drift,s*(.064f-.26f*chorus),s*(wing*.69f-.161f*Cos(time*.311f)));
            feet[i].Rotation=P(.38f*drift-.33f*chorus,0,.31f*s*chorus);
            ears[i].Rotation=P(.18f*wave,0,s*(.13f*drift+.19f*chorus-.71f*hurt));
            mirror[i].Scale=Vector3.One*(.29f+chorus*(.77f+.174f*Sin(time*.237f)));
            mirror[i].Rotation=P(0,chorus*1.59f,0);
        }
    }
}
