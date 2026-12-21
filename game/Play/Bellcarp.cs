#nullable enable
using System;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// Iria is a single animal from the deep water to the keeper's notebook.
// The laid scales follow one continuous body. The jaw, opercula and first
// fin rays turn on their own joints. A travelling wave bends the caudal fin.
internal sealed partial class Bellcarp
{
    internal readonly Node3D Root=new(){Name="Iria"};
    readonly Node3D jaw=new(),eyes=new(),pendant=new();
    readonly Node3D[] cheek=[new(),new()],fore=[new(),new()];
    readonly ShaderMaterial[] wash=new ShaderMaterial[4];
    readonly Random rand=new(489402);
    static Color Pigment(string rgb,float type=1)=>new(new Color(rgb),type);
    static readonly Color
        bottom=Pigment("f7cfa3",.23f),cream=Pigment("fff1bd",.224f),milk=Pigment("fff9e2",.232f),
        ochre=Pigment("966230",.423f),brass=Pigment("e2953d",.423f),gilt=Pigment("ffc356",.425f),bright=Pigment("ffe389",.427f),
        dusk=Pigment("313465",.532f),tide=Pigment("176d99",.53f),sea=Pigment("2289a3",.529f),pool=Pigment("42c6be",.531f),
        surf=Pigment("bdf8e3",.533f),wake=Pigment("76dfdf",.528f),cobalt=Pigment("273285",.533f),
        bronze=Pigment("c05436",.422f),rose=Pigment("ed5c32",.539f),sun=Pigment("ff9661",.239f),
        coal=Pigment("1d1930"),charcoal=Pigment("172c53"),lid=Pigment("572137"),eye=Pigment("fffbdd",.076f),
        pupil=Pigment("ed942f",.085f),aperture=Pigment("ff4236",.077f),vein=Pigment("ffac4f",.082f),
        flag=Pigment("2475a6",.671f),velvet=Pigment("763f8a",.66f),hem=Pigment("e54b3e",.663f),
        chiffon=Pigment("5de0de",.678f),piece=Pigment("fdcb79",.693f),stream=Pigment("c2fff9",.71f);

    public Bellcarp(Node3D world,bool staged=false)
    {
        world.AddChild(Root);
        var shader=ResourceLoader.Load<Shader>("res://Play/iridescent.gdshader");
        for(int i=0;i<wash.Length;i++)
        {
            wash[i]=new(){Shader=shader};
            wash[i].SetShaderParameter("part",(float)i);
        }
        Root.AddChild(jaw);Root.AddChild(eyes);Root.AddChild(pendant);
        for(int i=0;i<2;i++)
        {
            Root.AddChild(cheek[i]);Root.AddChild(fore[i]);
        }
        if(!staged)foreach(string _ in Shape()){}
    }
    internal System.Collections.Generic.IEnumerable<string> Shape()
    {
        CarveBody();yield return "see-iria-schuppen";
        PaintFace();yield return "see-iria-kopf";
        SpreadFins();yield return "see-iria-flossen";
    }
    void Piece(Geometry g,Node3D at,int tint)
    {
        var mesh=g.Build(at,false,wash[tint]);
        mesh.ExtraCullMargin=3.43f;
        mesh.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
    }
    float R(float a,float b)=>a+(b-a)*rand.NextSingle();

    // Offsets are measured along the lateral line. The dorsal surface is
    // slightly taller than the keel, with a definite pinch at the tail root.
    static readonly (float Z,float X,float H,float Y)[] section=[
        (-3.82f,.146f,.211f,.07f),(-3.55f,.201f,.272f,.049f),(-3.18f,.184f,.274f,.036f),
        (-2.85f,.273f,.395f,.012f),(-2.44f,.415f,.567f,-.076f),(-1.9f,.623f,.817f,-.114f),
        (-1.34f,.898f,1.05f,-.062f),(-.78f,1.064f,1.263f,.018f),(-.194f,1.136f,1.39f,.104f),
        (.35f,1.114f,1.391f,.121f),(.79f,1.001f,1.239f,.109f),(1.149f,.943f,1.047f,.079f),
        (1.468f,.819f,.842f,.019f),(1.732f,.621f,.597f,-.084f),(1.941f,.408f,.39f,-.127f),
        (2.052f,.13f,.106f,-.093f)
    ];
    // Zero lies just between the eyes on the dorsal ridge.
    static Vector3 Body(float a,float z,float over=0)
    {
        int i=1;
        while(i<section.Length-1 && z>section[i].Z)i++;
        var p=section[i-1];var q=section[i];
        float f=Math.Clamp((z-p.Z)/(q.Z-p.Z),0,1);
        float w=Mathf.Lerp(p.X,q.X,f)+over;
        float h=Mathf.Lerp(p.H,q.H,f)+over;
        float y=Mathf.Lerp(p.Y,q.Y,f);
        float v=Cos(a);
        return P(w*Sin(a)*(1-.051f*v),y+h*v*(v<0?.91f:1),z);
    }

    void CarveBody()
    {
        var g=new Geometry();
        const int strips=36;
        for(int j=0;j<section.Length-1;j++)
        {
            float u=section[j].Z,v=section[j+1].Z;
            for(int i=0;i<strips;i++)
            {
                float a=i*Tau/strips,b=(i+1)*Tau/strips;
                float k=Cos(a+PI/strips);
                var ink=k<-.65f?bottom:k<-.38f?sun:k<.19f?tide:k<.69f?cobalt:dusk;
                if(u>.75f)ink=k<-.44f?bottom:k<.62f?cream:k<.84f?pool:sea;
                var normal=P(Sin(a+PI/strips),k,0);
                g.Quad(Body(a,u),Body(b,u),Body(b,v),Body(a,v),Tint(ink,R(.921f,1.016f)),normal);
            }
        }
        // Overlapping ceramic shingles. Each has a curved gold rim, a blue
        // vein in the enamel and a droplet just at the raised tip.
        float[] rows=[.911f,.546f,.183f,-.217f,-.626f,-1.035f,-1.435f,-1.79f,-2.116f,-2.408f,-2.674f,-2.91f,-3.123f,-3.343f];
        for(int j=0;j<rows.Length-1;j++)
        {
            int scales=j<7?17:j<10?13:9;
            float w=Tau/scales;
            for(int i=0;i<scales;i++)
            {
                float a=Tau*i/scales+(j%2==0?0:.5f*w);
                float y=Cos(a);
                if(y<-.69f)continue;
                var paint=y<-.39f?cream:y<-.184f?surf:y<.213f?wake:y<.51f?pool:y<.782f?sea:tide;
                if(j is 1 or 2 && y>.374f && Sin(a)*.67f+y>.5f)paint=rose;
                if(j is 5 or 6 or 7 && y>-.2f && y<.66f && Sin(a)<0)paint=j==7?sun:rose;
                if(j is 9 or 10 && y>.2f)paint=sun;
                if(j is 0 or 4 && y<.519f && y>-.22f)paint=milk;
                if(j==12)paint=gilt;
                var normal=P(Sin(a),y,0);
                float light=R(.88f,1.071f);
                float z=rows[j],dz=rows[j+1]-z;
                var center=Body(a,z+.48f*dz,.104f);
                var root=Body(a,z-.16f*dz,.041f);
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 Petal(float f)=>Body(a+s*Cos(PI*.5f*f)*w*.563f,z+(.242f+.949f*Sin(PI*.5f*f))*dz,.052f+.021f*f);
                    g.Tri(root,Petal(0),center,Tint(paint,.967f*light),normal);
                    g.Tri(root,Body(a+w*s*.55f,z,.03f),Petal(0),Tint(paint,.858f*light),normal);
                    for(int h=0;h<4;h++)
                    {
                        var r=Petal(h/4f);var t=Petal((h+1)/4f);
                        g.Tri(center,r,t,Tint(paint,light-.041f*h),normal);
                        g.Pole(r,t,.019f,.017f,j is 0 or 1 or 4 or 8 or 12?gilt:y>.51f?wake:milk,4);
                        if(h==3 && (i+j*3)%4==0)
                        {
                            var q=t.Lerp(center,.34f);
                            g.Pole(r,q,.026f,.017f,cobalt,4);
                            g.Pole(q,root,.017f,.006f,cobalt,4);
                        }
                    }
                }
                if((j+2*i)%5==0)g.Ball(center+normal*.02f,P(.049f,.047f,.076f),bright,7,4);
            }
        }
        Dorsal(g);Caudal(g);Piece(g,Root,0);
    }

    static void Curl(Geometry g,Vector3 start,Vector3 bend,Vector3 turn,Vector3 end,float r,float w,Color c,int n=13)
    {
        Vector3 Point(float t)=>start.BezierInterpolate(bend,turn,end,t);
        for(int i=0;i<n;i++)
        {
            float a=i/(float)n,b=(i+1f)/n;
            g.Pole(Point(a),Point(b),Mathf.Lerp(r,w,a),Mathf.Lerp(r,w,b),c,6);
        }
    }

    void PaintFace()
    {
        var g=new Geometry();
        var a=new Geometry();var b=new Geometry();
        var up=Vector3.Up;var front=Vector3.Back;
        // Mouth, chin and paired orange freckles.
        g.Ball(P(0,-.183f,1.947f),P(.365f,.128f,.147f),lid,16,6);
        g.Ball(P(0,-.093f,1.996f),P(.365f,.095f,.153f),sun,16,6);
        g.Ball(P(0,-.061f,2.027f),P(.32f,.048f,.161f),bottom,16,6);
        jaw.Position=P(0,-.249f,1.53f);
        var lower=new Geometry();
        lower.Ball(P(0,-.224f,.197f),P(.431f,.184f,.386f),cream,16,8);
        lower.Ball(P(0,-.115f,.391f),P(.346f,.118f,.177f),sun,16,6);
        Piece(lower,jaw,3);
        eyes.Position=P(0,.29f,1.419f);
        for(int k=0;k<2;k++)
        {
            int s=k==0?-1:1;
            var n=P(.674f*s,.38f,.712f).Normalized();
            var center=P(s*.663f,0,.063f);
            var ball=P(.319f,.317f,.297f);
            var baseP=center+eyes.Position;
            g.Ball(baseP+n*.006f,ball*1.117f,gilt,15,9);
            a.Ball(center+n*.065f,ball*1.084f,coal,17,9);
            a.Ball(center+n*.116f,ball*1.022f,pupil,17,9);
            a.Ball(center+n*.213f,ball*.811f,coal,17,9);
            a.Ball(center+n*.439f+P(-.066f,.094f,-.044f),Vector3.One*.103f,eye,11,7);
            a.Ball(center+n*.427f+P(.093f,-.049f,.0f),Vector3.One*.037f,cream);
            var brow=P(s*.534f,.666f,1.53f);
            Curl(g,brow,P(s*.635f,.944f,1.421f),P(1.14f*s,.917f,1.2f),P(s*1.163f,1.246f,.814f),.108f,.031f,bright);
            Curl(g,brow-P(0,.063f,0),P(s*.669f,.846f,1.431f),P(1.067f*s,.879f,1.132f),P(s*1.14f,1.096f,.69f),.057f,.113f,brass);
            for(int i=0;i<5;i++)
            {
                float t=i/5f;
                g.Ball(P(s*(.29f+t*.449f),-.153f-.101f*Sin(t*2.83f),1.923f-t*.428f),
                    P(.087f,.053f,.089f)*R(.51f,1.047f),i%2==0?rose:brass,7,5);
            }
            // A hinge at the front of the cheek exposes three lamellae.
            var p=P(s*.892f,.223f,1.283f);
            cheek[k].Position=p;
            var operculum=new Geometry();
            for(int i=0;i<4;i++)
            {
                var veinRoot=P(s*(1.015f+.046f*i),-.093f,.956f-.156f*i);
                g.Ball(veinRoot,P(.207f,.857f-.069f*i,.159f),i==0?lid:aperture,12,8);
                Curl(g,veinRoot+P(0,.664f,0),veinRoot+P(s*.222f,.241f,.097f),
                    veinRoot+P(s*.261f,-.446f,.12f),veinRoot+P(s*.039f,-.779f,0),.052f,.026f,vein,7);
            }
            for(int i=0;i<15;i++)
            {
                float angle=-.239f+PI*i/15f;
                Vector3 Edge(float v,float r)
                {
                    float f=angle+v*PI/15f;
                    return P(s*(.253f+.347f*r*Sin(f)-.161f*Abs(Cos(f))),
                              -.182f+r*1.142f*Cos(f),-.032f+r*(-.142f-1.11f*Sin(f)));
                }
                var e=Edge(0,.98f);var f=Edge(1,.98f);
                var l=Edge(0,.62f);var u=Edge(1,.62f);
                var normal=P(s,.341f*Cos(angle),.173f);
                operculum.Tri(Vector3.Zero,l,u,i%4==0?surf:milk,normal);
                operculum.Quad(l,e,f,u,i%3==0?sea:tide,normal);
                operculum.Quad(l,e,f,u,bronze,-normal);
                operculum.Tri(Vector3.Zero,l,u,lid,-normal);
                operculum.Pole(l,u,.027f,.027f,bright,5);
                operculum.Pole(e,f,.051f,.049f,gilt,6);
                if(i%3==1)operculum.Pole(l,e,.034f,.064f,i%2==0?gilt:wake,5);
            }
            Piece(operculum,cheek[k],3);
            // Long barbels catch the reflected light before the forehead.
            var lip=P(.301f*s,-.136f,2.001f);
            var tip=P(2.411f*s,.57f,2.25f);
            Curl(b,lip,P(.913f*s,.196f,2.956f),P(2.613f*s,-.861f,3.54f),tip,.113f,.023f,bright,20);
            Curl(b,lip+P(0,-.114f,0),P(1.541f*s,-1.147f,2.278f),P(1.399f*s,.45f,.417f),P(1.946f*s,.184f,.02f),
                 .073f,.018f,sun,20);
            b.Ball(tip,P(.094f,.147f,.086f),vein,8,6);
            for(int h=0;h<3;h++)
            {
                var q=P(s*(.716f-.129f*h),.891f+h*.26f,1.063f-h*.147f);
                g.Ball(q,P(.14f,.171f,.139f),h==1?rose:bright);
            }
        }
        // A small enamel bell above the forehead, fastened backwards.
        g.Ball(P(0,.876f,1.418f),P(.431f,.173f,.292f),rose,17,8);
        g.Ball(P(0,1.121f,1.109f),P(.498f,.216f,.437f),rose,17,8);
        var base0=P(0,1.374f,.834f);
        pendant.Position=base0;
        var crown=new Geometry();
        Vector3 C(float y)=>P(0,y,0);
        crown.Pole(C(-.148f),C(.12f),.24f,.384f,brass,16);
        crown.Pole(C(.116f),C(.313f),.391f,.486f,gilt,16);
        crown.Pole(C(.31f),C(.397f),.487f,.568f,bright,16);
        crown.Pole(C(.393f),C(.41f),.472f,.463f,tide,16);
        crown.Ball(C(.619f),P(.183f,.29f,.184f),vein,13,9);
        for(int i=0;i<8;i++)
        {
            var n=P(Sin(Tau*i/8f),0,Cos(Tau*i/8f));
            crown.Ball(C(.119f)+n*.393f,Vector3.One*.061f,i%2==0?sea:bright,6,4);
            crown.Pole(C(.349f)+n*.507f,C(.557f)+n*.573f,.054f,.006f,bright,6);
        }
        Piece(crown,pendant,3);Piece(g,Root,3);Piece(a,eyes,3);Piece(b,Root,2);
    }

    // Each ray bends away from the adjacent one, making the membrane a
    // folded surface. Both sides are painted because the fish rolls in a dive.
    static void Ruffle(Geometry g,int rays,int steps,Func<float,float,Vector3> at,Color[] tones,bool split=false)
    {
        for(int i=0;i<rays;i++)
        {
            float a=i/(float)rays,b=(i+1f)/rays;
            for(int j=0;j<steps;j++)
            {
                float u=j/(float)steps,v=(j+1f)/steps;
                var x=at(a,u);var y=at(b,u);var z=at(b,v);var p=at(a,v);
                var normal=(z-x).Cross(p-y);
                var c=Tint(tones[Math.Min(tones.Length-1,j*tones.Length/steps)],i%2==0?1.014f:.834f);
                if(split && (i==1 || i==rays-2) && j>steps/2)c=bright;
                g.Quad(x,y,z,p,c,normal);
                g.Quad(x,y,z,p,Tint(c,.87f),-normal);
                if(i==0 || i%3==0)
                    g.Pole(x,p,(i==0?.064f:.031f)*(1-u*.77f),(i==0?.064f:.033f)*(1-v*.77f),
                       i==0?gilt:split?piece:surf,5);
                if(i==rays-1)g.Pole(y,z,.024f-.014f*u,.024f-.013f*v,piece,4);
                if(j==steps-1)g.Pole(p,z,.018f,.018f,bright,4);
            }
        }
    }

    void Dorsal(Geometry g)
    {
        Vector3 Crest(float v,float h)
        {
            float y=Sin(v*PI);
            float z=.51f-3.18f*v;
            var baseP=Body(.022f,z,-.112f);
            float length=.24f+.816f*(1-v)+.641f*Sin(v*2.7f)+.087f*Cos(v*7*PI);
            return baseP+P(.093f*Sin(v*17)+.266f*h*y,length*h*(1-.357f*v),-h*(1.106f+.723f*y-.27f*v));
        }
        Ruffle(g,21,8,Crest,[tide,flag,flag,chiffon,stream,piece],true);
        for(int i=0;i<3;i++)
        {
            var p=Crest(i*.181f,1);
            Curl(g,p,p+P(0,.271f,-.351f),p+P(-.31f,-.06f,-.934f),p+P(-.223f,.09f,-1.23f),.052f,.009f,bright,9);
        }
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 Rear(float v,float h)
            {
                float z=-1.24f-.86f*v;
                return Body(s*2.19f,z)+P(s*h*(1.19f-.521f*v+.113f*Cos(v*12f)),-h*(.41f-.137f*v),-h*(.912f+.57f*v));
            }
            Ruffle(g,9,6,Rear,[bronze,hem,sun,piece,stream]);
        }
    }

    void Caudal(Geometry g)
    {
        // A forked tail spreads in two planes. From above the upper lobe
        // bends to port, leaving the other lobe visible behind it.
        for(int s=-1;s<=1;s+=2)
        {
            int side=s;
            Vector3 End(float v,float h)
            {
                float peak=Sin(v*PI);
                float r=3.217f-1.398f*v+.111f*Sin(7*PI*v)+.19f*peak;
                return P(side*(h*(1.14f+1.236f*peak-.791f*v)+.143f*Sin(h*PI)),
                    side*(.183f*(1-v)+h*(1.71f-1.63f*v+.168f*peak))+.241f*Sin(h*4.82f),
                    -3.536f-h*r+.634f*peak*Sin(PI*h)-.125f*v);
            }
            Ruffle(g,24,10,End,[dusk,tide,flag,chiffon,piece,hem,hem,piece,stream],true);
            var p=End(.0f,1);
            Curl(g,p,p+P(.192f*s,.217f,-.78f),p+P(.84f*s,-.69f,-.926f),
                 p+P(.73f*s,-.47f,-1.31f),.061f,.016f,gilt,14);
            var q=End(.5f,.59f);
            g.Ball(q,P(.144f,.137f,.16f),gilt,9,6);
        }
        for(int i=0;i<3;i++)
        {
            var tip=P((i-1)*.612f,.072f+.181f*Sin(i*13.8f),-6.846f);
            Curl(g,P(0,.023f,-3.65f),P(.76f,.123f,-4.238f),tip+P(-.648f,-.071f,.783f),tip,
                 .069f,.016f,i==0?piece:chiffon,18);
        }
    }

    void SpreadFins()
    {
        for(int i=0;i<2;i++)
        {
            int s=i==0?-1:1;
            var g=new Geometry();
            fore[i].Position=P(s*1.019f,-.346f,.462f);
            Vector3 Fan(float v,float h)
            {
                float peak=Sin(v*PI);
                float spread=1.1f+.591f*peak+.12f*Sin(v*8*PI);
                return P(s*(.087f+.51f*h+spread*h*(1.44f-1.13f*v)+.091f*Sin(PI*h)),
                  .237f*v+h*(.25f-.577f*peak+.171f*Sin(v*6*PI))-.171f*Sin(PI*h),
                  -.46f*v-h*(.42f+1.821f*v+.391f*peak)+.122f*Sin(PI*h));
            }
            Ruffle(g,21,9,Fan,[dusk,tide,chiffon,stream,sun,hem,piece],true);
            var tangent=Fan(0,1);
            Curl(g,tangent,tangent+P(.551f*s,.151f,-.271f),tangent+P(.33f*s,.646f,-.913f),
                  tangent+P(.303f*s,.36f,-1.402f),.064f,.021f,bright);
            Piece(g,fore[i],1);
        }
    }

    public void Show(int now,float lift,float opened,float dip,float hit,float fading,float ghost,V? watcher=null)
    {
        float t=now/60f;
        float swim=3.553f*t+lift*.61f;
        float bob=Sin(swim);
        for(int i=0;i<2;i++)
        {
            int s=i==0?-1:1;
            fore[i].Rotation=P(-.078f+Sin(swim+.3f)*.166f,s*(.184f+dip*.843f+.061f*bob),s*(.212f*bob+.229f*opened-.064f));
            cheek[i].Rotation=P(.024f*Sin(swim*2),-s*(.038f*bob+.91f*opened+.071f),s*(opened*.109f-.063f));
        }
        float blink=.5f+.5f*Cos(t*1.447f);
        eyes.Scale=P(1,Max(.079f,1-Pow(blink,147)-.49f*hit),1);
        jaw.Rotation=P(.051f+.092f*bob+opened*(.258f+.171f*Sin(t*6.124f))+dip*.568f,0,0);
        pendant.Rotation=P(.081f+.087f*bob+dip*.31f,.1f*Sin(t*1.068f),.114f*Sin(swim+.471f));
        foreach(var mat in wash)
        {
            mat.SetShaderParameter("time",t);
            mat.SetShaderParameter("push",lift);
            mat.SetShaderParameter("pulse",hit);
            mat.SetShaderParameter("breath",opened);
            mat.SetShaderParameter("retreat",fading);
            mat.SetShaderParameter("grace",ghost);
            mat.SetShaderParameter("rival",watcher.HasValue?1f:0f);
            if(watcher is {} at)mat.SetShaderParameter("companion",Clearing.Ground(at));
        }
    }
}
