using Godot;
using System;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// Small anatomical rigs, with the hips as the root, a joint for the skull,
// articulated ears and paws. Animations sample the same tick as hit detection.
internal sealed partial class Critter
{
    readonly Node3D body=new(),hips=new(),head=new(),eyes=new(),crown=new(),tail=new(),trinket=new();
    readonly Node3D[] feet=[new(),new(),new(),new()],arms=[new(),new()],ears=[new(),new()];
    readonly Node3D shade=new();
    readonly Kind animal;
    static readonly Color coal=new("2a1b29"),glint=new("fffbe4"),muzzle=new("ffdea3"),blush=new("eb8563"),
        chestnut=new("814137"),amber=new("ffb64d"),fern=new("88b83d"),pine=new("1e5348"),
        teal=new("3b9673"),sprout=new("daec6e");
    float facing,gait;
    V old;
    static int SignOf(int index)=>index%2==0?-1:1;
    public Critter(Node3D root,Kind kind)
    {
        animal=kind;
        root.AddChild(body);root.AddChild(shade);
        body.AddChild(hips);
        hips.AddChild(head);hips.AddChild(tail);
        head.AddChild(eyes);head.AddChild(crown);head.AddChild(trinket);
        foreach(var f in feet)hips.AddChild(f);
        foreach(var a in arms)hips.AddChild(a);
        foreach(var e in ears)head.AddChild(e);
        Pixels.Shadow(shade,Pixels.Shade(),Vector3.Zero,kind==Kind.Lynx?1.06f:kind==Kind.Turret?1.54f:Species.Get(kind).Radius*2.35f);
        switch(kind)
        {
            case Kind.Lynx:Lynx();break;
            case Kind.Turret:Watchman();break;
            case Kind.Heron:ReedFisher();break;
            case Kind.Iria:miniature=new Bellcarp(hips);break;
            case Kind.Crab:Teapot();break;
            case Kind.Boar:FruitBoar();break;
            case Kind.Bumble:Bumblebee();break;
            case Kind.Otter:RiverAnimal();break;
            case Kind.Root:Stump();break;
            case Kind.Willow:Sovereign();break;
            case Kind.Moss:Mushroom();break;
            case Kind.Moth:Moth();break;
            case Kind.Cairn:Gatekeeper();break;
            case Kind.Newt:Salamander();break;
            case Kind.Founder:Smith();break;
            case Kind.Whale:Leviathan();break;
            case Kind.Stag:case Kind.Ram:case Kind.Matriarch:Ungulate(kind==Kind.Stag,kind==Kind.Matriarch);break;
        }
    }

    static void Leaf(Geometry g,Vector3 start,Vector3 end,float size,Color color,Vector3 normal)
    {
        var step=end-start;
        var d=step.Cross(normal).Normalized()*size;
        var p=start+step*.48f;
        var m=p+normal*.38f*size;
        for(int i=-1;i<=1;i+=2)
        {
            var c=Tint(color,i==1?.81f:1.04f);
            var side=p+d*i;
            g.Tri(start,side,m,c,normal);g.Tri(m,side,end,c,normal);
            g.Tri(start,side,end,Tint(c,.68f),-normal);
        }
        g.Pole(start,m,size*.084f,size*.061f,sprout,4);
        g.Pole(m,end,size*.067f,.002f,sprout,4);
    }

    void Face(float dx,float width,float height,float z,Color? iris=null)
    {
        var g=new Geometry();
        for(int s=-1;s<=1;s+=2)
        {
            var p=P(s*dx,0,z);
            var size=P(width,height,width*.54f);
            g.Ball(p,size,coal,12,7);
            g.Ball(p+P(0,-height*.23f,.27f*width),size*.74f,iris??new Color("713529"),10,7);
            g.Ball(p+P(-.13f*width,.27f*height,.52f*width),size*.426f,glint,8,6);
            g.Ball(p+P(.37f*width,-.43f*height,.69f*width),Vector3.One*width*.134f,muzzle,7,5);
        }
        g.Build(eyes,false);
    }

    void Mushroom()
    {
        var g=new Geometry();
        var cream=new Color("ffedb9");
        g.Ball(P(0,.37f,0),P(.525f,.431f,.44f),muzzle,15,9);
        g.Ball(P(0,.42f,.039f),P(.463f,.37f,.449f),cream,14,9);
        for(int i=0;i<11;i++)
        {
            float t=Tau*i/11;
            g.Ball(P(Cos(t)*.416f,.16f,Sin(t)*.34f),P(.145f,.135f,.14f),
                new(i%2==0?"cb8137":"9a552f"),8,4);
        }
        g.Build(hips);
        head.Position=P(0,.75f,.026f);
        g=new();
        g.Ball(P(0,0,0),P(.585f,.465f,.531f),cream,16,10);
        g.Ball(P(0,-.071f,.19f),P(.491f,.317f,.368f),glint);
        for(int s=-1;s<=1;s+=2)
        {
            g.Ball(P(s*.349f,-.062f,.43f),P(.116f,.054f,.058f),blush,8,5);
            g.Pole(P(s*.095f,-.073f,.543f),P(s*.053f,-.116f,.551f),.018f,.021f,chestnut);
            g.Pole(P(s*.053f,-.116f,.551f),P(0,-.082f,.559f),.021f,.017f,chestnut);
        }
        g.Ball(P(0,-.034f,.557f),P(.052f,.045f,.037f),chestnut);
        g.Build(head);
        Face(.216f,.093f,.136f,.52f);
        eyes.Position=P(0,.068f,0);
        crown.Position=P(0,.299f,-.076f);
        g=new();
        // Pleated gills below an asymmetric cap, with light stipple and dew.
        Vector3 Rim(float a,float t,float radius=1)
        {
            float r=(.97f+.044f*Cos(a*5)+.028f*Sin(a*3))*t*radius;
            return P(r*Cos(a),.73f*Sqrt(Max(0,1-t*t))+.076f*Sin(a*3)*t,r*Sin(a)*.937f);
        }
        int segments=36;
        Color[] colors=[new("c0da55"),new("a4c73e"),new("80b93c"),new("67a831"),new("458536"),new("316734")];
        for(int i=0;i<segments;i++)
        {
            float a=Tau*i/segments,b=Tau*(i+1)/segments;
            for(int j=0;j<6;j++)
            {
                float f=Sin(j*PI/12),h=Sin((j+1)*PI/12);
                var dir=P(Cos(a),1,Sin(a));
                var col=Tint(colors[j],.924f+.085f*Cos(i*14+j*3));
                g.Quad(Rim(a,f),Rim(b,f),Rim(b,h),Rim(a,h),col,dir);
            }
            var under=Vector3.Down*.127f;
            g.Quad(Rim(a,1),Rim(b,1),Rim(b,1,.965f)+under,Rim(a,1,.965f)+under,new("efb443"),P(Cos(a),0,Sin(a)));
            g.Tri(P(0,.074f,0),Rim(a,1,.965f)+under,Rim(b,1,.965f)+under,
                i%2==0?new("f9d982"):new("af6431"),Vector3.Down);
            if(i%3==0)
            {
                var place=Rim(a,.73f+Sin(i*13)*.13f);
                g.Ball(place,P(.091f,.059f,.089f)*(1.07f+.41f*Sin(i)),i%2==0?glint:sprout,9,6);
            }
        }
        for(int j=0;j<5;j++)
        {
            float t=j*Tau/5;
            var baseP=P(-.37f,.653f,.125f);
            g.Ball(baseP+P(.123f*Sin(t),.037f,.123f*Cos(t)),P(.116f,.059f,.101f),glint);
        }
        g.Ball(P(-.37f,.724f,.125f),P(.092f,.086f,.091f),amber);
        cowl=new(){Shader=ResourceLoader.Load<Shader>("res://Play/cowl.gdshader")};
        g.Build(crown).MaterialOverride=cowl;
        var stem=new Node3D{Position=P(.084f,.694f,-.047f)};
        crown.AddChild(stem);
        g=new();
        g.Pole(Vector3.Zero,P(.08f,.403f,0),.049f,.031f,pine);
        Leaf(g,P(.066f,.32f,0),P(-.239f,.6f,.06f),.148f,teal,Vector3.Back);
        Leaf(g,P(.066f,.311f,0),P(.567f,.637f,.066f),.183f,fern,Vector3.Back);
        g.Build(stem);stemNode=stem;
        g=new();
        g.Ball(default,P(.111f,.127f,.114f),new("68d2c8"));
        g.Ball(P(-.02f,.06f,.067f),Vector3.One*.051f,glint);
        g.Build(trinket,false);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            arms[i].Position=P(s*.437f,.48f,.093f);
            g=new();
            g.Ball(P(s*.087f,-.078f,.033f),P(.137f,.174f,.107f),muzzle);
            Leaf(g,P(s*.09f,0,.074f),P(s*.133f,-.28f,.135f),.124f,fern,Vector3.Back);
            g.Build(arms[i]);
            g=new();
            g.Ball(P(0,.097f,.054f),P(.208f,.15f,.319f),chestnut,10,5);
            g.Ball(P(0,.151f,.089f),P(.197f,.136f,.303f),new("c67639"),10,5);
            g.Build(feet[i]);
        }
    }

    Node3D? stemNode;
    ShaderMaterial? cowl;
    float lastGust;
    internal float Fold{get;private set;}
    static float Rise(float start,float end,float x)=>Mathf.SmoothStep(start,end,x);
    static float Pulse(float a,float b,float c,float t)=>Rise(a,b,t)*(1-Rise(b,c,t));
    public void Pose(Unit u,int t,float height,bool reset,bool fieldNote=false,float travelled=-1)
    {
        float d=travelled>=0?travelled:V.Distance(old,u.At);
        if(!reset)gait+=Min(d,.25f)*6.32f;
        old=u.At;
        float dir=Atan2(u.Face.X,u.Face.Y);
        facing=reset?dir:Mathf.LerpAngle(facing,dir,.204f);
        body.Position=Clearing.Ground(u.At,height);body.Rotation=P(0,facing,0);
        shade.Position=Clearing.Ground(u.At,.048f);
        float time=t+.33f+u.Id*39;
        float fall=u.Alive?0:Rise(0,43,t-u.LostAt);
        float fading=u.Alive?0:Rise(64,103,t-u.LostAt);
        float hurt=Pulse(-1,4,14,t-u.LastHit);
        float run=d>.006f && u.Action.Ready?1:0;
        float alert=u.Target>=0?1:0;
        var a=u.Action;
        float cast=a.Ready?0:Math.Clamp((t-a.Start)/(float)Math.Max(1,a.Impact-a.Start),0,1);
        float hit=a.Ready?-1:t-a.Impact;
        float bounce=Sin(time*.082f);
        hips.Scale=Vector3.One*Max(.001f,1-fading);
        shade.Scale=Vector3.One*Max(.001f,1-fading);
        eyes.Scale=P(1,Max(.065f,1-Pulse(0,3,7,time%157)-hurt-.94f*fall),1);
        if(animal is Kind.Root or Kind.Willow)TreePose(u,time,run,alert,cast,hit,hurt,fall);
        if(animal is Kind.Stag or Kind.Ram or Kind.Matriarch)HerdPose(u,time,run,alert,cast,hit,hurt,fall);
        if(animal==Kind.Whale)Breach(time);
        if(animal==Kind.Iria)ShowCarp(t);
        if(animal==Kind.Founder)SmithPose(u,time,cast,hit,hurt,fall);
        if(animal==Kind.Newt)NewtPose(u,time,run,alert,cast,hit,hurt,fall);
        if(animal==Kind.Cairn)GatePose(u,time,run,alert,cast,hit,hurt,fall);
        if(animal==Kind.Moth)MothPose(u,time,run,alert,cast,hit,hurt,fall);
        if(animal==Kind.Lynx)LynxPose(u,time,run,cast,hit,hurt,fall);
        if(animal==Kind.Turret)WatchPose(u,t,cast,hit,hurt,fall);
        if(animal==Kind.Heron)FisherPose(u,time,run,alert,cast,hit,hurt,fall);
        if(animal==Kind.Crab)TeapotPose(u,time,run,alert,cast,hit,hurt,fall);
        if(animal==Kind.Boar)BoarPose(u,t,time,run,alert,cast,hit,hurt,fall);
        if(animal==Kind.Bumble)BumblePose(u,time,run,alert,cast,hit,hurt,fall);
        if(animal==Kind.Otter)RiverPose(u,time,run,alert,cast,hit,hurt,fall);
        if(animal==Kind.Moss)
        {
            int age=Windshift.Age(t);
            bool seesWind=fieldNote || u.At.X is >541 and <559 && Windshift.Quiet(u,t);
            float gust=seesWind?Windshift.Gust(t):0;
            float lean=Windshift.Direction(t)*gust;
            float spring=seesWind?Pulse(196,221,269,age):0;
            float hold=seesWind?Rise(107,128,age)*(1-Rise(193,224,age)):0;
            float pinch=seesWind?Rise(116,142,age)*(1-Rise(182,211,age)):0;
            if(Fold!=pinch)cowl!.SetShaderParameter("pleat",pinch);
            if(lastGust!=lean)cowl!.SetShaderParameter("gust",lastGust=lean);
            Fold=pinch;
            float wait=time%227;
            float calm=alert==0?(1-gust)*(1-spring):0;
            float sip=calm*Pulse(16,54,74,wait);
            float sneeze=calm*Pulse(68,77,104,wait);
            float tuck=Pulse(.0f,.45f,.68f,cast);
            float air=Sin(PI*Rise(.49f,1,cast));
            float land=Pulse(-1,5,39,hit);
            float lope=Abs(Sin(gait))*run;
            hips.Position=P(0,.142f+.048f*bounce+.166f*lope+air*1.59f+.23f*fall,.055f*run);
            hips.Rotation=P(.1f*run-.131f*alert+.26f*tuck+.31f*air-.26f*land-.35f*hurt-.32f*sip+.47f*sneeze,
                .062f*bounce+.11f*Sin(gait)*run,fall*1.69f+.078f*bounce-.165f*hurt);
            float press=.226f*tuck+.18f*land+.137f*sneeze;
            hips.Rotation+=P(.137f*gust-.143f*spring,-.14f*lean,.094f*lean);
            press+=.173f*pinch-.09f*spring;
            hips.Scale*=P(1+press*.63f,1-press,1+press*.63f);
            head.Rotation=P(-.468f+.063f*bounce+.32f*tuck-.24f*sip,-.218f*Sin(time*.045f)*(1-alert),.06f*bounce);
            crown.Rotation=P(-.145f+1.23f*tuck-.56f*air+.23f*land+.274f*sneeze+.084f*bounce,.09f*bounce,.084f*bounce);
            crown.Scale=P(1-.42f*tuck+.064f*land,1+.177f*tuck,1-.34f*tuck);
            stemNode!.Rotation=P(.33f*Sin(time*.123f)+.52f*air,0,.22f*bounce-.53f*hurt+.37f*tuck);
            head.Rotation+=P(.29f*pinch-.16f*spring,-.194f*lean,.04f*lean);
            crown.Rotation=crown.Rotation.Lerp(P(-.074f,0,0),pinch)+P(-.104f*spring,.102f*Sin(.33f*age)*gust,.083f*lean);
            stemNode.Rotation+=P(-.18f*gust,0,lean*(-.963f+.18f*Cos(.27f*age)));
            eyes.Scale*=P(1,1-.94f*hold,1);
            trinket.Visible=sip>.42f;
            trinket.Position=P(.37f,1.076f+.49f*(1-sip),.14f);
            for(int i=0;i<2;i++)
            {
                int s=SignOf(i);
                arms[i].Rotation=P(.075f*Sin(gait)*run*s-.66f*alert,0,s*(.19f+.096f*bounce+.64f*air+.39f*sip+1.86f*hold));
                feet[i].Position=P(s*.26f,-.173f+.114f*Max(0,Cos(gait)*s)*run,.19f*Sin(gait)*s*run-.19f*air);
                feet[i].Rotation=P(-.68f*air,s*.21f,0);
            }
            shade.Scale*=1-.39f*air;
        }
    }
}
