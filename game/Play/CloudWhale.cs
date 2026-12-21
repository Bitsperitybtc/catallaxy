using System;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;

internal sealed partial class Critter
{
    static readonly Color inkSea=new("28315d"),ultra=new("3b579a"),spray=new("87e4e6"),
        tide=new("2789b1"),surf=new("e8f9ea"),lip=new("403152"),tusk=new("ffcf71"),
        barnacle=new("ab653c"),frost=new("fafffc"),coralPearl=new("ef7253");
    internal float Ascent;
    internal Vector3 Perch(float across,float along)=>hips.ToGlobal(P(across,1.98f,along));
    // Stations describe the blunt nose, full jaw, ribcage and slender tail stock.
    static readonly (float z,float r,float y,float h)[] plan=[
        (4.72f,.06f,-.42f,.08f),(4.59f,.83f,-.36f,.55f),(4.28f,1.46f,-.29f,.95f),
        (3.91f,1.84f,-.18f,1.30f),(3.39f,2.13f,-.096f,1.58f),(2.71f,2.28f,-.04f,1.77f),
        (1.72f,2.30f,0,1.87f),(.87f,2.19f,0,1.86f),(-.23f,1.98f,0,1.78f),
        (-1.21f,1.74f,.015f,1.48f),(-2.01f,1.42f,.06f,1.18f),(-2.94f,1.02f,.08f,.88f),(-3.42f,.78f,.11f,.66f)];
    static Vector3 HideAt(int i,float angle,float extra=0)
    {
        var (z,r,y,h)=plan[i];
        return P(Sin(angle)*(r+extra),y+Cos(angle)*(h+extra),z);
    }

    void Leviathan()
    {
        shade.Visible=false;
        var g=new Geometry();
        var sparkle=new Geometry();
        for(int i=1;i<plan.Length;i++)
        for(int j=0;j<40;j++)
        {
            float a=Tau*j/40,b=Tau*(j+1)/40;
            float top=Cos((a+b)*.5f);
            var col=top switch {>.66f=>inkSea.Lerp(ultra,(top-.66f)*2.65f),
                >.1f=>tide.Lerp(inkSea,top*1.48f),>-.19f=>tide,
                >-.35f=>spray,_=>surf};
            if(top<-.4f)col=surf.Lerp(new("b3d9d3"),.17f*(j%3));
            var normal=P(Sin((a+b)*.5f),top,0);
            g.Quad(HideAt(i-1,a),HideAt(i,a),HideAt(i,b),HideAt(i-1,b),col,normal);
        }
        g.Ball(P(0,-.42f,4.71f),P(.105f,.084f,.08f),spray);
        eyes.Position=P(0,.006f,0);
        var eye=new Geometry();
        for(int s=-1;s<=1;s+=2)
        {
            // Pale lower lip curls up at the cheeks, pleats flare under the chin.
            Vector3 lipStart=P(0,-.52f,4.75f);
            for(int i=1;i<=5;i++)
            {
                var next=HideAt(i,s*(1.97f-.29f*i/5),.03f);
                g.Pole(lipStart,next,.051f,i<5?.07f:.017f,lip);
                lipStart=next;
            }
            for(int j=0;j<4;j++)
            for(int i=2;i<10;i++)
            {
                var a=s*(2.14f+j*.244f);
                g.Pole(HideAt(i,a,.014f),HideAt(i+1,a,.014f),.021f,.029f,new("6299a4"),5);
            }
            var pupil=P(2.177f*s,.045f,3.349f);
            eye.Ball(pupil,P(.245f,.433f,.414f),inkSea,14,9);
            eye.Ball(pupil+P(.045f*s,-.043f,.042f),P(.258f,.365f,.365f),tusk,16,10);
            eye.Ball(pupil+P(.105f*s,.056f,.086f),P(.224f,.34f,.286f),coal,14,8);
            eye.Ball(pupil+P(.269f*s,.191f,.18f),P(.073f,.106f,.118f),frost,9);
            eye.Ball(pupil+P(.281f*s,-.075f,.273f),P(.051f,.048f,.047f),surf,7);
            for(int j=0;j<4;j++)
            {
                var q=P((2.267f-.039f*j)*s,-.26f+j*.117f,2.76f-j*.223f);
                g.Ball(q,P(.086f,.067f,.144f),j==0?coralPearl:tusk);
            }
            var tip=HideAt(6,s*.87f,.025f);
            var knee=tip+P(s*.53f,.78f,.22f);
            g.Pole(tip,knee,.281f,.137f,tusk,9);
            g.Pole(knee,knee+P(.31f*s,.632f,-.59f),.153f,.01f,surf,9);
            for(int j=0;j<4;j++)
            {
                var p=tip.Lerp(knee,j*.19f);
                var r=.309f-.031f*j;
                g.Pole(p,p+P(0,.051f,0),r,r,j%2==0?barnacle:tusk,10);
            }
            // Harness and woven saddle, two brass rings on the sides.
            for(int strap=0;strap<2;strap++)
            {
                int k=strap==0?7:9;
                for(int j=0;j<16;j++)
                {
                    float a=PI*j/16*s,b=PI*(j+1)/16*s;
                    Vector3 u=HideAt(k,a,.084f),v=HideAt(k,b,.084f);
                    var dz=P(0,0,.139f);
                    g.Quad(u-dz,v-dz,v+dz,u+dz,new("75384a"),u-P(0,0,plan[k].z));
                    g.Pole(u+dz,v+dz,.032f,.037f,tusk);
                    g.Pole(u-dz,v-dz,.025f,.032f,barnacle);
                }
            }
            var rim=P(2.032f*s,.24f,-.2f);
            for(int i=0;i<16;i++)
            {
                Vector3 A(int n)=>rim+P(0,.51f*Cos(Tau*n/16),.52f*Sin(Tau*n/16));
                g.Pole(A(i),A(i+1),.061f,.063f,tusk,6);
                if(i%4==0)g.Pole(rim,A(i),.031f,.018f,surf,5);
            }
            sparkle.Ball(rim,P(.136f,.19f,.193f),spray,8);
            for(int i=0;i<4;i++)
            {
                var q=HideAt(10+i%2,s*(.42f+.247f*i),.071f);
                sparkle.Ball(q,P(.121f,.107f,.19f),i==0?tusk:spray);
            }
        }
        for(int k=0;k<88;k++)
        {
            int i=3+k%9;
            float turn=1.44f*Sin(k*35.11f);
            var spot=HideAt(i,turn,.003f).Lerp(HideAt(i+1,turn,.014f),.5f+.47f*Sin(k*1.563f));
            float r=.032f+.018f*Sin(k*9.14f);
            sparkle.Ball(spot,P(r,r,r*1.59f),k%4==0?tusk:surf,5,4);
        }
        for(int j=0;j<3;j++)
        {
            var a=HideAt(3+j,0,.021f);
            float r=.16f+.065f*j;
            g.Ball(a,P(r,.117f,r*1.15f),tusk,6,4);
            sparkle.Ball(a+P(0,.091f,0),P(r*.65f,.077f,r*.67f),spray,6,4);
        }
        var saddle=P(0,1.786f,-.09f);
        g.Box(saddle,P(2.48f,.187f,2.57f),new("9b3347"));
        g.Box(saddle+P(0,.089f,0),P(2.29f,.061f,2.39f),tusk);
        g.Box(saddle+P(0,.124f,0),P(2.16f,.034f,2.28f),new("8d4148"));
        for(int s=-1;s<=1;s+=2)
        for(int i=-1;i<=1;i+=2)
        {
            var post=saddle+P(s*1.172f,0,1.163f*i);
            g.Pole(post,post+P(0,.537f,0),.073f,.049f,barnacle);
            sparkle.Ball(post+P(0,.562f,0),P(.109f,.14f,.109f),tusk,8);
            g.Pole(post+P(0,.34f,0),post+P(-1.172f*s,.207f,0),.022f,.023f,tusk);
        }
        g.Build(hips);eye.Build(eyes,false);sparkle.Build(hips,false);

        tail.Position=P(0,.101f,-3.123f);
        for(int i=0;i<5;i++)
        {
            var n=spine[i]=new Node3D{Position=i==0?default:P(0,0,-.731f)};
            if(i==0)tail.AddChild(n);else spine[i-1].AddChild(n);
            float r=.94f-.137f*i;
            g=new();
            Vector3 A(int end,int j)
            {
                float a=j*Tau/18;
                float size=r-.141f*end;
                return P(size*Sin(a),.84f*size*Cos(a),.131f-.97f*end);
            }
            for(int j=0;j<18;j++)
            {
                var col=Cos(Tau*(j+.5f)/18) switch {>.67f=>ultra,>.16f=>inkSea,>-.26f=>tide,>-.45f=>spray,_=>surf};
                g.Quad(A(0,j),A(1,j),A(1,j+1),A(0,j+1),col,A(0,j)+A(0,j+1));
            }
            g.Ball(P(0,0,-.739f),P(r*.877f,r*.702f,.29f),tide,12,6);
            g.Pole(P(0,r*.64f,0),P(0,1.23f-.136f*i,-.482f),.216f,.021f,i%2==0?spray:tusk,5);
            g.Build(n);
        }
        for(int k=0;k<2;k++)
        {
            int s=SignOf(k);
            arms[k].Position=P(s*1.807f,-.647f,1.853f);
            Wing(arms[k],s,3.88f,2.46f);
            var tip=new Node3D{Position=P(0,0,-.673f)};
            spine[4].AddChild(tip);Wing(tip,s,3.147f,2.13f);
            ears[k].Position=P(s*1.894f,-.021f,-.181f);
            g=new();
            var q=P(s*.237f,-1.8f,0);
            g.Pole(default,q,.031f,.019f,tusk);
            g.Pole(q+P(0,-.46f,0),q,.069f,.124f,coralPearl,8);
            g.Ball(q,P(.147f,.207f,.147f),tusk);
            g.Build(ears[k],false);
        }
    }

    static void Wing(Node3D root,int s,float length,float sweep)
    {
        var fin=new Geometry();
        Vector3 Edge(int i,int j)
        {
            float t=i/18f,theta=j*Tau/14;
            float width=.954f*Pow(Max(.0001f,Sin(PI*(.131f+.867f*t))),.69f)*(1.12f-.59f*t);
            return P(s*t*length,.33f*t*t+.196f*Cos(6.6f*t)+.21f*width*Sin(theta),
                -sweep*(.49f*t+.51f*t*t)+width*Cos(theta));
        }
        for(int i=0;i<18;i++)
        {
            for(int j=0;j<14;j++)
            {
                var color=i>15?surf:j switch {
                    0=>spray,1=>tide,<5=>ultra,5=>tide,6=>tusk,7=>spray,_=>surf
                };
                fin.Quad(Edge(i,j),Edge(i+1,j),Edge(i+1,j+1),Edge(i,j+1),color,Edge(i,j)-Edge(i,j+7));
            }
            if(i%2==0)fin.Ball(Edge(i,3),P(.067f,.054f,.125f),surf,6,4);
        }
        fin.Build(root);
    }

    void Breach(float time)
    {
        float a=time*.028f;
        hips.Position=P(0,2.56f+.18f*Cos(a),0);
        hips.Rotation=P(.051f*Sin(a),.035f*Sin(a*.73f),.045f*Sin(a+.55f));
        for(int i=0;i<5;i++)
        {
            spine[i].Rotation=P(.124f*Sin(a-i*.414f)-.02f,.077f*Sin(a-.674f*i),.018f*Cos(a));
        }
        for(int k=0;k<2;k++)
        {
            int s=SignOf(k);
            arms[k].Rotation=P(.135f*Sin(a),-.25f*s*Sin(.922f*a),s*(.212f*Sin(a+.716f)+.05f+.29f*Ascent));
            ears[k].Rotation=P(.124f*Sin(a*1.32f)-.26f-Ascent*.578f,0,.146f*s*Cos(a));
        }
    }
}
