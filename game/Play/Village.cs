using Godot;
using System;
using Catallaxy.World;
using static System.MathF;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    static readonly Color beam=new("533b33"),wood=new("986444"),oak=new("bd8c57"),
        brass=new("e3b759"),stone=new("928981"),iron=new("444154"),
        red=new("a54231"),paper=new("ffe697"),jade=new("3d9982");
    static void Bridge(Geometry g,V center,float length,float width)
    {
        var p=Clearing.Ground(center,.04f);
        int n=(int)Round(length/.32f);
        for(int i=0;i<n;i++)
        {
            float x=length*((i+.5f)/n-.5f);
            g.Box(p+P(x,0,0),P(length/n-.022f,.114f,width+.07f*Sin(i)),Tint(oak,.72f+.13f*Sin(i*4.12f)));
            foreach(int s in new[]{-1,1})
                g.Box(p+P(x,.06f,s*(width*.5f-.25f)),P(.048f,.025f,.051f),iron);
        }
        foreach(int s in new[]{-1,1})
        {
            var a=p+P(0,0,width*s*.48f);
            g.Box(a+P(0,.66f,0),P(length+.28f,.12f,.16f),wood);
            g.Box(a+P(0,.35f,0),P(length,.064f,.098f),beam);
            int k=(int)Ceiling(length/1.82f);
            for(int i=0;i<=k;i++)
            {
                var post=a+P(length*(i/(float)k-.5f),0,0);
                g.Box(post+P(0,.4f,0),P(.25f,.86f,.24f),beam);
                g.Box(post+P(0,.81f,0),P(.29f,.07f,.29f),brass);
                if(i==k || i==0)Lamp(g,post,.78f);
            }
        }
    }

    static void Lamp(Geometry g,Vector3 foot,float h)
    {
        g.Box(foot+P(0,h/2,0),P(.135f,h,.137f),beam);
        var a=foot+Vector3.Up*h;
        g.Box(a+P(0,.29f,0),P(.31f,.57f,.31f),paper);
        foreach(int s in new[]{-1,1})
        {
            g.Box(a+P(s*.153f,.293f,.153f),P(.043f,.58f,.042f),red);
            g.Box(a+P(0,.29f+s*.165f,0),P(.33f,.027f,.33f),wood);
        }
        g.Box(a+P(0,.626f,0),P(.44f,.14f,.44f),red);
        g.Pole(a+P(0,.686f,0),a+P(0,.91f,0),.277f,.017f,beam,4);
        g.Ball(a+P(0,.91f,0),Vector3.One*.081f,brass);
    }

    readonly SpotLight3D millLamp=new(){
        LightColor=new("ffd683"),ShadowEnabled=true,LightEnergy=0,Visible=false,
        SpotRange=10,SpotAngle=35,SpotAttenuation=.53f,SpotAngleAttenuation=.73f,
        ShadowOpacity=.94f,ShadowBias=.05f,ShadowNormalBias=.29f
    };
    internal static readonly V Dock=new(-6.77f,-4.58f);
    internal const float WheelYaw=-.81f,WheelStep=.0059f;
    internal const int Buckets=16;
    internal static readonly Vector3 Hub=P(-8.36f,1.52f,-6.32f);
    internal static readonly V Axle=new(Cos(WheelYaw),-Sin(WheelYaw)),Flow=new(Sin(WheelYaw),Cos(WheelYaw));

    void Sign(Geometry g,V at,float yaw=0)
    {
        var a=Clearing.Ground(at);
        g.Box(a+P(0,.83f,0),P(.17f,1.66f,.18f),beam);
        for(int i=0;i<2;i++)
        {
            var f=a+P(.17f,1.36f-i*.34f,.09f);
            g.Box(f,P(1.3f,.309f,.17f),wood,yaw);
            g.Box(f+P(.64f,0,0),P(.214f,.218f,.172f),wood,0,.785f);
            for(int l=0;l<3;l++)
                g.Box(f+P(.18f*l-.21f,0,.089f),P(.091f,.123f,.029f),paper,0,(i-l)*.68f);
        }
    }
    static void Fence(Geometry g,V first,int count)
    {
        var a=Clearing.Ground(first);
        for(int i=0;i<=count;i++)
        {
            var p=a+P(1.34f*i,.38f,0);
            g.Box(p,P(.166f,.92f,.166f),wood,0,.071f*Sin(i));
            g.Box(p+P(0,.381f,0),P(.182f,.074f,.182f),beam);
            if(i<count)
                foreach(float h in new[]{-.135f,.184f})g.Box(p+P(.67f,h,.104f),P(1.37f,.119f,.093f),oak,0,Sin(i)*.047f);
        }
    }
    System.Collections.Generic.IEnumerable<string> Village()
    {
        var g=new Geometry();
        foreach(var home in Bellhouse.All)
        {
            yield return "Die Häuser am Markt";
            var kind=WorkshopFor(home);
            var house=new Joinery(kind).Build(world);
            var material=Dress(house,home.At,true);
            lodgings.Add(new(home,house,material));
            if(kind==House.Guild)clockFace=material;
            house.Scale=Vector3.One*home.Scale;
            house.RotationDegrees=P(0,home.Yaw,0);
        }
        yield return "Die Häuser am Markt";
        Mill();
        foreach(var (at,length,width,style) in spans)TimberSpan(at,length,width,style);
        Street();
        foreach(var p in Province.Posts)
        {
            var a=Clearing.Ground(p);
            g.Pole(a,a+P(0,1.55f,0),.194f,.148f,wood);
            g.Pole(a+P(0,1.35f,0),a+P(0,1.56f,0),.192f,.183f,iron);
            g.Box(a+P(0,1.41f,.194f),P(.2f,.2f,.06f),brass,0,.785f);
        }
        foreach(var s in Province.Crossings)
            foreach(var p in new[]{s.Left,s.Right})
            for(int i=-1;i<=1;i+=2)
            {
                var a=Clearing.Ground(p)+P(0,0,i*1.42f);
                Mooring(g,a);
            }

        // A shared landmark for map discovery, never a body collider.
        Waystones();
        g.Build(world);
    }
}
