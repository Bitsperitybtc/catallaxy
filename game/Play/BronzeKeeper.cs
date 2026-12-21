using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;
internal sealed partial class Critter
{
    static readonly Color darkBrass=new("83503c"),honey=new("cb7940"),birch=new("ffdea3"),embers=new("ff764c"),
        brass=new("eca94e"),jade=new("3b9c84");
    static void BellRobe(Geometry g,Vector3 start,float scale)
    {
        float[] radii=[1.54f,1.608f,1.452f,1.246f,1.176f,.916f,.824f,.676f];
        float[] heights=[.008f,.12f,.227f,.525f,.614f,1.73f,1.842f,1.941f];
        Color[] colors=[honey,brass,darkBrass,brass,patina,honey,gold];
        for(int i=0;i<7;i++)
            g.Pole(start+P(0,heights[i]*scale,0),start+P(0,heights[i+1]*scale,0),radii[i]*scale,radii[i+1]*scale,colors[i],20);
        for(int j=0;j<20;j++)
        {
            float a=(j+.5f)*Tau/20;
            var d=P(Cos(a),0,Sin(a));
            var p=start+d*1.173f*scale;
            g.Pole(p+P(0,.554f*scale,0),p-d*.249f*scale+P(0,1.733f*scale,0),.044f*scale,.019f*scale,brass);
            float yaw=PI/2-a;
            var q=start+d*1.037f*scale+Vector3.Up*1.123f*scale;
            g.Box(q,P(.179f,.179f,.116f)*scale,brass,yaw,PI/4);
            g.Ball(q+d*.063f*scale,P(.055f,.097f,.055f)*scale,sparks);
            if(j%2==0)g.Ball(p+d*.344f*scale+Vector3.Up*.093f*scale,P(.074f,.074f,.074f)*scale,silver);
        }
    }

    void Smith()
    {
        var g=new Geometry();
        BellRobe(g,P(0,.796f,0),.923f);
        g.Pole(P(0,2.214f,0),P(0,3.126f,0),.867f,1.108f,darkBrass,14);
        g.Pole(P(0,2.446f,0),P(0,2.711f,0),.963f,1.246f,honey,14);
        g.Pole(P(0,2.732f,0),P(0,2.899f,0),1.236f,1.15f,brass,14);
        Block(g,P(0,2.747f,.876f),P(.55f,.515f,.29f),malachite);
        Block(g,P(0,2.747f,1.03f),P(.369f,.369f,.248f),brass,0,PI/4);
        g.Box(P(0,2.747f,1.283f),P(.427f,.427f,.07f),umber,0,PI/4);
        g.Build(hips);
        g=new();
        g.Box(default,P(.274f,.274f,.105f),embers,0,PI/4);
        g.Box(P(0,.029f,.056f),P(.131f,.131f,.051f),straw,0,PI/4);
        g.Build(tail,false);
        tail.Position=P(0,2.747f,1.34f);
        head.Position=P(0,3.594f,.312f);
        g=new();
        g.Ball(default,P(.756f,.748f,.72f),darkBrass,15,10);
        Block(g,P(0,-.076f,.394f),P(.682f,.536f,.397f),ocean);
        Block(g,P(0,.03f,.71f),P(.615f,.176f,.183f),coal);
        for(int j=-2;j<=2;j++)
            g.Pole(P(j*.124f,-.21f,.796f),P(j*.094f,-.483f,.676f),.036f,.026f,brass,6);
        for(int s=-1;s<=1;s+=2)
        {
            g.Pole(P(s*.065f,.201f,.823f),P(s*.646f,.267f,.726f),.096f,.137f,honey,8);
            Block(g,P(s*.517f,-.248f,.623f),P(.108f,.219f,.139f),brass,.37f*s,-.22f*s);
            var fan=new Geometry();
            var ear=ears[s<0?0:1];
            ear.Position=P(.616f*s,.17f,-.034f);
            for(int i=0;i<4;i++)
            {
                var a=P(s*.109f*i,.069f*i,-.133f*i);
                var b=a+P(s*.382f,.82f-.1f*i,-.23f*i);
                Leaf(fan,a,b,.167f,i%2==0?brass:jade,Vector3.Back);
            }
            fan.Build(ear);
        }
        g.Build(head);
        g=new();
        for(int s=-1;s<=1;s+=2)
        {
            g.Box(P(s*.237f,0,.901f),P(.241f,.129f,.068f),embers,0,s*.188f);
            g.Box(P(s*.248f,.021f,.948f),P(.127f,.062f,.031f),straw);
        }
        g.Build(eyes,false);
        g=new();
        g.Pole(P(0,.382f,0),P(0,.524f,0),.936f,.964f,brass,16);
        g.Pole(P(0,.513f,0),P(0,.743f,0),.909f,.554f,patina,16);
        g.Pole(P(0,.709f,0),P(0,.825f,0),.539f,.443f,brass,12);
        g.Pole(P(0,.804f,0),P(0,1.267f,.064f),.382f,.163f,jade,10);
        g.Ball(P(0,1.237f,.071f),Vector3.One*.172f,straw);
        g.Build(crown);
        g=new();
        for(int k=-2;k<=2;k++)
        {
            var a=P(k*.193f,-.305f,.593f);
            var b=a+P(-k*.084f,-.544f+.056f*k*k,.415f);
            g.Pole(a,b,.137f,.059f,k%2==0?agate:silver,9);
            g.Ball(b,Vector3.One*.072f,brass);
        }
        g.Build(trinket);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            g=new();
            Block(g,P(0,.292f,.233f),P(.492f,.273f,.634f),slate,s*.13f);
            Block(g,P(0,.438f,.21f),P(.509f,.114f,.663f),honey,s*.13f);
            g.Pole(P(0,.432f,0),P(0,1.33f,0),.305f,.32f,slate);
            g.Build(feet[i]);
            arms[i].Position=P(s*1.163f,2.963f,0);
            g=new();
            g.Ball(P(s*.092f,0,.018f),P(.694f,.566f,.614f),patina,13,9);
            g.Pole(P(s*.107f,.037f,0),P(s*.133f,.328f,0),.717f,.672f,honey,12);
            g.Pole(P(s*.133f,.298f,0),P(s*.158f,.369f,0),.694f,.648f,brass,12);
            g.Ball(P(s*.129f,.349f,0),P(.632f,.229f,.606f),malachite);
            for(int j=-1;j<2;j++)
                g.Pole(P(s*.4f,.476f,.26f*j),P(s*.67f,.75f,.39f*j),.122f,.013f,brass);
            g.Pole(P(s*.14f,-.172f,.039f),P(s*.344f,-.741f,.094f),.329f,.281f,rust);
            g.Ball(P(s*.344f,-.738f,.084f),Vector3.One*.327f,slate);
            g.Pole(P(s*.356f,-.74f,.067f),P(s*.242f,-1.013f,.875f),.428f,.381f,malachite,10);
            g.Pole(P(s*.262f,-.938f,.661f),P(s*.225f,-1.017f,.852f),.419f,.432f,brass,10);
            var palm=P(s*.222f,-1.062f,1.025f);
            Block(g,palm,P(.319f,.321f,.314f),agate);
            for(int k=0;k<4;k++)Block(g,palm+P(s*.226f,k*.147f-.224f,.184f),P(.137f,.069f,.12f),quartz);
            if(i==0)
            {
                var stick=P(.169f,.621f,.85f);
                g.Pole(palm-stick*.84f,palm+stick*1.66f,.091f,.081f,wood,10);
                g.Pole(palm+stick*.44f,palm+stick*1.09f,.116f,.11f,honey);
                var h=palm+stick*1.39f;
                g.Box(h,P(1.37f,.794f,.952f),pinnedBronze,.036f,.067f,-.539f);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Block(g,h+P(.589f*sign,0,0),P(.135f,.531f,.518f),brass);
                    Block(g,h+P(.69f*sign,0,0),P(.089f,.414f,.44f),slate);
                }
                g.Box(h+P(0,0,.491f),P(.317f,.317f,.107f),sparks,0,PI/4);
            }
            else
            {
                g.Pole(palm-P(0,.562f,0),palm,.071f,.053f,brass);
                BellRobe(g,palm-P(0,1.064f,0),.389f);
                g.Ball(palm-P(0,1.171f,0),Vector3.One*.147f,sparks);
            }
            g.Build(arms[i]);
        }
    }
    static readonly Color pinnedBronze=new("834031");

    void SmithPose(Unit u,float time,float cast,float hit,float hurt,float fall)
    {
        bool song=u.Action.Slot==Slot.R;
        float swing=Rise(.026f,.673f,cast)*(1-Rise(.707f,.996f,cast));
        float hold=Pulse(-1,5,32,hit);
        float breathe=Sin(time*.057f),sway=Sin(time*.036f);
        hips.Position=P(0,.119f+.086f*breathe+.194f*swing-.069f*hold,0);
        hips.Rotation=P(-.111f*swing+.271f*hold-.084f*hurt,.054f*sway+.109f*swing,1.39f*fall+.058f*hold);
        hips.Scale*=P(1,1-.579f*fall,1);
        head.Rotation=P(-.267f+.034f*breathe-.194f*swing+.217f*hold,.139f*sway,0);
        trinket.Rotation=P(.051f*sway+.211f*hold,0,.042f*breathe);
        tail.Scale=Vector3.One*(1.12f+.149f*sway+.74f*swing);
        crown.Rotation=P(.109f*breathe,0,.147f*swing);
        for(int i=0;i<2;i++)
        {
            bool raised=song?i==1:i==0;
            int s=SignOf(i);
            arms[i].Rotation=P(.055f*breathe-.168f+(raised?-1.35f*swing+.862f*hold:-.234f*swing),
                s*(-.114f+.068f*sway-.126f*hold),s*(.109f+.22f*swing+.085f*breathe));
            feet[i].Position=P(s*.578f,-.12f-.062f*breathe,.211f*s*swing);
            ears[i].Rotation=P(.122f*breathe,0,s*(.168f*swing+.084f*sway));
        }
    }
}
