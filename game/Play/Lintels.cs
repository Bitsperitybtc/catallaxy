using Godot;
using System;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;

internal sealed partial class Joinery
{
    void Foundation(float w,float d,float h)
    {
        Box(0,h*.5f,0,w*2,h,d*2,cream);
        Box(0,.274f,0,2*w+.104f,.57f,2*d+.108f,ash);
        foreach(int s in new[]{-1,1})
        {
            for(int j=0;j<3;j++)
            {
                const float level=.179f;
                void Course(int count,float half,float away,bool front)
                {
                    float step=(half*2+.171f)/count;
                    float a=-half-.085f;
                    for(int i=0;i<count+(j&1);i++)
                    {
                        float b=i==count+(j&1)-1?half+.085f:Min(half+.085f,a+step*(i==0 && j%2==1?.5f:R(.89f,1.08f)));
                        float length=b-a-.016f,m=(a+b)*.5f;
                        if(length>.025f)
                        {
                            float thickness=R(.142f,.19f);
                            var tone=Tint(j==2?lintel:brick,R(.81f,1.11f));
                            if(front)Box(m,j*level+.088f,s*away,length,level-.015f,thickness,tone);
                            else Box(s*away,j*level+.088f,m,thickness,level-.015f,length,tone);
                        }
                        a=b;
                    }
                }
                Course(9,w,d,true);Course(7,d,w,false);
            }
            Box(0,.562f,s*d,2*w+.13f,.106f,.182f,walnut);
            Box(s*w,.562f,0,.178f,.11f,2*d+.16f,walnut);
            Box(s*w,h-.127f,0,.164f,.183f,2*d+.23f,walnut);
            Box(0,h-.096f,s*d,2*w+.28f,.22f,.196f,walnut);
            Box(0,h-.174f,s*(d+.099f),w*2+.14f,.041f,.054f,oak);
            foreach(int v in new[]{-1,1})
            {
                Box(v*w,h*.5f+.18f,s*d,.194f,h-.27f,.207f,shaft);
                Box(v*w,.534f,s*d,.279f,.226f,.251f,ash);
                Box(v*w,h-.297f,s*d,.221f,.12f,.235f,brass);
                Box(v*w,h-.43f,s*d,.218f,.047f,.226f,oak);
                Box(v*w,1.37f,s*d+.108f,.036f,1.36f,.023f,oak);
            }
            // Cross bracing and paired side lights remain visible from a bend in the road.
            foreach(float a in new[]{-1.08f,0,1.08f})
            {
                var old=P(s*(w+.025f),.61f,a-.41f);
                Beam(old,P(s*(w+.026f),h-.15f,a+.43f),.08f,cedar);
                Beam(P(s*(w+.029f),.61f,a+.41f),P(s*(w+.029f),h-.15f,a-.45f),.068f,shaft);
                Box(s*w,1.48f,a,.149f,1.128f,.744f,umber);
                Box(s*(w+.097f),1.48f,a,.076f,.876f,.563f,honey);
                Box(s*(w+.148f),1.47f,a,.061f,.951f,.06f,walnut);
                Box(s*(w+.148f),1.556f,a,.058f,.073f,.681f,walnut);
                Box(s*(w+.146f),1,a,.28f,.113f,.849f,oak);
            }
        }
        // The underside of the overhanging storey stays dark.
        Box(0,h-.02f,0,2*w+.64f,.092f,d*2+.4f,umber);
        for(int i=-3;i<=3;i++)
        {
            float v=i*d*.306f;
            Box(0,h-.139f,v,2*w+.81f,.157f,.129f,walnut);
            foreach(int s in new[]{-1,1})
                Box(s*(w+.401f),h-.128f,v,.024f,.113f,.099f,oak);
        }
    }

    // Arch centre is at the springing line. The narrow bevel is real
    // geometry so a side light can travel over it during the evening song.
    void Arch(Vector3 p,float r,float band,Color c,int pieces=12)
    {
        Vector3 Unit(int i)=>P(Cos(PI*i/pieces),Sin(PI*i/pieces),0);
        const float thickness=.044f;
        for(int j=0;j<pieces;j++)
        {
            var a=Unit(j);var b=Unit(j+1);
            var face=Tint(c,.974f+.076f*Sin(j*18.49f));
            var far=Vector3.Back*thickness;
            g.Quad(p+a*r,p+a*(r+band),p+b*(r+band),p+b*r,face,Vector3.Back);
            g.Quad(p+a*r,p+b*r,p+b*r-far,p+a*r-far,Tint(c,.6f),-(a+b));
            g.Quad(p+a*(r+band),p+b*(r+band),p+b*(r+band)-far,p+a*(r+band)-far,face,a+b);
        }
    }
    void Lunette(Vector3 p,float r,Color glass,int bars=5)
    {
        Vector3 point(int i)=>p+P(Cos(PI*i/12),Sin(PI*i/12),0)*r;
        for(int i=0;i<12;i++)
            g.Tri(p,point(i),point(i+1),Tint(glass,.939f+.082f*Sin(i*3)),Vector3.Back);
        Vector3 nail=p+P(0,0,.023f);
        for(int i=0;i<=bars;i++)Line(nail,nail+P(Cos(PI*i/bars),Sin(PI*i/bars),0)*r,.014f,walnut,4);
        Nail(nail,.056f);
    }

    void Door(float x,float z,float width=1.09f,bool grand=false)
    {
        float r=.5f*width,h=grand?1.67f:1.55f;
        float a=z+.034f;
        var post=grand?Paint("bd956c",.52f):walnut;
        Box(x,.848f,a,width+.21f,1.57f,.172f,umber);
        Box(x,.877f,a+.081f,width+.02f,1.354f,.073f,black);
        float step=width/8;
        for(int i=0;i<8;i++)
        {
            float u=x+(i-3.5f)*step;
            Color color=i%4==0?Tint(cedar,.94f):Tint(cedar,R(.77f,.97f));
            Box(u,.886f,a+.132f,step-.009f,1.354f,.105f,color);
            Box(u-step*.421f,.871f,a+.189f,.011f,1.315f,.017f,Tint(oak,.94f));
        }
        foreach(int s in new[]{-1,1})
        {
            float dx=x+s*(r+.069f);
            Box(dx,h*.5f+.067f,a+.077f,.148f,h-.11f,.224f,post);
            Box(dx,.305f,a+.096f,.238f,.375f,.317f,brick);
            foreach(float y in new[]{.506f,h-.052f})
            {
                Box(dx,y,a+.094f,.211f,.074f,.297f,oak);
                Box(dx,y+.039f,a+.092f,.191f,.036f,.274f,brass);
            }
            foreach(float y in new[]{.542f,1.331f})
            {
                Box(x+s*r*.69f,y,a+.195f,r*.61f,.053f,.042f,umber);
                Nail(P(x+s*r*.415f,y,a+.215f),.038f);
                Nail(P(x+s*r*.884f,y,a+.215f),.023f);
            }
        }
        var spring=P(x,h,a+.183f);
        Box(x,h-.026f,a+.17f,width+.018f,.108f,.098f,walnut);
        Lunette(spring,r,honey,7);
        Arch(spring+Vector3.Back*.038f,r,.152f,post,13);
        Arch(spring+Vector3.Back*.049f,r-.032f,.037f,brass,13);
        Arch(spring+Vector3.Back*.028f,r+.14f,.032f,oak,13);
        Box(x,h+r+.069f,a+.212f,.152f,.149f,.157f,brass,.7854f);
        Box(x,.843f,a+.193f,.048f,1.341f,.042f,walnut);
        foreach(float side in new[]{-.136f,.136f})
        {
            Box(x+side,.92f,a+.239f,.137f,.137f,.074f,brass,.7854f);
            g.Ball(P(x+side,.933f,a+.272f),P(.044f,.054f,.062f),straw,7,4);
        }
        for(int i=0;i<3;i++)
        {
            var c=Tint(lintel,1.14f-i*.068f);
            float reach=(width+1.013f-i*.217f);
            Box(x,.047f+i*.093f,z+.454f-i*.11f,reach,.104f,.72f,c);
            Box(x,.072f+i*.093f,z+.824f-i*.11f,reach*.986f,.035f,.04f,cream);
        }
    }

    void Window(Vector3 center,float w,float h,bool arch=true,bool planter=true)
    {
        var p=center;
        float x=p.X,y=p.Y,z=p.Z;
        float r=w*.5f;
        Box(x,y,z,w+.162f,h+.17f,.146f,walnut);
        Box(x,y,z+.092f,w+.084f,h+.061f,.061f,black);
        int nx=w>1?3:2;
        for(int i=0;i<nx;i++)
        {
            for(int j=0;j<3;j++)
            {
                float dx=x-r+(i+.5f)*w/nx;
                float dy=y+h*(j-1)/3;
                Box(dx,dy,z+.117f,w/nx-.038f,h*.333f-.041f,.039f,j==2?lamp:honey);
                Box(dx,dy+.09f*h,z+.144f,w/nx-.058f,.017f,.012f,straw);
            }
        }
        foreach(int s in new[]{-1,1})
        {
            Box(x+s*(r+.076f),y,z+.135f,.082f,h+.143f,.111f,shaft);
            Box(x+s*(r+.057f),y,z+.197f,.024f,h+.044f,.031f,oak);
        }
        if(arch)
        {
            var spring=P(x,y+h*.51f,z+.134f);
            Lunette(spring,r,lamp);
            Arch(spring+Vector3.Back*.047f,r,.111f,walnut,9);
            Arch(spring+Vector3.Back*.06f,r+.016f,.021f,oak,9);
        }
        else
        {
            Box(x,y+h*.5f+.057f,z+.075f,w+.294f,.133f,.34f,shaft);
            Box(x,y+h*.5f+.108f,z+.084f,w+.351f,.06f,.39f,oak);
        }
        Box(x,y-h*.51f-.056f,z+.116f,w+.342f,.124f,.368f,oak);
        if(planter)WindowBox(P(x,y-.5f*h-.031f,z+.237f),w+.21f);
    }
    void RoseLight(Vector3 p,float radius)
    {
        var face=Paint("fce2a4",.24f);
        Vector3 V(float angle,float r)=>p+P(Cos(angle),Sin(angle),0)*radius*r;
        for(int i=0;i<24;i++)
        {
            float a=Tau*i/24,b=a+Tau/24;
            g.Tri(p,V(a,1),V(b,1),face,Vector3.Back);
            g.Quad(V(a,.898f),V(a,1.16f),V(b,1.16f),V(b,.898f),walnut,Vector3.Back);
            var bevel=new Vector3(0,0,.009f);
            g.Quad(V(a,.91f)+bevel,V(a,.982f)+bevel,V(b,.982f)+bevel,V(b,.91f)+bevel,brass,Vector3.Back);
            if(i%2==0)
            {
                var top=Vector3.Back*.024f;
                Line(V(a,.68f)+top,V(a,.899f)+top,.0176f,walnut,4);
                if(i%6==0)Nail(V(a,1.076f)+top,.043f);
            }
        }
        // Both hands turn about the clock face, driven by the realm tick.
        var hand=p+P(0,0,.061f);
        Line(hand-P(0,.061f,0),hand+P(0,.448f,0),.025f,Mark(black,.956f));
        Line(hand-P(0,.056f,0),hand+P(0,.303f,0),.038f,Mark(walnut,.979f));
        Nail(p+P(0,0,.087f),.068f);
    }
}
