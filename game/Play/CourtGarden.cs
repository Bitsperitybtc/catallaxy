using System;
using Godot;
using static System.MathF;
using static Catallaxy.Geometry;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    static void KingBridge(Geometry g)
    {
        var p=P(Citadel.Water,0,0);
        const float span=12.18f;
        g.Box(p-P(0,.098f,0),P(span,.23f,13.69f),graniteKing);
        // Fitted horizontal stone courses with a central medallion. The floor
        // is only a finger above ground so combat decals stay readable.
        var deck=new Color("a79686");
        for(int j=0;j<20;j++)
        for(int i=0;i<10;i++)
        {
            float x=(i-4.5f)*1.21f,z=(j-9.5f)*.644f;
            float k=.941f+.084f*Cos(311*j+43.26f*i);
            g.Box(p+P(x,.004f,z),P(1.184f,.043f,.624f),Tint(i==1 || i==8?towerTrim:deck,k));
        }
        for(int s=-1;s<=1;s+=2)
        {
            var border=p+P(0,.054f,s*6.44f);
            g.Box(border,P(span,.142f,.585f),iron);
            g.Box(p+P(0,.042f,s*5.673f),P(span,.018f,.176f),brass);
            for(int j=0;j<=8;j++)
            {
                var a=border+P(-6.07f+1.516f*j,0,0);
                g.Box(a+P(0,.395f,0),P(.413f,.786f,.646f),rampart);
                g.Box(a+P(0,.83f,0),P(.532f,.17f,.719f),towerTrim);
                if(j%4==0)Lamp(g,a+P(0,.776f,0),j==4?1.31f:.924f);
                else g.Box(a+P(0,1.016f,0),P(.219f,.226f,.239f),tileGold,0,.785f);
                if(j<8)
                {
                    for(int i=0;i<3;i++)
                    {
                        var b=a+P(.757f,.136f+.198f*i,0);
                        g.Box(b,P(1.197f,.18f,.469f),i==2?towerTrim:graniteKing);
                    }
                }
            }
        }
        for(int i=0;i<64;i++)
        {
            Vector3 R(int j,float r)=>p+P(Sin(j*Tau/64)*r,.042f,Cos(j*Tau/64)*r);
            g.Quad(R(i,3.54f),R(i+1,3.54f),R(i+1,3.88f),R(i,3.88f),i%4==0?tileGold:graniteKing,Vector3.Up);
            g.Quad(R(i,3.86f),R(i+1,3.86f),R(i+1,3.95f),R(i,3.95f),brass,Vector3.Up);
            if(i%8==0)
            {
                g.Tri(R(i,3.24f),R(i+1,1.18f),R(i,0),tileGold,Vector3.Up);
                g.Tri(R(i,3.24f),R(i-1,1.18f),R(i,0),towerTrim,Vector3.Up);
            }
        }
    }

    readonly System.Collections.Generic.List<(Sprite3D Plant,V At)> topiary=[];
    static bool GrassPatch(float x,float z)
    {
        if(Abs(x-Citadel.Water)<6.285f || Abs(x-Citadel.Gate)<2.023f)return false;
        if(Abs(z)<4.239f || Abs(Abs(z)-Citadel.Stream)<3.026f && x<6)return false;
        if(Abs(x+51)<3.51f || Abs(x-1)<3.74f || Abs(x-36)<4.6f)return false;
        var q=new V(x,z);
        if(V.DistanceSquared(q,Citadel.Bell)<100 || V.DistanceSquared(q,Citadel.North)<59 ||
           V.DistanceSquared(q,Citadel.South)<59 || V.DistanceSquared(q,Citadel.Hidden)<7)return false;
        return Citadel.Floor(q,Access.All);
    }
    void CourtGarden(Geometry g)
    {
        var rng=new Random(58215);
        float R(float a,float b)=>a+(b-a)*rng.NextSingle();
        var meadow=new Geometry();
        Color[] flowers=[new("ffe8a3"),new("cee7fa"),new("fffaf0"),new("ff8352")];
        for(int j=0;j<16359;j++)
        {
            float x=R(-76,76),z=R(-35,35);
            if(!GrassPatch(x,z))continue;
            var col=new Color((j%3) switch {0=>"7e9849",1=>"546e43",_=>"a8b747"});
            var a=P(x,.03f,z);
            for(int s=-1;s<=1;s+=2)
                meadow.Tri(a+P(.031f,0,0),a-P(.031f,0,0),a+P(s*.126f,R(.092f,.26f),-.063f),col,P(0,1,1));
            if(j%23==0)
            {
                for(int l=0;l<9;l++)
                {
                    var q=a+P(R(-.62f,.62f),R(.06f,.28f),R(-.44f,.44f));
                    meadow.Quad(q+P(-.056f,0,0),q+P(0,.087f,0),q+P(.07f,0,0),q+P(0,-.077f,0),flowers[j%4],P(0,1,1));
                }
            }
            if(j%103==0)forest.Foliage(castle!,a,R(.44f,.86f),j,true);
        }
        meadow.Build(castle!,false);
        for(int i=0;i<2;i++)
        {
            int side=i==0?-1:1;
            var baseAt=Citadel.Tower(i);
            Pixels.Shadow(castle!,treeShadow,Clearing.Ground(baseAt),3.7f);
            for(int k=0;k<6;k++)
            {
                float x=k%2==0?Citadel.Gate-1.947f:Citadel.Gate+1.944f;
                var site=P(x,0,side*(7.73f+k*1.713f));
                if(k%2==1)Ivy(g,site+P(-.581f,3.464f,0),13);
                else Lamp(g,site,1.143f);
                for(int j=0;j<3;j++)
                    forest.Foliage(castle!,site+P(R(-.38f,.38f),.01f,R(-.875f,.875f)),R(.686f,.942f),j+3*k,true);
            }
            for(int j=0;j<10;j++)
            {
                var s=P(56.86f+(j%3)*1.35f,.036f,side*(12.42f+.847f*j));
                var hedge=forest.Foliage(castle!,s,.477f+j*.013f,j,j%3!=0);
                if(j%3==0)topiary.Add((hedge,new(s.X,s.Z)));
            }
            // Clipped gardens along both banks and the inner cloister.
            foreach(float x in new[]{-72f,-14.5f,7f,44f,61.5f})
            {
                float z=side*(x==7?12.43f:8.659f);
                var a=P(x,.017f,z);
                int type=(int)Abs(x*3)+i;
                var spruce=forest.Foliage(castle!,a,.619f,type,false);
                topiary.Add((spruce,new(x,z)));spruce.Modulate=new Color("c9e6be");
                g.Pole(a,a+P(0,.173f,0),1.661f,1.713f,rampart,12);
                g.Pole(a+P(0,.16f,0),a+P(0,.193f,0),1.46f,1.46f,moss,12);
                for(int j=0;j<8;j++)
                {
                    var off=P(Cos(j*Tau/8),0,Sin(j*Tau/8));
                    forest.Foliage(castle!,a+off*1.153f,.543f+.061f*Cos(87.71f*j),j+type,true);
                    if(j%2==0)g.Ball(a+off*1.55f+P(0,.322f,0),P(.291f,.23f,.27f),flowers[j/2],7,4);
                }
            }
        }
    }
}
