using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    bool rigged;
    void Lacustrine(V here,int time)
    {
        if(here.Y< -11 || here.Y>139 || here.X is >126 or < -101)return;
        ReedBreeze(here,time);
        Shorebirds(here,time);
        if(!rigged && here.Y>=26 && here.X is >-41 and <65)
        {
            rigged=true;
            void FloatBoat(V anchor,float yaw,int n)
            {
                Raise(anchor,30,()=>
                {
                    var j=new Joinery(House.Boats);
                    bool roaming=n==0;
                    j.Coracle(n);
                    return ()=>
                    {
                        var mesh=j.Place(world);
                        mesh.Rotation=P(0,yaw,0);
                        var style=Dress(mesh,anchor,false,.572f);
                        faces.Add(new(style,anchor,.786f,new(4.17f)));
                        turns.Add((anchor,tick=>
                        {
                            float age=tick/60f;
                            float t=age*.236f+n*2.347f;
                            var sway=new V(.158f*Cos(t*2),.093f*Sin(t));
                            if(roaming)sway+=new V(1.439f,1.091f)*Sin(t);
                            float roll=.027f*Sin(age*1.871f+n*.913f);
                            float pitch=.059f*Cos(age*1.431f+t);
                            float heading=yaw+(roaming?.138f:.044f)*Sin(t);
                            mesh.Position=Clearing.Ground(anchor+sway,.014f+.036f*Sin(n+age*2.633f));
                            mesh.Rotation=P(pitch,heading,roll);
                        }));
                    };
                });
            }
            FloatBoat(new(4.797f,47.628f),-.587f,0);
            FloatBoat(new(20.037f,89.786f),-1.482f,1);
            FloatBoat(new(6.187f,89.39f),1.209f,2);
            FloatBoat(new(12.397f,94.434f),.006f,3);
            HarbourLights();
            Raise(Bellvale.Pontoon,30,()=>
            {
                var j=new Joinery(House.Boats);
                j.Ties();
                return ()=>WallFinish(j,Bellvale.Pontoon,new V(6,7),0,.742f);
            });
        }
    }
}

internal sealed partial class Joinery
{
    internal void Ties()
    {
        foreach(int s in new[]{-1,1})
        {
            for(int j=0;j<3;j++)
            {
                float x=(.187f+2.357f*j)*s;
                var column=P(x,0,1.529f);
                float y=j==0?.862f:j==1?.719f:1.524f;
                TrawlCap(column,y,wharf,j==2?.172f:.111f);
                if(j==2)
                {
                    Lantern(column+P(0,y+.336f,0),1.464f,tideBlue);
                    TrawlCap(column+P(0,0,-2.903f),1.149f,bottle,.159f);
                }
            }
            var eye=P(4.901f*s,.711f,-1.329f);
            SpanRope(eye,P(6.383f*s,.642f,.743f),.242f,.036f);
            SpanRope(P(2.493f*s,.549f,1.522f),P(2.734f*s,.766f,3.126f),.318f,.032f);
            for(int j=0;j<2;j++)
            {
                float x=1.521f*s;
                var column=P(x,0,-2.714f-j*2.18f);
                TrawlCap(column,.942f,spar);
                SpanRope(column+P(0,.691f,0),column+P(0,.73f,-2.18f),.121f,.031f);
            }
            TrawlCap(P(1.521f*s,0,-7.105f),1.003f,bottle);
            TrawlCap(P(3.616f*s,0,-5.69f),1.083f,bottle);
        }
    }

    // One planked hull, three variations on a working boat and one guest
    // moored in the lee of the jetty. The yaw and trim are applied outside.
    internal void Coracle(int n)
    {
        bool broad=n==3;
        float len=broad?3.908f:n==0?1.962f:2.637f;
        float width=broad?1.125f:n==0?.644f:.796f;
        var stripe=n==3?buoyRed:n==2?beak:tideBlue;
        var trim=n==0?bottle:n==2?tideBlue:wharf;
        Vector3 Edge(float f,float v,int side)
        {
            float t=2*f-1;
            float w=Pow(Max(0,1-Pow(Abs(t),2.21f)),.829f);
            return P(t*len*(.914f+.086f*v),-.167f+v*(broad?.848f:.673f)+.383f*t*t,
                width*side*w*(.41f+.796f*v-.237f*v*v));
        }
        foreach(int s in new[]{-1,1})
        {
            for(int i=0;i<19;i++)
            {
                float a=i/19f,b=(i+1f)/19f;
                for(int k=0;k<6;k++)
                {
                    float v=k/6f,u=(k+1)/6f;
                    var shade=k==3?stripe:k==4?limewash:k==5?trim:i%4==0?spar:cedar;
                    var x=Edge(a,v,s);var y=Edge(b,v,s);var z=Edge(b,u,s);var w=Edge(a,u,s);
                    g.Quad(x,y,z,w,Tint(shade,R(.841f,1.113f)),s*Vector3.Back);
                    if(k>0)g.Quad(x,y,z,w,Tint(wharf,.593f),-s*Vector3.Back);
                }
                Line(Edge(a,1,s),Edge(b,1,s),.056f,oak,6);
                Line(Edge(a,.844f,s),Edge(b,.844f,s),.032f,oldGold);
                if(i%2==1)Beam(Edge(a,1,s),Edge(a,.241f,s),.067f,walnut);
            }
        }
        for(int i=2;i<18;i++)
        {
            float f=i/19f;
            float widthHere=Abs(Edge(f,1,1).Z);
            Box((2*f-1)*len,.138f,0,2*len/19f,.104f,widthHere*1.463f,i%2==1?spar:wharf);
            if(i%4==0)Box((2*f-1)*len,broad?.467f:.379f,0,.224f,.083f,widthHere*1.944f,oak);
        }
        var front=Edge(1,1,1);var back=Edge(0,1,1);
        Line(back-P(0,.47f,0),back+P(-.016f,.523f,0),.081f,bottle);
        Line(front-P(.093f,.741f,0),front+P(.217f,.343f,0),.103f,trim);
        Lantern(front+P(.229f,.56f,0),broad?1.201f:.853f,stripe);
        if(n==0){Boatman(P(-.52f,.376f,0));Basket(P(.567f,.411f,0),.58f,.396f);}
        else if(n==2){Floats(P(.311f,.384f,0));Trap(P(-1.105f,.384f,0),.826f);}
        else
        {
            float start=n==1?-1.511f:-2.639f,stop=n==1?-.118f:-.014f;
            float h=broad?1.579f:1.202f;
            Vector3 Stem(float t,float v)
            {
                float a=PI*v;
                return P(start+(stop-start)*t,h+Sin(a)*width*.61f+.093f*Sin(t*Tau),
                    Cos(a)*width*.864f);
            }
            int bars=broad?15:9;
            for(int i=0;i<bars;i++)
            {
                float t=(float)i/bars,u=(i+1f)/bars;
                var shade=i%2==0?limewash:stripe;
                for(int j=0;j<11;j++)
                {
                    float h1=j/11f,h2=(j+1f)/11;
                    var a=Stem(t,h1);var b=Stem(u,h1);var c=Stem(u,h2);var d=Stem(t,h2);
                    g.Quad(a,b,c,d,Tint(shade,.846f+.213f*Sin(h1*PI)),P(0,Sin(PI*h1),Cos(PI*h1)));
                    if(i==0 || i==bars-1)Line(i==0?a:b,i==0?d:c,.031f,cordage);
                }
            }
            for(int j=0;j<2;j++)
            for(int i=0;i<2;i++)
            {
                var p=Stem(i,j);
                Line(p,p-P(0,h*.754f,0),.047f,bottle);
                if(j==0)Lantern(p-P(.086f,.331f,0),.659f,buoyRed);
            }
            for(int i=0;i<3;i++)
                Barrel(P(.408f+.556f*i,.459f,.134f*Cos(i*PI)),.271f,.658f);
            var mast=P(.12f,.481f,-.169f);
            var head=mast+P(.029f,broad?3.487f:2.194f,.028f);
            Line(mast,head,.066f,wharf);
            SpanRope(front,head,.119f,.023f);
            Line(head-P(.911f,.284f,0),head+P(.354f,-.27f,0),.041f,bottle);
            RiverKite(head+P(-.579f,.073f,0),broad?1.071f:.844f,.069f);
        }
    }

    void Boatman(Vector3 p)
    {
        // The small figure is seated. Both hands meet the long pole.
        var body=p+P(.046f,.423f,0);
        g.Ball(body,P(.233f,.361f,.237f),tideBlue,9,6);
        Band(p+P(.044f,.19f,0),.228f,.103f,bottle);
        var head=body+P(.093f,.428f,0);
        g.Ball(head,P(.199f,.217f,.203f),cream,9,6);
        Band(head,.221f,.12f,walnut);
        g.Pole(head+P(0,.101f,0),head+P(-.037f,.381f,0),.463f,.119f,dryReed,16);
        Band(head+P(0,.092f,0),.469f,.039f,cordage,15);
        Band(head+P(-.031f,.309f,0),.206f,.062f,buoyRed,11);
        var a=p+P(-1.737f,-.491f,1.054f);
        var b=p+P(1.044f,1.295f,.028f);
        Line(a,b,.024f,spar,7);
        g.Pole(a,a+(b-a)*.181f,.114f,.041f,wharf,6);
        foreach(int s in new[]{-1,1})
        {
            var elbow=body+P(.16f,.164f,s*.239f);
            var hand=a.Lerp(b,s>0?.59f:.704f);
            Line(body+P(0,.221f,.131f*s),elbow,.103f,bottle);
            Line(elbow,hand,.067f,tideBlue);
            Nail(hand,.068f,cream);
            Nail(head+P(.183f,-.032f,.081f*s),.024f,tideBlack);
            Line(p+P(0,.094f,.107f*s),p+P(.426f,.124f,.132f*s),.102f,bottle);
        }
    }
}
