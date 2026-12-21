using Godot;
using System;
using static System.MathF;
using static Catallaxy.Geometry;

namespace Catallaxy;

public class Grove
{
    readonly Geometry g = new();
    readonly Random random = new(732);
    readonly Color wood = new("744733"), beam = new("523b35");
    float R(float min,float max) => Mathf.Lerp(min,max,random.NextSingle());
    static float Creek(float z) => -13.1f + 1.15f*Sin(z*.37f+.5f);
    static float Path(float x) => Mathf.Lerp(2.45f+.55f*Sin(x*.38f),
        .45f - x*.27f + 1.05f*Sin(x*.5f+2.6f),Mathf.SmoothStep(-9,-5,x));

    internal Grove(){}
    public Grove(Node3D root)
    {
        var sun=new DirectionalLight3D {
            RotationDegrees=new(-48,-34,0),LightEnergy=.47f, LightColor=new("fff0d3"),
            ShadowEnabled=true,DirectionalShadowMaxDistance=75, ShadowOpacity=.65f
        };
        root.AddChild(sun);
        root.AddChild(new WorldEnvironment{Environment=new Godot.Environment {
            BackgroundMode=Godot.Environment.BGMode.Color, BackgroundColor=new("39564a"),
            AmbientLightSource=Godot.Environment.AmbientSource.Color,
            AmbientLightColor=new("cbd8ff"),AmbientLightEnergy=.53f
        }});
        Floor(root);
        var forest=new Forest(root);
        Cottage(root,11.3f,-9.6f);
        Bridge(2.8f);
        for(float z=-31;z<33;z+=2.9f)
        for(float x=-36;x<36;x+=3.1f)
        {
            float a=x+R(-1.3f,1.3f),b=z+R(-1.25f,1.25f);
            if(a>-16 && a<17 && b> -15 && b<20)continue;
            if(b>4 && b<11 && a< -15 && a> -22) continue;
            if(Abs(a-Creek(b))<1.8f || Abs(b-Path(a))<2.2f)continue;
            forest.Tree(a,b,R(.8f,1.53f));
        }
        foreach(var (x,z) in new[]{(-17f,-4f),(-10f,-10f),(-7f,-12f),(-3f,-13f),(3f,-13f),
            (6f,-11f),(15f,-8f),(17f,-1f),(15.5f,6f),(14f,10f),(12f,15f),(8f,18f),
            (-20.5f,12f),(-9f,15.5f),(-4f,18f),(-11f,15.8f)})
            forest.Tree(x,z,R(.83f,1.31f));

        for(int i=0;i<22000;i++)
        {
            float x=R(-29,29),z=R(-24,24);
            float edge=P(x/11,0,z/9).Length();
            if(Abs(x-Creek(z))<1.36f || Abs(z-Path(x))<1.2f || (edge<1 && R(0,1)<.68))continue;
            var at=P(x,.012f,z);
            var grass = new Color(random.Next(3) switch {0=>"9ab455",1=>"608548",_=>"b7be65"});
            for(int j=-1;j<=1;j++)
                g.Tri(at+P(-.025f,0,0),at+P(.025f,0,0),at+P(j*.095f,R(.05f,.24f),-.04f),grass,P(0,1,1));
            if(edge>.7f && random.Next(38)==0)Flowers(at);
        }
        for(int i=0;i<280;i++)
        {
            float t=R(0,Tau), x=Cos(t)*R(11.9f,18f),z=Sin(t)*R(9.8f,16f);
            if(Abs(x-Creek(z))<1.45f || Abs(z-Path(x))<1.76f || (x>7 && x<14 && z<-5))continue;
            forest.Bush(P(x,.02f,z),R(.25f,.93f));
        }
        for(int i=0;i<98;i++)
        {
            float t=R(0,Tau),x=Cos(t)*R(11.7f,13.7f),z=Sin(t)*R(9.8f,11.3f);
            if(Abs(x-Creek(z))<1.5 || Abs(z-Path(x))<1.4) continue;
            Rock(P(x,0,z), R(.17f,.71f));
        }
        Fence(P(-5.3f,0,-9.6f),6);
        Fence(P(10.45f,0,5.3f),5);
        Fence(P(-7.6f,0,8.85f),4);
        Sign(P(-10.2f,0,4.35f));
        Sign(P(8.9f,0,-5.7f));
        g.Build(root);
    }

    // Bake a continuous mottled ground texture with worn paths and a stony streambed.
    void Floor(Node3D root)
    {
        const int size=1792;
        var pixels=new byte[size*size*3];
        var noise=new float[256,256];
        for(int j=0;j<256;j++)for(int i=0;i<256;i++)noise[i,j]=R(-1,1);
        float N(int x,int y,int k)
        {
            int u=x>>k,v=y>>k;
            float a=x/(float)(1<<k)-u,b=y/(float)(1<<k)-v;
            float F(int i,int j)=>noise[i&255,j&255];
            return Mathf.Lerp(Mathf.Lerp(F(u,v),F(u+1,v),a),Mathf.Lerp(F(u,v+1),F(u+1,v+1),a),b);
        }
        Color green=new("748e49"),sun=new("b3bf68"),shade=new("345849"),sand=new("cfae7a"),
            soil=new("a98459"),water=new("40757a"),shallows=new("7eae96");
        var paths=new float[size];
        for(int x=0;x<size;x++)paths[x]=Path(x/28f-32);
        System.Threading.Tasks.Parallel.For(0,size,j=>
        {
            float z=j/28f-32,creek=Creek(z);
            for(int i=0;i<size;i++)
            {
                float x=i/28f-32;
                float n=N(i,j,0)*.32f+N(i,j,2)*.4f+N(i,j,4)*.36f+N(i,j,6)*.57f;
                float edge=Sqrt(x*x/126+z*z/84);
                float field=.55f+n*.45f+N(i,j,7)*.38f;
                var c=green.Lerp(sun,Math.Clamp(field,0,1));
                c=c.Lerp(shade,Mathf.SmoothStep(.6f,1.78f,edge+n*.38f)*.9f);
                float trail=Abs(z-paths[i]);
                if(z<-1)trail=Min(trail,Abs(x-10.1f+(z+6.6f)*.36f)+.45f);
                float wear=1-Mathf.SmoothStep(.62f,2.1f,trail+n*.67f);
                c=c.Lerp(sand.Lerp(soil,.21f+n*.43f),wear);
                float bank=Abs(x-creek)+.24f*n;
                if(bank<1.64f)c=water.Lerp(shallows,Math.Clamp(bank*.63f+n*.48f,0,1)).Lerp(c,Mathf.SmoothStep(1.13f,1.64f,bank));
                c=Tint(c,1+n*.117f);
                int ix=3*(j*size+i);
                pixels[ix]=(byte)c.R8;pixels[ix+1]=(byte)c.G8;pixels[ix+2]=(byte)c.B8;
            }
        });
        var texture=ImageTexture.CreateFromImage(Image.CreateFromData(size,size,false,Image.Format.Rgb8,pixels));
        root.AddChild(new MeshInstance3D{Mesh=new PlaneMesh{Size=new(64,64)},MaterialOverride=new StandardMaterial3D{
            AlbedoTexture=texture,TextureFilter=BaseMaterial3D.TextureFilterEnum.Nearest,
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded}});
        for(int i=0;i<1900;i++)
        {
            float x=R(-28,28),z=Path(x)+R(-1.61f,1.61f);
            if(Abs(x-Creek(z))<1.47f)continue;
            g.Ball(P(x,.008f,z),P(R(.02f,.14f),.016f,R(.02f,.071f)),Tint(new Color("ceb480"),R(.71f,1.15f)),5,2);
        }
        for(int i=0;i<590;i++)
        {
            float z=R(-28,28);
            var v=P(Creek(z),.016f,z);
            if(random.Next(2)==0)
                g.Box(v+P(R(-1,1),0,0),P(R(.03f,.42f),.014f,.026f),Tint(new Color("a6cebd"),R(.68f,1.17f)),R(-.26f,.26f));
            var bank=v+P((i%2==0?1:-1)*R(1.04f,1.56f),0,0);
            Rock(bank,R(.06f,.36f));
        }
    }

    void Flowers(Vector3 at, Geometry? target=null)
    {
        var color = new Color(random.Next(4) switch{0=>"ebb84a",1=>"d48789",2=>"c8acdc",_=>"fff3b7"});
        for(int i=0;i<4;i++)
        {
            var p=at+P(R(-.32f,.32f),R(.16f,.31f),R(-.2f,.2f));
            (target??g).Pole(p-Vector3.Up*.32f,p,.018f,.012f,new Color("48874a"),3);
            (target??g).Ball(p,P(.075f,.058f,.07f),color,5,3);
        }
    }
    void Rock(Vector3 p,float s) => g.Ball(p,P(1,.74f,.85f)*s,
        new Color("575552").Lerp(new("949077"),R(0,1)),7,4);
    void Fence(Vector3 p,int n)
    {
        for(int i=0;i<=n;i++)
        {
            var a=p+P(1.1f*i,0,0);
            g.Box(a+Vector3.Up*.43f,P(.17f,.9f,.19f),wood,0,R(-.09f,.09f));
            g.Box(a+Vector3.Up*.89f,P(.18f,.06f,.2f),new Color("a67a55"));
            if(i<n) foreach(float y in new[]{.33f,.66f})
                g.Box(a+P(.55f,y,0),P(1.12f,.14f,.12f),new Color("89553b"),0,R(-.08f,.08f));
        }
    }
    void Sign(Vector3 at)
    {
        g.Box(at+P(0,.72f,0),P(.18f,1.48f,.18f),wood);
        g.Box(at+P(.1f,1.1f,.1f),P(1.14f,.34f,.13f),new Color("92572f"),0,.1f);
        g.Box(at+P(.1f,1.1f,.18f),P(.53f,.065f,.04f),new Color("ffe199"),0,.1f);
        for(int i=-1;i<=1;i+=2)
            g.Box(at+P(.29f,1.12f+.06f*i,.18f),P(.18f,.05f,.04f),new Color("ffe199"),0,-i*.73f);
    }
    void Bridge(float z)
    {
        var p=P(Creek(z),0,z);
        for(int i=-6;i<=6;i++)
            g.Box(p+P(i*.35f,.2f-.004f*i*i,0),P(.33f,.16f,R(1.85f,2)),i%2==0?new Color("956143"):new Color("86563b"),0,-.02f*i);
        for(int sign=-1;sign<=1;sign+=2)
        {
            var v=p+P(0,0,sign*.91f);
            for(int i=-2;i<=2;i++)
            {
                g.Box(v+P(i,.45f,0),P(.17f,1.12f,.17f),wood);
                g.Box(v+P(i,1,0),P(.22f,.09f,.22f),new Color("b98a5c"));
            }
            g.Box(v+P(0,.83f,0),P(4.2f,.14f,.13f),new Color("7e4831"));
        }
    }
    internal MeshInstance3D Cottage(Node3D root,float x,float z,bool village=false)
    {
        var p=Vector3.Zero;
        Color redRoof=!village?new("943f32"):new(x switch { < -16=>"49807a", <0=>"934534", <10=>"496379", <23=>"7e482c", _=>"983f31" });
        var g=new Geometry();
        void Box(float x,float y,float z,float w,float h,float d, Color c,float roll=0)
            => g.Box(p+P(x,y,z),P(w,h,d),c,0,roll);
        Box(0,1.14f,0,4,2.4f,3.3f,new Color("ebd3a9"));
        Box(0,.27f,0,4.2f,.54f,3.45f,new Color("91857a"));
        Box(0,2.17f,0,4.33f,.21f,3.6f,beam);
        for(int i=-2;i<=2;i++)
            Box(i,1.22f,1.68f,.13f,2.28f,.13f,beam);
        Box(0,1,1.78f,1.04f,1.94f,.18f,beam);
        for(int i=-2;i<=2;i++)Box(i*.172f,1,1.88f,.16f,1.76f,.06f,wood);
        g.Ball(p+P(.28f,1,1.95f),Vector3.One*.085f,new Color("ffd753"));
        Box(0,.1f,2,1.45f,.23f,.65f,new Color("c7ad94"));
        for(int i=-1;i<=1;i+=2)
        {
            Box(i*1.48f,1.35f,1.76f,.86f,1,.16f,beam);
            Box(i*1.48f,1.35f,1.86f,.7f,.82f,.06f,new Color("e9aa62"));
            Box(i*1.48f,1.35f,1.92f,.075f,.86f,.06f,beam);
            Box(i*1.48f,1.35f,1.92f,.73f,.075f,.06f,beam);
            Box(i*1.48f,.78f,1.92f,1,.24f,.37f,wood);
            for(int f=-2;f<=2;f++)
            {
                var a=P(i*1.48f+f*.18f,.91f,2.01f);
                g.Ball(a,P(.16f,.14f,.17f),new Color("47622c"),6,4);
                Flowers(a,g);
            }
            Box(i*.72f,2.95f,1.7f,.11f,1.26f,.13f,wood,i*.34f);
            Box(i*1.3f,2.67f,1.69f,.09f,.76f,.13f,beam);
            Box(i*2.02f,1.2f,0,.1f,2.24f,.13f,beam);
            for(int j=-1;j<=1;j+=2)
            {
                Box(i*2.04f,1.29f,j*.77f,.1f,.98f,.7f,beam);
                Box(i*2.10f,1.29f,j*.77f,.05f,.75f,.52f,new Color("edaf58"));
                Box(i*2.14f,1.29f,j*.77f,.05f,.07f,.57f,beam);
                Box(i*2.14f,1.29f,j*.77f,.05f,.86f,.05f,beam);
            }
            g.Tri(p+P(-2,2.3f,i*1.6f),p+P(2,2.3f,i*1.6f),p+P(0,4.2f,i*1.6f),new Color("ffc881"),P(0,0,i));
            Box(i*1.15f,3.19f,0,3.36f,.25f,4.2f,beam,-i*.72f);
            for(int j=0;j<14;j++)
            for(int k=-8;k<=8;k++)
            {
                float u=i*(.095f+j*.175f),v=4.48f-.155f*j,w=k*.258f+(j%2)*.08f;
                Box(u,v,w,.319f,.115f,.254f,Tint(redRoof,R(.72f,1.27f)),-i*.63f);
                Box(u+i*.116f,v-.049f,w,.04f,.05f,.245f,new Color("b76b48"),-i*.63f);
            }
            Box(i*1.15f,3.28f,2.2f,3.55f,.21f,.2f,wood,-i*.72f);
        }
        for(int k=-7;k<=7;k++)
            Box(0,4.59f,k*.303f,.32f,.19f,.29f,Tint(new Color("b36a4c"),R(.74f,1.15f)));
        for(int j=0;j<7;j++)
        {
            Box(1.34f,3.48f+j*.19f,-.41f,.62f,.177f,.64f,Tint(new Color("83624e"),R(.7f,1.15f)));
            Box(1.34f+(j%2==0?-.11f:.1f),3.48f+j*.19f,-.082f,.025f,.17f,.035f,beam);
        }
        Box(1.34f,4.94f,-.41f,.52f,.01f,.51f,new Color("312933"));
        for(int i=0;i<5;i++)
            Box(.1f,.38f+i*.32f,1.919f,.75f,.039f,.037f,beam);
        for(int i=0;i<4;i++)
            Box(-.24f,.56f+i*.29f,1.931f,.058f,.07f,.022f,new Color("b39458"));
        Box(0,3.12f,1.69f,.18f,1.7f,.17f,wood);
        Box(1.34f,3.82f,-.41f,.59f,2,.61f,new Color("9e7966"));
        Box(1.34f,4.83f,-.41f,.75f,.2f,.76f,beam);
        for(int i=0;i<3;i++)
        {
            float bank=village && x==-14?-1:1;
            var a=p+P(bank*(2.48f+i*.53f),.12f,1.65f);
            g.Pole(a,a+Vector3.Up*.83f,.34f,.33f,wood,10);
            foreach(float h in new[]{.1f,.6f})g.Pole(a+Vector3.Up*h,a+Vector3.Up*(h+.1f),.36f,.36f,new Color("453747"),10);
        }
        var house=g.Build(root);
        var shadow=Pixels.Shade();
        Pixels.Shadow(root,shadow,P(x,.01f,z),5.45f);
        if(!village)Pixels.Shadow(root,shadow,P(Creek(2.8f),0,2.8f),2.52f);
        house.Position=P(x,0,z);
        house.RotationDegrees=P(0,-24,0);
        house.Scale=Vector3.One*1.36f;
        return house;
    }
}
