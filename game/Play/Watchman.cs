using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;

internal sealed partial class Critter
{
    Node3D[] slats=[];
    Node3D glow=null!,healing=null!;
    static readonly Color turquoise=new("2b7575"),clay=new("d87d32"),iron=new("263446"),
        ruby=new("e74b25"),ivory=new("fffadd");

    void Watchman()
    {
        glow=new();healing=new();
        var g=new Geometry();
        g.Pole(P(0,.153f,0),P(0,.269f,0),.49f,.411f,iron,14);
        g.Pole(P(0,.26f,0),P(0,.342f,0),.46f,.46f,amber,14);
        g.Pole(P(0,.342f,0),P(0,.701f,0),.354f,.287f,turquoise,14);
        g.Pole(P(0,.511f,0),P(0,.649f,0),.289f,.4f,iron,12);
        g.Build(hips);
        for(int i=0;i<4;i++)
        {
            float a=PI*.25f+PI*i*.5f;
            feet[i].Position=P(.297f*Sin(a),.218f,.297f*Cos(a));
            g=new();
            g.Pole(default,P(0,-.086f,.331f),.121f,.099f,clay,7);
            g.Box(P(0,-.138f,.332f),P(.236f,.139f,.341f),iron);
            g.Box(P(0,-.061f,.398f),P(.177f,.068f,.226f),amber);
            g.Ball(P(0,-.026f,.383f),P(.049f,.043f,.049f),glint);
            g.Build(feet[i]);
        }
        slats=new Node3D[12];
        for(int i=0;i<slats.Length;i++)
        {
            var n=slats[i]=new();hips.AddChild(n);
            float a=Tau*i/slats.Length;
            n.Position=P(.312f*Sin(a),.413f,.312f*Cos(a));
            n.Rotation=P(0,a,0);
            g=new();g.Box(default,P(.116f,.091f,.059f),i%2==0?amber:ivory);
            g.Build(n,false);
        }

        head.Position=P(0,.93f,0);
        g=new();
        g.Ball(default,P(.466f,.406f,.411f),clay,14,9);
        g.Pole(P(0,.179f,0),P(0,.265f,0),.458f,.405f,iron,16);
        g.Pole(P(0,.26f,0),P(0,.294f,0),.446f,.465f,amber,16);
        g.Ball(P(0,.295f,0),P(.414f,.154f,.396f),turquoise,14,7);
        g.Pole(P(0,.371f,0),P(0,.54f,0),.11f,.039f,amber,10);
        g.Ball(P(0,.525f,0),P(.093f,.091f,.092f),ruby);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            g.Pole(P(.179f*s,.083f,.216f),P(.181f*s,.067f,.426f),.201f,.176f,iron,12);
            g.Pole(P(.179f*s,.071f,.394f),P(.181f*s,.067f,.453f),.176f,.154f,amber,12);
            g.Ball(P(.183f*s,.074f,.435f),P(.137f,.141f,.061f),deepPine,12,7);
            g.Ball(P(.181f*s,.071f,.479f),P(.091f,.096f,.041f),new("8bfff6"),12,7);
            g.Ball(P(.156f*s,.097f,.501f),P(.032f,.037f,.031f),ivory);
            var side=ears[i];side.Position=P(.369f*s,.066f,-.104f);
            var h=new Geometry();
            h.Pole(default,P(.085f*s,.258f,0),.127f,.131f,iron,10);
            h.Pole(P(.085f*s,.227f,0),P(.126f*s,.384f,0),.133f,.101f,clay,10);
            h.Pole(P(.126f*s,.372f,0),P(.132f*s,.425f,0),.077f,.093f,iron,10);
            h.Build(side);
            var wing=arms[i];wing.Position=P(.37f*s,-.024f,0);
            h=new();
            for(int j=0;j<3;j++)
            {
                var off=P((.029f*j+.046f)*s,-j*.086f,-.063f*j);
                h.Box(off,P(.14f,.145f,.396f),j==0?amber:clay,0,.064f*s,.177f);
                h.Box(off+P(.07f*s,0,0),P(.047f,.052f,.32f),ruby);
            }
            h.Build(wing);
        }
        g.Build(head);

        g=new();trinket.Position=P(0,-.159f,.3f);
        g.Pole(default,P(0,0,.281f),.181f,.129f,clay,10);
        g.Pole(P(0,0,.16f),P(0,0,.347f),.116f,.11f,iron,10);
        g.Pole(P(0,0,.352f),P(0,0,.381f),.148f,.139f,amber,10);
        g.Pole(P(0,0,.38f),P(0,0,.392f),.091f,.082f,coal,10);
        g.Build(trinket);
        trinket.AddChild(glow);glow.Position=P(0,0,.4f);
        g=new();
        g.Ball(default,P(.096f,.093f,.134f),new("ffe150"));
        g.Pole(default,P(0,0,.31f),.082f,.003f,new("ff9c35"));
        g.Build(glow,false);
        head.AddChild(healing);
        g=new();
        g.Box(default,P(.401f,.115f,.112f),new("9affc4"));
        g.Box(default,P(.115f,.401f,.112f),new("9affc4"));
        g.Build(healing,false);
    }

    void WatchPose(Unit u,int t,float cast,float hit,float hurt,float fall)
    {
        float startup=Rise(0,15,t-u.SpawnTick);
        float jolt=Pulse(-1,2,11,hit);
        float fire=u.Duty==Duty.BeforeShot?1-Rise(0,40,u.TaskUntil-t):cast;
        float vent=u.Duty==Duty.Cooling?1:0;
        float mend=u.Duty==Duty.Resupply?1:0;
        float breath=Sin(t*.112f+u.Id);
        float pulse=mend*Pulse(0,7,23,(328+t-u.Expiry)%55);
        hips.Rotation=P(0,0,fall*1.52f);
        hips.Scale*=P(.67f+.33f*startup,.3f+.7f*startup, .67f+.33f*startup);
        var baseAngle=Atan2(u.Bearing.X,u.Bearing.Y)-facing;
        for(int i=0;i<4;i++)
            feet[i].Rotation=P(.97f*(1-startup),baseAngle+PI*.25f+i*PI*.5f,0);
        head.Position=P(0,.91f+.031f*breath+.071f*fire+.086f*pulse-.31f*fall,-.095f*jolt);
        head.Rotation=P(.076f*breath-.467f*jolt+.31f*vent+.434f*hurt,0,.094f*hurt);
        for(int i=0;i<slats.Length;i++)
        {
            float v=vent>0?.88f+.22f*breath:fire;
            slats[i].Visible=i+1<=v*12 || i==t/7%12;
            slats[i].Scale=P(1,1+v*.78f,1);
        }
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            arms[i].Rotation=P(.287f*vent+.13f*fire,.678f*s*vent,s*(.184f*fire+.711f*vent+1.23f*mend));
            ears[i].Rotation=P(-.188f*vent,0,-s*(.071f+.436f*fire+.67f*vent));
        }
        trinket.Position=P(0,-.159f,.289f+.103f*fire-.178f*jolt);
        trinket.Visible=mend==0;
        glow.Scale=Vector3.One*Max(.005f,fire*.71f+jolt);
        glow.Visible=hit<5 && fire>.02f;
        healing.Visible=mend>0;
        healing.Position=P(0,.774f+.071f*breath+pulse*.163f,0);
    }
}
