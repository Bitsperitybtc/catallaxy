using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;
internal sealed partial class Critter
{
    static readonly Color coalSkin=new("322341"),sootBlue=new("434275"),darkGill=new("a73b37"),
        sparks=new("ffb34e"),cinder=new("ff6040"),straw=new("ffe781");
    readonly Node3D[] spine=new Node3D[5];
    void Salamander()
    {
        var g=new Geometry();
        g.Ball(P(0,.015f,-.187f),P(.415f,.356f,.741f),coalSkin,14,9);
        g.Ball(P(0,-.061f,-.092f),P(.394f,.328f,.667f),darkGill,12,8);
        g.Ball(P(0,.061f,-.169f),P(.417f,.349f,.694f),sootBlue,14,9);
        for(int i=0;i<8;i++)
        {
            float t=i/7f;
            Vector3 p=P(0,.337f+.037f*Sin(t*PI),.226f-t*.862f);
            g.Pole(p,p+P(0,.191f+.079f*Sin(i),-.123f),.081f,.005f,i%2==0?cinder:sparks);
            for(int s=-1;s<=1;s+=2)
            {
                float x=.216f+.073f*Cos(i*4.8f);
                g.Ball(p+P(s*x,-.106f,0),P(.102f,.063f,.092f),i%3==0?straw:sparks);
            }
        }
        g.Build(hips);
        tail.Position=P(0,.022f,-.725f);
        for(int i=0;i<5;i++)
        {
            var j=spine[i]=new Node3D{Position=i==0?default:P(0,0,-.273f)};
            if(i==0)tail.AddChild(j);else spine[i-1].AddChild(j);
            g=new();
            float r=.231f-.037f*i;
            g.Pole(default,P(0,0,-.295f),r,r-.037f,coalSkin,9);
            g.Ball(default,P(r,r*.97f,r),sootBlue,9,6);
            g.Pole(P(0,0,-.13f),P(0,0,-.189f),r*.951f,r*.897f,cinder,9);
            g.Pole(P(0,r*.76f,0),P(0,r+.116f,-.17f),.079f,.006f,sparks);
            if(i==4)
            {
                g.Ball(P(0,0,-.27f),P(.128f,.131f,.169f),cinder);
                g.Pole(P(0,.021f,-.34f),P(0,.22f,-.57f),.093f,.006f,straw);
            }
            g.Build(j);
        }
        head.Position=P(0,.221f,.446f);
        g=new();
        g.Ball(P(0,.011f,.069f),P(.592f,.389f,.537f),sootBlue,16,10);
        g.Ball(P(0,-.087f,.142f),P(.568f,.302f,.511f),coalSkin,16,9);
        g.Ball(P(0,-.219f,.226f),P(.435f,.164f,.419f),sparks,14,7);
        g.Ball(P(0,-.109f,.356f),P(.395f,.158f,.316f),coalSkin,13,6);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            g.Ball(P(s*.379f,.133f,.229f),P(.232f,.276f,.282f),coalSkin,12,7);
            g.Ball(P(s*.351f,-.123f,.481f),P(.094f,.061f,.063f),cinder,8,6);
            g.Ball(P(s*.117f,.018f,.601f),P(.029f,.034f,.015f),indigo);
            g.Pole(P(0,-.196f,.661f),P(s*.154f,-.157f,.622f),.016f,.014f,umber);
            var fan=new Geometry();
            ears[i].Position=P(s*.54f,.086f,-.047f);
            for(int j=0;j<4;j++)
            {
                var baseP=P(0,-j*.073f,0);
                var tip=baseP+P(s*.36f,.42f-.179f*j,-.396f);
                fan.Pole(baseP,tip,.084f,.007f,j%2==0?cinder:darkGill);
                fan.Ball(tip,Vector3.One*.058f,sparks);
            }
            fan.Build(ears[i]);
        }
        for(int j=-1;j<=1;j++)
            g.Ball(P(j*.149f,.361f,.08f),P(.113f,.048f,.097f),j==0?straw:cinder);
        g.Build(head);
        Face(.346f,.151f,.176f,.495f,new("fc912c"));eyes.Position=P(0,.139f,0);
        for(int i=0;i<4;i++)
        {
            int s=SignOf(i);
            var a=P(s*.211f,-.104f,-.079f);
            var b=P(s*.327f,-.357f,.014f);
            feet[i].Position=P(s*.298f,-.081f,i<2?.189f:-.463f);
            g=new();
            g.Pole(default,a,.149f,.126f,sootBlue);
            g.Pole(a,b,.137f,.103f,coalSkin);
            g.Ball(b,P(.153f,.098f,.148f),darkGill);
            for(int j=-1;j<=1;j++)
            {
                var end=b+P(j*.113f+s*.039f,-.034f,.219f);
                g.Pole(b,end,.053f,.031f,cinder);
                g.Ball(end,Vector3.One*.049f,sparks);
            }
            g.Build(feet[i]);
        }
    }

    void NewtPose(Unit u,float time,float run,float alert,float cast,float hit,float hurt,float fall)
    {
        float draw=Pulse(0,.57f,.754f,cast);
        float glide=Pulse(.66f,.84f,1.027f,cast)*(1-Rise(0,11,hit));
        float press=Pulse(-1,4,36,hit);
        float rest=(1-alert)*(1-run);
        float a=Sin(time*.057f),b=Sin(gait*.59f);
        hips.Position=P(0,.54f+.043f*a-.16f*rest-.119f*draw-.139f*glide-.141f*press-.193f*fall,0);
        hips.Rotation=P(.076f*a-.183f*draw+.128f*glide-.27f*hurt,.14f*b*run+.063f*a*rest,.057f*b*run+1.84f*fall);
        head.Rotation=P(-.323f+.073f*a+.31f*rest-.195f*draw+.28f*press,.11f*b*run,.129f*rest);
        eyes.Scale*=P(1,1-.944f*rest,1);
        for(int i=0;i<2;i++)
            ears[i].Rotation=P(.33f*a-.41f*glide,SignOf(i)*(.57f*draw-.51f*glide),SignOf(i)*(.116f*a+.51f*alert));
        for(int i=0;i<5;i++)
            spine[i].Rotation=P(.031f+.047f*Sin(time*.095f-i*.61f)+.063f*draw,
                .184f*Sin(time*.121f-i*.83f)+.121f*run*b+.379f*rest-.094f*glide,0);
        for(int i=0;i<4;i++)
        {
            int s=SignOf(i);
            float step=Sin(gait*.669f+i*PI*.52f);
            feet[i].Rotation=P(.654f*step*run+.924f*glide,-s*.285f*a,s*(.314f*rest+.234f*draw));
        }
    }
}
