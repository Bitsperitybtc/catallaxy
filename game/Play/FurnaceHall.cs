using Godot;
using System;
using Catallaxy.World;
using static System.MathF;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    Node3D? forge;
    readonly Node3D[] taps=new Node3D[2];
    readonly Node3D[] turbines=new Node3D[6];
    ShaderMaterial? paving;
    static readonly Color flint=new("3b3040"),soot=new("1e1e32"),basalt=new("59485a"),
        alloy=new("c9683b"),oxidised=new("258e87"),heat=new("ff7338"),bellMetal=new("bf7f38");

    void Heat(V here,int t)
    {
        if(Province.Zone(here)!=Region.Foundry)
        {
            if(forge is {Visible:true})forge.Visible=false;
            return;
        }
        if(forge==null)CastHall();
        var view=world.View?.People.Furnace;
        forge!.Visible=true;
        sun.LightColor=new("ffd2a3");sun.LightEnergy=.46f;
        sky.AmbientLightColor=new("d0c3f1");
        paving!.SetShaderParameter("time",t/60f);
        paving.SetShaderParameter("cool",view is {Required:>0}?view.Count/(float)view.Required:0);
        for(int i=0;i<2;i++)
        {
            float spin=view is {TurnedBy:>=0} && view.Valve==i?
                (t-view.Started)/(float)Math.Max(1,view.Complete-view.Started):0;
            taps[i].Rotation=P(0,spin*Tau,0);
        }
        for(int i=0;i<6;i++)turbines[i].Rotation=P(1.39f,0,(i%2==0?1:-1)*t*.0081f);
    }

    static void CageBell(Geometry g,Vector3 c,float scale,Color metal)
    {
        var up=Vector3.Up*scale;
        float[] radii=[.79f,.84f,.67f,.54f,.46f,.34f,.13f,.076f];
        float[] levels=[0,.081f,.192f,.39f,.866f,1.097f,1.19f,1.37f];
        for(int i=0;i<7;i++)
            g.Pole(c+up*levels[i],c+up*levels[i+1],scale*radii[i],scale*radii[i+1],i==0 || i==5?brass:metal,16);
        g.Pole(c+up*.22f,c+up*.26f,.679f*scale,.642f*scale,brass,16);
        g.Pole(c+up*.83f,c+up*.89f,.506f*scale,.491f*scale,brass,16);
        g.Pole(c-up*.21f,c,.05f*scale,.053f*scale,iron);
        g.Ball(c-up*.22f,Vector3.One*.165f*scale,brass);
        for(int j=0;j<8;j++)
        {
            float a=j*Tau/8;
            g.Box(c+P(Sin(a)*.507f,.561f,Cos(a)*.507f)*scale,P(.188f,.188f,.059f)*scale,brass,a,PI/4);
        }
    }

    static void GearRing(Geometry g,float radius,Color metal,int n)
    {
        g.Ring(radius*.83f,radius,metal,0,Tau,n*3);
        for(int i=0;i<n;i++)
        {
            float a=Tau*i/n;
            var d=P(Sin(a),0,Cos(a));
            var p=d*radius;
            g.Box(p,P(.127f,.165f,.198f)*radius,metal,a);
            g.Ball(p*.912f+Vector3.Up*.061f,Vector3.One*.042f*radius,brass,6,3);
            if(i%3==0)g.Pole(Vector3.Zero,p*.896f,.064f*radius,.071f*radius,metal,6);
        }
        g.Pole(Vector3.Down*.131f,Vector3.Up*.151f,radius*.224f,radius*.231f,iron,10);
        g.Pole(Vector3.Up*.134f,Vector3.Up*.206f,radius*.154f,radius*.154f,brass,8);
    }

    void CastHall()
    {
        forge=new Node3D();world.AddChild(forge);
        paving=new ShaderMaterial{Shader=ResourceLoader.Load<Shader>("res://Play/basalt.gdshader")};
        paving.SetShaderParameter("grain",ground.GetShaderParameter("grain"));
        forge.AddChild(new MeshInstance3D{Mesh=new PlaneMesh{Size=new(128,86)},MaterialOverride=paving,
            Position=P(-5,.001f,190),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        var g=new Geometry();var light=new Geometry();
        var rng=new Random(52375);
        Color BlockTone()=>Tint(basalt,.68f+.47f*rng.NextSingle());
        // Long, riveted flues with cross pipes feeding alternate valves.
        for(int i=0;i<19;i++)
        {
            float x=-38+1.67f*i;
            for(int s=-1;s<=1;s+=2)
            {
                var place=P(x,0,190+s*8.92f);
                for(int j=0;j<(s>0?1:6);j++)
                    g.Box(place+P(j%2*.25f,j*.473f+.235f,0),P(1.626f,.441f,.814f),BlockTone());
                var a=place+P(0,s>0?.27f:1.55f,-s*.596f);
                g.Pole(a,a+P(1.67f,0,0),.123f,.118f,alloy,9);
                g.Pole(a,a+P(.12f,0,0),.17f,.17f,brass,9);
                if(i%3==0)
                {
                    float top=s>0?1.06f:3.74f;
                    g.Pole(place,place+P(0,top,0),.59f,.408f,flint,9);
                    g.Pole(place+P(0,top-.24f,0),place+P(0,top,0),.476f,.521f,alloy,10);
                    light.Pole(place+P(0,top,0),place+P(0,top+.018f,0),.42f,.42f,heat,10);
                    if(s<0)
                    {
                        g.Pole(place+P(0,top,0),place+P(0,7.63f,0),.207f,.169f,iron,8);
                        g.Box(place+P(2.26f,5.87f,0),P(5.41f,.194f,.159f),iron);
                        g.Pole(place+P(1.77f,3.54f,0),place+P(1.77f,5.95f,0),.026f,.034f,brass);
                        CageBell(g,place+P(1.77f,2.77f,0),.694f,oxidised);
                    }
                }
            }
        }
        for(int i=0;i<6;i++)
        {
            float radius=i%2==0?1.81f:1.19f;
            Vector3 at=P(-36+i*5.56f,.2f+radius,179.91f);
            var wheel=new Geometry();
            GearRing(wheel,radius,i%2==0?alloy:oxidised,18);
            turbines[i]=new(){Position=at};
            forge.AddChild(turbines[i]);
            wheel.Build(turbines[i]);
            g.Pole(at-Vector3.Back*6.37f,at,.206f,.177f,flint,10);
            g.Pole(at-Vector3.Back*3.1f,at-Vector3.Back*1.6f,.87f,.88f,iron,10);
        }

        // Old passenger cage and a narrow strip of oiled boards.
        var cage=Clearing.Ground(Foundry.Cage);
        for(int j=-7;j<=7;j++)
            g.Box(cage+P(j*.34f,.047f,0),P(.316f,.097f,4.76f),Tint(wood,1+.172f*Sin(j)));
        for(int i=-1;i<=1;i+=2)
        {
            for(int j=-1;j<=1;j+=2)
            {
                var column=cage+P(i*2.3f,0,j*2.26f);
                g.Pole(column,column+P(0,j>0?1.018f:5.11f,0),.172f,.144f,iron,8);
                g.Pole(column+P(0,.1f,0),column+P(0,.34f,0),.248f,.227f,alloy);
                if(j>0)continue;
                for(int k=0;k<12;k++)
                {
                    var knot=column+P(0,5.14f+.323f*k,0);
                    g.Pole(knot,knot+P(0,.374f,0),.069f,.069f,k%2==0?iron:brass,6);
                }
            }
            g.Box(cage+P(0,.29f,i*2.31f),P(4.57f,.203f,.245f),iron);
        }
        g.Box(cage+P(0,4.95f,-2.36f),P(5.26f,.46f,.38f),flint);
        g.Box(cage+P(0,4.84f,-2.12f),P(4.79f,.069f,.075f),brass);
        g.Pole(cage+P(0,3.78f,-2.24f),cage+P(0,5.29f,-2.21f),.067f,.058f,iron);
        CageBell(g,cage+P(0,2.95f,-2.24f),.886f,bellMetal);
        CageBell(g,Clearing.Ground(Foundry.Hidden,.59f),1.32f,oxidised);
        for(int n=0;n<9;n++)
        {
            var a=P(-31+n*2.81f,0,n%2==0?196.58f:183.91f);
            for(int k=0;k<3;k++)
            {
                var p=a+P(-.71f+.671f*k,0,Sin(n*.176f+k*3.21f)*.76f);
                g.Pole(p,p+P(0,.376f,0),.493f,.461f,flint,8);
                g.Pole(p+P(0,.294f,0),p+P(0,.488f,0),.472f,.391f,alloy,8);
                light.Pole(p+P(0,.484f,0),p+P(0,.502f,0),.361f,.361f,heat,8);
                for(int j=0;j<4;j++)g.Box(p+P(j*.171f-.25f,.53f,0),P(.068f,.061f,.727f),iron);
            }
        }
        CourtOfBells(g,light);
        g.Build(forge);light.Build(forge,false);
    }
void CourtOfBells(Geometry g,Geometry light)
    {
        var c=Clearing.Ground(Foundry.Anvil);
        for(int i=0;i<64;i++)
        {
            float a=Tau*i/64;
            var d=P(Cos(a),0,Sin(a));
            if(d.X<0 && Abs(d.Z)<.58f)continue;
            var pt=c+d*15.32f;
            float yaw=PI/2-a;
            for(int j=0;j<(d.Z>.23f?1:4);j++)
                g.Box(pt+P(0,.224f+j*.52f,0),P(1.47f,.49f,1.05f),Tint(basalt,.9f+.204f*Sin(7*i+j)) ,yaw);
            g.Box(pt+P(0,.395f,0)-d*.562f,P(1.49f,.096f,.082f),bellMetal,yaw);
            if(i%4!=0)continue;
            float h=d.Z>.26f?1.26f:5.72f;
            var end=pt+Vector3.Up*h;
            g.Pole(pt,end,1.27f,.869f,flint,9);
            for(int j=1;j<=6;j++)
            {
                var place=pt+P(0,h*j/6,0);
                g.Pole(place-Vector3.Up*.085f,place+Vector3.Up*.082f,1.33f-.057f*j,1.32f-.057f*j,
                    j%3==0?alloy:basalt,9);
            }
            light.Pole(end,end+P(0,.173f,0),.82f,.812f,heat,12);
            g.Pole(end+P(0,.101f,0),end+P(0,.156f,0),.723f,.728f,iron,10);
            if(h<2)continue;
            for(int s=-1;s<=1;s+=2)
            {
                var needle=pt+P(-d.Z,0,d.X)*.51f*s-d*.841f;
                g.Pole(needle,needle+P(0,4.87f,0),.123f,.13f,bronze);
                light.Box(needle-d*.113f+P(0,2.4f,0),P(.044f,3.8f,.061f),heat,yaw);
            }
            var crown=end+d*2.176f;
            g.Pole(crown+P(0,-3.39f,0),crown+P(0,5.25f,0),.102f,.086f,alloy,8);
            CageBell(g,crown-P(0,2.19f,0),1.52f,i%8==0?bellMetal:oxidised);
            g.Pole(pt+d*3.94f,pt+d*3.94f+P(0,10.71f,0),1.317f,1.25f,soot,11);
        }
        var anvil=Clearing.Ground(Foundry.Threshold);
        g.Box(anvil+P(0,.24f,0),P(1.32f,.48f,.952f),flint);
        g.Box(anvil+P(0,.66f,0),P(.87f,.49f,.685f),bronze);
        g.Box(anvil+P(0,.93f,0),P(1.65f,.28f,.811f),iron);
        g.Pole(anvil+P(.68f,.958f,0),anvil+P(1.34f,1.021f,0),.207f,.041f,alloy);
        light.Box(anvil+P(0,1.081f,0),P(.571f,.047f,.25f),new("ffdc6b"));
        for(int i=0;i<2;i++)
        {
            var a=Clearing.Ground(Foundry.Valve(i));
            var color=i==0?new Color("fc843d"):new Color("33ddbe");
            Vector3 d=P(i==0?0:1,0,i==0?-1:0);
            g.Pole(a,a+P(0,.67f,0),.66f,.436f,flint,12);
            for(int j=0;j<3;j++)
            {
                var p=a+P(0,.157f+j*.206f,0);
                float r=.776f-.123f*j;
                g.Pole(p,p+P(0,.104f,0),r,r,j%2==0?bronze:brass,12);
            }
            g.Pole(a+P(0,.58f,0),a+P(0,1.38f,0),.19f,.128f,brass);
            var wheel=new Geometry();
            GearRing(wheel,1.039f,color,12);
            wheel.Ball(P(0,.18f,0),P(.232f,.131f,.232f),color);
            taps[i]=new(){Position=a+P(0,1.174f,0)};
            forge!.AddChild(taps[i]);
            wheel.Build(taps[i],false);
            for(int j=0;j<7;j++)
            {
                var port=a+d*(.69f+1.32f*j);
                g.Pole(port,port+d*1.35f,.159f,.159f,bronze,10);
                g.Pole(port,port+d*.174f,.217f,.211f,iron,10);
                light.Pole(port+Vector3.Up*.144f,port+d*1.31f+Vector3.Up*.144f,.029f,.029f,color,6);
            }
        }
        for(int i=0;i<19;i++)
        {
            var at=c+P(Cos(Tau*i/19)*2.21f,.052f,Sin(Tau*i/19)*2.21f);
            g.Box(at,P(.222f,.098f,.414f),alloy,-Tau*i/19);
        }
    }
}
