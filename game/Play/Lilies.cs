using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    readonly ShaderMaterial marshPlants=new();
    readonly Vector4[] poolsOfAir=new Vector4[16];
    readonly Geometry reedMesh=new();
    void ReedDyes()
    {
        WaterAirDyes();
        marshPlants.Shader=ResourceLoader.Load<Shader>("res://Play/sedge.gdshader");
    }
    void ReedBreeze(V here,int time)
    {
        if(here.Y<8)return;
        HarbourTime(here,time);
        marshPlants.SetShaderParameter("clock",time/60f);
        marshPlants.SetShaderParameter("dark",Max(stars,evening));
        marshPlants.SetShaderParameter("wind",world.Config.Reduced?.11f:1f);
        int n=0;
        bool combat=world.Hero.InCombat(time);
        void Pass(Unit u)
        {
            if(n>=16 || !u.Alive || u.Hidden || V.DistanceSquared(here,u.At)>26*26)return;
            var at=u.At;
            float radius=u.Radius+(combat?3.912f:u.Wild?1.827f:1.324f);
            poolsOfAir[n++]=new(at.X,at.Y,radius,Math.Clamp(12*(u.At-u.Prev).X,-1,1));
        }
        Pass(world.Hero);
        foreach(var u in world.Sim.Actors)if(u!=world.Hero)Pass(u);
        marshPlants.SetShaderParameter("feet",n);
        marshPlants.SetShaderParameter("neighbours",poolsOfAir);
        marshPlants.SetShaderParameter("conceal",combat?.53f:1f);
    }

    void Waterline(Cell cell,int tx,int ty)
    {
        if(tx is < -4 or >4 || ty is <1 or >4)return;
        float x0=tx*Width,z0=ty*Width;
        var random=new Random(54321+39*tx+731*ty);
        float R(float a,float b)=>a+(b-a)*random.NextSingle();
        Color Reed(string dye,float group)=>new(new Color(dye),group);
        Color leaf=Reed("c4ba4e",.132f),olive=Reed("777f32",.132f),dark=Reed("4e692f",.132f),
            ripe=Reed("f8c958",.132f),green=Reed("91ac4e",.132f),flax=Reed("ffe3a2",.249f),
            seed=Reed("c96224",.21f),main=Reed("3b8564",.496f),reed=Reed("7caa43",.494f),
            cool=Reed("5faa65",.49f),coral=Reed("ff7166",.674f),rose=Reed("ed6698",.674f),
            white=Reed("ffedcc",.673f),mist=Reed("bab9fd",.681f),stem=Reed("83c18c",.638f),
            pollen=Reed("ffbc50",.771f);
        var g=reedMesh;g.Clear();
        var air=new Littoral(lakePlane);

        void Sedge(Vector3 root,float size,float height)
        {
            float s=size*height;
            int n=(int)(R(7,14)*size);
            var grass=height>.93f?leaf:green;
            float shift=R(-.127f,.109f);
            for(int j=0;j<n;j++)
            {
                float a=j*2.39996f+shift;
                var dir=P(Sin(a),0,Cos(a));
                var cross=P(Cos(a),0,-Sin(a));
                float h=R(.407f,1.226f)*s;
                float bend=R(.287f,.724f);
                var p=root+dir*R(.023f,.44f)*size;
                var m=p+P(0,h*.633f,0)+dir*.338f*bend;
                var u=cross*R(.026f,.069f)*size;
                var q=m+dir*bend*.52f+P(.091f,h*(.434f-.391f*bend),0);
                Color c=Tint(j%3==0?olive:j%3==1?grass:height>1.02f?ripe:dark,R(.78f,1.198f));
                g.Quad(p-u*.562f,m-u,m+u,p+u*.562f,c,dir);
                g.Tri(m-u,q,m+u,Tint(c,1.091f),dir);
                if(j%5==1)
                {
                    float reach=h+.481f*s;
                    var basep=p+P(.138f,reach*.793f,0);
                    var tip=p+P(.271f,reach,0)+dir*.155f;
                    Vector3 Span(float x)=>P(x,0,.026f*Sin(a));
                    g.Quad(p-Span(.015f),p+Span(.015f),basep+Span(.016f),basep-Span(.016f),leaf,Vector3.Back);
                    if(j%10==1)
                    {
                        var v=Vector3.Right*.038f*size;
                        g.Quad(basep-v,basep+v,tip+v,tip-v,seed,Vector3.Back);
                        g.Tri(tip-v,tip+v,tip+P(.141f,.219f,.036f),flax,Vector3.Back);
                    }
                    else
                    {
                        var v=Vector3.Right*.063f*size;
                        g.Quad(basep-v*.41f,basep+v*.49f,tip+v,tip-v,ripe,Vector3.Back);
                        for(int k=0;k<6;k++)
                        {
                            var q0=basep.Lerp(tip,k*.19f);
                            var tendril=q0+P(R(.034f,.194f),R(.092f,.285f),R(-.1f,.106f));
                            g.Tri(q0-v*.41f,q0+v*.41f,tendril,k<3?ripe:flax,Vector3.Back);
                        }
                    }
                }
            }
        }

        void LotusPad(Vector3 p,float radius,bool bud,int phase)
        {
            var c=Tint(phase%5==0?cool:phase%3==0?reed:main,R(.793f,1.177f));
            var petal=phase%4==0?coral:phase%4==1?white:phase%4==2?rose:mist;
            float spin=R(0,Tau);
            Vector3 Edge(int index)
            {
                float a=spin+Tau*index/13;
                return P(Cos(a),R(.025f,.092f),Sin(a))*radius;
            }
            var prev=Edge(0);
            for(int i=1;i<13;i++)
            {
                var next=Edge(i);
                g.Tri(p,p+prev,p+next,Tint(c,.86f+.115f*Cos(i*1.043f)),Vector3.Up);
                g.Quad(p+prev*.892f,p+prev,p+next,p+next*.892f,Tint(c,1.111f),Vector3.Up);
                prev=next;
            }
            if(!bud)return;
            var cup=p+P(0,.026f,0);
            for(int k=0;k<16;k++)
            {
                bool inner=k>=8;
                float a=k*PI/4+(inner?.4f:0);
                var dir=P(Sin(a),0,Cos(a));
                var side=P(Cos(a),0,-Sin(a))*radius*(inner?.133f:.178f);
                var high=cup+(P(0,inner?.78f:.527f,0)+dir*(inner?.348f:.761f))*radius;
                var mid=cup.Lerp(high,.616f)-P(0,.146f*radius,0);
                var colour=Tint(inner?white:petal,R(.742f,1.102f));
                g.Quad(cup,mid+side,high,mid-side,colour,Vector3.Up);
            }
            g.Ball(cup+P(0,.37f*radius,0),P(.207f,.109f,.207f)*radius,pollen,7,3);
        }

        for(int i=0;i<20;i++)
        for(int j=0;j<20;j++)
        {
            float x=x0+(i+R(.012f,.987f))*1.2f,z=z0+(j+R(.048f,.97f))*1.2f;
            if(z<29 || z>102 || Abs(x)>94 || x>z*.81f+39)continue;
            var q=new V(x,z);
            float shore=Bellvale.Marsh(q);
            if(x is >-27 and <55)shore=Min(shore,Bellvale.StreamEdge(q));
            float edge=z>52?Bellvale.Outline.Edge(q):40;
            if(z>52 && !Bellvale.Outline.Contains(q))edge=-edge;
            shore=Min(shore,edge);
            if(shore>3.64f || shore< -6.262f || Bellvale.Built(q,.246f) || Bellvale.OnBridge(q) || Bellvale.OnPier(q))continue;
            if(V.DistanceSquared(q,new(13f,91.3f))<10*10 || V.DistanceSquared(q,new(4.79f,47.628f))<4.521f)continue;
            // Patches stay close to the high water mark. Deeper water is
            // kept open for reflection. Break clumps between two flows.
            float knot=.48f*Sin(x*.882f-z*.838f)+.29f*Sin(x*1.439f+z*.76f)+.385f*Cos(x*.334f+z*.221f);
            bool shallows=shore> -1.264f && shore<2.114f;
            if(shore>-.592f && ValeInk.Road(x,z)<.683f)continue;
            if(shore<-.79f && (knot>-.24f && shore>-3.6f || knot>.591f))
            {
                float radius=R(.212f,.542f);
                bool flowering=random.Next(10)<4;
                LotusPad(P(x,.044f,z),radius,flowering,i*13+j);
                if(flowering)air.Add(P(x,.274f,z),.731f,.731f,.18f);
                if(knot>.4f && (i+j*3)%4==0)air.Add(P(x,.038f,z),2.79f,2.54f,.91f);
                if(random.Next(10)<6)
                {
                    LotusPad(P(x+radius*1.15f,.037f,z-.219f),radius*.579f,false,j);
                    LotusPad(P(x,.032f,z+radius*1.16f),radius*.377f,false,i);
                }
            }
            if(knot+R(-.491f,.327f)<(shallows?-.4f:.424f) || shore< -1.899f)continue;
            float size=R(.789f,1.257f);
            var basis=P(x,.001f,z);
            Sedge(basis,size,1.142f+R(-.241f,.193f));
            if(knot>.251f && (i*3+j)%7==0)air.Add(basis+P(0,1.097f,0),.82f,.83f,.422f);
            if(knot>.0f && (i*5+j*3)%12==0)air.Add(basis+P(0,.271f,.3f),6.2f,2.4f,.646f);
            if(knot>.145f && shallows)
            {
                Sedge(basis+P(.422f,0,.417f),size*.784f,1.062f);
                Sedge(basis+P(-.266f,0,-.389f),size*.713f,.802f);
            }
        }
        air.Present(cell.Site,hazeInk);
        if(g.Filled)
        {
            var clumps=g.Build(cell.Site,false);
            clumps.MaterialOverride=marshPlants;
        }
    }
}
