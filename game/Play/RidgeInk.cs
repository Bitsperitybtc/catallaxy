using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    // One small distance field for the entire pass. Rocks, grass, route
    // stones and the fragment brush read the same continuous path.
    static class Pass
    {
        const int Unit=8;
        public const int Width=154*Unit,Height=54*Unit;
        static readonly V min=new(631,-25);
        public static readonly byte[] Distance=Engrave();
        static byte[] Engrave()
        {
            var bytes=new byte[Width*Height];
            Array.Fill(bytes,(byte)255);
            var path=Switchbacks.High;
            for(int i=1;i<path.Length;i++)
            {
                V a=(path[i-1]-min)*Unit,b=(path[i]-min)*Unit;
                var d=b-a;
                int x0=Math.Max(0,(int)Min(a.X,b.X)-6*Unit);
                int y0=Math.Max(0,(int)Min(a.Y,b.Y)-6*Unit);
                int x1=Math.Min(Width-1,(int)Max(a.X,b.X)+6*Unit);
                int y1=Math.Min(Height-1,(int)Max(a.Y,b.Y)+6*Unit);
                for(int y=y0;y<=y1;y++)
                for(int x=x0;x<=x1;x++)
                {
                    var p=new V(x+.5f,y+.5f)-a;
                    float along=Math.Clamp(V.Dot(p,d)/d.LengthSquared(),0,1);
                    float v=(p-along*d).Length()*255/(6*Unit);
                    int cell=y*Width+x;
                    if(v<bytes[cell])bytes[cell]=(byte)v;
                }
            }
            return bytes;
        }

        public static void Bind(ShaderMaterial material)
        {
            var mask=ImageTexture.CreateFromImage(Image.CreateFromData(Width,Height,false,Image.Format.R8,Distance));
            material.SetShaderParameter("switchbacks",mask);
            material.SetShaderParameter("survey",new Vector4(min.X,min.Y,Width/(float)Unit,Height/(float)Unit));
        }
        public static float Gap(float x,float z)
        {
            if(x<min.X || z<min.Y)return 99;
            int ix=(int)((x-min.X)*Unit),iz=(int)((z-min.Y)*Unit);
            return ix>=Width || iz>=Height?99:Distance[iz*Width+ix]*(6/255f);
        }
    }

    static void Waypost(Geometry g,V at,float height,float yaw,Color colour)
    {
        var foot=Clearing.Ground(at);
        var cap=foot+Vector3.Up*height;
        g.Pole(foot,cap,.076f,.048f,beam,6);
        for(int i=0;i<3;i++)
        {
            var a=foot+P(.044f*Sin(i),.155f*i,.013f*i);
            g.Ball(a,P(.39f-i*.073f,.15f,.271f-i*.041f),Tint(granite,.97f+i*.17f),7,4);
        }
        g.Ball(cap,P(.077f,.084f,.077f),brass,5,4);
        var basis=Basis.FromEuler(P(0,yaw,.156f));
        Vector3 Pos(float x,float h,float z)=>cap+basis*P(x,-h,z);
        var last=Pos(0,.067f,0);
        var bottom=Pos(0,.584f,0);
        for(int i=1;i<=9;i++)
        {
            float wave=.106f*Sin(i*.93f);
            var a=Pos(.101f*i,.071f+.022f*Sin(i*1.12f),wave);
            var b=Pos(.101f*i,.595f-.052f*i+.017f*Cos(i*1.12f),wave);
            var tint=i==3?paper:Tint(colour,.96f+.11f*Sin(i*.73f));
            g.Quad(a,b,bottom,last,tint,Vector3.Back);
            g.Quad(a,b,bottom,last,tint,Vector3.Forward);
            last=a;bottom=b;
        }
    }
    void HighRoad(Geometry g)
    {
        Pass.Bind(ground);
        var r=new Random(416);
        float R(float a,float b)=>a+(b-a)*r.NextSingle();
        float length=0,next=2.88f,post=6;
        var line=Switchbacks.High;
        Color vermilion=new("cc432c");
        for(int i=1;i<line.Length;i++)
        {
            var dir=V.Normalize(line[i]-line[i-1]);
            var right=Battle.Side(dir);
            var step=V.Distance(line[i],line[i-1]);
            while(length+step>next)
            {
                var place=line[i-1]+dir*(next-length);
                foreach(int s in new[]{-1,1})
                {
                    if(s*Sin(next*.341f+.51f)<-.17f || R(0,1)<.25f)continue;
                    var edge=place+right*(s*R(1.35f,1.96f));
                    if(Pass.Gap(edge.X,edge.Y)<1)continue;
                    float k=R(.138f,.452f);
                    if(next<23 || next>165)k*=.829f;
                    var p=Clearing.Ground(edge);
                    g.Ball(p,P(k,.49f*k,.75f*k),Tint(granite,R(.94f,1.36f)),5,3);
                    int n=r.Next(1,5);
                    for(int j=0;j<n;j++)
                    {
                        var grain=p+P(R(-.38f,.34f),.018f,R(-.467f,.51f));
                        float a=R(.039f,.165f);
                        g.Ball(grain,P(a,.343f*a,.816f*a),Tint(feldspar,R(.71f,1.2f)),5,3);
                    }
                    if(k>.31f)g.Ball(p+P(.028f,.4f*k,.021f),P(k*.76f,.145f*k,.67f*k),new("c7d7e4"),5,3);
                }
                next+=R(.537f,.968f);
            }
            if(length+step>post)
            {
                var anchor=line[i-1]+dir*(post-length);
                float best=float.MinValue;
                V hand=default;
                foreach(float d in new[]{-1.837f,1.837f})
                {
                    var point=anchor+right*d;
                    if(!Province.Open(point) || Pass.Gap(point.X,point.Y)<1.17f)continue;
                    float worth=Abs(point.X-anchor.X)*.12f+Pass.Gap(point.X,point.Y)-point.Y*.56f;
                    if(worth<=best)continue;
                    hand=point;best=worth;
                }
                if(hand!=default)Waypost(g,hand,1.74f,-.21f+R(-.26f,.26f),vermilion);
                post+=11.72f;
            }
            // Flat irregular steps only on the steeper bends.
            if(Abs(dir.Y)>.47f && step>.46f && length is >7 and <176)
            {
                var center=Clearing.Ground((line[i]+line[i-1])*.5f);
                for(int j=-1;j<=1;j++)
                {
                    if(r.Next(8)==0)continue;
                    var slab=center+Clearing.Ground(right*(j*.69f)+dir*R(-.12f,.134f))+P(0,-.021f,0);
                    g.Box(slab,P(Min(step*.73f,.45f),.078f,R(.58f,.673f)),Tint(stone,R(.878f,1.27f)),-Atan2(dir.Y,dir.X)+R(-.073f,.073f));
                }
            }
            length+=step;
        }
    }
}
