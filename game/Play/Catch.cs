using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;

internal sealed partial class Joinery
{
    internal void FishMonger(Pitch w)
    {
        if(w.Variant==1){TrawlShop();return;}
        if(w.Variant==2)
        {
            for(int j=0;j<5;j++)
            {
                float y=j*.13f-.031f;
                Box(.117f,y,-.021f,2.437f,.129f,.439f,j%2==0?bottle:oak,.13f,.241f*j);
            }
            var p=P(.217f,.373f,.29f);
            Beam(p-P(1.19f,0,.39f),p+P(.63f,1.128f,.194f),.291f,tideBlue);
            Tumble(p+P(.639f,1.156f,.163f),12,-.061f);
            Barrel(P(-.617f,.042f,.611f),.333f,.862f);
            return;
        }
        var a=P(-.584f,.067f,.018f);
        Floats(a);
        float h=1.625f+.21f*Cos(w.At.X);
        var b=P(.657f,.061f,-.243f);
        TrawlCap(b,h,bottle);
        var q=b+P(0,h-.172f,0);
        Line(q,q+P(.39f,.139f,0),.059f,wharf);
        Line(q-P(0,.29f,0),q+P(.224f,.104f,0),.044f,oak);
        Lantern(q+P(.347f,-.352f,.028f),.902f,tideBlue);
        var c=P(.123f,.114f,.387f);
        Trap(c,1.041f);
    }

    void Trap(Vector3 c,float scale)
    {
        Vector3 Strand(float i,float v)
        {
            float a=Tau*i/15;
            float radius=.274f+.104f*Sin(v*PI*1.25f)-.091f*v;
            return c+P(Cos(a)*radius,Sin(a)*radius+.34f,.454f-v*.891f)*scale;
        }
        for(int i=0;i<15;i++)
        {
            for(int j=0;j<7;j++)
            {
                var a=Strand(i,j/6f);
                Line(a,Strand(i+1,j/6f),scale*(j%3==0?.019f:.013f),j%3==0?walnut:cordage,4);
                if(j>0)Line(a,Strand(i,(j-1)/6f),.014f*scale,i%3==0?oak:pine,4);
            }
            var mouth=c+P(.101f*Cos(Tau*i/15),.347f+.101f*Sin(Tau*i/15),.167f)*scale;
            Line(Strand(i,0),mouth,.015f*scale,oak,4);
        }
    }

    void TrawlShop()
    {
        // A partly unrolled striped awning and a long table of fish.
        // Leave the entire area around the counter open to the sun.
        for(int k=-6;k<=6;k++)
        {
            Box(k*.274f,.102f,0,.261f,.083f,4.137f,k%2==0?wharf:cedar);
            for(int s=-1;s<2;s+=2)Nail(P(.274f*k,.154f,s*1.854f),.034f,tideBlack);
        }
        foreach(int s in new[]{-1,1})
        foreach(int t in new[]{-1,1})
        {
            var a=P(s*1.441f,.091f,t*1.747f);
            TrawlCap(a,2.756f-.182f*t,t==1?tideBlue:wharf,.091f);
            Beam(a+P(0,.352f,0),a+P(-.567f*s,-.041f,0),.148f,wharf);
            Beam(a+P(0,1.827f,0),a+P(-.535f*s,.671f+1.733f,0),.134f,tidewood);
            Lantern(a+P(.021f,2.003f,.151f),1.02f,buoyRed);
        }
        for(int side=-1;side<2;side+=2)
        {
            Line(P(-1.65f,2.707f-.18f*side,side*1.743f),P(1.65f,2.707f-.18f*side,side*1.743f),.092f,spar,7);
            Line(P(side*1.447f,2.891f,-1.92f),P(side*1.447f,2.527f,1.783f),.076f,wharf);
        }
        const int strips=13;
        for(int j=0;j<strips;j++)
        {
            Vector3 Corner(int n,int i)
            {
                float t=i/8f;
                return P((n-strips*.5f)*.267f,2.972f-.223f*t-.191f*Sin(t*PI)+.019f*Cos(13*n),-2.116f+t*2.881f);
            }
            var tint=j%2==1?limewash:j%4==0?buoyRed:wine;
            for(int k=0;k<8;k++)
                g.Quad(Corner(j,k),Corner(j,k+1),Corner(j+1,k+1),Corner(j+1,k),
                    Tint(tint,.792f+.153f*Cos(k*.83f)),Vector3.Up);
            var u=Corner(j,8);var v=Corner(j+1,8);
            var off=P(0,.291f+.059f*Sin(j),-.027f);
            g.Quad(u,v,v-off,u-off,tint,Vector3.Back);
            g.Tri(u-off,v-off,(u+v)*.5f-off-P(0,.093f,0),tint,Vector3.Back);
            Nail((u+v)*.5f-off,.041f,brass);
        }
        SpanRope(P(-1.451f,2.361f,1.766f),P(1.451f,2.361f,1.766f),.287f,.022f);
        for(int i=-3;i<=3;i++)
        {
            var fish=P(i*.328f,1.871f+.016f*i*i,1.789f);
            Line(fish,fish+P(0,.211f,0),.012f,oak);
            g.Ball(fish,P(.089f,.218f,.067f),i%2==0?turquoise:silver,7,5);
            g.Pole(fish+P(0,.124f,0),fish+P(0,.273f,0),.051f,.131f,inlay,4);
            Nail(fish+P(-.016f,-.087f,.077f),.032f,inkBlue);
        }
        Box(0,.443f,.947f,2.676f,.612f,1.21f,bottle);
        for(int i=0;i<6;i++)Box(0,.287f+i*.119f,1.577f,2.781f,.101f,.081f,i==0?bottle:oak);
        Box(0,.867f,.947f,2.859f,.175f,1.43f,walnut);
        for(int k=-1;k<=1;k++)
        {
            var baseP=P(.873f*k,.951f,.937f);
            Basket(baseP,.769f,.278f);
            for(int j=0;j<13;j++)
            {
                var q=baseP+P(R(-.236f,.234f),R(.282f,.421f),R(-.182f,.165f));
                g.Ball(q,P(.131f,.101f,.091f),j%3==0?beak:tideBlue,6,4);
                Nail(q+P(.097f,.058f,.044f),.029f,cream);
            }
        }
        Barrel(P(-.971f,.153f,-.189f),.361f,.939f);
        Barrel(P(-.722f,.034f,-1.014f),.417f,.991f);
        Floats(P(.621f,.124f,-.674f));Trap(P(1.153f,.051f,-.719f),1.054f);
        RiverKite(P(.22f,3.124f,-.542f),1.184f,.204f);
    }

    internal void PaddleWheel()
    {
        // Wheel plane tilted out of plumb, the missing half below tide.
        // A rail broken in three still follows the hull on the west side.
        var redOak=Paint("82452c",.719f);
        Vector3 Axle(float x,float y,float z)=>P(x,y,z).Rotated(Vector3.Right,-.197f)+P(.06f,.239f,0);
        Vector3 S(float angle,float r,float z)=>Axle(Cos(angle)*r,Sin(angle)*r,z);
        var cap0=Axle(0,0,.914f);
        foreach(float z in new[]{-.842f,.817f})
        {
            for(int j=0;j<25;j++)
            {
                float a=j*PI/25-.019f,b=(j+1)*PI/25-.015f;
                for(int l=0;l<3;l++)
                {
                    float r=l==0?2.16f:l==1?3.021f:3.202f;
                    if(l>0 && (j==4 || j==5 || j==17))continue;
                    float w=l==0?.095f:l==1?.186f:.084f;
                    var m=S(a,r,z);var n=S(b,r,z);
                    Beam(m,n,w,l==0?tideBlack:l==1?redOak:dryReed);
                }
                if(j%2==0 && j!=4)
                {
                    float ang=.5f*(a+b);
                    var tip=S(ang,j==16?2.418f:3.494f,z);
                    Beam(Axle(0,0,z),tip,.184f,j%4==0?spar:bottle);
                    Nail(S(ang,2.16f,z+.113f),.104f,brass);
                    Nail(S(ang,3.064f,z+.162f),.086f,inkBlue);
                }
            }
        }
        for(int j=0;j<13;j++)
        {
            float ang=(j+.21f)*PI/13;
            if(j==2 || j==8 || j==12)continue;
            var shade=j%3==0?tideBlue:j%2==0?redOak:oak;
            var point=S(ang,3.316f,0);
            var turn=ang+R(-.12f,.09f);
            for(int i=-1;i<=1;i++)
            {
                var mid=S(ang,3.313f+i*.172f,0);
                g.Box(mid,P(.183f,.162f,1.969f),Tint(shade,1+i*.083f),0,turn,-.194f);
            }
            g.Box(point+Vector3.Back*.869f,P(.633f,.066f,.252f),tideBlack,0,turn);
            if(j%2==1)
            {
                Tumble(S(ang,3.227f,1.147f),9+j%3,.022f);
                Tumble(S(ang,3.229f,1.146f)+P(-.142f,.061f,.081f),6,-.031f);
            }
        }
        Line(Axle(0,0,-1.532f),Axle(0,0,1.495f),.416f,walnut,12);
        Line(Axle(0,0,.724f),Axle(0,0,1.198f),.791f,redOak,16);
        Line(cap0,Axle(0,0,1.267f),.687f,tideBlack,16);
        Line(Axle(0,0,1.263f),Axle(0,0,1.331f),.481f,oldGold,12);
        Nail(Axle(0,0,1.441f),.344f,tideBlue);
        for(int i=-4;i<=4;i++)
        {
            float x=i*.838f;
            float y=R(.294f,1.477f);
            var start=P(x,-.073f,-1.327f);
            var stop=start+P(.247f,y,-.48f);
            Beam(start,stop,.198f,wharf);
            if(i%2==0)Nail(stop,.113f,brass);
            if(i< -2 || i>=1)g.Box(start+P(.328f,y*.521f,.021f),P(1.63f,.19f,.126f),bottle,0,-.071f*i);
        }
        for(int i=0;i<12;i++)
        {
            float x=R(-3.23f,3.239f);
            float roll=R(-.42f,.51f);
            Box(x,.086f,R(.91f,1.512f),R(.39f,1.317f),.143f,.362f,i%2==0?cedar:inkBlue,roll,R(-.73f,.734f));
        }
        TrawlCap(P(-3.153f,-.08f,1.042f),1.491f,oak);
        TrawlCap(P(3.703f,-.08f,-.762f),1.969f,bottle);
        Lantern(P(3.73f,2.179f,-.763f),1.297f,buoyRed);
        SpanRope(P(3.711f,1.662f,-.76f),S(1.171f,3.192f,-.841f),.581f,.032f);
    }
}
