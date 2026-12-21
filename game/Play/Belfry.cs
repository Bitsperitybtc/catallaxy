using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Catallaxy.Geometry;

namespace Catallaxy.Play;

// A miniature valley seen from the open storey of the bell tower.
// Only the sky is a backdrop. Keep the floor at the same height as the
// battle scenes so the preview can use the unmodified player skeletons.
internal sealed class Belfry
{
    readonly ShaderMaterial dawn=new(),silk=new();
    readonly Random dice=new(137);
    readonly Playfield world;
    readonly Node3D bell=new();
    readonly List<Swallow> flock=[];
    readonly List<MeshInstance3D> petals=[];
    float Range(float low,float high)=>Mathf.Lerp(low,high,dice.NextSingle());
    static readonly Vector3 up=Vector3.Up,front=Vector3.Back;
    static readonly Color honey=new("f8c677"),brass=new("b56e39"),iron=new("463341"),
        oak=new("733e33"),sky=new("f8d7b4"),stone=new("dac79d"),night=new("475777");
    public Belfry(Playfield game)
    {
        world=game;
        game.AddChild(new WorldEnvironment{Environment=new Godot.Environment {
            BackgroundMode=Godot.Environment.BGMode.Color, BackgroundColor=new("e7b6ac"),
            AmbientLightSource=Godot.Environment.AmbientSource.Color,
            AmbientLightColor=new("cddaff"),AmbientLightEnergy=.62f}});
        game.AddChild(new DirectionalLight3D{RotationDegrees=new(-41,49,0),LightEnergy=.92f,
            LightColor=new("ffdfb4"),ShadowEnabled=true,DirectionalShadowMaxDistance=62,ShadowOpacity=.71f});
        dawn.Shader=new Shader{Code=System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://Play/dawn.gdshader"))};
        game.Lens.AddChild(new MeshInstance3D{Mesh=new QuadMesh{Size=new(5.804f*16/9,5.804f)},
            Position=P(0,0,-88),MaterialOverride=dawn,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        Valley();
        Terrace();
        Campanile();
        for(int i=0;i<9;i++)flock.Add(new Swallow(game,i));
        for(int i=0;i<38;i++)
        {
            var g=new Geometry();
            Color c=i%4==0?new("ee6b72"):i%4==1?new("fff8e4"):honey;
            g.Tri(P(-.032f,0,0),P(.019f,.009f,0),P(.012f,-.013f,0),c,front);
            g.Tri(P(-.032f,0,0),P(.019f,.009f,0),P(.012f,-.013f,0),c,-front);
            var petal=g.Build(game,false);
            petal.Scale=Vector3.One*Range(.18f,.89f);
            petals.Add(petal);
        }
    }

    void Valley()
    {
        var g=new Geometry();
        Color haze=new("caadb1");
        float Stream(float z)=>-1.42f+.61f*Sin(z*1.11f+.1f);
        float Span(float z)=>.39f+.026f*(z+20);
        for(int i=0;i<74;i++)
        {
            float z=-21+i*.175f;
            float x=Stream(z);
            var a=P(x,-2.36f,z);var b=P(Stream(z+.175f),-2.36f,z+.175f);
            var w=P(Span(z),0,0);
            g.Quad(a-w,a+w,b+w,b-w,new("81c1ca"),up);
            for(int j=0;j<4;j++)
            {
                float offset=Range(-.3f,.3f);
                g.Box(a+P(offset,.003f,.041f*j),P(Range(.015f,.22f),.005f,.016f),j==0?honey:sky);
            }
            foreach(int s in new[]{-1,1})
            {
                var h=P(.075f*s,-.02f,0);
                var t=P(7*s,0,0);
                var l=a+.94f*s*w;
                var r=b+.94f*s*w;
                Color waterEdge=new("c6c7ad");
                g.Quad(l,r,r+h+up*.07f,l+h+up*.07f,waterEdge,up);
                g.Quad(l+h+up*.07f,r+h+up*.07f,r+t,l+t,new("729097"),up);
            }
        }
        for(int i=0;i<22;i++)
        {
            float x=i*.399f-4.2f;
            var at=P(x,-2.61f+.17f*Sin(x*3),-21.06f);
            g.Ball(at,P(.832f,.514f+.133f*Sin(5*x),.531f),new("637993"),9,5);
        }
        // The narrow gaps between tree crowns show the water all the
        // way back to the drawbridge. Use a deeper blue in the distance.
        Color pine=new("2a5666");
        for(int j=0;j<4;j++)
        {
            for(int i=0;i<117;i++)
            {
                float x=Range(-4.3f,3.8f);
                float z=-18.7f+2.52f*j+Range(-1.6f,1.05f);
                float gap=Abs(Stream(z)-x);
                if(gap<Span(z)+.089f)continue;
                var peak=Clamp01((gap-.58f)*.39f);
                var r=Range(.12f,.4f);
                float y=-2.38f+peak*(.26f+.34f*Sin(x*1.8f+j*3.1f));
                var p=P(x,y,z);
                Color woodland=new Color("286660").Lerp(new("3e9784"),Range(0,.84f));
                woodland=woodland.Lerp(j==3?new("ad7657"):new("9ba953"),Range(0,.69f));
                woodland=woodland.Lerp(pine,.58f-.15f*j);
                g.Ball(p,P(r,r*.8f,r),woodland,7,4);
                if(i%3==0 || gap<.75f)continue;
                for(int l=0;l<3;l++)
                {
                    float scale=Range(.42f,1.14f);
                    var baseAt=p+P(Range(-r,r),.071f,Range(-r,r));
                    float h=r*scale*Range(.84f,1.58f);
                    var needle=woodland.Lerp(pine,Range(.13f,.64f));
                    for(int k=0;k<4;k++)
                    {
                        var root=baseAt+up*(.21f*h*k);
                        g.Pole(root,root+up*h*.59f,(.23f-.034f*k)*h,0,Tint(needle,.87f+.09f*k),6);
                    }
                }
            }
        }
        // Grauwacht, the two banks of the village.
        Citadel(g,P(-2.39f,-1.79f,-14.53f));
        for(int i=0;i<104;i++)
        {
            float x=Range(-3.9f,3.43f),z=Range(-16.2f,-10.3f);
            if(Abs(Stream(z)-x)<Span(z)+.142f)continue;
            var p=P(x,Range(-2.11f,-1.74f),z);
            float w=Range(.074f,.153f);
            Color roof=(i%4) switch {0=>new("435482"),1=>new("316774"),_=>new("ab4638")};
            roof=roof.Lerp(haze,Range(.075f,.31f));
            var wood=new Color("643f44").Lerp(haze,.186f);
            var wall=new Color("ffdfa3").Lerp(haze,Range(.06f,.34f));
            g.Box(p,P(w*1.66f,.31f,w*1.63f),wall);
            var top=p+up*(.158f+w*.65f);
            g.Tri(top+P(-w,-.72f*w,.8f*w),top+P(w,-.72f*w,.8f*w),top+front*.8f*w,wall,front);
            g.Box(p+P(0,.076f,w*.825f),P(w*1.77f,.013f,.014f),wood);
            g.Box(p+P(0,.155f,w*.825f),P(w*1.77f,.013f,.014f),wood);
            g.Box(p+P(0,.163f,w*.825f),P(.018f,.072f,.016f),wood);
            for(int dir=-1;dir<=1;dir+=2)
            {
                var beam=p+P(dir*.64f*w,-.017f,w*.82f);
                g.Box(beam,P(w*.093f,.347f,.015f),wood);
                g.Box(beam+P(-dir*.286f*w,.138f,0),P(.025f,.047f,.012f),i%3==1?sky:wood);
                g.Box(beam+P(-dir*.286f*w,.036f,0),P(.026f,.056f,.012f),wood);
                g.Box(top+P(.5f*w*dir,-.38f*w,0),P(w*1.41f,.024f,w*2.15f),Tint(roof,dir<0?1.18f:.86f),0,-dir*.66f);
            }
            g.Box(top+P(w*.46f,-w*.16f,-.26f*w),P(.026f,.126f,.045f),wood);
        }
        for(int i=0;i<2;i++)
        {
            float z=i==0?-17.6f:-12.98f;
            var p=P(Stream(z),-2.16f,z);
            var bridge=new Color("a88677");
            for(int j=-7;j<=7;j++)
            {
                g.Box(p+P(.105f*j,.09f-.003f*j*j,0),P(.109f,.06f,.274f),bridge,0,-.045f*j);
                g.Box(p+P(.105f*j,.14f-.003f*j*j,.12f),P(.109f,.043f,.034f),stone);
            }
            for(int s=-1;s<=1;s+=2)g.Box(p+P(s*.37f,-.102f,0),P(.066f,.32f,.242f),bridge);
        }
        // In the near field tree tops frame the view below eye level.
        for(int j=0;j<162;j++)
        {
            float x=Range(-4.1f,3.4f);
            float z=Range(-9.43f,-5.7f);
            float r=Range(.144f,.389f);
            var p=P(x,-2.06f+Abs(x)*.17f+.174f*Sin(x*4.4f),z);
            Color leaves=new Color("225c66").Lerp(new("79ac77"),Range(0,.88f));
            if(j%4==3)leaves=leaves.Lerp(new("de8556"),.8f);
            g.Ball(p,P(r,r*1.13f,r),leaves,6,4);
            for(int i=0;i<4;i++)g.Ball(p+P(Range(-r,r),Range(.1f,.26f),Range(-r,r)),P(.135f,.16f,.144f),
                leaves.Lerp(honey,Range(0,.57f)),6,3);
        }
        var village=g.Build(world,false);
        village.MaterialOverride=new ShaderMaterial{
            Shader=new Shader{Code=System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://Play/valley.gdshader"))}};

    }

    static float Clamp01(float x)=>Math.Clamp(x,0,1);

    static void Citadel(Geometry g,Vector3 p)
    {
        Color roof=new("636684"),wall=new("a594a4"),edge=new("dbb49e"),dusk=new("8c7e96");
        g.Ball(p-up*.57f,P(1.06f,.85f,.85f),dusk,11,6);
        for(int i=-3;i<=3;i++)
        {
            var k=p+P(i*.178f,0,i%2==0?-.098f:.12f);
            float h=i switch {0=>1.054f,-2=>.64f,1=>.704f,3=>.573f,_=>.442f};
            var q=k+up*h;
            float r=i==0?.163f:.099f;
            g.Pole(k,q,r,r,wall,8);
            for(int j=0;j<8;j++)
            {
                float phi=j*Tau/8;
                var v=P(Cos(phi),0,Sin(phi));
                g.Pole(k+v*r,q+v*r,.012f,.012f,j<3?edge:dusk,4);
                g.Box(q-up*.094f+v*r,P(.025f,.083f,.028f),j%2==0?dusk:sky);
            }
            g.Pole(q-up*.018f,q+up*.044f,1.31f*r,1.31f*r,edge,9);
            g.Pole(q+up*.044f,q+up*2.94f*r,1.325f*r,0,roof,9);
            g.Pole(q+up*(2.85f*r),q+up*(3.52f*r),.012f,.004f,edge,5);
            if(i%2==0)g.Tri(q+up*3.46f*r,q+P(.136f,3.28f*r,0),q+up*3.02f*r,new("b96568"),front);
        }
        for(int i=-9;i<=9;i++)g.Box(p+P(i*.079f,.235f+.019f*(i%2),.287f),P(.076f,.19f,.069f),edge);
    }
void Terrace()
    {
        var g=new Geometry();
        Color slate=new("80838b"),sage=new("54815e"),sand=new("d8b381");
        g.Box(P(0,-.17f,2),P(8,.238f,9.35f),slate);
        for(int i=-4;i<=4;i++)
        for(int j=-4;j<=11;j++)
        {
            var c=P(i*.935f+j%2*.47f,-.076f,j*.604f);
            g.Box(c,P(.918f,.132f,.596f),Tint(i%3==0?stone:sand,Range(.82f,1.14f)));
            for(int k=0;k<23;k++)
            {
                var t=c+P(Range(-.433f,.433f),.067f,Range(-.285f,.285f));
                float a=Range(.008f,.061f);
                g.Tri(t,t+P(a,0,.014f),t+P(-a*.22f,0,.048f),Tint(sand,Range(.51f,1.25f)),up);
            }
        }
        // A stone wind rose with enamel wedges and hand-set brass markers.
        Color lapis=new("2e6776"),pearl=new("ffdea3");
        g.Pole(P(0,-.067f,0),P(0,-.004f,0),1.82f,1.82f,new("b79571"),72);
        g.Ring(1.74f,1.817f,brass);
        g.Ring(1.661f,1.732f,pearl);
        g.Ring(1.271f,1.653f,lapis);
        g.Ring(1.243f,1.27f,honey);
        g.Ring(.78f,1.215f,stone);
        g.Ring(.718f,.772f,brass);
        Vector3 Rose(int i,float r)=>P(Sin(i*PI/32)*r,.004f,Cos(i*PI/32)*r);
        for(int i=0;i<64;i++)
        {
            g.Quad(Rose(i,1.293f),Rose(i+1,1.48f),Rose(i,1.62f),Rose(i-1,1.48f),i%4==0?honey:Tint(lapis,Range(1.2f,1.6f)),up);
            if(i%4!=0)continue;
            var a=Rose(i,.39f);
            var b=Rose(i,i%8==0?1.224f:1.034f);
            g.Tri(a,b,Rose(i-2,.748f),pearl,up);
            g.Tri(a,b,Rose(i+2,.748f),i%8==0?brass:sand,up);
        }
        for(int i=-6;i<=6;i++)
        {
            if(Abs(i)<3)continue;
            var k=P(.61f*i,0,-2.36f);
            bool end=Abs(i)==3;
            float w=end?.151f:.085f;
            void Part(float y,float height,float r,Color color)=>g.Box(k+up*y,P(r*2,height,r*2),color);
            Part(.169f,.384f,w,stone);
            Part(.06f,.135f,w*1.35f,slate);
            Part(.307f,.058f,w*1.28f,brass);
            Part(.446f,.169f,w*1.12f,stone);
            if(end)
            {
                Part(.542f,.086f,w*1.33f,slate);
                Part(.61f,.051f,w*1.18f,honey);
                g.Pole(k+up*.633f,k+up*.8f,w,0,lapis,4);
                g.Box(k+P(0,.202f,.16f),P(.128f,.128f,.019f),brass,0,.785f);
                g.Box(k+P(0,.202f,.174f),P(.084f,.084f,.019f),lapis,0,.785f);
            }
            else Part(.252f,.24f,w*1.15f,sand);
            if(Abs(i)!=6)
            {
                g.Box(k+P(Sign(i)*.308f,.413f,0),P(.632f,.133f,.25f),stone);
                g.Box(k+P(Sign(i)*.308f,.48f,0),P(.632f,.047f,.286f),sand);
            }
        }
        for(int j=0;j<263;j++)
        {
            float dir=j%3==0?1:-1;
            var tip=P(Range(1.96f,3.54f)*dir,0,Range(-2.51f,2.1f));
            float height=Range(.048f,.38f)*Min(1.2f,Abs(tip.X)-1.75f);
            var bud=tip+P(Range(-.072f,.072f),height,Range(-.12f,.12f));
            var leaf=sage.Lerp(new Color("bdc65c"),Range(0,.84f));
            g.Pole(tip,bud,.006f,.002f,leaf,4);
            for(int i=0;i<4;i++)
            {
                var a=tip.Lerp(bud,.09f*i);
                var b=a+P(Range(-.14f,.14f),Range(.06f,.192f),Range(-.15f,.15f));
                var m=(a+b)*.5f+up*.037f;
                g.Quad(a,m+P(.037f,0,0),b,m-P(.037f,0,0),Tint(leaf,Range(.54f,1.19f)),up);
            }
            if(j%2==0 || j%7==5)
            {
                var c=j%5==1?new Color("d86275"):j%3==1?new("fa9d56"):new("fff8df");
                g.Ball(bud,P(.023f,.019f,.019f),honey,6,3);
                for(int i=0;i<5;i++)
                {
                    float rot=i*Tau/5;
                    var a=P(Cos(rot),Sin(rot)*.82f,-Sin(rot)*.43f);
                    var b=P(Sin(rot),-Cos(rot),.38f);
                    g.Quad(bud,bud+a*.041f+b*.019f,bud+a*.055f,bud+a*.041f-b*.022f,c,front);
                }
            }
        }
        g.Build(world);
    }

    void Campanile()
    {
        var g=new Geometry();
        Vector3 Beam(float x,float y,float z=0)=>P(x,y,z-1.11f);
        g.Box(Beam(3.015f,1.76f),P(.402f,4.52f,.51f),oak);
        for(int i=0;i<7;i++)
        {
            var a=Beam(2.84f+.057f*i,1.8f,.255f);
            g.Box(a,P(.026f,3.41f,.017f),Tint(oak,Range(.79f,1.29f)));
        }
        for(int i=0;i<4;i++)
        {
            float y=.411f+i*1.03f;
            g.Box(Beam(3.015f,y),P(.47f,.124f,.58f),iron);
            g.Box(Beam(3.015f,y+.062f),P(.477f,.022f,.59f),brass);
            g.Box(Beam(3.015f,y-.062f),P(.477f,.022f,.59f),brass);
            for(int j=-1;j<2;j++)g.Ball(Beam(3.015f+j*.14f,y,.307f),P(.021f,.017f,.013f),honey);
        }
        g.Box(Beam(2.56f,3.32f),P(1.412f,.174f,.325f),oak,0,-.784f);
        g.Box(Beam(1.955f,3.763f),P(2.37f,.238f,.46f),oak);
        g.Box(Beam(1.958f,3.631f),P(2.222f,.046f,.307f),iron);
        g.Box(Beam(1.99f,3.78f,.24f),P(2.46f,.038f,.04f),brass);
        g.Box(Beam(.896f,3.77f),P(.154f,.342f,.586f),iron);
        for(int i=0;i<16;i++)
        {
            var k=Beam(.941f+.135f*i,3.75f,.25f);
            g.Box(k,P(.062f,.062f,.05f),honey,0,.79f);
        }
        bell.Position=Beam(1.767f,3.565f);
        world.AddChild(bell);
        g.Pole(Beam(1.61f,3.526f),Beam(1.922f,3.526f),.055f,.055f,brass);
        for(int i=0;i<4;i++)
            g.Pole(Beam(1.7f+i*.049f,3.916f,.244f),Beam(1.7f+i*.049f,3.512f,.031f),.032f,.032f,i%2==0?honey:brass);
        g.Build(world);
        g.Clear();
        Color shade=new("624442"),bronze=new("b47749"),verdigris=new("3b7372");
        void Collar(float high,float low,float top,float bottom,Color paint)=>
            g.Pole(-up*high,-up*low,top,bottom,paint,36);
        Collar(0,.185f,.046f,.042f,shade);
        Collar(.123f,.184f,.09f,.214f,bronze);
        Collar(.178f,.203f,.212f,.229f,honey);
        Collar(.202f,.322f,.23f,.27f,bronze);
        Collar(.252f,.283f,.266f,.268f,shade);
        Collar(.32f,.368f,.282f,.282f,honey);
        Collar(.367f,.611f,.267f,.312f,verdigris);
        Collar(.61f,.678f,.33f,.361f,honey);
        Collar(.671f,.771f,.354f,.429f,bronze);
        Collar(.751f,.823f,.421f,.455f,honey);
        Collar(.818f,.839f,.454f,.432f,shade);
        Collar(.839f,.973f,.035f,.043f,iron);
        g.Ball(-up*.931f,P(.073f,.072f,.073f),bronze,11,6);
        for(int i=0;i<16;i++)
        {
            float phi=Tau*i/16;
            var v=P(Cos(phi),0,Sin(phi));
            var side=v.Cross(up);
            var q=.304f*v-.49f*up;
            g.Quad(.34f*v-.611f*up,q-side*.036f,.277f*v-.368f*up,q+side*.036f,i%2==0?honey:bronze,v);
            g.Ball(.394f*v-.714f*up,P(.016f,.021f,.016f),honey,6,3);
        }
        g.Build(bell);

        // A forked pennant attached to the crossbeam. The upper seam stays
        // fixed, the fall and the two points respond differently to gusts.
        g.Clear();
        g.Pole(Beam(2.28f,2.77f,.39f),Beam(3.21f,2.77f,.39f),.032f,.032f,brass);
        g.Ball(Beam(2.29f,2.77f,.39f),P(.067f,.067f,.067f),honey);
        g.Pole(Beam(2.91f,2.77f,.43f),Beam(2.91f,2.77f,0),.052f,.052f,iron);
        g.Build(world);
        g.Clear();
        Vector3 Yarn(int x,int y)
        {
            float u=x/10f-1,v=y/54f;
            float fork=.47f*(1-Abs(u))*Mathf.SmoothStep(.84f,1,v);
            return P(u*.283f,-1.89f*v+fork,.039f*Sin(7*u-.9f*v)-.027f*Cos(13*u+1.4f*v));
        }
        Color wine=new("862c4a");
        for(int i=0;i<20;i++)
        for(int j=0;j<54;j++)
        {
            float d=Abs(i-9.5f)+Abs(j-18)*.644f;
            bool seam=i is 1 or 18 || j is 2 or 49;
            bool knot=d<7.3f && d>5.61f || d<2.8f || Abs(i-9.5f)<1.9f && j>29 && j<34;
            Color thread=knot?honey:seam?brass:j<4 || j>49?iron:wine;
            g.Quad(Yarn(i,j),Yarn(i+1,j),Yarn(i+1,j+1),Yarn(i,j+1),
                Tint(thread,.953f+.134f*Sin(.75f*i)),front);
        }
        silk.Shader=new Shader{Code="""
            shader_type spatial;
            render_mode cull_disabled;
            uniform float elapsed=0.0;
            void vertex(){
                float y=-VERTEX.y;
                float roll=elapsed*3.1-3.8*y;
                float flutter=elapsed*6.14-5.67*y+5.*VERTEX.x;
                VERTEX.x+=.053*y*(sin(roll)-.64)+.014*y*y*cos(flutter-.28);
                VERTEX.z+=.081*y*sin(roll-.5)+.034*y*cos(flutter);
                VERTEX.y+=.029*y*y*(cos(elapsed*3.-y)+.42*sin(flutter));
                NORMAL=normalize(NORMAL+vec3(.11*y*sin(flutter),.17*y*cos(roll),0.));
            }
            void fragment(){
                ALBEDO=OUTPUT_IS_SRGB?COLOR.rgb:pow(COLOR.rgb,vec3(2.2));
                ROUGHNESS=.62;
            }
            """};
        var flag=g.Build(world);
        flag.Position=Beam(2.703f,2.776f,.456f);
        flag.MaterialOverride=silk;
        flag.ExtraCullMargin=.415f;
    }
sealed class Swallow
    {
        readonly Node3D body=new();
        readonly Node3D[] wings=new Node3D[2],tips=new Node3D[2];
        readonly int index;
        public Swallow(Node3D world,int id)
        {
            index=id;
            world.AddChild(body);
            var g=new Geometry();
            var feather=new Color("404d67");
            g.Ball(Vector3.Zero,P(.39f,.128f,.127f),feather,7,4);
            g.Ball(P(-.294f,.079f,0),P(.133f,.107f,.099f),night,7,4);
            g.Pole(P(-.344f,.095f,0),P(-.56f,.063f,0),.058f,.002f,feather);
            g.Ball(P(-.088f,-.049f,.041f),P(.183f,.078f,.087f),sky,7,4);
            for(int i=-1;i<=1;i+=2)
                g.Tri(P(.155f,0,.03f*i),P(.371f,0,-.074f*i),P(.855f,.215f,.232f*i),feather,front);
            g.Build(body,false);
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                body.AddChild(wings[i]=new Node3D());
                var elbow=P(-.18f,.128f,s*.57f);
                wings[i].AddChild(tips[i]=new Node3D{Position=elbow});
                g.Clear();
                for(int face=-1;face<=1;face+=2)
                    g.Quad(P(-.214f,.014f,0),elbow,elbow+P(.284f,.018f,s*.05f),P(.233f,0,0),feather,up*face);
                g.Build(wings[i],false);
                g.Clear();
                for(int face=-1;face<=1;face+=2)
                    g.Tri(Vector3.Zero,P(.287f,.019f,s*.05f),P(.457f,-.114f,s*.651f),feather,up*face);
                g.Build(tips[i],false);
            }
            body.Scale=Vector3.One*((id%3==0?.113f:.074f)*(id>=5?.57f:1));
        }
        public void Visit(float time)
        {
            float t=time*(index>=5?.246f:.308f)+index*.052f+(index>=5?.664f:4.683f);
            float b=Cos(t),a=Sin(t);
            body.Position=P(-.167f+4.46f*b,2.09f+.23f*Sin(t*2+index*.84f)+(index>=5?.62f:0),-7.23f+3.46f*a);
            var r=Atan2(3.46f*b,4.46f*a);
            body.Rotation=P(.4f*Cos(t*2),r,.068f*Sin(t*3));
            float beat=34f*time+index*.72f;
            float flutter=Mathf.SmoothStep(-.2f,.75f,Cos(t*7.9f+index));
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                wings[i].Rotation=P(-s*(.314f+.844f*Sin(beat)*flutter),0,0);
                tips[i].Rotation=P(s*(.154f-.762f*Sin(beat-.87f)*flutter),0,0);
            }
        }
    }

    public void Visit(int tick,bool still,int peal)
    {
        float t=still?0:tick/60f;
        dawn.SetShaderParameter("elapsed",t);
        silk.SetShaderParameter("elapsed",t);
        float swing=still?0:.566f*Exp(-peal*.024f)*Sin(peal*.173f);
        bell.Rotation=P(.015f*Sin(t*2),0,.046f*Sin(t*1.35f)+swing);
        foreach(var b in flock)b.Visit(t);
        for(int i=0;i<petals.Count;i++)
        {
            var p=petals[i];
            p.Visible=!still;
            if(still)continue;
            float age=(t*(.43f+i%7*.03f)+i*17.54f)%8;
            p.Position=P(age-4,.16f+((3.47f+i*8.371f-.32f*age)%3.66f)+.13f*Sin(i+age*2.9f),-1f+(i%11)*.227f);
            p.Rotation=P(Sin(age*3.4f+i),i-1.6f*t,age*2.4f+i);
        }
    }
}
