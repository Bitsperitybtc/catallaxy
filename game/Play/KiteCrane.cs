using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    Action Rigging(Pitch footing)
    {
        const float h=3.046f;
        var yard=new Joinery(House.Inn);
        yard.CraneBoom();
        var apron=new Joinery(House.Boats);
        apron.BaitCrate();
        var stringer=new Joinery(House.Inn);
        stringer.JackLine();
        return ()=>
        {
            var boom=MovingPart(yard,footing,P(0,h,0),6.382f,.62f);
            var load=MovingPart(apron,footing,P(5.127f,1.862f,0),6.419f);
            var line=MovingPart(stringer,footing,P(5.127f,1.862f,0),6.419f);
            turns.Add((footing.At,tick=>
            {
                double phase=tick*(2*Math.PI/1280);
                float elbow=Sin((float)phase);
                float yaw=footing.Yaw-.616f+.516f*Sin(elbow*1.63f);
                float length=2.215f+.938f*Cos((float)phase*2+.473f);
                float right=Sin((float)phase*7)*.047f;
                boom.Rotation=P(0,yaw,0);
                var position=boom.Position+P(5.127f,2.413f-length,0).Rotated(Vector3.Up,yaw);
                line.Position=position;line.Scale=P(1,length,1);line.Rotation=P(0,yaw,0);
                load.Rotation=P(right,yaw+.42f*elbow,.063f*Cos((float)phase*9));
                load.Position=position;
            }));
        };
    }
}

internal sealed partial class Joinery
{
    static readonly Color
        wharf=Paint("805240",.666f),cordage=Paint("d6a467",.625f),bottle=Paint("2b585b",.657f),
        tidewood=Paint("476d67",.664f),spar=Paint("744536",.736f),ropeGold=Paint("bb763e",.655f),
        dryReed=Paint("cf9a43",.24f),beak=Paint("ef963c",.456f),buoyRed=Paint("c83833",.328f),
        limewash=Paint("ffedc5",.243f),tideBlack=Paint("292939",.529f),tideBlue=Paint("18808c",.629f);

    void TrawlCap(Vector3 foot,float h,Color shade,float r=.133f)
    {
        var top=foot+Vector3.Up*h;
        Line(foot,top,r,shade,9);
        Band(foot,r*1.239f,h*.19f,bottle);
        for(int i=1;i<=3;i++)Band(top-P(0,.044f*i+.127f,0),r+.028f,.037f,i==1?cordage:oak);
        Band(top-P(0,.127f,0),r*1.11f,.141f,inkBlue);
        Band(top,r*1.16f,.053f,brass);
        Band(top+Vector3.Up*.052f,r,.029f,cream);
    }
    void SpanRope(Vector3 start,Vector3 stop,float sag,float radius,int segments=14)
    {
        var last=start;
        for(int k=1;k<=segments;k++)
        {
            float t=(float)k/segments;
            var next=start.Lerp(stop,t)-P(0,4*t*(1-t)*sag,0);
            Line(last,next,radius,k%2==0?cordage:pine,5);last=next;
        }
    }

    internal void CranePier()
    {
        var mast=P(0,.075f,0);
        for(int i=0;i<3;i++)
        {
            float span=2.51f-.291f*i;
            Box(0,.22f+i*.192f,0,span,.194f,span,i==0?bottle:i==1?oak:wharf);
        }
        Band(mast+P(0,.551f,0),.931f,.274f,tideBlack,14);
        g.Pole(P(0,.61f,0),P(0,3.126f,0),.381f,.281f,cedar,12);
        for(int i=0;i<4;i++)
        {
            float angle=(i+.5f)*PI/2;
            var corner=P(Sin(angle),0,Cos(angle));
            var a=corner*1.058f+Vector3.Up*.593f;
            var b=corner*.183f+Vector3.Up*2.813f;
            Beam(a,b,.302f,oak);
            Beam(a+P(0,.091f,0),a+P(0,.391f,0),.337f,tideBlack);
            Nail(a+P(0,.088f,.131f),.083f,brass);
            Beam(a,b+P(0,.171f,0),.134f,bottle);
        }
        for(int j=0;j<4;j++)Band(P(0,1.999f+j*.106f,0),.582f-.027f*j,.091f,j==3?cordage:inkBlue,13);
        Band(P(0,2.728f,0),.597f,.237f,tideBlack,14);
        Band(P(0,2.969f,0),.536f,.087f,brass,14);
        TrawlCap(P(.94f,.411f,.939f),1.81f,wharf);
        Lantern(P(.946f,2.43f,.939f),.896f,tideBlue);
        var gear=P(-.778f,1.329f,.928f);
        Line(gear,gear+P(0,0,.329f),.376f,wharf,14);
        for(int i=0;i<11;i++)
        {
            float angle=Tau*i/11;
            g.Box(gear+P(Cos(angle),Sin(angle),0)*.417f+P(0,0,.283f),P(.173f,.13f,.238f),brass,0,angle);
        }
        Line(gear+P(0,0,.317f),gear+P(0,0,.381f),.362f,inkBlue,14);
        Line(gear+P(0,0,.38f),gear+P(0,0,.42f),.30f,oldGold,14);
        Beam(gear+P(0,0,.41f),gear+P(.28f,.267f,.46f),.173f,tideBlack);
        Line(gear+P(.28f,.267f,.436f),gear+P(.28f,.267f,.727f),.051f,pine);
    }

    internal void CraneBoom()
    {
        // The entire crane recalls a fishing bird. The two timber cheeks
        // overlap the tongue of the boom like long feathers on a folded wing.
        Band(P(0,-.061f,0),.463f,.366f,tideBlue,13);
        Beam(P(0,.064f,0),P(-.273f,3.51f,0),.342f,wharf);
        for(int i=0;i<4;i++)Band(P(-.268f,3.182f+i*.089f,0),.29f,.08f,i%2==0?inkBlue:brass);
        var capstone=P(-.298f,3.576f,0);
        g.Pole(capstone,capstone+P(0,.488f,0),.394f,.043f,tideBlue,6);
        Nail(capstone+Vector3.Up*.522f,.121f,brass);
        Beam(P(-1.767f,.336f,0),P(5.249f,2.591f,0),.296f,walnut);
        foreach(int s in new[]{-1,1})
        {
            float z=.29f*s;
            var baseP=P(-1.527f,.128f,z);
            var nose=P(4.975f,2.306f,z*.581f);
            Beam(baseP,nose,.217f,spar);
            Beam(P(-1.64f,.604f,z),P(4.733f,2.712f,z*.581f),.154f,tideBlue);
            Beam(P(-1.331f,.129f,z),P(-.284f,2.76f,0),.224f,oak);
            Beam(P(-.048f,.126f,z),P(2.917f,1.634f,z*.81f),.191f,oak);
            Line(P(-.24f,3.256f,z*.47f),nose,.037f,inkBlue);
            Line(P(-.27f,3.166f,z*.93f),nose-P(2.49f,.676f,-.044f*s),.051f,oldGold);
            Line(P(-.24f,3.252f,z*.63f),baseP,.029f,cordage);
            for(int j=0;j<13;j++)
            {
                var joint=baseP.Lerp(nose,(j+.44f)/13);
                g.Box(joint+P(0,.134f,0),P(.109f,.609f,.167f),j%3==0?brass:wharf,0,.43f);
                Nail(joint+P(0,.061f,s*.119f),.054f,brass);
            }
            Box(-1.59f,-.279f,z,.97f,.721f,.642f,salt);
            for(int i=0;i<3;i++)Box(-1.958f+i*.349f,-.273f,z,.096f,.799f,.686f,inkBlue);
        }
        var skull=P(4.913f,2.551f,0);
        g.Ball(skull,P(.63f,.362f,.424f),limewash,13,6);
        g.Ball(skull+P(-.121f,.237f,0),P(.483f,.203f,.376f),buoyRed,11,5);
        var snout=skull+P(.461f,.041f,0);
        g.Pole(snout,snout+P(.937f,-.152f,0),.184f,.023f,beak,5);
        foreach(int s in new[]{-1,1})
        {
            var eye=skull+P(.215f,.037f,.357f*s);
            Nail(eye,.143f,tideBlack);
            Nail(eye+P(.026f,.035f,.09f*s),.043f,cream);
            for(int i=0;i<4;i++)
            {
                var root=skull+P(-.217f,.014f-i*.031f,.211f*s);
                g.Pole(root,root+P(-1.269f+.072f*i,.016f-.182f*i,.2f*s),
                    .186f,.021f,i%2==0?limewash:bottle,5);
            }
        }
        Line(skull-P(-.185f,.187f,.241f),skull+P(.185f,-.187f,.246f),.224f,inkBlue,9);
        Nail(skull+P(.185f,-.187f,.269f),.101f,brass);
        RiverKite(P(.52f,1.663f,.124f),1.231f,.08f);
        Line(P(.542f,1.846f,.113f),P(.51f,3.149f,.116f),.019f,cordage);
        Lantern(P(-1.442f,-.921f,.269f),.981f,tideBlue);
    }
    internal void JackLine()
    {
        Line(P(0,0,0),P(0,1,0),.046f,walnut);
        Line(P(-.053f,0,0),P(-.053f,1,0),.022f,cordage);
    }
    internal void BaitCrate()
    {
        Band(P(0,-.218f,0),.121f,.283f,tideBlack,7);
        Band(P(0,-.163f,0),.149f,.107f,brass,7);
        for(int k=0;k<4;k++)
        {
            float a=PI*.5f*k+PI/4;
            Line(P(0,-.138f,0),P(Cos(a)*.669f,-.833f,Sin(a)*.669f),.031f,cordage);
        }
        Basket(P(0,-1.307f,0),1.221f,.606f);
        for(int i=0;i<8;i++)
        {
            float a=Tau*i/8;
            var q=P(Cos(a)*.396f,-.716f,Sin(a)*.396f);
            g.Ball(q,P(.149f,.207f,.149f),i%2==0?buoyRed:inlay,7,5);
            Band(q,.152f,.059f,cream,8);
        }
    }
}
