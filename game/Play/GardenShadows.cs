using Godot;
using System;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    static readonly int[] cottageYaw=[8,-14,-21,23,-23];
    // Modest one-channel ambient shade under permanent objects. No decals
    // above skills, bridges or feet. The sun casts the movable shadows.
    static ImageTexture ContactMap()
    {
        const int scale=12,w=128*scale,h=64*scale;
        byte[] dots=new byte[w*h];
        void Shade(V pos,float width,float depth,float spread,float opacity,float yaw=0)
        {
            float x0=pos.X+32,z0=pos.Y+32;
            float c=Cos(yaw*PI/180),s=Sin(yaw*PI/180);
            float reach=(width+depth)*.5f+spread;
            int left=Math.Max(0,(int)((x0-reach)*scale)),right=Math.Min(w,(int)Ceiling((x0+reach)*scale));
            int top=Math.Max(0,(int)((z0-reach)*scale)),bottom=Math.Min(h,(int)Ceiling((z0+reach)*scale));
            for(int j=top;j<bottom;j++)
            for(int i=left;i<right;i++)
            {
                float u=(i+.5f)/scale-x0,v=(j+.5f)/scale-z0;
                float a=Max(0,Abs(c*u-s*v)-width*.5f),b=Max(0,Abs(s*u+c*v)-depth*.5f);
                float t=Max(0,1-Sqrt(a*a+b*b)/spread);
                float f=opacity*t*t*(2-t);
                ref byte sample=ref dots[j*w+i];
                sample=(byte)Math.Clamp(Round(sample+(255-sample)*f),0,255);
            }
        }
        for(int i=0;i<Province.Homes.Length;i++)
        {
            V center=Province.Homes[i].Center;
            float z=i==4?1.22f:1.55f;
            Shade(center,4.14f*z,3.54f*z,2.77f,.87f,cottageYaw[i]);
            Shade(center,4.31f*z,3.61f*z,.94f,.84f,cottageYaw[i]);
        }
        foreach(var p in new V[]{Orchard,Posies})
        {
            float a=p==Orchard?OrchardYaw:PosiesYaw;
            float rotation=a*180/PI;
            Shade(p,3.48f,1.75f,1.64f,.65f,rotation);
            Shade(p+new V(0,.27f),3.29f,1.19f,.42f,.88f,rotation);
            V Corner(float dx,float dz)=>p+new V(Cos(a)*dx+Sin(a)*dz,Cos(a)*dz-Sin(a)*dx);
            if(p==Orchard)
            {
                Shade(Corner(-1.892f,.718f),.56f,.59f,.61f,.93f);
                Shade(Corner(-1.166f,1.319f),.51f,.54f,.56f,.93f);
                Shade(Corner(-2.141f,-.176f),.64f,.53f,.63f,.93f);
            }
            else
            {
                Shade(Corner(1.933f,.574f),.71f,.67f,.64f,.95f);
                Shade(Corner(1.611f,1.213f),.53f,.5f,.62f,.96f);
                Shade(Corner(1.055f,1.386f),.52f,.47f,.51f,.91f);
                Shade(Corner(-1.589f,1.148f),.67f,.59f,.537f,.95f);
            }
        }
        Shade(Station(Province.Stop(Site.VillageRail).At,false),3.12f,1.34f,.99f,.788f);
        foreach(var p in streetLights)Shade(p,.397f,.327f,.67f,.916f);
        foreach(var p in directions)Shade(p,.33f,.361f,.69f,.859f);
        foreach(var p in new V[]{new(-4.11f,-6.93f),new(2.42f,-6.32f),
            new(19.65f,-5.24f),new(28.3f,-5.05f),Dock})
            Shade(p,.13f,.13f,.57f,.98f);
        foreach(var p in Province.Posts)Shade(p,.23f,.23f,.48f,.94f);
        foreach(var p in Province.Places)
        {
            V at=Origin(p);
            Shade(at,.56f,.6f,1.24f,.89f);
        }
        void Row(float x,float z,int n)
        {
            Shade(new(x+n*.67f,z),n*1.34f,.09f,.48f,.52f);
            for(int i=0;i<=n;i++)Shade(new(x+1.34f*i,z),.13f,.13f,.35f,.86f);
        }
        foreach(var (where,boards) in hedges)Row(where.X,where.Y,boards);
        foreach(var (at,length,width,_) in spans)
        {
            Shade(at,length,width,.979f,.828f);
            for(int i=-1;i<=1;i+=2)
            for(int j=-1;j<=1;j+=2)
                Shade(at+new V(i*(length*.5f+.113f),j*(width*.5f+.033f)),.749f,.599f,.884f,.896f);
        }
        Shade(new(Hub.X,Hub.Z),1.2f,2.36f,1.27f,.76f,WheelYaw*180/PI);
        using var img=Image.CreateFromData(w,h,false,Image.Format.L8,dots);
        return ImageTexture.CreateFromImage(img);
    }
}
