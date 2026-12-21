using Godot;
using System;
using System.Threading.Tasks;
using static System.Math;
using static Catallaxy.Geometry;

namespace Catallaxy;

// Layered boughs, each shaded independently from the top left.
sealed class Forest
{
    readonly Random rng=new(667);
    readonly ImageTexture[] trees=new ImageTexture[12];
    readonly ImageTexture[] shrubs=new ImageTexture[5];
    readonly ImageTexture shade=Pixels.Shade();
    readonly Node3D root;
    static Pixels[] Masks(Random r)
    {
        Pixels[] art=new Pixels[17];
        for(int i=0;i<12;i++)art[i]=Paint(r,false,i%4);
        for(int i=0;i<5;i++)art[12+i]=Paint(r,true,i%3);
        return art;
    }
    static readonly Lazy<Task<Pixels[]>> templates=new(()=>Task.Run(()=>Masks(new(667))));
    internal static void Prime()=>_ = templates.Value;
    internal Forest(Node3D world,bool shared=false)
    {
        root=world;
        // The small practice grove continues the painter's random sequence
        // for its tree positions. World cells have their own fixed seeds.
        var art=shared?templates.Value.GetAwaiter().GetResult():Masks(rng);
        for(int i=0;i<trees.Length;i++)trees[i]=art[i].Texture();
        for(int i=0;i<shrubs.Length;i++)shrubs[i]=art[trees.Length+i].Texture();
    }

    static Pixels Paint(Random rng,bool bush,int palette)
    {
        int R(int a,int b)=>rng.Next(a,b+1);
        int cx=bush?40:112,cy=bush?60:262;
        var p=new Pixels(2*cx,cy+4);
        Color wood=new("514039"),lit=new("956647"),bark=new("342d31");
        Color low=new("213f3d"),mid=new(new[]{"4c763e","527e4c","657f3a","8d883e"}[palette]),
            high=new(new[]{"a5b84b","93b76a","c3c75e","e3be5b"}[palette]);
        void Limb(int x,int y,int u,int v,int r)
        {
            p.Line(x,y,u,v,bark,r);
            p.Line(x-2,y,u-2,v,wood,r-2);
            p.Line(x-r/2,y,u-r/2,v,lit,r/5);
            for(int i=0;i<5;i++)
            {
                int dx=R(-r,r);
                p.Line(x+dx,y,u+dx,v,R(0,2)==0?lit:bark);
            }
        }
        void Bough(int x,int y,int w,int h,float light)
        {
            var dark=low.Lerp(mid,.18f*light);
            p.Oval(x,y,w,h,dark);
            for(int j=0;j<175;j++)
            {
                double angle=rng.NextDouble()*Math.Tau;
                double r=Sqrt(rng.NextDouble());
                int dx=(int)(Cos(angle)*w*r),dy=(int)(Sin(angle)*h*r);
                float v=Clamp(light+R(-20,17)*.01f-.23f*dx/w-.41f*dy/h,0,1);
                var color=v<.55f?low.Lerp(mid,v/.55f):mid.Lerp(high,(v-.55f)/.45f);
                int u=x+dx,t=y+dy;
                p.Oval(u,t,4,3,color);
                for(int k=0;k<6;k++)
                {
                    int a=u+R(-5,5),b=t+R(-4,3);
                    var leaf=Tint(color,R(82,121)*.01f);
                    p.Line(a,b,a+(k%2==0?2:-2),b-2,leaf);
                    p.Line(a,b+1,a+(k%2==0?2:-2),b-1,leaf);
                }
            }
        }
        if(!bush)
        {
            for(int i=-2;i<=2;i++)Limb(cx+i*17,cy-R(3,10),cx,cy-36,6);
            Limb(cx,cy-13,cx-7,cy-74,16);
            Limb(cx-7,cy-74,cx+3,cy-143,12);
            for(int i=-1;i<=1;i+=2)
            {
                Limb(cx-6,cy-67,cx+i*41,cy-99,8);
                Limb(cx+i*41,cy-99,cx+i*61,cy-150,6);
            }
            for(int i=0;i<30;i++)
            {
                int y=R(48,175),w=y<78?43:68;
                Bough(cx+R(-w,w),y,R(20,33),R(15,26),.16f);
            }
            for(int j=0;j<5;j++)
            {
                int w=68-j*j*3;
                for(int i=-w;i<=w;i+=R(19,31))
                    Bough(cx+i,161-j*31+R(-13,13),R(22,35),R(15,25),.28f+j*.094f+R(-10,10)*.01f);
            }
        }
        else
        {
            for(int j=0;j<9;j++)
                Bough(cx+R(-16,16),42-j*3,R(10,17),R(7,11),.26f+j*.054f);
        }
        return p;
    }
    internal Sprite3D Foliage(Node3D region,Vector3 foot,float scale,int index,bool bush)
    {
        Pixels.Shadow(region,shade,foot,(bush?1.13f:2.65f)*scale);
        var set=bush?shrubs:trees;
        var sprite=Pixels.Place(region,set[index%set.Length],scale*(bush?.027f:.023f),foot);
        sprite.FlipH=index%7<3;
        return sprite;
    }
    internal void Tree(float x,float z,float s)
    {
        var foot=P(x,.03f,z);
        Pixels.Shadow(root,shade,foot,2.7f*s);
        Pixels.Place(root,trees[rng.Next(trees.Length)],s*.023f,foot).FlipH=rng.Next(2)==0;
    }
    internal void Bush(Vector3 at,float s)
    {
        Pixels.Shadow(root,shade,at,1.3f*s);
        Pixels.Place(root,shrubs[rng.Next(shrubs.Length)],s*.027f,at).FlipH=rng.Next(2)==0;
    }
}
