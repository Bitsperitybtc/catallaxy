using System;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;
internal sealed partial class Joinery
{
    // One solitary, broad old tree, leaning away from the rising sun.
    // Flat sprays form several shelves. Long trailing racemes cast a
    // broken curtain over the remains of a blue-and-white milepost.
    internal void TeaWillow()
    {
        Color bark=Paint("624237",.679f),fresh=Paint("956239",.64f),dark=Paint("334344",.67f),
            shadow=Paint("294759",.314f),young=Paint("51a58a",.261f),pale=Paint("d2c8ea",.261f),
            lilac=Paint("b271ce",.242f),blue=Paint("7662b6",.276f),celadon=Paint("598872",.282f),
            heart=Paint("f6d4be",.233f);
        void Link(Vector3 a,Vector3 b,float ra,float rb,Color shade)
        {
            g.Pole(a,b,ra,rb,shade,9);
            g.Ball(b,P(rb,rb*.929f,rb),Tint(shade,1.08f),8,4);
        }
        var ground=P(0,.134f,0);var knee=P(.218f,1.76f,-.076f);var elbow=P(-.794f,2.911f,-.13f);
        var fork=P(-1.655f,4.478f,-.34f);
        Link(ground,knee,.742f,.458f,dark);
        Link(knee,elbow,.552f,.463f,bark);
        Link(elbow,fork,.461f,.302f,bark);
        for(int i=0;i<9;i++)
        {
            float a=Tau*i/9;
            var q=P(Sin(a),0,Cos(a));
            var m=ground+q*.618f+P(.051f,.714f,0);
            var low=ground+q*R(1.02f,1.639f)-P(0,.138f,0);
            Link(knee+P(.084f,.317f,0),m,.096f,.231f,i%3==0?fresh:bark);
            Link(m,low,.286f,.068f,i%2==0?bark:dark);
            for(int j=0;j<16;j++)
            {
                var off=m+P(R(-.231f,.218f),R(-.12f,.134f),R(-.212f,.229f));
                Leaf(off,off+q*R(.12f,.388f)+P(R(-.238f,.132f),R(-.211f,.694f),R(-.291f,.063f)),.113f,j%2==0?young:celadon);
            }
        }
        for(int i=0;i<8;i++)
        {
            float a=i*Tau/8;
            var q=P(Cos(a),0,Sin(a));
            var limb=knee+q*.287f;
            var mid=elbow+q*.41f;
            Beam(limb,mid,.096f,i%2==0?dark:fresh);
            Beam(mid,fork+q*.239f,.069f,i%2==0?bark:fresh);
        }
        // The steep inner view is kept open around the character.
        Vector3[] end=[P(-2.342f,6.879f,-.16f),P(-4.614f,4.839f,1.529f),P(-3.687f,5.91f,-2.671f),
            P(-.263f,5.783f,-2.366f),P(.674f,3.994f,-3.141f),P(-2.227f,4.383f,2.582f),
            P(1.338f,4.632f,1.292f),P(2.789f,3.633f,.662f),P(-4.783f,3.844f,-.617f)];
        for(int i=0;i<end.Length;i++)
        {
            var tip=end[i];
            var start=i>=6?knee:i>=4?elbow:fork;
            var mid=start.Lerp(tip,.51f)+P(R(-.328f,.317f),-.453f,R(-.172f,.272f));
            var high=tip-P(0,.59f,0);
            Link(start,mid,.249f,.181f,i%2==0?dark:bark);
            Link(mid,high,.19f,.104f,i%2==0?bark:fresh);
            for(int t=0;t<6;t++)
            {
                float a=t*Tau/6+R(-.36f,.42f);
                var dir=P(Sin(a),0,Cos(a));
                var reach=dir*R(.721f,1.162f);
                var crown=tip+reach+P(0,R(-.197f,.279f),0);
                Link(high,crown,.108f,.041f,fresh);
                float r=R(.741f,1.037f);
                g.Ball(crown,P(r*1.14f,.381f*r,r),Tint(i%2==0?shadow:celadon,R(.749f,1.057f)),8,4);
                for(int l=0;l<24;l++)
                {
                    float d=R(.128f,.916f)*r;
                    float angle=R(0,Tau);
                    var sprig=crown+P(Sin(angle)*d,(1-d)*.492f,Cos(angle)*d);
                    Leaf(sprig,sprig+P(.291f*Sin(angle),R(.133f,.329f),.381f*Cos(angle)),
                        R(.127f,.329f),l%3==0?leaves:l%3==1?young:celadon);
                    if(l%4==0)
                        Blossom(sprig+P(0,.253f,.041f),R(.148f,.279f),l%8==0?pale:lilac);
                }
                for(int k=-1;k<=1;k++)
                {
                    float length=R(.769f,2.214f);
                    var first=crown+dir*(r*.672f)+P(.269f*k,.158f,-.091f*k);
                    var p=first;
                    for(int j=0;j<11;j++)
                    {
                        float f=(j+1f)/11;
                        var next=first+dir*(.183f*Sin(2.07f*f))+P(.108f*Sin(5.483f*f+3.1f*k),-length*f,.173f*f);
                        Line(p,next,.013f,shadow,4);
                        float spread=.189f*(1-.44f*f);
                        var tone=j<2?celadon:j<4?blue:j<8?lilac:j==10?heart:pale;
                        float dx=j%2==0?-spread:spread;
                        Leaf(p,next+P(dx,-.184f,.068f),spread,Tint(tone,R(.73f,1.231f)));
                        if(j>=3 && j%2==0)Blossom(next+P(-dx*.471f,.044f,.054f),spread*.928f,tone);
                        p=next;
                    }
                }
            }
        }
        // Old boundary marker. House and lake use the same glaze.
        Band(P(-.159f,.079f,.723f),.537f,.131f,salt,8);
        Band(P(-.159f,.209f,.723f),.431f,.144f,chalkBlue,8);
        Band(P(-.159f,.353f,.723f),.352f,.818f,copperGreen,8);
        Band(P(-.159f,1.171f,.723f),.441f,.15f,alabaster,8);
        BellBloom(P(-.152f,1.699f,.838f),.564f);
        for(int i=0;i<3;i++)
        {
            var clasp=P(.984f+i*.53f,3.366f+i*.139f,.886f);
            Line(clasp,clasp-P(0,.928f,0),.026f,brass);
            Lantern(clasp-P(0,1.141f,0),.891f,i%2==1?inkBlue:buoyRed);
        }
    }
}
