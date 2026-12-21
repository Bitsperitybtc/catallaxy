using System;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    // Wind and petals use seconds from the world clock. Individual
    // flights start in a crown and settle in the grass below it.
    readonly ShaderMaterial blossom=new(),ripening=new();
    readonly Vector4[] furrows=new Vector4[16];
    static void PatchBlossom(Geometry g,Vector3 start,float s,Color c)
    {
        float a=start.Z*2.744f;
        Vector3 u=P(Cos(a),0,Sin(a))*s;
        Vector3 rise=P(0,.52f*s,0);
        Vector3 v=u.Cross(Vector3.Up)*.622f;
        g.Tri(start-u,start-v+rise,start+u,c,Vector3.Up);
        g.Tri(start-u,start+u,start+v+rise,c,Vector3.Up);
    }
    void InBloom()
    {
        blossom.Shader=ResourceLoader.Load<Shader>("res://Play/petal.gdshader");
        ripening.Shader=ResourceLoader.Load<Shader>("res://Play/crops.gdshader");
    }
    void SpringWind(V hero,int tick)
    {
        if(hero.X>12 || Abs(hero.Y)>104)return;
        float age=world.Config.Reduced?0:tick/60f;
        blossom.SetShaderParameter("clock",age);
        blossom.SetShaderParameter("setting",world.Config.Reduced?0f:world.Hero.InCombat(tick)?.39f:1f);
        ripening.SetShaderParameter("clock",age);
        ripening.SetShaderParameter("evening",stars);
        // Keep the entire footprint of an attack readable in tall ears.
        // On the quiet path only the nearest stalks bend at each ankle.
        int n=0;
        bool combat=world.Hero.InCombat(tick);
        void Bend(Unit u)
        {
            if(n>=furrows.Length || !u.Alive || u.Hidden || V.DistanceSquared(hero,u.At)>25*25)return;
            var at=u.At;
            float radius=u.Radius+(combat?3.264f:u.Wild?1.428f:.99f);
            var toward=u.At-u.Prev;
            furrows[n++]=new(at.X,at.Y,radius,Math.Clamp(toward.X*8,-1,1));
        }
        Bend(world.Hero);
        foreach(var actor in world.Sim.Actors)if(actor!=world.Hero)Bend(actor);
        ripening.SetShaderParameter("passage",furrows);
        ripening.SetShaderParameter("feet",n);
        ripening.SetShaderParameter("rest",combat?.6f:1f);
    }

    static void Ear(Geometry g,Vector3 root,float s,float angle,Color tint)
    {
        Vector3 b=root+P(Cos(angle)*.14f,.626f,Sin(angle)*.14f)*s;
        var tip=b+P(.109f,.284f,.046f)*s;
        var width=P(.022f*s,0,0);
        var normal=Vector3.Back+Vector3.Up;
        var c=Tint(tint,.741f);
        g.Quad(root-width,root+width,b+width*.73f,b-width*.73f,c,normal);
        g.Quad(b,b-width*2.96f+(tip-b)*.508f,tip,b+width*2.44f+(tip-b)*.428f,tint,normal);
        g.Tri(root,b-width*7.923f+(root-b)*.184f,b*.45f+root*.55f,c,normal);
        g.Tri(root,b+width*9.137f+(root-b)*.43f,b*.422f+root*.578f,Tint(tint,.93f),normal);
    }
    void LongField(Cell cell,int tx,int ty)
    {
        if(tx is <-5 or >-2 || ty is <-3 or >2)return;
        var g=new Geometry();
        var r=new Random(unchecked(38+tx*3491+ty*70091));
        float F()=>r.NextSingle();
        for(int i=0;i<60;i++)
        for(int j=0;j<52;j++)
        {
            float x=tx*Width+(i+F())*Width/60;
            float z=ty*Width+(j+F())*Width/52;
            var p=new V(x,z);
            bool wheat=(V.DistanceSquared(p,new(-84,33))<298 && Abs(z-33-.024f*x)<12 ||
                V.DistanceSquared(p,new(-63,22))<72);
            bool flax=V.DistanceSquared(p,new(-77,-41))<201 || V.DistanceSquared(p,new(-64,-14))<63;
            if(!wheat && !flax)continue;
            if(ValeInk.Road(x,z)<2 || !Province.Open(p) || Bellvale.Built(p,.481f) || Bellvale.Built(p,1.547f) && F()<.441f)continue;
            if(wheat)
            {
                float height=.689f+.229f*Sin(.84f*x+1.231f*z)+.27f*Cos(.224f*x-.2793f*z)+.327f*F();
                if(height<.483f)continue;
                for(int l=0;l<3;l++)
                {
                    Color tint=Tint(new Color(l==0?"eab746":"f7d980"),.816f+.19f*F());
                    Ear(g,P(x+F()*.31f,.012f,z+F()*.307f),height+.21f*F(),F()*Tau,tint);
                }
            }
            else
            {
                float h=.49f*Sin(.731f*x+.843f*z)+.337f*Cos(.833f*x-.134f*z)+.418f*F();
                if(h<.472f)continue;
                var m=P(x,.04f,z);
                Ear(g,m,.47f+h*.374f,F()*Tau,new Color("83a54d"));
                var up=m+P(.094f,h*.417f+.224f,0);
                var hue=F()<.417f?new Color("ffc44c"):new Color("bba1fd");
                for(int k=0;k<4;k++)
                {
                    float t=k*Tau/4+z;
                    var a=P(Cos(t),.17f,-Sin(t))*.113f;
                    var b=a.Cross(Vector3.Up)*.686f;
                    g.Quad(up,up+a*.58f+b,up+a+P(0,.069f,0),up+a*.58f-b,hue,Vector3.Up);
                }
            }
        }
        if(g.Filled)
        {
            var ear=g.Build(cell.Site,false);ear.MaterialOverride=ripening;
            ear.ExtraCullMargin=2f;
        }
    }
}
