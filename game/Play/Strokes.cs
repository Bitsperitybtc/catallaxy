using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal enum Nib { Feather, Silk, String, Mist, Head, Blade, Edge, Crack, Banner, Quartz, Meridian, Glint, StringVibration, Petal, Rosette, Organ, Pinion, Ink, Gleam }

// Instances are recycled. Moving the middle of a strip is sufficient to
// describe a bowed ribbon, a feather or a short section of a spiral.
internal sealed class Strokes
{
    const int Capacity=2048;
    readonly MultiMesh batch;
    int count;
    internal Strokes(Node3D world)
    {
        batch=new()
        {
            TransformFormat=MultiMesh.TransformFormatEnum.Transform3D, UseColors=true,UseCustomData=true,
            Mesh=new PlaneMesh{Size=Vector2.One,SubdivideDepth=15,SubdivideWidth=1},
            InstanceCount=Capacity,VisibleInstanceCount=0
        };
        var shader=new Shader{Code=System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://Play/flight.gdshader"))};
        world.AddChild(new MultiMeshInstance3D
        {
            Multimesh=batch,MaterialOverride=new ShaderMaterial{Shader=shader,RenderPriority=5},
            ExtraCullMargin=18,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        });
    }
    internal int Count=>count;
    internal void Start()=>count=0;
    internal void End()=>batch.VisibleInstanceCount=count;
    internal static Vector3 Axis(V d,float y=0)=>new(d.X,y,d.Y);
    internal void Put(Nib nib,Vector3 start,Vector3 end,Vector3 bend,Vector3 span,Color tint,float alpha=1,float code=-1)
    {
        if(count>=Capacity || alpha<=.005f || span.LengthSquared()<.000001f)return;
        Vector3 z=end-start;
        if(z.LengthSquared()<.00001f)return;
        var normal=z.Cross(span);
        if(normal.LengthSquared()<.000000001f)return;
        var tr=new Transform3D(new Basis(span,normal.Normalized(),z),start);
        batch.SetInstanceTransform(count,tr);
        batch.SetInstanceCustomData(count,new(bend.X,bend.Y,bend.Z,code<0?(float)nib:code));
        batch.SetInstanceColor(count++,new(tint,alpha));
    }
    // A stroke between two sword poses. X and Y carry independent width
    // vectors, Z advances along the edge. Perspective and occlusion stay 3D.
    internal void Edge(Vector3 from,Vector3 tip,Vector3 next,Vector3 end,Vector3 arc,Color tint,float startAlpha,float endAlpha,bool cold=false)
    {
        if(count>=Capacity || Max(startAlpha,endAlpha)<.01f || (end-tip).LengthSquared()<.0001f)return;
        var tr=new Transform3D(new Basis(tip-from,end-next,next-from),from);
        batch.SetInstanceTransform(count,tr);
        batch.SetInstanceCustomData(count,new(arc.X,arc.Y,arc.Z,(cold?5.53f:(float)Nib.Edge)+startAlpha*.44f));
        batch.SetInstanceColor(count++,new(tint,endAlpha));
    }
    internal void Stroke(Vector3 start,Vector3 end,Vector3 bend,float width,Color tint,float alpha=1,Nib nib=Nib.Silk)
    {
        // Align the cutting edge with the elevated field camera.
        var side=Playfield.GlassOut.Cross(end-start);
        if(side.LengthSquared()<.000001f)return;
        Put(nib,start,end,bend,side.Normalized()*width,tint,alpha);
    }
    internal void Arc(Vector3 center,float radius,float height,float from,float span,float width,Color dye,float alpha=1,
        Nib nib=Nib.String,int parts=5)
    {
        Vector3 Spot(float t)=>center+new Vector3(Cos(from+span*t)*radius,height*Sin(PI*t),Sin(from+span*t)*radius);
        for(int i=0;i<parts;i++)
        {
            var a=Spot(i/(float)parts);var b=Spot((i+1f)/parts);
            var mid=Spot((i+.5f)/parts);
            if(nib is not (Nib.Ink or Nib.Gleam)){Stroke(a,b,mid-(a+b)*.5f,width,dye,alpha,nib);continue;}
            // One brush line across all pieces: the pen knows which part it draws.
            var pen=Playfield.GlassOut.Cross(b-a);
            if(pen.LengthSquared()<.000001f)continue;
            Put(nib,a,b,mid-(a+b)*.5f,pen.Normalized()*width,dye,alpha,(nib==Nib.Ink?20:30)+(i*20+parts)/500f);
        }
    }
}
