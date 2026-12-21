using System;
using Godot;
using static System.MathF;
using static Catallaxy.Geometry;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    void Chapel(Geometry floor)
    {
        var g=new Geometry();
        var foot=Clearing.Ground(Citadel.Bell)-P(0,0,5.27f);
        g.Pole(foot,foot+P(0,.27f,0),3.238f,3.051f,graniteKing,12);
        g.Pole(foot+P(0,.27f,0),foot+P(0,.57f,0),2.983f,2.781f,towerTrim,12);
        for(int s=-1;s<=1;s+=2)
        {
            var a=foot+P(2.237f*s,0,0);
            g.Box(a+P(0,3.43f,0),P(.648f,5.943f,1.42f),whitewash);
            for(int j=0;j<7;j++)
            {
                var at=a+P(0,.674f+.803f*j,0);
                g.Box(at,P(.723f,.18f,1.581f),j==0?graniteKing:tileGold);
                g.Box(at+P(0,.31f,.713f),P(.31f,.31f,.144f),clothTeal,0,.785f);
                g.Box(at+P(0,.31f,.801f),P(.18f,.18f,.031f),brass,0,.785f);
            }
            g.Pole(a+P(s*.44f,2.73f,0),a+P(s*.79f,7.14f,0),.291f,.112f,rampart,8);
            for(int j=0;j<4;j++)
            {
                float height=6.01f+.43f*j;
                g.Box(foot+P((2.314f-.576f*j)*s,height,0),P(1.465f,.384f,4.728f),j%2==0?tileSlate:tileDark,0,-s*.627f);
                g.Box(foot+P((2.761f-.576f*j)*s,height-.224f,0),P(.16f,.093f,4.77f),j==0?brass:verdigris);
            }
            g.Box(foot+P(s*1.381f,6.826f,2.43f),P(3.564f,.225f,.244f),brass,0,-s*.629f);
            g.Box(foot+P(s*2.35f,6.21f,1.684f),P(4.12f,.131f,.169f),beam,0,s*.778f);
            Lamp(floor,foot+P(2.61f*s,0,2.463f),2.04f);
        }
        g.Box(foot+P(0,5.641f,0),P(5.091f,.4f,1.448f),beam);
        g.Box(foot+P(0,5.88f,0),P(5.283f,.17f,1.789f),brass);
        g.Box(foot+P(0,7.791f,0),P(.648f,.446f,5.186f),tileGold);
        g.Box(foot+P(0,7.69f,2.437f),P(1,1,.41f),brass,0,.785f);
        g.Box(foot+P(0,7.69f,2.662f),P(.661f,.661f,.113f),clothTeal,0,.785f);
        FadeTower(g.Build(castle!),Citadel.Bell-new V(0,5.27f),2.49f,2.15f,7.53f);
        g=new();
        float[] r=[.32f,.48f,.683f,.956f,1.02f,1.054f,1.258f,1.54f,1.55f];
        float[] y=[0,-.52f,-.572f,-.91f,-1.185f,-2.066f,-2.767f,-3.139f,-3.364f];
        for(int i=1;i<r.Length;i++)
        {
            var a=P(0,y[i-1],0);var b=P(0,y[i],0);
            g.Pole(a,b,r[i-1],r[i],i is 2 or 4 or 8?brass:i==6?new("ad7041"):bronze,24);
            if(i==6)g.Pole(b,b+P(0,.176f,0),r[i]+.037f,r[i],tileGold,24);
        }
        for(int j=0;j<12;j++)
        {
            float angle=j*Tau/12;
            g.Box(P(Sin(angle)*1.087f,-1.611f,Cos(angle)*1.087f),P(.31f,.342f,.076f),brass,angle,.785f);
            g.Pole(P(Sin(angle)*1.09f,-2, Cos(angle)*1.09f),P(Sin(angle)*1.286f,-2.684f,Cos(angle)*1.286f),.034f,.036f,new("e4b776"),6);
        }
        g.Ball(P(0,-3.47f,0),P(.38f,.51f,.389f),tileDark,10,7);
        g.Pole(P(0,-3.676f,0),P(0,-4.58f,0),.117f,.12f,red,9);
        g.Ball(P(0,-4.126f,0),P(.168f,.128f,.161f),brass,8,5);
        bell=g.Build(castle!);bell.Position=foot+P(0,5.572f,0);
        FadeTower(bell,Citadel.Bell-new V(0,5.27f),1.73f,1.37f,5.1f);
        for(int j=0;j<40;j++)
        {
            var a=P(Sin(j*Tau/40),0,Cos(j*Tau/40));
            var p=Clearing.Ground(Citadel.Bell)+a*7.58f;
            floor.Box(p,P(.213f,.046f,.213f),j%5==0?paper:tileGold,PI*.25f+j*Tau/40);
        }
    }

    void Wheelhouse(Geometry g)
    {
        var at=P(-31.84f,1.633f,30.761f);
        var spin=new Geometry();
        for(int i=0;i<24;i++)
        {
            float a=i*Tau/24,b=a+Tau/24;
            Vector3 T(float t,float radius)=>P(0,Cos(t),Sin(t))*radius;
            spin.Box(T(a,2.231f),P(2.04f,.764f,.13f),Tint(wood,i%2==0?.93f:1.074f),0,0,a);
            foreach(float dx in new[]{-.84f,.84f})
            {
                var q=P(dx,0,0);
                spin.Pole(q+T(a,2.129f),q+T(b,2.129f),.159f,.159f,beam,5);
                spin.Pole(q+T(a,1.68f),q+T(b,1.68f),.047f,.047f,brass,6);
                if(i%3==0)spin.Pole(q,q+T(a,2.081f),.104f,.072f,oak);
            }
        }
        paddles=spin.Build(castle!);paddles.Position=at;
        g.Pole(at-P(1.41f,0,0),at+P(1.63f,0,0),.269f,.269f,iron);
        for(int j=0;j<3;j++)
        {
            var q=at+P(1.396f+j*.244f,-1.63f,0);
            g.Pole(q,q+P(0,2.152f-.286f*j,0),.352f,.238f,wood,6);
            g.Box(q+P(.28f,.557f,0),P(.351f,.18f,1.33f),brass);
        }
    }
}
