#nullable enable
using System;
using System.Collections.Generic;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Cistern
{
    readonly record struct Minnow(Pond Pool,float Phi,float Radius,float Time,float Size,float Height,float Shade,bool Jump);
    readonly List<Minnow> minnows=[];
    MultiMesh fish=null!;
    partial void BeginFish()
    {
        foreach(var pool in ponds)
        {
            if(pool.Bells==0)continue;
            int n=pool.Bells>4?9:5;
            float a=R(0,Tau),speed=(dice.Next(2)==0?-1:1)*R(.29f,.45f);
            for(int i=0;i<n;i++)
            {
                bool odd=i==0 && pool.Bells>1;
                float scale=odd?R(.619f,.919f):R(.25f,.53f);
                minnows.Add(new(pool,a+.162f*i+R(-.127f,.126f),R(.364f,.641f),speed*R(.933f,1.08f),
                    scale,R(-.31f,.233f),R(0,1),odd));
            }
        }
        var artist=new Joinery(House.Gauges);
        artist.GlassFish();
        var body=artist.Place(Root);
        body.Visible=false;
        fish=new MultiMesh{Mesh=body.Mesh,TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,
            InstanceCount=minnows.Count,VisibleInstanceCount=0};
        var pigment=Brush("glassfish");
        Root.AddChild(new MultiMeshInstance3D{Multimesh=fish,MaterialOverride=pigment,ExtraCullMargin=2.3f});
    }
    void Swim(V at,int time)
    {
        float t=time/60f;
        int n=0;
        foreach(var fry in minnows)
        {
            var k=fry.Pool;
            if(Abs(k.At.X-at.X)>35 || Abs(k.At.Y-at.Y)>42)continue;
            if(world.Config.Reduced && fry.Size<.39f)continue;
            Vector3 Track(float clock)
            {
                float a=fry.Phi+clock*fry.Time;
                float r=fry.Radius+.074f*Sin(.77f*clock+fry.Phi*7.11f);
                float rise=fry.Jump?Pow(Max(0,Sin(1.87f*a+fry.Phi)),3)*2.6f:0;
                float yy=fry.Height-.094f+.218f*Sin(2.081f*clock+fry.Phi*5.31f)-rise;
                var p=P(r*k.X*Cos(a),yy,r*k.Z*Sin(a));
                return Plumb(k.At,k.Height)+p.Rotated(Vector3.Up,k.Angle);
            }
            var crest=Track(t);var v=(Track(t+.02f)-Track(t-.02f)).Normalized();
            float x=crest.X-at.X,z=crest.Z+Lake.Level-at.Y-crest.Y*1.124f;
            float clear=Mathf.SmoothStep(1.55f,3.346f,Sqrt(x*x+z*z*.64f));
            var spot=Lake.At(crest.X,crest.Z-crest.Y*1.124f);
            if(Lake.AtRope(spot) || V.DistanceSquared(spot,Lake.West)<165 || V.DistanceSquared(spot,Lake.East)<165)
                clear*=.16f;
            if(clear<.154f)continue;
            var side=v.Cross(Vector3.Up).Normalized().Rotated(v,.219f*Cos(fry.Phi+t*4.77f));
            var basis=new Basis(v,side.Cross(v),side).Scaled(Vector3.One*fry.Size*clear);
            fish.SetInstanceTransform(n,new(basis,crest));
            fish.SetInstanceCustomData(n++,new(fry.Phi,fry.Shade,fry.Size,k.Height));
        }
        fish.VisibleInstanceCount=n;
    }
}
internal sealed partial class Joinery
{
    internal void GlassFish()
    {
        // The narrow caudal peduncle flexes more than the skull. The painted
        // spots sit on the side planes rather than being camera-facing marks.
        static Vector3 Turn(float x,float y,float a,float r,float w)=>P(x,y+Cos(a)*r,Sin(a)*w);
        float[] xs=[-.858f,-.576f,-.175f,.194f,.467f,.659f,.742f];
        float[] h=[.071f,.114f,.218f,.255f,.208f,.133f,.051f];
        for(int i=1;i<xs.Length;i++)
        for(int j=0;j<10;j++)
        {
            Vector3 K(int it,int n)=>Turn(xs[it],it==6?-.016f:0,Tau*n/10,h[it],h[it]*(it==1?.59f:.75f));
            Color tone=j is 0 or 9?waterglass:j>2 && j<7?straw:i==2?chalkBlue:oyster;
            var a=K(i-1,j);var b=K(i-1,j+1);var c=K(i,j+1);var d=K(i,j);
            g.Quad(a,b,c,d,tone,a+b-Vector3.Right*(a.X+b.X));
        }
        g.Ball(P(.72f,-.027f,0),P(.048f,.057f,.052f),straw,7,3);
        foreach(int s in new[]{-1,1})
        {
            var eye=P(.522f,.041f,s*.143f);
            g.Ball(eye,P(.064f,.066f,.053f),oldGold,6,4);
            g.Ball(eye+P(.013f,.004f,s*.027f),P(.046f,.042f,.039f),chasm,6,4);
            var baseP=P(.227f,-.025f,.123f*s);
            var middle=P(-.043f,-.032f,s*.317f);
            var tip=P(-.431f,-.154f,.473f*s);
            g.Tri(baseP,tip,middle,waterglass,Vector3.Up);
            g.Tri(baseP,tip,P(-.177f,-.124f,s*.211f),cream,Vector3.Up);
            var tail=P(-.71f,0,0);
            g.Tri(tail,P(-1.233f,.348f*s,.106f*s),P(-1.083f,0,0),oyster,Vector3.Up);
            g.Tri(tail,P(-1.233f,.348f*s,.106f*s),P(-.82f,.141f*s,0),brass,Vector3.Up);
        }
        g.Quad(P(.19f,.17f,0),P(-.142f,.41f,.021f),P(-.612f,.233f,0),P(-.41f,.111f,0),waterglass,Vector3.Back);
    }
}
