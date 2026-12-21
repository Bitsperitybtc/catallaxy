using System;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;
internal sealed partial class Joinery
{
    static Color Feather(string s)=>Paint(s,.283f);
    internal void Drake(Node3D body,Node3D neck,ShaderMaterial surface,int family)
    {
        bool young=family!=0;
        var orange=Feather("f5a733");
        Color flax=young?Feather(family==2?"f7c351":"ffe184"):Feather("f7ead1"),
            russet=young?Feather("edaf39"):Feather("8e4534"),
            fold=young?Feather("dda049"):Feather("787274"),
            blue=young?Feather("ffeda2"):Feather("296f96"),
            ink=Feather(young?"592e26":"1f2636"),
            green=young?flax:Feather("145052");
        var breast=young?P(.241f,.202f,.316f):P(.25f,.203f,.393f);
        g.Ball(P(0,.122f,-.044f),breast,flax,12,8);
        g.Ball(P(0,.161f,.159f),P(.207f,.176f,.212f),russet,10,7);
        g.Ball(P(0,.225f,.183f),P(.143f,.166f,.147f),flax,10,5);
        var tail=P(0,.243f,-.416f);
        g.Pole(P(0,.111f,-.19f),tail,.156f,.076f,young?flax:ink,8);
        for(int s=-1;s<=1;s+=2)
        {
            // Coverts overlap the blue speculum. The tips curve up astern.
            var p=P(s*.166f,.161f,-.04f);
            g.Ball(p,P(.128f,.131f,.292f),fold,10,7);
            for(int j=0;j<4;j++)
            {
                var a=p+P(s*.067f,.116f-j*.032f,.048f-j*.081f);
                var b=a+P(-s*.047f,.012f,-.191f);
                g.Pole(a,b,.055f,.036f,new[]{flax,blue,flax,ink}[j],8);
            }
            var tip=tail+P(s*.067f,.063f,-.066f);
            g.Pole(tail,tip,.05f,.018f,young?flax:ink,6);
        }
        g.Build(body).MaterialOverride=surface;

        var head=new Geometry();
        var crown=P(0,young?.294f:.327f,.097f);
        float r=young?.197f:.174f;
        head.Pole(P(0,.023f,0),crown-P(0,.074f,0),.128f,.131f,green,10);
        head.Pole(P(0,.094f,.034f),P(0,.147f,.047f),.139f,.136f,flax,10);
        head.Ball(crown,P(r,r*1.058f,r),green,12,8);
        if(young)head.Ball(crown+P(0,.106f,-.034f),P(.137f,.106f,.151f),russet,9,6);
        else head.Ball(crown+P(0,.091f,-.02f),P(.134f,.106f,.165f),Feather("287961"),9,6);
        foreach(int s in new[]{-1,1})
        {
            var eye=crown+P(s*r*.876f,.024f,r*.48f);
            if(young)
            {
                var mark=eye+P(s*.019f,0,-.214f);
                head.Pole(eye,mark,.051f,.027f,russet,5);
            }
            float radius=young?.045f:.032f;
            head.Ball(eye,Vector3.One*radius,ink,8,4);
            head.Ball(eye+P(s,.76f,.58f)*radius*.686f,Vector3.One*radius*.416f,silk,5,4);
        }
        var beak=crown+P(0,-.042f,r*1.227f);
        head.Ball(beak,P(.099f,.053f,.137f),orange,10,6);
        head.Ball(beak-P(0,.039f,0),P(.086f,.019f,.118f),Feather("b85623"),9,5);
        head.Ball(beak+P(0,0,.126f),P(.036f,.029f,.022f),walnut,6,4);
        head.Build(neck).MaterialOverride=surface;
    }
}
