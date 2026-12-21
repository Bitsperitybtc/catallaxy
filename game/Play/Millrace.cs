using System;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    void Mill()
    {
        var loading=new Joinery(House.Mill);
        loading.LampPost(Clearing.Ground(Dock),2.346f);
        millLamp.Position=Clearing.Ground(Dock)+P(-.29f,2.804f,-.062f);
        world.AddChild(millLamp);
        millLamp.LookAt(P(-13,1.66f,-6.49f));
        loading.Aqueduct();
        for(int i=0;i<19;i++)
        {
            float z=-6.54f+i*.264f;
            loading.Boulder(P(Province.River(z)-1.4f,.02f,z),i);
        }
        var support=loading.Place(world);
        var coat=Dress(support,default,false,.091f);
        faces.Add(new(coat,Dock,.641f));
        wheel=new Joinery(House.Mill).Wheel(world);
        var basin=Dress(wheel,new V(Hub.X,Hub.Z),true,.064f);
        basin.SetShaderParameter("paddle",true);
        wheel.Position=Hub;
    }
}

internal sealed partial class Joinery
{
    internal void Boulder(Vector3 p,int i)=>
        g.Ball(p,P(.26f,.173f,.288f),Tint(brick,.88f+.23f*Sin(7*i)),7,4);

    internal void Aqueduct()
    {
        var p=Landscape.Hub;
        var axis=Clearing.Ground(Landscape.Axle);
        var down=Clearing.Ground(Landscape.Flow);
        var up=Vector3.Up;
        var angle=Landscape.WheelYaw;
        g.Pole(p-3.93f*axis,p+1.178f*axis,.19f,.17f,walnut,10);
        for(int i=0;i<6;i++)
        {
            float x=-3.332f+i*.336f;
            g.Pole(p+x*axis,p+(x+.093f)*axis,.231f,.229f,i==0 || i==5?brass:slate,10);
        }
        // Triangular bracing beneath the bearings and a broad iron axle cap.
        foreach(int s in new[]{-1,1})
        {
            var top=p+s*.94f*axis;
            for(int side=-1;side<=1;side+=2)
            {
                var basePoint=top+.756f*side*down-1.6f*up;
                Beam(basePoint,top,.185f,shaft);
                Beam(basePoint+axis*s*.099f,top+axis*s*.099f,.05f,oak);
                for(int j=0;j<3;j++)
                {
                    float d=.442f-j*.07f;
                    var q=basePoint+P(0,.141f+j*.14f,0)-side*down*(j*.041f);
                    g.Box(q,P(d,.127f,d+.103f),j==0?slate:j==1?brick:lintel,angle);
                }
                var cross=basePoint.Lerp(top,.413f)+axis*s*.128f;
                Nail(cross,.043f);
            }
            g.Box(top-P(0,.864f,0),P(.171f,.141f,1.087f),cedar,angle);
            g.Box(top-P(0,.521f,0),P(.133f,.136f,.691f),shaft,angle);
            g.Box(top,P(.332f,.411f,.839f),cedar,angle);
            g.Box(top+.213f*up,P(.394f,.065f,.872f),oak,angle);
            foreach(int j in new[]{-1,1})
            {
                g.Box(top+j*down*.377f,P(.355f,.491f,.088f),slate,angle);
                Band(top+j*down*.377f+P(0,.242f,0),.044f,.054f,brass,6);
            }
            g.Pole(top-.181f*axis,top+.192f*axis,.287f,.283f,slate,12);
            g.Pole(top+.193f*axis,top+.244f*axis,.263f,.253f,brass,12);
            g.Pole(top+.245f*axis,top+.263f*axis,.211f,.211f,walnut,12);
            g.Pole(top+.264f*axis,top+.281f*axis,.084f,.069f,brass,8);
        }
    }

    internal MeshInstance3D Wheel(Node3D owner)
    {
        const int count=Landscape.Buckets;
        var x=Vector3.Right;
        Vector3 Radius(float a,float d)=>P(0,Cos(a)*d,Sin(a)*d);
        // Heel and outer lip match the spray clock in Lanterns.cs.
        g.Pole(-x*.614f,x*.632f,.362f,.373f,shaft,16);
        var redOak=Paint("82452c",.719f);
        var heart=Paint("b26d3b",.657f);
        for(int i=0;i<count;i++)
        {
            float a=Tau*i/count,b=Tau*(i+1)/count;
            Color wood=Tint(cedar,i%2==0?1.18f:1.04f);
            // Three glued boards per scoop, each slightly worn at its end.
            for(int j=0;j<3;j++)
            {
                float r=1.462f+j*.171f;
                g.Box(Radius(a,r),P(R(1.256f,1.31f),.163f,.093f),Tint(wood,R(.863f,1.066f)),0,0,a);
                g.Box(Radius(a,r+.071f),P(1.296f,.021f,.112f),oak,0,0,a);
            }
            g.Box(Radius(a,1.889f),P(1.361f,.094f,.137f),redOak,0,0,a);
            g.Box(Radius(a,1.937f),P(1.301f,.017f,.136f),Tint(pine,.87f),0,0,a);
            for(int side=-1;side<=1;side+=2)
            {
                var offset=x*(side*.541f);
                Vector3 Side(float r,float angle,float extra=0)=>offset+x*extra*side+Radius(angle,r);
                for(int j=0;j<2;j++)
                {
                    g.Box(offset+Radius(a,1.685f)+x*(j==0?0:-.641f*side),
                        P(.069f,.558f,.133f),j==0?slate:shaft,0,0,a);
                    Nail(offset+Radius(a,1.94f)+x*(j==0?0:-.641f*side),.042f,brass);
                }
                if(i%2==0)
                {
                    Beam(offset,Side(1.58f,a),.146f,redOak);
                    Beam(Side(.37f,a,.082f),Side(1.494f,a,.082f),.042f,pine);
                    Beam(Side(.573f,a),Side(1.513f,b),.077f,shaft);
                    Beam(Side(.573f,a),Side(1.513f,a-Tau/count),.077f,shaft);
                    for(int j=0;j<2;j++)Nail(Side(.595f+j*.794f,a,.125f),.056f);
                }
                Beam(Side(1.568f,a),Side(1.568f,b),.173f,walnut);
                Beam(Side(1.514f,a,.098f),Side(1.514f,b,.098f),.08f,heart);
                Line(Side(1.629f,a,.094f),Side(1.629f,b,.094f),.026f,brass,5);
                Line(Side(.646f,a,.079f),Side(.646f,b,.079f),.048f,brass,5);
                var pin=Side(1.568f,a,.146f);
                Nail(pin,.077f,slate);
                Nail(pin+side*x*.039f,.056f);
            }
        }
        return g.Build(owner);
    }
}
