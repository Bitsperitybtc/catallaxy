using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    readonly ShaderMaterial undercurrent=new();
    void Ravines()
    {
        undercurrent.Shader=ResourceLoader.Load<Shader>("res://Play/whitewater.gdshader");
        undercurrent.SetShaderParameter("grain",ground.GetShaderParameter("grain"));
        Canyon(129,3.05f,-91,100);
        Canyon(804,4.25f,Province.NorthernDrop(804)+.68f,99);
    }

    void Spring(Geometry g,float x,float z,float bed)
    {
        // The narrow end behind the first ridge is the mouth of a spring.
        // Set the rock backing behind the water all the way down to the pool.
        var baseAt=P(x,0,z);
        var r=new Random(1843);
        float R(float lo,float hi)=>lo+(hi-lo)*r.NextSingle();
        Color cave=new("28384a");
        g.Quad(baseAt+P(-4.26f,-.21f,.09f),baseAt+P(4.26f,-.21f,.09f),
            baseAt+P(4.26f,bed,.09f),baseAt+P(-4.26f,bed,.09f),cave,Vector3.Back);
        // Recessed vault. No back face projects above the sloping skyline.
        for(int i=-4;i<=4;i++)
        {
            var roof=baseAt+P(i*.463f,.216f+.17f*Cos(.871f*i),.635f+.085f*Sin(i));
            g.Ball(roof,P(.71f,.64f,.77f),Tint(granite,R(.77f,1.14f)),7,4);
            g.Ball(roof+P(0,.419f,.104f),P(.76f,.344f,.716f),new("c8dde3"),6,4);
            if(i%2!=0)g.Pole(roof+P(0,-.091f,.538f),roof-P(0,.88f,-.693f),.069f,.006f,feldspar);
        }
        for(int i=-10;i<=10;i++)
        {
            float dx=i*.458f;
            float lip=Abs(dx)<1.17f?.053f:R(.41f,1.152f);
            var p=baseAt+P(dx,-.327f,lip);
            var fresh=Tint(granite,R(.73f,1.12f));
            g.Pole(p+P(.21f,bed,.14f),p,.612f,R(.27f,.512f),fresh,5);
            g.Ball(p+P(0,-.045f,.021f),P(.52f,R(.34f,.78f),.614f),fresh,7,5);
            if(i%3==0)g.Ball(p+P(.067f,.345f,0),P(.74f,.175f,.59f),new("c6d9e3"),6,4);
            if(Abs(i)<=2)continue;
            for(int j=0;j<4;j++)
            {
                var outcrop=p+P(R(-.18f,.18f),-.277f-j*1.41f,R(.27f,1.29f));
                g.Ball(outcrop,P(.66f,.833f,.868f),Tint(fresh,R(.59f,.93f)),6,4);
                if(j==0 || i%3==1)
                {
                    var ice=outcrop+P(0,.063f,.754f);
                    g.Pole(ice,ice-P(.044f,R(.413f,1.66f),-.014f),.109f,.017f,feldspar,5);
                }
            }
        }
        var fall=new Geometry();
        for(int i=-6;i<=6;i++)
        {
            float dx=i*.171f;
            float side=R(-.094f,.094f);
            float run=R(1.13f,1.67f);
            Vector3 Stream(int n,float w)
            {
                float t=n/10f;
                return baseAt+P(dx*(1+t*.203f)+w,.028f+(bed-.133f)*t*t,.38f+side+run*t);
            }
            for(int j=0;j<10;j++)
                fall.Quad(Stream(j,-.113f),Stream(j,.113f),Stream(j+1,.113f),Stream(j+1,-.113f),Colors.White,Vector3.Back);
        }
        for(int i=0;i<60;i++)
        {
            float s=R(.098f,.391f);
            var splash=baseAt+P(R(-1.36f,1.36f),bed-.063f,1.93f+R(-.26f,.464f));
            fall.Ball(splash,P(s,.75f*s,1.24f*s),Colors.White,6,3);
        }
        var cascade=fall.Build(world,false);
        cascade.MaterialOverride=undercurrent;
        undercurrent.SetShaderParameter("spring",new Vector2(x,z+1.79f));
    }

    static void WillowSpurs(Geometry g,float x,float width)
    {
        var r=new Random(749936);
        float R(float a,float b)=>a+(b-a)*r.NextSingle();
        Color trunk=new("765037"),rim=new("b58c51"),bramble=new("435838"),patina=new("849a42");
        for(int s=-1;s<2;s+=2)
        for(float z=-68+R(0,4);z<69;z+=R(1.1f,3.44f))
        {
            if(Abs(z+7)<2.441f || Abs(z+20)<2.48f || Abs(z-31.4f)<2.4f || Abs(z-Province.Trail(x))<3.41f)continue;
            var at=P(x+s*width,0,z);
            float reach=R(.33f,1.02f);
            var toward=P(-s,0,0);
            for(int j=0;j<4;j++)
            {
                float f=R(.18f,.61f);
                var p=at+toward*(reach+R(-.26f,.13f))+P(0,-f*.21f-.077f-j*.385f,R(-.421f,.417f));
                g.Ball(p,P(f,.746f*f,f*1.41f),Tint(new("554947"),R(.759f,1.247f)),6,4);
                if(j==0 || R(0,1)<.20f)
                    g.Ball(p+Vector3.Up*f*.49f,P(f,.329f*f,f*1.41f),Tint(patina,R(.427f,.863f)),7,3);
            }
            float w=R(.043f,.173f),drop=R(1.87f,4.54f),swing=R(-1.368f,1.071f);
            var joint=at-toward*.473f-P(0,.041f,0);
            for(int j=1;j<=9;j++)
            {
                float f=j/9f;
                float arch=Sin(f*PI);
                float y=.146f+.111f*Sin(12*f)-drop*f*f;
                var p=at+toward*(reach*1.2f*Sin(f*2.7f)+1.147f*f)+P(0,y,swing*arch+f*.23f);
                g.Pole(joint,p,w*(1.12f-f),w*(1-f)+.011f,Tint(trunk,1.2f-.6f*f),7);
                g.Pole(joint+toward*.691f*w*(1-f),p+toward*.816f*w*(1-f),.021f,.017f,Tint(rim,.931f-.57f*f),5);
                if(j<7)
                {
                    var fork=p+toward*R(.12f,.419f)+P(0,-R(.103f,.78f),R(-.279f,.611f));
                    g.Pole(p,fork,w*.384f,.008f,bramble,5);
                    for(int i=0;i<5;i++)
                    {
                        float a=i*2.7f;
                        var petiole=p.Lerp(fork,i*.191f);
                        var b=petiole+P(Cos(a),R(-1.23f,.27f),Sin(a))*R(.236f,.343f);
                        var d=P(-Sin(a),.24f,Cos(a))*.107f;
                        var k=petiole.Lerp(b,.415f);
                        g.Quad(petiole,k-d,b,k+d,Tint(patina,R(.49f,1.23f)),Vector3.Up);
                    }
                }
                joint=p;
            }
        }
    }

    void Canyon(float x,float width,float start,float end)
    {
        // Shelf faces are real geometry. The play surface stops at the
        // surveyed lip. Below it a narrow river is seen between strata.
        bool ice=x>500;
        float bed=ice?-6.34f:-9.074f;
        world.AddChild(new MeshInstance3D{
            Mesh=new PlaneMesh{Size=new Vector2(2*width+2,end-start+2)},
            Position=P(x,bed,(end+start)*.5f),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,MaterialOverride=undercurrent});
        var r=new Random(399123+(int)x);
        var g=new Geometry();
        float R(float a,float b)=>a+(b-a)*r.NextSingle();
        Color haze=new("39516a"),slate=ice?new("625d72"):new("655353");
        Color top=ice?new("a4becb"):new("6a7b49");
        if(ice)Spring(g,x,start,bed);
        else WillowSpurs(g,x,width);
        int count=(int)Ceiling((end-start)/.64f);
        foreach(int side in new[]{-1,1})
        {
            Vector3 inward=P(-side,0,0);
            Vector3[] column=new Vector3[12];
            Vector3[] edge=new Vector3[12];
            for(int i=0;i<=count;i++)
            {
                float z=start+i*.64f;
                float crack=R(-.12f,.15f);
                float ripple=R(-.48f,.42f);
                float slope=width*(.42f+.044f*Sin(1.47f*z)+.045f*Sin(z*.47f));
                float shoulder=R(.28f,.61f);
                if(!ice)
                {
                    float breakaway=Sin(.47f*z+side*.96f)*.281f+.219f*Cos(.73f*z+.721f*side);
                    shoulder=Max(.12f,shoulder+.143f+breakaway);
                    slope+=breakaway*.65f;
                }
                for(int j=0;j<12;j++)
                {
                    float depth=j switch {0=>-.003f,1=>0,2=>-.143f,11=>bed-.17f,_=>bed*(j-2.42f)/8.67f};
                    float protrusion=j switch {
                        0=>-.086f,1=>shoulder,2=>shoulder-.083f,
                        _=>slope*((j+1)/12f)+crack+R(-.143f,.2f)+.186f*Sin(1.7f*j+z*.073f)};
                    column[j]=P(x+side*(width-protrusion),depth+(j<3?0:R(-.19f,.17f)),z+(j==0?0:crack));
                    if(i==0 || j==0)continue;
                    float shade=j<3?.15f:Mathf.SmoothStep(0,11,j)*.92f;
                    var tint=Tint((j==1?top:slate.Lerp(haze,shade)),.772f+R(-.049f,.17f)+.255f*ripple);
                    if(j%3==0)tint=Tint(tint,.727f);
                    var normal=j==1?Vector3.Up:inward;
                    g.Quad(edge[j-1],edge[j],column[j],column[j-1],tint,normal);
                }
                (edge,column)=(column,edge);
                if(i%3==1)
                {
                    // Broken seams, catching a little light at the top.
                    int j=r.Next(1,9);
                    var tip=edge[j]+inward*.112f-(j==1?Vector3.Up*.248f:Vector3.Zero);
                    float w=R(.112f,.49f);
                    g.Ball(tip,P(w,w*.49f,w*1.437f),Tint(slate.Lerp(haze,j/11f),R(.81f,1.16f)),5,3);
                    if(ice && j==1 && i%5==1)
                        for(int k=0;k<4;k++)
                        {
                            var drop=tip+P(0,-.076f,k*.113f-.183f)+inward*w;
                            g.Pole(drop,drop-P(0,R(.2f,1.016f),0),.077f,.004f,feldspar,5);
                        }
                }
                if(i%7==0)
                {
                    var small=P(x+side*R(0,width*.41f),bed-.063f,z);
                    g.Ball(small,P(R(.09f,.318f),R(.061f,.26f),R(.15f,.457f)),Tint(haze,.66f),6,4);
                }
            }
        }
        g.Build(world).MaterialOverride=engraved;
    }
}
