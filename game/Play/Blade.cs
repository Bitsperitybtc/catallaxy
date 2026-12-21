using System;
using Godot;
using Catallaxy.World;
using static System.MathF;

namespace Catallaxy.Play;

internal sealed partial class Body
{
    // Match Kael's actual fracture on the Fang bone, in the coordinates
    // of the GLB after Blender's Z-up to Y-up conversion.
    MeshInstance3D[]? fragments;
    internal Vector3 Fault=>Grip+Tool.Basis.Y*1.861f;

    MeshInstance3D[] MakeBlade()
    {
        float[] x=[-.248f,-.191f,-.122f,-.04f,.024f,.107f,.177f,.248f];
        float[] y=[2.033f,1.921f,2.025f,1.828f,1.864f,1.705f,1.779f,1.673f];
        int[] seam=[0,2,5,7];
        var pieces=new MeshInstance3D[3];
        for(int k=0;k<3;k++)
        {
            var mesh=new Geometry();
            for(int i=seam[k];i<seam[k+1];i++)
            {
                Color color=new(i is 0 or 3 or 6?"c5ffff":"17bfcf");
                for(int s=-1;s<2;s+=2)
                {
                    Vector3 Base(int j)=>new(x[j]*.71f,y[j]+.03f,s*.056f);
                    Vector3 Edge(int j)=>new(x[j]*.65f,2.176f,s*.069f);
                    Vector3 Peak(int j)=>new(x[j]*.018f,2.749f,s*.004f);
                    mesh.Quad(Base(i),Base(i+1),Edge(i+1),Edge(i),color,Vector3.Back*s);
                    mesh.Quad(Edge(i),Edge(i+1),Peak(i+1),Peak(i),color,Vector3.Back*s);
                }
            }
            pieces[k]=mesh.Build((Node3D)model.GetParent(),false);
            pieces[k].Visible=false;
        }
        return pieces;
    }

    void Assemble(Unit u,int t)
    {
        var a=u.Action;
        bool rising=a is {Slot:Slot.R,Step:ActionStep.First} && t<a.Impact && u.Alive && !a.Landed;
        shard!.Visible=u.Empowered>t || a is {Slot:Slot.R,Step:ActionStep.Follow} && t<=a.Impact+1;
        if(!rising)
        {
            if(fragments!=null && fragments[0].Visible)foreach(var piece in fragments)piece.Visible=false;
            return;
        }
        var anchor=Tool;
        fragments??=MakeBlade();
        for(int i=0;i<3;i++)
        {
            float side=i-1;
            float loose=1-Mathf.SmoothStep(0,8-i*.33f,t-a.Start);
            float orbit=(t-a.Start)*.203f+i*Tau/3;
            var spin=Basis.FromEuler(new Vector3(.66f*Cos(orbit),side*.89f,side*.77f)*loose);
            Vector3 center=new(0,2.21f,0);
            Vector3 offset=new(side*1.17f+Cos(orbit)*.61f,.54f+.51f*Sin(orbit),Sin(orbit)*1.44f);
            var piece=fragments[i];
            piece.GlobalTransform=anchor*new Transform3D(spin,center-spin*center+offset*loose);
            piece.Visible=true;
        }
    }
}

internal partial class Overlay
{
    void OathFlash(Flash e,Body blade,bool close,int age)
    {
        if(age>=24)return;
        float t=age/24f,fall=1-t;
        var fault=Game.Screen(blade.Fault);var tip=Game.Screen(blade.Tip);
        var edge=(tip-fault).Normalized();var transverse=edge.Orthogonal();
        Light(fault,54*fall,Fade(aqua,.68f*fall));
        Line(fault,tip,Fade(pale,fall),1.2f+1.6f*fall);
        float slash=(.34f+Sin(PI*Sqrt(t)))*Game.Zoom*.62f;
        Line(fault-transverse*slash,fault+transverse*slash,Fade(pale,fall),1+2*fall);
        Diamond(fault,6.6f*fall,Fade(white,fall));
        if(!Config.Reduced && close)
        for(int j=0;j<7;j++)
        {
            var start=fault.Lerp(tip,.5f+.45f*Sin(2.31f*j));
            var dir=edge.Rotated(2.394f*j);
            var end=start+dir*Game.Zoom*1.14f*Sqrt(t);
            Line(end-dir*8*fall,end,Fade(j%3==0?gold:aqua,fall),1+fall);
        }
        Disc(e.At,.69f+1.64f*t,Fade(gold,.84f*fall*fall),0,1.6f);
    }

    void SpellBreak(Vector2 p,int age,bool local)
    {
        if(age>=25)return;
        float t=age/25f,a=1-t;
        for(int i=-1;i<=1;i+=2)
        {
            var q=p+new Vector2(i*Game.Zoom*(.095f+.5f*Sqrt(t)),t*t*Game.Zoom);
            float arc=(i==1?0:PI)-.45f-.71f*t;
            DrawArc(q,.425f*Game.Zoom,arc-1.21f,arc+1.21f,18,Fade(rose,a),1+2*a,true);
            Line(q+Vector2.Right.Rotated(arc-1.21f)*Game.Zoom*.425f,q+Vector2.Right.Rotated(arc-1.08f)*Game.Zoom*.234f,Fade(pale,a),1+1.6f*a);
        }
        if(local && !Crowded)
            TextAt("Abbruch",p+new Vector2(0,49+t*20),16,Fade(pale,2*a),true,1,0,true);
    }
}
