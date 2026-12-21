using System;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;

internal sealed partial class Joinery
{
    internal void WatchDeck(Ward ward)
    {
        // Looking from the south in the normal camera. A low parapet here
        // leaves the whole side entrance open to view from the square.
        const int n=12;
        Band(P(0,-.09f,0),1.49f,.411f,slate,n);
        Band(P(0,.301f,0),1.532f,.109f,sandrock,n);
        Band(P(0,.394f,0),1.39f,.592f,oldwall,n);
        Band(P(0,.814f,0),1.439f,.133f,quartz,n);
        Band(P(0,.933f,0),1.465f,.154f,walnut,n);
        Band(P(0,1.083f,0),1.39f,.024f,oak,n);
        for(int i=-5;i<=5;i++)
        {
            float x=i*.233f;
            Box(x,1.126f,0,.224f,.043f,2*Sqrt(1.69f-x*x),Tint(cedar,R(.84f,1.15f)));
        }
        for(int j=0;j<n;j++)
        {
            float a=j*Tau/n+PI/n;
            var toward=P(Sin(a),0,Cos(a));
            var q=toward*1.294f+Vector3.Up*1.075f;
            g.Box(q,P(.644f,.357f,.34f),Tint(lintel,R(.83f,1.09f)),a);
            g.Box(q+Vector3.Up*.191f,P(.679f,.109f,.4f),blueTile,a);
            if(j%2==1)
            {
                var p=q+Vector3.Up*.293f;
                g.Box(p,P(.617f,.322f,.373f),sandrock,a);
                g.Box(p+Vector3.Up*.174f,P(.698f,.095f,.437f),slate,a);
                if(j==1||j==9)Lantern(p+Vector3.Up*.218f,.76f,crest);
            }
            if(j==0 || j==11 || j==2)Tumble(q+toward*.16f+Vector3.Up*.29f,j==2?4:8);
        }
        // The folded hoarding on the abutment is read from overhead.
        var enamel=Mark(Accent(ward),.25f);
        Band(P(0,1.139f,0),.884f,.055f,brass);
        Band(P(0,1.183f,0),.771f,.044f,enamel);
        for(int i=0;i<8;i++)
        {
            var a=Vector3.Back.Rotated(Vector3.Up,i*PI*.25f);
            var b=Vector3.Right.Rotated(Vector3.Up,i*PI*.25f);
            var p=P(0,1.234f,0);
            g.Tri(p+b*.113f,p-b*.113f,p+a*(i%2==0?.718f:.461f),i%2==1?straw:silk,Vector3.Up);
        }
        Nail(P(0,1.226f,0),.172f);
    }

    internal void LintelBells(float span,Ward ward)
    {
        float dx=span+.724f;
        Color hue=Mark(Accent(ward),.194f);
        for(int s=-1;s<2;s+=2)
        {
            float x=s*dx;
            var p=P(x,.49f,0);
            // The south tower is open. The old folding doors are stacked
            // against its jamb on the two sides of the road.
            float crown=s<0?2.871f:4.671f;
            Box(x,crown/2,0,.256f,crown,.24f,shaft);
            Box(x+.071f,crown*.5f,.116f,.097f,crown,.049f,pine);
            for(int j=0;j<4;j++)Box(x,.689f*j+.338f,0,.354f,.081f,.349f,brass);
            Box(x,crown-.116f,0,.349f,.194f,.969f,oak);
            Band(P(x,crown,0),.182f,.112f,brass);
            Lantern(P(x,crown+.101f,0),.81f,crest);
            for(int side=-1;side<=1;side+=2)
            {
                float z=1.472f*side;
                Box(x,.898f,z,.141f,1.591f,1.528f,walnut);
                for(int j=-2;j<3;j++)
                    Box(x,.934f,z+j*.287f,.221f,1.73f,.27f,Tint(cedar,1.056f+.154f*Sin(j)));
                for(int j=0;j<3;j++)
                {
                    Box(x,.342f+j*.541f,z,.292f,.127f,1.487f,j==1?brass:slate);
                    for(int t=-2;t<=2;t+=2)
                        for(int face=-1;face<=1;face+=2)
                            Nail(P(x+face*.157f,.333f+j*.541f,z+t*.286f),.056f,t==2?straw:slate);
                }
                Box(x,1.822f,z,.288f,.092f,1.519f,pine);
                Box(x,1.863f,z,.228f,.047f,1.483f,brass);
                Beam(P(x-.19f,.344f,z-.589f),P(x-.19f,1.546f,z+.598f),.132f,pine);
                Beam(P(x+.19f,.344f,z-.589f),P(x+.19f,1.546f,z+.598f),.132f,oak);
            }
        }
        Vector3 Cord(float t,float z)=>P(dx*(2*t-1),2.811f+t*1.76f-Sin(t*PI)*.292f,z);
        for(int i=0;i<18;i++)
        {
            float u=i/18f,v=(i+1)/18f;
            var a=Cord(u,-.277f);var b=Cord(v,-.277f);
            Line(a,b,.028f,oak);
            if(i%3==0)
            {
                var q=(a+b)*.5f-P(0,.311f,0);
                Line((a+b)*.5f,q,.024f,brass);
                g.Pole(q,q-P(0,.23f,0),.082f,.186f,brass,8);
                Band(q-P(0,.242f,0),.193f,.049f,straw);
                Nail(q-P(0,.307f,0),.073f,oldwall);
            }
            else
            {
                var c=(a+b)*.5f-P(.051f,i%2==0?.54f:.41f,-.21f);
                g.Tri(a,b,c,i%2==0?hue:silk,Vector3.Back);
                g.Tri(a,b,c,i%2==0?hue:silk,Vector3.Forward);
            }
        }
    }
}
