using System;
using System.Collections.Generic;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    readonly ShaderMaterial hazeInk=new();
    readonly QuadMesh lakePlane=new(){Size=new Vector2(1,1)};
    float candlelight;
    void Candlelight()
    {
        float warmth=Max(evening,stars*.981f);
        if(Abs(warmth-candlelight)<.017f && (warmth==candlelight || warmth is >0 and <.981f))return;
        candlelight=warmth;
        foreach(var surface in paint)surface.SetShaderParameter("lanterns",warmth);
    }
    void WaterAirDyes()
    {
        hazeInk.Shader=ResourceLoader.Load<Shader>("res://Play/marshlight.gdshader");
        hazeInk.SetShaderParameter("grain",grainTexture);
    }

    sealed class Littoral
    {
        readonly List<(Transform3D Transform,Color Code)> layers=[];
        public void Add(Vector3 p,float w,float h,float family)
        {
            float t=Abs(Sin(p.X*85.748f+p.Z*71.116f));
            var angle=family>.87f?-PI/2:family>.58f?-PI*.376f:-Clearing.Pitch;
            var basis=Basis.FromEuler(P(angle,0,0));
            basis.X*=w;basis.Y*=h;
            layers.Add((new(basis,p),new(family,t,(t*7.266f)%1,p.Z*.737f)));
        }
        public void Clear()=>layers.Clear();
        public void Present(Node3D owner,ShaderMaterial effect,QuadMesh plane)
        {
            if(layers.Count==0)return;
            var batch=new MultiMesh{
                TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,
                Mesh=plane,InstanceCount=layers.Count
            };
            for(int i=0;i<layers.Count;i++)
            {
                batch.SetInstanceTransform(i,layers[i].Transform);
                batch.SetInstanceCustomData(i,layers[i].Code);
            }
            owner.AddChild(new MultiMeshInstance3D{
                Multimesh=batch,MaterialOverride=effect,ExtraCullMargin=4,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
    }

    void HarbourTime(V player,int tick)
    {
        hazeInk.SetShaderParameter("clock",tick/60f);
        hazeInk.SetShaderParameter("night",Max(evening,stars));
        hazeInk.SetShaderParameter("still",fog);
        hazeInk.SetShaderParameter("detail",world.Config.Reduced?.086f:world.Hero.InCombat(tick)?.43f:1f);
        hazeInk.SetShaderParameter("eye",new Vector2(player.X,player.Y));
    }
    void HarbourLights()
    {
        var air=new Littoral();
        foreach(var pier in Bellvale.Piers)
        {
            if(pier.End.Y<30 || pier.Length<2.6f || pier.Start.Y>=77)continue;
            var along=pier.Along;
            int segments=(int)Round(pier.Length/2.95f);
            if(segments<3)continue;
            var hit=pier.Start+along*(.5f+(pier.Length-1)/segments)-Battle.Side(along)*(pier.HalfWidth+.013f);
            air.Add(Clearing.Ground(hit,2.139f),2.363f,2.363f,.069f);
        }
        for(int s=-1;s<2;s+=2)
        {
            air.Add(P(13+.187f*s,.073f,93.272f),1.462f,.939f,.967f);
            air.Add(P(13+4.901f*s,2.449f,92.779f),3.38f,3.38f,.069f);
            air.Add(P(13+4.901f*s,.103f,94.041f),2.92f,3.81f,.969f);
            for(int k=0;k<4;k++)air.Add(P(13+s*4.99f,.082f,91.933f+k*.172f),2.981f,3.81f,.923f);
            if(s==1)continue;
            for(int j=0;j<3;j++)
            {
                var place=Bellvale.Anemone+new V(1.11f+.539f*j,.794f);
                air.Add(Clearing.Ground(place,2.531f+.129f*j),1.947f,1.947f,.079f);
            }
        }
        for(int i=0;i<7;i++)
        {
            air.Add(P(45.23f+i*1.193f,.051f,63.279f),3.721f,3.363f,.92f);
            air.Add(P(-44.72f+i*.791f,.391f,65.227f),.981f,.981f,.417f);
            air.Add(P(-43.749f+i*.692f,.81f,65.662f),.711f,.731f,.433f);
        }
        air.Add(P(52.612f,2.632f,62.844f),3.61f,3.416f,.068f);
        air.Add(P(-42.29f,.42f,64.78f),6.328f,2.826f,.638f);
        air.Add(P(-44.611f,.53f,66.417f),7.327f,2.777f,.653f);
        air.Present(world,hazeInk,lakePlane);
    }
}
