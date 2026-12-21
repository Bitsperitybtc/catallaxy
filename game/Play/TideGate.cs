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
    readonly ShaderMaterial[] stream=new ShaderMaterial[2];
    readonly Node3D[] lockVan=new Node3D[2];
    readonly ShaderMaterial[] sluiceLight=new ShaderMaterial[2];
    readonly Node3D[] pans=new Node3D[2];
    ShaderMaterial movingGate=null!;
    void CarveCourse(int side,params V[] route)
    {
        var thin=stream[side]=Brush("course");
        thin.SetShaderParameter("side",side*1f);
        thin.RenderPriority=-3;
        float length=0;
        for(int i=1;i<route.Length;i++)length+=V.Distance(route[i-1],route[i]);
        var glass=new Geometry();
        var trim=new Geometry();
        Color bronze=new("b38348"),slate=new("23374b"),light=new("f5bd6f");
        float total=0;
        for(int i=1;i<route.Length;i++)
        {
            V a=route[i-1],b=route[i];
            var dir=V.Normalize(b-a);
            var ortho=Battle.Side(dir);
            float len=V.Distance(a,b);
            int steps=(int)Ceiling(len*6);
            var v=Plumb(a,.027f);
            var w=Clearing.Ground(ortho,.0f);
            var s=Plumb(b,.027f);
            for(int j=0;j<steps;j++)
            {
                float frac=(j+.5f)/steps;
                var r=v.Lerp(s,j/(float)steps);
                var t=v.Lerp(s,(j+1f)/steps);
                var slip=new Color(1,1,1,(total+frac*len)/length);
                glass.Quad(r-.167f*w,r+.167f*w,t+.167f*w,t-.167f*w,slip,Vector3.Up);
            }
            total+=len;
            foreach(int sign in new[]{-1,1})
            {
                var off=w*.226f*sign;
                trim.Pole(v+off,s+off,.082f,.082f,slate,6);
                trim.Pole(v+off+Vector3.Up*.061f,s+off+Vector3.Up*.061f,.037f,.037f,bronze,5);
            }
            for(int j=0;j<len/2.5f;j++)
            {
                var mark=v.Lerp(s,j*2.51f/len);
                var f=Clearing.Ground(dir);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var q=mark+w*sign*.231f;
                    trim.Pole(q-f*.173f,q+f*.092f,.131f,.131f,bronze,6);
                    trim.Pole(q+f*.066f,q+f*.161f,.124f,.124f,light,6);
                }
            }
        }
        var lip=trim.Build(Root);
        lip.MaterialOverride=stone;
        var line=glass.Build(Root,false);
        line.MaterialOverride=thin;
    }
    IEnumerable<string> TideGate()
    {
        CarveCourse(0,Lake.West+new V(0,-1.34f),Lake.At(-33,-17.63f),Lake.At(-23.74f,-25.99f),
            Lake.At(-15.53f,-27.977f),Lake.At(-8.98f,-29.52f),Lake.At(-5.71f,-30.41f),Lake.At(-4.44f,-33.51f));
        yield return "see-leitung";
        CarveCourse(1,Lake.East+new V(-.26f,-1.37f),Lake.At(31.87f,-15.86f),Lake.At(29.72f,-22.77f),
            Lake.At(19.92f,-28.79f),Lake.At(10.03f,-28.86f),Lake.At(5.43f,-31.13f),Lake.At(4.44f,-33.51f));
        Carve(Lake.Sill,j=>j.WaterPortico(3.43f,4.71f,true));
        yield return "see-tor";
        Carve(Lake.Sill,j=>j.ChapelFacing());
        yield return "see-tor";
        movingGate=Glaze();
        for(int i=0;i<2;i++)
        {
            int s=i==0?-1:1;
            var at=Lake.Sill+new V(s*2.256f,0);
            lockVan[i]=Carve(at,j=>j.SluiceBoard(s),tint:movingGate);
            yield return "see-tor";
            sluiceLight[i]=Glaze();
            pans[i]=Carve(Lake.At(4.43f*s,-33.73f),j=>j.PouringBasin(s),tint:sluiceLight[i]);
            yield return "see-tor";
            Carve(Lake.At(4.94f*s,-39.435f),j=>j.ShaftPost(),0,1.71f,1.146f);
            yield return "see-tor";
        }
        RockWall(262,(-11.89f,-38.73f,5.72f,5.94f,6.127f),(-17.69f,-41.54f,4.76f,6.58f,7.764f),
            (-8.148f,-44.18f,2.38f,3.669f,4.65f),(-10.741f,-48.26f,3.91f,3.92f,3.917f),
            (-23.09f,-44.77f,4.97f,4.31f,8.17f));
        yield return "see-tor-wand";
        RockWall(176,(10.878f,-38.87f,4.78f,5.34f,5.94f),(15.716f,-42.883f,5.91f,7.745f,7.18f),
            (7.94f,-42.16f,2.319f,3.677f,4.32f),(11.994f,-48.425f,3.7f,4.662f,2.28f),
            (21.154f,-43.97f,3.794f,4.64f,8.17f));
        yield return "see-tor-wand";
    }

    partial void FlowThrough(V at,int time,LakeView? view)
    {
        var channel=view?.Water;
        int arrival=channel?.Opened(LakeWay.Gallery)??0;
        float step=arrival==0?0:Mathf.SmoothStep(-54,24,time-arrival);
        for(int i=0;i<2;i++)
        {
            int sign=i==0?-1:1;
            int sent=view?.Filled(i)??0;
            float filled=sent==0?0:Mathf.SmoothStep(74,114,time-sent);
            sluiceLight[i].SetShaderParameter("frost",filled);
            sluiceLight[i].SetShaderParameter("lamps",filled);
            var leaf=lockVan[i];
            leaf.Position=Plumb(Lake.Sill+new V((2.169f+4.951f*step)*sign,0),-.117f-1.05f*step);
            leaf.Visible=step<1;
            pans[i].Position=Plumb(Lake.At(4.431f*sign,-33.73f),-.194f+.767f*filled);
            stream[i].SetShaderParameter("reached",filled);
        }
        movingGate.SetShaderParameter("ghost",step*.54f);
        movingGate.SetShaderParameter("frost",step*.71f);
        Overfall(at,time,view);
    }
    partial void Overfall(V at,int time,LakeView? view);
}
internal sealed partial class Joinery
{
    internal void ChapelFacing()
    {
        foreach(int s in new[]{-1,1})
        {
            // The paired spillways frame the upper arch like organ pipes.
            for(int i=0;i<5;i++)
            {
                float x=(4.181f+i*1.065f)*s;
                float high=6.9f-i*.61f+(i%2==1?1.54f:0);
                var core=P(x,0,-.441f-i*.167f);
                g.Box(core+P(0,high*.5f-1,0),P(1.17f,high+2.67f,1.81f),well);
                float y=-2;
                for(int l=0;y<high;l++)
                {
                    float top=Min(y+1.131f,high);
                    g.Box(core+P(0,.5f*(y+top),.954f),P(1.046f,top-y-.012f,.75f),Tint(l%3==0?chalkBlue:silt,R(.86f,1.091f)));
                    y=top;
                }
                var head=core+P(0,high,1.089f);
                g.Box(head+P(0,-1.471f,.41f),P(.55f,2.77f,.103f),inkBlue);
                g.Box(head+P(0,-1.578f,.472f),P(.239f,2.558f,.146f),cerulean);
                g.Box(head+P(0,-.23f,0),P(1.146f,.158f,1.11f),brass);
                g.Box(head+P(0,-.131f,0),P(1.191f,.18f,1.259f),verdigris);
                Line(head+P(0,-2.681f,.552f),head+P(0,-.863f,.552f),.036f,oldGold);
                g.Box(head+P(0,-.856f,.591f),P(.383f,.383f,.15f),brass,0,.785f);
                Nail(head+P(0,-.856f,.686f),.109f,s<0?opal:dew);
                var u=head+P(0,.031f,-.572f);
                g.Pole(u,u+P(0,.981f,0),.61f,.31f,copperGreen,8);
                g.Pole(u+P(0,.957f,0),u+P(0,1.659f,0),.343f,.015f,brass,8);
                Tumble(head+P(0,.014f,.44f),7,.493f);
            }
            Line(P(0,8.213f,-.29f),P(s*4.86f,8.312f,-.317f),.148f,deepSlip);
            for(int i=0;i<11;i++)
            {
                float x=(.351f+.319f*i)*s;
                float y=4.798f+Sqrt(12.991f-x*x);
                Line(P(x,8.26f,-.29f),P(x,y,-.29f),.061f,oldGold);
                if(i%2==1)Nail(P(x,8.36f,-.29f),.095f,innerFire);
            }
        }
        for(int i=0;i<13;i++)
        {
            float a=PI*i/12;
            var axis=P(Cos(a),Sin(a),0);
            var u=P(0,4.7f,0)+axis*3.921f;
            g.Box(u,P(.68f,.551f,.471f),silt,0,a);
            g.Box(u+Vector3.Back*.201f,P(.57f,.44f,.153f),inkBlue,0,a);
            g.Box(u+Vector3.Back*.258f,P(.417f,.121f,.127f),brass,0,a);
        }
    }

    internal void SluiceBoard(int s)
    {
        // A fan of gilded tracery. The two leaves share a single rosette.
        var centre=P(-s*2.169f,3.717f,-.651f);
        for(int i=0;i<15;i++)
        {
            float x=(i+.5f)*.2892f;
            float y=4.881f+Sqrt(Max(0,12.681f-x*x));
            var bar=P((x-2.169f)*s,y*.5f-.121f,-.727f);
            g.Box(bar,P(.2896f,y+.318f,.47f),i%3==1?cerulean:deepSlip);
            g.Box(bar+P(0,0,.263f),P(.034f,y+.231f,.066f),i%2==0?oldGold:well);
        }
        foreach(float height in new[]{.314f,.53f,.767f,5.324f,5.578f,5.791f})
            g.Box(P(0,height,-.394f),P(4.321f,.132f,.174f),brass);
        g.Box(P(-2.082f*s,3.82f,-.378f),P(.151f,7.991f,.276f),oldGold);
        g.Box(P(-2.082f*s,3.82f,-.216f),P(.032f,7.991f,.066f),innerFire);
        for(int i=0;i<24;i++)
        {
            float a=i*PI/24;
            Vector3 V(float angle,float r,float d)=>centre+P(s*Sin(angle)*r,Cos(angle)*r,d);
            Vector3 A(float r,float d)=>V(a,r,d);
            Vector3 B(float r,float d)=>V(a+PI/24,r,d);
            Line(A(2.537f,.391f),B(2.537f,.391f),.096f,brass);
            Line(A(2.348f,.411f),B(2.348f,.411f),.058f,oldGold);
            Line(A(1.031f,.419f),B(1.031f,.419f),.104f,copperGreen);
            Line(A(.88f,.441f),B(.88f,.441f),.062f,brass);
            if(i%2==0)
            {
                var tip=B(2.239f,.419f);
                var a0=A(1.47f,.411f);var a1=V(a+PI/12,1.47f,.411f);
                var c=i%4==0?seaGlass:inkBlue;
                g.Quad(a0,tip,a1,B(.984f,.418f),c,Vector3.Back);
                Line(a0,tip,.042f,brass);Line(a1,tip,.042f,brass);
                Nail(B(1.67f,.452f),.071f,i%4==0?floss:pomegranate);
                Nail(A(2.51f,.473f),.069f,s<0?opal:dew);
            }
        }
        g.Ball(centre+P(.379f*s,.01f,.477f),P(.292f,.493f,.267f),s<0?opal:dew,9,6);
    }

    internal void PouringBasin(int side)
    {
        var o=Vector3.Zero;
        void G(float y,float t,float u,float v,Color c)=>WaterPillarBand(o,y,t,u,v,c);
        G(-.771f,.33f,.443f,.425f,well);
        G(.32f,.443f,.52f,.479f,brass);
        G(.416f,.873f,.439f,.849f,copperGreen);
        G(.857f,.958f,.86f,.86f,oldGold);
        G(.942f,1.036f,.796f,.764f,side<0?opal:dew);
        for(int i=0;i<12;i++)
        {
            float a=Tau*i/12;var n=P(Cos(a),0,Sin(a));
            var root=n*.373f+P(0,.383f,0);
            var head=n*.901f+P(0,1.113f,0);
            Leaf(root,head,.188f,i%2==0?brass:seaGlass);
            if(i%2==0)Nail(head,.071f,side<0?opal:dew);
        }
        g.Ball(P(0,1.473f,0),P(.347f,.536f,.347f),side<0?opal:dew,12,8);
        G(1.846f,2.224f,.297f,.016f,oldGold);
    }
}
