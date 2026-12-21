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
    static readonly V bronzeSite=Lake.Rope-new V(0,1.016f);
    Node3D soundingBody=null!,clapper=null!,bellRope=null!;
    ShaderMaterial shell=null!;
    IEnumerable<string> ForgottenBell()
    {
        shell=Glaze();
        soundingBody=Carve(bronzeSite,b=>b.BellCast(),tint:shell);
        yield return "see-glas";
        clapper=Carve(bronzeSite,b=>b.HammerPearl(),tint:shell);
        yield return "see-glas";
        bellRope=Carve(bronzeSite,b=>b.Painter(),tint:shell);
        yield return "see-glas";
        Carve(Lake.Rope,b=>b.SillMark());
        yield return "see-glas";
        for(int i=0;i<42;i++)
        {
            float a=Tau*i/42;
            Bead(Plumb(bronzeSite,.046f)+P(Cos(a),0,Sin(a))*R(.63f,1.027f),
                 R(1.251f,3.54f),R(.087f,.151f),R(.21f,.54f));
        }
        foreach(string part in Chapel())yield return part;
        foreach(string part in RoseDoor())yield return part;
    }

    partial void Overfall(V at,int time,LakeView? view)
    {
        var song=view?.Iria??default;
        bool active=song.Active;
        bool silent=view?.Water.Returned>0;
        bool struck=song.Phase==Tide.Fin && song.Turn==0;
        int age=active || song.Phase==Tide.Lost?time-song.Since:
            silent?time-view!.Water.Returned:0;
        float lifting=struck?Mathf.SmoothStep(9,65,age):active || silent?1:
            song.Phase==Tide.Lost?1-Mathf.SmoothStep(25,92,age):0;
        float wave=(struck?Sin(age*.19f)*Max(0,1-age*.013f):0);
        float tilt=.023f*Sin(time*.019f)+.241f*wave;
        float h=2.553f+.053f*Sin(time*.029f)+lifting*8.15f;
        float k=1-.143f*wave;
        var q=Plumb(bronzeSite,h);
        soundingBody.Position=bellRope.Position=clapper.Position=q;
        soundingBody.Rotation=P(-tilt*.46f,.113f*Sin(time*.017f),tilt);
        clapper.Rotation=P(.021f,.048f*Cos(time*.011f),-tilt*1.35f);
        bellRope.Rotation=P(.054f*Sin(time*.064f),0,-tilt*.65f);
        bellRope.Scale=P(1,k,1);
        shell.SetShaderParameter("frost",Abs(wave)*.47f);
        shell.SetShaderParameter("ghost",Mathf.SmoothStep(.536f,.989f,lifting));
        bool shallShow=lifting<1 && view?.Water.Flows(LakeWay.Gallery,time)==true;
        soundingBody.Visible=clapper.Visible=bellRope.Visible=shallShow;
        WindowLight(at,time,view);
        IriaPose(at,time,view);
    }

    IEnumerable<string> Chapel()
    {
        for(int j=0;j<20;j++)
        {
            if(j is 0 or 10)continue;
            float a=Tau*j/20;
            V outward=new V(Sin(a),Cos(a));
            V at=Lake.Pool+outward*18.228f;
            float high=j is 1 or 19?3.5f:j is 2 or 18?2.45f:j%3==0?7.46f:5.34f;
            Carve(at,b=>b.ChoirPillar(high,j),a+PI);
            yield return "see-halle";
            if(j is 9 or 19)continue;
            var middle=Lake.Pool+new V(Sin(a+PI/20),Cos(a+PI/20))*18.235f;
            Carve(middle,b=>b.ChoirSpan(j),a+PI+PI/20);
            yield return "see-halle";
            if(j%2==0 || j is 1 or 7)
                Fall(middle-outward*.69f,8.361f,1.161f+R(.1f,1.05f),a+PI+PI/20);
        }
        for(int s=-1;s<=1;s+=2)
        {
            RockWall(642+s, (s*5.61f,-46.11f,1.66f,2.139f,2.149f),
                (s*12.61f,-48.08f,2.745f,3.423f,1.656f),(s*20.55f,-53.76f,3.98f,4.442f,2.769f),
                (s*23.4f,-59.71f,4.194f,4.441f,7.372f),(s*22.338f,-68.93f,3.065f,5.645f,6.077f),
                (s*20.15f,-75.12f,3.11f,4.44f,4.096f),(s*14.19f,-80.36f,3.53f,3.63f,6.913f));
            yield return "see-halle-wand";
        }
    }
}

internal sealed partial class Joinery
{
    // Continuously turned bronze with a return on the lip and a visible
    // inside. The cup and clapper have different pivots during the strike.
    internal void BellCast()
    {
        Color night=Paint("223457",.437f),brun=Paint("8d4a36",.421f),edge=Paint("fce19b",.439f),
              aquaBlue=Paint("228f97",.453f),body=Paint("ca8843",.412f),gilt=Paint("fec969",.442f);
        Vector3 C(float angle,float r,float y)=>P(r*Sin(angle),y,r*Cos(angle));
        (float R,float H,Color C)[] rings=[
            (.19f,-.187f,night),(.297f,-.12f,gilt),(.41f,0,brun),(.72f,.216f,body),
            (.72f,.261f,gilt),(.836f,.283f,edge),(.971f,.46f,body),(1.044f,.541f,brun),
            (1.057f,.614f,gilt),(1.01f,.632f,brun),(1.156f,.911f,body),(1.237f,1.227f,body),
            (1.292f,1.846f,body),(1.363f,2.288f,body),(1.439f,2.306f,brun),(1.459f,2.393f,gilt),
            (1.423f,2.441f,brun),(1.567f,2.741f,aquaBlue),(1.636f,2.782f,gilt),(1.707f,2.94f,night),
            (1.877f,3.13f,body),(2.043f,3.196f,gilt),(2.12f,3.31f,gilt),(2.103f,3.415f,edge),
            (1.942f,3.454f,brun),(1.814f,3.305f,gilt),(1.623f,3.113f,brun),(1.289f,2.436f,night),
            (1.167f,1.971f,aquaBlue),(.597f,.599f,night),(.071f,.394f,brun)
        ];
        for(int i=0;i<64;i++)
        {
            float a=i*Tau/64,b=a+Tau/64;
            for(int j=0;j<rings.Length-1;j++)
            {
                var u=rings[j];var v=rings[j+1];
                var normal=C((a+b)*.5f,v.H-u.H,u.R-v.R);
                g.Quad(C(a,u.R,u.H),C(b,u.R,u.H),C(b,v.R,v.H),C(a,v.R,v.H),
                    Tint(v.C,.958f+.068f*Sin(i*13.222f+j*.124f)),normal);
            }
            if(i%4!=0)continue;
            Vector3 D(float x,float y,float r)=>C(a+x,r,y);
            var n=C(a,1,0);
            var tip=D(0,2.201f,1.395f);
            var l=D(-.165f,1.43f,1.269f);var r=D(.165f,1.43f,1.269f);
            var lower=D(0,.691f,1.092f);
            g.Quad(tip,l,lower,r,i%8==0?night:aquaBlue,n);
            Line(l,tip,.033f,gilt);Line(r,tip,.033f,gilt);
            Line(l,lower,.027f,gilt);Line(r,lower,.027f,gilt);
            var star=D(0,1.49f,1.336f);
            g.Box(star,P(.231f,.242f,.116f),gilt,a,.785f);
            Nail(star+n*.067f,.093f,i%8==0?opal:innerFire);
            Nail(D(0,2.94f,1.794f),.08f,opal);
            if(i%8==0)
            {
                var q=D(0,3.359f,2.14f);
                var run=q-P(0,.441f,.0f);
                Line(q,run,.029f,brass);
                g.Ball(run,P(.081f,.136f,.09f),innerFire);
            }
        }
        Band(P(0,2.714f,0),1.457f,.091f,seaGlass,42);
        for(int i=0;i<8;i++)
        {
            float a=Tau*i/8f;
            var q=C(a,1.62f,3.2f);
            Leaf(q,C(a,2.253f,3.831f),.181f,floss);
            Nail(C(a,2.254f,3.847f),.077f,innerFire);
        }
    }
    internal void HammerPearl()
    {
        Band(P(0,1.71f,0),.146f,2.594f,oldGold);
        g.Ball(P(0,3.96f,0),P(.525f,.719f,.525f),innerFire,21,11);
        Band(P(0,3.79f,0),.541f,.094f,brass,18);
        for(int i=0;i<10;i++)
        {
            float a=i*Tau/10;
            var root=P(Sin(a)*.09f,3.17f,Cos(a)*.09f);
            Leaf(root,P(Sin(a)*.61f,3.951f,Cos(a)*.61f),.171f,brass);
        }
        g.Pole(P(0,4.533f,0),P(0,5.009f,0),.274f,.026f,oldGold);
        WetChain(P(0,4.767f,0),3.501f,.14f);
    }
    internal void Painter()
    {
        var a=P(0,.019f,0);var b=P(0,-1.276f,.992f);
        for(int i=0;i<15;i++)
        {
            float f=i/15f;
            var start=a.Lerp(b,f);var end=a.Lerp(b,f+1/15f);
            Line(start,end,.083f,i%3==0?brass:straw);
        }
        for(int i=0;i<20;i++)
        {
            Vector3 At(float theta)=>b+P(.299f*Sin(theta),.428f*(Cos(theta)-1),0);
            Line(At(Tau*i/20),At(Tau*(i+1)/20),.063f,i%2==0?oldGold:brass);
        }
        Band(b+P(0,-.979f,0),.092f,.183f,innerFire);
        for(int i=0;i<13;i++)
        {
            float t=Tau*i/13f;
            Line(b+P(0,-.951f,0),b+P(.144f*Sin(t),-1.28f,.143f*Cos(t)),.032f,i%2==0?wine:blushThread);
        }
    }
    static readonly Color blushThread=Paint("f98a54",.242f);
    internal void SillMark()
    {
        for(int i=0;i<32;i++)
        {
            float a=Tau*i/32;
            Line(P(Sin(a),.045f,Cos(a)),P(Sin(a+Tau/32),.045f,Cos(a+Tau/32)),.041f,oldGold);
            if(i%4==0)Nail(P(Sin(a),.076f,Cos(a)),.067f,innerFire);
        }
    }
    internal void ChoirPillar(float h,int step)
    {
        float r=.88f+.109f*Sin(step*7.6f);
        WaterPillar(r,h,step,false);
        if(h<=3.81f)return;
        var crown=P(0,h+1.441f,0);
        g.Pole(crown,crown+P(0,1.821f,0),r*1.454f,r*.395f,inkBlue,9);
        g.Pole(crown+P(0,1.493f,0),crown+P(0,2.235f,0),r*.603f,.067f,oldGold);
        Nail(crown+P(0,2.304f,0),.151f,opal);
        Tumble(crown+P(0,.06f,1.019f),13,.618f);
    }
    internal void ChoirSpan(int step)
    {
        float h=step is 1 or 2 or 17 or 18?.41f:2.79f;
        var p=P(0,h,-.14f);
        Arch(p,2.369f,.58f,deepSlip,21);
        Arch(p+P(0,0,.105f),2.337f,.068f,brass,21);
        Arch(p+P(0,0,.063f),2.449f,.32f,cerulean,21);
        Arch(p+P(0,0,.16f),2.801f,.16f,chalkBlue,21);
        for(int i=1;i<12;i++)
        {
            float a=PI*i/12;
            var q=p+P(2.612f*Cos(a),2.612f*Sin(a),.106f);
            g.Box(q,P(.179f,.19f,.113f),brass,0,a+.785f);
            if(i%2==0)Nail(q+P(.0f,0,.113f),.068f,i==6?innerFire:dew);
        }
        WetChain(p+P(.056f,1.171f,0),1.269f,.065f);
        BellBloom(p+P(0,1.063f,0),.746f);
    }
}
