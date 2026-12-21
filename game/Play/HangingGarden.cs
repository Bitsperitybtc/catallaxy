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
    readonly record struct Pond(V At,float X,float Z,float Height,float Angle,int Bells);
    readonly List<Pond> ponds=[];
    IEnumerable<string> Overhead()
    {
        var film=Brush("hanging");
        var mesh=new PlaneMesh{Size=new(2,2),SubdivideWidth=27,SubdivideDepth=26};
        var fringe=Glaze();
        var poolArt=new Joinery(House.Gauges);
        void Patch(float x,float z,float w,float d,float h,float angle,int bells)
        {
            var ctr=Lake.At(x,z);
            var pond=new Pond(ctr,w,d,h,angle,bells);
            ponds.Add(pond);
            var face=new MeshInstance3D{Mesh=mesh,MaterialOverride=film,Position=Plumb(ctr,h),
                Scale=P(w,1,d),Rotation=P(0,angle,0),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            Root.AddChild(face);
            if(bells<1)return;
            Carve(ctr,b=>
            {
                b.RockTrain(ponds.Count*7);
                b.ReachingRoots(w,d,bells);
            },angle,h,1,fringe);
        }
        Patch(-4.42f,64.57f,8.75f,5.56f,7.55f,.29f,3);yield return "see-wurzeln";
        Patch(5.93f,58.4f,6.32f,5.47f,5.36f,-.2f,4);yield return "see-wurzeln";
        Patch(-9.27f,51.61f,8.76f,8.19f,6.63f,-.08f,5);yield return "see-wurzeln";
        Patch(1.34f,42.54f,12.9f,8.65f,7.27f,-.14f,5);yield return "see-wurzeln";
        Patch(14.86f,45.21f,8.59f,6.92f,6.31f,-.6f,6);yield return "see-wurzeln";
        Patch(7.86f,27.28f,9.78f,5.91f,5.06f,-.013f,3);yield return "see-wurzeln";
        Patch(-12.29f,36.98f,11.38f,8.12f,6.92f,.59f,11);yield return "see-wurzeln";
        Patch(-24.44f,49.3f,8.31f,8.16f,5.76f,-.26f,5);yield return "see-wurzeln";
        Patch(-36.42f,38.17f,8.76f,7.23f,7.66f,-.21f,7);yield return "see-wurzeln";
        Patch(-29.5f,43.04f,6.42f,4.52f,7.7f,.774f,5);yield return "see-wurzeln";
        Patch(24.77f,32.35f,11.69f,8.66f,7.13f,-.61f,8);yield return "see-wurzeln";
        Patch(14.41f,17.716f,6.0f,9.33f,5.45f,.34f,5);yield return "see-wurzeln";
        Patch(-9.6f,15.77f,11.93f,7.59f,6.62f,-.31f,7);yield return "see-wurzeln";
        Patch(-.45f,4.41f,10.45f,9.25f,8.93f,.42f,1);yield return "see-wurzeln";
        Patch(-26.18f,13.43f,9.56f,8.1f,6.45f,.43f,6);yield return "see-wurzeln";
        Patch(-46.2f,.81f,8.71f,6.42f,6.43f,-.38f,3);yield return "see-wurzeln";
        Patch(36.53f,10.32f,9.33f,7.29f,7.94f,-.76f,3);yield return "see-wurzeln";
        Patch(23.41f,-16.78f,12.18f,6.59f,5.19f,-.22f,2);yield return "see-wurzeln";
        Patch(-28.36f,-18.54f,11.87f,7.73f,6.94f,-.24f,6);yield return "see-wurzeln";
        Patch(.43f,-21.59f,10.2f,7.82f,5.84f,.47f,3);yield return "see-wurzeln";
        Patch(12.69f,-34.06f,9.41f,9.45f,8.72f,-.31f,2);yield return "see-wurzeln";
        Patch(-11.09f,-38.7f,8.86f,9.46f,7.15f,-.01f,4);yield return "see-wurzeln";
        Patch(0,-62.12f,23.92f,19.86f,9.47f,0,0);yield return "see-wurzeln";
        Patch(-13.67f,-81.9f,10.91f,10.42f,7.01f,-.51f,5);yield return "see-wurzeln";
        Patch(17.64f,-78.9f,10.17f,8.39f,7.72f,.04f,4);yield return "see-wurzeln";
        Patch(.31f,-89.21f,10.62f,4.68f,6.62f,.34f,4);yield return "see-wurzeln";
        foreach(var p in Lake.Piers)
        {
            if(p.At.Y<Lake.Sill.Y || p.At.Y>Lake.Porch.Y)continue;
            if(Abs(p.At.X)>11)continue;
            var k=Plumb(p.At);
            if(k.Z>38 && k.Z<45)
            {
                for(int s=-1;s<=1;s+=2)
                    poolArt.WetChain(k+P(.284f*s,3.772f,.261f*s),3.12f,.079f);
            }
        }
        poolArt.Place(Root).MaterialOverride=stone;
        BeginFish();yield return "see-fische";
        Curtains();yield return "see-vorhang";
    }
    partial void BeginFish();
    partial void Curtains();
}

internal sealed partial class Joinery
{
    static readonly Color greenSlip=Paint("2b8a83",.263f),mistTip=Paint("9ae498",.312f),
        pollen=Paint("ffe779",.063f),pondBlue=Paint("3184b2",.281f),bellroot=Paint("957151",.638f),
        pinkBud=Paint("f18794",.274f),nightBud=Paint("724d86",.278f);
    internal void WetChain(Vector3 bottom,float length,float w)
    {
        int n=(int)Max(2,Round(length/(w*2.35f)));
        for(int i=0;i<n;i++)
        {
            var q=bottom+Vector3.Up*((i+.5f)*length/n);
            float a=PI*.5f*i+.67f;
            var v=P(Cos(a),0,Sin(a))*w;
            var t=Vector3.Up*length/n*.776f;
            Vector3 At(float phase)=>q+Cos(phase)*t+Sin(phase)*v;
            for(int j=0;j<6;j++)Line(At(Tau*j/6),At(Tau*(j+1)/6),w*.308f,i%2==0?oldGold:brass,4);
        }
    }

    // Long filaments grow towards the floor. The hanging blossoms curl
    // outwards at the mouth, with the largest petals facing the camera.
    internal void ReachingRoots(float w,float d,int count)
    {
        for(int i=0;i<count;i++)
        {
            float a=Tau*(i+R(-.27f,.291f))/count,r=R(.45f,.739f);
            var t=P(w*Cos(a)*r,-.07f,d*Sin(a)*r);
            float power=R(.62f,1.17f);
            var tip=t;
            int links=dice.Next(6,15);
            for(int j=-1;j<3;j++)
            {
                var old=t+P(.162f*j,0,.076f*j);
                int n=j==0?links:dice.Next(3,links+2);
                for(int k=0;k<n;k++)
                {
                    float f=(k+1)/(float)n;
                    var m=old+P(.177f*Cos(a+k*1.17f+j),-.306f,.136f*Sin(a*3.1f+k*.85f))*power;
                    g.Pole(old,m,power*(j==0?.073f:.033f)*(1.02f-.36f*f),power*(j==0?.056f:.027f),j==0?bellroot:rind,5);
                    float sign=k%2==0?1:-1;
                    if(j==0 || k%2==0)
                        Leaf(old,old+P(R(.11f,.41f)*sign,R(-.467f,-.06f),R(.06f,.261f))*power,.141f*power,
                            k==0?greenSlip:k%3==0?mistTip:verdigris);
                    old=m;
                }
                if(j==0)tip=old;
                else if(j==1)Nail(old,power*.071f,dew);
            }
            if(i%3==1)
            {
                Nail(tip,.116f*power,opal);continue;
            }
            WaterLily(tip,power*(i%3==0?1.31f:.769f),i%4,true);
        }
    }
    internal void WaterLily(Vector3 q,float size,int colour,bool down)
    {
        float s=down?-1:1;
        var shade=colour switch{0=>pinkBud,1=>pondBlue,2=>nightBud,_=>waterglass};
        var highlight=colour is 1 or 3?opal:floss;
        for(int layer=0;layer<2;layer++)
        {
            int m=layer==0?9:6;
            for(int i=0;i<m;i++)
            {
                float a=Tau*(i+.33f*layer)/m;
                var dir=P(Sin(a),0,Cos(a));var side=P(Cos(a),0,-Sin(a));
                var neck=q+size*(dir*.063f+P(0,layer*.097f*s,0));
                var mid=neck+(dir*(layer==0?.329f:.184f)+P(0,.176f*s,0))*size;
                var tip=neck+(dir*(layer==0?.695f:.291f)+P(0,(layer==0?.409f:.537f)*s,0))*size;
                var ridge=mid+P(0,-.093f*s,0)*size;
                var wing=side*(layer==0?.146f:.108f)*size;
                var bloom=layer==0?Tint(shade,R(.87f,1.23f)):colour==1?waterglass:cream;
                var up=Vector3.Up;
                g.Tri(neck,mid-wing,ridge,bloom,up);g.Tri(neck,ridge,mid+wing,Tint(bloom,.81f),up);
                g.Tri(tip,mid-wing,ridge,highlight,up);g.Tri(tip,ridge,mid+wing,Tint(highlight,.82f),up);
                if(down && i%3==0 && layer==0)
                {
                    var tug=tip-Vector3.Up*size*R(.144f,.521f);
                    Line(tip,tug,.017f*size,straw,4);Nail(tug,.043f*size,opal);
                }
            }
        }
        var heart=q+Vector3.Up*(s*size*.413f);
        g.Ball(heart,P(.167f,.253f,.167f)*size,pollen,7,5);
        for(int i=0;i<5;i++)
        {
            var t=heart+P(Sin(i*1.2566f)*.146f,.271f*s,Cos(i*1.2566f)*.146f)*size;
            Line(heart,t,size*.018f,brass,4);Nail(t,size*.039f,innerFire);
        }
    }
}
