#nullable enable
using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    ShaderMaterial? cataract;
    void WaterNotes(V player,int tick)
    {
        if(player.Y> -42 || player.X>69)return;
        if(cataract==null)
        {
            cataract=new ShaderMaterial{Shader=ResourceLoader.Load<Shader>("res://Play/font.gdshader")};
            cataract.SetShaderParameter("wash",grainTexture);
            cataract.SetShaderParameter("slope",1/Tan(Clearing.Pitch));
            var rocks=new Geometry();var doors=new Geometry();var spume=new Geometry();
            var random=new Random(77456);
            float R(float a,float b)=>a+(b-a)*random.NextSingle();
            void Fix(Geometry g,V origin)
            {
                var m=g.Build(world,false);m.MaterialOverride=cataract;
                m.Position=Clearing.Ground(origin);
                m.ExtraCullMargin=5;
            }
            // A band bends through the air before it touches the next ledge.
            // Every filament has its own trajectory, speed and broken tail.
            void Pour(Geometry g,Vector3 start,Vector3 landing,float width,float radius,int steps,
                float drift,float warp,float seed)
            {
                for(int i=0;i<steps;i++)
                {
                    float f=2*(i+.5f)/steps-1;
                    float a=R(-.12f,.09f)*width;
                    float e=R(-.22f,.19f)*width;
                    float startX=start.X+width*f;
                    float endX=landing.X+radius*f;
                    float s=R(.021f,.957f);
                    var phase=new Color(s,seed,Abs(f),.031f);
                    Vector3 Strip(float t,int side)
                    {
                        float arc=Sin(PI*t);
                        float rip=Sin(12*t+9*s)*.029f*t*width;
                        float dx=((1-t)*width+t*radius)/steps;
                        return P(startX+(endX-startX)*t+side*dx*1.173f+arc*drift+rip,
                            start.Y+(landing.Y-start.Y)*t*t+arc*warp,
                            start.Z+(landing.Z-start.Z)*t+a*(1-t)+e*t+.174f*arc);
                    }
                    for(int j=0;j<16;j++)g.Quad(Strip(j/16f,-1),Strip(j/16f,1),
                        Strip((j+1f)/16,1),Strip((j+1f)/16,-1),phase,Vector3.Back);
                }
                for(int n=0;n<steps*5;n++)
                {
                    float f=R(-1.07f,1.076f);
                    float size=R(.071f,.361f)*Min(1,radius*1.776f);
                    var q=landing+P(f*radius,R(.021f,.091f),R(-.17f,.27f));
                    var tint=new Color(R(0,1),seed,0,.128f);
                    g.Ball(q,P(size*1.529f,size*.746f,size*1.163f),tint,7,4);
                    float dot=R(.019f,.062f)*Min(1,radius*4);
                    q+=P(R(-.332f,.32f),-.021f,R(-.172f,.534f));
                    g.Ball(q,P(dot,dot*1.389f,dot),new Color(R(0,1),R(.25f,.963f),f*.42f+.5f,.213f),5,3);
                }
            }
            Pour(rocks,P(.211f,6.052f,-2.712f),P(.631f,.026f,.769f),1.481f,1.457f,23,-.047f,.32f,.11f);
            Pour(rocks,P(-1.231f,4.478f,-1.642f),P(-1.201f,1.546f,-.864f),.589f,.696f,13,.09f,.11f,.15f);
            Pour(rocks,P(-1.18f,1.648f,-1.39f),P(-1.383f,.033f,.619f),1.278f,1.606f,17,-.172f,.069f,.15f);
            Pour(rocks,P(2.211f,4.64f,-2.46f),P(2.278f,2.411f,-1.016f),.418f,.74f,9,.08f,.116f,.11f);
            Pour(rocks,P(2.213f,2.422f,-1.017f),P(2.329f,.05f,.773f),.631f,1.047f,12,.006f,.128f,.15f);
            Pour(rocks,P(-4.469f,2.685f,-1.86f),P(-4.573f,.015f,.476f),.221f,.329f,5,.021f,.136f,.09f);
            Fix(rocks,Bellvale.Cascade);

            // Spray drifts east and catches just a hint of a spectrum.
            for(int j=0;j<12;j++)
            {
                Vector3 p=P(R(-3.576f,3.193f),R(.192f,.931f),R(1.09f,1.982f));
                var w=P(2.288f,0,0);var h=P(0,.757f,-.576f);
                spume.Quad(p-w-h,p+w-h,p+w+h,p-w+h,new Color(.079f*j,p.X*.117f+.5f,p.Y*.811f,.31f),Vector3.Back);
            }
            Fix(spume,Bellvale.Cascade);
            for(int s=-1;s<2;s+=2)
            {
                float x=s*4.157f;
                Pour(doors,P(x,3.203f,3.287f),P(x,.061f,4.676f),.117f,.384f,7,0,.038f,.88f);
                // Discrete drops rise before the cast from the fish flips.
                for(int i=0;i<11;i++)
                {
                    var q=P(x+R(-.638f,.681f),.11f,4.892f+R(-.076f,.34f));
                    float size=R(.032f,.081f);
                    doors.Ball(q,P(size,1.471f*size,size),new Color(R(0,1),R(.034f,.97f),.47f,.421f),5,3);
                }
            }
            // A sheet inside the recess. The inside of the stone arch remains solid.
            doors.Quad(P(-1.77f,.078f,-.309f),P(1.77f,.078f,-.309f),
                P(1.77f,2.081f,-.309f),P(-1.77f,2.081f,-.309f),new Color(0,0,0,.538f),Vector3.Back);
            for(int k=0;k<20;k++)
            {
                Vector3 Pt(float i)=>P(1.764f*Cos(PI*i/20),2.081f+1.764f*Sin(PI*i/20),-.309f);
                doors.Tri(Pt(k),Pt(k+1),P(0,2.081f,-.309f),new Color(0,0,0,.538f),Vector3.Back);
            }
            Fix(doors,Bellvale.Lintel);
        }
        cataract.SetShaderParameter("clock",tick/60f);
        cataract.SetShaderParameter("night",Max(evening,stars));
        cataract.SetShaderParameter("player",new Vector2(player.X,player.Y));
        cataract.SetShaderParameter("quiet",world.Config.Reduced);
    }
}
