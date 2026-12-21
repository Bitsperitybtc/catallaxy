using System;
using System.Linq;
using static System.MathF;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    static void Turret(Geometry g,Vector3 c,float radius,float height,bool white)
    {
        const int steps=12;
        Vector3 Bay(int i)=>P(Sin(Tau*i/steps),0,Cos(Tau*i/steps));
        var col=white?whitewash:rampart;
        var shoulder=c+P(0,height*.68f,0);
        var roof=c+P(0,height*.99f,0);
        g.Pole(c,shoulder,radius,radius*.839f,rampart,steps);
        int blocks=(int)(height*1.6f);
        for(int j=0;j<blocks;j++)
        {
            float t=(float)j/blocks;
            float w=radius*(1.021f-.179f*t);
            var p=c.Lerp(shoulder,t);
            if(j%2==1)continue;
            g.Pole(p,p+P(0,.034f,0),w,w,graniteKing,12);
        }
        g.Pole(c,c+P(0,.572f,0),radius*1.12f,radius*1.098f,graniteKing,steps);
        g.Pole(shoulder,roof,radius*1.11f,radius*1.1f,col,steps);
        for(int i=0;i<steps;i++)
        {
            var a=Bay(i);
            float turn=Tau*i/steps;
            var at=shoulder+a*radius*.878f;
            g.Box(at-P(0,.43f,0),P(.284f,.736f,.247f),towerTrim,turn);
            g.Box(at+P(0,height*.147f,0)+a*radius*.231f,P(.122f,height*.34f,.179f),beam,turn);
            var win=shoulder+(a+Bay(i+1))*.527f*radius+P(0,height*.158f,0);
            g.Box(win,P(.332f,height*.198f,.171f),iron,turn+.2618f);
            g.Box(win+a*.067f,P(.176f,height*.17f,.083f),new("ffbc61"),turn+.2618f);
            g.Box(win+a*.109f,P(.319f,.067f,.053f),beam,turn+.2618f);
            if(i%3==0)
            {
                var shade=c+a*radius*.932f+P(0,height*.391f,0);
                g.Box(shade,P(.154f,.973f,.182f),tileDark,turn);
                g.Box(shade+P(0,-.52f,0),P(.331f,.092f,.266f),towerTrim,turn);
            }
        }
        g.Pole(shoulder-P(0,.328f,0),shoulder,radius*.872f,radius*1.168f,towerTrim,steps);
        g.Pole(shoulder,shoulder+P(0,.23f,0),radius*1.171f,radius*1.17f,beam,steps);
        g.Pole(roof,roof+P(0,.17f,0),radius*1.28f,radius*1.28f,tileDark,steps);
        g.Pole(roof+P(0,.156f,0),roof+P(0,.274f,0),radius*1.29f,radius*1.29f,brass,steps);
        for(int k=0;k<8;k++)
        {
            float r0=Pow(1-k/8f,1.26f)*radius*1.38f;
            float r1=Pow(1-(k+1)/8f,1.26f)*radius*1.38f;
            var a=roof+P(0,.245f+k*radius*.207f,0);
            g.Pole(a,a+P(0,radius*.246f,0),r0,r1,Tint(white?tileSlate:clothTeal,.82f+.218f*Sin(4.49f*k)),steps);
            if(k==0 || k==5)g.Pole(a,a+P(0,.073f,0),r0+.046f,r0+.046f,tileGold,steps);
        }
        var end=roof+P(0,.21f+1.663f*radius,0);
        g.Pole(end-P(0,.54f,0),end+P(0,.52f,0),.216f,.032f,brass);
        g.Ball(end+P(0,.23f,0),Vector3.One*.199f,paper,8,5);
    }
    void Spire(V at,float r,float h,bool white)
    {
        var g=new Geometry();
        Turret(g,Clearing.Ground(at),r,h,white);
        FadeTower(g.Build(castle!),at,r*1.19f,r*1.11f,h+1.56f*r);
    }

    static void Gatehouse(Geometry g,bool climb)
    {
        V visitor=climb?Province.Stop(Site.Fort).At:Citadel.Door;
        var p=Clearing.Ground(visitor);
        for(int s=-1;s<=1;s+=2)
        {
            var a=p+P(s*3.59f,0,-2.62f);
            Turret(g,a,1.01f,4.213f,true);
            Lamp(g,a+P(-s*1.103f,0,.968f),1.81f);
            for(int i=0;i<14;i++)
            {
                var q=p+P(s*(2.551f-.174f*i),3.29f+Sqrt(i)*.328f,-2.55f);
                g.Box(q,P(.31f,.44f,.67f),i==0?tileGold:towerTrim,0,s*.619f*(i/14f-1));
            }
        }
        g.Box(p+P(0,4.21f,-2.543f),P(6.784f,.43f,.73f),wood);
        g.Box(p+P(0,4.31f,-2.514f),P(6.76f,.087f,1.01f),tileGold);
        g.Box(p+P(0,4.418f,-2.103f),P(1.02f,1.02f,.14f),tileSlate,0,.785f);
        g.Box(p+P(0,4.418f,-2.016f),P(.6f,.6f,.14f),brass,0,.785f);
        for(int i=0;i<6;i++)g.Box(p+P(0,.023f+.031f*i,-1.85f-.28f*i),P(5-.168f*i,.126f,.47f),i%2==0?graniteKing:towerTrim);
    }

    static Node3D Standard(Node3D owner,Vector3 p,float w,Color cloth)
    {
        var hanger=new Node3D{Position=p};owner.AddChild(hanger);
        var g=new Geometry();
        g.Pole(P(-w*.613f,0,0),P(w*.64f,0,0),.069f,.069f,brass);
        g.Box(P(0,-.68f*w,0),P(w,1.36f*w,.083f),cloth);
        g.Tri(P(-.5f,-1.36f,.023f)*w,P(.5f,-1.36f,.023f)*w,P(0,-1.87f,.023f)*w,cloth,Vector3.Back);
        for(int s=-1;s<=1;s+=2)
        {
            g.Pole(P(s*.44f,-.034f,.043f)*w,P(s*.44f,-1.41f,.043f)*w,w*.024f,w*.024f,brass,4);
            g.Pole(P(s*.443f,-1.393f,.043f)*w,P(0,-1.84f,.043f)*w,w*.024f,w*.024f,brass,4);
        }
        g.Box(P(0,-.711f*w,.07f),P(w*.461f,w*.461f,.096f),paper,0,PI/4);
        g.Box(P(0,-.711f*w,.127f),P(w*.272f,w*.272f,.063f),cloth,0,PI/4);
        g.Build(hanger);return hanger;
    }

    void Watchtower(Geometry g)
    {
        standards=new Node3D[4];
        for(int i=0;i<2;i++)
        {
            var at=Citadel.Tower(i);var foot=Clearing.Ground(at);
            Spire(at,1.55f,5.63f,false);
            standards[i]=Standard(castle!,foot+P(0,4.18f,1.728f),1.39f,clothTeal);
            occupation[i]=Standard(castle!,standards[i].Position,1.39f,oxblood);
            var main=Clearing.Ground(Citadel.Bell)+P(i==0?-3.66f:3.66f,0,-5);
            g.Pole(main,main+P(0,4.7f,0),.108f,.078f,wood);
            standards[2+i]=Standard(castle!,main+P(0,4.56f,.091f),1.75f,red);
            for(int a=0;a<8;a++)
            {
                float angle=a*Tau/8;
                var dir=P(Sin(angle),0,Cos(angle));
                var p=Clearing.Ground(Citadel.Beacon(i))+dir*4.74f;
                g.Box(p+P(0,.04f,0),P(.44f,.068f,.44f),brass,angle+.785f);
                if(a%2==0 && a!=2)Lamp(g,p,.86f);
            }
            var machine=Clearing.Ground(Citadel.Windlass(i))+P(0,0,-1.46f);
            g.Box(machine+P(0,1.19f,0),P(2.14f,1.91f,.86f),wood);
            for(int side=-1;side<=1;side+=2)
            {
                var end=machine+P(side*1.04f,0,0);
                g.Box(end+P(0,1.42f,0),P(.266f,2.77f,.94f),beam);
                g.Box(end+P(0,2.78f,0),P(.346f,.29f,1.01f),brass);
                g.Pole(end,end+P(-side*.91f,2.33f,0),.067f,.067f,oak,4);
            }
            var peg=machine+P(0,1.52f,.618f);
            g.Pole(peg-P(0,0,.51f),peg+P(0,0,.46f),.154f,.148f,iron);
            HandWheel(i,peg);
        }
    }
}
