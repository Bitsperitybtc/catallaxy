using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;

internal sealed partial class Critter
{
    static readonly Color mist=new("dbffdd"),sage=new("6bcfb3"),deepPine=new("1b4549"),
        snow=new("fff6d8");
    Node3D[] ankles=[];

    void Lynx()
    {
        ankles=[new(),new(),new(),new()];
        var g=new Geometry();
        g.Ball(P(0,.038f,.011f),P(.284f,.32f,.647f),sage,14,9);
        g.Ball(P(0,.028f,.229f),P(.318f,.356f,.398f),mist,13,9);
        g.Ball(P(0,.029f,-.35f),P(.294f,.298f,.318f),teal,12,8);
        for(int i=0;i<5;i++)
        {
            float x=i*.137f;
            for(int s=-1;s<=1;s+=2)
            {
                var a=P(s*.05f,.283f,.083f-x);
                var b=P(s*(.19f+.031f*Cos(i*3)),.078f,-.157f-x);
                g.Pole(a,b,.072f,.008f,deepPine,7);
            }
        }
        for(int i=0;i<12;i++)
        {
            float a=Tau*i/12;
            var at=P(.313f*Sin(a),.106f+.303f*Cos(a),.341f);
            g.Ball(at,P(.109f,.14f,.134f),i%2==0?pine:teal,9,6);
        }
        g.Ball(P(0,-.157f,.507f),P(.093f,.106f,.094f),amber);
        g.Ball(P(0,-.152f,.584f),P(.061f,.081f,.046f),sprout);
        g.Build(hips);
        tail.Position=P(0,.067f,-.53f);
        g=new();
        g.Pole(default,P(0,.21f,-.271f),.084f,.125f,sage,9);
        g.Pole(P(0,.21f,-.271f),P(0,.327f,-.399f),.125f,.093f,coal,9);
        g.Ball(P(0,.329f,-.398f),P(.111f,.113f,.101f),deepPine);
        g.Build(tail);
        head.Position=P(0,.314f,.439f);
        g=new();
        g.Ball(default,P(.403f,.338f,.359f),mist,15,10);
        g.Ball(P(0,-.101f,.096f),P(.364f,.244f,.302f),snow,13,9);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            g.Ball(P(s*.193f,.02f,.256f),P(.161f,.162f,.103f),sage,12,8);
            g.Ball(P(s*.077f,-.111f,.332f),P(.118f,.095f,.102f),glint);
            g.Ball(P(s*.252f,-.092f,.316f),P(.056f,.025f,.022f),new("ffa778"),8,5);
            g.Pole(P(s*.094f,.123f,.319f),P(s*.24f,.183f,.237f),.022f,.012f,deepPine);
            for(int j=0;j<3;j++)
            {
                float y=.049f-.073f*j;
                g.Pole(P(s*.299f,y,.074f),P(s*(.499f-.021f*j),y-.113f,-.131f),
                    .114f,.006f,j==0?sage:j==2?mist:snow,9);
                g.Pole(P(s*.152f,-.113f+.027f*j,.362f),P(s*(.448f+.014f*j),-.153f+.062f*j,.381f),
                    .009f,.001f,snow,4);
            }
            var h=new Geometry();
            ears[i].Position=P(s*.263f,.196f,-.048f);
            var tip=P(s*.122f,.314f,-.093f);
            h.Pole(default,tip,.161f,.04f,deepPine,9);
            h.Pole(P(0,0,.097f),tip+P(-s*.017f,-.047f,.051f),.079f,.006f,amber,7);
            h.Pole(tip,tip+P(s*.028f,.195f,-.042f),.045f,.004f,coal,6);
            h.Pole(tip-P(0,.042f,0),tip+P(s*.099f,.119f,-.077f),.033f,.006f,coal,6);
            h.Build(ears[i]);
        }
        for(int i=-1;i<=1;i++)
            g.Pole(P(i*.109f,.268f,.172f),P(i*.071f,.131f+Abs(i)*.041f,.327f),
                .045f,.002f,i==0?pine:teal,6);
        g.Ball(P(0,-.074f,.433f),P(.052f,.033f,.029f),coal,9,6);
        g.Ball(P(-.018f,-.06f,.46f),P(.013f,.009f,.007f),snow);
        g.Build(head);
        Face(.165f,.083f,.097f,.352f,new("ffab38"));
        eyes.Position=P(0,.012f,0);
        for(int i=0;i<4;i++)
        {
            bool front=i<2;
            feet[i].AddChild(ankles[i]);
            var knee=P(0,-.275f,front?-.038f:.077f);
            g=new();
            g.Pole(default,knee,front?.111f:.144f,.087f,front?mist:teal,9);
            g.Ball(default,front?P(.112f,.164f,.122f):P(.146f,.218f,.172f),front?mist:sage,10,7);
            g.Build(feet[i]);
            ankles[i].Position=knee;
            g=new();
            g.Pole(default,P(0,-.211f,.019f),.091f,.081f,deepPine,9);
            g.Pole(P(0,-.135f,.013f),P(0,-.19f,.016f),.093f,.094f,front?amber:teal,8);
            g.Ball(P(0,-.233f,.063f),P(.111f,.093f,.145f),snow,11,7);
            for(int k=-1;k<=1;k++)g.Ball(P(.052f*k,-.255f,.153f),P(.046f,.059f,.071f),mist,7,5);
            g.Build(ankles[i]);
        }
    }

    void LynxPose(Unit u,float time,float run,float cast,float hit,float hurt,float fall)
    {
        float age=time-39*u.Id-.33f-u.SpawnTick;
        float leap=u.Action.Slot==Slot.R?1:0;
        float claw=u.Action.Slot==Slot.Basic?1:0;
        float takeoff=Pulse(.24f,.55f,.81f,cast)*leap;
        float air=Sin(PI*Rise(.58f,1,cast))*leap;
        float swipe=Pulse(.23f,1,1.92f,cast+Max(hit,0)/12)*claw;
        float land=Pulse(-1,4,14,hit)*leap;
        float cycle=gait*.494f;
        float stretch=run*Cos(cycle*2);
        float tremor=Sin(time*.082f);
        float wind=run*.082f+.72f*takeoff-.52f*air-.18f*hurt;
        float look=u.Target<0 && u.Action.Ready && run==0?.357f*Sin(time*.044f):0;
        float cower=takeoff*.153f+land*.117f+fall*.298f;
        hips.Position=P(0,.578f-cower+.024f*tremor+.053f*stretch+1.14f*air+swipe*.142f,.28f*swipe);
        hips.Rotation=P(.116f*stretch-.372f*air+.31f*land-.23f*swipe+.139f*hurt,
            swipe*.228f,.117f*swipe+fall*1.52f);
        hips.Scale*=Max(.02f,Rise(-1,12,age));
        head.Rotation=P(-.197f+wind*.31f+.097f*tremor+.17f*swipe,look,.098f*Sin(time*.051f));
        tail.Rotation=P(-.139f+.232f*Cos(time*.16f)+wind,.431f*Sin(time*.131f),0);
        for(int i=0;i<2;i++)
            ears[i].Rotation=P(.081f*Sin(time*.215f+i*1.3f)+.67f*hurt+wind,-SignOf(i)*.042f,-SignOf(i)*.066f);
        for(int i=0;i<4;i++)
        {
            bool front=i<2;
            int s=SignOf(i);
            float stride=cycle+(i is 0 or 3?PI:0);
            float bend=run*Max(0,Sin(stride));
            float step=run*Cos(stride)*.797f;
            float rake=front?swipe*(s<0?1.39f:.68f):0;
            feet[i].Position=P(s*(front?.172f:.153f),.031f+.083f*bend,front?.336f:-.364f);
            feet[i].Rotation=P(step+(front?-air:air)*.94f-rake+.61f*cower,0,s*(.092f+rake*.056f));
            ankles[i].Rotation=P(-step*.53f+.872f*bend+(front?.235f:-.091f)*air+.212f*rake-.97f*cower,0,0);
        }
        shade.Scale*=1-.45f*air;
    }
}
