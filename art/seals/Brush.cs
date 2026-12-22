using System.Text;
using static System.Math;

// Each vignette is a 100 × 100 painting. Coordinates outside the square are
// deliberate. Opposed diagonals read better at 40 px than contained pictograms.
internal sealed partial class Brush
{
    readonly StringBuilder canvas=new(6400);
    const string White="#fffde3",Deep="#090f26",Gold="#ffd881",Ice="#a6faff",Red="#ff5928";
    const string Blade="url(#edge)",Body="url(#body)",Metal="url(#brass)",Shade="url(#shade)";
    string color="",light="",night="",second="",sun="";
    static readonly Dictionary<char,string[]> tones=new()
    {
        ['R']=["1f0d26","a2163f","ff5123","ffca5b","93ddff"],
        ['F']=["180f24","943631","ff8721","ffed79","85eeff"],
        ['Y']=["151331","99511e","ffb737","fff396","89eaff"],
        ['G']=["071f24","1b6c4a","96d637","fff688","ffbc59"],
        ['J']=["081730","066358","12edaf","c1ffd1","ffd071"],
        ['C']=["0b1240","13459b","22d7fa","affffa","ffb45c"],
        ['B']=["130c39","332598","3981ff","78fff6","ffda80"],
        ['V']=["130925","592182","a04bff","f8adff","73fdff"],
        ['P']=["220d33","941157","ff427b","ffcfca","ffec82"],
        ['S']=["0c1a28","285579","85c3e7","fffcdf","ffad3f"],
        ['A']=["19112f","51307d","f99156","fff394","efacff"],
        ['N']=["0c0a2a","30207c","8b67ff","ece1ff","ffe7a0"],
        ['L']=["160a2e","5a1f86","d06bff","ffe0fb","8ef4ff"],
        ['D']=["060912","1b2a47","5676ad","dce8ff","e2404e"],
        ['E']=["0c0710","3a1420","b02a3a","ffd9d2","dce8ff"],
        ['M']=["180e35","741757","ff7caf","fff2a1","9cf7ff"]
    };
    // Columns 0-15 are the techniques, 10 is the roll of a class without a
    // sheet, the last three are the services of the road.
    static readonly string[] pigments=[
        "RSCFRBCYVRF.....JFS",
        "CCVBVCJBSVC.....YJB",
        "JGYBFCPJBSG.....CBJ",
        "MYCFJPVBAJY.....FMM",
        "YSBFCFGRJCB.....SJS",
        "DDDEDDDDEGDDED..VPA",
        "GJYFGPJSJSG.....YJA",
        "FRBYRCJFSCF.....YJB",
        "FCYSBJCSRBJCFCJYGCS"];
    public static bool Used(int row,int column)=>pigments[row][column]!='.';
    Random rng=null!;
    string PaintBase(string value)=>value.StartsWith('#')?value:"#"+value;
    public string Paint(int row,int column,int size)
    {
        rng=new Random(21279+row*133+column*313);
        var t=tones[pigments[row][column]].Select(PaintBase).ToArray();
        night=t[0];second=t[1];color=t[2];light=t[3];sun=t[4];
        canvas.Append($"""<svg xmlns="http://www.w3.org/2000/svg" width="{size}" height="{size}" viewBox="0 0 100 100"><defs>""");
        Linear("edge","95%","20%",White,light,color,second);
        Linear("body","28%","100%",light,color,second,night);
        Linear("shade","77%","100%",second,night,Deep);
        Linear("brass","30%","100%","#fff9bf","#ffdc87","#dc8a38","#763c39","#341832");
        canvas.Append($"""<radialGradient id="sky" cx="52%" cy="47%" r="66%"><stop stop-color="{color}"/><stop offset=".46" stop-color="{second}"/><stop offset="1" stop-color="{night}"/></radialGradient>""");
        canvas.Append($"""<radialGradient id="air"><stop stop-color="{White}"/><stop offset=".24" stop-color="{light}" stop-opacity=".85"/><stop offset=".56" stop-color="{color}" stop-opacity=".53"/><stop offset="1" stop-color="{color}" stop-opacity="0"/></radialGradient>""");
        canvas.Append("""</defs><rect width="100" height="100" fill="url(#sky)"/>""");
        Ground(column);
        if(column>=16)Service(row,column-16);
        else if(row==8)Thessa(column);
        else if(column==10 && row!=5)Dash(row);
        else switch(row)
        {
            case 0:Kael(column);break;
            case 1:Iven(column);break;
            case 2:Liora(column);break;
            case 3:Sera(column);break;
            case 4:Orren(column);break;
            case 5:Nyra(column);break;
            case 6:Fenna(column);break;
            case 7:Tamo(column);break;

        }
        Scatter(15,true);
        return canvas.Append("</svg>").ToString();
    }

    void Linear(string id,string x2,string y2,params string[] stops)
    {
        canvas.Append($"""<linearGradient id="{id}" x1="0%" y1="0%" x2="{x2}" y2="{y2}">""");
        for(int i=0;i<stops.Length;i++)
            canvas.Append($"""<stop offset="{(float)i/(stops.Length-1):0.###}" stop-color="{stops[i]}"/>""");
        canvas.Append("</linearGradient>");
    }

    void Path(string d,string fill,string stroke="none",double width=0,double opacity=1)=>
        canvas.Append($"""<path d="{d}" fill="{fill}" stroke="{stroke}" stroke-width="{width:0.##}" stroke-linejoin="round" opacity="{opacity:0.##}"/>""");
    void Line(string d,string stroke,double width=2,double opacity=1)=>Path(d,"none",stroke,width,opacity);
    void Oval(double x,double y,double rx,double ry,string fill,string edge="none",double w=0,double alpha=1)=>
        canvas.Append($"""<ellipse cx="{x:0.##}" cy="{y:0.##}" rx="{rx:0.##}" ry="{ry:0.##}" fill="{fill}" stroke="{edge}" stroke-width="{w:0.##}" opacity="{alpha:0.##}"/>""");
    void Ring(double x,double y,double r,string edge,double w=2,double alpha=1)=>Oval(x,y,r,r,"none",edge,w,alpha);
    void At(double x,double y,double scale=1,double angle=0,bool flip=false,double alpha=1)=>
        canvas.Append($"""<g transform="translate({x:0.##} {y:0.##}) rotate({angle:0.##}) scale({(flip?-scale:scale):0.###} {scale:0.###})" opacity="{alpha:0.##}">""");
    void Pop()=>canvas.Append("</g>");
    void Shine(double x,double y,double radius=28,double alpha=.9)=>Oval(x,y,radius,radius,"url(#air)","none",0,alpha);
    void Star(double x,double y,double r=8,double angle=0,string ink=White)
    {
        At(x,y,r*.1,angle);
        Path("M0 -12 Q1 -1 9 0 Q1 1 0 12 Q-1 1 -9 0 Q-1 -1 0 -12",ink);
        Pop();
    }
    void Scatter(int count,bool front=false)
    {
        for(int i=0;i<count;i++)
        {
            int x=rng.Next(3,98),y=rng.Next(3,98);
            if(front && Sqrt(Pow(x-50,2)+Pow(y-50,2))<35)continue;
            double r=rng.NextDouble();
            if(i%5==1)Star(x,y,1+r*3,27,front?light:sun);
            else Oval(x,y,r+.34,r*.89+.35,i%3==0?sun:White,"none",0,.45+.45*r);
        }
    }

    void Ground(int column)
    {
        At(50,50,1,column%3==0?0:column%3==1?47:-21);
        for(int i=0;i<9;i++)
        {
            int y=rng.Next(-70,92),x=rng.Next(9,65);
            Path($"M-91 {y+45} Q-25 {y-2} {x} {y-33} L104 {y-62} Q-24 {y-6} -91 {y+59}",i%3==0?color:night,"none",0,.33);
        }
        Pop();
        Scatter(23);
    }
    void Rush(double x=50,double y=50,double angle=0)
    {
        At(x,y,1,angle);
        Path("M-81 63 Q-19 -9 59 -39 Q14 -10 -37 43 L-52 63 L-34 34 Z",Body);
        Path("M-76 63 L-24 0 -33 17 58 -51 22 -13 38 -34 -12 23 5 -2 -47 57",light,"none",0,.7);
        Line("M-79 49 Q-14 -14 46 -44 M-28 55 L52 -28",light,1.3);
        Line("M-85 36 L14 -31 M-12 48 L65 -24",sun,1.7,.74);
        Pop();
    }
    void Halo(double x=50,double y=50,double r=42,double a=0)
    {
        At(x,y,r/42,a);
        Ring(0,0,39,color,4,.78);Ring(0,0,43,light,1.4);
        for(int i=0;i<8;i++)
        {
            At(0,0,1,i*45);
            Path("M0 -49 L4 -40 0 -34 -4 -40Z",i%2==0?sun:light);
            Pop();
        }
        Pop();
    }
}
