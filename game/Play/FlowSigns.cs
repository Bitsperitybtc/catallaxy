#nullable enable
using System;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Cistern
{
    readonly record struct Drawing(MeshInstance3D Mesh,ShaderMaterial Brush);
    readonly Drawing[] answers=new Drawing[3];
    void WriteSigns()
    {
        for(int i=0;i<3;i++)
        {
            V center=i==2?Lake.Pool:Lake.Cup(i);
            float width=2*(i==2?Lake.Hall:Lake.ChoirRadius)+.17f;
            var paint=new ShaderMaterial{Shader=ResourceLoader.Load<Shader>("res://Play/sounding.gdshader"),
                RenderPriority=-2};
            var mesh=new MeshInstance3D{Mesh=new PlaneMesh{Size=new(width,width)},Position=Plumb(center,.045f),
                MaterialOverride=paint,Visible=false,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            Root.AddChild(mesh);
            answers[i]=new(mesh,paint);
        }
    }
    partial void ScrollWaves(V at,int time,LakeView? view)
    {
        for(int i=0;i<3;i++)
        {
            var n=view==null?default:i==2?Lake.Warning(view.Iria):Lake.Answer(i,view.Wing(i));
            var art=answers[i];
            bool draw=n.Shape!=Wake.None && V.DistanceSquared(at,n.Center)<38*38;
            art.Mesh.Visible=draw;
            if(!draw)continue;
            var mat=art.Brush;
            mat.SetShaderParameter("shape",(int)n.Shape);
            mat.SetShaderParameter("axis",new Vector2(n.Axis.X,n.Axis.Y));
            mat.SetShaderParameter("cut",new Vector3(n.Size,n.Spread,n.Edge));
            mat.SetShaderParameter("time_left",1-n.Fraction(time));
            mat.SetShaderParameter("clock",time/60f);
            mat.SetShaderParameter("heat",i==2?1f:0f);
            mat.SetShaderParameter("beat",Mathf.SmoothStep(0,20,time-n.Hit+20));
            mat.SetShaderParameter("low",world.Config.Reduced);
        }
        FlowThrough(at,time,view);
        Breakers(at,time,view);
    }
    partial void FlowThrough(V at,int time,LakeView? view);
}
