using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;
internal sealed partial class Critter
{
    static readonly Color slate=new("48425c"),quartz=new("adadc0"),silver=new("c5d3d9"),agate=new("7e7892"),
        rust=new("975140"),malachite=new("216069"),ochre=new("e9a549");
    static void Block(Geometry g,Vector3 c,Vector3 r,Color color,float yaw=0,float roll=0)
    {
        // Octagonal split stone, bevelled upper and lower courses.
        var basis=Basis.FromEuler(P(0,yaw,roll));
        float dx=.695f,dz=.531f;
        Vector3 Point(int i,int h)
        {
            Vector2 x=(i%8) switch {0=>new(dx,1),1=>new(1,dz),2=>new(1,-dz),3=>new(dx,-1),
                4=>new(-dx,-1),5=>new(-1,-dz),6=>new(-1,dz),_=>new(-dx,1)};
            float k=h==0?.845f:h==1?1:h==2?.969f:.788f;
            return c+basis*(P(x.X*k,h==0?-1:h==1?-.691f:h==2?.736f:1,x.Y*k)*r);
        }
        for(int i=0;i<8;i++)
        {
            var a=Point(i,0);var b=Point(i+1,0);
            g.Tri(c-basis.Y*r.Y,a,b,Tint(color,.621f),-basis.Y);
            g.Tri(c+basis.Y*r.Y,Point(i,3),Point(i+1,3),Tint(color,1.21f),basis.Y);
            for(int j=0;j<3;j++)
            {
                a=Point(i,j);b=Point(i+1,j);
                var d=Point(i,j+1);var e=Point(i+1,j+1);
                float hue=(j==0?.752f:j==1?.918f:1.168f)+.058f*Sin(i*3);
                g.Quad(a,b,e,d,Tint(color,hue),a+b+e+d-4*c);
            }
        }
    }

    void Gatekeeper()
    {
        var g=new Geometry();
        Block(g,P(0,.691f,0),P(.817f,.173f,.403f),slate);
        Block(g,P(0,.834f,.006f),P(.878f,.083f,.448f),malachite);
        Block(g,P(0,.932f,.006f),P(.746f,.035f,.391f),gold);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            Block(g,P(.538f*s,1.194f,0),P(.221f,.248f,.32f),agate,0,s*.081f);
            Block(g,P(.527f*s,1.397f,0),P(.241f,.073f,.306f),slate);
            for(int j=0;j<4;j++)
            {
                float a=.171f+j*.347f;
                var p=P(s*.53f*Cos(a),1.473f+.54f*Sin(a),0);
                Block(g,p,P(.25f,.119f,.344f),j==3?silver:quartz,0,a*s);
                g.Box(p+P(0,0,.341f),P(.142f,.048f,.028f),gold,0,a*s);
            }
            var foot=new Geometry();
            Block(foot,P(0,.224f,.061f),P(.361f,.241f,.513f),slate,-.09f*s);
            Block(foot,P(0,.367f,.011f),P(.342f,.097f,.434f),agate);
            Block(foot,P(0,.444f,.017f),P(.318f,.05f,.39f),quartz);
            for(int j=-1;j<2;j++)
            {
                Block(foot,P(.188f*j,.144f,.434f),P(.091f,.135f,.182f),agate);
                foot.Box(P(.188f*j,.213f,.603f),P(.075f,.036f,.016f),ice);
            }
            foot.Build(feet[i]);
            var limb=new Geometry();
            arms[i].Position=P(s*.858f,1.913f,.015f);
            Block(limb,P(0,0,0),P(.412f,.29f,.449f),agate,s*.268f,-s*.245f);
            Block(limb,P(s*.074f,.177f,0),P(.432f,.17f,.493f),quartz,s*.145f,-s*.193f);
            Block(limb,P(s*.163f,-.41f,-.047f),P(.168f,.273f,.263f),malachite,.048f,s*.25f);
            Block(limb,P(s*.246f,-.812f,.133f),P(.363f,.373f,.477f),slate);
            Block(limb,P(s*.246f,-.612f,.167f),P(.397f,.131f,.521f),agate);
            Block(limb,P(s*.246f,-.513f,.166f),P(.412f,.057f,.523f),ochre);
            for(int j=-1;j<2;j++)
                Block(limb,P(s*(.261f+j*.198f),-1.024f,.51f),P(.105f,.201f,.167f),quartz,0,-s*.09f);
            limb.Box(P(s*.245f,-.751f,.665f),P(.247f,.247f,.037f),malachite,0,PI/4);
            limb.Box(P(s*.245f,-.751f,.699f),P(.122f,.122f,.028f),ice,0,PI/4);
            limb.Build(arms[i]);
        }
        g.Build(hips);
        head.Position=P(0,2.218f,.028f);
        g=new();
        Block(g,P(0,0,0),P(.533f,.421f,.404f),agate);
        Block(g,P(0,.28f,.043f),P(.604f,.163f,.491f),slate);
        Block(g,P(0,.413f,.044f),P(.57f,.083f,.469f),quartz);
        Block(g,P(0,-.015f,.304f),P(.454f,.212f,.179f),ocean);
        Block(g,P(0,-.262f,.33f),P(.263f,.065f,.136f),silver);
        g.Box(P(0,.257f,.533f),P(.221f,.221f,.04f),gold,0,PI/4);
        g.Box(P(0,.256f,.569f),P(.11f,.11f,.04f),malachite,0,PI/4);
        g.Build(head);
        g=new();
        for(int s=-1;s<=1;s+=2)
        {
            g.Box(P(s*.188f,0,.496f),P(.146f,.192f,.057f),ice,0,.104f*s);
            g.Box(P(s*.188f,.025f,.534f),P(.061f,.123f,.019f),glint);
        }
        g.Build(eyes,false);
        g=new();
        for(int i=-2;i<=2;i++)
        {
            float h=.222f+.245f*Cos(i*1.67f);
            if(i%2==0)g.Pole(P(i*.179f,.46f,0),P(i*.248f,.65f+h,0),.116f,.003f,ice,5);
            else Leaf(g,P(i*.179f,.46f,0),P(i*.456f,.894f,-.066f),.146f,teal,Vector3.Back);
        }
        g.Build(crown);
        g=new();
        g.Ball(Vector3.Zero,P(.232f,.312f,.227f),new("de6731"),8,4);
        g.Ball(P(0,0,-.021f),P(.181f,.229f,.237f),new("fff082"),8,5);
        for(int i=-1;i<=1;i+=2)
            g.Pole(P(.028f*i,0,-.217f),P(.12f*i,.12f,-.242f),.032f,.037f,glint);
        g.Build(trinket,false);
        trinket.Position=P(0,-.88f,0);
        // Sliding doors protect the core from behind until the fists lift.
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            g=new();
            Block(g,P(-s*.163f,0,0),P(.211f,.323f,.091f),malachite,s*.014f);
            g.Box(P(-s*.334f,0,-.108f),P(.032f,.451f,.033f),gold);
            g.Build(feet[i+2]);
            g=new();
            Block(g,P(s*.076f,0,0),P(.216f,.463f,.112f),quartz,0,-s*.131f);
            Block(g,P(s*.054f,.265f,.081f),P(.243f,.107f,.082f),slate);
            g.Box(P(s*.061f,.009f,.124f),P(.133f,.133f,.045f),malachite,0,PI/4);
            g.Build(ears[i]);ears[i].Position=P(s*.604f,.004f,.173f);
        }
    }

    void GatePose(Unit u,float time,float run,float alert,float cast,float hit,float hurt,float fall)
    {
        float rest=1-Max(alert,run),breath=Sin(time*.045f);
        float build=1-Pulse(0,59,114,time%298)*rest;
        float rise=Rise(.02f,.766f,cast)*(1-Rise(.77f,.995f,cast));
        float crush=Pulse(-1,5,45,hit);
        float open=Rise(.023f,.46f,cast)*(1-Rise(33,61,hit));
        float phase=gait*.47f;
        hips.Position=P(0,.081f+.05f*breath+.121f*Abs(Sin(phase))*run+.097f*rise,0);
        hips.Scale*=P(1,.31f+.69f*build-.14f*crush,1);
        hips.Rotation=P(-.224f*rise+.416f*crush-.176f*hurt,.128f*Sin(phase)*run,1.48f*fall+.059f*Sin(phase)*run);
        head.Rotation=P(-.167f+.041f*breath-.273f*rise+.337f*crush,.225f*Sin(.031f*time)*rest,.062f*breath);
        head.Position=P(0,2.227f+.099f*breath+.074f*rise,.028f);
        trinket.Rotation=P(0,time*.032f,0);
        trinket.Scale=Vector3.One*(.74f+.154f*breath+.396f*open);
        crown.Rotation=P(.076f*breath,0,.112f*Sin(.102f*time));
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            float wave=Sin(phase)*s;
            feet[i].Position=P(s*.46f,.249f*Max(0,wave)*run,.401f*Cos(phase)*run*s);
            feet[i].Rotation=P(.261f*wave*run,s*.191f,0);
            feet[i+2].Position=P(s*(.354f+open*.39f),1.397f,-.367f);
            feet[i+2].Rotation=P(.031f*breath,.91f*s*open,0);
            arms[i].Rotation=P(-.29f-2.21f*rise-.751f*crush+.286f*wave*run,
                s*(.052f*breath-.125f*rise),s*(.226f+.136f*breath+.27f*rise+.389f*(1-build)));
            ears[i].Rotation=P(0,0,s*(.296f+.065f*breath+.321f*rise));
        }
    }
}
