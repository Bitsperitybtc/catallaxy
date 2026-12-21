using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;

internal sealed partial class Joinery
{
    // One room fits inside the exact wall lines of its standing shell.
    // The front sill is left in place, the back wall is seen in elevation.
    static readonly Color curl=Paint("58393e",.711f),plank=Paint("b0734c",.718f),
        turquoise=Paint("29717a",.373f),umberShadow=Paint("3b2b35",.608f),
        parchment=Paint("e5c199",.243f),brickred=Paint("ad5232",.542f);
    const float boards=.028f;
    internal void Parlour(Bellhouse h)
    {
        const float side=Bellhouse.Width,rear=Bellhouse.Depth;
        Box(0,-.078f,0,4.103f,.177f,3.396f,black);
        Floorboards();
        Rug(h);
        // Back wall, bench-high oak panelling, posts and mortised braces.
        Box(0,1.036f,-rear,4.211f,2.088f,.148f,Tint(plaster,.906f));
        for(int i=-12;i<=12;i++)
        {
            float x=i*.154f;
            Box(x,.376f,-1.565f,.151f,.663f,.046f,Tint(cedar,R(.654f,.907f)));
            Box(x-.069f,.404f,-1.536f,.009f,.58f,.014f,oak);
        }
        foreach(float level in new[]{.123f,.687f,.743f,1.924f,2.085f})
            Box(0,level,-1.607f,4.116f,level>.85f?.139f:.058f,.245f,level is >.732f and <.8f?pine:walnut);
        Box(0,2.174f,-rear,4.31f,.066f,.32f,oak);
        foreach(int s in new[]{-1,1})
        {
            float x=s*side;
            for(int j=0;j<4;j++)
            {
                float z=-1.24f+.831f*j;
                float high=2.042f-j*.331f-(j>1?.284f:0);
                if(j==3)high=.443f;
                Box(x,high*.5f,z,.169f,high,.843f,Tint(chalk,.904f));
                Box(x,high-.026f,z,.23f,.112f,.881f,shaft);
                Box(x,high+.041f,z,.246f,.031f,.886f,pine);
                for(int v=0;v<4;v++)
                    Box(x-s*.092f,Min(.253f,high*.44f),z+(v-1.5f)*.203f,.045f,Min(.473f,high-.062f),.2f,Tint(cedar,R(.73f,1)));
                var post=P(x,.04f,z-.393f);
                Beam(post,P(x,high+.051f,z-.393f),.208f,walnut);
                g.Box(post+Vector3.Up*(high+.042f),P(.236f,.043f,.237f),oak);
                g.Box(post+Vector3.Up*(high+.067f),P(.172f,.031f,.178f),pine);
                Nail(post+Vector3.Up*(high+.097f),.039f,brass);
                if(j<2)Beam(post+P(0,high-.764f,0),post+P(0,high-.096f,.623f),.102f,cedar);
            }
            foreach(float k in new[]{1.94f,.712f})
            {
                Box(k*s,1.023f,-1.532f,.139f,2.101f,.14f,shaft);
                Box(k*s-.055f,1.193f,-1.451f,.015f,1.54f,.017f,oak);
                Box(k*s,1.954f,-1.543f,.199f,.104f,.22f,oak);
                Box(k*s,1.804f,-1.547f,.175f,.126f,.187f,cedar);
            }
            // The cut surfaces are finished with brass trunnels.
            float jamb=h.Jamb+.127f;
            float w=side-jamb;
            Box(s*(side+jamb)/2,.144f,rear,w,.306f,.182f,slate);
            Box(s*(side+jamb)/2,.274f,rear,w,.076f,.255f,walnut);
            Box(s*(side+jamb)/2,.325f,rear,w,.043f,.273f,pine);
            foreach(float k in new[]{jamb,side})
            {
                float u=s*k;
                Box(u,.214f,rear,.191f,.461f,.203f,shaft);
                Box(u,.428f,rear,.228f,.086f,.222f,brass);
                Box(u,.491f,rear,.206f,.046f,.199f,oak);
                Nail(P(u,.527f,rear),.047f,straw);
            }
            foreach(int k in new[]{1,2,3})
                Nail(P(s*(jamb+k*w*.25f),.354f,rear),.021f,walnut);
            var bell=P(s*.697f,1.459f,-1.278f);
            Beam(bell+P(0,.281f,-.336f),bell+P(0,.281f,.114f),.061f,walnut);
            Line(bell,bell+P(0,.306f,0),.021f,brass);
            Lantern(bell-P(0,.123f,0),.527f,crest);
        }
        Window(P(0,1.29f,-1.575f),.993f,.741f,true,false);
        for(int i=-2;i<=2;i++)
        {
            float x=i*.187f;
            for(int j=0;j<3;j++)
            {
                var p=P(x,.983f+j*.244f,-1.372f);
                var light=Paint(j==2?"92d9f5":j==1?"cdf1e6":"fff8c5",.103f);
                g.Box(p,P(.166f,.214f,.022f),light);
                Line(p+P(.093f,-.131f,0),p+P(.093f,.122f,0),.016f,oak);
            }
            if(i%2==0)g.Box(P(x,1.362f,-1.353f),P(.077f,.077f,.026f),brass,0,.785f);
        }
        float reach=h.Jamb*2+.154f;
        for(int i=0;i<3;i++)
        {
            float z=1.773f+.181f*i;
            Box(0,.009f,z,reach+i*.144f,.079f-i*.013f,.18f,lintel);
            Box(0,.049f-i*.006f,z,reach-.049f+i*.144f,.014f,.132f,i%2==0?quartz:cream);
            Box(0,.061f-i*.006f,z+.061f,reach-.041f+i*.144f,.012f,.026f,brass);
        }
        foreach(var f in h.Room.Items)Fit(f);
        if(h.Id==HomeId.Mill)FlourMarks();
    }
    void Floorboards()
    {
        // Stagger the ends of the long boards and vary each stroke.
        for(int i=0;i<18;i++)
        {
            float z=(i-8.5f)*.184f;
            float x=-2.003f;
            while(x<1.997f)
            {
                float b=Min(2,x+R(.89f,1.944f));
                if(x< -1.99f && i%4==0)b=x+.584f;
                if(b>1.754f)b=2;
                float mid=(x+b)/2;
                var c=Tint(plank,R(.778f,1f));
                Box(mid,.008f,z,b-x-.005f,.036f,.179f,c);
                Box(mid,.027f,z-.082f,b-x-.004f,.003f,.009f,oak);
                for(int j=0;j<3;j++)
                {
                    float m=R(.12f,.29f)*(b-x);
                    float u=R(x+m,b-m);
                    Box(u,.0271f,z+R(-.078f,.069f),m,.003f,R(.003f,.009f),Tint(c,R(.61f,1.32f)));
                }
                foreach(float end in new[]{x+.045f,b-.045f})
                    Band(P(end,.025f,z+.026f),.012f,.004f,walnut,5);
                x=b;
            }
        }
    }
    void Rug(Bellhouse h)
    {
        bool round=h.Id is HomeId.Herbalist or HomeId.Kiln or HomeId.Gauges;
        Color dye=h.Id switch {
            HomeId.Guild=>Paint("223d66",.27f),HomeId.Lodge=>Paint("38523c",.28f),
            HomeId.Kiln=>Paint("275b6c",.27f),HomeId.Mill=>Paint("983e38",.253f),
            HomeId.Inn=>Paint("8d283c",.27f),_=>Tint(crest,.867f)};
        if(round)
        {
            const int n=36;
            var middle=P(0,.03f,.367f);
            Band(middle,1.099f,.006f,walnut,n);Band(middle,1.064f,.008f,dye,n);
            Band(middle,.867f,.009f,lintel,n);Band(middle,.829f,.012f,dye,n);
            Vector3 Rim(int i,float r)=>middle+P(r*Cos(i*Tau/n),.016f,r*Sin(i*Tau/n));
            for(int i=0;i<n;i+=2)
            {
                g.Quad(Rim(i,.893f),Rim(i-1,.927f),Rim(i,1.037f),Rim(i+1,.927f),i%4==0?brass:straw,Vector3.Up);
                g.Tri(Rim(i,.735f),Rim(i-2,.312f),Rim(i,.223f),Tint(dye,1.27f),Vector3.Up);
                g.Tri(Rim(i,.735f),Rim(i+2,.312f),Rim(i,.223f),Tint(dye,.714f),Vector3.Up);
            }
            return;
        }
        float w=h.Id is HomeId.Guild?1.87f:h.Id==HomeId.Lodge?1.351f:1.04f;
        Box(0,.034f,.279f,w+.122f,.012f,2.31f,walnut);
        Box(0,.041f,.279f,w+.082f,.011f,2.284f,dye);
        for(int s=-1;s<2;s+=2)
        {
            Box(s*(w*.5f-.031f),.047f,.279f,.037f,.004f,2.263f,brass);
            Box(s*(w*.5f-.168f),.047f,.279f,.018f,.004f,2.263f,lintel);
            for(int i=-9;i<=9;i++)
                Box(s*(w*.5f-.093f),.048f,.279f+i*.116f,.061f,.004f,.061f,i%3==0?silk:brass,0,.785f);
        }
        for(int i=-3;i<=3;i++)
        {
            var center=P(0,.049f,.262f+.297f*i);
            g.Box(center,P(.191f,.004f,.191f),Tint(dye,1.351f),PI/4);
            g.Box(center+P(0,.003f,0),P(.099f,.005f,.099f),i%2==0?lintel:Tint(dye,.738f),PI/4);
        }
        for(float x=-w*.5f+.056f;x<w*.5f;x+=.049f)
            Box(x,.041f,1.457f,.031f,.018f,.134f+R(-.041f,.04f),silk);
    }
}
