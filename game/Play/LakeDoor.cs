using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;

internal sealed partial class Joinery
{
    static readonly Color
        chasm=Paint("142341",.528f),silt=Paint("324960",.509f),oyster=Paint("f4edd4",.462f),
        tin=Paint("518093",.518f),waterglass=Paint("66dfd4",.418f),cap=Paint("588a61",.289f),
        copperGreen=Paint("327372",.453f),oldGold=Paint("b47736",.414f);
    internal void LakeDoor(Pitch w)
    {
        if(w.Variant!=0){LakeWing(w.Variant);return;}
        // The tall back runs up into the chalk. Interleave deep courses
        // with the last pieces of a much older, gold-lined waterway.
        Shelf(P(.33f,-.2f,-1.7f),3.857f,1.906f,7.929f,tracery,silt,cap,1);
        Shelf(P(-1.26f,-.2f,-2.337f),2.941f,2.117f,9.383f,chalkBlue,salt,leaves,2);
        Box(0,2.958f,.351f,5.68f,6.273f,1.963f,silt);
        Box(0,2.281f,1.343f,3.966f,4.611f,.137f,chasm);
        const float h=2.081f,r=1.794f;
        Vector3 Point(float angle,float radius,float z)=>P(Cos(angle)*radius,h+Sin(angle)*radius,z);
        const int stones=17;
        for(int i=0;i<stones;i++)
        {
            float a=(i-.011f)*PI/stones,b=(i+1.013f)*PI/stones;
            var near=Point(a,r,2.183f);var far=Point(b,r,2.183f);
            g.Quad(near,far,Point(b,r,1.346f),Point(a,r,1.346f),Tint(inkBlue,R(.62f,.91f)),P(0,h,1.979f)-near);
            bool key=i==8;
            var c=Tint(i%3==2?chalkBlue:clayWhite,R(.868f,1.074f));
            void Voussoir(float lo,float hi,float depth,Color shade)
            {
                var x=Point(a,lo,depth);var y=Point(b,lo,depth);
                var d=Point(a,hi,depth);var e=Point(b,hi,depth);
                var off=P(0,0,-.377f);
                g.Quad(x,y,e,d,shade,Vector3.Back);
                g.Quad(x,d,d+off,x+off,Tint(shade,.746f),x-y);
                g.Quad(d,e,e+off,d+off,Tint(shade,1.13f),d-x);
                g.Quad(x,y,y+off,x+off,Tint(shade,.69f),x-d);
            }
            Voussoir(r-.052f,r+.043f,2.217f,copperGreen);
            Voussoir(r+.041f,r+.137f,2.238f,brass);
            Voussoir(r+.133f,r+.251f,2.169f,inkBlue);
            Voussoir(r+.238f,r+.757f,key?2.387f:2.11f,c);
            Voussoir(r+.741f,r+.891f,2.185f,quartz);
            Voussoir(r+.888f,r+.988f,2.041f,copperGreen);
            var pin=Point((a+b)*.5f,r+.49f,key?2.404f:2.129f);
            if(i%2==0)Nail(pin,.126f,brass);
            else g.Box(pin,P(.215f,.215f,.061f),inlay,0,(a+b)*.5f+PI/4);
        }
        foreach(int s in new[]{-1,1})
        {
            float x=2.298f*s;
            Box(x,1f,1.719f,1.085f,2.283f,1.033f,salt);
            for(int j=0;j<5;j++)Box(x,.186f+.397f*j,2.143f,.981f,.383f,.269f,j%2==0?chalkBlue:clayWhite);
            Box(x,.106f,1.781f,1.127f,.302f,1.273f,tracery);
            Box(x,.333f,1.781f,1.094f,.164f,1.283f,alabaster);
            Line(P(x,.311f,2.203f),P(x,h,2.203f),.31f,copperGreen,10);
            for(int k=-1;k<=1;k+=2)
            {
                var q=P(x+k*.193f,.376f,2.459f);
                Line(q,q+P(0,1.646f,0),.043f,brass);
            }
            Box(x,h-.16f,1.856f,1.13f,.256f,1.378f,alabaster);
            Box(x,h+.056f,1.856f,1.224f,.141f,1.449f,tracery);
            Box(x,h+.174f,1.856f,1.21f,.098f,1.49f,brass);
            var a=P(s*2.557f,3.644f,2.11f);
            Beam(a,a+P(0,.202f,.967f),.194f,inkBlue);
            Beam(a+P(0,-.433f,0),a+P(0,.187f,.742f),.114f,brass);
            Lantern(a+P(0,-.369f,.869f),1.519f,inlay);
            var strand=a+P(-.027f,1.03f,0);
            Tumble(strand,s<0?14:7,s*.042f);
            // The final three scales frame the inverted bell.
            for(int j=0;j<3;j++)
            {
                var q=P(s*(1.093f+.39f*j),4.741f-.161f*j,1.827f-.368f*j);
                g.Pole(q,q+P(.528f*s,.656f,-.119f),.453f,.062f,Tint(inlay,1.11f-.062f*j),5);
                Line(q+P(.03f*s,0,.343f),q+P(.528f*s,.684f,-.019f),.039f,brass);
            }
        }
        // Floor tiles are only a finger above ground at the approach.
        for(int k=0;k<4;k++)
        {
            float width=3.593f+.326f*k;
            Box(0,.044f-.016f*k,2.196f+k*.393f,width,.095f,.391f,k==0?tin:tracery);
            for(int i=-3;i<=3;i++)
                Box(i*width/7,.095f-.016f*k,2.196f+k*.393f,width/7-.019f,.019f,.361f,
                    i==0?poolGreen:Tint(chalkBlue,R(.803f,1.072f)));
        }
        Box(0,4.918f,.824f,5.316f,.559f,1.672f,tracery);
        Shelf(P(1.295f,4.932f,.431f),1.722f,1.152f,1.641f,clayWhite,salt,cap,2);
        Shelf(P(-1.64f,4.612f,.245f),1.773f,1.409f,2.613f,chalkBlue,salt,cap,1);
        Box(0,5.087f,1.816f,1.69f,1.693f,.711f,inkBlue,PI/4);
        Box(0,5.087f,1.891f,1.582f,1.582f,.719f,brass,PI/4);
        Box(0,5.087f,1.944f,1.463f,1.463f,.71f,copperGreen,PI/4);
        BellBloom(P(0,5.101f,2.372f),1);
    }

    // Cast with the mouth facing up. A lily grows around the clapper.
    internal void BellBloom(Vector3 q,float size)
    {
        Vector3 At(float x,float y,float z)=>q+size*P(x,y,z);
        void Girth(float y,float r,float u,float s,Color c)=>g.Pole(At(0,y,0),At(0,u,0),r*size,s*size,c,16);
        Girth(-.694f,.116f,-.467f,.219f,oldGold);
        Girth(-.479f,.247f,-.317f,.402f,brass);
        Girth(-.319f,.401f,.012f,.483f,oldGold);
        Girth(-.217f,.452f,-.164f,.453f,alabaster);
        Girth(.011f,.487f,.211f,.612f,brass);
        Girth(.212f,.619f,.253f,.67f,oldGold);
        Girth(.244f,.673f,.323f,.664f,straw);
        Girth(.324f,.578f,.327f,.578f,inkBlue);
        Line(At(0,.26f,0),At(0,.812f,0),.054f*size,brass);
        for(int i=0;i<8;i++)
        {
            float a=i*PI/4;
            var dir=P(Sin(a),0,Cos(a));var shaft=At(0,.347f,0);
            var tip=shaft+(dir*.399f+P(0,i%2==0?.474f:.238f,0))*size;
            Leaf(shaft,tip,.123f*size,i%2==0?poolGreen:waterglass);
        }
        Nail(At(0,.841f,0),.139f*size,oyster);
        Nail(At(0,-.058f,.473f),.122f*size,waterglass);
    }

    void LakeWing(int s)
    {
        var offset=-s*1.684f;
        for(int i=0;i<5;i++)
        {
            float x=(i-2)*1.12f;
            float peak=5.371f+R(.2f,2.489f)-s*x*.787f;
            Shelf(P(x,-.203f,-1.49f),1.679f,1.723f,peak+1.71f,chalkBlue,salt,cap,(i+2)%3);
            Shelf(P(x,-.169f,.603f),1.436f,1.436f,peak*.822f,clayWhite,salt,leaves,(i+1)%3);
            Shelf(P(x,-.183f,1.921f),1.058f,1.032f,peak*.418f,tracery,silt,cap,i%3);
        }
        // Each side carries a head with the shell of a river fish.
        var seat=P(offset,1.935f,2.347f);
        g.Box(seat,P(1.923f,3.93f,1.421f),chalkBlue,0,-s*.079f);
        g.Box(seat+P(0,1.942f,0),P(2.106f,.29f,1.552f),salt);
        g.Box(seat+P(0,2.136f,0),P(2.189f,.126f,1.579f),oldGold);
        var fish=seat+P(0,1.648f,.853f);
        g.Ball(fish,P(.96f,.843f,.752f),tin,11,7);
        g.Ball(fish+P(0,-.258f,.361f),P(.784f,.587f,.556f),copperGreen,11,6);
        for(int k=-1;k<2;k+=2)
        {
            var eye=fish+P(k*.57f,.112f,.579f);
            Nail(eye,.246f,brass);Nail(eye+P(0,0,.052f),.174f,inkBlue);
            Nail(eye+P(.047f,.039f,.184f),.053f,oyster);
            for(int i=0;i<3;i++)
                g.Pole(fish+P(k*.648f,.401f,-.054f-i*.276f),fish+P(k*(.983f+.166f*i),1.467f-.442f*i,-.319f),
                    .456f,.087f,i==0?inlay:tin,6);
        }
        var snout=fish+P(0,-.381f,.858f);
        Nail(snout,.379f,brass);Nail(snout+P(0,0,.182f),.279f,silt);
        // A shallow catch basin is flush with the ground so there is no
        // obstacle on the path from the bank to the arch.
        var catchment=P(offset,.004f,5.808f);
        Band(catchment,1.234f,.028f,tin,22);
        Band(catchment+P(0,.026f,0),1.099f,.012f,inlay,22);
        for(int i=0;i<18;i++)
        {
            float a=Tau*i/18;
            var step=catchment+P(Sin(a),.046f,Cos(a))*1.174f;
            g.Box(step,P(.401f,.081f,.267f),Tint(i%3==0?chalkBlue:tracery,R(.632f,.978f)),a);
            if(i%3==0)Nail(step+P(0,.055f,0),.044f,brass);
        }
        for(int i=0;i<3;i++)Tumble(seat+P(s*.957f+i*s*.233f,2.155f,.734f),9+i,.042f);
    }
}
