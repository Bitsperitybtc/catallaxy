using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    // Fans of slate cross the old service road and have torn the ties
    // out of the embankment. The whole scree remains traversable.
    static void RailStop(Geometry g,V at,int side)
    {
        var p=Clearing.Ground(at);
        for(int i=-1;i<=1;i+=2)
        {
            var a=p+P(0,0,i*.631f);
            g.Box(a+P(0,.577f,0),P(.171f,1.153f,.174f),beam);
            g.Pole(a+P(-side*.91f,0,0),a+P(0,.839f,0),.104f,.072f,wood,5);
            g.Ball(a+P(.045f,1.163f,0),P(.145f,.122f,.142f),paper,6,3);
        }
        g.Box(p+P(0,.72f,0),P(.243f,.371f,1.742f),wood);
        for(int j=-1;j<2;j++)g.Box(p+P(0,.738f,j*.56f),P(.275f,.367f,.221f),red,0,0,-.17f);
    }

    static void Landslide(Geometry g)
    {
        var r=new Random(672);
        float R(float a,float b)=>a+(b-a)*r.NextSingle();
        Color schist=new("656077"),mica=new("968590"),flint=new("574f5b");
        void Chip(Vector3 p,float w,Color shade,float lean)
        {
            var a=p+P(-.66f,-.062f,.09f)*w;
            var b=p+P(.044f,.19f,.77f)*w;
            var c=p+P(1.05f,-.061f,.154f)*w;
            var d=p+P(.762f,.113f,-.687f)*w;
            var e=p+P(-.34f,.13f,-.49f)*w;
            var f=p+P(.17f,lean,.157f)*w;
            g.Tri(a,b,f,Tint(shade,1.22f),Vector3.Up);
            g.Tri(b,c,f,shade,Vector3.Up);
            g.Tri(c,d,f,Tint(shade,.73f),Vector3.Up);
            g.Tri(d,e,f,Tint(shade,.87f),Vector3.Up);
            g.Tri(e,a,f,Tint(shade,1.09f),Vector3.Up);
            g.Quad(a,b,c,p-P(0,.27f,0)*w,Tint(shade,.72f),Vector3.Back);
            g.Quad(e,d,c,p-P(0,.27f,0)*w,Tint(shade,.72f),Vector3.Forward);
        }
        for(int i=0;i<31;i++)
        {
            float x=R(662,737);
            float slope=R(.13f,.64f);
            float end=R(.91f,7.42f);
            float angle=R(.012f,.51f);
            for(int j=0;j<68;j++)
            {
                float z=R(-8.52f,end);
                float mid=x+slope*z-.064f*z*z;
                float mix=R(-1,1);
                var at=Province.OnRoad(mid+mix*(2.62f+z*.237f),z);
                if(!Province.Talus(at) || Province.Rock(at,.642f))continue;
                float scale=R(.029f,.352f)*(1.26f-.48f*Abs(mix))*(.91f-z*.037f);
                if(r.Next(14)==0 && Abs(z)>1.87f)scale*=1.91f;
                var shade=Tint(j%3==0?schist:j%7==0?mica:flint,R(.72f,1.345f));
                Chip(Clearing.Ground(at,.018f),scale,shade,R(.225f,.71f)+angle);
            }
        }
        // Sleepers half buried, a short torn and curled piece of track.
        foreach(int x in new[]{647,687,705,730})
        {
            int side=x==647 || x==705?1:-1;
            var centre=Province.OnRoad(x,-5.5f+Sin(x*.061f));
            var angle=Atan2(Province.Trail(x+1)-Province.Trail(x-1),2);
            var axis=P(Cos(angle),0,Sin(angle))*side;
            var across=P(-Sin(angle),0,Cos(angle));
            var p=Clearing.Ground(centre,.098f);
            for(int i=0;i<10;i++)
            {
                float f=R(.89f,8.78f);
                var a=p+axis*f+across*R(-1.217f,2.1f);
                if(Pass.Gap(a.X,a.Z)<1.76f)continue;
                g.Box(a,P(R(.125f,.227f),.191f,R(.561f,1.982f)),Tint(wood,R(.63f,1.14f)),-angle+R(-1.08f,1.08f),R(-.44f,.14f),R(-.31f,.293f));
                for(int j=0;j<7;j++)
                    Chip(a+P(R(-.582f,.749f),.024f,R(-.755f,.665f)),R(.187f,.717f),Tint(schist,R(.79f,1.21f)),R(.342f,.838f));
            }
            for(int s=-1;s<=1;s+=2)
            {
                var old=p+across*(s*.565f)+Vector3.Up*.061f;
                float length=R(1.213f,2.647f);
                for(int j=1;j<=6;j++)
                {
                    float t=j/6f;
                    var point=p+axis*(length*t)+across*(s*(.565f+t*t*.419f))+P(0,.061f+t*t*(s==1?.611f:.13f),0);
                    g.Pole(old,point,.059f,.059f,j==6?bronze:iron,6);
                    old=point;
                }
            }
        }
    }
}
