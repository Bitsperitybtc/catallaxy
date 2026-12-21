using System;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;

// Far side of the northern drop. Local units are smaller and scroll at a
// constant fraction of the foreground speed. Every place has one longitude.
internal sealed partial class Landscape
{
    const float Parallax=.184f;
    static float Course(float x)=>-3+.847f*Sin(.312f*x)+4.81f*Sin(.131f*x)+1.85f*Sin(x*.05f+.21f);
    static float ValeRoad(float x,int bank)=>Course(x)+bank*(4.88f+.749f*Sin(.323f*x+bank));
    static float Breadth(float x)=>1.29f+.245f*Sin(x*.214f-.37f)+.156f*Cos(x*.46f);
    static float Heath(float x,float z)
    {
        float gap=Abs(z-Course(x));
        float low=1-Mathf.SmoothStep(9,24,Abs(z));
        float waves=.43f*Sin(.251f*x+.137f*z)+.27f*Cos(z*.452f+x*.139f)+.22f*Sin(x*.59f-z*.172f);
        float hills=1.65f*Sin(.16f*x+.173f*z)-1.83f*Cos(.13f*x-z*.18f);
        return -1.32f+Mathf.SmoothStep(1.05f,2.77f,gap)*(.513f+waves*low*.673f+
            (2.64f+hills)*(1-low)*.79f);
    }

    void Horizons(Geometry lamps)
    {
        var g=new Geometry();
        // Keep separate AABBs. Looking down on the fortress does not need
        // the mountains far upstream, even on a wide display.
        for(int start=-192;start<192;start+=48)
        {
            g.Clear();
            TerrainSection(g,lamps,start,start+48);
            g.Build(lowlands!,false).MaterialOverride=distant;
        }
    }

    static void TerrainSection(Geometry g,Geometry glow,int start,int stop)
    {
        var rng=new Random(9701+start);
        float R(float a,float b)=>a+(b-a)*rng.NextSingle();
        Color haze=new("91adbe"),pines=new("234950"),slopes=new("5d8473"),grass=new("8ba765"),
            deep=new("3f6584"),snow=new("c8dce2"),chalk=new("c4bd9c");
        Vector3 Turf(float x,float z)=>P(x,Heath(x,z),z);
        for(int i=start;i<stop;i+=2)
        for(int j=-50;j<56;j+=2)
        {
            var c=slopes.Lerp(grass,.36f+.21f*Sin(.41f*i+.181f*j)+.086f*Sin(.45f*j));
            float fade=Mathf.SmoothStep(11,26,Abs(j));
            c=c.Lerp(pines,.74f*fade);
            if(j<0)c=c.Lerp(haze,.033f-.012f*j);
            else c=c.Lerp(deep,.204f*fade);
            g.Quad(Turf(i,j),Turf(i+2,j),Turf(i+2,j+2),Turf(i,j+2),c,Vector3.Up);
        }
        Vector3 Bank(float x,int side)=>P(x,-.971f,Course(x)+side*Breadth(x));
        for(int i=start*3;i<stop*3;i++)
        {
            float x=i/3f;
            float b=(i+1)/3f;
            var a=Bank(x,1);
            g.Quad(a,Bank(b,1),Bank(b,-1),Bank(x,-1),new("457e98"),Vector3.Up);
            if(i%3==0)
            {
                var place=P(x,-.94f,Course(x)+R(-.68f,.78f));
                g.Box(place,P(R(.27f,.937f),.014f,.056f),new("9accc6"),Atan2(Course(x-.5f)-Course(x+.5f),1));
            }
            if(i is -36 or 27 or -227 or 135)
            {
                var hull=P(x,-.885f,Course(x));
                g.Ball(hull,P(.746f,.172f,.363f),beam,6,3);
                g.Pole(hull,hull+P(0,1.116f,0),.046f,.024f,oak,4);
                g.Tri(hull+P(0,1.067f,0),hull+P(0,.266f,0),hull+P(.589f,.332f,.092f),paper,Vector3.Back);
                glow.Ball(hull+P(-.418f,.221f,.038f),P(.077f,.129f,.081f),brass,5,3);
            }
        }
        // Three irregular ridges. Each peak has a dark cleft on one face
        // and a slanted, slightly overhanging snow field.
        for(int band=0;band<3;band++)
        for(int x=start;x<stop;x+=6)
        {
            float z=-17.62f-band*8.74f+R(-2.31f,1.92f);
            var p=P(x+R(-1.3f,1.25f),-1.09f,z);
            float h=R(5.33f,9.12f)+band*3.13f;
            var crown=p+P(R(-2.36f,2.59f),h,R(-1.93f,1.81f));
            var tint=deep.Lerp(haze,.15f*band+R(.127f,.31f));
            float shoulder=R(5.87f,7.53f);
            for(int i=0;i<8;i++)
            {
                Vector3 Side(int k)=>p+P(Cos(k*Tau/8)*shoulder,-1.89f,Sin(k*Tau/8)*shoulder);
                Vector3 Drift(int k)=>Side(k).Lerp(crown,.718f+.16f*Sin((k%8)*5.49f+x));
                var edge=Drift(i);
                var next=Drift(i+1);
                var slope=Side(i).Lerp(Side(i+1),.5f)+P(.83f,.68f,.69f);
                var outside=slope-p;
                g.Tri(edge,next,slope,Tint(tint,.81f),outside);
                g.Tri(edge,slope,Side(i),Tint(tint,1.14f),outside);
                g.Tri(next,Side(i+1),slope,tint,outside);
                g.Tri(edge,next,crown,Tint(snow,.78f+.16f*Cos(i+x)),outside);
            }
        }
        // Wheel ruts wind between the houses on both banks.
        foreach(int bank in new[]{-1,1})
        {
            Vector3 Track(float x,float edge)
            {
                float z=ValeRoad(x,bank)+edge;
                return Turf(x,z)+P(0,.134f,0);
            }
            Color ochre=chalk.Lerp(deep,.34f);
            for(float x=start;x<stop;x+=.5f)
            {
                float size=bank>0?.296f:.213f;
                g.Quad(Track(x,-size),Track(x,size),Track(x+.5f,size),Track(x+.5f,-size),ochre,Vector3.Up);
            }
        }
        foreach(int x in new[]{-119,-29,-7,14,66,103})
        {
            if(x<start || x>=stop)continue;
            float creek=Course(x);
            float run=ValeRoad(x,1)-ValeRoad(x,-1);
            var centre=P(x,-.202f,.5f*(ValeRoad(x,1)+ValeRoad(x,-1)));
            g.Box(centre,P(1.11f,.48f,run),deep);
            foreach(float side in new[]{-.45f,.45f})
                g.Box(centre+P(side,.21f,0),P(.148f,.422f,run),chalk);
            for(int i=-2;i<=2;i++)
            {
                g.Box(P(x,-.56f,creek+i*1.94f),P(1.254f,.972f,.628f),chalk);
                if(i==0)continue;
                glow.Box(P(x+.413f,.422f,creek+i*1.94f),P(.123f,.21f,.171f),paper);
            }
        }

        // Small-scale pasture, hay stooks and orchard rows.
        for(int i=start+3;i<stop-3;i+=9)
        {
            if(Abs(i)<7 || Abs(i+69)<6)continue;
            int side=Abs(i)%4<2?1:-1;
            float z=Course(i)+side*9.38f;
            float skew=R(-.44f,.421f),longer=R(.789f,1.321f);
            Vector3 Plot(int j,int k)
            {
                float x=i+j+.083f*k;
                return Turf(x,z+skew*j+k*longer+.118f*Sin(k*1.41f)) + P(0,.129f,0);
            }
            var field=grass.Lerp(new("bda071"),R(.32f,.92f));
            for(int j=-3;j<3;j++)
            for(int k=-3;k<3;k++)
            {
                var a=Plot(j,k);
                if(Abs(a.Z-Course(a.X))<6.45f || k>1 && j==-3 || k<=-2 && j==2)continue;
                g.Quad(a,Plot(j+1,k),Plot(j+1,k+1),Plot(j,k+1),Tint(field,k%2==0?.96f:.875f),Vector3.Up);
                if(j is -2 or 2 && k%2==0)
                    g.Pole(a,a+P(0,.47f,0),.25f,.057f,new("b38955"),4);
            }
        }
        for(int n=0;n<638;n++)
        {
            float x=R(start,stop),z=R(-14,28);
            if(Abs(z-Course(x))<2.19f || x*x+(z-4)*(z-4)<19 || Abs(x+69)<1.86f ||
                Abs(z-ValeRoad(x,1))<.93f || Abs(z-ValeRoad(x,-1))<.81f)continue;
            float mass=Sin(.362f*x)+Cos(.54f*z)-.94f*Sin(.55f*x+.26f*z);
            if(z<13 && mass<.31f || z>=13 && mass<-.73f)continue;
            var a=Turf(x,z)-P(0,.294f,0);
            float h=R(.916f,1.99f)*(.89f+.79f*Mathf.SmoothStep(9,23,z));
            var tint=pines.Lerp(verdigris,R(.04f,.32f)).Lerp(haze,.036f+.17f*Mathf.SmoothStep(1,21,-z));
            g.Pole(a,a+P(0,h,0),h*.362f,.018f,tint,4);
            g.Pole(a+P(0,h*.36f,0),a+P(0,h*1.164f,0),h*.293f,.009f,Tint(tint,1.14f),4);
        }
        if(start<=-69 && stop>-69)
        {
            float z=Course(-69);
            var anchor=P(-69,.63f,z);
            // The abandoned rail line continues far below.
            for(int i=-4;i<=4;i++)
            {
                var a=anchor+P(0,0,i*1.58f);
                g.Box(a-P(0,1.36f,0),P(.709f,2.79f,.68f),chalk);
                g.Box(a,P(1.06f,.43f,1.61f),deep);
                if(i%2==1)glow.Ball(a+P(.38f,.34f,.03f),P(.11f,.144f,.112f),paper,5,3);
            }
        }
    }
}
