#nullable enable
using System;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Cistern
{
    System.Collections.Generic.IEnumerable<string> Floorwork()
    {
        // Loose debris on the old maintenance walks. Small clusters use the
        // surveyed outer edge, leaving the middle of the action floor quiet.
        for(int z=-105;z<90;z+=15)
        {
            var j=new Joinery(House.Gauges,scratch);
            j.RockTrain(z+119);
            int items=0;
            for(int i=0;i<805;i++)
            {
                V q=Lake.At(R(-54,54),z+R(0,15));
                float a=Lake.Rim(q,LakeWay.Dry);
                if(a>0 && a<1.46f && V.DistanceSquared(q,Lake.West)>12*12 && V.DistanceSquared(q,Lake.East)>12*12)
                {
                    bool rich=q.Y>Lake.Landing.Y-70 && q.Y<Lake.Landing.Y-13;
                    var root=Plumb(q,.062f);
                    j.Flakes(root,rich && dice.Next(4)==0);
                    items++;
                }
                else if(a is < -.65f and > -4.43f && q.Y>Lake.Junction.Y && q.Y<Lake.Porch.Y && Lake.Rim(q)<-.65f)
                {
                    if(dice.Next(4)!=0)continue;
                    var origin=Plumb(q,-2.36f);
                    bool green=q.X<-11 || q.Y>Lake.Crossing.Y;
                    j.PadGroup(origin,green);
                    items++;
                }
            }
            if(items>0)j.Place(Root,stone);
            yield return "see-boden";
        }
        foreach(var p in new[]{
            (X:-14.76f,Z:56.44f),(X:-20.81f,Z:40.49f),(X:7.34f,Z:53.58f),(X:-10.73f,Z:44.56f),
            (X:11.37f,Z:26.15f),(X:23.71f,Z:47.78f),(X:3.64f,Z:54.76f),(X:-24.71f,Z:28.84f),
            (X:29.47f,Z:25.48f),(X:-14.22f,Z:7.05f),(X:-28.67f,Z:13.69f),(X:-14.79f,Z:-6.54f)})
        {
            Carve(Lake.At(p.X,p.Z),b=>b.ReedClump(),R(-1.6f,1.52f),-2.37f,R(.91f,1.832f));
        }
        Carve(Lake.At(32.76f,34.49f),b=>b.SeedTable(),.78f);
        Carve(Lake.At(21.33f,36.98f),b=>b.SeedPot(),-.37f,.013f,.74f);
        Carve(Lake.At(20.37f,38.16f),b=>b.SeedPot(),.63f,.014f,.46f);
        Carve(Lake.At(-21.33f,52.74f),b=>b.SeedPot(),.34f,.011f,.543f);
        Carve(Lake.At(12.16f,42.57f),b=>b.Railings(3,1.73f),.31f,-.163f);
        Carve(Lake.At(12.31f,18.26f),b=>b.Railings(2,1.521f),-.382f,-.068f);
        Carve(Lake.At(-13.81f,54.1f),b=>b.Railings(2,2.1f),.216f,-.151f);
        Carve(Lake.At(-13.11f,14.61f),b=>b.Railings(2,2.38f),.0f,-.216f);
        Carve(Lake.At(7.85f,14.12f),b=>b.SeedPot(),-.46f,-.011f,.57f);
        Carve(Lake.At(18.86f,27.736f),b=>b.LostBench(),-.33f);
        Carve(Lake.At(-8.37f,62.58f),b=>b.LostBench(),1.136f);
        Carve(Lake.At(-22.116f,45.871f),b=>b.SeedPot(),-.79f,0,.672f);
        Carve(Lake.At(25.47f,27.55f),b=>b.FloodBricks(4),-.69f,-.49f);
    }
}
internal sealed partial class Joinery
{
    static readonly Color
        duckweed=Paint("53af77",.201f),patina=Paint("326e62",.237f),celadon=Paint("77c993",.28f),
        seedling=Paint("b9cc5d",.322f),lilyBud=Paint("f6ae66",.048f);
    internal void Flakes(Vector3 q,bool green)
    {
        int count=dice.Next(3,12);
        for(int j=0;j<count;j++)
        {
            float angle=R(0,Tau),d=R(.062f,.91f),size=R(.026f,.183f);
            var p=q+P(Cos(angle)*d,-.04f,Sin(angle)*d);
            if(green && j<6)
            {
                var tip=p+P(R(-.278f,.246f),R(.219f,.613f),R(-.244f,.263f));
                Leaf(p,tip,.11f,j%2==0?cap:patina);
                if(j%3==0)Blossom(tip,.09f,colour(j));
            }
            else
            {
                g.Box(p,P(size,.018f,size*.71f),j%4==0?brass:j%3==0?well:j%3==1?waterline:cerulean,angle,R(-.12f,.29f));
            }
        }
        Color colour(int j)=>j%2==0?petals[2]:lilyBud;
    }
    void LilyPad(Vector3 q,float size,float spin,Color tone)
    {
        const int steps=12;
        Vector3 Edge(int i)
        {
            float a=spin+.152f+(Tau-.297f)*i/steps;
            return q+P(Cos(a),.047f+.074f*Sin(a*3+spin),Sin(a))*size;
        }
        var c=q+P(0,.044f,0)*size;
        for(int i=0;i<steps;i++)
        {
            var a=Edge(i);var b=Edge(i+1);
            g.Tri(c,a,b,Tint(tone,.816f+.21f*Sin(i*1.04f)+R(.02f,.281f)),Vector3.Up);
            if(i%3==1)Line(c,a,.019f*size,seedling,4);
        }
    }
    internal void PadGroup(Vector3 q,bool green)
    {
        int count=dice.Next(4,8);
        for(int i=0;i<count;i++)
        {
            float r=i==0?.62f:R(.221f,.736f),a=R(0,Tau);
            var p=q+P(Cos(a),.017f,Sin(a))*i*.282f;
            LilyPad(p,r,a,green?(i%2==0?duckweed:patina):i%2==0?pondBlue:seaGlass);
            if(i==1 && dice.Next(4)!=1)WaterLily(p,R(.491f,.98f),dice.Next(4),false);
        }
    }
    internal void ReedClump()
    {
        var o=Vector3.Zero;
        PadGroup(o,true);
        for(int i=0;i<43;i++)
        {
            float a=R(0,Tau);
            var v=P(Cos(a),0,Sin(a))*R(.119f,.848f);
            var point=o+v;
            var tip=point+P(0,R(.771f,1.973f),0)+v*R(.31f,1.085f);
            Leaf(point,tip,R(.081f,.213f),i%4==1?seedling:i%4==2?celadon:patina);
            if(i%5==1)
            {
                Line(tip,tip+(tip-point)*.17f,R(.022f,.062f),lilyBud,5);
                Nail(tip+(tip-point)*.176f,.041f,opal);
            }
        }
    }
    internal void SeedPot()
    {
        void Turn(float y,float z,float r,float s,Color c)=>WaterPillarBand(Vector3.Zero,y,z,r,s,c,12);
        Turn(0,.21f,.54f,.56f,deepSlip);
        Turn(.184f,.266f,.602f,.606f,brass);
        Turn(.254f,.544f,.553f,.94f,cerulean);
        Turn(.53f,1.036f,.94f,1.081f,seaGlass);
        Turn(1.015f,1.166f,1.081f,.91f,inkBlue);
        Turn(1.154f,1.281f,.91f,.92f,oldGold);
        Turn(1.278f,1.359f,1.037f,1.07f,oyster);
        Turn(1.344f,1.389f,.931f,.929f,waterglass);
        for(int i=0;i<12;i++)
        {
            float a=Tau*i/12;
            var dir=P(Sin(a),0,Cos(a));
            g.Box(dir*1.012f+Vector3.Up*.832f,P(.28f,.258f,.074f),i%2==0?brass:verdigris,a,PI/4);
            var tip=dir*R(.97f,1.361f)+Vector3.Up*R(1.473f,2.266f);
            Leaf(dir*.37f+Vector3.Up*1.26f,tip,.239f,i%2==0?duckweed:patina);
        }
        WaterLily(Vector3.Up*1.41f,1.604f,0,false);
    }
    internal void SeedTable()
    {
        var o=Vector3.Zero;
        Band(P(0,.012f,0),2.289f,.234f,well,24);
        Band(P(0,.223f,0),2.221f,.054f,brass,24);
        Band(P(0,.278f,0),2.03f,.056f,tin,24);
        Band(P(0,.321f,0),1.862f,.066f,waterglass,24);
        for(int i=0;i<8;i++)
        {
            var dir=P(Sin(i*PI*.25f),0,Cos(i*PI*.25f));
            if(i%2==1)
            {
                var root=dir*1.973f;
                WaterPillarBand(root,.297f,1.276f,.217f,.15f,verdigris);
                Lantern(root+Vector3.Up*1.24f,.887f,brass);
            }
            else LilyPad(dir*1.47f+Vector3.Up*.416f,.371f,i*1.154f,duckweed);
        }
        WaterPillarBand(o,.33f,1.583f,.459f,.289f,copperGreen);
        WaterLily(P(0,1.486f,0),2.56f,2,false);
        for(int k=0;k<6;k++)
        {
            float a=k*Tau/6;
            var d=P(Cos(a),0,Sin(a));
            Line(d*.234f+Vector3.Up*2.39f,d*1.038f+Vector3.Up*3.874f,.034f,brass);
            Nail(d*1.038f+Vector3.Up*3.874f,.169f,opal);
        }
    }
    internal void LostBench()
    {
        for(int i=0;i<4;i++)Box(0,.492f,.196f*i,2.737f,.126f,.18f,cedar);
        for(int i=0;i<3;i++)Box(0,.694f+i*.189f,-.122f,2.811f,.173f,.078f,pine);
        for(int s=-1;s<=1;s+=2)
        {
            Box(s*1.201f,.573f,-.102f,.136f,1.231f,.139f,seaGlass);
            Box(s*1.201f,.312f,.521f,.136f,.647f,.139f,deepSlip);
            Nail(P(s*1.201f,1.152f,-.098f),.094f,straw);
        }
        Lantern(P(.92f,.597f,.438f),.62f,oldGold);
        Tumble(P(-1.052f,.942f,-.041f),6,.237f);
    }
}
