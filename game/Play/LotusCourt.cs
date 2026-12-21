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
    readonly Node3D[] blooms=new Node3D[2];
    readonly Node3D[] stems=new Node3D[2];
    readonly List<(MeshInstance3D Flower,float Angle,int Zone,float Height)> keel=[];
    readonly ShaderMaterial[] ceramic=new ShaderMaterial[2];
    IEnumerable<string> BowlsOfWater(int wing)
    {
        bool white=wing==1;
        V at=Lake.Cup(wing);
        ceramic[wing]=Glaze();
        stems[wing]=Carve(at,j=>j.LiftingCup(white),tint:ceramic[wing]);
        yield return "see-schale";
        blooms[wing]=Carve(at,j=>j.Votive(white),height:.58f,tint:ceramic[wing]);
        yield return "see-schale";
        var crown=new Joinery(House.Gauges);
        for(int i=0;i<32;i++)
        {
            float a=Tau*i/32;
            var outward=new V(Cos(a),Sin(a));
            var spot=at+outward*13.72f;
            if(Lake.Rim(spot)>-.364f)continue;
            crown.RimCorbel(-a+PI/2,outward,white);
            if(i%2!=1 || Lake.Rim(spot)<-1.11f)continue;
            var lantern=Carve(spot,j=>j.LightHead(white,i),-a+PI/2,-.271f,white?.77f:.86f,ceramic[wing]);
            yield return "see-schale";
            keel.Add((lantern,a,wing,-.271f));
        }
        var teeth=crown.Place(Root);
        teeth.Position=Plumb(at);
        teeth.MaterialOverride=stone;
    }
    void PulseCups(int time,LakeView? view)
    {
        float t=time/60f;
        for(int side=0;side<2;side++)
        {
            var bowl=view?.Wing(side)??default;
            int open=view?.Filled(side)??0;
            float amount=open>0?Mathf.SmoothStep(0,51,time-open):bowl.Moving?.77f:0;
            var n=Lake.Answer(side,bowl);
            float beat=amount*(.42f+.57f*Sin(t*2.7f))*Mathf.SmoothStep(1,10,time-bowl.Begin);
            float turn=side==0?t*.374f:!bowl.Moving?0:bowl.Beat==0?
                .63f*Mathf.SmoothStep(0,22,time-bowl.Begin):.63f+1.89f*Mathf.SmoothStep(0,39,time-bowl.Begin);
            bool receded=bowl.Moving && side==0 && n.Shape==Wake.In;
            float h=receded?-.864f:.591f+.071f*Sin(t*1.94f)+.114f*beat+amount*.273f;
            blooms[side].Position=Plumb(Lake.Cup(side),h);
            blooms[side].Rotation=P(0,turn,0);
            ceramic[side].SetShaderParameter("frost",amount*.96f);
            ceramic[side].SetShaderParameter("lamps",.31f+amount);
        }
        foreach(var (flower,a,zone,h) in keel)
        {
            var v=flower.Position;
            float y=h+.127f*Sin(t*1.89f+a*4.631f);
            if(view?.Filled(zone)>0)y+=.536f;else if(view?.Wing(zone).Moving==true)y+=.273f;
            flower.Position=P(v.X,y,v.Z);
        }
    }
    IEnumerable<string> WestOrchids()
    {
        foreach(string part in BowlsOfWater(0))yield return part;
        RockWall(541,(-54.72f,-6.41f,4.35f,4.71f,6.51f),(-52.63f,-14.23f,4.63f,4.74f,5.33f),
            (-46.9f,-21.86f,4.97f,6.79f,6.88f),(-41.03f,-23.25f,3.376f,5.34f,1.121f),(-49.72f,2.1f,3.87f,4.26f,3.867f));
        yield return "see-west-wand";
        RockWall(704,(-33.68f,-31.37f,4.87f,3.87f,4.13f),(-39.79f,-28.71f,4.16f,5.29f,5.42f),
            (-30.38f,-34.11f,3.48f,3.14f,2.31f),(-23.76f,-36.27f,4.49f,4.91f,2.721f));
        yield return "see-west-wand";
        RockWall(495,(-51.18f,13.68f,6.61f,6.79f,3.18f),(-40.24f,14.4f,5.16f,4.477f,1.61f),
            (-33.66f,14.388f,3.18f,4.87f,.82f),(-39.99f,18.729f,4.36f,5.46f,3.103f));
        yield return "see-west-wand";
        // A garden planted into the old pipe gantry. The western side uses
        // open timber ribs, clusters of gold stamens and arching lily leaves.
        Carve(Lake.At(-43.738f,-17.438f),j=>j.LotusGantry(),.463f,-.21f);
        yield return "see-west";
        Carve(Lake.At(-23.85f,-18.427f),j=>j.ReedClump(),-.771f,-2.36f,1.7f);
        yield return "see-west";
        Carve(Lake.At(-29.83f,-26.91f),j=>j.LostBench(),.745f);
        yield return "see-west";
        Carve(Lake.At(-43.73f,-9.873f),b=>b.SeedPot(),.071f,-.02f,.891f);
        yield return "see-west";
        Carve(Lake.At(-45.76f,-8.833f),b=>b.SeedPot(),-.651f,-.02f,.711f);
        yield return "see-west";
        Carve(Lake.At(-43.79f,-5.27f),b=>b.SeedPot(),.745f,-.02f,.514f);
        yield return "see-west";
        for(int i=0;i<18;i++)
        {
            float a=Tau*i/18;
            var q=Lake.West+new V(Cos(a),Sin(a))*R(15.71f,17.34f);
            if(Lake.Rim(q)>-1.71f)continue;
            Carve(q,b=>{b.RockTrain(i*4);b.ReedClump();},a,-2.354f,R(1.42f,2.17f));
            yield return "see-west";
        }
        Carve(Lake.At(-20.79f,-10.77f),j=>j.SuctionLily(),-.314f,-2.4f,1.31f);
        yield return "see-west";
        Carve(Lake.At(-19.88f,-4.73f),j=>j.SuctionLily(),1.47f,-2.4f,.96f);
        yield return "see-west";
        Carve(Lake.At(-44.11f,2.62f),j=>j.SuctionLily(),-.91f,-2.43f,1.149f);
        yield return "see-west";
        Carve(Lake.At(-40.48f,-18.64f),j=>j.SuctionLily(),.84f,-2.4f,.947f);
        yield return "see-west";
        Carve(Lake.At(-26.79f,10.716f),j=>j.LostBench(),.386f);
        yield return "see-west";
        Carve(Lake.At(-21.61f,6.092f),j=>j.SeedPot(),.38f,.017f,.817f);
        yield return "see-west";
        Carve(Lake.At(-25.26f,-29.73f),j=>j.SeedTable(),.47f,-.069f,.741f);
        yield return "see-west";
        Carve(Lake.At(-14.35f,-23.45f),j=>j.Railings(3,2.1f),.18f,-.23f);
        yield return "see-west";
        Carve(Lake.At(-9.21f,-30.33f),j=>j.SeedPot(),-1.1f,0,.92f);
        yield return "see-west";
    }
}
internal sealed partial class Joinery
{
    internal void LiftingCup(bool white)
    {
        var accent=white?cerulean:verdigris;
        Band(Vector3.Zero,1.42f,.058f,well,32);
        Band(P(0,.054f,0),1.344f,.097f,brass,24);
        Band(P(0,.149f,0),1.306f,.063f,white?chalkBlue:seaGlass,24);
        Band(P(0,.208f,0),1.211f,.019f,accent,24);
        Band(P(0,.224f,0),1.073f,.067f,deepSlip,24);
        Band(P(0,.286f,0),.841f,.031f,waterglass,24);
        for(int i=0;i<12;i++)
        {
            float a=Tau*i/12;
            var rim=P(Cos(a),.238f,Sin(a))*1.17f;
            g.Box(rim,P(.132f,.041f,.131f),i%3==0?opal:oldGold,PI*.25f-a);
        }
    }
    internal void Votive(bool white)
    {
        if(!white)
        {
            WaterPillarBand(Vector3.Zero,-.231f,.115f,.412f,.591f,brass);
            WaterLily(Vector3.Zero,1.61f,0,false);
            g.Ball(P(0,1.144f,0),P(.171f,.317f,.171f),floss,8,4);
        }
        else
        {
            // A missing piece faces along +X and swings to the next beat.
            for(int i=-5;i<5;i++)
            {
                if(i is -1 or 0)continue;
                float a=i*Tau/10,b=a+Tau/10-.031f;
                Vector3 A(float angle,float y,float radius)=>P(Cos(angle)*radius,y,Sin(angle)*radius);
                void Marking(float y,float z,float r,float s,Color c)
                {
                    var n=A((a+b)*.5f,.34f,1);
                    g.Quad(A(a,y,r),A(b,y,r),A(b,z,s),A(a,z,s),c,n);
                    g.Quad(A(a,y,r-.021f),A(b,y,r-.021f),A(b,z,s-.021f),A(a,z,s-.021f),Tint(c,.761f),Vector3.Up-n*.3f);
                }
                Marking(-.136f,.09f,.387f,.822f,cerulean);
                Marking(.09f,.491f,.822f,1.021f,oyster);
                Marking(.491f,.636f,1.021f,1.127f,brass);
                Marking(.636f,.794f,1.127f,1.156f,cerulean);
                Nail(A((a+b)*.5f,.321f,.98f),.087f,brass);
            }
            WaterPillarBand(Vector3.Zero,-.14f,-.072f,.341f,.563f,brass);
            g.Ball(P(0,.479f,0),P(.236f,.318f,.236f),opal,8,6);
        }
    }
    internal void RimCorbel(float yaw,V n,bool white)
    {
        var root=P(n.X,0,n.Y)*13.01f;
        var outward=P(n.X,.08f,n.Y);
        var block=white?chalkBlue:seaGlass;
        g.Box(root+P(0,-1.621f,0),P(.987f,2.37f,1.104f),well,yaw);
        g.Box(root+P(0,-.378f,0),P(1.067f,.351f,1.3f),block,yaw);
        g.Box(root+P(0,-.241f,0),P(1.116f,.079f,1.367f),brass,yaw);
        g.Box(root+P(0,-.138f,0)+outward*.34f,P(.861f,.201f,1.163f),block,yaw);
        g.Box(root+P(0,-.02f,0)+outward*.27f,P(.26f,.049f,.261f),white?cerulean:oldGold,yaw+.785f);
    }
    internal void LightHead(bool white,int n)
    {
        WaterPillarBand(Vector3.Zero,-.052f,.399f,.559f,.48f,white?oyster:seaGlass,8);
        Band(P(0,.379f,0),.566f,.076f,brass,8);
        if(white)
        {
            WaterPillarBand(Vector3.Zero,.451f,.764f,.49f,.376f,cerulean,8);
            g.Ball(P(0,1.047f,0),P(.321f,.516f,.321f),opal,8,4);
            Band(P(0,1.421f,0),.357f,.059f,brass,8);
        }
        else WaterLily(P(0,.456f,0),1.171f,n%4==1?0:2,false);
    }
    internal void SuctionLily()
    {
        Band(P(0,-.11f,0),.351f,2.731f,rind,7);
        for(int i=0;i<7;i++)
        {
            var q=P(Sin(i*Tau/7),0,Cos(i*Tau/7));
            var b=P(0,R(.48f,1.441f),0);
            var head=q*R(1.17f,1.649f)+P(0,R(2.591f,3.971f),0);
            Leaf(b,head,.417f,i%2==0?seedling:greenSlip);
            g.Pole(b,head,.046f,.008f,celadon,4);
        }
        WaterPillarBand(Vector3.Zero,2.54f,2.89f,.464f,.988f,verdigris,9);
        Band(P(0,2.87f,0),1.076f,.084f,brass,9);
        WaterLily(P(0,2.926f,0),2.167f,0,false);
    }
    internal void LotusGantry()
    {
        Box(0,4.338f,0,9.43f,.676f,1.019f,verdigris);
        Box(0,4.644f,.02f,9.596f,.119f,1.17f,oldGold);
        Box(0,4.38f,.537f,9.148f,.18f,.077f,verdigris);
        for(int i=0;i<3;i++)
        {
            float x=-4+i*4;
            WaterPillarBand(P(x,0,0),-2.81f,4.13f,.564f,.433f,silt,10);
            WaterPillarBand(P(x,0,0),3.559f,4.091f,.531f,.779f,tin,10);
            Band(P(x,3.407f,0),.593f,.176f,brass,10);
            if(i<2)
            {
                Arch(P(x+2,2.287f,0),1.671f,.246f,waterline);
                Arch(P(x+2,2.287f,.052f),1.617f,.117f,brass);
                WetChain(P(x+2,2.611f,0),1.56f,.049f);
                Lantern(P(x+2,1.74f,0),1.064f,brass);
            }
            Tumble(P(x,4.69f,.581f),17,1.134f);
            WaterLily(P(x,4.819f,0),1.768f,i%3,false);
        }
        for(int i=-9;i<=9;i++)
        {
            var start=P(i*.512f,4.741f,R(-.329f,.31f));
            var end=start+P(R(-.6f,.68f),R(.824f,1.883f),R(-.88f,.741f));
            Leaf(start,end,R(.217f,.518f),i%2==0?patina:duckweed);
        }
    }
}
