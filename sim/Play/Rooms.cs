#nullable enable
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Every dimension is in the local frame used by the timber framer.
// A fitting owns its floor space. Its artwork and the swept collision
// footprint both derive from these same four edges.
public enum Fitting:byte
{
    Quern, Grain, Sieve, Map, Library, Clock, Stove, Bench, Tap,
    Nursery, Still, Flowers, StoveBench, Hide, Cots, Flume, Measure,
    Racks, Kiln, Plates, Wheel, Hull, Nets, Buoys
}
public readonly record struct Fixture(Fitting Type,float X,float Z,float Width,float Depth)
{
    internal Barrier Floor=>new(new(X,Z),new(Width*.5f+.131f,Depth*.5f+.131f));
}
public sealed record Interior(string Host,string Work,V At,params Fixture[] Items)
{
    internal static readonly Interior[] Plans=[
        new("Tessa","Müllerin",new(-.54f,-.79f),
            new(Fitting.Quern,1.311f,-.46f,1.047f,1.406f),
            new(Fitting.Grain,-1.521f,.66f,.696f,1.223f),
            new(Fitting.Sieve,-1.478f,-1.193f,.874f,.647f)),
        new("Tilo","Wegewart",new(.24f,-.98f),
            new(Fitting.Map,0,-.061f,1.501f,.861f),
            new(Fitting.Library,-1.633f,.053f,.429f,2.073f),
            new(Fitting.Clock,1.343f,-1.11f,.882f,.827f)),
        new("Yuna","Wirtin",new(.165f,-.936f),
            new(Fitting.Stove,1.293f,-1.143f,1.07f,.893f),
            new(Fitting.Bench,-1.144f,.458f,1.004f,1.558f),
            new(Fitting.Tap,1.446f,.817f,.766f,1.157f)),
        new("Anis","Glasgärtner",new(-.854f,-.431f),
            new(Fitting.Nursery,1.408f,.062f,.803f,2.298f),
            new(Fitting.Still,-1.349f,.738f,1.041f,.858f),
            new(Fitting.Flowers,-.481f,-1.301f,2.411f,.496f)),
        new("May","Försterin",new(-1.399f,-.114f),
            new(Fitting.StoveBench,-1.202f,-1.213f,1.118f,.676f),
            new(Fitting.Hide,-1.38f,.813f,.822f,1.005f),
            new(Fitting.Cots,1.397f,-.144f,.827f,2.341f)),
        new("Jorik","Pegelmeister",new(1.047f,-.175f),
            new(Fitting.Flume,-.812f,-.46f,1.92f,1.245f),
            new(Fitting.Measure,1.279f,-1.298f,1.083f,.406f),
            new(Fitting.Racks,1.381f,.989f,.894f,.694f)),
        new("Kiyo","Töpferin",new(-1.116f,-.264f),
            new(Fitting.Kiln,1.247f,-.946f,1.131f,1.219f),
            new(Fitting.Plates,-.994f,-1.243f,1.733f,.609f),
            new(Fitting.Wheel,-1.16f,.812f,1.123f,1.081f)),
        new("Finn","Bootsbauer",new(-.7f,-.369f),
            new(Fitting.Hull,1.108f,-.003f,1.227f,2.518f),
            new(Fitting.Nets,-.883f,-1.26f,1.774f,.506f),
            new(Fitting.Buoys,-1.392f,.755f,.884f,1.272f))
    ];
}

public sealed partial record Bellhouse
{
    public const float Width=2.031f,Depth=1.681f,Post=.159f;
    public Interior Room=>Interior.Plans[(int)Id];
    public float Jamb=>Id==HomeId.Guild?.529f:.425f;
    public V Model(V p)=>Local(p)/Scale;
    public V Ground(V p)=>Point(p.X*Scale,p.Y*Scale);
    public V Door=>Ground(new(0,Depth));
    public V Hall=>Ground(new(0,.944f));
    public V Tenant=>Ground(Room.At);
    public bool Inside(V at)
    {
        if(V.DistanceSquared(at,At)>21)return false;
        var p=Model(at);
        return Abs(p.X)<Width && Abs(p.Y)<Depth;
    }
    // The local path finder checks many points along the same street.
    // Cull complete 2 m squares, conservatively including a turn margin.
    static class Streets
    {
        public static readonly int Left,Top,Columns,Rows;
        static readonly Bellhouse[][] cells;
        static Streets()
        {
            V lo=All[0].At,hi=lo;
            foreach(var h in All){lo=V.Min(lo,h.At);hi=V.Max(hi,h.At);}
            Left=(int)Floor(lo.X)-6;Top=(int)Floor(lo.Y)-6;
            Columns=(int)Ceiling((hi.X-Left+6)*.5f);
            Rows=(int)Ceiling((hi.Y-Top+6)*.5f);
            cells=new Bellhouse[Columns*Rows][];
            for(int i=0;i<cells.Length;i++)
            {
                V center=new(Left+2*(i%Columns)+1,Top+2*(i/Columns)+1);
                cells[i]=System.Array.FindAll(All,h=>
                {
                    var q=V.Abs(h.Local(center));
                    return q.X<=(Width+Post)*h.Scale+1.63f && q.Y<=(Depth+Post)*h.Scale+1.63f;
                });
            }
        }
        public static Bellhouse[] At(V p)
        {
            float x=(p.X-Left)*.5f,z=(p.Y-Top)*.5f;
            return x>=0 && z>=0 && x<Columns && z<Rows?cells[(int)z*Columns+(int)x]:[];
        }
    }
    public static Bellhouse? HouseAt(V at)
    {
        foreach(var house in Streets.At(at))if(house.Inside(at))return house;
        return null;
    }
    // A solid wall band remains thicker than the longest movement sample.
    // The front band is interrupted only at the two door posts.
    public static bool Obstructed(V at,float margin=0)
    {
        foreach(var home in Streets.At(at))
        {
            var p=home.Model(at);
            float x=Abs(p.X),z=Abs(p.Y);
            float clearance=margin/home.Scale,post=Post+clearance;
            if(x>=Width+post || z>=Depth+post)continue;
            if(x>Width-post || p.Y<post-Depth || p.Y>Depth-post && x>home.Jamb-clearance)return true;
            foreach(var item in home.Room.Items)
            {
                var rect=item.Floor;var gap=V.Abs(rect.Center-p)-rect.Half;
                if(Max(gap.X,gap.Y)<clearance)return true;
            }
            return V.DistanceSquared(home.Room.At,p)<(.299f+clearance)*(.299f+clearance);
        }
        return false;
    }

    // Test a ray against the five actual wall runs, not a closed roof
    // footprint. A player on the doorstep can see a guest in the hall.
    public bool Cuts(V from,V to)
    {
        if(Max(from.X,to.X)<At.X-5 || Min(from.X,to.X)>At.X+5 ||
           Max(from.Y,to.Y)<At.Y-5 || Min(from.Y,to.Y)>At.Y+5)return false;
        var a=Model(from);var b=Model(to);
        static bool Cross(float a,float b,float c,float d,float wall,float half,float gap=0)
        {
            if(a==b || wall<Min(a,b) || wall>Max(a,b))return false;
            float along=Abs(c+(d-c)*((wall-a)/(b-a)));
            return along<=half && along>=gap;
        }
        return Cross(a.X,b.X,a.Y,b.Y,Width,Depth) || Cross(a.X,b.X,a.Y,b.Y,-Width,Depth) ||
               Cross(a.Y,b.Y,a.X,b.X,-Depth,Width) || Cross(a.Y,b.Y,a.X,b.X,Depth,Width,Jamb);
    }
}
