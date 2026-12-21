using System;
using System.Collections.Generic;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    static House Workshop(Ward w)=>w switch
    {
        Ward.Orchard=>House.Mill,Ward.Source=>House.Guild,Ward.Reeds=>House.Inn,_=>House.Herbalist
    };
    readonly List<(V Place,ShaderMaterial Surface)> colours=[];
    ShaderMaterial WallFinish(Joinery detail,V start,V reach,float yaw,float size=1,float reflection=.49f)
    {
        var mesh=detail.Place(world);
        mesh.Rotation=P(0,yaw,0);
        var ink=Dress(mesh,start,false,reflection);
        ink.SetShaderParameter("curb",.19f);
        faces.Add(new(ink,start,size,reach));
        return ink;
    }
    void Ringwall()
    {
        // Run each wall in its own local frame and split the runs on the
        // surveyed openings. At a mill spillway only water passes underneath.
        var corners=Bellvale.Corners;
        for(int i=0;i<corners.Length;i++)
        {
            V a=corners[i],b=corners[(i+1)%corners.Length];
            if(b.X<a.X || b.X==a.X && b.Y<a.Y)(a,b)=(b,a);
            float len=V.Distance(a,b);
            V axis=(b-a)/len;
            float yaw=Atan2(-axis.Y,axis.X);
            var carver=new Joinery(i%3==0?House.Kiln:House.Gauges);
            List<(float X,float Half,bool Channel)> cuts=[];
            foreach(var gate in Bellvale.Gates)
                if(Battle.LineDistance(gate.At,a,b)<.01f)
                    cuts.Add((V.Distance(gate.At,a),gate.Span+1.39f,false));
            if(a.Y==b.Y)
                cuts.Add((Province.River(a.Y)-a.X,1.98f,true));
            cuts.Sort((c,d)=>c.X.CompareTo(d.X));
            float at=1.19f;
            foreach(var cut in cuts)
            {
                carver.Mason(at-len*.5f,cut.X-cut.Half-len*.5f,i);
                if(cut.Channel)carver.Spillway(cut.X-len*.5f);
                at=cut.X+cut.Half;
                if(axis.Y>.99f)
                {
                    // Step down to the near lookout so the crenels do not
                    // bury the watch deck on the way through a side gate.
                    carver.Stairs(at+1.287f-len*.5f);
                    at+=3.082f;
                }
            }
            carver.Mason(at-len*.5f,len*.5f-1.19f,i);
            WallFinish(carver,(a+b)*.5f,V.Abs(b-a)*.5f,yaw,.804f);
        }
        for(int i=0;i<corners.Length;i++)
        {
            var j=new Joinery(House.Gauges);
            j.Flanker(i,false,Ward.City);
            WallFinish(j,corners[i],new(1.7f),(i%4-2)*.13f,.87f);
        }
        // All of the fired-clay tiles share one draw call. The face of
        // each seal lies flush in the road with the symbol upright.
        var tiles=new Joinery(House.Guild);
        foreach(var gate in Bellvale.Gates)
        {
            var ward=gate.Ward;
            foreach(float distance in new[]{4.073f,15.2f,23.091f})
            {
                V stone=gate.Outward*distance;
                if(ward==Ward.Ferns)stone.Y=distance>22?Province.Trail(distance):gate.At.Y*distance/23;
                if(ward==Ward.Orchard && distance==4.073f)stone.X=-3.787f;
                tiles.RouteTile(stone,gate,distance<5?.743f:.998f);
            }
            var east=gate.Outward.X!=0;
            float direction=east?PI*.5f:0;
            foreach(int s in new[]{-1,1})
            {
                var j=new Joinery(Workshop(ward));
                var center=gate.At+gate.Tangent*(gate.Span+1.52f)*s;
                bool low=east && center.Y>gate.At.Y;
                if(low)j.WatchDeck(ward);
                else j.Flanker(s,true,ward);
                var ink=WallFinish(j,center,new(2.2f),s*.17f,low?.77f:.91f);
                if(!low)colours.Add((center,ink));
            }
            var crown=new Joinery(Workshop(ward));
            if(east)crown.LintelBells(gate.Span,ward);
            else crown.CityArch(gate.Span,ward);
            WallFinish(crown,gate.At,new V(east?1.37f:4.7f,east?4.7f:1.55f),direction,1.02f);
        }
        var mosaic=tiles.Place(world);
        Dress(mosaic,default,false,.749f);
        mosaic.Rotation=P(-PI/2,0,0);
        mosaic.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
    }
}

internal sealed partial class Joinery
{
    static readonly Color grout=Paint("54494c",.5f),quartz=Paint("d6bf95",.538f),
        shell=Paint("ead4a6",.528f),sandrock=Paint("b39776",.523f),
        oldwall=Paint("897679",.517f),blueTile=Paint("3b6373",.902f),
        wardcrest=Paint("427e84",.276f),mossy=Paint("526f48",.27f);
    internal void Mason(float from,float to,int side)
    {
        float run=to-from,center=(from+to)*.5f;
        if(run<.01f)return;
        float cap=2.363f;
        if(run<1.6f)
        {
            Box(center,1.176f,0,run+.09f,2.4f,1.147f,oldwall);
            Box(center,2.41f,0,run+.14f,.155f,1.264f,sandrock);
            return;
        }
        Box(center,1.18f,0,run+.06f,2.368f,.998f,grout);
        // Courses are broken at irregular intervals, with a damp basalt foot.
        for(int j=0;j<7;j++)
        {
            float x=from;
            float y=j*.337f+.162f;
            int k=0;
            while(x<to)
            {
                float w=k++==0 && j%2==1?.321f:R(.537f,1.059f);
                if(x+w>to-.3f)w=to-x;
                float z=(j==0?.685f:j==1?.608f:.553f)+R(-.024f,.024f);
                Color core=j==0?slate:j==1?oldwall:j==2?sandrock:j==6?lintel:j%2==0?quartz:chalk;
                var shade=Tint(core,R(.823f,1.098f));
                if(x+w==x)break;
                float u=x+w*.5f;
                Box(u,y,0,w-.017f,.321f,z*2,shade,R(-.012f,.012f));
                if(j>0 && j<6)
                    Box(u,y+.143f,0,w-.062f,.016f,z*2+.009f,Tint(shade,1.083f));
                if(j==1 && R(0,1)<.25f)
                {
                    var q=P(u,.23f,z+.08f);
                    for(int t=0;t<6;t++)
                    {
                        var leaf=q+P(R(-.26f,.26f),R(-.19f,.03f),R(-.08f,.068f));
                        Leaf(leaf,leaf+P(R(-.2f,.2f),R(.168f,.577f),R(.044f,.19f)),.094f,t==0?leaves:mossy);
                    }
                }
                x+=w;
            }
        }
        Box(center,2.126f,0,run,.123f,1.31f,sandrock);
        Box(center,2.213f,0,run,.074f,1.361f,oldwall);
        Box(center,cap,0,run,.233f,1.327f,slate);
        int pieces=(int)Round(run/.63f);
        for(int j=0;j<pieces;j++)
        {
            float x=from+run*(j+.5f)/pieces;
            float y=cap+R(.127f,.186f);
            var tile=Tint(j%3==0?blueTile:slate,R(.87f,1.12f));
            Box(x,y,0,run/pieces-.009f,.156f,R(1.401f,1.525f),tile,R(-.031f,.031f));
            Box(x,y+.051f,.719f,run/pieces-.035f,.047f,.084f,Tint(tile,1.362f));
            if((side+j)%7==1)Tumble(P(x,y+.06f,.76f),5+j%5,R(-.061f,.063f));
            if(j%2==1)
            {
                float n=R(.414f,.632f);
                for(int s=-1;s<2;s+=2)
                {
                    Box(x,y+.272f,s*.427f,n,.402f,.326f,sandrock);
                    Box(x,y+.514f,s*.427f,n+.157f,.11f,.436f,slate);
                    Box(x,y+.6f,s*.427f,n+.061f,.069f,.38f,oldwall);
                }
            }
        }
        int count=(int)Round(run/4.69f);
        for(int i=0;i<count;i++)
        {
            float x=from+(i+.63f)*run/count;
            Box(x,.436f,0,.79f,.89f,1.592f,oldwall);
            Box(x,.851f,0,.821f,.13f,1.66f,lintel);
            Box(x,1.48f,0,.517f,1.169f,1.44f,sandrock);
            Box(x,1.903f,0,.636f,.217f,1.558f,lintel);
            Box(x,2.018f,0,.716f,.103f,1.608f,slate);
            foreach(int s in new[]{-1,1})
            {
                Box(x,1.46f,.725f*s,.353f,.337f,.049f,ash,.7854f);
                Box(x,1.46f,.758f*s,.233f,.24f,.033f,i==0?brass:blueTile,.7854f);
                if(i==0)Nail(P(x,1.46f,.806f*s),.051f,straw);
            }
            if(i%2==1)Tumble(P(x-.177f,1.91f,.815f),8,-.028f);
        }
    }

    internal void Stairs(float from)
    {
        for(int i=0;i<6;i++)
        {
            float x=from+i*.312f,h=1.34f+i*.211f;
            Box(x,h*.5f,0,.32f,h,1.139f,i%2==1?oldwall:lintel);
            Box(x,h+.031f,0,.309f,.123f,1.302f,i%2==1?slate:blueTile);
            Box(x-.132f,h+.094f,0,.026f,.011f,1.282f,quartz);
            if(i%2==0)
            {
                for(int s=-1;s<2;s+=2)
                    Box(x,h+.191f,.573f*s,.418f,.43f,.217f,sandrock);
            }
        }
        Tumble(P(from+1.333f,2.273f,.721f),13,.018f);
    }

    internal void Spillway(float x)
    {
        // A shallow vault with an actual soffit. The mill stream remains
        // visible between the bars right through the wall.
        const float span=2.09f;
        const int n=15;
        Vector3 Key(int i,float radial,float z)
        {
            float a=PI*i/n;
            return P(x+Cos(a)*(span+radial),.038f+Sin(a)*(1.427f+radial),z);
        }
        for(int j=0;j<n;j++)
        {
            var a=Key(j,0,.737f);var b=Key(j+1,0,.737f);
            var c=Key(j,.527f,.737f);var d=Key(j+1,.527f,.737f);
            var back=P(0,0,-1.474f);
            var pigment=Tint(j==7?shell:sandrock,R(.844f,1.123f));
            g.Quad(a,b,d,c,pigment,Vector3.Back);
            g.Quad(a+back,b+back,d+back,c+back,pigment,Vector3.Forward);
            g.Quad(a,b,b+back,a+back,oldwall,Vector3.Down);
            g.Quad(c,d,d+back,c+back,oldwall,Vector3.Up);
            float h=2.19f-Min(c.Y,d.Y);
            if(Abs((c.X+d.X)*.5f-x)<2.205f)Box((c.X+d.X)*.5f,2.19f-h*.5f,0,Abs(c.X-d.X)+.02f,h,1.051f,lintel);
        }
        for(int i=-5;i<=5;i++)
        {
            float u=i*.344f,h=Sqrt(1-u*u/(span*span))*1.56f;
            Box(x+u,h*.5f,0,.079f,h,.081f,ash);
        }
        Box(x,.52f,0,4,.087f,.118f,ash);
        Box(x,2.221f,0,4.145f,.226f,1.337f,slate);
        Box(x,2.36f,0,4.195f,.094f,1.4f,quartz);
        for(int i=-2;i<=2;i++)
            Box(x+.816f*i,2.486f,0,.794f,.155f,1.486f,Tint(blueTile,R(.88f,1.116f)));
        for(int s=-1;s<2;s+=2)
        {
            Tumble(P(x+1.86f*s,2.494f,.769f),15,.02f*s);
            Lantern(P(x+1.61f*s,2.53f,0),.82f,blueTile);
        }
    }
}
