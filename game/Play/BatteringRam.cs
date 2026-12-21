using System;
using static System.MathF;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// The armature, head and wheels move independently, all driven by the
// authoritative escort progress. Decorative parts have no collision.
internal sealed partial class Landscape
{
    Node3D? cart;
    Node3D chassis=null!,pendulum=null!;
    readonly Node3D[] axles=new Node3D[2],drums=new Node3D[2];
    readonly Node3D[] occupation=new Node3D[2];
    ShaderMaterial carriagePaint=null!;
    static readonly Color oxblood=new("9e2931"),cinnabar=new("df4542"),bellGold=new("ffbc57"),
        giltEdge=new("ffe5a0"),peacock=new("226072");
    float travel;
    long escorted=-1;

    void BuildRam()
    {
        cart=new();castle!.AddChild(cart);
        chassis=new();cart.AddChild(chassis);
        pendulum=new(){Position=P(-.154f,2.52f,0)};chassis.AddChild(pendulum);
        Pixels.Shadow(cart,treeShadow,P(-.07f,.04f,0),4.42f);
        carriagePaint=new(){Shader=GD.Load<Shader>("res://Play/armour.gdshader")};
        var frame=new Geometry();
        var ram=new Geometry();
        var shade=new Color("341d2e");
        var gold=new Color("d38a35");
        const float reach=1.28f;
        for(int s=-1;s<=1;s+=2)
        {
            // Iron-wrapped spokes and two revolving axles.
            var wheel=new Geometry();
            wheel.Pole(P(0,0,-1.34f),P(0,0,1.34f),.135f,.135f,beam);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 c=P(0,0,side*1.07f);
                Vector3 Axis(int n,float r)=>P(Cos(n*Tau/18),Sin(n*Tau/18),0)*r;
                for(int i=0;i<18;i++)
                {
                    var p=c+Axis(i,.618f);
                    wheel.Pole(p,c+Axis(i+1,.618f),.107f,.107f,iron,6);
                    wheel.Pole(c+Axis(i,.505f),c+Axis(i+1,.505f),.098f,.098f,oak,6);
                    if(i%2==1)continue;
                    wheel.Pole(c,c+Axis(i,.589f),.084f,.064f,wood,5);
                    wheel.Ball(p+P(0,0,side*.102f),Vector3.One*.051f,brass,5,4);
                }
                wheel.Pole(c-P(0,0,side*.12f),c+P(0,0,side*.16f),.214f,.214f,iron,10);
                wheel.Pole(c+P(0,0,side*.15f),c+P(0,0,side*.29f),.177f,.106f,bellGold,8);
            }
            var axle=wheel.Build(cart);axle.MaterialOverride=carriagePaint;
            axle.Position=P(s*reach-.23f,.69f,0);
            axles[(s+1)/2]=axle;
            var rail=P(-.23f,.87f,s*.802f);
            frame.Box(rail,P(3.71f,.189f,.21f),beam);
            frame.Box(rail+P(0,.141f,0),P(3.77f,.095f,.27f),gold);
            for(int h=-1;h<=1;h+=2)
            {
                var joint=rail+P(reach*h,0,0);
                frame.Pole(joint,joint+P(0,1.79f,-s*.386f),.138f,.105f,wood,6);
                frame.Pole(joint,joint+P(.926f*-h,1.56f,-s*.21f),.087f,.081f,oak,5);
                frame.Box(joint+P(0,1.386f,-s*.281f),P(.284f,.258f,.3f),gold);
                frame.Box(joint+P(0,1.641f,-s*.34f),P(.24f,.27f,.292f),iron);
                frame.Pole(joint+P(.418f*-h,1.47f,-.41f*s),joint+P(0,2.164f,-.802f*s),.113f,.1f,wood);
            }

            // Overlapping lacquered slats rise towards a bronze ridge.
            for(int i=0;i<12;i++)
            {
                float dx=(i-5.5f)*.274f;
                float raised=.101f*Pow(Abs(dx)/1.53f,2);
                for(int tier=0;tier<3;tier++)
                {
                    var a=P(dx-.32f,2.931f-tier*.213f+raised,s*(.184f+tier*.34f));
                    var tile=i is 0 or 11?gold:(i+tier)%2==0?oxblood:cinnabar;
                    frame.Box(a,P(.269f,.091f,.487f),tile,0,0,s*.619f);
                    if(tier!=2)continue;
                    var edge=a+P(0,-.162f,s*.19f);
                    frame.Box(edge,P(.286f,.127f,.108f),bellGold);
                    if(i%2==1)frame.Tri(edge+P(-.13f,0,0),edge+P(.13f,0,0),edge+P(0,-.29f,s*.032f),oxblood,P(0,0,s));
                }
            }
            var badge=P(-.32f,2.657f,s*.717f);
            frame.Box(badge,P(.91f,.143f,.88f),bellGold,0,0,s*.619f);
            frame.Box(badge+P(0,.093f,s*.035f),P(.777f,.113f,.748f),peacock,0,0,s*.619f);
            for(int j=-1;j<=1;j+=2)
                frame.Pole(badge+P(0,.053f,s*.338f),badge+P(.26f*j,.31f,-s*.183f),.043f,.075f,giltEdge,5);
            frame.Ball(badge+P(0,.265f,-s*.032f),Vector3.One*.082f,giltEdge,6,4);

            for(int j=-1;j<=1;j+=2)
            {
                var at=P(j*.94f,0,s*.153f);
                ram.Pole(at,at+P(0,-1.134f,s*.158f),.052f,.052f,towerTrim,6);
                for(int k=1;k<7;k++)
                    ram.Pole(at+P(0,-.161f*k,s*.023f*k),at+P(0,-.161f*k-.051f,s*.023f*k),.079f,.079f,brass,6);
            }
        }
        frame.Pole(P(-2.01f,3.124f,0),P(1.377f,3.124f,0),.121f,.12f,brass,10);
        frame.Pole(P(-2.08f,2.093f,0),P(-2.08f,3.916f,0),.068f,.047f,gold);
        frame.Ball(P(-2.08f,3.916f,0),Vector3.One*.135f,giltEdge,7,5);
        frame.Tri(P(-2.097f,3.824f,0),P(-3.17f,3.71f,-.09f),P(-2.097f,3.248f,0),oxblood,Vector3.Back);
        frame.Tri(P(-2.097f,3.75f,.019f),P(-2.84f,3.691f,-.013f),P(-2.097f,3.44f,.012f),bellGold,Vector3.Back);
        frame.Build(chassis).MaterialOverride=carriagePaint;

        // A great bronze ram with two spiralling horns, pitched forward
        // on a timber suspended from four cords.
        Vector3 log=P(0,-1.182f,0);
        ram.Pole(log+P(-2.063f,0,0),log+P(1.773f,0,0),.29f,.369f,oak,12);
        foreach(float dx in new[]{-2f,-1f,-.61f,.736f,1.081f,1.39f,1.619f})
        {
            float radius=.395f+dx*.021f;
            ram.Pole(log+P(dx,0,0),log+P(dx+.134f,0,0),radius,radius,iron,10);
            ram.Pole(log+P(dx,0,0),log+P(dx+.051f,0,0),radius+.018f,radius+.018f,bellGold,10);
        }
        var skull=log+P(1.984f,.143f,0);
        ram.Ball(skull,P(.577f,.537f,.493f),brass,10,7);
        ram.Pole(skull+P(.292f,0,0),skull+P(.713f,-.254f,0),.392f,.314f,gold,9);
        ram.Box(skull+P(.735f,-.235f,0),P(.173f,.417f,.588f),iron,0,-.079f);
        for(int s=-1;s<=1;s+=2)
        {
            var eye=skull+P(.321f,.139f,s*.372f);
            ram.Ball(eye,P(.139f,.083f,.076f),shade);
            ram.Ball(eye+P(.042f,0,s*.043f),Vector3.One*.055f,giltEdge,6,5);
            ram.Pole(eye+P(.17f,.063f,-s*.072f),eye+P(-.176f,.21f,s*.097f),.04f,.092f,bellGold);
            Vector3 Curl(float t)
            {
                float dist=.479f-.334f*t;
                return skull+P(-.307f+dist*Cos(t*6.79f+.197f),.25f+dist*Sin(t*6.79f+.197f),s*(.355f+.353f*t));
            }
            for(int i=0;i<18;i++)
            {
                float d=i/18f;
                ram.Pole(Curl(d),Curl((i+1)/18f),.167f-.107f*d,.157f-.111f*d,i%3==1?bellGold:giltEdge,7);
            }
        }
        ram.Build(pendulum).MaterialOverride=carriagePaint;
    }
}
