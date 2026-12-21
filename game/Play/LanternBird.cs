using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;
internal sealed partial class Critter
{
    static readonly Color quillBlue=new("20315a"),bay=new("24708d"),squall=new("4299b6"),
        rainBlue=new("91e2e4"),downBlue=new("e8ffff"),irisBlue=new("378ead");
    readonly Node3D[] cervical=new Node3D[10],tarsus=new Node3D[2],fanWing=new Node3D[2];
    Node3D dewLamp=null!,lowerBill=null!;
    static void Barb(Geometry g,Vector3 start,Vector3 tip,Vector3 arch,float w,Color tint,Color end)
    {
        var axis=(tip-start).Normalized();
        var d=axis.Cross(arch).Normalized();
        var norm=d.Cross(axis).Normalized();
        var prev=start;var root=start;
        float oldRadius=.008f;
        for(int j=1;j<=7;j++)
        {
            float t=j/7f;
            float curve=Sin(PI*t);
            var p=start.Lerp(tip,t)+curve*arch;
            var middle=p+norm*(.014f+.026f*curve);
            var next=w*Pow(Max(0,curve),.544f)*(.842f+.32f*t)+.002f;
            var color=j>5?end:tint;
            for(int s=-1;s<2;s+=2)
            {
                var a=root+oldRadius*s*d;var b=p+next*s*d;
                var hue=Tint(color,s>0?.878f:1.027f);
                g.Quad(prev,a,b,middle,hue,norm);g.Quad(prev,a,b,middle,Tint(hue,.757f),-norm);
            }
            if(j<5)g.Pole(prev,middle,.009f,.006f,downBlue,4);
            oldRadius=next;prev=middle;root=p;
        }
    }

    void ReedFisher()
    {
        var g=new Geometry();
        g.Ball(P(0,0,-.091f),P(.413f,.422f,.589f),downBlue,16,9);
        g.Ball(P(0,.01f,-.314f),P(.459f,.424f,.597f),bay,14,9);
        g.Ball(P(0,-.107f,.176f),P(.381f,.417f,.37f),glint);
        for(int j=0;j<11;j++)
        {
            var n=P(Cos(j*.624f),0,Sin(j*.624f));
            var p=P(0,.231f,.247f)+n*.176f;
            Barb(g,p,p+n*.22f+P(.037f,-.54f,.045f),.071f*n,.096f,j%2==1?ice:lily,glint);
        }
        g.Build(hips);
        tail.Position=P(0,.083f,-.595f);
        g=new();
        for(int j=-4;j<=4;j++)
        {
            var d=P(.139f*j,-.153f-.099f*Abs(j),-1.144f+.113f*Abs(j));
            Barb(g,Vector3.Zero,d,P(0,.195f,.025f),.18f,j%2==0?bay:squall,j%2==0?rainBlue:glint);
        }
        g.Build(tail);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            arms[i].Position=P(.297f*s,.165f,.164f);
            g=new();
            g.Ball(P(s*.127f,-.108f,-.341f),P(.217f,.323f,.573f),quillBlue,14,8);
            for(int j=0;j<6;j++)
            {
                var p=P(s*.127f,.148f-j*.061f,-.103f);
                var dir=P(s*.171f,-.122f-j*.03f,-.861f+j*.094f);
                Barb(g,p,p+dir,P(s*.119f,.079f,0),.184f,j>3?bay:squall,j%2==1?rainBlue:ice);
            }
            g.Build(arms[i]);
            fanWing[i]=new Node3D{Position=P(s*.124f,-.034f,-.56f)};arms[i].AddChild(fanWing[i]);
            g=new();
            for(int j=0;j<10;j++)
            {
                float f=j/9f;
                var dir=P((.434f-.394f*f)*s,-.123f-.634f*f,-1.024f+.484f*f);
                var p=P(s*.094f*f,.009f,-.226f*f);
                Barb(g,p,p+dir,P(s*.081f,.183f,0),.168f,j%3==0?bay:quillBlue,j%4==0?squall:downBlue);
            }
            g.Build(fanWing[i]);
            var thigh=feet[i];
            thigh.Position=P(.16f*s,-.141f,-.016f);
            thigh.AddChild(tarsus[i]=new Node3D{Position=P(0,-.71f,0)});
            tarsus[i].AddChild(hoof[i]=new Node3D{Position=P(0,-.747f,0)});
            g=new();
            g.Ball(P(0,-.193f,0),P(.156f,.237f,.173f),rainBlue);
            g.Pole(P(0,-.219f,0),P(0,-.712f,0),.063f,.046f,quillBlue);
            g.Ball(P(0,-.702f,0),Vector3.One*.067f,mango);
            g.Build(thigh);
            g=new();
            g.Pole(Vector3.Zero,P(0,-.747f,0),.046f,.031f,umber);
            g.Pole(P(0,-.56f,0),P(0,-.739f,0),.042f,.048f,nectar);
            g.Build(tarsus[i]);
            g=new();
            for(int j=-1;j<3;j++)
            {
                var p=j==2?P(s*.067f,0,-.154f):P(j*.193f,-.021f,j==0?.366f:.261f);
                g.Pole(Vector3.Zero,p,.049f,.019f,mango,6);
                g.Pole(p,p*1.126f-Vector3.Up*.017f,.023f,.004f,quillBlue,5);
            }
            g.Build(hoof[i]);
        }

        // Neck plates overlap through the complete S bend. Their length
        // tracks adjacent points on a cubic curve anchored at the shoulders.
        for(int i=0;i<cervical.Length;i++)
        {
            cervical[i]=new();hips.AddChild(cervical[i]);
            g=new();
            float rad=.114f+.061f*Pow(Abs(1-i*.22f),2);
            g.Ball(P(0,.054f,0),P(rad,.175f,rad),i==8?bay:downBlue,10,7);
            g.Ball(P(0,.083f,-.464f*rad),P(rad*.714f,.149f,rad*.743f),i==8?nectar:rainBlue,9,6);
            g.Build(cervical[i]);
        }
        g=new();
        g.Ball(P(0,.004f,0),P(.313f,.324f,.341f),quillBlue,14,8);
        g.Ball(P(0,.116f,.06f),P(.313f,.256f,.29f),downBlue,14,8);
        g.Ball(P(0,-.029f,.159f),P(.302f,.221f,.237f),bay,14,8);
        for(int s=-1;s<2;s+=2)
        {
            g.Pole(P(.111f*s,.163f,.318f),P(.316f*s,.214f,-.153f),.063f,.017f,mango);
            g.Ball(P(.211f*s,-.09f,.242f),P(.073f,.039f,.067f),blush,8,4);
            Barb(g,P(s*.118f,.247f,-.071f),P(s*.28f,.42f,-.86f),P(s*.043f,.196f,0),.099f,bay,rainBlue);
        }
        Barb(g,P(0,.244f,-.073f),P(0,.598f,-.877f),P(0,.164f,0),.116f,quillBlue,mango);
        g.Pole(P(0,-.083f,.25f),P(0,-.099f,1.04f),.131f,.016f,nectar,7);
        g.Pole(P(0,-.088f,.81f),P(0,-.1f,1.131f),.054f,.006f,umber,7);
        g.Build(head);
        eyes.Position=P(0,.049f,0);
        Face(.216f,.093f,.11f,.304f,irisBlue);
        lowerBill=new Node3D{Position=P(0,-.151f,.256f)};head.AddChild(lowerBill);
        g=new();
        g.Pole(Vector3.Zero,P(0,.029f,.752f),.081f,.016f,mango,6);
        g.Build(lowerBill);
        dewLamp=new Node3D{Position=P(0,-.138f,.146f)};head.AddChild(dewLamp);
        g=new();
        g.Pole(Vector3.Zero,P(0,-.209f,.195f),.03f,.027f,bay);
        g.Pole(P(0,-.209f,.195f),P(0,-.346f,.34f),.032f,.054f,teal);
        g.Ball(P(0,-.348f,.347f),P(.108f,.071f,.105f),mango);
        g.Build(dewLamp);
        g=new();
        g.Ball(P(0,-.494f,.367f),P(.149f,.167f,.151f),nectar,11,7);
        g.Ball(P(0,-.528f,.413f),P(.136f,.156f,.135f),juice,11,7);
        g.Ball(P(-.041f,-.47f,.519f),Vector3.One*.059f,glint,7,5);
        g.Build(dewLamp,false);
    }

    internal Vector3 BeakPoint=>head.ToGlobal(P(0,-.099f,1.131f));
    internal Vector3 LurePoint=>dewLamp.ToGlobal(P(0,-.513f,.382f));

    void FisherPose(Unit u,float time,float run,float alert,float cast,float hit,float hurt,float fall)
    {
        bool echo=ValeHunts.Echo(u);
        float previous=echo?Pulse(-7,1,16,hit+ValeHunts.Recoil):0;
        float hold=cast*(1-Rise(-6,1,hit));
        float strike=Max(previous,Pulse(-7,1,16,hit)*(cast>.01f?1:0));
        float breath=Cos(time*.078f);
        float rest=(1-alert)*(1-run)*(1-fall);
        float watch=Pulse(29,86,165,time%268)*rest;
        float kick=Pulse(31,53,79,time%268)*rest;
        float action=Rise(0,.271f,cast)*(1-Rise(2,31,hit));
        float wing=Max(.86f*strike,hold*.761f+run*.26f);
        float wingbeat=Sin(time*.404f);
        float lift=1.414f+.034f*breath+.053f*run*Abs(Sin(gait*.633f))-.171f*strike-.361f*watch-.913f*fall;
        hips.Position=P(-.112f*rest,lift,0);
        hips.Rotation=P(.076f+.321f*strike-.114f*hold+.241f*run+.184f*watch,0,.053f*breath-.241f*hurt+1.611f*fall);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            arms[i].Rotation=P(.037f+.21f*run,-s*(.041f+wing*.81f),s*(.163f+wing*(.867f+.236f*wingbeat)));
            fanWing[i].Rotation=P(.108f+wing*.247f,-s*(.137f+wing*.461f),s*wing*.38f);
            float gaitTime=gait*.713f+i*PI;
            float oneLeg=i==1?rest:0;
            float stride=Cos(gaitTime)*run;
            var at=hips.Basis*feet[i].Position;
            var target=P(at.X,.057f-lift+oneLeg*(.68f+kick*.104f)+.269f*run*Max(0,Sin(gaitTime)),.373f*stride+.319f*oneLeg);
            var leg=hips.Basis.Inverse()*target-feet[i].Position;
            float reach=Min(1.456f,leg.Length());
            float bend=PI-Acos(Clamp((.71f*.71f+.747f*.747f-reach*reach)/(2*.71f*.747f),-1,1));
            float top=Atan2(-leg.Z,-leg.Y)+Atan2(.747f*Sin(bend),.71f+.747f*Cos(bend));
            feet[i].Rotation=P(top,0,0);
            tarsus[i].Rotation=P(-bend,0,0);
            hoof[i].Rotation=P(bend-top-hips.Rotation.X+.632f*oneLeg,s*.253f,0);
        }
        tail.Rotation=P(.054f*breath+.211f*strike-.127f*run,.118f*Sin(time*.091f),0);
        var a=P(0,.136f,.263f);
        var b=P(0,.416f,.887f+.174f*strike);
        var c=P(.096f*breath,.744f,-.41f-.36f*hold+.943f*strike);
        var goal=P(.069f*Sin(time*.041f),.947f+.057f*breath+.237f*hold-1.024f*strike-.716f*watch,
            .411f-.316f*hold+1.25f*strike+.523f*watch);
        b+=P(0,-.183f*strike-.411f*watch,0);c+=P(0,-.496f*strike-.635f*watch,.524f*watch);
        head.Rotation=P(.124f+.245f*watch-.246f*hold+.135f*strike-.144f*run,
            .561f*Cos(.029f*time)*rest,.171f*Sin(.047f*time)*(1-alert)+.242f*hurt);
        float y=(hips.Transform*(goal+head.Basis*P(0,-.199f,1.132f))).Y;
        if(fall==0 && y<.162f)goal.Y+=.162f-y;
        var p=a;
        for(int i=0;i<cervical.Length;i++)
        {
            float t=(i+1)/(float)cervical.Length;
            float k=1-t;
            var q=a*(k*k*k)+b*(3*k*k*t)+c*(3*k*t*t)+goal*(t*t*t);
            var d=q-p;
            var joint=cervical[i];
            joint.Position=p;
            joint.Quaternion=new Quaternion(Vector3.Up,d.Normalized());
            joint.Scale=P(1,Max(.53f,d.Length()/.181f),1);
            p=q;
        }
        head.Position=goal;
        lowerBill.Rotation=P(.031f+.188f*hold+.137f*strike+.057f*watch,0,0);
        dewLamp.Rotation=P(-.24f+.233f*breath-.51f*strike,.258f*Sin(time*.093f),0);
        dewLamp.Scale=Vector3.One*(1+.364f*hold+.134f*action+.073f*breath);
    }
}
