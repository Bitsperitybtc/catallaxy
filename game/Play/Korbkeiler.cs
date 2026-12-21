using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Critter
{
    static readonly Color boarFur=new("763833"),saddle=new("311e32"),bristle=new("c56530"),gum=new("ed8477"),
        osier=new("ce782f"),bast=new("eda350"),appleSkin=new("d52735"),cuticle=new("ff7561"),juice=new("fff291");
    readonly Node3D[] looseFruit=new Node3D[3];
    Node3D pannier=null!;
    int replant=-90;
    static void Windfall(Geometry g,Vector3 at,float s,int seed)
    {
        Color skin=seed%5==1?new("e68b16"):seed%5==2?new("b4d530"):appleSkin;
        var a=seed*.732f;
        Vector3 u=P(Cos(a),0,Sin(a)),v=P(-u.Z,0,u.X);
        g.Ball(at,P(.991f,.907f,.981f)*s,skin,11,7);
        g.Ball(at+(u*.314f+P(0,.27f,.071f))*s,P(.691f,.696f,.669f)*s,skin,9,6);
        g.Ball(at+P(-.309f,.711f,.493f)*s,P(.234f,.114f,.157f)*s,seed%5==2?juice:glint,6,3);
        var stem=at+(u*.29f+P(0,1.337f,0))*s;
        g.Pole(at,stem,.157f*s,.083f*s,grain,5);
        Leaf(g,stem-u*s*.067f,stem+v*s*.914f+s*P(0,.367f,0),s*.341f,fern,Vector3.Up);
    }
    static Vector3 TopFruit(int i)=>P((i-1)*.243f,.518f+.078f*Cos((i-1)*PI),.137f*i-.141f);
    void BasketWeave()
    {
        pannier=new();hips.AddChild(pannier);
        var g=new Geometry();
        // Twill. Alternating stakes sit outside, then inside each course.
        Vector3 Rim(float a,float y,float inset=0)
        {
            float s=1+y*.39f+inset;
            return P(.528f*Cos(a)*s,y,.441f*Sin(a)*s);
        }
        g.Pole(P(0,0,0),P(0,.327f,0),.447f,.471f,wood,14);
        for(int i=0;i<24;i++)
        {
            float a=Tau*i/24,b=a+Tau/24;
            g.Pole(Rim(a,-.068f),Rim(a,.364f),.03f,.031f,wood,5);
            for(int j=0;j<7;j++)
            {
                float y=-.049f+j*.059f;
                float r=(j+i)%2==1?.047f:-.023f;
                var shade=j==0||j==6?bast:(j+i)%2==1?osier:sap;
                g.Pole(Rim(a,y,r),Rim(b,y,-r),.039f,.034f,shade,5);
            }
            g.Pole(Rim(a,.387f),Rim(b,.387f),.053f,.053f,i%2==0?bast:osier,7);
            g.Pole(Rim(a,.231f,.08f),Rim(b,.232f,.08f),.043f,.043f,i%4==0?linden:teal,7);
        }
        for(int i=0;i<10;i++)
        {
            var point=Rim(i*2.39996f,.403f+.031f*Cos(i),-.372f);
            Windfall(g,point,.137f+.022f*Sin(i*3.47f),i);
        }
        g.Build(pannier);
        for(int i=0;i<3;i++)
        {
            var obj=new Node3D();looseFruit[i]=obj;body.GetParent().AddChild(obj);
            g=new();Windfall(g,Vector3.Zero,.18f-i*.013f,3*i);g.Build(obj);
        }
    }

    void FruitBoar()
    {
        var g=new Geometry();
        g.Ball(P(0,0,-.116f),P(.631f,.56f,.942f),boarFur,17,10);
        g.Ball(P(0,.054f,.317f),P(.666f,.661f,.637f),bristle,14,9);
        g.Ball(P(0,-.131f,-.187f),P(.526f,.471f,.81f),saddle,13,9);
        for(int i=0;i<22;i++)
        {
            float a=Tau*i/22;
            var d=P(Cos(a),Sin(a),.237f);
            var p=P(d.X*.601f,d.Y*.561f+.076f,.432f);
            Plumose(g,p,P(.16f*d.X,.231f*d.Y,-.331f),d,.17f,i%5==1?pelt:bristle);
            Plumose(g,p-P(0,.021f,.164f),P(d.X*.133f,.196f*d.Y,-.415f),d,.146f,boarFur);
        }
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            g.Ball(P(.343f*s,.097f,-.589f),P(.291f,.45f,.411f),boarFur);
            var hitch=P(s*.583f,.347f,-.274f);var knot=P(s*.664f,-.029f,.065f);
            g.Pole(hitch,knot,.066f,.055f,bast);
            g.Pole(knot,P(s*.477f,-.453f,-.037f),.066f,.083f,teal);
            g.Ball(knot,P(.063f,.114f,.094f),nectar);
            for(int l=0;l<3;l++)
            {
                var d=P(.083f*s,.17f,-.17f);
                var p=P(.554f*s,.051f,-.74f+l*.177f);
                g.Pole(p,p+d,.047f,.012f,plume,6);
            }
        }
        g.Build(hips);
        tail.Position=P(0,.125f,-.896f);
        g=new();
        Vector3 CurlAt(float f)=>P(.123f*Sin(f*8.95f),f*.287f+.118f-.118f*Cos(f*8.95f),-.254f*f);
        for(int j=0;j<17;j++)g.Pole(CurlAt(j/17f),CurlAt((j+1)/17f),.041f,.038f,bristle,6);
        Plumose(g,CurlAt(1),P(-.094f,.192f,-.14f),Vector3.Back,.064f,saddle);
        g.Build(tail);
        head.Position=P(0,.094f,.51f);
        g=new();
        g.Ball(P(0,0,.273f),P(.566f,.56f,.538f),boarFur,15,10);
        g.Ball(P(0,.123f,.354f),P(.514f,.444f,.444f),bristle,15,10);
        g.Ball(P(0,-.117f,.461f),P(.484f,.353f,.378f),saddle,12,8);
        g.Ball(P(0,-.17f,.687f),P(.351f,.271f,.318f),pelt,13,8);
        g.Ball(P(0,-.168f,.949f),P(.259f,.182f,.124f),gum,13,8);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            g.Ball(P(.107f*s,-.174f,1.058f),P(.049f,.077f,.033f),umber,9,5);
            g.Ball(P(.397f*s,-.114f,.646f),P(.134f,.146f,.117f),bristle);
            var tusk=P(.286f*s,-.231f,.824f);
            for(int j=1;j<=7;j++)
            {
                float f=j/7f;
                var next=P(s*(.29f+.227f*Sin(f*1.918f)),-.239f+.528f*f*f,.822f+.126f*Sin(2.69f*f));
                g.Pole(tusk,next,.093f*(1.171f-f),.096f*(1.036f-f),j<3?plume:glint,8);
                tusk=next;
            }
            Plumose(g,P(.192f*s,.163f,.774f),P(.327f*s,.176f,-.146f),P(.22f*s,.64f,.82f),.105f,plume);
            for(int j=0;j<4;j++)
                Plumose(g,P(.402f*s,.179f-j*.091f,.516f),P(.211f*s,-.137f,-.063f),P(s*.752f,.02f,.663f),.102f,j%2==0?bristle:pelt);
        }
        for(int j=0;j<7;j++)
        {
            var p=P((j-3)*.068f,.428f,.373f);
            Plumose(g,p,P(.153f,.411f-.059f*Abs(j-3),-.274f),P(0,.62f,.686f),.131f,j%3==0?boarFur:umber);
        }
        g.Build(head);
        eyes.Position=P(0,.021f,0);
        Face(.31f,.089f,.116f,.746f,new("983619"));
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            ears[i].Position=P(s*.339f,.294f,.139f);
            g=new();
            var point=P(s*.298f,.411f,-.161f);
            g.Pole(Vector3.Zero,point,.189f,.021f,boarFur,7);
            g.Tri(P(-.02f*s,-.038f,.186f),point+P(0,0,.062f),P(.172f*s,.059f,.144f),gum,P(0,.4f,1));
            if(i==1)
            {
                for(int l=0;l<12;l++)
                {
                    Vector3 Wire(int j)=>P(.261f+.072f*Sin(j*Tau/12),.313f+.096f*Cos(j*Tau/12),-.046f);
                    g.Pole(Wire(l),Wire(l+1),.027f,.027f,nectar,6);
                }
            }
            g.Build(ears[i]);
        }
        for(int i=0;i<4;i++)
        {
            var leg=feet[i];
            leg.Position=P(SignOf(i)*.363f,.038f,i<2?.467f:-.583f);
            leg.Scale=Vector3.One*.761f;
            leg.AddChild(shin[i]=new Node3D{Position=P(0,-.538f,0)});
            shin[i].AddChild(hoof[i]=new Node3D{Position=P(0,-.556f,0)});
            g=new();
            g.Ball(P(0,-.182f,0),P(.27f,.442f,.317f),i<2?bristle:boarFur,9,6);
            g.Pole(Vector3.Zero,P(0,-.56f,0),.197f,.138f,boarFur,7);
            g.Build(leg);
            g=new();
            g.Pole(Vector3.Zero,P(0,-.534f,0),.151f,.114f,saddle);
            g.Pole(P(0,-.069f,0),P(0,-.172f,0),.16f,.146f,pelt);
            g.Build(shin[i]);
            g=new();
            for(int j=-1;j<2;j+=2)g.Box(P(.074f*j,-.049f,.053f),P(.13f,.181f,.314f),coal,j*.117f);
            g.Build(hoof[i]);
        }
        BasketWeave();
    }

    void BoarPose(Unit u,int now,float t,float run,float alert,float cast,float hit,float hurt,float fall)
    {
        var a=u.Action;
        float turn=a.Charge;
        float scuff=cast*(1-Rise(.671f,.761f,cast));
        float bend=cast*Pulse(.631f,.842f,1.176f,cast)*(1-Rise(0,8,hit));
        float rush=cast*Rise(.674f,.741f,cast)*(1-Rise(0,10,hit));
        float slam=Pulse(-3,4,19,hit)*cast;
        float nod=Pulse(31,53,113,t%174)*(1-alert);
        float trot=Max(run,rush);
        float breath=Sin(.074f*t);
        float cycle=gait*.623f+rush*t*.361f;
        float bounce=Abs(Sin(cycle));
        hips.Position=P(.041f*turn*scuff,.838f+.018f*breath+.061f*trot*bounce-.167f*scuff-.098f*slam-.362f*fall,0);
        hips.Rotation=P(.031f*breath+.179f*scuff-.13f*rush+.107f*slam-.171f*hurt,.186f*turn*scuff,
            -.219f*bend*turn+.037f*Sin(cycle)*trot-1.383f*fall);
        pannier.Position=P(.091f*turn*bend,.461f+.081f*trot*bounce,-.308f);
        pannier.Rotation=P(-.057f+.146f*trot*Sin(cycle)+.41f*slam,.071f*Sin(t*.19f),-.281f*turn*bend-.136f*hurt);
        float root=.097f+nod*.552f+scuff*.296f-rush*.153f-.327f*slam+.066f*Sin(cycle)*run;
        head.Rotation=P(root-hurt*.237f,.137f*Sin(t*.061f)*nod-.328f*turn*bend,-.129f*turn*scuff);
        tail.Rotation=P(.357f*Cos(t*.089f),.813f*Sin(t*.177f),.456f*Sin(t*.237f));
        for(int i=0;i<2;i++)ears[i].Rotation=P(-.643f*scuff+.071f*Sin(.103f*t+i),.34f*SignOf(i),-.222f*SignOf(i)*rush);
        for(int i=0;i<4;i++)
        {
            float phase=cycle+(i is 0 or 3?0:PI)+rush*(i<2?.654f:-.654f);
            float rub=i==(turn>0?0:1)?scuff:0;
            float lift=.257f*Max(Sin(phase),0)*trot+.33f*rub*Max(Sin(t*.4f),0);
            float reach=.354f*trot*Cos(phase)-.263f*rub*Cos(t*.4f);
            var position=hips.Basis*feet[i].Position;
            var target=new Vector3(position.X,-hips.Position.Y+.116f+lift,position.Z+reach);
            var leg=(hips.Basis.Inverse()*target-feet[i].Position)/.761f;
            Plant(i,leg,.492f*lift-hips.Rotation.X);
        }
        for(int i=0;i<3;i++)
        {
            var obj=looseFruit[i];
            int launch=a.Impact-15+4*i;
            int age=now-launch;
            if(a.Ready || !u.Alive || age<0)
            {
                obj.Position=body.Transform*(hips.Transform*(pannier.Transform*TopFruit(i)));
                obj.Rotation=P(.1f*Sin(t*.11f),i,.2f*Sin(t*.071f));
                obj.Scale=hips.Scale*Max(.012f,Rise(replant+3*i,replant+29+3*i,now));
                continue;
            }
            replant=now;
            float time=age/60f;
            var p=ValeHunts.Bend(a,ValeHunts.Step(a,launch));
            V side=Battle.Side(a.Direction);
            V drift=a.Direction*(2.14f+1.47f*i)+side*(turn*(3.92f-i*.89f));
            var pos=p+side*((i-1)*.233f)+drift*Min(.69f,time);
            // The fruit bounces once, spins to a halt and sinks into the grass.
            float y=1.98f+(2.331f+i)*time-13.48f*time*time;
            float first=((2.331f+i)+Sqrt(Pow(2.331f+i,2)+4*13.48f*1.82f))/(2*13.48f);
            if(time>first)y=Max(.143f,.16f+2.67f*(time-first)-13.48f*Pow(time-first,2));
            obj.Position=Clearing.Ground(pos,y);
            obj.Rotation=P(age*.176f,i,age*.263f);
            obj.Scale=Vector3.One*Max(.012f,1-Rise(42,59,age));
        }
    }
}
