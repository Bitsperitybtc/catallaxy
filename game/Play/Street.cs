using System;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    static readonly (V,float,float,House)[] spans=Array.ConvertAll(Bellvale.Bridges,
        b=>(b.At,b.Length,b.HalfWidth*2+(b.Id switch{"market"=>.26f,"south-bank"=>.20f,"otters"=>.27f,_=>.23f}),
            b.Id switch{"market" or "gauge"=>House.Mill,"south-bank" or "reed"=>House.Herbalist,
                "willow" or "ruins"=>House.Guild,_=>House.Lodge}));
    static readonly (V,int)[] hedges=[
        (new(-23.73f,-4.27f),2),(new(1.43f,-6.69f),2),(new(12.13f,-6.69f),4),
        (new(14,5.3f),6),(new(28,-6.6f),4),(new(39,7),7),(new(68,-6.15f),4),(new(82,-6.15f),5)];
    static readonly V[] streetLights=[new(-3,-6),new(1,-6.5f),new(10,-6),new(12,5),new(-3.1f,6.38f),new(27,4)];
    static readonly V[] directions=[new(11.9f,-4.21f),new(24,2.24f),new(44,-1.84f),new(118,-1.9f)];

    void Street()
    {
        for(int area=0;area<3;area++)
        {
            var carver=new Joinery(area==0?House.Mill:House.Lodge);
            bool Here(V v)=>area==(v.X<28?0:v.X<67?1:2);
            foreach(var pos in streetLights)if(Here(pos))carver.LampPost(Clearing.Ground(pos),1.766f);
            foreach(var pos in directions)if(Here(pos))carver.Directions(Clearing.Ground(pos));
            foreach(var (where,boards) in hedges)if(Here(where))carver.Hedge(Clearing.Ground(where),boards);
            var paintwork=Dress(carver.Place(world),default,false,.126f);
            paintwork.SetShaderParameter("curb",.235f);
            faces.Add(new(paintwork,new V(area==0?1:area==1?47:94,0),.602f,new V(29,9)));
        }
    }
}

internal sealed partial class Joinery
{
    internal MeshInstance3D Place(Node3D owner,Material? tint=null)=>g.Build(owner,true,tint);
    internal void Hedge(Vector3 start,int n)
    {
        for(int i=0;i<=n;i++)
        {
            float x=start.X+1.34f*i,z=start.Z;
            var p=P(x,.04f,z);
            float h=R(.844f,1.103f);
            float roll=R(-.063f,.063f);
            var col=Tint(cedar,R(.82f,1.164f));
            var top=p+P(-Sin(roll)*h,h,0);
            g.Box((p+top)*.5f,P(.182f,h+.116f,.19f),col,0,roll);
            g.Box(p+P(0,.069f,0),P(.236f,.237f,.22f),brick,0,roll);
            g.Box(top,P(.228f,.096f,.218f),walnut,0,roll);
            g.Box(top+P(0,.043f,0),P(.201f,.052f,.213f),oak,0,roll);
            g.Box(top+P(0,-.078f,0),P(.199f,.043f,.204f),slate,0,roll);
            for(int j=0;j<2;j++)
            {
                float y=j==0?.331f:.691f;
                Nail(P(x-Sin(roll)*y,y,z+.21f),.029f,ash);
                if(i==n)continue;
                float angle=R(-.043f,.043f);
                Box(x+.67f,y,z+.149f,1.368f,.151f,.091f,col,angle);
                Box(x+.67f,y+.062f,z+.167f,1.361f,.032f,.071f,oak,angle);
                Box(x+.67f,y-.067f,z+.167f,1.372f,.019f,.062f,Tint(shaft,.867f),angle);
            }
            if(i%3==0 || i==n)
            {
                for(int j=0;j<2;j++)
                {
                    var q=p+P(R(-.163f,.16f),R(.523f,.832f),.229f);
                    Tumble(q,4,R(-.042f,.063f));
                }
                for(int j=0;j<14;j++)
                {
                    var q=p+P(R(-.214f,.217f),.014f,R(-.147f,.292f));
                    Leaf(q,q+P(R(-.226f,.316f),R(.178f,.583f),R(.035f,.289f)),.094f,Tint(leaves,R(.71f,1.177f)));
                }
            }
        }
    }

    internal void LampPost(Vector3 p,float height)
    {
        var slateBase=Tint(slate,1.069f);
        Band(p,.254f,.123f,slateBase,8);
        Band(p+P(0,.099f,0),.21f,.207f,brick,8);
        Band(p+P(0,.289f,0),.225f,.072f,lintel,8);
        g.Pole(p+P(0,.344f,0),p+P(0,.482f,0),.217f,.131f,slateBase,8);
        g.Pole(p+P(0,.421f,0),p+P(0,height,0),.11f,.081f,walnut,8);
        var end=p+P(0,height,0);
        foreach(float d in new[]{.462f,.591f,height-.171f,height-.086f})
            Band(p+P(0,d,0),.128f,.042f,brass);
        g.Pole(end-P(0,.104f,0),end,.134f,.256f,shaft,8);
        Lantern(end,1.075f,russet);
        for(int i=0;i<5;i++)
        {
            var q=p+P(R(-.164f,.171f),.01f,R(.1f,.262f));
            Leaf(q,q+P(R(-.191f,.213f),R(.167f,.353f),.129f),.069f,leaves);
        }
    }

    internal void Directions(Vector3 at)
    {
        Band(at,.237f,.201f,slate,8);
        Band(at+P(0,.202f,0),.167f,.093f,brick,8);
        g.Pole(at,at+P(0,2.112f,0),.129f,.081f,shaft,6);
        for(int i=0;i<2;i++)
        {
            int side=i==0?1:-1;
            var center=at+P(.21f*side,1.586f-i*.437f,.117f);
            g.Box(center,P(1.261f,.383f,.108f),walnut);
            g.Box(center+P(0,0,.053f),P(1.247f,.337f,.06f),i==0?crest:Paint("326367",.241f));
            g.Box(center+P(.628f*side,0,.021f),P(.259f,.263f,.148f),walnut,0,.785f);
            g.Box(center+P(.59f*side,0,.046f),P(.216f,.215f,.126f),brass,0,.785f);
            var c=center+P(.112f*side,0,.109f);
            if(side>0)
            {
                // Three summits on the road to the pass.
                for(int j=0;j<3;j++)
                {
                    var q=c+P(.138f*(j-1),-.093f,0);
                    g.Tri(q-P(.134f,0,0),q+P(.131f,0,0),q+P(0,j==1?.211f:.171f,0),silk,Vector3.Back);
                }
            }
            else
            {
                // The river and the windmill on the way home.
                for(int j=0;j<2;j++)
                {
                    var d=P(.101f,(j==0?1:-1)*.095f,0);
                    Line(c-d,c+d,.028f,silk);
                    Line(c+d*.2f,c+d,.044f,straw);
                }
                Line(c+P(-.273f,-.11f,0),c+P(.283f,-.11f,0),.018f,silk);
            }
            Nail(c-P(.334f*side,0,0),.034f);
        }
        Band(at+P(0,1.887f,0),.121f,.056f,brass,8);
        Nail(at+P(0,2.113f,0),.102f);
        Tumble(at+P(-.312f,1.097f,.192f),6,.064f);
    }
}
