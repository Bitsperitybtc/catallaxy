using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using static System.Math;
using static Catallaxy.Geometry;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    // Draw the pixels of a species once. Only the scene thread uploads
    // textures. Closing a window midway through drawing leaves no nodes.
    static class CanopiesByBank
    {
        static Lazy<Pixels>[] Series(int count,Func<int,Pixels> brush)
            =>Enumerable.Range(0,count).Select(i=>new Lazy<Pixels>(()=>brush(i))).ToArray();
        internal static readonly Lazy<Pixels>[] Needles=Series(10,Fir),Willow=Series(6,Canopy),
            Twigs=Series(9,Coppice),Orchard=Series(12,TrainedApple);
        internal static void Prime()
        {
            foreach(var series in new[]{Needles,Twigs,Orchard,Willow})
                Parallel.For(0,series.Length,new ParallelOptions{MaxDegreeOfParallelism=3},i=>{_ = series[i].Value;});
        }
    }

    readonly ImageTexture?[] conifers=new ImageTexture[10];
    readonly ImageTexture?[] willows=new ImageTexture[6];
    readonly ImageTexture treeShadow=Pixels.Shade();
    Sprite3D Treeline(Node3D owner,Vector3 foot,float scale,int index,bool high)
    {
        bool trunk=!high && index%4!=0;
        var list=trunk?willows:conifers;
        int n=trunk?index%list.Length:index%5+(high?5:0);
        var texture=list[n]??=(trunk?CanopiesByBank.Willow:CanopiesByBank.Needles)[n].Value.Texture();
        Pixels.Shadow(owner,treeShadow,foot,scale*(trunk?3.5f:2.6f));
        var s=Pixels.Place(owner,texture,(trunk?.023f:.022f)*scale,foot);
        s.FlipH=index%9<4;
        return s;
    }

    // One bark stroke and many branchlets, shaded independently. The top
    // face catches sky light, the bands below each limb stay blue.
    static Pixels Fir(int kind)
    {
        var p=new Pixels(222,351);
        var dice=new Random(399123+kind);
        int R(int a,int b)=>dice.Next(a,b+1);
        bool snow=kind>=5;
        int offset=R(-11,11);
        Color wood=new("664644"),shine=new("c99763"),bark=new("282635"),
            deep=new(snow?"293856":"132f40"),middle=new(snow?"416273":"276262"),
            high=new(snow?"688884":"5f9860"),frost=new(snow?"c5dbea":"9fc786");
        float lean=offset/320f;
        void Branch(int x,int y,int u,int v,int w)
        {
            p.Line(x,y,u,v,bark,w);
            p.Line(x-1,y,u-1,v,wood,Max(1,w-2));
            p.Line(x-w/2,y,u-w/2,v,Tint(shine,.66f),w/5);
        }
        Branch(111,340,111+offset,45,8);
        for(int i=-2;i<=2;i++)Branch(111,321,111+i*10,345-Abs(i)*2,3);
        for(int i=0;i<60;i++)
        {
            int dx=R(-24,24),dy=351-R(0,12)+Abs(dx)/6;
            p.Oval(111+dx,dy,R(2,9),R(1,5),Tint(snow?frost:middle,R(49,87)*.01f));
        }
        for(int band=0;band<15;band++)
        {
            int y=265-band*17;
            int x=111+(int)((335-y)*lean);
            int spread=(int)(80*Pow(y/265f,.75))+4;
            int count=band<12?12:9;
            for(int j=0;j<count;j++)
            {
                double a=(j+.37*band)*Tau/count;
                double length=spread*R(80,115)/100;
                int dx=(int)(Cos(a)*length);
                int dz=(int)(Sin(a)*length*.3+R(2,13));
                float light=Clamp(.29f+band*.032f-dx/(float)spread*.192f+.136f*(float)Sin(a),.04f,.93f);
                int h=R(18,30);
                Branch(x,y-9,x+dx,y+dz,2);
                for(int k=0;k<98;k++)
                {
                    float t=(float)Sqrt(dice.NextDouble());
                    int u=x+(int)(dx*t)+R(-6,6),v=y+(int)(dz*t-10*(1-t));
                    int w=(int)Round(h*(1-.59*t)*R(23,103)*.01);
                    float col=Clamp(light+R(-14,12)*.01f,.03f,1);
                    var mid=col<.48f?deep.Lerp(middle,col*2):middle.Lerp(high,(col-.48f)*2);
                    var lit=snow?frost.Lerp(Colors.White,col*.57f):mid.Lerp(frost,.34f);
                    p.Line(u,v,u+Math.Sign(dx)*6,v+w,deep,2);
                    p.Line(u,v-3,u+Math.Sign(dx)*6,v+w-4,mid,2);
                    if(k%3==0 || snow)
                    {
                        var color=snow?middle.Lerp(lit,R(16,87)*.01f):Tint(lit,R(63,104)*.01f);
                        p.Line(u,v+1,u+R(-3,4),v-R(2,7),color,2);
                    }
                }
            }
        }
        for(int i=0;i<34;i++)
        {
            int y=R(5,34);
            int x=111+offset+R(-3,3);
            p.Line(x,y,x+R(-10,10),y+11,Tint(snow?frost:high,R(79,107)*.01f),1);
        }
        return p;
    }

    static Pixels Canopy(int kind)
    {
        var p=new Pixels(313,369);
        var dice=new Random(62711+kind*181);
        int R(int a,int b)=>dice.Next(a,b+1);
        Color deep=new("182939"),bark=new("45353c"),lit=new("8c5c49"),moss=new("61744b"),
            low=new("122a3a"),middle=new(new[]{"226462","255354","305148","134c4b","264254","4a634f"}[kind]),
            peak=new(new[]{"91b76b","5fad82","82a863","98c977","739495","a4c65f"}[kind]);
        int lean=R(-19,19);
        void Stroke(int x,int y,int x1,int y1,int w)
        {
            p.Line(x,y,x1,y1,deep,w+1);
            p.Line(x-2,y,x1-2,y1,bark,w-2);
            for(int i=0;i<w;i++)
            {
                int a=R(-w+1,w-1);
                var color=a< -w/3?lit:bark.Lerp(deep,R(0,83)*.01f);
                p.Line(x+a,y,x1+a,y1,Tint(color,R(54,118)*.01f),R(1,2));
            }
        }
        void Leaves(int x,int y,int width,int h,float l)
        {
            p.Oval(x,y,width,h,low);
            for(int i=0;i<335;i++)
            {
                double a=R(0,630)*.01,r=Sqrt(dice.NextDouble());
                int u=(int)(width*Cos(a)*r),v=(int)(h*Sin(a)*r);
                float t=Clamp(l+R(-17,11)*.01f-.249f*u/width-.38f*v/h,0,1.08f);
                var c=t<.51?low.Lerp(middle,t*1.95f):middle.Lerp(peak,1.96f*(t-.51f));
                p.Oval(x+u,y+v,R(4,8),R(2,5),c);
                for(int j=0;j<7;j++)
                {
                    int s=x+u+R(-6,6),z=y+v+R(-4,4);
                    var bud=Tint(c,R(71,130)*.01f);
                    p.Line(s,z,s+R(-5,5),z-R(1,4),bud,1);
                }
            }
        }
        for(int i=-3;i<=3;i++)
        {
            int x=156+i*19;
            Stroke(x,351-R(0,10),156+i*7,312+R(-7,12),11);
            Stroke(x,351-R(0,11),x+R(-26,30),360+R(-4,6),4);
        }
        Stroke(156,333,141,249,25);Stroke(141,250,156+lean,156,22);
        for(int k=0;k<33;k++)
        {
            int dx=R(-21,11);
            p.Line(156+dx,313,143+dx,249,Tint(moss,R(43,83)*.01f),R(1,2));
            int x=156+R(-54,54);
            int y=345+R(-7,12);
            p.Oval(x,y,R(4,17),R(3,8),Tint(low,R(65,118)*.01f));
            for(int j=0;j<20;j++)
            {
                int a=x+R(-9,9),b=y+R(-7,4);
                p.Line(a,b,a+R(-5,5),b-R(1,5),Tint(moss,R(49,117)*.01f),1);
            }
        }
        for(int i=-1;i<=1;i+=2)
        {
            Stroke(152,223,150+68*i,202,13);
            Stroke(150+68*i,202,155+101*i,119,9);
            Stroke(156,186,154+55*i,113,14);
            for(int j=0;j<7;j++)
            {
                int x=156+R(44,118)*i, y=R(119,176);
                int length=R(46,111);
                float phase=R(0,64)*.1f;
                for(int n=0;n<length;n++)
                {
                    int a=x+(int)Round(4*Sin(phase+n*.083));
                    p.Dot(a,y+n,middle);
                    if(n%7==1)p.Line(a,y+n,a+R(-6,6),y+n+R(2,7),
                        Tint(peak,R(46,86)*.01f),R(1,2));
                    if(n==length-1 && j%2==0)p.Oval(a,y+n,1,2,new("e7dd88"));
                }
            }
        }
        for(int i=0;i<25;i++)Leaves(156+R(-90,90),R(100,154),R(25,42),R(12,26),.146f);
        for(int layer=0;layer<5;layer++)
        {
            int w=105-layer*layer*4;
            for(int i=-w;i<=w;i+=R(19,31))
                Leaves(156+lean/2+i,158-30*layer+R(0,14),R(28,42),R(22,35),.24f+.091f*layer);
        }
        return p;
    }
}
