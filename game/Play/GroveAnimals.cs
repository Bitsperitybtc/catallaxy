using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;
internal sealed partial class Critter
{
    static readonly Color wood=new("8d563a"),grain=new("643c39"),sap=new("cb8e4f"),lichen=new("79953a"),
        night=new("163443"),patina=new("237462"),aqua=new("7effc6");
    static void Branch(Geometry g,Vector3 start,Vector3 end,float r,float e,int seed)
    {
        g.Pole(start,end,r,e,wood,8);
        var up=(end-start).Normalized();
        var axis=up.Cross(Abs(up.Y)>.91f?Vector3.Right:Vector3.Up).Normalized();
        var right=axis.Cross(up);
        for(int i=0;i<8;i++)
        {
            float a=(i+.47f)*Tau/8;
            var arm=axis*Sin(a)+right*Cos(a);
            Vector3 p=start+arm*r*.9f,q=end+arm*e*.92f;
            float m=.3f+.169f*Sin(seed+i);
            g.Pole(p.Lerp(q,m),q,r*.093f,e*.128f,i%3==0?sap:grain,4);
        }
    }
    void Stump()
    {
        var g=new Geometry();
        Branch(g,P(0,.177f,0),P(0,.86f,0),.573f,.436f,12);
        g.Pole(P(0,.24f,0),P(0,.281f,0),.592f,.592f,grain,11);
        g.Build(hips);
        head.Position=P(0,.974f,0);
        g=new();
        Branch(g,P(0,-.343f,0),P(.019f,.49f,0),.549f,.618f,5);
        var top=P(.019f,.488f,0);
        for(int j=0;j<7;j++)
            g.Pole(top+Vector3.Up*.01f*j,top+Vector3.Up*.01f*(j+1),.59f-.08f*j,.59f-.08f*j,j%2==0?muzzle:sap,14);
        g.Ball(P(0,-.02f,.469f),P(.477f,.275f,.147f),grain,10,7);
        g.Ball(P(0,-.02f,.489f),P(.411f,.208f,.16f),night);
        g.Ball(P(0,-.09f,.64f),P(.056f,.032f,.037f),blush);
        for(int j=0;j<10;j++)
        {
            float t=Tau*j/10;
            g.Ball(P(.507f*Cos(t),.46f,.502f*Sin(t)),P(.258f,.145f+.069f*Sin(j),.177f),j%2==0?lichen:fern);
        }
        g.Build(head);
        Face(.201f,.097f,.147f,.632f,new("e49135"));
        g=new();
        for(int j=-1;j<=1;j++)
            Leaf(g,P(0,0,0),P(j*.37f,.47f-.07f*Abs(j),.13f),.14f,fern,Vector3.Back);
        g.Build(crown);crown.Position=P(.151f,.589f,-.076f);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            g=new();
            Branch(g,default,P(s*.362f,.294f,0),.116f,.098f,1);
            Leaf(g,P(s*.225f,.221f,.035f),P(s*.519f,.758f,.071f),.187f,fern,Vector3.Back);
            Leaf(g,P(s*.259f,.251f,.056f),P(s*.768f,.398f,.06f),.167f,teal,Vector3.Back);
            g.Build(ears[i]);ears[i].Position=P(s*.441f,.103f,.07f);
            g=new();
            Branch(g,default,P(s*.067f,-.478f,.077f),.122f,.164f,i);
            g.Ball(P(s*.065f,-.49f,.162f),P(.184f,.183f,.157f),sap);
            for(int j=-1;j<=1;j++)
                g.Pole(P(s*.079f+j*.106f,-.47f,.139f),P(s*.128f+j*.126f,-.644f,.279f),.061f,.028f,wood,6);
            g.Build(arms[i]);arms[i].Position=P(s*.486f,.712f,.026f);
        }
        for(int i=0;i<4;i++)
        {
            g=new();
            var toe=P(SignOf(i)*.27f,.044f,.225f*(i<2?1:-1));
            Branch(g,P(0,.342f,0),toe,.138f,.091f,i);
            g.Pole(toe,toe*1.72f,.113f,.018f,sap);
            g.Build(feet[i]);
        }
    }
    Node3D[] curtain=[];
    void Sovereign()
    {
        curtain=[new(),new(),new(),new(),new(),new(),new(),new()];
        var g=new Geometry();
        // Hollow bark mantle, split trunk, old copper crown and pendulous leaves.
        for(int j=0;j<11;j++)
        {
            float t=Tau*j/11;
            var d=P(Cos(t),0,Sin(t));
            Branch(g,d*.967f+P(0,.42f,0),d*.559f+P(0,1.739f,0),.279f,.241f,j);
            var tip=d*1.245f+P(0,1.97f+.273f*Sin(j*2.9f),0);
            Branch(g,d*.673f+P(0,.912f,0),tip,.243f,.036f,j);
            if(j%2==0)g.Ball(tip+P(0,-.291f,0),P(.307f,.374f,.363f),patina);
        }
        g.Pole(P(0,1.39f,0),P(0,1.58f,0),.844f,.801f,amber,12);
        g.Build(hips);
        head.Position=P(0,2.38f,0);
        g=new();
        g.Ball(default,P(.924f,1.15f,.836f),night,12,8);
        g.Ball(P(0,.017f,.402f),P(.788f,.945f,.593f),pine);
        for(int s=-1;s<=1;s+=2)
        {
            Branch(g,P(.398f*s,-.69f,.544f),P(s*.938f,1.048f,.505f),.266f,.22f,s);
            Branch(g,P(s*.603f,.32f,.624f),P(s*1.51f,.608f,.52f),.143f,.019f,s*4);
            g.Pole(P(s*.145f,.195f,.989f),P(s*.692f,.368f,.799f),.074f,.136f,amber);
            for(int j=0;j<4;j++)
                Leaf(g,P(s*(.139f+.145f*j),-.25f,.91f),P(s*(.219f+.158f*j),-1.42f+.18f*j,1.16f),.144f,
                    j%2==0?patina:pine,Vector3.Back);
        }
        g.Ball(P(0,-.21f,.971f),P(.166f,.263f,.201f),sap);
        g.Build(head);
        Face(.351f,.175f,.183f,.936f,aqua);
        crown.Position=P(0,.648f,0);g=new();
        g.Pole(default,P(0,.216f,0),1.032f,1.127f,amber,12);
        g.Pole(P(0,.062f,0),P(0,.145f,0),1.104f,1.149f,grain,12);
        for(int i=0;i<9;i++)
        {
            float t=Tau*i/9;
            var p=P(Sin(t),0,Cos(t));
            var q=p*1.315f+P(0,i%3==0?1.122f:.75f,0);
            g.Pole(p*.84f,q,.329f,.019f,sap,5);
            g.Pole(p*1.045f,q,.185f,.036f,amber,5);
            g.Ball(q,Vector3.One*.106f,aqua,7,5);
            g.Ball(p*1.17f+P(0,.147f,0),P(.139f,.183f,.129f),jadeGem,6,5);
        }
        g.Build(crown);
        for(int i=0;i<8;i++)
        {
            var part=curtain[i];
            head.AddChild(part);
            int s=SignOf(i);
            part.Position=P(s*(.95f+.175f*(i/2)),.79f,.26f-.363f*(i/2));
            g=new();
            int len=i<2?7:i<6?10:12;
            var p=Vector3.Zero;
            for(int j=0;j<len;j++)
            {
                var q=P(s*(.354f*Sin(j*.624f)+.09f*j),-.225f*j,-.084f*j);
                if(j>0)g.Pole(p,q,.038f,.032f,lichen,4);
                Leaf(g,p,q+P(.213f*s*SignOf(j),-.287f,.133f),.133f,
                    (j+i)%3==0?fern:(j+i)%3==1?teal:patina,Vector3.Back);
                p=q;
            }
            g.Ball(p,Vector3.One*.087f,aqua);
            g.Build(part);
        }
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);g=new();
            Branch(g,default,P(s*.592f,-.48f,0),.285f,.211f,2);
            Branch(g,P(s*.58f,-.464f,0),P(s*.776f,-1.23f,.421f),.258f,.291f,5);
            g.Pole(P(s*.726f,-1.06f,.251f),P(s*.768f,-1.17f,.348f),.33f,.361f,amber);
            for(int j=-1;j<=1;j++)
                Branch(g,P(s*.776f,-1.15f,.376f),P(s*(.733f+j*.377f),-1.66f,.689f+.216f*Cos(j)),.176f,.019f,4);
            g.Build(arms[i]);arms[i].Position=P(s*.849f,1.84f,0);
        }
        for(int i=0;i<4;i++)
        {
            var p=P(SignOf(i)*.683f,.114f,i<2?.579f:-.579f);
            g=new();
            Branch(g,P(0,.728f,0),p,.247f,.163f,i);
            Branch(g,p,p*1.61f,.171f,.023f,i);
            g.Build(feet[i]);
        }
    }
    static readonly Color jadeGem=new("469d79");
    void TreePose(Unit u,float time,float run,float alert,float cast,float hit,float hurt,float fall)
    {
        bool king=animal==Kind.Willow;
        float r=king?2:1,wind=Sin(time*.057f),wake=alert==0?Pulse(31,83,147,time%213):1;
        float lift=Pulse(.0f,.84f,1,cast);
        float stomp=Pulse(-1,5,39,hit);
        float hop=Abs(Sin(gait*.64f))*run;
        hips.Position=P(0,r*(.058f+.047f*wind+.095f*hop-.157f*stomp-.118f*fall),0);
        hips.Rotation=P(-.18f*lift+.253f*stomp+.105f*run-.184f*hurt,.063f*wind,.061f*run+1.57f*fall);
        head.Rotation=P(-.284f+.052f*wind-.061f*lift,.237f*Sin(time*.032f)*(1-alert),-.154f*hurt+.052f*wind);
        crown.Rotation=P(-.132f*lift,0,.126f*wind);
        if(!king)
        {
            head.Position=P(0,.807f+.17f*wake,0);
            eyes.Scale*=Max(.03f,wake);
            crown.Scale=Vector3.One*Max(.022f,wake);
        }
        else
        {
            for(int i=0;i<curtain.Length;i++)
                curtain[i].Rotation=P(.134f*Sin(time*.08f+i)+.27f*lift,0,SignOf(i)*(.08f*Sin(.096f*time+i)+.41f*lift));
        }
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            arms[i].Rotation=P(-.51f*lift+.398f*run*Sin(gait)*s-.43f*stomp,0,s*(.184f+.085f*wind+2.42f*lift-.13f*stomp));
            ears[i].Scale=Vector3.One*Max(.033f,wake);
            ears[i].Rotation=P(0,0,s*(.12f+.17f*Sin(.134f*time)));
        }
        for(int i=0;i<4;i++)
        {
            float phase=(i>=2?-1:1)*SignOf(i);
            feet[i].Position=P(SignOf(i)*.29f*r,.166f*Max(0,Cos(gait)*phase)*run*r,
                .168f*Sin(gait)*phase*run*r+.217f*r*(i<2?1:-1));
        }
    }
}
