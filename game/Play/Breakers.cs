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
    MeshInstance3D breaker=null!;
    MultiMeshInstance3D drops=null!;
    ShaderMaterial whitewater=null!,spray=null!;
    readonly Node3D[] petalsOnStone=new Node3D[12];
    readonly V[] padsOnStone=new V[12];

    void MakeCrest()
    {
        whitewater=Brush("tidal");whitewater.RenderPriority=-1;
        spray=Brush("showers");spray.RenderPriority=1;
        breaker=new MeshInstance3D{Mesh=new PlaneMesh{Size=new(34,34),SubdivideWidth=104,SubdivideDepth=104},
            MaterialOverride=whitewater,ExtraCullMargin=3.63f,Visible=false,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        Root.AddChild(breaker);
        var sheet=new MultiMesh{Mesh=new QuadMesh(),TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData=true,InstanceCount=512};
        for(int i=0;i<sheet.InstanceCount;i++)
        {
            sheet.SetInstanceTransform(i,Transform3D.Identity);
            sheet.SetInstanceCustomData(i,new(R(0,1),R(0,1),R(0,1),R(0,1)));
        }
        drops=new MultiMeshInstance3D{Multimesh=sheet,MaterialOverride=spray,ExtraCullMargin=24f,
            Visible=false,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        Root.AddChild(drops);
        for(int i=0;i<12;i++)
        {
            float a=Tau*(i+.5f)/12;
            V spot=padsOnStone[i]=Lake.Pool+new V(Cos(a),Sin(a))*16.567f;
            petalsOnStone[i]=Carve(spot,j=>j.WaterLantern(),a,-1.33f,.71f);
        }
    }

    void Breakers(V player,int time,LakeView? view)
    {
        if(view==null){drops.Visible=breaker.Visible=false;return;}
        var line=view.Iria;int age=time-line.Since;
        bool near=V.DistanceSquared(player,Lake.Pool)<37*37;
        var phase=line.Phase;
        if(near)
        {
            float rising=phase==Tide.Flood?Mathf.SmoothStep(0,31,age):
                phase==Tide.Ebb?1-Mathf.SmoothStep(4,26,age):
                phase==Tide.Clear?.491f:0;
            for(int i=0;i<12;i++)
            {
                var j=petalsOnStone[i];
                j.Position=Plumb(padsOnStone[i],-1.742f+2.118f*rising+.092f*Sin(i+time*.0274f));
                j.Rotation=P(0,.69f*i+time*.0067f,0);
                j.Visible=view.Water.Flows(LakeWay.Gallery,time);
            }
        }
        bool low=world.Config.Reduced;
        int kind=0;
        V center=Lake.Pool,axis=line.Axis;
        float edge=Lake.Radius;
        float fraction=1;
        if(near)
        {
            if(phase==Tide.Dive){kind=1;fraction=age/(float)Lake.PlungeTime;}
            if(phase==Tide.Ebb){kind=2;fraction=age/34f;}
            if(phase==Tide.Gills){kind=3;axis=Lake.Window(line);fraction=age/25f;}
            if(phase==Tide.Clear){kind=4;fraction=age/72f;}
        }
        else
        {
            for(int i=0;i<2;i++)
            {
                if(V.DistanceSquared(player,Lake.Cup(i))>21*21)continue;
                int filled=view.Filled(i);
                if(filled==0 || time-filled>52)continue;
                kind=4;fraction=(time-filled)/52f;
                center=Lake.Cup(i);edge=Lake.ChoirRadius;
            }
            if(V.DistanceSquared(player,Lake.Chime)<17*17 && view.Water.Chime>0 && time-view.Water.Chime<=49)
            {
                kind=5;fraction=(time-view.Water.Chime)/49f;
                center=Lake.Chime;edge=7.49f;
            }
        }
        bool show=kind!=0 && fraction is >=0 and <1;
        breaker.Visible=show;drops.Visible=show && !low;
        if(!show)return;
        drops.Position=breaker.Position=Plumb(center,.068f);
        void Paint(ShaderMaterial ink)
        {
            ink.SetShaderParameter("gesture",kind);
            ink.SetShaderParameter("elapsed",fraction);
            ink.SetShaderParameter("span",edge);
            ink.SetShaderParameter("direction",new Vector2(axis.X,axis.Y));
        }
        Paint(whitewater);
        whitewater.SetShaderParameter("low",low);
        if(!low)Paint(spray);
    }
}
internal sealed partial class Joinery
{
    internal void WaterLantern()
    {
        g.Pole(P(0,-2.671f,0),P(0,.18f,0),.166f,.231f,verdigris);
        for(int j=0;j<20;j++)
        {
            float a=Tau*j/20;var n=P(Cos(a),0,Sin(a));
            var root=n*.019f;
            float h=j%2==0?1.09f:.73f;
            var tip=n*(1.516f-h*.674f)+P(0,h,0);
            Leaf(root,tip,.174f,j%2==0?opal:chalkBlue);
            if(j%2==0)Nail(tip,.061f,floss);
        }
        g.Ball(P(0,.836f,0),P(.236f,.394f,.236f),innerFire,11,7);
    }
}
