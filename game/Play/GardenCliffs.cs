#nullable enable
using System;
using System.Collections.Generic;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Cistern
{
    // The walls do not move, own no interaction and share a single glaze.
    // Keep at most two unfinished batches. A real entrance drains them,
    // a distant view up the aqueduct never waits on CPU work.
    readonly Queue<(V At,Geometry Shape,System.Threading.Tasks.Task Job)> cliffs=[];
    readonly Stack<Geometry> stones=[];
    bool visibleBuild;
    void RockWall(int seed,params (float X,float Z,float Width,float Depth,float Height)[] cuts)
    {
        V p=Lake.At(cuts[0].X,cuts[0].Z);
        void Cut(Joinery j)
        {
            j.RockTrain(seed);
            foreach(var (x,z,r,d,h) in cuts)
                j.Flute(P(x-p.X,-2.716f,z-cuts[0].Z),r,d,h+2.716f);
        }
        if(visibleBuild){Carve(p,Cut);return;}
        var shape=stones.TryPop(out var free)?free:new Geometry();
        cliffs.Enqueue((p,shape,System.Threading.Tasks.Task.Run(()=>Cut(new Joinery(House.Gauges,shape)))));
    }
    bool RaiseCliff()
    {
        if(!cliffs.TryPeek(out var wall))return false;
        if(!visibleBuild && !wall.Job.IsCompleted)return cliffs.Count>=2;
        wall.Job.GetAwaiter().GetResult();
        var mesh=wall.Shape.Build(Root,true,stone);
        mesh.Position=Plumb(wall.At);
        stones.Push(wall.Shape);
        cliffs.Dequeue();
        world.meter?.Section("see-fels-bild");
        return true;
    }
    IEnumerable<string> GardenCliffs()
    {
        // There is a slit of sun beyond the last three stairs. Turn left,
        // under the roots, and the masonry comes free from the rock.
        RockWall(63,(-6.7f,84.8f,3.8f,3.4f,6.11f),(-10,80,5.3f,4.71f,9),
            (-7.79f,78.19f,3.1f,3.78f,3.24f),(-5.84f,73.41f,2.1f,3.32f,2.11f),
            (-9.11f,71.64f,3.66f,4.13f,7.88f),(-11.35f,68.72f,4.45f,2.637f,5.09f),
            (-14.47f,62.76f,2.64f,5.71f,3.37f),(-15.53f,54.64f,2,2.18f,.61f));
        yield return "see-fels-wand";
        RockWall(71,(7.23f,86.33f,3.19f,3.86f,6.59f),(10.47f,80.34f,5.63f,7.63f,10.22f),
            (7.5f,76.1f,3.28f,4.23f,4.74f),(5.87f,68.47f,3.36f,5.41f,6.57f),
            (2.37f,65.32f,3.18f,4.19f,2.143f),(1.6f,61.27f,2.94f,2.91f,1.96f),
            (5.337f,61.88f,3.685f,4.106f,3.89f),(8.57f,53.79f,2.84f,2.12f,.31f));
        yield return "see-fels-wand";
        RockWall(206,(-17.2f,79.7f,6.84f,6.64f,12.41f),(-18.7f,70.23f,6.46f,5.19f,9.37f),
            (-19.4f,61.67f,4.86f,4.99f,5.41f),(-22.2f,58.17f,3.11f,2.12f,.41f),
            (-26.81f,65.67f,5.57f,8.3f,2.56f));
        yield return "see-fels-wand";
        RockWall(207,(15.8f,77.24f,6.51f,5.6f,9.66f),(14.6f,68.23f,5.56f,5.91f,11.31f),
            (13.7f,62.81f,5.73f,5.66f,7.71f),(12.47f,55.29f,3.21f,3.7f,.11f),
            (19.87f,55.16f,5.18f,4.4f,2.53f),(22.58f,64.78f,5.8f,8.21f,6.13f));
        yield return "see-fels-wand";
        RockWall(107,(0,100.71f,5.24f,5.612f,4.918f),(-5.71f,92.63f,2.4f,4.4f,7.29f),
            (5.87f,92.96f,2.26f,4.1f,7.14f),(-10.49f,92.3f,5.51f,7.71f,10.11f),
            (10.49f,92.3f,5.49f,7.72f,9.9f),(-19.1f,93.49f,6.83f,9.17f,11.11f),(18,91,5,8,11));
        yield return "see-fels-wand";
        Carve(Lake.At(0,84.43f),b=>b.SunStairs());
        yield return "see-fels";
        Carve(Lake.At(8.82f,70.3f),b=>b.Railings(5,2.37f),-1.422f,-.574f);
        yield return "see-fels";
        Carve(Lake.At(-5.42f,79.04f),b=>b.ShaftPost(),.43f);
        yield return "see-fels";
        Carve(Lake.At(4.83f,73.31f),b=>b.ShaftPost(),-.38f,0,.81f);
        yield return "see-fels";
        Carve(Lake.At(-11.97f,64.13f),b=>b.ShaftPost(),.514f);
        yield return "see-fels";
        Carve(Lake.At(28.3f,46.84f),b=>b.FloodBricks(5),-1.099f,-.86f);
        yield return "see-fels";
        Carve(Lake.At(-30.49f,55.29f),b=>b.FloodBricks(6),.764f,-.58f);
        yield return "see-fels";
        RockWall(307,(-29.31f,59.73f,5.38f,4.8f,3.22f),(-37,54,4.8f,5.5f,6.4f),
            (-38.9f,48.7f,4.49f,5.4f,2.6f),(-40.22f,42.187f,2.72f,3.05f,2.1f),
            (-46.87f,36,5.27f,5.77f,6.32f),(-46,31.8f,5.15f,6.1f,7.67f));
        yield return "see-fels-wand";
        RockWall(418,(-38.77f,26.67f,3.83f,4.16f,5.74f),(-34.11f,24.87f,4.36f,5.12f,3.275f),
            (-27.98f,29.52f,3.12f,3.47f,2.31f),(-26.21f,35.65f,3.19f,4.69f,4.71f),(-23.3f,35,3.4f,2.9f,2.367f));
        yield return "see-fels-wand";
        RockWall(514,(33.25f,48.54f,5.17f,5.84f,2.314f),(38.11f,42,4.66f,5.47f,2.43f),
            (41.85f,36.64f,5.64f,4.99f,4.66f),(39.11f,29,4.16f,7.32f,.61f),
            (43.71f,28.67f,4.58f,6.18f,3.79f),(34.71f,19.94f,3.61f,5.71f,3.07f));
        yield return "see-fels-wand";
    }
}
internal sealed partial class Joinery
{
    void RiverSpire(Vector3 p,float w,float h,float z,Color hue,Color baseTone)
    {
        const int n=7;
        Span<Vector3> loop=stackalloc Vector3[n];
        for(int i=0;i<n;i++)
        {
            float a=Tau*i/n+R(-.12f,.12f);
            loop[i]=P(w*Sin(a),0,z*Cos(a))*R(.83f,1.16f);
        }
        var slope=P(R(-.32f,.32f),0,R(-.12f,.16f))*w;
        float oldRadius=1;
        Span<float> band=stackalloc float[]{.211f,.694f,.753f,.815f,.973f,1};
        Span<float> size=stackalloc float[]{.964f,.785f,.82f,.7f,.334f,.208f};
        Vector3 last=p;
        for(int i=0;i<band.Length;i++)
        {
            float t=band[i];
            var next=p+slope*t+Vector3.Up*(h*t);
            var col=i switch{0=>baseTone,2=>Tint(baseTone,1.252f),4=>Tint(hue,1.11f),5=>Tint(hue,1.36f),_=>hue};
            for(int j=0;j<n;j++)
            {
                var a=loop[j];var b=loop[(j+1)%n];
                var u=next+a*size[i];var v=next+b*size[i];
                float sh=(j%3==0?.79f:1)*R(.89f,1.073f);
                g.Quad(last+a*oldRadius,last+b*oldRadius,v,u,Tint(col,sh),a+b+Vector3.Up*.052f*Sign(h));
                if(i==band.Length-1)g.Tri(u,v,next+Vector3.Up*.015f,Tint(col,1.149f),Vector3.Up*Sign(h));
            }
            last=next;oldRadius=size[i];
        }
    }
    internal void RockTrain(int seed)
    {
        for(int i=0;i<seed;i++)dice.Next();
    }
    internal void Flute(Vector3 q,float w,float d,float h)
    {
        var clay=Tint(h>10?deepSlip:h>8?well:h>5?silt:waterline,R(.83f,1.194f));
        var shadow=Tint(h>9?underside:deepSlip,R(.79f,1.106f));
        var moss=Tint(h>11?rind:h>7?verdigris:cap,R(.715f,1.031f));
        Shelf(q,w,d,h*R(.823f,.958f),clay,shadow,moss,dice.Next(4));
        for(int i=0;i<11;i++)
        {
            float a=Tau*i/11+R(-.311f,.315f);
            var b=q+P(w*Sin(a)*.663f,h*R(.781f,.922f),d*Cos(a)*.663f);
            float f=R(.537f,1.598f);
            g.Ball(b,P(.781f,.466f,.607f)*f,Tint(i%2==0?moss:clay,R(.62f,1.36f)),6,4);
            for(int j=0;j<7;j++)
            {
                var t=b+P(R(-.62f,.591f),.192f,R(-.433f,.541f))*f;
                var e=t+P(R(-.466f,.496f),R(.25f,.941f),R(-.48f,.473f))*f;
                Leaf(t,e,.19f*f,j%3==0?verdigris:cap);
                if(j==3)Blossom(e,.118f*f,i%2==0?opal:petals[2]);
            }
        }
        for(int i=0;i<7;i++)
        {
            float a=Tau*i/7+R(-.367f,.33f);
            var t=q+P(w*Sin(a)*.681f,0,d*Cos(a)*.687f);
            float piece=(dice.Next(11)==1?R(1.09f,1.367f):R(.454f,.923f))*h;
            RiverSpire(t,w*R(.207f,.441f),piece,d*R(.174f,.37f),Tint(i%2==0?clay:waterline,R(.69f,1.01f)),shadow);
            if(piece<3.41f || i==3)continue;
            var l=t+P(.01f,piece*.794f,.196f);
            if(dice.Next(3)==0)Tumble(l,6,.728f);
            if(i%3==0)
            {
                for(int j=0;j<5;j++)
                {
                    float scale=R(.061f,.18f);
                    var crystal=l+P(R(-.31f,.31f),0,R(-.12f,.31f));
                    g.Pole(crystal,crystal+P(R(-.16f,.16f),R(.19f,.56f),R(-.05f,.19f)),scale,.018f,j==3?dew:waterglass,5);
                }
            }
        }
    }
    internal void SunStairs()
    {
        for(int i=0;i<14;i++)
        {
            float y=.214f*i,z=i*.54f;
            float w=4.48f+Sin(i/1.76f)*.1f;
            Box(0,y-.244f,z,w,.482f,.59f,deepSlip);
            for(int j=0;j<6;j++)
                Box(-w*.5f+(j+.5f)*w/6,y+.029f,z,w/6-.012f,.106f,.541f,
                    i>10?floss:j is 0 or 5?cerulean:Tint(clayWhite,R(.787f,1.18f)));
            Box(0,y-.034f,z-.286f,w,.048f,.031f,i%4==0?brass:waterline);
            foreach(int s in new[]{-1,1})
            {
                Box(s*w*.5f,y-1.81f,z,.581f,4.69f,.568f,tracery);
                Box(s*w*.5f,y+.51f,z,.72f,.091f,.603f,i%3==0?brass:verdigris);
            }
        }
        foreach(int s in new[]{-1,1})
        {
            Beam(P(s*2.369f,.579f,-.15f),P(s*2.369f,3.33f,7.23f),.134f,brass);
            Lantern(P(s*2.463f,.651f,2.51f),1.497f,seaGlass);
        }
    }
    internal void ShaftPost()
    {
        Band(P(0,-2.53f,0),.49f,3.16f,deepSlip,8);
        Band(P(0,.587f,0),.64f,.138f,oldGold,8);
        Band(P(0,.709f,0),.52f,.191f,seaGlass,8);
        Lantern(P(0,.9f,0),1.926f,brass);
        Tumble(P(.317f,.84f,.218f),4,.311f);
    }
    internal void Railings(int sections,float step)
    {
        float start=-sections*.5f*step;
        Box(0,-.343f,.039f,step*sections+.16f,.657f,.417f,deepSlip);
        for(int i=0;i<=sections;i++)
        {
            float x=start+i*step;
            Box(x,-.983f,0,.487f,3.91f,.443f,Tint(tin,R(.839f,1.13f)));
            Box(x,.868f,0,.556f,.133f,.55f,brass);
            Box(x,.996f,0,.587f,.085f,.54f,chalkBlue);
            if(i%2==0)Lantern(P(x,1.028f,0),1.071f,copperGreen);
            if(i==sections)continue;
            Box(x+step*.5f,.63f,0,step,.082f,.122f,oldGold);
            Box(x+step*.5f,.18f,0,step,.126f,.331f,tracery);
            for(int j=0;j<4;j++)Box(x+step*(j+.5f)/4,.411f,0,.247f,.251f,.071f,cerulean,.784f);
        }
    }
    internal void FloodBricks(int length)
    {
        for(int i=-length;i<=length;i++)
        {
            int n=(int)Round(1.43f+1.12f*Sin(i*1.45f)+R(.08f,1.21f));
            for(int row=0;row<n;row++)
            {
                var at=P(i*1.013f,row*.69f-1.081f,0);
                g.Box(at,P(1.004f,.68f,.71f),Tint(tracery,R(.69f,1.32f)),R(-.111f,.091f));
                if(row!=n-1)continue;
                g.Box(at+P(0,.37f,0),P(1.03f,.11f,.911f),cerulean);
                if(i%3==0)Tumble(at+P(0,.421f,.277f),8,.411f);
            }
        }
    }
}
