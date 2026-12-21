using System;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    void Causeways()
    {
        int season=0;
        foreach(var p in Bellvale.Piers)
        {
            var j=new Joinery(House.Boats);
            var mid=(p.Start+p.End)*.5f;
            var span=j.Plankway(world,p.Length,p.HalfWidth,season++);
            span.Rotation=P(0,Atan2(-p.Along.Y,p.Along.X),0);
            var material=Dress(span,mid,false,.833f);
            material.SetShaderParameter("curb",.239f);
            material.SetShaderParameter("floating",true);
            faces.Add(new(material,mid,.61f,V.Abs(p.End-p.Start)*.5f+new V(1.47f)));
        }
    }
}

internal sealed partial class Joinery
{
    internal MeshInstance3D Plankway(Node3D owner,float length,float width,int index)
    {
        var plank=Paint("b27c52",.644f);
        var old=Paint("74604c",.712f);var wash=Paint("52736a",.612f);
        float lo=-length/2,hi=length/2;
        float age=.0038f*(index%5);
        if(index>=8)age=.007f+.009f*(index-8);
        // Rounded ends match the union of the capsules at a bend.
        int n=(int)Round((length+2*width)/.286f);
        float pitch=(length+2*width)/n;
        for(int i=0;i<n;i++)
        {
            float x=lo-width+(i+.5f)*pitch;
            float dx=Max(0,Abs(x)-hi);
            float w=Sqrt(Max(0,width*width-dx*dx));
            float y=R(.041f,.058f)+age+Cos(x*5.31f)*.003f;
            float stain=i<5||i>=n-5?.89f:1;
            var wood=Tint(i%9==0?old:plank,R(.83f,1.1f)*stain);
            Box(x,y,0,pitch-.011f,.082f,w*2+R(.035f,.138f),wood);
            Box(x-pitch*.424f,y+.043f,0,.021f,.007f,2*w,Tint(wood,1.19f));
            for(int j=0;j<4;j++)
            {
                float z=R(-.66f,.66f)*w;
                Box(x+R(-.37f,.37f)*pitch,y+.042f,z,.021f,.004f,w*R(.12f,.58f),Tint(wood,R(.59f,.86f)));
            }
            if(dx>0)continue;
            for(int s=-1;s<2;s+=2)
            {
                Box(x,y+.045f,s*(width-.143f),.059f,.017f,.051f,ash,0,.086f);
                if(i%3==0)Box(x,y+.047f,s*(width-.232f),.034f,.006f,.049f,brass);
            }
        }
        for(int s=-1;s<2;s+=2)
        {
            Box(0,.026f,s*(width-.199f),length,.073f,.263f,umber);
            if(length<3 || index>=8)continue;
            int m=Math.Max(1,(int)Round(length/2.95f));
            Vector3 last=default;
            for(int j=0;j<=m;j++)
            {
                float x=(.5f*length-.5f)*(2f*j/m-1),height=R(.64f,.96f);
                var a=P(x,-.084f,s*(width+.013f));
                if(s==-1 && j==1 && m>2)
                {
                    LampPost(a,1.79f);
                    last=default;
                    continue;
                }
                var head=a+Vector3.Up*height;
                Line(a,head,.116f,old,7);
                Band(a,.167f,.32f,wash);
                Band(head,.134f,.067f,plank,7);
                for(int l=1;l<4;l++)Band(head-P(0,.038f*l+.086f,0),.142f,.034f,l==1?oak:pine);
                var tied=head-P(0,.19f,0);
                if(last!=default && (index+3*j+s)%3!=0)
                {
                    var q=last;
                    for(int i=1;i<=9;i++)
                    {
                        float t=i/9f;
                        var r=last.Lerp(tied,t)-P(0,.167f*Sin(t*PI),0);
                        Line(q,r,.03f,i%2==1?oak:pine,5);
                        q=r;
                    }
                }
                last=tied;
            }
        }
        return Place(owner);
    }
}
