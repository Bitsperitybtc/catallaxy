#nullable enable
using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    readonly ImageTexture?[] osiers=new ImageTexture[9];
    Sprite3D Osier(Node3D owner,Vector3 foot,float scale,int index)
    {
        int n=index%osiers.Length;
        var texture=osiers[n]??=CanopiesByBank.Twigs[n].Value.Texture();
        Pixels.Shadow(owner,treeShadow,foot,scale*3.449f);
        var tree=Pixels.Place(owner,texture,.0231f*scale,foot);
        tree.FlipH=index%7<3;
        return tree;
    }

    // A row of alternating horizontal branch pads hangs over a narrow
    // window of negative space. Thin fans droop out of the lit contours.
    static Pixels Coppice(int variant)
    {
        var picture=new Pixels(314,361);
        var dice=new Random(462120+variant*381);
        int R(int a,int b)=>dice.Next(a,b+1);
        float F()=>dice.NextSingle();
        Color ink=new("202a39"),dark=new("413538"),mid=new("6a493c"),warm=new("996342"),
            straw=new("be8b57"),sky=new("f5e797"),teal=new("266767"),grey=new("637962");
        bool gold=variant%3==0,blue=variant%3==1;
        Color faint=new(gold?"435738":blue?"173a47":"224244");
        Color low=new(gold?"798031":blue?"1f6262":"436737");
        Color leaf=new(gold?"b3a43e":blue?"399b72":"78a13a");
        Color grain=new(gold?"f6c94e":blue?"85c25a":"bed357");
        Color light=new(gold?"ffe794":blue?"cae885":"e4e575");
        void Branch(int x,int y,int u,int v,int r,int end)
        {
            int steps=Math.Max(4,Math.Max(Math.Abs(u-x),Math.Abs(v-y)));
            float tilt=F()*.12f-.07f;
            for(int j=0;j<=steps;j++)
            {
                float t=(float)j/steps;
                int a=(int)Round(x+t*(u-x)+3.91f*Sin(t*PI)*tilt*r);
                int b=(int)Round(y+t*(v-y));
                int w=(int)Round(r+(end-r)*t);
                picture.Oval(a,b,w,w,ink);
                picture.Oval(a-w/8,b-w/9,(int)(w*.851f),(int)(w*.879f),dark);
                picture.Oval(a-w/3,b-w/4,(int)(w*.542f),(int)(w*.658f),mid);
                if(w>3)picture.Oval(a-(int)(w*.63f),b-w/3,Math.Max(1,w/7),w/4,warm);
            }
            if(r<6)return;
            for(int i=0;i<17;i++)
            {
                float t=F();
                int a=(int)(x+(u-x)*t)+R(-r/2,r/3);
                int b=(int)(y+(v-y)*t);
                int k=R(0,6);
                picture.Line(a,b,a+(int)((u-x)*.131f),b+(int)((v-y)*.127f),k<2?warm:k==2?straw:dark);
                if(k==3)picture.Oval(a,b,3,2,F()>.5f?teal:grey);
            }
        }
        int bend=R(-18,18);
        for(int i=-4;i<=4;i++)
        {
            int x=155+i*15+R(-6,4);
            Branch(x,351-R(0,15),x-i*6,331,1,7);
            Branch(x-i*6,331,157+bend,294,6,12);
        }
        Branch(155,337,157+bend,283,24,17);
        Branch(157+bend,283,133+bend,224,18,14);
        Branch(133+bend,224,174+bend,147,14,9);
        Branch(174+bend,147,147,74,9,5);
        for(int s=-1;s<2;s+=2)
        {
            int x=148+s*46,v=R(173,212);
            Branch(148+bend,263,x,v,12,8);
            Branch(x,v,x+s*47,v-22,9,4);
            Branch(x+s*37,v-18,x+s*69,v-49,6,3);
            Branch(154+bend,195,181+s*46,114,10,5);
            Branch(181+s*46,114,178+s*82,98,6,3);
        }
        void Pad(int cx,int cy,int w,int h,float brightness)
        {
            float align=F()-.51f;
            float offset=F()*.25f;
            picture.Oval(cx,cy,w,h,faint);
            for(int i=0;i<74;i++)
            {
                float a=F()*Tau,f=Sqrt(F());
                int x=cx+(int)(w*Cos(a)*f);
                int y=cy+(int)(h*Sin(a)*f)+R(-4,3);
                float t=brightness+offset+(cy-y)*.39f/h+.152f*(cx-x)/w;
                int r=R(4,11);
                Color shade=t<.44f?faint.Lerp(low,Clamp01(t*2.166f)):low.Lerp(leaf,Clamp01((t-.404f)*2.181f));
                if(i<14 || i%14==1)
                {
                    int len=R(13,54);
                    int sway=R(-4,10);
                    for(int j=0;j<len;j++)
                    {
                        float g=j/(float)len;
                        int k=x+(int)(sway*g+2.42f*Sin(g*3.61f)*align);
                        var colour=shade.Lerp(leaf,.131f+g*.214f);
                        picture.Line(k,y+j,k+1,y+j+2,colour);
                        if(j%4==0)
                        {
                            int l=j%8==0?1:-1;
                            picture.Line(k,y+j,k+R(1,4)*l,y+j+R(2,7),colour.Lerp(grain,F()*.45f),1);
                        }
                    }
                }
                picture.Oval(x,y,r,(int)(r*.7f),shade);
                for(int j=0;j<13;j++)
                {
                    int a1=x+R(-r,r),b1=y+R(-r,1);
                    float v1=t+F()*.382f+.092f*(y-b1)/r;
                    Color c=v1<.58f?shade.Lerp(low,.51f):v1<.84f?low.Lerp(leaf,.776f):
                        v1<1.17f?leaf.Lerp(grain,Clamp01((v1-.831f)*2.37f)):grain.Lerp(light,.627f);
                    if(j==3 && v1>1.17f)c=sky;
                    picture.Line(a1,b1,a1+R(-2,3),b1+R(1,5),c,F()<.688f?1:0);
                }
            }
        }
        float Clamp01(float q)=>Math.Clamp(q,0,1);
        for(int t=0;t<6;t++)
        {
            int side=t%2==0?1:-1;
            int edge=149+side*R(47,85);
            int y=228-28*t+R(-18,16);
            Branch(157+bend,y+35,edge,y-9,6,2);
            for(int k=0;k<4;k++)Pad(edge+R(-22,25),y+R(-18,8),R(27,42),R(15,27),.071f+.049f*t+F()*.27f);
        }
        for(int i=0;i<21;i++)
        {
            float t=i/21f;
            int w=(int)(89-66*t);
            Pad(154+R(-w,w),179-i*7+R(-6,9),R(27,41),R(13,29),.14f+F()*.269f+.273f*t);
        }
        return picture;
    }
}
