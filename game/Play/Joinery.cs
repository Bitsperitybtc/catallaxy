using Godot;
using System;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;

internal enum House { Mill, Guild, Inn, Herbalist, Lodge, School, Gauges, Kiln, Boats }

// The builder works in the local frame of one building. All masonry,
// ironwork and planting share a single pigment mesh per facade.
internal sealed partial class Joinery
{
    readonly Geometry g;
    readonly Random dice;
    readonly House kind;
    static Color Paint(string code,float kind=1)=>new(new Color(code),kind);
    static Color Mark(Color c,float kind)=>new(c,kind);
    static readonly Color shaft=Paint("603f37",.72f),walnut=Paint("452e32",.63f),
        umber=Paint("322634",.65f),cedar=Paint("926046",.73f),oak=Paint("ac7249",.62f),
        pine=Paint("c48c57",.62f),ash=Paint("584553",.54f),cream=Paint("efd4a1"),
        chalk=Paint("e5c7a2"),plaster=Paint("f3dfa8"),lintel=Paint("c29774",.52f),
        brick=Paint("817071",.49f),slate=Paint("636177",.518f),brass=Paint("d6a64f",.418f),
        straw=Paint("ffda89",.43f),black=Paint("221d2a",.64f),lamp=Paint("f48d39",.05f),
        honey=Paint("ffb64a",.055f),silver=Paint("95a9ad",.462f),shingle=Paint("8d4936",.879f),
        wine=Paint("982e3c",.29f),silk=Paint("f6dfa3",.24f),fern=Paint("396545",.28f),
        leaves=Paint("7e9f46",.31f),sprout=Paint("abbf48",.314f);
    readonly Color roof,crest,fascia;
    float R(float a,float b)=>a+(b-a)*dice.NextSingle();
    public Joinery(House type,Geometry? work=null)
    {
        g=work??new Geometry();
        if(work!=null)g.Clear();
        kind=type;dice=new Random(46219+(int)type*1731);
        (string tile,string flag,string edge)=type switch
        {
            House.Mill=>("b54c35","b23736","6c2b2c"),
            House.Guild=>("34568d","214472","26345b"),
            House.Inn=>("9b4732","9a2625","6b2b32"),
            House.Herbalist=>("277f79","27685c","214753"),
            House.Lodge=>("994334","405731","562835"),
            House.Gauges=>("3c7986","216282","2e3849"),
            House.Kiln=>("9b3836","cc5325","612d2f"),
            House.Boats=>("547272","34746b","263740"),
            _=>("a93832","9c1e39","5c2231")
        };
        roof=Paint(tile,.88f);crest=Paint(flag,.255f);fascia=Paint(edge,.674f);
    }
    void Box(float x,float y,float z,float w,float h,float d,Color c,float roll=0,float yaw=0,float pitch=0)=>
        g.Box(P(x,y,z),P(w,h,d),c,yaw,roll,pitch);
    void Beam(Vector3 a,Vector3 b,float w,Color c)=>g.Pole(a,b,w*.75f,w*.75f,c,4);
    void Line(Vector3 a,Vector3 b,float width,Color c,int edges=6)=>g.Pole(a,b,width,width,c,edges);
    void Nail(Vector3 p,float radius,Color? c=null)
    {
        g.Ball(p,P(radius,radius,.81f*radius),c??brass,5,3);
    }
    void Band(Vector3 p,float radius,float height,Color c,int sides=10)=>
        g.Pole(p,p+Vector3.Up*height,radius,radius,c,sides);

    internal MeshInstance3D Build(Node3D owner)
    {
        BuildHouse();
        return g.Build(owner);
    }
    static readonly Lazy<Shader> shade=new(()=>ResourceLoader.Load<Shader>("res://Play/timber.gdshader"));
    internal static ShaderMaterial Finish(Texture2D grain)
    {
        var result=new ShaderMaterial{Shader=shade.Value};
        result.SetShaderParameter("wash",grain);
        result.SetShaderParameter("angle",1/Tan(Clearing.Pitch));
        result.SetShaderParameter("pivot",clockY);
        return result;
    }

    // Gabled roof. Each scallop is a crown and two setback drip edges.
    // Pitch flattens near the eaves and lifts at the two hip beams.
    void Gable(Vector3 sill,float halfWidth,float halfDepth,float rise,Color tile,
        float yaw=0,bool decorated=true,float bend=1.38f)
    {
        var x=Vector3.Right.Rotated(Vector3.Up,yaw);var z=Vector3.Back.Rotated(Vector3.Up,yaw);
        var up=Vector3.Up;
        float width=halfWidth,depth=halfDepth;
        int layers=Math.Max(4,(int)Round((width+rise*.33f)/.279f));
        int courses=Math.Max(5,(int)Round(depth*2/.284f));
        float crown=Min(.17f,.084f*rise);
        float Eave(float q)=>rise*Pow(Max(0,1-q),bend)+.052f*Pow(q,8);
        Vector3 Tile(int side,float u,float v,float thickness=0)
        {
            float s=Abs(v/depth);
            float lift=crown*(s*s*s-.29f);
            return sill+side*x*(width*u)+z*v+up*(Eave(u)+lift+thickness);
        }
        foreach(int s in new[]{-1,1})
        {
            var n=s*x+up;
            // Underlayment, barge board and plaster behind it.
            for(int j=0;j<layers;j++)
            {
                float a=j/(float)layers,b=(j+1f)/layers;
                // The battens follow the dip in the ridge as well as the
                // slope. A single flat polygon pokes through the shingles.
                for(int line=-3;line<3;line++)
                {
                    float l=depth*line/3f,r=depth*(line+1)/3f;
                    var c=Tile(s,a,r,-.044f);var d=Tile(s,b,r,-.044f);
                    var e=Tile(s,a,l,-.044f);var f=Tile(s,b,l,-.044f);
                    g.Quad(c,d,f,e,fascia,n);
                    g.Quad(c,d,f,e,umber,-n);
                }
                foreach(int edge in new[]{-1,1})
                {
                    float v=(depth+.018f)*edge;
                    var u=Tile(s,a,v);var t=Tile(s,b,v);
                    float brim=Min(.174f,.123f*rise);
                    g.Quad(u,t,t-up*brim,u-up*brim,walnut,z*edge);
                    g.Quad(u+z*edge*.008f,t+z*edge*.008f,t-up*.036f+z*edge*.008f,u-up*.036f+z*edge*.008f,
                        edge>0?pine:oak,z*edge);
                    if(edge==1 && decorated)
                    {
                        Beam(u-up*brim*.79f+z*.016f,t-up*brim*.79f+z*.016f,.031f,brass);
                        if(j%2==1)Nail(u-up*(brim*.42f)+z*.018f,.03f);
                    }
                }
            }
            // Stagger the joints, never the outer silhouette.
            for(int j=0;j<layers;j++)
            {
                float start=j/(float)layers,stop=(j+1f)/layers;
                float step=depth*2/courses;
                for(int k=0;k<courses+(j&1);k++)
                {
                    float left=Max(-depth,(k-(j&1)*.5f)*step-depth);
                    float right=Min(depth,(k+1-(j&1)*.5f)*step-depth);
                    float v=(left+right)*.5f;
                    float lift=R(.021f,.046f),e=R(.021f,.047f)/width;
                    Vector3 a=Tile(s,start,left),b=Tile(s,start,right),c=Tile(s,stop,right,lift),
                        d=Tile(s,stop,left,lift),mid=Tile(s,stop+e,v,lift+.018f),back=Tile(s,start,v,.016f);
                    var shade=Tint(tile,R(.906f,1.096f)*(1.02f+.044f*Sin(j*.572f)));
                    g.Quad(a,d,mid,back,shade,n);
                    g.Quad(back,mid,c,b,Tint(shade,.934f),n);
                    // The exposed front of each tile has a line of warm glaze.
                    var down=up*(lift+.016f);
                    var lip=Tint(shade,1.136f);
                    var dark=Tint(fascia,.86f);
                    g.Quad(d,mid,mid-down,d-down,dark,x*s);
                    g.Quad(mid,c,c-down,mid-down,dark,x*s);
                    var skim=n*.004f;
                    g.Quad(d+skim,mid+skim,mid-up*.012f+skim,d-up*.012f+skim,lip,n);
                    g.Quad(mid+skim,c+skim,c-up*.012f+skim,mid-up*.012f+skim,lip,n);
                }
            }
            Line(Tile(s,1,-depth,-.033f),Tile(s,1,depth,-.033f),.084f,walnut,7);
            foreach(float v in new[]{-depth,depth})
            {
                var point=Tile(s,1,v);
                var end=point+s*x*.118f+up*.058f;
                Line(point-s*x*.16f-up*.08f,end,.071f,brass);
                Nail(end,.071f,straw);
            }
            if(decorated)
            {
                float wallZ=depth-.373f;
                foreach(int dir in new[]{-1,1})
                {
                    var hub=sill+z*wallZ*dir-up*.061f;
                    var fill=dir>0?chalk:cream;
                    for(int i=0;i<layers;i++)
                    {
                        float a=i/(float)layers,b=(i+1f)/layers;
                        g.Tri(hub,Tile(s,a,wallZ*dir),Tile(s,b,wallZ*dir),fill,z*dir);
                    }
                }
            }
        }
        for(int j=0;j<courses;j++)
        {
            float p=depth*(2f*j/courses-1),q=depth*(2f*(j+1)/courses-1);
            var a=Tile(1,0,p,.04f);var b=Tile(1,0,q,.04f);
            float radius=Min(.124f,.076f*rise+.021f);
            g.Pole(a,b,radius,radius*1.14f,Tint(tile,1.21f+R(-.12f,.09f)),8);
            Line(b-z*.028f,b+z*.008f,radius*1.17f,j%5==1?brass:fascia,8);
        }
        var front=Tile(1,0,depth,.052f);
        Nail(front+z*.071f,decorated?.166f:.113f,brass);
        if(decorated)
        {
            Nail(front+z*.155f,.091f,crest);
            var point=front+up*.32f;
            g.Pole(front,point,.086f,.021f,brass,7);
            Nail(point,.058f,straw);
        }
    }

    void Steeple(Vector3 p,float radius,float h,Color tile,int sides=10)
    {
        Color cap=Tint(tile,1.2f);
        Band(p-Vector3.Up*.169f,radius*.98f,.122f,walnut,sides);
        Band(p-Vector3.Up*.069f,radius*1.03f,.061f,brass,sides);
        const int steps=8;
        float Size(float t)=>radius*(Pow(1-t,1.553f)*.924f+.076f);
        for(int j=0;j<steps;j++)
        {
            float a=j/(float)steps,b=(j+1f)/steps;
            var sill=p+Vector3.Up*a*h;
            var top=p+Vector3.Up*b*h;
            g.Pole(sill,top,Size(a)*1.046f,Size(b),Tint(tile,.95f+.087f*Cos(j)),sides);
            Band(sill,Size(a)*1.045f,.021f,j==3?brass:cap,sides);
        }
        for(int i=0;i<sides;i+=2)
        {
            var direction=Vector3.Back.Rotated(Vector3.Up,i*Tau/sides);
            Vector3 At(float t)=>p+direction*Size(t)*1.056f+Vector3.Up*h*t;
            for(int j=0;j<4;j++)Line(At(j*.25f),At((j+1)*.25f),.022f,brass,4);
        }
        Band(p+Vector3.Up*h,.087f,.21f,brass,7);
        g.Pole(p+Vector3.Up*(h+.17f),p+Vector3.Up*(h+.58f),.062f,.006f,brass,6);
        Nail(p+Vector3.Up*(h+.21f),.119f,straw);
    }
}
