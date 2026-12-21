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
    IEnumerable<string> PaleReef()
    {
        foreach(string part in BowlsOfWater(1))yield return part;
        // Here the water is strained through the mouths of suspended jars.
        // Leave the two western paths open, even when approaching from above.
        RockWall(23,(52.7f,-3.31f,4.35f,6.12f,4.87f),(49.55f,-10.984f,3.54f,5.08f,5.44f),
            (47.12f,-19.77f,5.6f,6.49f,6.656f),(38.84f,-21.95f,4.7f,4.02f,3.181f));
        yield return "see-ost-wand";
        RockWall(127,(48.85f,7.19f,5.1f,5.2f,3.33f),(43.48f,11.31f,3.84f,4.96f,4.114f),
            (51.07f,16.22f,4.31f,6.48f,8.751f),(42.376f,20.86f,6.52f,6.34f,6.314f));
        yield return "see-ost-wand";
        RockWall(119,(36.29f,-27.66f,5.55f,4.236f,4.139f),(28.418f,-33.16f,5.37f,4.511f,3.147f),
            (33.51f,-36.687f,5.8f,6.04f,6.291f),(20.58f,-38.9f,4.47f,5.153f,4.437f));
        yield return "see-ost-wand";
        var porcelain=Glaze();
        porcelain.SetShaderParameter("frost",.454f);
        foreach(var (x,z,scale,tilt,kit) in new[]{
            (43.21f,-17.713f,1.421f,-.41f,0),(46.223f,-12.59f,1.127f,.73f,1),
            (48.128f,-8.311f,1.231f,-.133f,2),(39.45f,-20.56f,.841f,-.611f,3),
            (46.411f,3.739f,1.497f,-.518f,0),(42.061f,7.721f,1.163f,-.091f,1),
            (37.864f,10.44f,.851f,.421f,3),(18.114f,-9.443f,1.549f,.373f,0),
            (17.281f,-4.812f,1.193f,.738f,3),(16.837f,-.332f,.961f,-1.28f,2),
            (21.643f,-18.54f,.723f,.147f,3),(35.278f,-24.29f,1.353f,-1.124f,2),
            (33.121f,-28.87f,.951f,.591f,1),(24.944f,15.828f,1.26f,-.54f,3)})
        {
            var piece=Carve(Lake.At(x,z),j=>j.GreatJar(kit),tilt,-2.36f,scale,porcelain);
            yield return "see-ost";
            piece.Rotation=P(R(-.32f,.11f),tilt,R(-.147f,.22f));
            var me=Lake.At(x,z);
            if(kit==0)Lens(me+new V(0,.68f),3.955f,1.8f,8.7f,tilt,-1,1);
        }
        Carve(Lake.At(43.83f,-1.53f),j=>j.PlateRack(),-.978f,.039f);
        yield return "see-ost";
        Carve(Lake.At(44.426f,-5.271f),j=>j.GreatJar(2),-.791f,.014f,.43f);
        yield return "see-ost";
        Carve(Lake.At(43.194f,-5.531f),j=>j.GreatJar(3),.544f,.014f,.22f);
        yield return "see-ost";
        Carve(Lake.At(43.623f,-4.47f),j=>j.GreatJar(1),.794f,.014f,.27f);
        yield return "see-ost";
        Carve(Lake.At(21.316f,-30.83f),j=>j.PlateRack(),.257f);
        yield return "see-ost";
        Carve(Lake.At(19.757f,-30.928f),j=>j.GreatJar(0),.284f,.018f,.58f);
        yield return "see-ost";
        Carve(Lake.At(18.381f,-30.327f),j=>j.GreatJar(2),.684f,.017f,.38f);
        yield return "see-ost";
        Carve(Lake.At(17.06f,-30.56f),j=>j.GreatJar(3),1.191f,.011f,.227f);
        yield return "see-ost";
        Carve(Lake.At(20.96f,6.37f),j=>j.GreatJar(3),-.372f,.017f,.51f);
        yield return "see-ost";
        Carve(Lake.At(19.644f,6.762f),j=>j.GreatJar(0),-1.42f,.017f,.32f);
        yield return "see-ost";
        Carve(Lake.At(14.53f,17.114f),j=>j.Railings(2,1.491f),.451f,-.169f);
        yield return "see-ost";
        Carve(Lake.At(30.363f,-24.08f),j=>j.Railings(3,1.762f),-1.169f,-.213f);
        yield return "see-ost";
        Carve(Lake.At(13.71f,-24.699f),j=>j.Railings(2,2.218f),.126f,-.238f);
        yield return "see-ost";
        Carve(Lake.At(23.857f,-19.818f),j=>j.FloodBricks(4),.563f,-.39f);
        yield return "see-ost";
        Carve(Lake.At(12.748f,6.93f),j=>j.FloodBricks(3),-.411f,-.26f);
        yield return "see-ost";
        Carve(Lake.At(31.763f,-21.077f),j=>j.HangingPlates(),1.196f,.034f);
        yield return "see-ost";
        Carve(Lake.At(24.817f,12.598f),j=>j.HangingPlates(),.097f,-.34f,.78f);
        yield return "see-ost";
    }
}
internal sealed partial class Joinery
{
    static readonly Color
        slipWhite=Paint("f5efdf",.965f),slipShadow=Paint("a6c4cf",.929f),
        seaBlue=Paint("305594",.927f),indigoPetal=Paint("453c7f",.946f);
    // A hollow turned vessel, with a different bite taken out of each rim.
    // The porcelain thickness is visible looking down into the broken bell.
    internal void GreatJar(int shape)
    {
        float[] y=[0,.443f,.561f,1.474f,2.871f,3.06f,3.211f,4.026f,4.931f,5.19f,5.423f,5.611f];
        float[] r=[1,1.213f,1.203f,1.587f,1.784f,1.799f,1.782f,1.617f,1.183f,1.194f,1.313f,1.367f];
        Color[] tint=[well,oldGold,slipShadow,slipWhite,cerulean,brass,seaBlue,slipWhite,seaBlue,oldGold,slipWhite];
        int n=24;
        float h=shape==1?.871f:shape==2?1.194f:shape==3?.76f:1;
        float w=shape==2?.774f:shape==3?.826f:1;
        Vector3 Radial(float v)=>P(Sin(v*Tau/n),0,Cos(v*Tau/n));
        Vector3 At(int step,int slice,float reduce=0)=>Radial(slice)*(r[step]*w-reduce)+Vector3.Up*(h*y[step]);
        int Last(int i)
        {
            float dir=Cos(Tau*(i-21-3*shape)/n);
            if(shape==0)return 11;
            if(dir<.06f)return 11;
            return (int)Math.Clamp(Round(10+2*Sin(5.41f*i)-4.5f*dir),4,11);
        }
        for(int i=0;i<n;i++)
        {
            var outwards=Radial(i+.5f);
            int top=Last(i),other=Last(i+1);
            for(int j=0;j<top;j++)
            {
                var a=At(j,i);var b=At(j,i+1);var c=At(j+1,i+1);var d=At(j+1,i);
                var ai=At(j,i,.131f);var bi=At(j,i+1,.131f);var ci=At(j+1,i+1,.131f);var di=At(j+1,i,.131f);
                g.Quad(a,b,c,d,Tint(tint[j],R(.949f,1.021f)),outwards);
                g.Quad(ai,bi,ci,di,Tint(slipShadow,.56f+.43f*j/11),-outwards);
                if(j>=other)g.Quad(b,c,ci,bi,oldGold,Radial(i+2)-outwards);
                if(j>=Last(i-1))g.Quad(a,d,di,ai,brass,Radial(i-1)-outwards);
                if(j==3 && i%3==0)
                {
                    float y0=(a.Y+d.Y)*.5f;
                    var m=outwards*(1.691f*w+.018f)+P(0,y0,0);
                    g.Box(m,P(.477f*h,.612f*h,.121f),seaBlue,(i+.5f)*Tau/n,PI*.25f);
                    Nail(m+outwards*.064f,.12f,opal);
                }
                if(j==7 && i%3==1)
                {
                    var q=outwards*(1.495f*w)+P(0,4.412f*h,0);
                    for(int k=0;k<4;k++)
                    {
                        var u=Radial(i+6.531f)*.224f;var near=q+outwards*.027f;
                        var s=near+u.Rotated(outwards,k*PI*.5f);
                        var v=Vector3.Up.Rotated(outwards,k*PI*.5f)*.078f;
                        g.Tri(near+v,s,near-v,k%2==0?cerulean:seaBlue,outwards);
                    }
                    Nail(q+outwards*.053f,.096f,brass);
                }
            }
            g.Quad(At(top,i),At(top,i+1),At(top,i+1,.131f),At(top,i,.131f),top==11?brass:chalkBlue,Vector3.Up);
        }
        Band(P(0,1.054f*h,0),1.277f*w,.122f,cerulean,18);
        for(int i=0;i<6;i++)
        {
            float a=Tau*i/6;
            var at=P(Sin(a)*1.61f*w,1.913f*h,Cos(a)*1.61f*w);
            var tilt=P(Sin(a+.81f),1,Cos(a+.81f)).Normalized();
            for(int j=0;j<4;j++)
            {
                var next=at+tilt*.219f+P(R(-.091f,.081f),.111f,R(-.11f,.27f));
                Line(at,next,.018f,brass,4);at=next;
            }
        }
    }
    void SuspendedPlate(Vector3 q,float size,float yaw)
    {
        var direction=P(Sin(yaw),.26f,Cos(yaw)).Normalized();
        var axis=direction*size;
        g.Pole(q-axis*.119f,q,size*.761f,size,seaBlue,16);
        g.Pole(q-axis*.01f,q+axis*.05f,size,size,brass,16);
        g.Pole(q+axis*.049f,q+axis*.062f,size*.917f,size*.916f,slipWhite,16);
        g.Pole(q+axis*.059f,q+axis*.077f,size*.732f,size*.76f,cerulean,16);
        g.Pole(q+axis*.073f,q+axis*.082f,size*.676f,size*.674f,slipWhite,16);
        g.Box(q+axis*.104f,P(.691f,.691f,.051f)*size,indigoPetal,yaw,.7854f,-.244f);
        Nail(q+axis*.173f,size*.148f,brass);
    }
    internal void PlateRack()
    {
        Box(0,.339f,0,3.811f,.651f,1.23f,tin);
        Box(0,.706f,0,3.939f,.177f,1.349f,cerulean);
        Box(0,.819f,0,3.836f,.134f,1.264f,brass);
        for(int i=0;i<5;i++)
        {
            float q=(i-2)*.684f;
            float radius=i==2?.763f:i%2==0?.453f:.31f;
            SuspendedPlate(P(q,.83f+radius,i%2==0?-.086f:.467f),radius,-.096f*i+.217f);
        }
        Tumble(P(-1.574f,.952f,.619f),5,.173f);
    }
    internal void HangingPlates()
    {
        Box(0,4.187f,0,5.973f,.211f,.26f,cerulean);
        Box(0,4.311f,0,6.119f,.081f,.343f,brass);
        for(int s=-1;s<=1;s+=2)
        {
            var q=P(2.777f*s,0,0);
            Band(q-Vector3.Up*2.7f,.191f,7.19f,well,8);
            Band(q+Vector3.Up*3.761f,.311f,.189f,brass,8);
            Nail(q+Vector3.Up*4.472f,.18f,dew);
        }
        for(int i=0;i<5;i++)
        {
            var q=P((i-2)*1.093f,2.29f+Cos(i*.961f)*.49f,0);
            WetChain(q,4.16f-q.Y,.061f);
            SuspendedPlate(q,i%2==1?.447f:.567f,.48f*Sin(i));
        }
    }
}
