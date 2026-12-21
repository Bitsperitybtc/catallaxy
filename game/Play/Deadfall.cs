using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;

internal sealed partial class Joinery
{
    internal void RingStump(Pitch w)
    {
        float r=.734f*w.Half.X;
        int n=w.Variant;
        float h=.49f+.041f*n;
        var centre=P(.027f,h,-.03f);
        g.Pole(P(0,.01f,0),centre,1.083f*r,.94f*r,standing,17);
        for(int i=0;i<17;i++)
        {
            float a=Tau*i/17;
            var arm=P(Sin(a),0,Cos(a));
            var twin=arm.Rotated(Vector3.Up,.21f);
            var heel=arm*r*(i%2==0?1.417f:1.027f);
            var corner=arm*r*.932f+centre;
            var peak=corner+P(.026f,R(-.017f,.121f),.016f);
            g.Pole(heel,peak,.198f*r,R(.134f,.192f)*r,i%3==0?barkRidge:rot,6);
            if(i%2==1)
            {
                var off=twin*r*1.17f+Vector3.Up*.039f;
                Brake(off,a,.541f+n*.025f,(i+n)%5);
            }
            if(i%5==1)WoodEar(corner-P(0,.223f,0),PI/2-a,.343f,i);
        }
        for(int i=0;i<11;i++)
        {
            float f=1-i/11f;
            Band(centre+P(.172f*f,.009f*i,.007f*i)*r,.841f*r*f,.015f,i%2==0?ochre:pith,17);
        }
        if(n==3)
        {
            Beam(centre,centre+P(-.529f,.749f,.321f),.118f,oak);
            g.Box(centre+P(-.056f,.17f,.09f),P(.171f,.412f,.598f),slate,-.52f,.171f,-.27f);
        }
        else MossCrown(centre+P(-.672f*r,0,.331f*r),.343f+R(.028f,.18f),n);
    }

    static readonly Color barkRidge=Paint("8e5e48",.683f);
    internal void BrokenTimber(Pitch w)
    {
        float span=w.Half.X-.18f;
        float r=w.Half.Y*.849f;
        int seed=w.Variant;
        var centre=P(0,.784f*r,0);
        Vector3 End(float t)=>centre+P(t*span,.089f*Sin(t*2.414f+seed)+.096f*t,-.041f*Cos(t*4.76f+seed));
        const int strips=19;
        for(int i=0;i<strips;i++)
        {
            var a=i*Tau/strips;var b=(i+1)*Tau/strips;
            var rough=i%3==2?standing:i%4==0?barkRidge:rot;
            var ridge=R(.942f,1.129f);
            float push=R(-.127f,.174f);
            Vector3 Face(float t,float v)=>End(t)+P(t*push,Sin(v)*r*ridge,Cos(v)*r*ridge);
            for(int j=0;j<7;j++)
            {
                float t=2f*j/7-1,u=t+2f/7;
                g.Quad(Face(t,a),Face(t,b),Face(u,b),Face(u,a),
                    Tint(rough,R(.934f,1.126f)),P(0,Sin(a),Cos(a)));
                Line(Face(t,a),Face(u,a),.031f,standing,4);
            }
            foreach(int s in new[]{-1,1})
            {
                var p=End(s)+P(push*s,0,0);
                var dir=Vector3.Right*s;
                for(int j=0;j<10;j++)
                {
                    float t=j/10f,u=(j+1)/10f;
                    var c=j==9?barkRidge:j%2==0?pith:Tint(pith,.777f);
                    g.Quad(p.Lerp(Face(s,a),t),p.Lerp(Face(s,a),u),p.Lerp(Face(s,b),u),
                        p.Lerp(Face(s,b),t),Tint(c,R(.903f,1.167f)),dir);
                }
            }
        }
        for(int i=0;i<9;i++)
        {
            float t=R(-.981f,.954f);
            var high=End(t)+Vector3.Up*r*.948f;
            if((i+seed)%3!=0)
            {
                MossCrown(high,R(.299f,.728f),i+seed);
                Brake(high,R(0,Tau),R(.523f,.922f),i%4);
            }
            else
            {
                var tip=high+P(R(.29f,.819f),R(.326f,.945f),R(-.268f,.162f));
                LinkBud(high-P(0,.363f,0),tip,seed==1?.178f:.141f);
            }
            var face=End(t)+P(0,r*R(.168f,.526f),r*.948f);
            WoodEar(face,1.53f+R(-.51f,.481f),R(.24f,.436f),i%3);
            if(i%3==1)Tumble(face+P(.139f,.04f,.263f),6,.038f);
        }
    }
    void LinkBud(Vector3 low,Vector3 tip,float r)
    {
        var dir=(tip-low).Normalized();
        g.Pole(low,tip,r*1.118f,r*.843f,standing,7);
        g.Pole(tip,tip+dir*.03f,r*.781f,r*.733f,pith,7);
        Vector3 side=(tip+low)*.5f;
        for(int j=0;j<5;j++)
            Leaf(side,side+P(R(-.343f,.389f),R(.229f,.544f),R(-.24f,.281f)),.113f,j%2==0?sunLeaf:tea);
    }

    internal void DirectionBoard(Pitch w)
    {
        Band(P(0,0,0),.491f,.218f,tracery,6);
        Band(P(0,.218f,0),.374f,.138f,oldGold,6);
        TrawlCap(P(0,.291f,0),1.953f,bottle);
        Lantern(P(0,2.218f,0),.819f,w.Variant==1?buoyRed:tideBlue);
        foreach(int s in new[]{-1,1})
        {
            var tint=s<0?inlay:buoyRed;
            float yy=1.374f+.243f*s;
            var q=P(.282f*s,yy,.238f);
            Box(q.X,yy,q.Z,1.465f,.372f,.151f,w.Variant==2?cedar:wharf);
            var edge=q+P(s*.732f,0,.081f);
            g.Tri(edge-P(0,.187f,0),edge+P(.308f*s,0,0),edge+P(0,.187f,0),tint,Vector3.Back);
            for(int i=0;i<3;i++)
            {
                var u=q+P(s*i*.219f,0,.098f);
                Line(u+P(0,.104f,0),u+P(.084f*s,0,0),.027f,cream);
                Line(u-P(0,.104f,0),u+P(.084f*s,0,0),.027f,cream);
            }
            var seal=q+P(-.482f*s,0,.119f);
            g.Box(seal,P(.261f,.265f,.091f),tint,0,PI/4);
            Nail(seal+P(0,0,.074f),.057f,brass);
        }
        for(int k=0;k<8;k++)Brake(P(.091f,.081f,.228f),k*.817f,.674f,k%5);
    }
}
