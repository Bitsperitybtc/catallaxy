using Godot;
using System;
using System.Collections.Generic;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    MeshInstance3D foldingRail=null!,springPlate=null!,brush=null!;
    readonly List<MeshInstance3D> coverPanels=[],launchers=[],ferns=[];

    void WorkshopProps()
    {
        Color brass=new("e79435"),rust=new("b25525"),iron=new("233545"),patina=new("26787c"),rim=new("ffe7a9");
        var g=new Geometry();
        g.Box(P(0,.353f,0),P(.96f,.63f,.17f),patina);
        for(int i=-1;i<=1;i+=2)
        {
            g.Box(P(.414f*i,.455f,0),P(.144f,.937f,.235f),iron);
            g.Box(P(.42f*i,.733f,0),P(.192f,.153f,.257f),brass);
            g.Pole(P(.42f*i,.91f,0),P(.42f*i,1.17f,0),.095f,.007f,brass);
            g.Box(P(0,.33f,.117f*i),P(.832f,.084f,.075f),rust,0,i*.607f);
        }
        g.Box(P(0,.712f,0),P(.986f,.123f,.122f),rust);
        g.Box(P(0,.803f,0),P(.97f,.046f,.134f),rim);
        g.Pole(P(0,.373f,-.155f),P(0,.373f,.155f),.134f,.134f,brass,8);
        foldingRail=g.Build(root);foldingRail.Visible=false;
        g=new();
        g.Pole(P(0,-.013f,0),P(0,.081f,0),.723f,.778f,iron,12);
        g.Pole(P(0,.081f,0),P(0,.095f,0),.69f,.633f,patina,12);
        for(int i=0;i<12;i++)
        {
            float a=i*PI/6;
            g.Box(P(.774f*Sin(a),.059f,.774f*Cos(a)),P(.186f,.145f,.211f),brass,a);
        }
        for(int s=-1;s<=1;s+=2)
            g.Pole(P(.397f*s,.108f,-.17f),P(0,.108f,.331f),.083f,.091f,rim,7);
        springPlate=g.Build(root);springPlate.Visible=false;
        g=new();
        for(int j=0;j<21;j++)
        {
            float a=j*2.39f;
            var x=P(Sin(a),0,Cos(a));
            var d=x*(.49f+.095f*(j%7));
            var p=d+P(0,.369f+.075f*(j%4),0)+x*.57f;
            var normal=x+Vector3.Up;var side=P(Cos(a),0,-Sin(a))*.162f;
            var mid=d.Lerp(p,.54f)+P(0,.127f,0);
            g.Tri(d,mid+side,p,new("4da269"),normal);
            g.Tri(p,mid-side,d,new("98c450"),normal);
            g.Tri(d,mid+side,p,new("427841"),-normal);
            g.Tri(p,mid-side,d,new("41835e"),-normal);
            g.Pole(d,mid,.022f,.016f,new("e6e752"),5);
            g.Pole(mid,p,.016f,.007f,new("d1ef84"),5);
        }
        brush=g.Build(root);brush.Visible=false;
    }

    void WorkshopShow(Playfield game)
    {
        int count=0,pads=0,plants=0,t=game.Sim.Now;
        foreach(var f in game.Sim.Fields)
        {
            if(f.End<=t || V.DistanceSquared(f.A,game.Hero.At)>24*24 || f.Silenced>t)continue;
            float growth=Max(.017f,Min(Mathf.SmoothStep(-1,11,t-f.Born),Mathf.SmoothStep(0,14,f.End-t)));
            float yaw=Atan2(f.Move.X,f.Move.Y);
            switch(f.Kind)
            {
                case FieldKind.Cover:
                    int n=f.Power==0?2:7;
                    float length=V.Distance(f.A,f.B);
                    for(int i=0;i<n;i++)
                    {
                        var obj=Take(coverPanels,foldingRail,count++);
                        var p=V.Lerp(f.A,f.B,(i+.5f)/n);
                        float extend=Max(.016f,growth*(1-.216f*Abs(2*i+1-n)*(1-growth)));
                        obj.Position=Clearing.Ground(p);
                        obj.Rotation=P(-.54f*(1-extend),yaw,0);
                        obj.Scale=P(length/n,extend*(f.Power==0?.52f:1.04f),1);
                    }
                    break;
                case FieldKind.Crossing:
                    var plate=Take(launchers,springPlate,pads++);
                    plate.Position=Clearing.Ground(f.A,.014f);
                    plate.Rotation=P(-.093f*Sin((t-f.Born)*.127f),yaw,0);
                    plate.Scale=Vector3.One*growth;
                    break;
                case FieldKind.Brush:
                    var patch=Take(ferns,brush,plants++);
                    patch.Position=Clearing.Ground(f.A);
                    patch.Rotation=P(0,.039f*Sin(t*.063f),0);
                    patch.Scale=P(1,growth,1);
                    break;
            }
        }
        for(int i=count;i<coverPanels.Count;i++)coverPanels[i].Visible=false;
        for(int i=pads;i<launchers.Count;i++)launchers[i].Visible=false;
        for(int i=plants;i<ferns.Count;i++)ferns[i].Visible=false;
    }
}
