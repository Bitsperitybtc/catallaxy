#nullable enable
using System;
using System.Threading.Tasks;
using Godot;
using Catallaxy.World;
using static System.MathF;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// Orthographic map of the four beds, plus a small tile of refracted light.
// Only numeric work leaves the scene thread. No Godot resources are shared.
internal static class LakeInk
{
    const int Unit=8,Width=116*Unit,Depth=210*Unit,Tile=512;
    const int Left=-58,Back=-112;
    internal static readonly Vector4 Area=new(Left,Back,Width/(float)Unit,Depth/(float)Unit);
    internal sealed record Drawing(byte[] Map,byte[] Glints,Geometry[] Walls);
    static readonly Lazy<Task<Drawing>> drawing=new(()=>Task.Run(Trace));
    internal static bool Prepared=>drawing.Value.IsCompleted;
    internal static Drawing Get()=>drawing.Value.GetAwaiter().GetResult();

    static Drawing Trace()
    {
        var ink=new byte[Width*Depth*4];
        static byte Level(float d)=>(byte)Math.Clamp((int)(128+d*15.51f),0,255);
        var limits=new ParallelOptions{MaxDegreeOfParallelism=4};
        Parallel.For(0,Depth,limits,y=>
        {
            for(int x=0;x<Width;x++)
            {
                var c=Lake.Courses(Lake.At(Left+(x+.5f)/Unit,Back+(y+.5f)/Unit));
                int i=(x+Width*y)*4;
                ink[i]=Level(c.X);ink[i+1]=Level(c.Y);ink[i+2]=Level(c.Z);ink[i+3]=Level(c.W);
            }
        });
        var walls=new Geometry[4];
        Parallel.For(0,4,limits,pass=>walls[pass]=Section(ink,pass));
        var glitter=new byte[Tile*Tile*4];
        var dice=new Random(7910);
        const int repeats=10;
        var knots=new V[repeats*repeats];
        for(int i=0;i<knots.Length;i++)knots[i]=new V(.11f+dice.NextSingle()*.78f,.11f+dice.NextSingle()*.78f);
        dice.NextBytes(glitter);
        Parallel.For(0,Tile,limits,y=>
        {
            static byte Dot(float d)=>(byte)Math.Clamp((int)(d*255+.49f),0,255);
            for(int x=0;x<Tile;x++)
            {
                float u=(x+.5f)/Tile,v=(y+.5f)/Tile;
                const float f=Tau;
                float a=u*repeats+.235f*Sin((2*u+5*v)*f)+.058f*Sin(f*(13*u-11*v));
                float b=v*repeats+.297f*Sin((5*u-3*v)*f)+.102f*Sin(f*(7*u+15*v));
                float d1=9,d2=9;
                int left=(int)Floor(a),top=(int)Floor(b);
                for(int j=top-1;j<=top+1;j++)
                for(int i=left-1;i<=left+1;i++)
                {
                    var q=knots[(i+repeats)%repeats+((j+repeats)%repeats)*repeats]+new V(i-a,j-b);
                    float d=q.LengthSquared();
                    if(d<d1){d2=d1;d1=d;}
                    else d2=Min(d,d2);
                }
                float side=Sqrt(d2)-Sqrt(d1);
                int k=(x+Tile*y)*4;
                glitter[k+1]=Dot(.69f*Exp(-side*31)+.31f*Exp(-side*7.9f));
                glitter[k+2]=Dot(1-Sqrt(d1));
                glitter[k+3]=Dot(.5f+.21f*Sin(f*(3*u+4*v))+.14f*Sin(f*(2*u-7*v))+.13f*Sin(f*(11*u+5*v)));
            }
        });
        return new(ink,glitter,walls);
    }

    // March triangles for a real vertical cut all the way to the water.
    // The thin lip overlaps the floor to hide the sub-pixel seam at bends.
    static Geometry Section(byte[] data,int pass)
    {
        Geometry g=new();
        float Height(int x,int y)=>data[4*(x+y*Width)+pass]-127.51f;
        Vector3 Lower(Vector3 x)=>x-Vector3.Up*2.85f;
        void Cut(Vector3 a,Vector3 b,Vector3 c,float h,float k,float l)
        {
            if((h<0)==(k<0) && (h<0)==(l<0))return;
            if((h<0)==(k<0)){(a,c)=(c,a);(h,l)=(l,h);}
            else if((h<0)==(l<0)){(a,b)=(b,a);(h,k)=(k,h);}
            var m=a.Lerp(b,h/(h-k));var n=a.Lerp(c,h/(h-l));
            var face=(h<0?a-m:m-a).Normalized();
            var rise=Vector3.Up*.015f;
            g.Quad(m+rise,n+rise,Lower(n),Lower(m),Colors.White,face);
        }
        const int stride=2;
        for(int j=0;j<Depth-stride;j+=stride)
        for(int i=0;i<Width-stride;i+=stride)
        {
            float a=Height(i,j),b=Height(i+stride,j),c=Height(i+stride,j+stride),d=Height(i,j+stride);
            if((a<0)==(b<0) && (a<0)==(c<0) && (a<0)==(d<0))continue;
            var q=P(Left+(i+.5f)/Unit,-.009f,Back+(j+.5f)/Unit);
            var u=Vector3.Right*(stride/(float)Unit);var v=Vector3.Back*(stride/(float)Unit);
            Cut(q,q+u,q+u+v,a,b,c);Cut(q,q+v,q+u+v,a,d,c);
        }
        return g;
    }
    public static ImageTexture Wash(byte[] field)
    {
        using var img=Image.CreateFromData(Width,Depth,false,Image.Format.Rgba8,field);
        return ImageTexture.CreateFromImage(img);
    }
    public static ImageTexture Rays(byte[] field)
    {
        using var img=Image.CreateFromData(Tile,Tile,false,Image.Format.Rgba8,field);
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }
}
