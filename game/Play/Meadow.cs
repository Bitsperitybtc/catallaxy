#nullable enable
using System;
using System.Collections.Generic;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// The open country: lawns that give way to feet, the trees of each region,
// and haze that opens the distance.
internal sealed partial class Landscape
{
    readonly Vector3[] walkers=new Vector3[8];

    void Breathe(V place)
    {
        var zone=Province.Zone(place);
        var air=zone switch {
            Region.Foundry=>new Color("150d16"),Region.Pines=>new("7fa9a6"),Region.Ridge=>new("b9cbdc"),_=>new Color("b4d0d6")
        };
        air=air.Lerp(new("8fa3ab"),fog*.6f+rain*.4f).Lerp(new("1f2f52"),stars*.85f).Lerp(new("d79a86"),evening*.6f);
        world.Air!.Haze(world.Extent*1.21f,air,zone==Region.Foundry?1:stars);
        int n=0;
        foreach(var u in world.Sim.Actors)
        {
            if(n==8)break;
            if(!u.Alive || u.Hidden || V.DistanceSquared(u.At,place)>26*26)continue;
            var at=world.Shown(u);walkers[n++]=new(at.X,at.Y,.55f+u.Radius);
        }
        while(n<8)walkers[n++]=new(0,-9999,.1f);
        forest.Walkers(walkers);
    }

    static float Drift(float x,float z)=>Sin(x*.13f+1.7f*Sin(z*.071f))+Cos(z*.17f-1.3f*Sin(x*.053f));
    static void Turf(Planting plan,int tx,int ty)
    {
        float x0=tx*Width,z0=ty*Width;
        if(z0>112 || z0< -132)return;
        var r=new Random(unchecked(9173+tx*7919+ty*104729));
        float R(float a,float b)=>a+(b-a)*r.NextSingle();
        var pond=new V(.74f,1.26f);
        bool Free(float x,float z,float room)
        {
            var p=new V(x,z);
            if(InLane(x,z,room) || !Province.Open(p) || Province.Water(p) || Province.Chasm(p) || Bellhouse.HouseAt(p)!=null)return false;
            if(V.DistanceSquared(p*pond,Province.Stop(Site.Pool).At*pond-new V(0,3.31f*pond.Y))<3.9f*3.9f)return false;
            return x<181 || !Province.Ford(p) && !Province.Talus(p) && (x<553 || z>Province.NorthernDrop(x)+1.2f);
        }
        // Snow leaves only the hardiest tussocks, in drifts.
        bool high=x0>550;
        for(int i=0;i<(high?2600:15000);i++)
        {
            float x=x0+R(0,Width),z=z0+R(0,Width),d=Drift(x,z);
            if(high && d<R(.1f,1.3f) || !Free(x,z,R(1.55f,2.5f)))continue;
            float town=x<35 && Bellvale.Part(new(x,z))==Ward.City?.72f:1;
            Forest.Tussock(plan.Blades,r,x,z,town*R(.62f,1.12f)*(1+.34f*Math.Clamp(d,-1,1)));
        }
        for(int i=0;i<(high?0:1500);i++)
        {
            float x=x0+R(0,Width),z=z0+R(0,Width),d=Drift(x*1.9f+40,z*1.9f);
            if(d<(x>200?1.35f:.95f)+R(0,.7f) || !Free(x,z,2.6f))continue;
            Forest.Bloom(plan.Blooms,r,x,z,(int)(Abs(Drift(x*.31f,z*.29f+9))*3.1f+R(0,.5f)));
        }
    }
    void PlantTree(Cell cell,Tree kind,V at,float size,int variant)
    {
        bool wood=at.X>178,high=at.X>540;
        var growth=kind switch {
            Tree.Bush=>Growth.Bush,Tree.Apple=>Growth.Orchard,Tree.Pine or Tree.Peak=>Growth.Fir,
            Tree.Fir=>variant%5<3?Growth.Fir:Growth.Tall,_=>Growth.Crown};
        (Vector3,Vector3)? dye=null;
        if(kind==Tree.Apple)dye=variant%4==0?(new(.17f,.36f,.2f),new(.62f,.74f,.3f)):
            variant%4==1?(new(.66f,.36f,.45f),new(1,.9f,.92f)):(new(.6f,.27f,.4f),new(1,.72f,.79f));
        else if(high)dye=(new(.12f,.24f,.31f),new(.38f,.54f,.52f));
        else if(growth==Growth.Fir)dye=variant%3==0?(new(.06f,.23f,.25f),new(.32f,.58f,.42f)):(new(.07f,.25f,.2f),new(.4f,.62f,.33f));
        else if(wood)dye=(variant%6) switch {
            0=>(new(.35f,.27f,.16f),new(.76f,.66f,.3f)),1 or 2=>(new(.07f,.27f,.29f),new(.34f,.6f,.48f)),
            _=>(new(.1f,.28f,.2f),new(.46f,.64f,.3f))};
        var tree=forest.Plant(cell.Site,growth,P(at.X,0,at.Y),size,variant,dye,Mathf.SmoothStep(540,625,at.X));
        if(kind!=Tree.Bush)cell.Crowns.Add((tree,at,size));
    }

    // Three ranges of hills and one enormous tree, far enough north that they
    // only drift while walking. The haze gives each its own depth.
    void Horizon()
    {
        var g=new Geometry();var r=new Random(12);
        for(int layer=0;layer<3;layer++)
        {
            float z=-128-layer*34,tall=9+layer*11;
            var tone=new[]{new Color("5f8d57"),new Color("5a8674"),new Color("6d8fa3")}[layer];
            Vector3 Top(float x)=>P(x,tall*(.62f+.3f*Sin(x*.021f+layer*2.1f)+.17f*Sin(x*.057f+layer)+.07f*Sin(x*.19f)),z-tall*.6f);
            for(float x=-60;x<330;x+=5)
            {
                Vector3 a=Top(x),b=Top(x+5),c=P(x,-.4f,z),d=P(x+5,-.4f,z);
                g.Quad(c,d,b,a,Tint(tone,.94f+.12f*r.NextSingle()),P(0,1,1));
            }
        }
        var foot=P(96,6,-172);var bark=new Color("7a6a63");
        g.Pole(foot,foot+P(2,30,0),5.2f,2.6f,bark,14);
        for(int i=0;i<7;i++){float a=i*Tau/7;g.Pole(foot+P(0,3,0),foot+P(Cos(a)*11,-3,Sin(a)*8),2.2f,.5f,bark,8);}
        for(int i=0;i<34;i++)
        {
            float a=i*2.4f,d=Sqrt(i/34f)*24,s=6.5f+3*r.NextSingle();
            var p=foot+P(2+Cos(a)*d,36+(24-d)*.55f+2*r.NextSingle(),Sin(a)*d*.6f);
            g.Ball(p,P(s,s*.72f,s),new Color("79a56a").Lerp(new("b5c878"),r.NextSingle()*.5f),10,7);
        }
        var far=g.Build(world,true);
        far.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
    }
}
