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
    static readonly V stainedGlass=Lake.At(0,-82.41f);
    Node3D flowerHead=null!,openwork=null!;
    ShaderMaterial glassLight=null!,burnished=null!,slats=null!;
    IEnumerable<string> RoseDoor()
    {
        glassLight=Glaze();burnished=Glaze();slats=Glaze();
        var c=stainedGlass;
        flowerHead=Carve(c,j=>j.RoseGlass(),0,3.54f,1,glassLight);
        yield return "see-fenster";
        openwork=Carve(c,j=>j.Came(),0,3.54f,1,slats);
        yield return "see-fenster";
        Carve(c,j=>j.FrontGlass(),0,0,1.017f);
        yield return "see-fenster";
        var back=Lake.At(1,-96.55f);
        Carve(back,b=>b.FrontGlass(),0,-1.422f,1.258f);
        yield return "see-fenster";
        Carve(back,b=>b.RoseGlass(),0,3.01f,1.194f,burnished);
        yield return "see-fenster";
        Carve(back,b=>b.Came(),0,3.01f,1.194f);
        yield return "see-fenster";
        var spout=Carve(Lake.Spill,b=>b.OutflowMill(),.16f);
        yield return "see-fenster";
        walkways.Add((spout,LakeWay.Overflow));
        for(int s=-1;s<=1;s+=2)
        {
            RockWall(73+s,(s*8.01f,-83.118f,3.765f,4.217f,7.877f),
                (s*12.98f,-87.764f,4.998f,5.67f,9.33f),(s*9.29f+1,-93.328f,2.4f,3.85f,4.779f),
                (s*7.741f+1,-99.91f,3.427f,4.81f,8.118f),(s*3f,-104.82f,5.81f,4.83f,7.88f));
            yield return "see-fenster-wand";
            var spot=Lake.At(s*5.774f,-84.887f);
            Carve(spot,j=>j.ChoirPillar(6.11f,3-s));
            yield return "see-fenster";
            Fall(Lake.At(1+s*6.817f,-90.84f),6.461f,3.218f,-s*1.393f);
            Carve(back+V.UnitX*s*5.036f,j=>j.ChoirPillar(5.71f,5+s));
            yield return "see-fenster";
            Lens(Lake.At(1+s*1.088f,-91.671f),4.013f,3.643f,8.631f,s*.38f,1,1);
        }
        for(int i=0;i<130;i++)
        {
            float a=R(0,Tau);
            var q=Plumb(Lake.Spill,.047f)+P(Cos(a),0,Sin(a))*R(.94f,6.11f);
            Bead(q,R(2.07f,7.581f),R(.094f,.391f),R(.063f,.221f));
        }
    }

    void WindowLight(V at,int time,LakeView? view)
    {
        int crossed=view?.Water.Returned??0;
        float age=crossed==0?0:time-crossed;
        float hot=Mathf.SmoothStep(1,36,age);
        float open=Mathf.SmoothStep(32,Lake.WindowTravel+18,age);
        var q=Plumb(stainedGlass,3.55f+open*6.641f);
        flowerHead.Position=openwork.Position=q;
        float dim=Mathf.SmoothStep(72,113,age);
        flowerHead.Visible=openwork.Visible=dim<1;
        glassLight.SetShaderParameter("ghost",dim);
        slats.SetShaderParameter("ghost",dim);
        openwork.Rotation=P(0,0,.785f*Mathf.SmoothStep(11,84,age));
        flowerHead.Rotation=P(0,0,.262f*Mathf.SmoothStep(6,89,age));
        glassLight.SetShaderParameter("lamps",.15f+.132f*Sin(time*.019f)+.95f*hot);
        glassLight.SetShaderParameter("frost",.14f*hot);
        slats.SetShaderParameter("frost",.4f*hot);
        burnished.SetShaderParameter("lamps",.261f+hot*.771f);
    }
}
internal sealed partial class Joinery
{
    // One rosette rises, revealing a second window exactly on the same axis.
    static readonly Color
        primrose=Paint("ffc056",.064f),marmalade=Paint("dd5430",.057f),coralPink=Paint("fe8283",.062f),
        plum=Paint("774486",.071f),glazeBlue=Paint("344892",.057f),glazeGreen=Paint("109383",.064f),
        peacock=Paint("1684ac",.067f),skyGlass=Paint("83dcd5",.067f),came=Paint("201a32",.422f);

    internal void RoseGlass()
    {
        Color[] hues=[marmalade,primrose,primrose,coralPink,plum,marmalade,glazeBlue,peacock,glazeGreen,skyGlass,peacock,glazeBlue,coralPink];
        Vector3 Cell(float angle,float r)=>P(Sin(angle)*r,Cos(angle)*r,0);
        const int n=72;
        float[] bands=[0,.443f,.769f,1.067f,1.457f,1.76f,2.171f,2.421f,2.66f,2.912f,3.137f,3.354f,3.539f,3.758f];
        for(int i=0;i<n;i++)
        {
            float a=Tau*i/n;
            for(int j=0;j<bands.Length-1;j++)
            {
                float offset=(j%2==0?0:.5f);
                Vector3 At(float x,int row)
                {
                    float t=(x+(row==0?offset:.5f-offset))*Tau/n;
                    float m=bands[j+row];
                    return Cell(a+t,m*(1+Sin(12*(a+t))*(j is 2 or 3 or 4?.112f:j<9?.033f:.0f)));
                }
                var u=At(0,0);var v=At(1,0);var w=At(1,1);var y=At(0,1);
                var pigment=Tint(hues[j],R(.74f,1.029f));
                if(i%6==0 && j is 2 or 3 or 4)pigment=glazeBlue;
                if(i%6 is 1 or 2 && j is 7 or 8)pigment=Tint(floss,R(.82f,1f));
                g.Tri(u,v,y,pigment,Vector3.Back);
                g.Tri(v,w,y,Tint(pigment,R(.79f,1.17f)),Vector3.Back);
                var q=P(0,0,.039f);
                Line(y+q,w+q,.0151f,came,4);
                if((j%2==i%2 || j==5) && j>0)Line(v+q,w+q,.013f,came,4);
            }
        }
        var dye=Paint("182443");
        g.Pole(P(0,0,-.441f),P(0,0,-.054f),3.774f,3.77f,dye,64);
    }

    internal void Came()
    {
        const int n=12;
        Vector3 Cell(float angle,float r,float d)=>P(Sin(angle)*r,Cos(angle)*r,d);
        for(int i=0;i<72;i++)
        {
            float a=Tau*i/72;
            foreach(float r in new[]{.72f,2.489f,3.396f,3.634f,3.777f})
                Line(Cell(a,r,.098f),Cell(a+Tau/72,r,.098f),r>3.7f?.129f:.047f,r>3.7f?came:brass);
        }
        for(int i=0;i<n;i++)
        {
            float a=Tau*i/n;
            Vector3 At(float t,float r)=>Cell(a+t*Tau/n,r,.09f);
            var low=At(0,.67f);var peak=At(.5f,3.417f);
            foreach(int s in new[]{-1,1})
            {
                var joint=At(s*.491f,1.868f);
                var high=At(0,2.748f);
                Line(low,joint,.067f,came);
                Line(joint,high,.061f,came);
                Line(high,At(.5f*s,3.392f),.052f,came);
            }
            Nail(peak,.101f,floss);
            var mark=At(0,1.36f)+Vector3.Back*.091f;
            g.Box(mark,P(.327f,.333f,.131f),brass,0,.785f-a);
            Nail(mark+Vector3.Back*.11f,.119f,i%2==0?dew:innerFire);
            var p=At(0,3.583f);
            g.Box(p,P(.617f,.184f,.163f),brass,0,-a);
            Nail(p+P(0,0,.119f),.083f,opal);
        }
        BellBloom(P(0,.01f,.497f),.83f);
    }

    internal void FrontGlass()
    {
        var p=P(0,3.548f,0);
        Arch(p,3.78f,.951f,chalkBlue,29);
        Arch(p+P(0,0,.152f),3.782f,.107f,oldGold,29);
        Arch(p+P(0,0,.127f),3.911f,.357f,inkBlue,29);
        Arch(p+P(0,0,.167f),4.19f,.104f,brass,29);
        Arch(p+P(0,0,.147f),4.479f,.143f,copperGreen,29);
        foreach(int s in new[]{-1,1})
        {
            var q=p+P(s*4.173f,0,.03f);
            g.Box(q-P(0,3.319f,0),P(1.151f,7.01f,1.052f),silt);
            Line(q+P(-.41f*s,-5.631f,.47f),q+P(-.41f*s,.0f,.47f),.161f,copperGreen);
            Line(q+P(-.11f*s,-5.631f,.47f),q+P(-.11f*s,.0f,.47f),.089f,oldGold);
            g.Box(q,P(1.489f,.372f,1.302f),inkBlue);
            Tumble(q+P(.231f,.08f,.51f),13,.518f);
            var next=q+P(s*1.173f,2.191f,-.41f);
            g.Box(next-P(0,3.319f,0),P(1.413f,8.231f,1.773f),well);
            Lantern(next+P(0,-2.962f,.9f),1.767f,brass);
            Band(next,.794f,.437f,verdigris);
            Band(next+P(0,.42f,0),.895f,.128f,brass);
            g.Pole(next+P(0,.533f,0),next+P(0,2.634f,0),.869f,.101f,inkBlue,8);
            Line(next+P(0,2.416f,0),next+P(0,3.186f,0),.079f,brass);
        }
        for(int i=0;i<17;i++)
        {
            float a=PI*(i+.5f)/17;
            var q=p+P(Cos(a),Sin(a),0)*4.117f;
            g.Box(q+Vector3.Back*.186f,P(.28f,.298f,.213f),brass,0,a+.785f);
            Nail(q+Vector3.Back*.317f,.074f,opal);
            var apex=p+P(Cos(a),Sin(a),0)*5.046f;
            g.Box(apex,P(.698f,.384f,.461f),silt,0,a);
            g.Box(apex+P(.0f,0,.21f),P(.55f,.286f,.149f),inkBlue,0,a);
        }
    }

    internal void OutflowMill()
    {
        Band(P(0,0,0),1.74f,.098f,deepSlip,24);
        Band(P(0,.096f,0),1.639f,.082f,brass,24);
        Band(P(0,.154f,0),1.543f,.067f,seaGlass,24);
        for(int i=0;i<12;i++)
        {
            float a=i*Tau/12;
            Nail(P(Sin(a)*1.44f,.212f,Cos(a)*1.44f),.092f,i%2==1?innerFire:floss);
            var n=P(Sin(a),Cos(a),0);var q=P(0,1.386f,-.86f);
            var tip=q+n*1.149f;
            Line(q,tip,.059f,brass);
            g.Box(tip,P(.467f,.167f,.443f),i%2==0?oak:pine,0,-a);
            Line(tip+P(0,0,.203f),q+P(Sin(a+Tau/12),Cos(a+Tau/12),0)*1.149f+P(0,0,.203f),.054f,brass);
        }
        BellBloom(P(0,1.436f,-.369f),1.481f);
        for(int s=-1;s<=1;s+=2)
        {
            Tumble(P(.81f*s,.276f,-.247f),14,.667f);
            Blossom(P(s*.59f,.61f,.247f),.178f,floss);
        }
    }
}
