using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;
internal sealed partial class Critter
{
    static readonly Color porcelainWhite=new("fff3dc"),cobalt=new("254189"),frostBlue=new("75cef0"),
        underglaze=new("3469af"),lobster=new("ee673c"),brickRed=new("9b3346"),abalone=new("44b7a5");
    readonly Node3D[] claw=new Node3D[2],mandible=new Node3D[2],potsherd=new Node3D[5];
    Node3D openLine=null!;
    static void ChinaBowl(Geometry g)
    {
        Vector3 Pot(float radius,float y,float a)=>P(.84f*radius*Cos(a),y,.719f*radius*Sin(a));
        (float r,float y,Color glaze)[] profile=[
            (.27f,-.175f,cobalt),(.77f,-.101f,underglaze),(.844f,-.049f,frostBlue),(.903f,-.018f,porcelainWhite),
            (.96f,.012f,underglaze),(1,.042f,cobalt),(.969f,.089f,plume),(.936f,.106f,porcelainWhite),
            (.948f,.227f,porcelainWhite),(.883f,.336f,cobalt),(.819f,.421f,porcelainWhite),(.703f,.511f,porcelainWhite),
            (.586f,.579f,frostBlue),(.469f,.596f,underglaze),(.471f,.666f,cobalt),(.419f,.69f,porcelainWhite),
            (.394f,.64f,porcelainWhite),(.301f,.61f,frostBlue),(.03f,.616f,frostBlue)];
        const int n=60;
        for(int i=0;i<n;i++)
        {
            float a=Tau*i/n,b=Tau*(i+1)/n;
            var outside=P(Cos(a),0,Sin(a));
            for(int j=1;j<profile.Length;j++)
            {
                var before=profile[j-1];var v=profile[j];
                var tone=v.glaze;
                if(j==9 && i%5==1)tone=glint;
                if(j==13 && i%5>1)tone=porcelainWhite;
                if(j is 7 or 8 && i%3==0)tone=j==8?frostBlue:underglaze;
                var normal=outside*(v.y-before.y)+Vector3.Up*(before.r-v.r);
                g.Quad(Pot(before.r,before.y,a),Pot(v.r,v.y,a),Pot(v.r,v.y,b),
                    Pot(before.r,before.y,b),tone,normal);
            }
            // Double cobalt wave circling a raised foot ring. Inlay trails
            // off at the chipped front and rejoins under the crack.
            if(i is >=12 and <=17)continue;
            Vector3 Curl(float phase)
            {
                float y=.432f+.071f*Sin(6*phase);
                return Pot(.806f-(y-.433f)*1.227f+.026f,y,phase);
            }
            g.Pole(Curl(a),Curl(b),.025f,.026f,underglaze,5);
            if(i%5==1)g.Ball(Pot(.78f,.469f,a),P(.044f,.041f,.047f),i%2==0?cobalt:teal,7,4);
        }
        g.Ball(P(0,.614f,0),P(.281f,.053f,.228f),porcelainWhite);
        for(int i=0;i<6;i++)
        {
            var p=Pot(.272f,.657f,Tau*i/6);
            var q=Pot(.051f,.663f,Tau*i/6+.19f);
            var d=P(-p.Z,0,p.X)*.326f;
            var m=p.Lerp(q,.49f);
            g.Quad(p,m-d,q,m+d,underglaze,Vector3.Up);
        }
        g.Ball(P(0,.671f,0),P(.083f,.043f,.081f),gold);
        for(int i=0;i<3;i++)
        {
            var p=Pot(.958f,.191f,PI*.5f+(i-1)*.243f);
            g.Ball(p,P(.037f,.034f,.036f),cobalt);
        }
    }
    void Teapot()
    {
        var g=new Geometry();
        g.Ball(P(0,-.013f,0),P(.707f,.347f,.63f),lobster,15,8);
        g.Ball(P(0,-.191f,.124f),P(.524f,.204f,.536f),muzzle,11,7);
        g.Build(hips);
        g=new();
        ChinaBowl(g);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            g.Pole(P(s*.574f,.153f,-.237f),P(s*.929f,.39f,-.328f),.117f,.023f,cobalt,6);
            g.Pole(P(s*.547f,.183f,-.366f),P(s*.793f,.451f,-.54f),.111f,.012f,porcelainWhite,6);
        }
        g.Build(tail);
        openLine=new Node3D();tail.AddChild(openLine);
        Vector3[] fracture=[P(0,.651f,.276f),P(-.073f,.539f,.443f),P(.061f,.453f,.586f),
            P(-.071f,.311f,.662f),P(.067f,.174f,.709f),P(-.033f,.072f,.737f)];
        for(int i=0;i<2;i++)
        {
            g=new();
            float w=i==0?.043f:.022f;
            for(int j=1;j<fracture.Length;j++)
            {
                var f=i*P(0,.025f,.027f);
                g.Pole(fracture[j-1]+f,fracture[j]+f,w,w,i==0?coal:aqua,5);
            }
            g.Build(i==0?tail:openLine,false);
        }

        head.Position=P(0,.031f,.527f);
        g=new();
        g.Ball(Vector3.Zero,P(.391f,.248f,.227f),brickRed,12,8);
        g.Ball(P(0,-.049f,.077f),P(.382f,.19f,.193f),lobster,12,8);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            g.Pole(P(s*.171f,.004f,.103f),P(s*.239f,.406f,.213f),.074f,.067f,brickRed);
            g.Ball(P(s*.24f,.43f,.192f),P(.14f,.17f,.142f),porcelainWhite,10,7);
            var p=P(s*.052f,-.077f,.218f);
            g.Pole(p,p+P(s*.112f,.061f,.103f),.031f,.056f,brickRed);
            g.Pole(p+P(s*.112f,.061f,.103f),p+P(s*.267f,.11f,.34f),.049f,.012f,plume);
        }
        g.Build(head);
        eyes.Position=P(0,.463f,0);Face(.235f,.093f,.121f,.312f,new("3d86b5"));
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            var arm=arms[i];
            arm.Position=P(.497f*s,.008f,.314f);
            g=new();
            var joint=P(.427f*s,.083f,-.151f);
            var wrist=P(.476f*s,.138f,.387f);
            g.Pole(Vector3.Zero,joint,.146f,.117f,brickRed,9);
            g.Ball(joint,P(.187f,.157f,.166f),lobster);
            g.Pole(joint,wrist,.128f,.159f,lobster,9);
            g.Pole(joint.Lerp(wrist,.49f),joint.Lerp(wrist,.721f),.156f,.164f,glint,9);
            g.Build(arm);
            claw[i]=new Node3D{Position=wrist};arm.AddChild(claw[i]);
            g=new();
            g.Ball(P(0,0,.19f),P(.31f,.253f,.369f),cobalt,13,9);
            g.Ball(P(0,.061f,.18f),P(.293f,.24f,.313f),porcelainWhite,14,9);
            for(int l=0;l<5;l++)
            {
                var at=P(.206f*Cos(l*1.257f),.244f,.179f+.22f*Sin(l*1.257f));
                g.Pole(at,P(0,.317f,.164f),.058f,.024f,underglaze,6);
            }
            g.Ball(P(0,.313f,.169f),P(.054f,.032f,.062f),gold);
            g.Pole(P(.179f*s,.07f,.241f),P(.243f*s,.065f,.53f),.155f,.132f,cobalt);
            g.Pole(P(.243f*s,.065f,.53f),P(-.048f*s,.114f,.922f),.135f,.021f,porcelainWhite);
            g.Build(claw[i]);
            mandible[i]=new Node3D{Position=P(-.19f*s,.02f,.347f)};claw[i].AddChild(mandible[i]);
            g=new();
            g.Pole(Vector3.Zero,P(-.056f*s,-.013f,.278f),.139f,.092f,underglaze);
            g.Pole(P(-.056f*s,-.013f,.278f),P(.137f*s,.045f,.549f),.097f,.015f,glint);
            g.Build(mandible[i]);
            for(int j=0;j<4;j++)
            {
                var foot=feet[(j%2)*2+i];
                foot.Position=P(.493f*s,-.112f,-.094f);
                float z=.384f-.247f*j;
                var mid=P((.337f+.094f*Sin(j))*s,.227f,z*1.26f);
                var heel=P((.592f+.164f*Sin(j))*s,-.346f,z*1.791f);
                g=new();
                g.Pole(P(0,0,z*.621f),mid,.074f,.1f,brickRed,6);
                g.Ball(mid,Vector3.One*.103f,lobster);
                g.Pole(mid,heel,.093f,.049f,lobster,6);
                g.Pole(heel,heel+P(-.087f*s,-.167f,.034f),.052f,.014f,cobalt,5);
                g.Build(foot);
            }
        }
        for(int i=0;i<5;i++)
        {
            potsherd[i]=new Node3D();body.GetParent().AddChild(potsherd[i]);
            g=new();
            var d=P(.131f,.027f,0);
            g.Tri(-d,d,Vector3.Back*.228f,i%2==0?cobalt:glint,Vector3.Up);
            g.Pole(-d,d,.041f,.023f,i%2==0?glint:underglaze);
            g.Build(potsherd[i]);
        }
    }

    bool sorting;
    Vector3 collection;
    float facingHeap;
    void TeapotPose(Unit u,float t,float run,float alert,float cast,float hit,float hurt,float fall)
    {
        float open=cast*(1-Rise(-5,5,hit));
        float strike=cast*Pulse(-8,2,23,hit);
        float recovery=cast*Pulse(0,8,56,hit);
        int side=u.Action.Charge;
        float idle=alert==0 && fall==0 && run==0 && cast==0?1:0;
        float pick=Pulse(41,81,118,t%284)*idle;
        float click=Sin(t*.71f);
        hips.Position=P(-.152f*side*strike,.66f+.031f*Cos(t*.089f)+.073f*Abs(Sin(gait))*run-.159f*strike-.292f*fall,.261f*strike);
        hips.Rotation=P(.031f*Sin(.071f*t)+.121f*pick+.185f*strike-.101f*open,-.474f*side*cast*(1-Rise(9,53,hit))-.403f*run,
            -.167f*hurt+.046f*open*click+2.057f*fall);
        tail.Position=P(0,.098f-.05f*hurt+.09f*recovery,0);
        tail.Rotation=P(-.24f*recovery,.06f*Cos(t*.061f)+.069f*open*click,-.037f*click*open);
        openLine.Visible=recovery>0;
        openLine.Position=P(0,.019f*Cos(t*.38f),.017f);
        head.Rotation=P(.391f*pick-.149f*open,.283f*Sin(.057f*t)*idle,-.067f*Cos(.054f*t));
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            float reach=(t%284>75?s:-s)*pick;
            arms[i].Rotation=P(.19f+.394f*reach-.813f*open,.245f*s*open-.697f*s*strike,s*(.337f*open+.146f*click*open));
            claw[i].Rotation=P(.216f+reach*.22f-.57f*open,-s*(.621f-.53f*open+.173f*strike),s*(.114f+.177f*click*open));
            mandible[i].Rotation=P(0,-s*(.25f+.7f*open+.191f*open*click-.287f*strike+.147f*pick),0);
            for(int j=0;j<2;j++)
            {
                float phase=gait*1.52f+i*PI+j*PI;
                var leg=feet[2*j+i];
                leg.Rotation=P(.067f*strike,.214f*Sin(phase)*run+s*.08f*click*open,
                    s*(.249f*Max(Cos(phase),0)*run+.141f*strike-.056f*open));
            }
        }
        if(!sorting && idle==1)
        {
            sorting=true;
            collection=shade.Position;
            facingHeap=facing;
        }
        float sort=sorting && body.Position.DistanceTo(collection)<.41f?idle:0;
        float phase0=t%284*sort;
        float flight=Pulse(47,76,108,phase0)*sort;
        for(int i=0;i<5;i++)
        {
            var obj=potsherd[i];obj.Visible=sorting;
            if(!sorting)continue;
            float dx=i==4?-.914f+1.828f*Rise(51,99,phase0)-1.828f*Rise(119,259,phase0):SignOf(i)*(.831f+i*.133f);
            var position=P(dx,.04f+(i==4?.497f*flight:0),1.566f+Sin(i*3.71f)*.219f);
            obj.Position=collection+position.Rotated(Vector3.Up,facingHeap);
            obj.Rotation=P(.094f,i+facingHeap,i==4?flight*1.57f:0);
        }
    }
}
