using Godot;
using System;
using static System.MathF;
using static Catallaxy.Geometry;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    Node3D? lowlands;
    MeshInstance3D? windowLights;
    static void Tent(Geometry g,V origin)
    {
        var p=Clearing.Ground(origin)+P(-4.05f,0,-3.9f);
        var canvas=origin.X>550?new Color("bf673d"):new Color("428f74");
        for(int s=-1;s<=1;s+=2)
        {
            var a=p+P(s*2.064f,0,-1.7f);
            var b=p+P(0,2.4f,-1.7f);
            var shift=P(0,0,3.664f);
            g.Quad(a,b,b+shift,a+shift,canvas,P(s,1,0));
            g.Quad(a+shift,b+shift,b,a,Tint(canvas,.72f),P(-s,-1,0));
            g.Tri(a+shift,b+shift,p+P(s*.98f,0,1.96f),Tint(canvas,.82f),Vector3.Back);
            g.Tri(a,b,p+P(0,0,-1.7f),Tint(canvas,.54f),Vector3.Back);
            for(int i=0;i<4;i++)
            {
                var off=shift*(i/3f);
                g.Pole(a+off,b+off,.036f,.059f,bleached,4);
                var pin=a+off+P(s*.738f,0,.123f);
                g.Pole(a+off+P(-.832f*s,.971f,0),pin,.019f,.019f,brass,4);
                g.Pole(pin,pin+Vector3.Up*.319f,.061f,.063f,oak,4);
            }
            g.Pole(a+shift,b+shift+P(-s*.34f,.364f,0),.083f,.076f,beam);
        }
        g.Box(p+P(0,2.438f,0),P(.19f,.164f,4.52f),beam);
        Lamp(g,p+P(2.1f,0,1.94f),1.44f);
        var pit=Clearing.Ground(origin)+P(-2.39f,0,-.565f);
        for(int i=0;i<13;i++)
        {
            var d=P(Cos(i*Tau/13),0,Sin(i*Tau/13));
            g.Ball(pit+d*.756f,P(.221f,.182f,.225f),Tint(granite,.78f+.369f*Sin(i)),5,3);
            g.Pole(pit+d*.65f,pit+P(0,.334f,0),.114f,.081f,beam);
            g.Pole(pit+d*.327f+P(0,.187f,0),pit+P(.045f,.67f+.21f*Cos(i),0),.173f,.017f,i%2==0?new("f77532"):brass,6);
        }
        g.Pole(pit+P(-1,0,0),pit+P(.091f,1.712f,0),.066f,.047f,beam);
        g.Pole(pit+P(1,0,0),pit+P(-.091f,1.712f,0),.066f,.044f,beam);
        g.Pole(pit+P(0,1.634f,0),pit+P(0,.91f,0),.026f,.026f,iron);
        g.Ball(pit+P(0,.81f,0),P(.32f,.268f,.316f),iron,7,5);
    }
    static void Mine(Geometry g,V spot)
    {
        var p=Clearing.Ground(spot)+P(0,0,-2.283f);
        g.Pole(p,p+P(0,.065f,0),2.73f,2.73f,iron,12);
        g.Pole(p+P(0,.069f,0),p+P(0,.079f,0),2.52f,2.51f,new("241725"),12);
        for(int s=-1;s<=1;s+=2)
        {
            var post=p+P(s*2.363f,0,0);
            g.Box(post+P(0,3,0),P(.404f,6,.447f),beam);
            g.Pole(post+P(0,0,2.13f),post+P(0,4.34f,0),.219f,.177f,wood,5);
            g.Pole(post-P(0,0,2.13f),post+P(0,4.34f,0),.219f,.177f,wood,5);
            g.Box(post+P(0,4.87f,0),P(.521f,.37f,.614f),iron);
            for(int j=0;j<9;j++)
                g.Box(post+P(0,j*.411f+.145f,.251f),P(.528f,.042f,.115f),brass);
            Lamp(g,post+P(-s*.231f,0,1.721f),2.34f);
        }
        g.Box(p+P(0,5.63f,0),P(5.83f,.491f,.614f),wood);
        for(int i=0;i<20;i++)
        {
            Vector3 D(int n)=>P(Sin(n*Tau/20),Cos(n*Tau/20),0);
            var center=p+P(0,5.44f,.421f);
            g.Pole(center+D(i),center+D(i+1),.115f,.115f,bronze);
            if(i%4==0)g.Pole(center,center+D(i),.123f,.084f,iron);
        }
        for(int i=-1;i<=1;i+=2)
        {
            g.Pole(p+P(i,5.4f,.446f),p+P(i,.23f,.446f),.049f,.052f,iron);
            g.Pole(p+P(i*1.6f,0,.61f),p+P(i*1.6f,1.4f,.61f),.109f,.104f,beam);
        }
        for(int i=0;i<14;i++)g.Box(p+P(0,.12f,-1.21f+i*.21f),P(3.12f,.09f,.202f),i%2==0?wood:oak);
    }
    static void Trolley(Geometry g,V spot)
    {
        var a=Clearing.Ground(spot);
        for(int j=-1;j<=1;j+=2)
        {
            var b=a+P(j*.65f,.227f,.53f);
            g.Pole(b-P(0,0,1.12f),b+P(0,0,.093f),.216f,.261f,iron,8);
            g.Pole(b,b+P(0,0,.119f),.092f,.091f,brass);
            g.Box(a+P(j*1.063f,.837f,0),P(.154f,.916f,1.263f),iron,0,-j*.274f);
            for(int i=-1;i<=1;i++)g.Box(a+P(0,.83f+.29f*i,j*.546f),P(2.174f+.211f*i,.272f,.114f),wood);
        }
        for(int i=0;i<10;i++)
            g.Ball(a+P(Sin(i*3.47f)*.843f,1.174f+.127f*Cos(i),.32f*Cos(i*2.372f)),P(.467f,.325f,.41f),Tint(iron,.961f+.21f*Cos(i)),6,4);
        g.Box(a+P(0,.866f,.645f),P(1.984f,.127f,.065f),iron);
    }
    void Highlands()
    {
        var g=new Geometry();
        HighRoad(g);
        Bridge(g,Province.OnRoad(804),10.99f,5.16f);
        var gap=Province.Crossings[2];
        float GapAt(float x)=>Mathf.Lerp(gap.Left.Y,gap.Right.Y,(x-gap.Left.X)/(gap.Right.X-gap.Left.X));
        var rubble=new Random(45181);
        for(int i=0;i<256;i++)
        {
            float t=Province.Trail(804)-38+i*.298f;
            float size=.39f+rubble.NextSingle()*.773f;
            if(Abs(t-Province.Trail(804))<2.6f || t<Province.NorthernDrop(804))continue;
            int side=i%2==0?1:-1;
            var a=P(804+side*(4.61f-.477f*size+.234f*Sin(t*.735f)),.144f-size*.756f,t);
            // Keep the passage under both decks clear, including the snow
            // cap and the backs of adjacent boulders. Keep the RNG sequence.
            float chain=GapAt(a.X);
            float clearance=Min(Abs(t-chain)-2.87f,Abs(t-Province.Trail(804))-3.72f);
            if(clearance<1.6f)a.Y-=.86f*(1-Mathf.SmoothStep(0,1.6f,clearance));
            var col=Tint(granite,.79f+.37f*rubble.NextSingle());
            g.Ball(a,P(1.11f,1.08f,1.18f)*size,col,7,5);
            if(rubble.NextSingle()<.33f)g.Ball(a+P(.12f,.93f*size,0),P(.83f,.177f,.94f)*size,new("b6c8d3"),8,4);
            var b=a+P(-side*.894f,.46f,0)*size;
            g.Ball(b,P(.69f,.408f,.93f)*size,Tint(col,.73f),7,5);
            if(i%4==0)
            {
                var sliver=a+P(-side*.597f,.718f,.053f);
                g.Pole(sliver,sliver+P(-.41f*side,-.497f,0),.079f,.006f,feldspar);
            }
        }
        Sign(g,Province.OnRoad(637,-2.14f));Sign(g,Province.OnRoad(795,3.52f));
        var rng=new Random(187);
        float R(float a,float b)=>a+rng.NextSingle()*(b-a);
        V Bed(float x)=>Province.OnRoad(x,-5.5f+Sin(x*.061f));
        for(int i=0;i<339;i++)
        {
            float x=564+i*.622f;
            if(x is >647 and <687 || x is >705 and <730 || x>769)continue;
            var at=Bed(x);
            if(Pass.Gap(at.X,at.Y)<1.55f || Province.Rock(at,.49f))continue;
            V dir=V.Normalize(Bed(x+1)-Bed(x-1));
            V perp=Battle.Side(dir);
            var a=Clearing.Ground(at,.045f);
            g.Box(a,P(.223f,.091f,1.842f),Tint(beam,R(.75f,1.35f)),-Atan2(dir.Y,dir.X));
            for(int s=-1;s<=1;s+=2)
            {
                var b=a+Clearing.Ground(s*.565f*perp)+P(0,.083f,0);
                g.Pole(b-Clearing.Ground(dir*.417f),b+Clearing.Ground(dir*.417f),.063f,.062f,Tint(iron,R(.86f,1.33f)),5);
            }
        }
        for(int i=0;i<7;i++)Trolley(g,Bed(579+i*3.1f+(i>=2?28:0)+(i>=5?111:0)));
        Landslide(g);
        RailStop(g,Bed(747.52f),1);RailStop(g,Bed(764.81f),1);
        for(int i=0;i<415;i++)
        {
            float x=560+i*1.51f;
            float edge=Province.NorthernDrop(x);
            var center=P(x,-.71f,edge+.088f);
            var col=Tint(granite,R(.63f,1.37f));
            float h=R(.82f,1.5f);
            g.Ball(center,P(1.682f,h,1.43f),col,6,4);
            if(i%3==0)g.Ball(center+P(-.248f,h*.77f,.114f),P(1.21f,.31f,1.183f),new("cddee3"),7,4);
            if(i%9==0 && Abs(x-804)>5)
            {
                var pole=center+P(0,.994f,.88f);
                g.Pole(pole,pole+P(0,1.44f,0),.117f,.074f,wood);
                g.Box(pole+P(.313f,1.161f,0),P(.688f,.43f,.063f),red,0,-.163f);
            }
        }
        g.Build(world).MaterialOverride=engraved;
    }

    // Orthographic forced perspective. The tiny valley moves more slowly than
    // foreground slate and only appears below the north lip of the mountain.
    void DistanceView(V place,int now)
    {
        bool enabled=place.X>=521 && place.Y<120;
        if(!enabled){if(lowlands!=null)lowlands.Visible=false;return;}
        if(lowlands==null)MakeValley();
        lowlands!.Visible=true;
        windowLights!.Visible=stars>.2f;
        if(windowLights.Visible)windowLights.Transparency=Math.Clamp(1-stars,0,1);
        float scroll=Parallax*(place.X-890);
        lowlands.Scale=Vector3.One*.55f;
        lowlands.Position=P(place.X-scroll,-7.11f,Province.NorthernDrop(place.X)-17.02f+1.6f*Cos(.018f*place.X));
    }

    void MakeValley()
    {
        lowlands=new Node3D();world.AddChild(lowlands);
        var g=new Geometry();
        Color haze=new("90b1c6"),shadow=new("547995");
        var rng=new Random(8300);
        var lamps=new Geometry();
        float R(float a,float b)=>a+rng.NextSingle()*(b-a);
        Horizons(lamps);
        var keep=P(0,.017f,4.54f);
        var pale=new Color("d6d5bd").Lerp(haze,.364f);
        var roof=new Color("263c49").Lerp(shadow,.27f);
        g.Ball(keep-P(0,2.692f,0),P(6.51f,3.13f,5.27f),shadow);
        g.Box(keep+P(0,1.12f,0),P(4.66f,2.31f,3.721f),pale);
        g.Pole(keep+P(0,2.26f,0),keep+P(0,4.31f,0),3.47f,.693f,roof,4);
        var gate=keep+P(.0f,.19f,3.215f);
        g.Box(gate,P(1.54f,2.812f,.73f),pale);
        g.Pole(gate+P(0,1.35f,0),gate+P(0,2.417f,0),1.31f,.216f,roof,4);
        g.Box(gate+P(0,.09f,.374f),P(.68f,1.61f,.041f),beam);
        g.Box(gate+P(0,-.091f,1.36f),P(1,.203f,2.67f),wood,0,0,.389f);
        for(int i=0;i<7;i++)
        {
            float t=Tau*i/6;
            var a=i==6?keep+P(0,0,-.463f):keep+P(Cos(t)*2.437f,0,Sin(t)*2.249f);
            float h=i==6?7.34f:3.26f+.872f*Sin(t*2+.57f);
            float w=i==6?.93f:.558f;
            g.Pole(a,a+P(0,h,0),w*.93f,w,pale,8);
            for(int j=0;j<5;j++)
            {
                var win=a+P(Sin(j*1.25f)*w,h-.412f,Cos(j*1.25f)*w);
                g.Box(win,P(.128f,.348f,.14f),shadow);
            }
            g.Pole(a+P(0,h,0),a+P(0,h+2.5f*w,0),1.3f*w,.018f,roof,8);
            g.Pole(a+P(0,h-.12f,0),a+P(0,h+.062f,0),1.273f*w,1.246f*w,new("ab834e"),8);
            for(int j=0;j<7;j++)
            {
                var outcrop=P(Sin(j*Tau/7)*w,h-.091f,Cos(j*Tau/7)*w);
                g.Box(a+outcrop,P(.19f,.3f,.21f),pale);
                if(i==6)
                    for(int k=0;k<4;k++)
                    {
                        var frame=a+outcrop-P(0,.69f+1.731f*k,0);
                        g.Box(frame,P(.156f,.452f,.153f),roof);
                        g.Box(frame+P(0,.121f,.035f),P(.105f,.383f,.13f),paper);
                        lamps.Box(frame+P(0,.11f,.058f),P(.111f,.32f,.176f),new("ffe496"));
                    }
            }
            if(i==6)
            {
                var tip=a+P(0,h+2.3f,0);
                g.Pole(tip,tip+P(0,1.074f,0),.032f,.026f,bronze);
                g.Tri(tip+P(0,.64f,0),tip+P(0,1.04f,0),tip+P(1.513f,.92f,0),new("ab5357"),Vector3.Back);
            }
        }
        for(int i=0;i<113;i++)
        {
            float x=R(-28,29);
            int side=(i%2==0?-1:1);
            float z=ValeRoad(x,side)+(rng.Next(3)==0?-side:side)*R(.994f,2.551f);
            if(Abs(Course(x)-z)<2.21f || x*x+(z-4)*(z-4)<25 || Abs(x+7)<.82f || Abs(x-14)<.89f)continue;
            var a=P(x,Heath(x,z)+.214f,z);float scale=R(.59f,1.11f);
            float yaw=Atan2(Course(x-.5f)-Course(x+.5f),1)+R(-.154f,.154f);
            g.Box(a,P(.83f,.878f,.67f)*scale,pale,yaw);
            g.Box(a+P(0,.179f,.28f)*scale,P(.21f,.4f,.19f)*scale,shadow,yaw);
            if(i%5!=0)
            {
                var light=a+P(Sin(yaw)*.34f,.23f,Cos(yaw)*.34f)*scale;
                lamps.Box(light,P(.147f,.22f,.122f)*scale,i%3==0?new("ffc665"):new("ffe6a1"),yaw);
            }
            g.Box(a+P(.21f,.69f,.12f)*scale,P(.171f,.578f,.166f)*scale,pale,yaw);
            g.Pole(a+P(0,.4f*scale,0),a+P(0,1.126f*scale,0),.78f*scale,.11f,bronze.Lerp(haze,.5f),4);
        }
        for(int i=0;i<38;i++)
        {
            var a=keep+P(3.37f*Cos(Tau*i/38),.116f,2.994f*Sin(Tau*i/38));
            float height=i%2==1?1.279f:1.55f;
            g.Box(a,P(.596f,height*1.41f,.56f),pale,-i*Tau/38);
        }
        g.Build(lowlands,false).MaterialOverride=distant;
        windowLights=lamps.Build(lowlands,false);
    }
}
