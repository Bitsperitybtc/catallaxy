using Godot;
using System;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    void TimberSpan(V center,float length,float width,House maker)
    {
        var carpentry=new Joinery(maker);
        var span=carpentry.Crossing(world,length,width);
        var woodwork=Dress(span,center,false,.855f);
        woodwork.SetShaderParameter("curb",.242f);
        faces.Add(new(woodwork,center,.661f));
    }
}

internal sealed partial class Joinery
{
    // Length and width describe the existing walkable deck. The arch is
    // in the handrails. Feet, animal tracks and skill marks share a plane.
    internal MeshInstance3D Crossing(Node3D owner,float length,float width)
    {
        float half=length*.5f,edge=width*.5f;
        int n=(int)Round(length/.285f);
        float pitch=length/n;
        bool town=kind is House.Mill or House.Herbalist;
        var cedarBoard=Paint("bd885d",.685f);
        var cherry=Paint("853f31",.678f);
        var rail=kind switch{House.Guild=>slate,House.Herbalist=>Paint("37675d",.655f),
            House.Lodge=>shaft,_=>cherry};
        var nail=Paint("59423d",.49f);
        Box(0,.019f,0,length,.047f,width-.06f,umber);
        for(int i=0;i<n;i++)
        {
            float x=pitch*(i+.5f)-half;
            float y=R(.075f,.096f);
            float plank=pitch-R(.012f,.026f);
            float lengthZ=width+R(.035f,.09f);
            float margin=plank*.5f;
            float skew=R(-.0022f,.0022f);
            var col=Tint(cedarBoard,R(.833f,1.047f));
            Box(x,y-.051f,0,plank,.097f,lengthZ,col,0,skew);
            Box(x-margin+.019f,y-.002f,0,.026f,.009f,lengthZ,Tint(col,1.23f));
            Box(x+margin-.01f,y-.003f,0,.016f,.011f,lengthZ,Tint(col,.712f));
            foreach(int s in new[]{-1,1})
            {
                float start=s*(edge-.391f);
                var p=P(x,y+.008f,start);
                Band(p,.042f,.011f,nail,6);
                Band(p+P(0,.012f,0),.022f,.009f,brass,5);
                // Split ends and a trail of soft, uneven sunlight.
                var head=P(x+R(-.071f,.054f),y+.008f,edge*s);
                g.Tri(head,head+P(R(.009f,.023f),0,0),head+P(R(-.045f,.055f),0,-s*R(.31f,.93f)),
                    Tint(col,.61f),Vector3.Up);
                for(int j=0;j<2;j++)
                {
                    float d=R(.067f,edge-.154f);
                    Box(x+R(-.106f,.106f),y+.009f,s*d,.013f,.004f,R(.167f,.678f),Tint(col,j==0?1.26f:.82f));
                }
                Box(x,y+.003f,(edge-.136f)*s,plank,.014f,.267f,Tint(col,.61f));
            }
        }
        foreach(int sign in new[]{-1,1})
        {
            float z=sign*(edge-.032f);
            // Mortised bottom girder with the raised cedar rim.
            Box(0,.066f,z,length+.036f,.128f,.194f,umber);
            Box(0,.137f,z,length+.057f,.055f,.238f,cedar);
            Box(0,.171f,z,length+.023f,.019f,.188f,pine);
            Box(0,.096f,z+sign*.121f,length+.143f,.084f,.067f,rail);
            Box(0,.178f,z+sign*.132f,length+.028f,.026f,.035f,brass);
            float Rise(float x)=>.642f+.314f*(1-x*x/(half*half));
            Vector3 Rails(float x,float y=0,float offset=0)=>P(x,Rise(x)+y,z+sign*offset);
            int steps=(int)Ceiling(length/.452f);
            for(int i=0;i<steps;i++)
            {
                float a=i*length/steps-half,b=(i+1)*length/steps-half;
                Beam(Rails(a),Rails(b),.164f,rail);
                Beam(Rails(a,.078f),Rails(b,.078f),.087f,Tint(rail,1.317f));
                Beam(Rails(a,.052f,.084f),Rails(b,.052f,.084f),.024f,pine);
                Beam(Rails(a,-.087f),Rails(b,-.087f),.067f,umber);
                Beam(Rails(a,-.339f),Rails(b,-.339f),.062f,walnut);
                Beam(Rails(a,-.323f,.026f),Rails(b,-.323f,.026f),.026f,oak);
            }
            int bays=kind==House.Herbalist?3:kind==House.Guild?6:4;
            for(int i=0;i<=bays;i++)
            {
                float x=(i/(float)bays-.5f)*length;
                float h=Rise(x);
                var top=Rails(x);
                var baseP=P(x,0,z);
                if(i==0 || i==bays)
                {
                    int s=i==0?-1:1;
                    Abutment(baseP,s,sign,rail,kind==House.Guild);
                }
                else
                {
                    Box(x,h*.5f,z,.166f,h+.127f,.174f,walnut);
                    Box(x,h*.42f,z+.097f,.101f,h*.65f,.036f,rail);
                    Box(x,.142f,z,.255f,.273f,.261f,ash);
                    Box(x,.284f,z,.281f,.068f,.285f,brass);
                    g.Box(top,P(.193f,.323f,.195f),rail);
                    g.Box(top+P(0,.131f,0),P(.236f,.074f,.214f),brass);
                    g.Box(top+P(0,.183f,0),P(.209f,.049f,.188f),slate);
                    Nail(top+P(0,.241f,0),.079f,straw);
                    Nail(top+P(0,0,.111f),.06f,brass);
                }
                if(i==bays)break;
                float dx=length/bays;
                // The grille traces a pair of swallows around a lozenge.
                for(int j=0;j<2;j++)
                {
                    float a=x+.128f+j*(dx-.256f)*.5f,b=a+(dx-.256f)*.5f;
                    var point=Rails((a+b)*.5f,-.292f);
                    Beam(Rails(a,-.058f),point,.042f,rail);
                    Beam(point,Rails(b,-.058f),.042f,rail);
                    Nail(point+P(0,0,.056f),.036f);
                }
                var jewel=Rails(x+.5f*dx,-.193f);
                g.Box(jewel,P(.184f,.184f,.077f),brass,0,.785f);
                g.Box(jewel+P(0,0,.018f),P(.135f,.135f,.091f),crest,0,.785f);
                Nail(jewel+P(0,0,.063f),.038f,straw);
                if(town && sign==1 && i%3==0)
                {
                    // A little trailing ivy never reaches into the walking lane.
                    var p=P(x+.29f*dx,.336f,z+.146f);
                    Tumble(p,2);
                    Tumble(p+P(.17f,.089f,0),3);
                }
            }
        }
        return g.Build(owner);
    }
void Abutment(Vector3 p,int side,int outer,Color rail,bool ridge)
    {
        // Stone leans out over the bank. The approach has no added step.
        var q=p+P(side*.113f,0,outer*.063f);
        g.Box(q+P(0,.053f,0),P(.76f,.121f,.66f),ash);
        g.Box(q+P(0,.134f,0),P(.719f,.076f,.615f),lintel);
        for(int i=0;i<3;i++)
        {
            var a=q+P(0,.225f+i*.155f,0);
            float joint=.056f*(i%2==0?1:-1);
            g.Box(a+P(-.143f+joint*.5f,0,0),P(.276f+joint,.146f,.536f),Tint(brick,R(.8f,1.176f)));
            g.Box(a+P(.143f+joint*.5f,0,0),P(.276f-joint,.146f,.542f),Tint(lintel,R(.724f,.986f)));
        }
        g.Box(q+P(0,.647f,0),P(.662f,.139f,.591f),ash);
        g.Box(q+P(0,.711f,0),P(.611f,.053f,.579f),lintel);
        g.Box(q+P(0,.417f,.286f),P(.217f,.214f,.071f),brass,0,.785f);
        g.Box(q+P(0,.417f,.327f),P(.161f,.159f,.03f),rail,0,.785f);
        Nail(q+P(0,.419f,.35f),.048f);
        var baseP=q+P(0,.74f,0);
        if(outer==-1 || !ridge)Lantern(baseP,ridge?1.237f:.931f,rail);
        else
        {
            Band(baseP,.241f,.122f,slate);
            Band(baseP+P(0,.116f,0),.186f,.12f,brass);
            Band(baseP+P(0,.22f,0),.117f,.214f,rail);
        }
    }

    void Lantern(Vector3 baseP,float scale,Color shade)
    {
        var top=Vector3.Up*scale;
        void Collar(float level,float w,float next,float h,Color c)
        {
            var start=baseP+top*level;
            g.Pole(start,start+top*h,w*scale,next*scale,c,8);
        }
        Collar(0,.206f,.177f,.112f,walnut);
        Collar(.097f,.212f,.25f,.092f,shade);
        Collar(.189f,.244f,.243f,.048f,brass);
        Collar(.231f,.184f,.204f,.339f,honey);
        for(int i=0;i<8;i+=2)
        {
            float a=Tau*(i+.22f)/8;
            var dx=P(Sin(a),0,Cos(a))*scale;
            Line(baseP+top*.21f+dx*.185f,baseP+top*.584f+dx*.203f,.023f*scale,walnut,4);
        }
        Collar(.295f,.201f,.205f,.022f,shaft);
        Collar(.481f,.216f,.212f,.026f,shaft);
        Collar(.561f,.221f,.293f,.056f,brass);
        Collar(.617f,.324f,.241f,.043f,walnut);
        Collar(.651f,.266f,.114f,.092f,shade);
        Collar(.74f,.143f,.059f,.125f,shade);
        Collar(.849f,.094f,.042f,.08f,brass);
        Nail(baseP+top*.957f,.066f*scale);
        Nail(baseP+top*.96f+P(-.027f,.023f,.031f)*scale,.03f*scale,straw);
    }
}
