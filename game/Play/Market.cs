using System;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    static readonly V Orchard=new(-18.38f,-3.69f),Posies=new(9.43f,6.99f);
    const float OrchardYaw=.214f,PosiesYaw=-.278f;
    readonly ShaderMaterial[] cloth=new ShaderMaterial[2];
    void Market()
    {
        for(int i=0;i<2;i++)
        {
            bool orchard=i==0;
            var carpenter=new Joinery(orchard?House.Inn:House.Herbalist);
            var shop=carpenter.Booth(world,orchard);
            shop.Rotation=P(0,orchard?OrchardYaw:PosiesYaw,0);
            V centre=orchard?Orchard:Posies;
            cloth[i]=Dress(shop,centre,false,.163f);
            faces.Add(new(cloth[i],centre,.721f));
        }
    }

    void Canopies(V viewer,int time)
    {
        if(Abs(viewer.X)>66 || Abs(viewer.Y)>69)return;
        foreach(var (where,ink) in colours)
            if(V.DistanceSquared(where,viewer)<44*44)ink.SetShaderParameter("breeze",world.Config.Reduced?0f:time/60f+3);
        if(world.Config.Reduced || Abs(viewer.X)>53 || Abs(viewer.Y)>32)return;
        float age=time/60f;
        for(int i=0;i<2;i++)cloth[i].SetShaderParameter("breeze",age+3*i);
    }
}

internal sealed partial class Joinery
{
    static readonly Color coal=Paint("2d2233",.721f),russet=Paint("9d3e2e",.765f),weave=Paint("c8945f",.742f);
    internal MeshInstance3D Booth(Node3D owner,bool orchard)
    {
        // The narrow end posts leave a window under a sagging piece of canvas.
        foreach(int s in new[]{-1,1})
        {
            float x=s*1.632f;
            Box(x,1.311f,-.176f,.14f,2.669f,.155f,walnut);
            Box(x,.232f,-.176f,.291f,.432f,.284f,slate);
            Box(x,.445f,-.176f,.238f,.089f,.206f,oak);
            foreach(float y in new[]{1.14f,2.166f,2.812f})
            {
                Box(x,y,-.176f,.206f,.124f,.206f,shaft);
                Box(x,y+.019f,-.176f,.218f,.042f,.219f,brass);
            }
            var back=P(1.634f*s,2.318f,-1.082f);
            var eave=P(x,2.327f,.348f);
            Beam(eave,back,.101f,walnut);
            Beam(eave,back+P(0,-.619f,.919f),.067f,oak);
            var top=P(x,2.923f,-.351f);
            Beam(top,back,.127f,shaft);
            Beam(top,eave,.113f,cedar);
            Beam(top,top+P(0,.274f,0),.097f,walnut);
            Nail(top+P(0,.293f,0),.097f,brass);
            Nail(back,.106f,cedar);
            var point=eave+P(s*.204f,.021f,0);
            Line(eave,point,.056f,shaft);
            LightBox(point-P(0,.324f,0),.87f);
            // Lower shelves, small linen bags, and bands behind the counter.
            Box(1.521f*s,.65f,-.419f,.156f,1.26f,.164f,shaft);
            Box(1.482f*s,.575f,.821f,.138f,1.153f,.169f,walnut);
            Box(1.477f*s,.156f,.848f,.188f,.153f,.217f,slate);
            Nail(P(1.481f*s,.902f,.927f),.052f);
            Nail(P(1.481f*s,.22f,.944f),.042f);
            Tumble(P(x,2.261f,.296f),s==1?4:6,.041f*s);
        }
        Box(0,2.919f,-.324f,3.951f,.122f,.111f,shaft);
        Box(0,2.121f,.232f,3.714f,.099f,.119f,walnut);
        Box(0,1.169f,-.489f,3.206f,.837f,.088f,shaft);
        Box(0,1.145f,-.415f,3.037f,.572f,.048f,crest);
        Box(0,1.354f,-.249f,3.196f,.077f,.456f,cedar);
        Box(0,1.413f,-.016f,3.141f,.057f,.033f,pine);
        Box(0,.531f,.243f,3.014f,.78f,1.106f,umber);
        for(int i=-7;i<=7;i++)
        {
            var c=Tint(shaft,R(.953f,1.255f));
            Box(i*.193f,.523f,.819f,.176f,.772f,.085f,c);
            Box(i*.193f+.057f,.526f,.877f,.01f,.751f,.025f,Tint(c,1.453f));
        }
        Box(0,.206f,.882f,3.139f,.111f,.086f,cedar);
        Box(0,.846f,.874f,3.147f,.112f,.086f,walnut);
        for(int i=0;i<4;i++)Box(0,.939f,.094f+i*.251f,3.35f,.131f,.245f,Tint(oak,R(.87f,1.086f)));
        Box(0,.957f,.993f,3.48f,.147f,.088f,shaft);
        Box(0,1.023f,.991f,3.49f,.048f,.104f,pine);
        for(int s=-1;s<=1;s+=2)
        {
            Box(s*1.131f,.771f,.973f,.377f,.503f,.061f,crest);
            Box(s*1.131f,.573f,1.006f,.382f,.037f,.014f,brass);
            Box(s*1.131f,.733f,1.014f,.166f,.166f,.018f,silk,.785f);
        }
        Awning(orchard);
        if(orchard)FruitCart();else Flowers();
        return g.Build(owner);
    }
    void Awning(bool orchard)
    {
        int count=orchard?11:9;
        float step=3.786f/count;
        Vector3 Canvas(float stripe,float v)
        {
            float x=stripe*step-1.893f;
            float crest=.067f*x*x-.073f;
            float r=v<0?-.92f*v:v;
            float sag=crest-.123f*Sin(r*PI)+.028f*Cos((stripe+.5f)*Tau)-.039f*r;
            float y=2.931f-.607f*r+sag;
            return P(x,y,-.366f+v*(v<0?.735f:.842f));
        }
        for(int i=0;i<count;i++)
        {
            var dye=orchard?Paint("af3636",.274f):Paint("228889",.276f);
            var cream=orchard?Paint("ffe1ad",.26f):Paint("ece1c7",.26f);
            var c=i%2==0?dye:cream;
            for(int part=0;part<3;part++)
            {
                float a=i+part/3f,b=i+(part+1)/3f;
                for(int j=-4;j<5;j++)
                {
                    float v=j<0?j*.25f:j*.2f;
                    float end=v+(j<0?.25f:.2f);
                    var left=Canvas(a,v);var right=Canvas(b,v);
                    var far=Canvas(a,end);var near=Canvas(b,end);
                    var tint=Tint(c,.97f+.066f*Sin((j+.31f)*1.2f)+part*.05f);
                    g.Quad(left,right,near,far,tint,Vector3.Up);
                    g.Quad(left,right,near,far,Tint(c,.571f),Vector3.Down);
                    if(part==0)Line(left,far,.011f,Mark(Tint(c,.635f),.26f),3);
                }
            }
            // The embroidered, scalloped edge flutters. Each upper vertex
            // stays fixed to the rod, and only the lower hem moves.
            Vector3 Hem(float t,float v)
            {
                Vector3 p=Canvas(i+t,1);
                float y=.146f+.104f*Sin(t*PI);
                return p+P(.025f*v,-v*y,.039f*v+.013f*Cos(t*Tau)*v);
            }
            for(int j=0;j<6;j++)
            {
                float a=j/6f,b=(j+1)/6f;
                var left=Hem(a,0);var right=Hem(b,0);
                var edge=Hem(a,1);var end=Hem(b,1);
                var outward=Vector3.Back;
                g.Quad(left,right,end,edge,Mark(Tint(c,.881f+.128f*Sin(j*.78f)),.174f),outward);
                g.Quad(edge,end,end-P(0,.032f,0),edge-P(0,.032f,0),Mark(Tint(straw,.91f),.174f),outward);
            }
        }
        foreach(int s in new[]{-1,1})
        {
            var p=Canvas(s==1?count:0,1);
            Nail(p,.077f);
            Line(p,p-P(0,.513f,0),.018f,silk);
            g.Pole(p-P(0,.456f,0),p-P(0,.681f,0),.03f,.084f,crest,6);
            Nail(p-P(0,.462f,0),.051f);
        }
    }
}
