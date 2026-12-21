using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;

internal sealed partial class Joinery
{
    void Fit(Fixture f)
    {
        float w=f.Width,d=f.Depth;
        var a=P(f.X,boards,f.Z);
        // Dark edges in the joints under the weight-bearing furniture.
        g.Box(a+P(0,.015f,0),P(w+.047f,.012f,d+.047f),umberShadow);
        g.Box(a+P(0,.019f,0),P(w,.016f,d),curl);
        switch(f.Type)
        {
            case Fitting.Map:ReliefMap(a);break;
            case Fitting.Library:Library(a);break;
            case Fitting.Clock:Cabinet(a);break;
            case Fitting.Stove:Hearth(a,false);break;
            case Fitting.Bench:Supper(a);break;
            case Fitting.Tap:Draught(a);break;
            case Fitting.Kiln:Hearth(a,true);break;
            case Fitting.Plates:Ceramics(a,w,d);break;
            case Fitting.Wheel:PottersWheel(a);break;
            case Fitting.Nursery:HerbTray(a,w,d);break;
            case Fitting.Still:Retort(a,w,d);break;
            case Fitting.Flowers:WindowGarden(a,w,d);break;
            case Fitting.Cots:Bunk(a,w,d);break;
            case Fitting.Hide:Rack(a);break;
            case Fitting.StoveBench:ForestHeater(a);break;
            case Fitting.Hull:Hull(a);break;
            case Fitting.Nets:Creels(a);break;
            case Fitting.Buoys:Floats(a);break;
            case Fitting.Grain:
                Grain(a+P(.081f,0,.331f),.307f,.504f);
                Grain(a+P(-.137f,0,-.153f),.253f,.603f);
                Grain(a+P(.154f,0,-.439f),.209f,.421f);
                var fork=a+P(-.126f,.136f,-.21f);
                Line(fork,fork+P(-.182f,1.226f,.132f),.035f,pine);
                g.Box(fork+P(-.218f,1.26f,.143f),P(.084f,.251f,.229f),oak,0,.154f);
                break;
            case Fitting.Sieve:
                var table=Table(a,w,d,.586f);
                var s=table+P(.051f,.031f,0);
                Band(s,.254f,.119f,cedar,16);
                Band(s+P(0,.057f,0),.258f,.026f,brass,16);
                Band(s+P(0,.108f,0),.231f,.026f,cream,16);
                for(int i=0;i<24;i++)Nail(s+P(R(-.134f,.133f),.14f,R(-.128f,.131f)),R(.011f,.027f),chalk);
                LightBox(table+P(-.294f,.315f,-.102f),.611f);
                break;
            case Fitting.Quern:
                MillBed(a);
                break;
            case Fitting.Flume:Diorama(a,w,d);break;
            case Fitting.Measure:Floodmarks(a);break;
            case Fitting.Racks:Callipers(a,w,d);break;
            default:throw new ArgumentOutOfRangeException(nameof(f));
        }
    }

    Vector3 Table(Vector3 a,float w,float d,float height)
    {
        foreach(int s in new[]{-1,1})
        foreach(int t in new[]{-1,1})
        {
            var foot=a+P(s*(w*.5f-.086f),0,t*(d*.5f-.084f));
            g.Box(foot+Vector3.Up*height*.482f,P(.117f,height,.123f),s*t>0?shaft:cedar);
            g.Box(foot+Vector3.Up*.095f,P(.142f,.034f,.146f),brass);
            Beam(foot+P(0,height*.4f,0),foot+P(-s*.168f,height-.078f,0),.052f,oak);
        }
        var top=a+Vector3.Up*height;
        int n=(int)Ceiling(d/.203f);
        g.Box(top-P(0,.136f,0),P(w-.078f,.143f,d-.067f),walnut);
        g.Box(top-P(0,.096f,0),P(w-.063f,.027f,d-.043f),pine);
        for(int i=0;i<n;i++)
        {
            float z=(i+.5f)*d/n-d*.5f;
            g.Box(top+P(0,-.041f,z),P(w,.078f,d/n-.005f),Tint(cedar,R(.846f,1.193f)));
            g.Box(top+P(0,-.004f,z+d*.478f/n),P(w,.011f,.009f),oak);
            foreach(float x in new[]{-.469f*w,.469f*w})Band(top+P(x,-.011f,z),.014f,.016f,brass,5);
        }
        return top;
    }

    void Grain(Vector3 q,float r,float h)
    {
        var up=Vector3.Up*h;
        Color cloth=Paint("e5c181",.242f);
        g.Pole(q,q+up*.317f,r*.884f,r,cloth,11);
        g.Pole(q+up*.31f,q+up*.934f,r,r*.747f,cloth,11);
        g.Pole(q+up*.83f,q+up*.914f,r*.861f,r*.899f,pine,11);
        g.Pole(q+up*.907f,q+up*.954f,r*.899f,r*.823f,cream,11);
        for(int i=0;i<14;i++)
        {
            float t=Tau*i/14;
            var edge=P(Sin(t),0,Cos(t))*r;
            Line(q+edge*.989f+up*.316f,q+edge*.78f+up*.847f,.006f,i%2==0?pine:cream,4);
        }
        g.Ball(q+up*.916f,P(r*.717f,.082f,r*.744f),straw,11,5);
        for(int j=0;j<34;j++)
        {
            float t=j*2.3999f;
            float u=Sqrt(j/34f);
            var p=q+up*.94f+P(Sin(t)*r*u*.684f,.08f*(1-u*u),Cos(t)*r*u*.684f);
            g.Box(p,P(.041f,.029f,.024f),j%3==0?cream:brass,t,0,.24f);
        }
        var stamp=q+P(0,.494f*h,r*.969f);
        Line(stamp,stamp+P(0,0,.021f),r*.273f,wine,8);
        Line(stamp+P(.012f,.026f,.027f),stamp+P(.042f,.093f,.028f),.017f,fern);
    }

    void MillBed(Vector3 a)
    {
        var hub=a+P(.019f,.583f,.279f);
        var up=Vector3.Up;
        var stone=Paint("c69f83",.519f);
        Band(hub-up*.553f,.479f,.157f,slate,14);
        Band(hub-up*.413f,.427f,.281f,oldwall,14);
        Band(hub-up*.147f,.468f,.124f,brick,14);
        Band(hub-up*.074f,.471f,.048f,brass,14);
        Band(hub-up*.022f,.464f,.173f,stone,18);
        for(int i=0;i<14;i++)
        {
            var dir=P(Sin(i*Tau/14),0,Cos(i*Tau/14));
            var p=hub+dir*.463f;
            g.Box(p+up*.068f,P(.017f,.178f,.019f),oldwall,i*Tau/14);
        }
        var back=a+P(.018f,.981f,-.391f);
        var axle=back+P(.688f,0,0);
        Line(axle,back-P(.538f,0,0),.077f,shaft,10);
        foreach(int s in new[]{-1,1})
        {
            var p=back+P(.401f*s,0,0);
            g.Box(p-P(0,.394f,0),P(.154f,1.226f,.166f),cedar);
            g.Box(p-P(0,.151f,0),P(.241f,.232f,.239f),walnut);
            g.Box(p-P(0,.066f,0),P(.244f,.048f,.241f),brass);
            g.Box(p+up*.146f,P(.191f,.059f,.193f),oak);
            var shoe=hub+P(s*.424f,-.093f,-.211f);
            Beam(p-P(0,.35f,0),shoe,.068f,shaft);
        }
        var chute=a+P(-.311f,1.107f,-.121f);
        g.Pole(chute-P(0,.244f,0),chute+P(0,.111f,0),.111f,.321f,oak,4);
        g.Pole(chute+P(0,.074f,0),chute+P(0,.137f,0),.339f,.336f,walnut,4);
        Band(chute+P(0,.136f,0),.262f,.009f,straw,4);
        Line(chute-P(0,.196f,0),hub+P(0,.245f,0),.086f,cedar,6);
        for(int i=0;i<23;i++)
            Nail(chute+P(R(-.115f,.135f),.146f,R(-.105f,.1f)),.024f,cream);
    }
    internal void Gear(bool vertical)
    {
        int n=vertical?24:18;
        float r=vertical?.505f:.37f;
        Vector3 Rim(float a,float size,float z=0)=>P(size*Sin(a),size*Cos(a),z);
        for(int i=0;i<n;i++)
        {
            float t=i*Tau/n,u=(i+1)*Tau/n;
            g.Box(Rim(t,r),P(.067f,.112f,.073f),oak,0,-t);
            var front=Rim(t,r*.946f,.057f);
            var back=Rim(t,r*.746f,.057f);
            var next=Rim(u,r*.946f,.057f);
            var inner=Rim(u,r*.746f,.057f);
            g.Quad(front,back,inner,next,brass,Vector3.Back);
            g.Quad(front,back,inner,next,brass,Vector3.Forward);
            Line(front,next,.022f,walnut);
            Line(back,inner,.013f,pine);
            if(i%3==0)
            {
                Beam(P(0,0,.051f),front,.066f,cedar);
                Nail(front+P(0,0,.027f),.024f,straw);
            }
        }
        Line(P(0,0,-.077f),P(0,0,.16f),.117f,shaft,10);
        Line(P(0,0,.142f),P(0,0,.201f),.074f,brass,8);
    }
}
