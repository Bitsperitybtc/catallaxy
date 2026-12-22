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

    readonly System.Collections.Generic.List<(MeshInstance3D Plant,V At)> topiary=[];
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
        Color[] flowers=[new("ffe8a3"),new("cee7fa"),new("fffaf0"),new("ff8352")];
        System.Collections.Generic.List<float> blades=[],blooms=[];
        for(int j=0;j<92000;j++)
        {
            float x=R(-78,78),z=R(-36,36);
            if(!GrassPatch(x,z))continue;
            Forest.Tussock(blades,rng,x,z,R(.5f,.85f));
            if(j%19==0 && Drift(x*1.9f,z*1.9f)>.7f)Forest.Bloom(blooms,rng,x,z,j/19);
            if(j%617==0)forest.Plant(castle!,Growth.Bush,P(x,0,z),R(.4f,.75f),j);
        }
        forest.Lawn(castle!,blades,blooms);
        for(int i=0;i<2;i++)
        {
            int side=i==0?-1:1;
            for(int k=0;k<6;k++)
            {
                float x=k%2==0?Citadel.Gate-1.947f:Citadel.Gate+1.944f;
                var site=P(x,0,side*(7.73f+k*1.713f));
                if(k%2==1)Ivy(g,site+P(-.581f,3.464f,0),13);
                else Lamp(g,site,1.143f);
                for(int j=0;j<3;j++)
                    forest.Plant(castle!,Growth.Bush,site+P(R(-.38f,.38f),0,R(-.875f,.875f)),R(.5f,.7f),j+3*k);
            }
            for(int j=0;j<10;j++)
            {
                var s=P(56.86f+(j%3)*1.35f,.036f,side*(12.42f+.847f*j));
                var hedge=forest.Plant(castle!,j%3!=0?Growth.Bush:Growth.Tall,s,.477f+j*.013f,j);
                if(j%3==0)topiary.Add((hedge,new(s.X,s.Z)));
            }
            // Clipped gardens along both banks and the inner cloister.
            foreach(float x in new[]{-72f,-14.5f,7f,44f,61.5f})
            {
                float z=side*(x==7?12.43f:8.659f);
                var a=P(x,.017f,z);
                int type=(int)Abs(x*3)+i;
                var spruce=forest.Plant(castle!,Growth.Tall,a,.6f,type,(new(.13f,.34f,.24f),new(.5f,.7f,.34f)));
                topiary.Add((spruce,new(x,z)));
                g.Pole(a,a+P(0,.173f,0),1.661f,1.713f,rampart,12);
                g.Pole(a+P(0,.16f,0),a+P(0,.193f,0),1.46f,1.46f,moss,12);
                for(int j=0;j<8;j++)
                {
                    var off=P(Cos(j*Tau/8),0,Sin(j*Tau/8));
                    forest.Plant(castle!,Growth.Bush,a+off*1.1f+P(0,.12f,0),.4f+.05f*Cos(87.71f*j),j+type);
                    if(j%2==0)g.Ball(a+off*1.55f+P(0,.322f,0),P(.291f,.23f,.27f),flowers[j/2],7,4);
                }
            }
        }
    }
}
