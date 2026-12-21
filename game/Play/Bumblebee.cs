using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;

internal sealed partial class Critter
{
    static readonly Color bister=new("48233b"),nectar=new("ffbc27"),mango=new("e8721c"),linden=new("fff0a7"),
        membrane=new("a0e4e6"),celadon=new("48a5ba"),berry=new("da5058"),umberPelt=new("764028");
    readonly Node3D[] flaps=new Node3D[2],pouches=new Node3D[2];
    Node3D blossomStem=null!;
    bool bloomPlaced;
    static void Plumose(Geometry g,Vector3 start,Vector3 direction,Vector3 normal,float w,Color color)
    {
        var side=normal.Cross(direction).Normalized()*w;
        var stop=start+direction;
        var ridge=start+direction*.48f+normal*w*.798f;
        g.Tri(start-side,ridge,stop,Tint(color,.923f),normal);
        g.Tri(start+side,ridge,stop,Tint(color,1.043f),normal);
        g.Tri(start-side,start+side,stop,Tint(color,.712f),-normal);
        g.Tri(start-side,start+side,ridge,color,-direction.Normalized());
    }
    static void AppleBlossom(Geometry g,Vector3 at,float size)
    {
        for(int i=0;i<5;i++)
        {
            float a=Tau*i/5;
            var d=P(Cos(a),0,Sin(a));
            var u=P(-d.Z,0,d.X);
            var mid=at+(d*.64f+Vector3.Up*.14f)*size;
            var left=mid-u*.394f*size;
            var right=mid+u*.394f*size;
            var outer=at+(d+Vector3.Up*.388f)*size;
            var q=mid-P(0,.134f*size,0);
            g.Quad(at,left,outer,right,new("ffa7a9"),-Vector3.Up);
            g.Tri(at,left,q,blush,Vector3.Up);g.Tri(at,right,q,new("ffd4c5"),Vector3.Up);
            g.Tri(q,left,outer,lily,Vector3.Up);g.Tri(q,right,outer,glint,Vector3.Up);
            g.Pole(at,at+(Vector3.Up*.43f+d*.29f)*size,.059f*size,.081f*size,nectar,5);
        }
        g.Ball(at+P(0,.044f*size,0),P(.284f,.211f,.288f)*size,mango,7,5);
    }
    void Bumblebee()
    {
        var g=new Geometry();
        // Short haired shoulders and a long tapered abdomen. The overlapping
        // belts have distinct silhouettes in the high field camera.
        g.Ball(P(0,0,.03f),P(.407f,.396f,.41f),bister,16,10);
        g.Ball(P(0,.154f,.038f),P(.405f,.344f,.399f),nectar,15,9);
        for(int i=0;i<32;i++)
        {
            float a=Tau*i/32;
            var d=P(Cos(a),Sin(a),0);
            Plumose(g,d*.345f+P(0,.098f,.192f),d*(.133f+.033f*Sin(i*13.81f))-P(0,.068f,.128f),d+P(0,.08f,.755f),.094f,i%4==0?linden:nectar);
        }
        g.Build(hips);
        tail.Position=P(0,0,-.183f);
        g=new();
        for(int j=0;j<7;j++)
        {
            float w=.368f+.106f*Sin(j*.71f)-j*.014f;
            float z=-.076f-.129f*j;
            Color color=j==6?linden:j is 1 or 2 or 4?nectar:bister;
            g.Ball(P(0,-j*.032f,z),P(w,w*.917f,.231f),color,15,8);
            for(int i=0;i<18;i++)
            {
                float a=Tau*(i+.33f*j)/18;
                var n=P(Cos(a),.97f*Sin(a),0);
                Plumose(g,n*w*.944f+P(0,-j*.032f,z),P(0,-.039f,-.137f)+n*.06f,n,.072f,Tint(color,.949f+.177f*Sin(i*6.79f)));
            }
        }
        g.Pole(P(0,-.17f,-.81f),P(0,-.282f,-1.041f),.076f,.003f,bister);
        g.Build(tail);
        head.Position=P(0,.016f,.331f);
        g=new();
        g.Ball(P(0,.033f,.13f),P(.493f,.433f,.436f),mango,17,11);
        g.Ball(P(0,.041f,.163f),P(.48f,.425f,.424f),nectar,18,11);
        g.Ball(P(0,-.041f,.293f),P(.439f,.335f,.347f),bister,16,11);
        g.Ball(P(0,-.107f,.519f),P(.168f,.102f,.136f),linden,12,7);
        g.Pole(P(0,-.139f,.627f),P(0,-.293f,.722f),.04f,.026f,bister);
        g.Ball(P(0,-.279f,.721f),P(.053f,.058f,.049f),berry);
        for(int i=-1;i<=1;i++)
            Plumose(g,P(i*.098f,.348f,.311f),P(.053f,-.203f,.241f),P(0,.626f,.681f),.146f,i==0?linden:nectar);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            g.Ball(P(.277f*s,-.136f,.539f),P(.093f,.051f,.031f),berry);
            var root=P(.2f*s,.338f,.224f);
            var stalk=P(.31f*s,.587f,.219f);
            var tip=P(.477f*s,.71f,.303f);
            g.Pole(root,stalk,.029f,.024f,bister);g.Pole(stalk,tip,.023f,.026f,bister);
            g.Ball(tip,P(.069f,.065f,.069f),bister);
            g.Ball(tip+P(0,.028f,.049f),P(.05f,.043f,.051f),nectar);
        }
        AppleBlossom(g,P(-.227f,.361f,.234f),.168f);
        g.Build(head);
        eyes.Position=P(0,.033f,0);Face(.224f,.104f,.147f,.579f,new("2999a1"));
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            var wing=arms[i];wing.Position=P(s*.237f,.257f,.097f);
            BeeWing(wing,s,1);
            flaps[i]=new Node3D();hips.AddChild(flaps[i]);
            flaps[i].Position=P(s*.28f,.184f,-.15f);
            BeeWing(flaps[i],s,.75f);
            for(int j=0;j<3;j++)
            {
                Node3D leg=j==2?ears[i]:feet[2*j+i];
                leg.Position=j==2?P(s*.24f,-.214f,.03f):P(s*.264f,-.131f,-.342f+.216f*j);
                g=new();
                var knee=P(.183f*s,-.227f,-.057f);
                var heel=knee+P(.044f*s,-.25f,.131f*j-.091f);
                g.Pole(Vector3.Zero,knee,.063f,.051f,bister);
                g.Ball(knee,Vector3.One*.061f,coal);
                g.Pole(knee,heel,.051f,.039f,bister);
                g.Ball(heel,P(.074f,.076f,.107f),bister);
                g.Build(leg);
                if(j!=0)continue;
                pouches[i]=new Node3D();leg.AddChild(pouches[i]);
                pouches[i].Position=knee+P(.077f*s,-.038f,.034f);
                g=new();g.Ball(Vector3.Zero,P(.192f,.211f,.216f),mango,10,7);
                for(int l=0;l<34;l++)
                {
                    float y=2*l/33f-1,r=Sqrt(Max(0,1-y*y));
                    var d=P(Cos(l*2.4f)*r,y,Sin(l*2.4f)*r);
                    g.Ball(d*.174f,Vector3.One*(.038f+.037f*Abs(d.Z)),l%5==1?linden:nectar,6,4);
                }
                g.Build(pouches[i]);
            }
        }
        blossomStem=new Node3D{Visible=false};body.GetParent().AddChild(blossomStem);
        g=new();var b=Vector3.Zero;
        g.Pole(b,b+P(.03f,.794f,0),.021f,.017f,fern);
        for(int i=0;i<6;i++)Leaf(g,b+P(0,.066f,0),b+P(.39f*Sin(i*1.056f),.28f+i*.054f,.458f*Cos(i*1.056f)),.146f,teal,Vector3.Up);
        AppleBlossom(g,b+P(.03f,.784f,0),.474f);
        g.Build(blossomStem);
    }

    static void BeeWing(Node3D joint,int side,float scale)
    {
        var pane=new Geometry();var rim=new Geometry();
        Vector3 Cell(float x,float z)
        {
            float s=Max(0,Sin(x*PI));
            return P(x*1.17f*side,.06f*Cos(z*1.49f)*s-.066f*x*x,
                (.067f+.354f*Pow(s,.57f)*(.534f+.65f*x))*z-.267f*x)*scale;
        }
        for(int i=0;i<13;i++)
        {
            float f=i/13f,n=(i+1)/13f;
            for(int k=-1;k<=1;k+=2)
            {
                pane.Quad(Cell(f,0),Cell(f,k),Cell(n,k),Cell(n,0),k==1?ice:membrane,Vector3.Up);
                rim.Pole(Cell(f,k),Cell(n,k),.014f*scale,.016f*scale,k==1?linden:celadon,5);
            }
            rim.Pole(Cell(f,0),Cell(n,0),.013f*scale,.009f*scale,glint,5);
            if(i%3==1)for(int k=-1;k<=1;k+=2)
                rim.Pole(Cell(f,0),Cell(Min(1,f+.16f),k),.009f,.011f,celadon,5);
        }
        rim.Ball(Cell(.891f,.391f),P(.053f,.029f,.051f)*scale,glint);
        rim.Build(joint,false);
        var film=(StandardMaterial3D)pane.Build(joint,false).MaterialOverride;
        film.AlbedoColor=new(1,1,1,.71f);
        film.Transparency=BaseMaterial3D.TransparencyEnum.Alpha;
        film.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
    }

    void BumblePose(Unit u,float t,float run,float alert,float cast,float hit,float hurt,float fall)
    {
        float active=alert>0 || run>0 || fall>0 || cast>0 || u.InCombat((int)(t-u.Id*39))?1:0;
        float hold=cast*(1-Rise(0,15,hit));
        float strike=Pulse(-6,2,17,hit)*cast;
        float buzz=.491f*Sin(t*1.339f)+.041f*Sin(t*2.678f);
        if(!bloomPlaced && active==0)
        {
            foreach(var den in Bellvale.Dens)
            {
                if(den.Animal!=Kind.Bumble || den.Roam!=default || (den.At-u.At).LengthSquared()>.216f)continue;
                blossomStem.Position=Clearing.Ground(den.At+Battle.Normal(new(-.42f,1),System.Numerics.Vector2.UnitY)*1.012f,.02f);
                bloomPlaced=true;break;
            }
        }
        float scope=bloomPlaced?1-Rise(1.086f,1.39f,body.Position.DistanceTo(blossomStem.Position)):0;
        float sip=Pulse(31,67,148,t%236)*(1-active)*scope;
        float hover=.064f*Sin(t*.093f)+.049f*Sin(t*.123f);
        hips.Position=P(.051f*Sin(.05f*t),1.226f+hover+.443f*hold-.32f*strike-.083f*sip-.909f*fall,.191f*strike);
        hips.Rotation=P(.056f+.331f*sip+.247f*run-.438f*hold+.403f*strike-hurt*.37f,0,.108f*Sin(t*.056f)+fall*1.481f);
        head.Rotation=P(-.239f+.199f*sip-.1f*run+.171f*hold,.174f*Sin(t*.041f),.06f*Cos(t*.071f));
        tail.Rotation=P(-.1f+.115f*Sin(t*.16f)+.227f*hold,0,.19f*run);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            arms[i].Rotation=P(.271f,.061f*s+strike*s*.439f,s*(.659f+buzz*(1-fall)+.224f*hold));
            flaps[i].Rotation=P(.077f,s*.541f,s*(.264f+(1-fall)*.387f*Sin(t*1.339f-1.11f)));
            pouches[i].Scale=Vector3.One*(.863f+hold*.69f-.327f*Pulse(0,7,42,hit));
            for(int k=0;k<2;k++)feet[i+2*k].Rotation=P(.417f*run+.151f*Sin(t*.113f+k+s),0,s*(.333f*hold-.118f));
            ears[i].Rotation=P(-.138f-.579f*hold-.34f*sip,0,s*.412f*hold);
        }
        blossomStem.Visible=bloomPlaced;
        blossomStem.Rotation=P(-.067f*sip,.037f*Sin(t*.137f),-.046f*sip);
        blossomStem.Scale=P(1,1-.291f*sip,1);
    }
}
