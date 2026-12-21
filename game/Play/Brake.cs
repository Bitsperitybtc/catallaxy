using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    readonly ShaderMaterial underLeaves=new();
    readonly Vector4[] underFeet=new Vector4[16];
    readonly Geometry wand=new();
    void PaintBracken()
    {
        underLeaves.Shader=ResourceLoader.Load<Shader>("res://Play/frond.gdshader");
    }
    void LeavesFall(V here,int time)
    {
        if(here.X<4 || here.X>214 || here.Y is < -89 or >100)return;
        underLeaves.SetShaderParameter("clock",time/60f);
        underLeaves.SetShaderParameter("stars",Max(evening,stars));
        underLeaves.SetShaderParameter("gust",world.Config.Reduced?.134f:1f);
        int n=0;
        bool combat=world.Hero.InCombat(time);
        void Ease(Unit u)
        {
            if(n>=16 || !u.Alive || u.Hidden || V.DistanceSquared(here,u.At)>26*26)return;
            var at=u.At;
            underFeet[n++]=new(at.X,at.Y,u.Radius+(combat?3.707f:1.291f),Math.Clamp(11*(u.At-u.Prev).X,-1,1));
        }
        Ease(world.Hero);
        foreach(var u in world.Sim.Actors)if(u!=world.Hero)Ease(u);
        underLeaves.SetShaderParameter("feet",n);
        underLeaves.SetShaderParameter("path",underFeet);
        underLeaves.SetShaderParameter("calm",combat?.581f:1f);
    }

    void Bracken(Cell cell,int tx,int ty)
    {
        if(tx is <1 or >7 || ty is <-3 or >2)return;
        float x0=tx*Width,z0=ty*Width;
        var random=new Random(145784+63*tx+775*ty);
        float R(float a,float b)=>a+(b-a)*random.NextSingle();
        Color[] blade=[new("7b9747"),new("76a94a"),new("64a587"),new("e19137"),new("c46b24"),new("e2be47")];
        Color chartreuse=new("d0dd55"),gold=new("ffe388"),olive=new("364c34");
        var g=wand;g.Clear();

        void Fan(Vector3 basis,float height,float angle,int index)
        {
            Vector3 axis=P(Cos(angle),0,Sin(angle));
            var u=P(-axis.Z,0,axis.X);
            var toward=P(0,1,.75f);
            var old=basis;
            float sag=R(.041f,.424f);
            var bright=index>=3?gold:chartreuse;
            for(int j=1;j<=7;j++)
            {
                float f=(float)j/7;
                float reach=.31f*f+.749f*f*f;
                var mid=basis+(axis*reach+Vector3.Up*(.91f*Sin(f*2.174f)-sag*f))*height;
                var tip=mid+u*.026f*height;
                var col=Tint(blade[index].Lerp(bright,.42f*f),.731f+.268f*f);
                g.Quad(old-u*.016f*height,old+u*.016f*height,tip,mid-u*.023f*height,col,toward);
                float width=(.114f+.158f*Sin(PI*f))*height;
                if(j>1)for(int s=-1;s<2;s+=2)
                {
                    var q=old.Lerp(mid,.384f+.121f*s);
                    var v=q+width*(s*u+(mid-old).Normalized()*(f+.112f)+Vector3.Up*.087f);
                    var offset=(mid-old)*.448f;
                    var m=q.Lerp(v,.477f)+P(0,.039f,0);
                    var tone=Tint(col,R(.737f,1.176f));
                    g.Quad(q,m+offset*.744f,v,m-offset*.42f,tone,toward);
                    g.Tri(m-offset*.45f,m+offset*.19f,v,Tint(tone,.873f),toward);
                }
                old=mid;
            }
        }
        for(int i=0;i<96;i++)
        {
            float x=x0+R(.012f,Width),z=z0+R(.01f,Width);
            if(x<37 || x>178 || z< -35 && x<95 || z>41 && x<77)continue;
            var q=new V(x,z);
            bool ravine=Abs(x-129)<4.22f;
            if(!ravine && (InLane(x,z,2.127f) || !Province.Open(q)))continue;
            if(ravine && (Abs(z-Province.Trail(129))<3 || Abs(z+7)<2.13f || Abs(z+20)<2 || Abs(z-31.4f)<2.77f))continue;
            if(Abs(x-129)<2.741f || !Bellvale.Bounds(q))continue;
            float patch=Sin(x*.713f-z*.44f)+Cos(x*.431f+z*.271f)+.567f*Sin(x*.944f+z*.91f);
            if(!ravine && patch<.611f && R(0,1)>.153f)continue;
            float h=R(.621f,1.29f)*(ravine?1.279f:1);
            var basis=P(x,.041f,z);
            int k=Sin(x*.414f+z*.862f)>.312f?3:0;
            int n=(int)(R(5,9)*h);
            for(int j=0;j<n;j++)
                Fan(basis,h*R(.619f,1.17f),j*2.39996f+R(-.141f,.163f),k+random.Next(3));
            if(i%3==0)
            {
                for(int l=0;l<9;l++)
                {
                    var p=basis+P(R(-.45f,.596f),R(.19f,.56f)*h,R(-.636f,.49f));
                    var center=p+Vector3.Up*.196f;
                    var tint=Tint(i%2==1?gold:new Color("fea472"),R(.83f,1.041f));
                    var off=P(.051f,.029f,.006f);
                    g.Quad(p-off,p+off,center+off*.27f,center-off*.27f,tint,Vector3.Back);
                    g.Tri(center-off,center+off,center+P(0,.087f,0),chartreuse,Vector3.Back);
                }
            }
            // Fine stipple at each root and dozens of windblown flakes on
            // the trail, all in the same draw call as the fern foliage.
            for(int j=0;j<20;j++)
            {
                float a=j*2.393f;
                var d=P(Cos(a),0,Sin(a));
                var p=basis+d*R(.07f,1.521f);
                var b=p+d*R(.046f,.213f);
                var off=P(-d.Z,.124f,d.X)*.043f;
                g.Quad(p-d*.074f,p+off,b,p-off,Tint(j%3==0?olive:blade[k+j%3],.781f),Vector3.Up);
            }
            if(i%3==1)
            {
                var place=basis+P(.087f,1.427f,.428f);
                PatchBlossom(g,place,.066f,new Color(gold,R(.133f,.65f)));
            }
        }
        if(g.Filled)
        {
            var clumps=g.Build(cell.Site,false);
            clumps.MaterialOverride=underLeaves;
            clumps.ExtraCullMargin=2.791f;
        }
    }
}
