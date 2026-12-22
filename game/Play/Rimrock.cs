using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    readonly bool[] builtEdge=new bool[Bellvale.Outline.Points.Length];
    void Headlands(V visitor)
    {
        if(visitor.X is >213 or <-160 || visitor.Y is >140 or <-144)return;
        var rim=Bellvale.Outline.Points;
        bool used=false;
        for(int i=0;i<rim.Length;i++)
        {
            if(builtEdge[i])continue;
            var a=rim[i];var b=rim[(i+1)%rim.Length];
            // Open water and the continuation into the old forest.
            if(a.X>=Bellvale.Join && b.X>=Bellvale.Join ||
                a.Y>41 && b.Y>41 && a.X is >-96 and <98 && b.X is >-96 and <98)
            {builtEdge[i]=true;continue;}
            var d=b-a;
            var mid=(a+b)*.5f;
            float limit=34+.5f*d.Length();
            float gap=V.DistanceSquared(mid,visitor);
            if(gap>61*61 || gap>limit*limit && used)continue;
            builtEdge[i]=true;used=true;
            bool spring=mid.Y< -71 && mid.X is >-61 and <93;
            bool warm=mid.X< -79 && mid.Y> -70;
            int edge=i;
            Raise(mid,limit,()=>
            {
                var j=new Joinery(spring?House.Gauges:warm?House.Mill:House.Herbalist);
                j.Headland(d.Length(),edge,spring,warm,mid.Y>36);
                return ()=>WallFinish(j,mid,V.Abs(d)*.5f+new V(7.7f),Atan2(-d.Y,d.X),1.116f,.412f);
            });
        }
    }
}

internal sealed partial class Joinery
{
    internal void Headland(float length,int index,bool pale,bool warm,bool inlandSea)
    {
        var tone=Paint(pale?"bcc3be":warm?"9d846c":"65747d",.546f);
        var top=Paint(pale?"b4ce93":warm?"aeb453":"6fa35f",.283f);
        var shadow=Paint(pale?"6d8789":warm?"67514b":"415158",.537f);
        int n=(int)Ceiling(length/2.64f);
        float step=length/n;
        for(int i=0;i<(index*161%61);i++)R(0,1);
        for(int i=0;i<n;i++)
        {
            float x=(i-(n-1)*.5f)*step;
            float spike=(pale?4.7f:inlandSea?1.191f:2.581f)+.947f*Cos((i+index)*1.269f)+R(.137f,.929f);
            float peak=Max(spike,.883f);
            // The rock is taller away from the floor. Sand, broken slabs
            // and damp turf vary the foot of the same continuous escarpment.
            var lower=P(x,-.136f,-2.16f);
            Shelf(lower,step*R(.748f,.877f),2.02f,peak,tone,shadow,top,i%3);
            Shelf(lower+P(R(-.62f,.72f),0,-3.29f),step*1.288f,3.073f,peak*1.32f+R(.37f,1.724f),
                Tint(tone,.92f),shadow,Tint(top,.679f),1);
            for(int j=0;j<4;j++)
            {
                var stone=P(x+R(-step*.532f,step*.542f),.021f,R(-.341f,.081f));
                float r=R(.13f,.529f);
                g.Ball(stone,P(r*1.33f,r,r*.75f),Tint(tone,R(.64f,1.04f)),6,4);
                if(j%2==1)
                {
                    var q=stone+P(0,r*.32f,.242f);
                    for(int t=0;t<6;t++)
                        Leaf(q,q+P(R(-.401f,.381f),R(.311f,.734f),R(.05f,.223f)),R(.083f,.153f),t%3==0?leaves:fern);
                }
            }
        }
        // Close off the little gap under a concave corner.
        g.Box(P(0,.271f,-1.426f),P(length+.179f,.674f,2.994f),shadow);
    }

    void Shelf(Vector3 p,float w,float d,float height,Color stone,Color shade,Color moss,int step)
    {
        const int n=9;
        Span<Vector3> loop=stackalloc Vector3[n];
        for(int i=0;i<n;i++)
        {
            float a=Tau*i/n+R(-.127f,.131f);
            float s=R(.914f,1.08f);
            loop[i]=P(Sin(a)*w*s,0,Cos(a)*d*s);
        }
        var slope=P(R(-.283f,.274f),0,-R(.061f,.376f));
        Vector3 last=p;
        float oldRadius=1.114f;
        Span<float> band=stackalloc float[]{.177f,.494f,.528f,.831f,.922f,.984f,1f};
        Span<float> size=stackalloc float[]{1.045f,.976f,1,.903f,.805f,.752f,.689f};
        var light=Tint(stone,1.213f);
        for(int k=0;k<band.Length;k++)
        {
            float f=band[k];
            var next=p+slope*f+Vector3.Up*height*f;
            float rad=size[k]*(1-.021f*step);
            for(int i=0;i<loop.Length;i++)
            {
                Vector3 a=loop[i],b=loop[(i+1)%n];
                float f1=R(.91f,1.086f);
                var color=k switch{0=>shade,2=>Tint(shade,1.184f),4=>light,5=>moss,6=>Tint(moss,1.163f),_=>stone};
                g.Quad(last+a*oldRadius,last+b*oldRadius,next+b*rad,next+a*rad,Tint(color,f1),a+b+Vector3.Up*.17f);
                if(k==band.Length-1)
                {
                    var r=next+a*rad;
                    g.Tri(next+Vector3.Up*.124f,r,next+b*rad,Tint(moss,R(.859f,1.193f)),Vector3.Up);
                    if(i%3==0)
                    {
                        for(int j=0;j<5;j++)Leaf(r,r+P(R(-.31f,.41f),R(.137f,.567f),R(-.17f,.27f)),.093f,j%2==0?leaves:sprout);
                        if(i==0 && step!=1)Blossom(r+P(0,.309f,.11f),.141f,petals[step]);
                    }
                }
            }
            last=next;oldRadius=rad;
        }
        // Lip, striations and the ragged cap share the same ring. Offset
        // strands to either side of the seam so they overhang the ledge.
        for(int i=-1;i<=1;i++)
        {
            var side=loop[(i+n)%n];
            var rim=last+side*oldRadius;
            var q=rim+Vector3.Up*.039f;
            for(int k=0;k<8;k++)
            {
                var off=q+P(R(-.402f,.353f),.021f,-R(.103f,.608f));
                Leaf(off,off+P(R(-.51f,.363f),R(.168f,.682f),R(-.26f,.26f)),R(.083f,.148f),k%3==0?leaves:fern);
            }
            if(i==0 && step==2)
            {
                var crown=p+side*.41f+slope+Vector3.Up*height;
                g.Ball(crown,P(.827f,.501f,.781f),Tint(fern,1.089f),9,5);
                g.Ball(crown+P(-.691f,0,.063f),P(.674f,.411f,.578f),leaves,7,5);
                g.Ball(crown+P(.681f,-.044f,.017f),P(.76f,.304f,.71f),moss,7,5);
            }
            if((step==0 && i!=-1) || step==1 && i==0)continue;
            var branch=q;
            int links=step==2?11:7;
            for(int j=0;j<links;j++)
            {
                float f=(j+1f)/links;
                var m=p+slope*(1-f*.47f)+side*(.756f+.371f*Pow(f,.424f));
                m+=P(.146f*Sin(6.41f*f),height*(1-.492f*f),.165f);
                Line(branch,m,.039f,fern);
                Leaf(branch,branch+P(j%2==0?-.283f:.238f,-.279f,.154f),.196f,j%3==0?sprout:leaves);
                branch=m;
            }
        }
    }
}
