using System;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;
internal sealed partial class Joinery
{
    void BuildHouse()
    {
        const float h=2.32f,z=1.681f,w=2.031f;
        bool hall=kind==House.Guild,mill=kind==House.Mill,front=kind is not (House.Inn or House.Herbalist);
        Foundation(w,z,h);
        Box(0,2.25f,0,4.27f,.198f,3.54f,walnut);
        if(front)
        {
            float rise=kind switch
            {
                House.Guild=>2.49f,House.Mill=>2.272f,House.Gauges=>2.389f,House.Lodge=>2.797f,
                House.Kiln=>1.814f,House.Boats=>1.487f,_=>2.041f
            };
            Gable(P(0,h,0),2.581f,2.074f,rise,roof);
            Frame(h,rise,1.725f);
            if(hall)
            {
                ClockTower();
                GuildColours();
                Pennant(P(-1.886f,3.048f,1.777f),.49f,1.656f);
                Pennant(P(1.886f,3.048f,1.777f),.49f,1.656f);
            }
            else
            {
                if(kind is House.Mill or House.Lodge)Chimney(mill?-1.38f:1.26f,-.41f,2.571f,mill?13:12);
                if(kind is House.Mill or House.Gauges)Dormer(P(mill?1.67f:-1.675f,2.731f,.397f),mill?1:-1);
                Window(P(0,2.896f,1.744f),.788f,.721f,true,false);
                Box(0,2.447f,1.913f,1.136f,.138f,.467f,shaft);
                if(mill)
                {
                    Hoist();
                    // The running axle meets the east wall.
                    Box(w,1.043f,1.05f,.283f,2.13f,.241f,walnut);
                }
                else if(kind==House.Lodge)WindowBox(P(0,2.482f,2.058f),1.18f);
            }
        }
        else
        {
            // A long ridge at right angles to the street and a projecting
            // bay break the roof line of the south bank.
            Gable(P(0,h,0),2.157f,2.39f,2.088f,roof,PI*.5f,true,1.195f);
            float dx=kind==House.Inn?.483f:-.346f;
            Box(dx,2.634f,1.532f,1.961f,.832f,1.04f,chalk);
            Gable(P(dx,2.954f,1.692f),1.295f,.79f,1.163f,roof,0,true,1.248f);
            foreach(int s in new[]{-1,1})Box(dx+s*.93f,2.688f,2.054f,.106f,.76f,.123f,shaft);
            Box(dx,2.953f,2.04f,2.094f,.148f,.179f,walnut);
            Window(P(dx,2.79f,2.096f),1.156f,.742f,false,false);
            WindowBox(P(dx,2.431f,2.273f),1.49f);
            RoofWheel(P(dx,3.533f,2.162f),.21f);
            if(kind==House.Inn)
            {
                Chimney(1.55f,-.768f,2.62f,13);
                Tower(P(-1.75f,1.512f,.017f),.776f,2.451f,1.513f);
            }
            else
            {
                Tower(P(1.38f,2.722f,.155f),.799f,1.551f,1.856f);
                Chimney(-1.73f,-.765f,2.68f,11);
                GreenRoof();
            }
        }
        Door(0,z,hall?1.249f:1.055f,hall);
        foreach(int s in new[]{-1,1})
        {
            float dx=s*1.338f;
            Box(s*.794f,1.29f,z+.023f,.098f,1.718f,.133f,shaft);
            Box(s*1.902f,1.321f,z+.035f,.1f,1.74f,.154f,shaft);
            Window(P(dx,1.292f,z+.052f),hall?.771f:.822f,.907f,true,kind is not (House.Kiln or House.Gauges or House.Boats));
            if(!hall)
            {
                Box(s*1.87f,1.357f,z+.157f,.168f,.948f,.069f,crest,0,-s*.55f);
                foreach(float level in new[]{1.051f,1.646f})Box(s*1.871f,level,z+.21f,.171f,.048f,.061f,walnut,0,-s*.55f);
            }
            var bracket=P(s*(hall?.896f:.773f),2.241f,2.066f);
            Line(bracket-P(0,0,.341f),bracket+P(0,0,.195f),.036f,walnut);
            Line(bracket-P(0,.239f,.301f),bracket+P(0,0,.113f),.024f,brass);
            LightBox(bracket+P(0,-.339f,.139f),.885f);
        }
        if(!hall)
        {
            Gable(P(0,2.027f,2.104f),.842f,.519f,.37f,roof,0,false,1.195f);
            foreach(int s in new[]{-1,1})
            {
                Beam(P(s*.654f,1.74f,1.973f),P(s*.655f,2.04f,2.49f),.058f,shaft);
                Box(s*.651f,2.034f,2.171f,.083f,.076f,.834f,walnut);
            }
        }
        if(kind is House.Mill or House.Lodge or House.Inn)
        {
            int side=mill?-1:1;
            Barrel(P(2.423f*side,.015f,1.215f),.346f,.877f);
            Barrel(P(2.974f*side,.016f,1.732f),.382f,.936f);
            Barrel(P(2.222f*side,.016f,1.944f),.296f,.634f);
        }
        else
        {
            Tumble(P(-1.84f,2.447f,1.933f),9);
            Tumble(P(-1.61f,2.591f,1.996f),5);
            Tumble(P(1.906f,2.319f,1.875f),6);
        }
        CraftMarks();
    }

    void Frame(float h,float rise,float z)
    {
        float Y(float x)=>h+rise*Pow(1-Abs(x)/2.58f,1.38f);
        Box(0,h+.5f*rise-.071f,z,.128f,rise-.042f,.161f,walnut);
        foreach(int s in new[]{-1,1})
        {
            foreach(float a in new[]{.626f,1.151f,1.649f})
            {
                float y=Y(a);
                Box(a*s,(y+h)*.5f,z,.091f,y-h+.036f,.128f,shaft);
                Nail(P(a*s,h+.011f,z+.1f),.037f);
            }
            Beam(P(.489f*s,h,z+.031f),P(1.273f*s,Y(1.273f),z+.031f),.081f,shaft);
            Beam(P(.031f*s,Y(.198f)-.09f,z+.044f),P(.55f*s,Y(.81f)-.143f,z+.044f),.071f,shaft);
            for(int i=0;i<4;i++)
            {
                float l=i*.603f,r=(i+1)*.603f;
                Line(P(s*l,Y(l)-.024f,z+.034f),P(s*r,Y(r)-.024f,z+.034f),.084f,walnut,5);
            }
            Beam(P(2*s,h-.58f,z),P(2.434f*s,h-.033f,z),.114f,walnut);
        }
        Box(0,h,z,4.733f,.149f,.209f,shaft);
        Box(0,h+.042f,z+.108f,4.68f,.029f,.034f,oak);
    }
    void RoofWheel(Vector3 p,float radius)
    {
        var face=p+Vector3.Back*.025f;
        for(int i=0;i<8;i++)
        {
            var a=p+Vector3.Right.Rotated(Vector3.Back,i*PI*.25f)*radius;
            var b=p+Vector3.Right.Rotated(Vector3.Back,(i+1)*PI*.25f)*radius;
            g.Tri(p,a,b,crest,Vector3.Back);
            Line(a,b,radius*.093f,brass,5);
            Line(face,a,radius*.077f,straw,5);
        }
        Nail(face,radius*.243f,brass);
    }

    void Hoist()
    {
        var start=P(0,3.803f,1.724f);var hook=start+P(0,0,1.075f);
        Line(start,hook,.077f,shaft,6);
        Beam(start-P(0,.257f,0),hook-P(0,0,.191f),.067f,walnut);
        Nail(hook,.092f,brass);
        Line(hook,hook-P(0,.439f,0),.018f,umber);
        RoofWheel(hook-P(0,.468f,0),.31f);
        Tumble(P(-1.878f,2.197f,1.954f),7);
    }

    void Dormer(Vector3 p,int side)
    {
        float angle=side*PI*.5f;
        var normal=Vector3.Right*side;
        g.Box(p+P(-side*.256f,.44f,0),P(1.196f,.881f,1.06f),chalk,angle);
        Gable(p+P(0,.821f,0),.751f,.897f,.733f,roof,angle,true,1.21f);
        var center=p+normal*.306f+P(0,.446f,0);
        g.Box(center,P(.868f,.628f,.176f),walnut,angle);
        g.Box(center+normal*.128f,P(.704f,.491f,.047f),honey,angle);
        g.Box(center+normal*.156f,P(.063f,.527f,.041f),shaft,angle);
        g.Box(center+normal*.172f,P(.746f,.044f,.058f),shaft,angle);
        // Diagonal cheek brace and lead flashing below the dormer.
        foreach(int s in new[]{-1,1})
        {
            var edge=p+P(side*.271f,.012f,s*.6f);
            Beam(edge,edge+P(0,.808f,0),.084f,shaft);
            Beam(edge,edge+P(-side*.91f,.857f,0),.071f,walnut);
            Beam(edge+P(-side*.85f,.771f,0),edge+P(0,.771f,0),.057f,oak);
            Nail(edge+P(0,.716f,s*.049f),.036f);
        }
    }
    void Pennant(Vector3 p,float w,float h)
    {
        g.Box(p,P(w+.159f,.057f,.072f),brass);
        for(int i=0;i<5;i++)
        {
            float u=(i/5f-.5f)*w,v=u+w*.2f;
            var l=p+P(u,0,.021f);var r=p+P(v,0,.021f);
            Vector3 end(float k)=>P(.038f,-h+.261f*Abs(k/w),.033f);
            g.Quad(l,r,r+end(v),l+end(u),Tint(crest,.942f+.082f*Sin(i*3.86f)),Vector3.Back);
        }
        foreach(int i in new[]{-1,1})
        {
            var end=p+P(i*w*.42f,0,.038f);
            Line(end,end+P(.038f,-h+.116f,.035f),.014f,brass);
        }
        var star=p+P(.015f,-h*.471f,.081f);
        g.Box(star,P(w*.473f,w*.473f,.02f),brass,0,.785f);
        g.Box(star+P(0,0,.018f),P(.047f,h*.578f,.026f),silk);
        Nail(star+P(0,0,.042f),.058f,crest);
    }
    void Tower(Vector3 p,float r,float body,float peak)
    {
        Band(p,r,body,plaster,10);
        Band(p,r+.096f,.175f,walnut);
        for(int i=0;i<10;i++)
        {
            float a=Tau*i/10;
            var n=P(Sin(a),0,Cos(a));
            var face=p+n*r+Vector3.Up*(body*.565f);
            g.Box(face,P(r*.442f,body*.522f,.091f),shaft,a);
            g.Box(face+n*.06f,P(r*.304f,body*.418f,.066f),lamp,a);
            g.Box(face+n*.1f,P(r*.319f,.053f,.049f),walnut,a);
            g.Box(face+n*.1f,P(.04f,body*.419f,.045f),walnut,a);
        }
        Band(p+P(0,body*.223f,0),r+.049f,.074f,brass);
        Band(p+P(0,body-.24f,0),r+.062f,.068f,shaft);
        Steeple(p+P(0,body,0),r*1.31f,peak,roof);
    }
    internal const float clockY=3.293f;
    void ClockTower()
    {
        Tower(P(.214f,3.364f,-.193f),.614f,1.979f,1.512f);
        RoseLight(P(0,clockY,1.918f),.594f);
        Box(0,2.521f,1.93f,1.796f,.126f,.497f,shaft);
        Box(0,2.576f,1.954f,1.853f,.07f,.567f,brass);
        foreach(int s in new[]{-1,1})
        {
            Line(P(s*.88f,2.528f,1.796f),P(s*1.132f,2.952f,1.796f),.049f,brass);
            Nail(P(s*1.132f,2.952f,1.796f),.079f);
        }
    }
    void GuildColours()
    {
        foreach(float dx in new[]{-.97f,.97f})
        {
            var baseP=P(dx,0,2.442f);
            Band(baseP,.189f,.252f,slate);
            Band(baseP+P(0,.26f,0),.134f,.154f,lintel);
            Band(baseP+P(0,.41f,0),.098f,1.873f,shaft);
            Band(baseP+P(0,2.14f,0),.159f,.144f,brass);
            Line(P(dx,2.231f,1.769f),P(dx,2.299f,2.761f),.091f,walnut);
        }
        Gable(P(0,2.182f,2.492f),1.251f,.681f,.56f,roof,0,false,1.17f);
        RoofWheel(P(0,2.4f,3.216f),.196f);
    }
    void GreenRoof()
    {
        for(int j=0;j<8;j++)
        {
            float x=-1.91f+j*.52f;
            if(Abs(x+.346f)<.668f)continue;
            Tumble(P(x,2.565f,2.043f),dice.Next(2,7));
        }
    }
}
