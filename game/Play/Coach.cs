using System;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    internal static V Station(V spot,bool high)=>spot-new V(0,high?2.54f:1.393f);
    void Railcar(V spot,bool high)
    {
        V at=Station(spot,high);
        var train=new Joinery(House.Herbalist);
        var track=new Joinery(House.Herbalist);
        Dress(track.Sleepers(world,high),at,false,.46f);
        var window=Dress(train.Coach(world,high),at,false,.113f);
        faces.Add(new(window,at,.733f));
        Pixels.Shadow(world,treeShadow,Clearing.Ground(at),4.63f);
    }
}
internal sealed partial class Joinery
{
    internal MeshInstance3D Sleepers(Node3D owner,bool high)
    {
        int begin=high?-4:-12,end=high?12:4;
        for(int i=begin;i<=end;i++)
        {
            float x=i*.529f;
            Box(x,.026f,0,.233f,.073f,R(1.759f,2.079f),Tint(cedar,R(.714f,1.046f)),R(-.024f,.024f));
            foreach(int s in new[]{-1,1})
            {
                float z=.718f*s;
                Box(x,.069f,z,.199f,.027f,.284f,slate);
                Band(P(x,.085f,z+s*.099f),.034f,.028f,walnut,6);
                if(dice.Next(4)!=0)g.Ball(P(x+.28f,0,R(.57f,.926f)*s),P(.105f,.057f,.099f),ash,5,3);
            }
        }
        foreach(int s in new[]{-1,1})
        {
            float len=(end-begin+1)*.529f;
            float mid=(end+begin)*.5f*.529f;
            float z=.718f*s;
            Box(mid,.096f,z,len,.066f,.081f,ash);
            Box(mid,.139f,z,len,.039f,.102f,silver);
            float buffer=(high?-1:1)*2.141f;
            Box(buffer,.262f,z,.253f,.417f,.21f,shaft);
            Box(buffer,.491f,z,.284f,.058f,.255f,slate);
            Nail(P(buffer,.289f,z+.104f),.059f);
        }
        return g.Build(owner);
    }
    void Rim(Vector3 p,int side,float distance,float r,float a,Color c)
    {
        var z=Vector3.Back*side;
        g.Pole(p+z*distance,p+z*(distance+a),r,r,c,12);
    }
    void Axle(Vector3 p,int side)
    {
        Rim(p,side,-.068f,.331f,.127f,slate);
        Rim(p,side,.059f,.296f,.034f,brass);
        Rim(p,side,.093f,.263f,.018f,umber);
        for(int j=0;j<8;j++)
        {
            var v=P(Cos(j*PI*.25f),Sin(j*PI*.25f),0);
            var boss=p+P(0,0,.118f*side);
            Line(boss,boss+.264f*v,.031f,oak,4);
        }
        Rim(p,side,.116f,.129f,.053f,brass);
        Rim(p,side,.17f,.08f,.062f,walnut);
        Rim(p,side,.232f,.044f,.017f,straw);
    }

    Vector3 Crown(float x,float z,float lift=0)
    {
        float a=z*1.022f;
        return P(x,2.48f+Cos(a)*.632f+lift,z);
    }

    internal MeshInstance3D Coach(Node3D owner,bool high)
    {
        var trim=Paint("2e625e",.751f);
        var tile=Paint("30767b",.883f);
        Box(0,.558f,0,2.981f,.122f,1.764f,umber);
        Box(0,.724f,0,3.012f,.211f,1.88f,shaft);
        Box(0,.808f,0,3.086f,.061f,1.951f,pine);
        for(int i=0;i<15;i++)Box(0,1.142f,(i-7)*.111f,2.726f,.652f,.099f,i%2==0?cedar:walnut);
        foreach(int s in new[]{-1,1})
        {
            foreach(int t in new[]{-1,1})
            {
                float x=t*1.075f;
                Axle(P(x,.484f,.735f*s),s);
                var rear=P(1.311f*t,1.637f,.836f*s);
                g.Box(rear,P(.186f,1.992f,.165f),shaft);
                for(int k=0;k<4;k++)g.Box(rear+P(0,k*.511f-.672f,0),P(.208f,.081f,.199f),brass);
                var point=rear+P(0,.888f,.038f*s);
                Beam(point+P(-.373f*t,0,0),point-P(0,.33f,0),.071f,walnut);
            }
            float z=.836f*s;
            Box(0,1.116f,z,2.567f,.672f,.09f,trim);
            for(int i=-8;i<=8;i++)
                Box(i*.142f,1.148f,z+.052f*s,.13f,.486f,.073f,Tint(wine,R(.815f,1.11f)));
            Box(0,.892f,z+.056f*s,2.794f,.072f,.169f,brass);
            Box(0,1.431f,z+.044f*s,2.739f,.049f,.117f,brass);
            Box(0,1.488f,z+.041f*s,2.811f,.067f,.184f,walnut);
            Box(0,1.971f,z,.132f,1.171f,.137f,shaft);
            Box(0,2.526f,z,2.895f,.198f,.171f,trim);
            Box(0,2.432f,z,2.899f,.034f,.173f,brass);
            for(int j=-1;j<=1;j+=2)
            {
                float x=j*.638f;
                Box(x,1.961f,z-.033f*s,1.108f,.917f,.044f,coal);
                Box(x,1.962f,z+.037f*s,1.023f,.839f,.042f,lamp);
                Box(x,1.929f,z+.086f*s,.041f,.866f,.031f,walnut);
                Box(x,2.149f,z+.086f*s,1.083f,.043f,.037f,walnut);
                Box(x,1.701f,z+.078f*s,1.03f,.026f,.044f,pine);
            }
            Box(s*1.364f,1.968f,0,.078f,1.079f,1.484f,trim);
            Box(1.364f*s,1.898f,0,.101f,.733f,1.134f,lamp);
            Box(1.392f*s,1.928f,0,.102f,.783f,.074f,walnut);
            Box(1.398f*s,1.99f,0,.108f,.049f,1.166f,walnut);
            LightBox(P(1.385f*s,1.994f,.981f),1.121f);
            g.Box(P(1.517f*s,.722f,0),P(.183f,.139f,.283f),slate);
        }
        // Patinated vault with raised brass seams and a clerestory.
        for(int i=0;i<16;i++)
        {
            float d=(i/8f-1)*1.092f,e=((i+1)/8f-1)*1.092f;
            var a=Crown(-1.65f,d);var b=Crown(1.65f,d);
            var l=Crown(-1.65f,e);var r=Crown(1.65f,e);
            g.Quad(a,b,r,l,Tint(tile,.964f+.047f*Cos(i*17)),Vector3.Up);
            g.Quad(a,b,r,l,umber,Vector3.Down);
            foreach(int s in new[]{-1,1})
            {
                float x=s*1.483f;
                g.Tri(P(x,2.536f,0),Crown(x,d),Crown(x,e),trim,Vector3.Right*s);
                Line(Crown(x,d),Crown(x,e),.033f,brass,4);
                x=s*1.677f;
                Line(Crown(x,d),Crown(x,e),.073f,walnut,5);
                Line(Crown(x,d,.056f),Crown(x,e,.056f),.024f,pine,4);
                x=s*.682f;
                Line(Crown(x,d),Crown(x,e),.027f,brass,5);
            }
        }
        foreach(int s in new[]{-1,1})
        {
            var a=Crown(-1.702f,s*1.091f);var b=Crown(1.702f,s*1.091f);
            Line(a,b,.059f,brass);
            Nail(a,.072f);Nail(b,.072f);
        }
        Box(0,3.148f,0,1.923f,.316f,.626f,trim);
        for(int i=-4;i<=4;i++)Box(i*.201f,3.155f,.327f,.164f,.139f,.077f,honey);
        Box(0,3.344f,0,2.076f,.088f,.741f,brass);
        Box(0,3.392f,0,2.023f,.054f,.708f,tile);
        if(high)Box(0,3.427f,.02f,1.863f,.045f,.543f,Paint("ccd7dc"));
        SunSign(P(0,1.161f,.984f),.266f,trim);
        return g.Build(owner);
    }
}
