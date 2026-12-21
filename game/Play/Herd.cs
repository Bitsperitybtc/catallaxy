using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;
internal sealed partial class Critter
{
    readonly Node3D[] shin=new Node3D[4],hoof=new Node3D[4];
    static readonly Color dapple=new("b85b39"),umber=new("442332"),plume=new("ffdfaa"),pelt=new("d88340"),
        wool=new("fff3dc"),heron=new("b5bfe5"),sky=new("6877ae"),gold=new("f3ab43"),ocean=new("183754");
    void Ungulate(bool stag,bool storm)
    {
        Color fur=stag?pelt:storm?lapis:wool;
        Color socks=stag?umber:ocean;
        var g=new Geometry();
        // Rib cage, narrow flank, crest and rounded haunches.
        g.Ball(P(0,.02f,.06f),P(.494f,.538f,.911f),fur,14,9);
        g.Ball(P(0,.014f,-.562f),P(.486f,.482f,.533f),fur,12,8);
        g.Ball(P(0,-.151f,.08f),P(.419f,.436f,.775f),stag?plume:heron,12,8);
        g.Pole(P(0,.089f,.519f),P(0,.682f,.72f),.51f,.257f,fur,11);
        g.Pole(P(0,-.349f,.753f),P(0,.612f,.815f),.283f,.26f,stag?plume:heron);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            if(stag)
            {
                for(int j=0;j<8;j++)
                {
                    float t=j/7f;
                    var point=P(s*(.384f+.071f*Sin(t*PI)),.233f+.071f*Sin(19*t),.423f-1.21f*t);
                    g.Ball(point,Vector3.One*(.051f+.021f*Sin(13*t)),plume);
                }
                for(int j=0;j<5;j++)
                {
                    var a=P(s*.24f,-.226f+.151f*j,.766f+.031f*j);
                    g.Pole(a,a+P(s*.24f,-.19f,-.073f),.122f,.017f,plume);
                }
            }
            else
            {
                for(int layer=0;layer<=2;layer++)
                for(int j=0;j<=6;j++)
                {
                    float a=layer*.9f-.11f;
                    var point=P(s*.474f*Cos(a),.487f*Sin(a)-.071f*Cos(j*1.14f+layer*2.7f),.695f-.247f*j);
                    Color hue=storm?layer==0?lapis:sky:layer==0?heron:wool;
                    g.Ball(point,P(.196f,.252f,.277f)*(.996f+.161f*Sin(j*4+layer+s)),hue,10,7);
                }
                for(int j=0;j<4;j++)
                {
                    float a=PI*j/7;
                    var p=P(s*.348f*Cos(a),.04f+.439f*Sin(a),.929f);
                    g.Ball(p,P(.244f,.263f,.253f),storm?cirrus:wool);
                }
            }
        }
        if(storm)
        {
            // A ridge of paired feathers and the broken mark of the storm.
            for(int j=0;j<7;j++)
            for(int s=-1;s<=1;s+=2)
            {
                float h=.37f+.104f*Cos(j*.87f);
                var p=P(s*.049f,.546f,.544f-j*.218f);
                Leaf(g,p,p+P(s*.24f,h,-.33f),.149f,j%2==0?ice:sky,Vector3.Up);
                var a=P(s*.405f,.547f,.39f-j*.145f);
                g.Pole(a,a+P(s*.23f,-.176f,-.113f),.061f,.016f,j%3==0?gold:malachite);
            }
        }
        // A braided collar and a small bell under the chin.
        g.Pole(P(0,.314f,.637f),P(0,.469f,.701f),.462f,.428f,stag?patina:storm?coral:lapis,12);
        g.Pole(P(0,.326f,.644f),P(0,.349f,.652f),.466f,.461f,gold,12);
        g.Build(hips);
        tail.Position=P(0,.219f,-.976f);
        g=new();
        g.Pole(default,P(0,.209f,-.306f),.136f,.031f,fur);
        g.Ball(P(0,.128f,-.185f),P(.144f,.137f,.173f),stag?plume:glint);
        g.Build(tail);
        head.Position=P(0,.636f,.835f);
        g=new();
        g.Ball(P(0,.002f,.068f),P(.472f,.499f,.473f),stag?dapple:ocean,16,10);
        if(stag)g.Ball(P(0,.093f,.031f),P(.464f,.425f,.482f),fur,13,9);
        g.Ball(P(0,-.167f,.348f),P(.337f,.292f,.359f),stag?plume:new("87708c"),14,8);
        g.Ball(P(0,-.177f,.527f),P(.26f,.208f,.211f),stag?muzzle:sky,10,7);
        g.Ball(P(0,-.064f,.708f),P(.148f,.104f,.072f),socks);
        g.Ball(P(-.036f,-.031f,.77f),P(.048f,.025f,.022f),glint);
        g.Pole(P(0,-.126f,.722f),P(0,-.254f,.724f),.018f,.012f,coal);
        for(int s=-1;s<=1;s+=2)
        {
            g.Pole(P(0,-.254f,.724f),P(s*.13f,-.216f,.687f),.017f,.012f,coal);
            g.Ball(P(s*.324f,-.113f,.374f),P(.092f,.046f,.075f),blush);
            g.Pole(P(s*.252f,.162f,.408f),P(s*.382f,.231f,.317f),.034f,.015f,stag?umber:ice);
        }
        if(stag)
        {
            g.Pole(P(0,.516f,.151f),P(0,.078f,.521f),.153f,.024f,plume);
            g.Pole(P(0,.428f,.334f),P(0,.254f,.501f),.074f,.001f,patina);
        }
        else
        {
            for(int j=-2;j<=2;j++)
            {
                float a=j*.413f;
                g.Ball(P(Sin(a)*.487f,.443f*Cos(a),.23f),P(.164f,.168f,.199f),storm?cirrus:wool);
            }
            for(int j=-1;j<=1;j++)
                g.Ball(P(.188f*j,.524f,.013f),P(.202f,.203f,.226f),storm?heron:wool);
            g.Box(P(0,.286f,.475f),P(.189f,.189f,.082f),gold,0,PI/4);
            g.Box(P(0,.291f,.522f),P(.105f,.105f,.047f),storm?coral:patina,0,PI/4);
        }
        g.Build(head);
        Face(.238f,.108f,.136f,.449f,stag?new("703f23"):new("39869a"));
        eyes.Position=P(0,.02f,0);
        g=new();
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            var e=new Geometry();
            ears[i].Position=P(s*.31f,.216f,.036f);
            var tip=P(s*.497f,.252f,-.046f);
            Leaf(e,P(0,0,0),tip,.178f,fur,Vector3.Back);
            e.Pole(P(s*.07f,.03f,.043f),tip+P(-s*.044f,0,.052f),.089f,.006f,blush);
            e.Build(ears[i]);
            if(stag)Antler(g,s);
            else Spiral(g,s,storm);
        }
        g.Build(crown);
        g=new();
        g.Pole(P(0,-.058f,0),P(0,-.243f,0),.04f,.102f,gold);
        g.Ball(P(0,-.256f,0),P(.094f,.075f,.094f),lapis);
        g.Pole(P(0,-.234f,0),P(0,-.272f,0),.138f,.146f,moon);
        g.Ball(P(0,-.317f,0),Vector3.One*.052f,ice);
        g.Build(trinket);
        trinket.Position=P(0,-.322f,.311f);
        for(int i=0;i<4;i++)
        {
            int s=SignOf(i);
            bool fore=i<2;
            var leg=feet[i];
            leg.Position=P(s*.282f,.004f,fore?.533f:-.598f);
            leg.AddChild(shin[i]=new Node3D{Position=P(0,-.538f,0)});
            shin[i].AddChild(hoof[i]=new Node3D{Position=P(0,-.556f,0)});
            g=new();
            g.Ball(P(0,-.122f,0),P(.233f,.358f,fore?.238f:.312f),fur,10,7);
            g.Pole(P(0,-.136f,0),P(0,-.538f,0),.188f,.111f,fur,8);
            g.Ball(P(0,-.499f,0),Vector3.One*.13f,stag?dapple:heron);
            g.Build(leg);
            g=new();
            g.Pole(default,P(0,-.206f,0),.107f,.092f,stag?dapple:sky);
            g.Pole(P(0,-.19f,0),P(0,-.583f,0),.096f,.069f,socks);
            g.Pole(P(0,-.384f,0),P(0,-.46f,0),.095f,.081f,stag?plume:gold);
            g.Build(shin[i]);
            g=new();
            for(int k=-1;k<=1;k+=2)g.Box(P(k*.059f,-.031f,.034f),P(.108f,.164f,.26f),socks,k*.097f,0,-.09f);
            g.Build(hoof[i]);
        }
    }

    static void Antler(Geometry g,int s)
    {
        Vector3[] prongs=[
            P(s*.241f,.31f,-.046f),P(s*.428f,.69f,-.14f),
            P(s*.807f,.934f,-.293f),P(s*1.032f,1.261f,-.246f),P(s*1.11f,1.516f,-.063f)
        ];
        for(int i=0;i<4;i++)
        {
            float r=.107f-.022f*i;
            g.Pole(prongs[i],prongs[i+1],r,r-.024f,i<2?chestnut:sap,9);
            if(i==3)continue;
            var tip=prongs[i+1]+P(-s*.097f,.349f,.15f);
            g.Pole(prongs[i+1],tip,r*.66f,.028f,sap);
            g.Pole(tip,tip+P(.044f*s,.178f,.058f),.03f,.002f,moon);
        }
        var a=prongs[2];
        g.Pole(a,a+P(s*.438f,.062f,-.22f),.064f,.008f,wood);
        Leaf(g,a,a+P(s*.436f,.121f,.146f),.132f,teal,Vector3.Back);
        Leaf(g,a,a+P(s*.343f,-.086f,.26f),.138f,fern,Vector3.Up);
        for(int j=0;j<5;j++)
        {
            float t=Tau*j/5;
            g.Ball(a+P(Cos(t)*.106f,Sin(t)*.093f,.112f),P(.093f,.095f,.077f),j%2==0?coral:blush);
        }
        g.Ball(a+P(0,0,.179f),Vector3.One*.086f,moon);
        g.Pole(prongs[0],prongs[0]+P(.064f*s,.12f,-.028f),.118f,.119f,amber);
    }

    static void Spiral(Geometry g,int s,bool storm)
    {
        Vector3 Pith(float t)
        {
            float a=1.02f+t*Tau*1.11f;
            float radius=.614f-.378f*t;
            return P(s*(.298f+.48f*t+.21f*Sin(t*PI)),.01f+Sin(a)*radius,.014f+Cos(a)*radius);
        }
        for(int i=0;i<27;i++)
        {
            float t=i/27f;
            float radius=.208f-.157f*t;
            var a=Pith(t);var b=Pith(t+1/27f);
            var color=storm?i%3==0?ice:sky:i%3==0?muzzle:sap;
            g.Pole(a,b,radius*1.02f,radius*.98f,color,10);
            g.Ball(b,Vector3.One*radius*.991f,i%3==0?gold:storm?lapis:chestnut,10,7);
        }
        g.Pole(Pith(1),Pith(1)+P(.048f*s,-.133f,-.025f),.064f,.003f,moon);
        if(!storm)return;
        var baseP=P(s*.56f,.478f,.039f);
        for(int j=0;j<3;j++)
        {
            var tip=baseP+P(s*(.087f+j*.094f),.712f-j*.102f,-.232f-.178f*j);
            g.Pole(baseP+P(0,0,-j*.12f),tip,.104f,.004f,j==0?ice:heron,5);
            g.Pole(tip-P(s*.027f,.14f,0),tip+P(s*.027f,.16f,-.065f),.044f,.001f,moon,5);
        }
    }
// Two-segment inverse kinematics in the sagittal plane. Diagonal
    // hoof pairs alternate in trot, front and rear pairs bunch in a charge.
    void Plant(int i,Vector3 where,float flick)
    {
        float reach=Clamp(Sqrt(where.Y*where.Y+where.Z*where.Z),.21f,1.09395f);
        float angle=Atan2(-where.Z,-where.Y);
        float sign=i<2?1:-1;
        float knee=sign*Acos(Clamp((.538f*.538f+.556f*.556f-reach*reach)/(2*.538f*.556f),-1,1));
        float bend=sign*PI-knee;
        float roll=Atan2(.556f*Sin(bend),.538f+.556f*Cos(bend));
        feet[i].Rotation=P(angle-roll,0,0);
        shin[i].Rotation=P(bend,0,0);
        hoof[i].Rotation=P(roll-angle-bend+flick,0,0);
    }
    static float Clamp(float x,float min,float max)=>Mathf.Clamp(x,min,max);

    void HerdPose(Unit u,float time,float run,float alert,float cast,float hit,float hurt,float fall)
    {
        bool stag=animal==Kind.Stag;
        bool storm=animal==Kind.Matriarch;
        float scale=storm?1.39f:stag?.939f:.935f;
        float breath=Sin(time*.057f),swish=Sin(time*.139f);
        float bow=Pulse(.018f,.43f,.668f,cast);
        float rush=Pulse(.595f,.775f,1.055f,cast)*(1-Rise(0,7,hit));
        float land=Pulse(-1,5,39,hit);
        float shake=u.Action.Charge>0 && hit>=0?1-Rise(58,93,hit):0;
        float vault=storm?Sin(PI*Rise(.508f,.997f,cast)):0;
        float idle=alert==0 && run==0?1:0;
        float scratch=idle*Pulse(21,62,132,time%284);
        float hop=!stag && !storm && alert==0 && run>0?Max(0,Sin(.084f*time))*1.07f:0;
        float beat=gait*.47f;
        float trot=run>0?1:0;
        float air=hop+vault*2.15f;
        float dipping=.18f*bow+.153f*land+.068f*rush+.043f*scratch;
        float tilt=.126f*bow+.126f*rush+.084f*scratch-.151f*hurt+.15f*land+.114f*shake
            +.067f*Sin(beat*2)*trot-.46f*Pulse(.35f,.59f,.88f,cast)*(storm?1:0);
        float height=1.111f-dipping+.029f*breath+.061f*trot*Abs(Sin(beat));
        hips.Position=P(0,(height+air-.493f*fall)*scale,0);
        hips.Scale*=scale;
        hips.Rotation=P(tilt,.067f*swish*idle,.034f*breath+.051f*Sin(beat)*trot+1.57f*fall);
        Vector3 pitch=Vector3.Right;
        for(int i=0;i<4;i++)
        {
            int s=SignOf(i);
            int fore=i<2?1:-1;
            float phase=beat+PI*(s==fore?1:0);
            float gallop=cast*Tau*3.93f+fore*PI*.52f+s*.43f;
            float stride=trot*Cos(phase)*.314f+.39f*Sin(gallop)*rush;
            float lift=trot*Max(0,Sin(phase))*.236f+(.258f+.17f*Cos(gallop))*rush+vault*.37f+hop*.24f;
            if(i==1){stride+=swish*.226f*bow;lift+=Max(0,breath)*.149f*bow;}
            Vector3 foot=feet[i].Position;
            var target=P(foot.X,.121f-height+lift,foot.Z+stride+fore*.04f-vault*fore*.216f);
            Plant(i,target.Rotated(pitch,-tilt)-foot,.38f*lift+vault*.41f);
        }
        float rub=scratch*Sin(time*.234f);
        float down=.46f*bow+.48f*rush+.186f*land+shake*.449f+.61f*scratch;
        head.Rotation=P(-.199f+.072f*swish+.075f*Sin(beat)*trot+down-.312f*hurt,
            .174f*idle*Sin(time*.03f)+rub*.419f+.141f*shake*Sin(time*.341f),
            .155f*idle*breath+.159f*shake*swish+.242f*rub);
        crown.Rotation=P(.051f*swish+.046f*shake,.061f*shake*breath,0);
        trinket.Rotation=P(-tilt+.221f*swish*rush+.159f*Sin(beat)*trot,0,.136f*breath+.11f*shake*swish);
        tail.Rotation=P(.178f*swish+.27f*alert+.423f*bow,.387f*swish,0);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            ears[i].Rotation=P(-.07f+.21f*Sin(time*.153f+i),s*(.12f+.533f*bow+.515f*shake),s*(.196f*alert-.408f*land));
        }
    }
}
