using Godot;
using System;
using Catallaxy.World;
using static System.MathF;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    void Footprints(Node3D root,params V[] route)
    {
        var g=new Geometry();
        var wet=new Color("4a5656");
        int step=0;
        for(int i=1;i<route.Length;i++)
        {
            var a=route[i-1];var b=route[i];
            int n=(int)(V.Distance(a,b)/.73f);
            var d=Battle.Normal(b-a,V.UnitX);
            var side=Battle.Side(d);
            for(int j=0;j<n;j++)
            {
                var point=V.Lerp(a,b,j/(float)n)+side*(.128f*(step%2==0?1:-1)+.14f*Sin(step*.497f));
                step++;
                if(step%21 is 17 or 18 || !Province.Open(point))continue;
                bool bridge=Abs(point.X-36)<3.1f || Abs(point.X-129)<4.2f || Abs(point.X-Province.River(point.Y))<2.96f;
                Vector3 At(float along,float across)=>Clearing.Ground(point+d*along+side*across,bridge?.137f:.017f);
                g.Pole(At(0,0),At(0,0)+Vector3.Up*.007f,.106f,.107f,wet,6);
                for(int k=-1;k<=1;k++)
                {
                    var q=At(.154f-.04f*Abs(k),.111f*k);
                    g.Pole(q,q+Vector3.Up*.012f,.042f,.05f,wet,6);
                }
                var shine=At(.018f,-.062f);
                g.Pole(shine+Vector3.Up*.008f,shine+Vector3.Up*.012f,.035f,.023f,new("bceace"),6);
            }
        }
        g.Build(root,false);
    }

    static void Bunting(Geometry g,V start,V stop,int pennants)
    {
        var a=Clearing.Ground(start,3.8f);var b=Clearing.Ground(stop,3.8f);
        foreach(var p in new[]{a,b})
        {
            g.Pole(p,p+Vector3.Down*3.86f,.081f,.149f,beam);
            g.Ball(p,Vector3.One*.132f,brass);
        }
        Vector3 Point(float t)=>a.Lerp(b,t)+Vector3.Down*Sin(t*PI)*.833f;
        for(int i=0;i<pennants;i++)
        {
            var l=Point(i/(float)pennants);var r=Point((i+1f)/pennants);
            var center=(l+r)/2;
            var end=center-P(.067f,.426f+.216f*Sin(i),.091f);
            var color=(i%5) switch {0=>jade,1=>red,2=>paper,3=>new Color("466681"),_=>brass};
            g.Pole(l,r,.022f,.023f,beam,4);
            g.Tri(center.Lerp(l,.76f),center.Lerp(r,.76f),end,color,Vector3.Back);
            g.Pole(center,end.Lerp(center,.41f),.018f,.034f,paper);
        }
    }
    void District()
    {
        var g=new Geometry();
        Market();
        Bunting(g,new(-4.11f,-6.93f),new(2.42f,-6.32f),12);
        Bunting(g,new(19.65f,-5.24f),new(28.3f,-5.05f),15);
        var r=new Random(424);
        float R(float a,float b)=>a+(b-a)*r.NextSingle();
        for(int i=0;i<490;i++)
        {
            float z=R(-18,20),x=(i%2==0?Province.River(z):36)+(i%4<2?1:-1)*(i%2==0?R(1.38f,1.96f):R(1.59f,2.14f));
            if(InLane(x,z,2.24f))continue;
            var pos=P(x,.03f,z);
            var c=Tint(stone,R(.64f,1.18f));
            g.Ball(pos,P(1,.667f,1.14f)*R(.058f,.298f),c,7,5);
            if(i%3==0)
            for(int j=0;j<4;j++)
            {
                var p=pos+P(R(-.22f,.22f),0,R(-.26f,.26f));
                var end=p+P(R(-.14f,.177f),R(.28f,.72f),.06f);
                g.Pole(p,end,.024f,.014f,new("6d9038"),4);
                if(j%2==0)g.Pole(end,end+(end-p)*.33f,.053f,.037f,new("82482f"),5);
            }
        }
        g.Build(world);
        Footprints(world,Province.Mill,new(-12,-1),new(-8,0),new(-4,.89f),new(.7f,.28f),
            new(6,-.54f),new(13,.79f),new(21,.2f),new(27,-.28f),new(32,1.56f),new(37,1.87f),new(41.8f,1.34f));
        Footprints(world,new(110,-.2f),new(119,1.71f),new(125,4.29f),new(134,4.2f),
            new(139,-2.16f),new(139,-12),new(143,-18.41f),new(155,-18));
        Shrine();
    }

    void Shrine()
    {
        var g=new Geometry();
        var p=Clearing.Ground(Province.Place(Stone.Shrine).At)-Vector3.Back*3.54f;
        for(int i=-1;i<=1;i+=2)
        {
            var a=p+P(i*2.7f,0,0);
            g.Pole(a,a+Vector3.Up*4.29f,.294f,.221f,red,8);
            for(int j=0;j<3;j++)
            {
                var q=a+P(0,j*.36f,0);
                g.Pole(q,q+Vector3.Up*.27f,.596f-j*.13f,.564f-j*.134f,Tint(stone,1-.112f*j),8);
            }
            g.Box(p+P(i*2,4.29f,0),P(4.36f,.25f,.54f),beam,0,i*.135f);
            g.Box(p+P(i*2,4.53f,0),P(4.52f,.154f,.771f),jade,0,i*.135f);
            g.Box(p+P(i*2.4f,3.26f,0),P(2.12f,.284f,.344f),red);
            for(int j=0;j<4;j++)Lamp(g,a+P(0,0,2.9f+j*1.925f),.52f);
        }
        g.Box(p+P(0,3.42f,0),P(1.03f,1.43f,.265f),beam);
        g.Box(p+P(0,3.42f,.17f),P(.59f,.59f,.095f),brass,0,.785f);
        g.Box(p+P(0,3.42f,.231f),P(.339f,.339f,.076f),jade,0,.785f);
        g.Build(world);
    }
}
