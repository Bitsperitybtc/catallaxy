using System;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;

internal sealed partial class Joinery
{
    // Round wall towers with a corbelled lookout, an oriel light and a
    // copper finial. Gate lookouts carry a different crest on each road.
    static Color Accent(Ward w)=>w switch
    {
        Ward.Orchard=>Paint("bb3933",.17f),Ward.Source=>Paint("266fa0",.17f),
        Ward.Reeds=>Paint("bd612f",.17f),Ward.Ferns=>Paint("2b7c58",.17f),_=>wardcrest
    };
    internal void Flanker(int order,bool gate,Ward ward)
    {
        var up=Vector3.Up;
        var flag=Accent(ward);
        float h=gate?4.18f:2.86f;
        const int n=12;
        float radius=gate?1.314f:1.324f;
        Vector3 Rim(float i,float v,float size)=>P(Sin(i*Tau/n)*size,v,Cos(i*Tau/n)*size);
        Band(P(0,-.116f,0),1.481f,.483f,slate,n);
        Band(up*.34f,1.435f,.14f,brick,n);
        Band(up*.437f,1.384f,.18f,lintel,n);
        Band(up*.541f,radius-.043f,h-.542f,grout,n);
        int rings=gate?10:7;
        for(int level=0;level<rings;level++)
        {
            float y=.606f+level*(h-.604f)/rings;
            float top=y+(h-.604f)/rings-.017f;
            for(int j=0;j<n;j++)
            {
                float t=j+((level&1)*.5f);
                float r=radius+R(-.006f,.029f);
                var a=Rim(t,y,r);var b=Rim(t+.978f,y,r);
                var c=Rim(t+.978f,top,r);var d=Rim(t,top,r);
                var tint=Tint(level<=1?oldwall:level==2?sandrock:j%4==0?shell:quartz,R(.816f,1.09f));
                var normal=Rim(t+.53f,0,1);
                g.Quad(a,b,c,d,tint,normal);
                g.Quad(d,c,c-normal*.128f,d-normal*.128f,lintel,up);
                g.Quad(b,c,c-normal*.128f,b-normal*.128f,oldwall,(b-a).Normalized());
            }
        }
        Band(up*(h-.48f),1.379f,.106f,oldwall,n);
        Band(up*(h-.36f),1.476f,.121f,lintel,n);
        Band(up*(h-.197f),1.559f,.186f,walnut,n);
        Band(up*(h-.115f),1.642f,.086f,oak,n);
        Band(up*h,1.428f,.984f,plaster,12);
        Band(up*(h+.918f),1.556f,.119f,shaft,12);
        for(int i=0;i<12;i++)
        {
            float a=Tau*i/n;
            var outside=Rim(i,0,1);
            var p=outside*1.529f+up*h;
            var q=outside*1.274f+up*(h-.897f);
            Beam(p-up*.11f,q,.122f,shaft);
            var sill=Rim(i+.5f,h+.116f,1.406f);
            var dx=(Rim(i+1,0,1)-Rim(i,0,1)).Normalized();
            float normalAngle=a+PI/n;
            g.Box(sill+up*.372f,P(.526f,.779f,.117f),umber,normalAngle);
            g.Box(sill+up*.372f+outside*.055f,P(.382f,.628f,.078f),i%4==0?honey:lamp,normalAngle);
            g.Box(sill+up*.434f+outside*.117f,P(.429f,.05f,.044f),walnut,normalAngle);
            g.Box(sill+up*.406f+outside*.117f,P(.049f,.759f,.084f),shaft,normalAngle);
            Beam(p,p+up*.991f,.125f,cedar);
            if(i%2==0)
            {
                g.Box(outside*1.371f+up*(h-1.566f),P(.365f,.885f,.075f),sandrock,a);
                g.Box(outside*1.426f+up*(h-1.566f),P(.151f,.734f,.045f),umber,a);
                g.Box(outside*1.435f+up*(h-1.401f),P(.289f,.122f,.045f),walnut,a);
            }
            if(i%4==1)
            {
                var clip=p+up*.018f;
                Line(clip-dx*.153f,clip+dx*.153f,.061f,brass);
            }
        }
        var cone=gate?Tint(roof,1.047f):blueTile;
        float rise=gate?(ward==Ward.Source?2.793f:2.389f):1.763f;
        Steeple(up*(h+1.084f),1.842f,rise,cone,12);
        float peak=h+rise+1.09f;
        if(!gate)
        {
            Tumble(P(.44f,h+.054f,1.56f),7,.034f);
            Tumble(P(.611f,h+.027f,1.54f),10,-.042f);
            return;
        }

        // Guidon embroidered with the two edges of the wind rose.
        Line(up*peak,up*(peak+1.92f),.044f,brass,7);
        Nail(up*(peak+1.992f),.126f,straw);
        Vector3 Flag(float t,float v)=>P(1.97f*t,peak+1.76f-.19f*Sin(t*PI)-(.82f-.39f*t)*v,
            .174f*Sin(t*Tau+.61f*v));
        for(int i=0;i<11;i++)
        {
            var a=i/11f;var b=(i+1)/11f;
            var q=Tint(flag,1.01f+.15f*Sin(a*Tau));
            g.Quad(Flag(a,0),Flag(b,0),Flag(b,1),Flag(a,1),q,Vector3.Back);
            g.Quad(Flag(a,0),Flag(b,0),Flag(b,1),Flag(a,1),q,Vector3.Forward);
            foreach(float edge in new[]{.078f,.922f})
                g.Quad(Flag(a,edge-.029f)+P(0,0,.013f),Flag(b,edge-.029f)+P(0,0,.013f),
                    Flag(b,edge+.029f)+P(0,0,.013f),Flag(a,edge+.029f)+P(0,0,.013f),
                    Mark(straw,.176f),Vector3.Back);
        }
        Banner(P(0,h-.162f,1.704f),ward,2.44f);
        Tumble(P(-.84f,h+.052f,1.293f),11,-.022f);
        Tumble(P(.947f,h+.051f,1.281f),7,.016f);
        Lantern(P(.817f,1.149f,1.142f),.874f,oldwall);
    }
    void Banner(Vector3 p,Ward ward,float h)
    {
        Color cloth=Mark(Accent(ward),.266f);
        g.Box(p,P(1.34f,.086f,.078f),walnut);
        Nail(p+P(.649f,0,0),.087f);Nail(p+P(-.649f,0,0),.087f);
        for(int i=0;i<8;i++)
        {
            float x=(i-4)*.132f,r=x+.132f;
            Vector3 Fall(float t)=>p+P(t,-h+.61f*Abs(t),.037f+.044f*Sin(t*12));
            g.Quad(p+P(x,0,0),p+P(r,0,0),Fall(r),Fall(x),Tint(i==0||i==7?brass:cloth,1+.12f*Sin(i*1.6f)),Vector3.Back);
            Line(Fall(x),Fall(r),.033f,silk);
        }
        GateMark(p+P(0,-h*.471f,.123f),ward,1);
    }
    void GateMark(Vector3 place,Ward ward,float s)
    {
        Vector3 A(float x,float y,float z=0)=>place+s*P(x,y,z);
        void Stroke(float x,float y,float u,float v,float width=.042f)=>Line(A(x,y),A(u,v),width*s,silk,5);
        switch(ward)
        {
            case Ward.Source:
                g.Tri(A(0,.462f),A(-.22f,-.15f),A(.235f,-.15f),straw,Vector3.Back);
                g.Tri(A(0,-.394f),A(-.22f,-.15f),A(.235f,-.15f),silk,Vector3.Back);
                Stroke(.03f,.25f,.148f,-.114f,.02f);
                break;
            case Ward.Orchard:
                foreach(int dir in new[]{-1,1})
                    g.Ball(A(.098f*dir,-.1f),P(.203f,.285f,.042f)*s,silk,9,5);
                Stroke(-.021f,.1f,.14f,.38f,.031f);
                g.Tri(A(.066f,.25f),A(-.256f,.39f),A(-.19f,.203f),straw,Vector3.Back);break;
            case Ward.Reeds:
                Stroke(.013f,-.08f,.013f,.372f,.034f);
                g.Tri(A(.053f,.318f),A(.271f,-.049f),A(.068f,-.115f),silk,Vector3.Back);
                g.Tri(A(-.042f,.236f),A(-.267f,-.049f),A(-.042f,-.105f),straw,Vector3.Back);
                Stroke(-.284f,-.193f,0,-.31f);Stroke(0,-.31f,.299f,-.193f);break;
            default:
                Stroke(-.19f,-.399f,.149f,.39f,.033f);
                for(int i=-2;i<=2;i++)
                {
                    float x=.058f*i,y=.143f*i;
                    Stroke(x,y,x-.175f,y+.088f,.037f);Stroke(x,y,x+.156f,y+.054f,.044f);
                }
                break;
        }
    }
    internal void RouteTile(System.Numerics.Vector2 at,Entrance gate,float size)
    {
        var p=P(at.X,-at.Y,0);
        var outward=P(gate.Outward.X,-gate.Outward.Y,0);
        var side=P(-outward.Y,outward.X,0);
        Vector3 Tip(float i,float r,float y)=>p+size*r*(outward*Cos(i*PI/8)+side*Sin(i*PI/8))+P(0,0,y);
        for(int i=0;i<16;i++)
        {
            var hue=i%4==0?straw:Tint(lintel,R(.766f,1.173f));
            g.Quad(Tip(i,.608f,.016f),Tip(i+.96f,.608f,.016f),Tip(i+.96f,.718f,.015f),Tip(i,.718f,.015f),hue,Vector3.Back);
        }
        Line(p+P(0,0,-.038f),p+P(0,0,.0122f),size*.736f,ash,16);
        Line(p+P(0,0,.013f),p+P(0,0,.019f),size*.605f,brass,16);
        Line(p+P(0,0,.02f),p+P(0,0,.026f),size*.553f,Mark(Accent(gate.Ward),.238f),16);
        g.Quad(Tip(0,1.14f,.017f),Tip(1,.795f,.017f),Tip(0,.866f,.017f),Tip(-1,.795f,.017f),straw,Vector3.Back);
        GateMark(p+P(0,0,.053f),gate.Ward,size*1.013f);
    }
    internal void CityArch(float span,Ward ward)
    {
        float width=span+.139f;
        const int stones=23;
        const float h=4.416f;
        Vector3 Gate(int i,float band,float z)
        {
            float t=PI*i/stones;
            return P((width+band)*Cos(t),2.174f+Sin(t)*(1.319f+band),z);
        }
        // Split each voussoir at the inner and outer bands. The soffit
        // is hollow and casts the same arch onto the road from either side.
        for(int i=0;i<stones;i++)
        {
            for(int j=0;j<4;j++)
            {
                float a=j switch{0=>0,1=>.097f,2=>.511f,_=>.616f};
                float b=j switch{0=>.097f,1=>.511f,2=>.616f,_=>.729f};
                var c=j==1?Tint(i==11?shell:quartz,R(.81f,1.103f)):j==0?slate:j==2?lintel:brick;
                float z=(j==0?.919f:j==1?.903f:j==2?.95f:.818f)+(i==11?.073f:0);
                var l=Gate(i,a,z);var r=Gate(i+1,a,z);
                var left=Gate(i,b,z);var right=Gate(i+1,b,z);
                var back=P(0,0,-2*z);
                g.Quad(l,r,right,left,c,Vector3.Back);
                g.Quad(l+back,r+back,right+back,left+back,c,Vector3.Forward);
                g.Quad(l,l+back,r+back,r,j==0?brick:oldwall,Vector3.Down);
                g.Quad(left,left+back,right+back,right,sandrock,Vector3.Up);
                if(j!=3)continue;
                float top=Min(left.Y,right.Y);
                float hor=(left.X+right.X)/2;
                Box(hor,(h+top)*.5f,0,Abs(left.X-right.X)+.018f,h-top,1.347f,Tint(oldwall,R(.924f,1.184f)));
            }
        }
        for(int sign=-1;sign<2;sign+=2)
        {
            float x=(span+.431f)*sign;
            Box(x,1.17f,0,.81f,2.38f,1.68f,sandrock);
            Box(x,.32f,0,.857f,.633f,1.825f,oldwall);
            for(int side=-1;side<=1;side+=2)
            {
                var post=P(x,0,side*.886f);
                g.Pole(post,post+P(0,2.19f,0),.296f,.212f,quartz,10);
                foreach(float level in new[]{.5f,.69f,1.928f,2.081f})
                    Band(post+P(0,level,0),.339f,.139f,level>.65f?slate:brick);
                var sill=post+P(0,2.209f,0);
                g.Box(sill,P(.843f,.186f,.901f),lintel);
                Lantern(sill+P(0,.1f,.344f*side),1.328f,blueTile);
                Beam(post+P(0,2.511f,0),post+P(0,4.562f,0),.138f,shaft);
                Beam(post+P(0,3.346f,0),post+P(-.779f*sign,4.344f,0),.124f,oak);
            }
            Box(0,4.275f,sign*.91f,span*2+.892f,.188f,.227f,walnut);
            Box(0,4.364f,sign*1.065f,span*2+.905f,.061f,.081f,brass);
            Box(0,4.451f,sign*.928f,span*2+1.24f,.121f,.393f,cedar);
            for(int i=-4;i<=4;i++)Box(i*.624f,4.388f,sign*1.045f,.141f,.247f,.351f,walnut);
        }
        Box(0,h,0,span*2+1.52f,.16f,2.27f,walnut);
        Gable(P(0,4.571f,0),1.533f,span+.812f,1.106f,roof,PI*.5f,false,1.26f);
        Box(0,h+.222f,0,span*2+.64f,.376f,1.356f,cedar);
        var seal=P(0,4.258f,1.477f);
        Line(seal-P(0,0,.136f),seal,.791f,walnut,8);
        Line(seal,seal+P(0,0,.127f),.71f,brass,8);
        Line(seal+P(0,0,.119f),seal+P(0,0,.196f),.608f,crest,8);
        GateMark(seal+P(0,0,.209f),ward,1.277f);
        for(int s=-1;s<2;s+=2)
        {
            var q=seal+P(s*.88f,.247f,-.081f);
            Nail(q,.116f,straw);
            Tumble(q,5,s*.06f);
            Pennant(P(s*2.174f,4.342f,1.186f),.517f,1.309f);
        }
    }
}
