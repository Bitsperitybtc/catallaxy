using System;
using Godot;
using static System.MathF;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    const int Shards=96;
    MultiMesh skyglass=null!;
    int panels;
    void Glass()
    {
        skyglass=new()
        {
            TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,Mesh=new PlaneMesh{Size=Vector2.One},
            InstanceCount=Shards,VisibleInstanceCount=0
        };
        var shader=new Shader{Code=System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://Play/skyglass.gdshader"))};
        root.AddChild(new MultiMeshInstance3D
        {
            Multimesh=skyglass,MaterialOverride=new ShaderMaterial{Shader=shader},
            ExtraCullMargin=10,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        });
    }
    void Sky(Vector3 center,float size,float progress,int layer,bool foe,float fade)
    {
        if(panels>=Shards || size<=.04f || fade<=.01f)return;
        var basis=layer==0?new Basis(glassRight*size,Playfield.GlassOut,-glassUp*size):
            new Basis(glassRight*size,loft,Vector3.Back*size);
        skyglass.SetInstanceTransform(panels,new(basis,center));
        skyglass.SetInstanceCustomData(panels++,new(progress,layer,foe?1:0,fade));
    }
}
