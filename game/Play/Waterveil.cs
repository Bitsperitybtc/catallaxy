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
    readonly Dictionary<(int kind,float rising),ShaderMaterial> vapour=[];
    readonly List<(Vector3 Location,Color Motion)> pearls=[];
    MeshInstance3D Lens(V at,float y,float width,float height,float yaw,float sense=1,int kind=0)
    {
        if(!vapour.TryGetValue((kind,sense),out var paint))
        {
            paint=vapour[(kind,sense)]=Brush("waterveil");
            paint.SetShaderParameter("sense",sense);paint.SetShaderParameter("veil",kind);
            paint.RenderPriority=kind;
        }
        var mesh=new MeshInstance3D{Mesh=new QuadMesh{Size=new(width,height),SubdivideWidth=19,SubdivideDepth=15},
            MaterialOverride=paint,Position=Plumb(at,y),Rotation=P(0,yaw,0),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,ExtraCullMargin=2f};
        Root.AddChild(mesh);
        return mesh;
    }
    void Fall(V at,float high,float wide,float yaw=0,float bottom=-2.41f,bool upward=true)
    {
        float speed=upward?1:-1;
        Lens(at,(high+bottom)*.5f,wide,high-bottom,yaw,speed);
        Lens(at+new V(Sin(yaw),Cos(yaw))*.106f,bottom+1.049f,wide*1.402f,2.93f,yaw,speed,2);
        for(int i=0;i<34;i++)
        {
            var a=Plumb(at,bottom)+P(wide*R(-.66f,.66f),0,R(-.467f,.648f)).Rotated(Vector3.Up,yaw);
            Bead(a,R(.3f,3.8f),R(.113f,.311f),R(.376f,1.13f));
        }
    }
    void Bead(Vector3 origin,float height,float size,float speed)
        =>pearls.Add((origin,new(R(0,1.13f),speed,height,size)));
    partial void Curtains()
    {
        Fall(Lake.Fall,7.633f,6.53f,.767f,-.049f,false);
        Carve(Lake.Fall,b=>b.WaterPortico(2.747f,4.683f,false),.774f);
        Carve(Lake.Nest,b=>b.FoldedLetter(),-.313f);
        Fall(Lake.At(-17.86f,35.42f),6.89f,1.08f,.323f);
        Fall(Lake.At(-12.72f,38.67f),6.81f,2.36f,-.461f);
        Fall(Lake.At(-9.72f,51.58f),6.64f,.931f,.21f,-.028f);
        Fall(Lake.At(-6.34f,40.23f),7.24f,.932f,-.043f);
        Fall(Lake.At(8.28f,43.32f),7.19f,.81f,.471f);
        Fall(Lake.At(5.47f,27.49f),5.03f,1.674f,-.728f);
        Fall(Lake.At(24.67f,30.74f),7.04f,1.421f,-.691f,-.038f);
        Fall(Lake.At(31.98f,31.718f),7.03f,.868f,.02f);
        Fall(Lake.At(12.77f,14.18f),5.43f,.55f,.13f,-.04f);
        Fall(Lake.At(-13.38f,19.18f),6.59f,1.35f,.86f);
        Fall(Lake.At(3.864f,6.71f),8.83f,1.47f,.49f);
        Fall(Lake.At(-7.494f,2.13f),8.87f,2.491f,.763f);
        Fall(Lake.At(-26.84f,12.79f),6.42f,2.08f,-.42f);
        Fall(Lake.At(-42.58f,1.98f),6.42f,1.31f,-.53f);
        Fall(Lake.At(36.96f,8.29f),7.922f,1.611f,.21f);
        Fall(Lake.At(20.13f,-17.386f),5.14f,1.29f,-.26f);
        Fall(Lake.At(-23.99f,-19.016f),6.931f,.685f,-.46f);
        Fall(Lake.At(3.56f,-19.63f),5.846f,1.55f,.131f);
        Fall(Lake.At(-6.11f,-21.89f),5.827f,1.69f,.511f);
        Fall(Lake.At(10.965f,-37.4f),8.81f,1.11f,-.12f);
        Fall(Lake.At(-7.29f,-37.933f),7.182f,1.99f,.743f);
        Lens(Lake.At(-1.32f,84.19f),5.37f,6.43f,10.5f,0,1,1);
        Lens(Lake.At(-.28f,87.33f),6.41f,4.37f,8.94f,0,1,1);
        Lens(Lake.At(-3.65f,76.54f),4.95f,3.36f,11.67f,-.13f,1,1);
        foreach(var pool in ponds)
        {
            var p=pool.At;
            if(pool.Bells>4)Lens(p-V.UnitX*1.886f,pool.Height*.511f,5.86f,pool.Height*1.47f,-.491f,-1,1);
            for(int j=0;j<68;j++)
            {
                V q=p+new V(R(-pool.X,pool.X),R(-pool.Z,pool.Z));
                if(Lake.InPool(q))continue;
                bool wet=j%8==0;
                Bead(Plumb(q,Lake.Rim(q)>0?.081f:-1.748f),R(3.4f,8.341f),wet?R(.342f,.61f):R(.12f,.319f),R(.08f,.257f));
            }
        }
        for(int i=0;i<93;i++)
            Bead(Plumb(Lake.Exit)+P(R(-4,4),0,R(-8,4)),R(3,10),i%4==0?.543f:R(.122f,.347f),.13f);
    }
    void RaisePearls()
    {
        if(pearls.Count==0)return;
        var batch=new MultiMesh{Mesh=new QuadMesh(),TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData=true,InstanceCount=pearls.Count};
        for(int i=0;i<pearls.Count;i++)
        {
            batch.SetInstanceTransform(i,new(Basis.Identity,pearls[i].Location));
            batch.SetInstanceCustomData(i,pearls[i].Motion);
        }
        Root.AddChild(new MultiMeshInstance3D{Multimesh=batch,MaterialOverride=Brush("floating"),ExtraCullMargin=11,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
}
internal sealed partial class Joinery
{
    internal void WaterPortico(float span,float at,bool sealedMouth)
    {
        foreach(int s in new[]{-1,1})
        {
            var q=P(s*(span+.337f),-2.67f,0);
            g.Pole(q,P(q.X,at,0),.759f,.651f,tracery,10);
            Band(P(q.X,.062f,0),.892f,.287f,well);
            Band(P(q.X,.318f,0),.93f,.137f,brass);
            Band(P(q.X,at-.457f,0),.781f,.188f,verdigris);
            Band(P(q.X,at-.271f,0),.788f,.063f,oldGold);
            Band(P(q.X,at-.213f,0),.901f,.311f,inkBlue);
            Tumble(P(q.X,at,.576f),7,.511f);
            Lantern(P(q.X,.52f,.58f),1.536f,oldGold);
        }
        var top=P(0,at,0);
        Arch(top,span-.173f,.87f,tracery,18);
        Arch(top+Vector3.Back*.134f,span-.211f,.141f,brass,18);
        Arch(top+Vector3.Back*.111f,span+.031f,.369f,copperGreen,18);
        Arch(top+Vector3.Back*.14f,span+.376f,.066f,brass,18);
        for(int i=1;i<12;i++)
        {
            var outer=top+P(Cos(PI*i/12),Sin(PI*i/12),0)*(span+.197f);
            Nail(outer+Vector3.Back*.184f,.089f,sealedMouth?pomegranate:opal);
        }
        var capstone=top+P(0,span+.314f,.282f);
        g.Box(capstone,P(1.39f,1.39f,.471f),cerulean,0,.785f);
        BellBloom(capstone+Vector3.Back*.246f,.94f);
    }
    internal void FoldedLetter()
    {
        // A hand-folded fish on a bed of yellow reeds.
        var bench=P(0,0,-.116f);
        Band(bench,1.462f,.176f,deepSlip,16);
        Band(bench+P(0,.162f,0),1.371f,.086f,brass,16);
        Band(bench+P(0,.229f,0),1.333f,.092f,verdigris,16);
        for(int i=0;i<18;i++)
        {
            float a=Tau*i/18;
            var root=bench+P(Cos(a),.258f,Sin(a))*1.133f;
            for(int j=0;j<6;j++)
                Leaf(root,root+P(R(-.22f,.211f),R(.273f,.95f),R(-.218f,.23f)),R(.091f,.147f),
                    j%3==1?brass:j%3==0?mistTip:cap);
            if(i%3==0)Blossom(root+P(.21f,.498f,.03f),.13f,opal);
        }
        Box(.039f,.473f,-.098f,1.071f,.358f,.67f,cedar);
        Box(.04f,.679f,-.089f,1.148f,.131f,.728f,straw);
        WetChain(P(.031f,.73f,0),.579f,.064f);
        Vector3 l=P(-.637f,1.422f,0),r=P(.428f,1.373f,0);
        var up=Vector3.Back;
        g.Tri(l,P(.067f,1.913f,.193f),r,floss,up);
        g.Tri(l,P(.037f,.987f,.261f),r,straw,up);
        g.Tri(P(.273f,1.414f,.091f),P(.817f,1.737f,.119f),P(.777f,1.059f,-.019f),pinkBud,up);
        g.Tri(l,P(.17f,1.469f,.214f),P(.177f,1.349f,.227f),chalk,up);
        Nail(P(-.318f,1.508f,.189f),.051f,chasm);
        for(int i=0;i<6;i++)Nail(P(R(-1,1),R(1.44f,2.19f),R(-.11f,.361f)),R(.02f,.066f),innerFire);
    }
}
