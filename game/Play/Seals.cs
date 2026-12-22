using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal enum SealStyle:byte { Own,Foe,Range,Flight }

// Every outline on the ground, whoever asks for it. They lie below the
// figures and share one drawing call.
internal sealed class Seals
{
    const int Capacity=320;
    const float Spare=.42f,Height=.087f;
    readonly MultiMesh batch;
    readonly ShaderMaterial paint;
    int count;
    internal Seals(Node3D world,int priority)
    {
        paint=new ShaderMaterial{RenderPriority=priority,
            Shader=new(){Code=System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://Play/seal.gdshader"))}};
        batch=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,UseCustomData=true,
            Mesh=new PlaneMesh{Size=Vector2.One},InstanceCount=Capacity,VisibleInstanceCount=0};
        world.AddChild(new MultiMeshInstance3D{Multimesh=batch,MaterialOverride=paint,ExtraCullMargin=16000,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
    internal void Begin(bool reduced){batch.VisibleInstanceCount=count=0;paint.SetShaderParameter("calm",reduced?1f:0f);}
    // Heading and opening turn the circle around A into a cone.
    internal void Put(V a,V b,float radius,Color tint,SealStyle style,float progress=0,V? heading=null,float opening=0)
    {
        if(count>=Capacity || radius<.02f || tint.A<.01f)return;
        V d=b-a;float length=d.Length();
        d=heading??Battle.Normal(d,V.UnitX);
        float width=2*(radius+Spare);
        var basis=new Basis(new Vector3(d.X,0,d.Y)*(length+width),Vector3.Up,new Vector3(-d.Y,0,d.X)*width);
        batch.SetInstanceTransform(count,new(basis,Clearing.Ground((a+b)*.5f,Height)));
        batch.SetInstanceColor(count,tint);
        batch.SetInstanceCustomData(count++,new(length*.5f,radius,Math.Clamp(progress,0,1),(int)style*8+Math.Clamp(opening,0,3.14f)));
        batch.VisibleInstanceCount=count;
    }
}
