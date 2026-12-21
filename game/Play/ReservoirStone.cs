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
    ShaderMaterial stone=null!;
    readonly List<ShaderMaterial> carvings=[];
    readonly Vector2[] guests=new Vector2[12];
    readonly List<(Node3D Body,LakeWay Wing)> walkways=[];
    // Godot copies the arrays on upload. Reuse that space across the
    // hundreds of independent carvings, then give it back after assembly.
    Geometry scratch=new();
    MeshInstance3D Carve(V at,Action<Joinery> build,float yaw=0,float height=0,float scale=1,ShaderMaterial? tint=null)
    {
        var tool=new Joinery(House.Gauges,scratch);
        build(tool);
        var mesh=tool.Place(Root,tint??stone);
        mesh.Position=Plumb(at,height);
        mesh.Rotation=P(0,yaw,0);
        mesh.Scale=Vector3.One*scale;
        return mesh;
    }
    ShaderMaterial Glaze()
    {
        var m=Brush("porcelain");
        carvings.Add(m);
        return m;
    }
    IEnumerable<string> BuildGarden()
    {
        stone=Glaze();
        for(int i=0;i<Lake.Piers.Length;i++)
        {
            var pier=Lake.Piers[i];
            float z=pier.At.Y-Lake.Level;
            bool high=z is < -33 and >-49 or >59 or >38 and <45;
            bool snapped=!high && i%4==0;
            float tall=high?R(5.58f,7.81f):snapped?R(1.08f,2.39f):R(3.43f,5.08f);
            var col=Carve(pier.At,b=>b.WaterPillar(pier.Radius,tall,i,snapped),PI*(i%4)*.5f);
            if(z< -82)walkways.Add((col,LakeWay.Overflow));
            yield return "see-saeule";
        }
        Carve(Lake.Exit,b=>b.OutflowArch(true),0,-.007f);
        Carve(Lake.Chime,b=>b.ChimeGarden(),0,0);
        yield return "see-glocke";
        foreach(string part in GardenCliffs())yield return part;
        foreach(string part in WestOrchids())yield return part;
        foreach(string part in PaleReef())yield return part;
        foreach(string part in TideGate())yield return part;
        foreach(string part in ForgottenBell())yield return part;
        foreach(string part in Overhead())yield return part;
        foreach(string part in Floorwork())yield return part;
        RaisePearls();yield return "see-tropfen";
        WriteSigns();yield return "see-ringe";
        MakeCrest();yield return "see-flut";
        foreach(string part in PrepareQueen())yield return part;
        while(cliffs.Count>0)yield return "see-fels-ende";
        scratch=null!;
    }

    partial void Airborne(V at,int time,LakeView? view);
    partial void ScrollWaves(V at,int time,LakeView? view);
    partial void Illuminate(V viewer,int time,LakeView? view)
    {
        guests[0]=Local(viewer);
        int n=1;
        foreach(var u in world.Sim.Actors)
        {
            if(u==world.Hero || !u.Alive || u.Hidden || !Lake.Below(u.At) || V.DistanceSquared(viewer,u.At)>32*32)continue;
            if(n<guests.Length)guests[n]=Local(u.At);
            n++;
        }
        foreach(var material in carvings)
        {
            material.SetShaderParameter("occupied",n);
            material.SetShaderParameter("people",guests);
        }
        foreach(var (body,wing) in walkways)
            body.Visible=view?.Water.Flows(wing,time)==true;
        PulseCups(time,view);Swim(viewer,time);Airborne(viewer,time,view);ScrollWaves(viewer,time,view);
    }
}

internal sealed partial class Joinery
{
    static readonly Color
        deepSlip=Paint("203655",.521f),shellBlue=Paint("486789",.518f),waterline=Paint("729293",.524f),
        cerulean=Paint("2d6c92",.417f),manganese=Paint("776688",.518f),verdigris=Paint("3f8677",.492f),
        innerFire=Paint("ffc261",.073f),opal=Paint("a4fff2",.064f),pomegranate=Paint("b45253",.291f),
        floss=Paint("ffdba7",.046f),dew=Paint("74d5ff",.061f),rind=Paint("304f59",.357f),
        underside=Paint("161d38",.503f),seaGlass=Paint("43959c",.443f),well=Paint("284965",.51f);
    void WaterPillarBand(Vector3 center,float y,float end,float radius,float top,Color color,int segments=12)
        =>g.Pole(center+Vector3.Up*y,center+Vector3.Up*end,radius,top,color,segments);

    internal void WaterPillar(float r,float h,int style,bool broken)
    {
        var o=Vector3.Zero;
        bool high=h>5;
        void G(float y,float t,float u,float v,Color c,int n=12)=>WaterPillarBand(o,y,t,u*r,v*r,c,n);
        var c=style%4==0?seaGlass:style%4==1?cerulean:style%4==2?copperGreen:inkBlue;
        G(-2.87f,-.21f,1.141f,.91f,well,10);
        G(-2.22f,-2.11f,1.16f,1.15f,verdigris);
        G(-1.152f,-.829f,1.112f,1.213f,inkBlue);
        G(-.891f,-.801f,1.225f,1.19f,brass);
        G(-.581f,.191f,1.081f,1.081f,tin,8);
        G(.187f,.279f,1.045f,.999f,silt,8);
        G(.279f,.34f,1.041f,1.04f,brass);
        G(.316f,.47f,1.063f,.981f,chalkBlue);
        G(.468f,.638f,.973f,.719f,tracery);
        G(.611f,.693f,.839f,.871f,oldGold);
        G(.691f,.741f,.912f,.912f,straw);
        G(.723f,h,.732f,.708f,deepSlip);
        float start=.759f;
        int layers=Math.Max(1,(int)Ceiling((h-start)/1.313f));
        for(int i=0;i<layers;i++)
        {
            float y=start+i*(h-start)/layers,t=y+(h-start)/layers;
            G(y,t-.015f,.739f,.73f,Tint(i%3==style%3?waterline:chalkBlue,R(.881f,1.115f)));
            if(high && i==layers-2)
            {
                G(t-.251f,t-.14f,.788f,.779f,c);
                G(t-.172f,t-.096f,.794f,.802f,brass);
                G(t-.083f,t+.084f,.835f,.827f,c);
            }
        }
        for(int i=0;i<6 && h>1.3f;i++)
        {
            float a=i*Tau/6;var normal=P(Sin(a),0,Cos(a));var q=normal*(r*.717f);
            g.Box(q+Vector3.Up*(h+.743f)*.5f,P(.296f*r,h-.75f,.074f),c,a);
            g.Box(q+Vector3.Up*(h+.742f)*.5f+normal*.037f,P(.044f,h-.75f,.049f),brass,a);
            if(h<1.8f)continue;
            float at=(i%2==0?.928f:h-.402f);
            g.Box(q+Vector3.Up*at+normal*.053f,P(.257f,.25f,.074f)*r,brass,a,.7854f);
            Nail(q+Vector3.Up*at+normal*.12f,.079f*r,i%2==0?cerulean:opal);
        }
        if(broken)
        {
            for(int i=0;i<5;i++)
            {
                var drop=P(R(-.38f,.44f)*r,h+.02f,R(-.33f,.377f)*r);
                g.Ball(drop,P(.318f*r,R(.21f,.48f),.31f*r),i%2==0?chalkBlue:silt,5,3);
            }
            Tumble(P(.11f,h+.24f,.2f),7,.31f);
            return;
        }
        G(h-.29f,h-.192f,.81f,.81f,c);
        G(h-.189f,h-.13f,.83f,.84f,oldGold);
        G(h-.132f,h,.812f,.902f,brass);
        G(h,h+.313f,.869f,1.209f,tracery);
        G(h+.304f,h+.422f,1.224f,1.311f,inkBlue,8);
        G(h+.416f,h+.557f,1.354f,1.361f,chalkBlue,8);
        G(h+.551f,h+.596f,1.371f,1.378f,brass,8);
        if(high)
        {
            G(h+.598f,h+1.052f,1.196f,1.217f,c,8);
            G(h+1.043f,h+1.33f,1.224f,1.451f,tin);
            G(h+1.318f,h+1.438f,1.49f,1.49f,copperGreen);
            Tumble(P(-r*.795f,h+.771f,.68f*r),8,.43f);
        }
        else
        {
            G(h+.597f,h+.713f,1.194f,.53f,c,8);
            G(h+.711f,h+.892f,.496f,.36f,oldGold);
            g.Ball(P(0,h+1.156f,0),P(.284f,.377f,.284f)*r,style%3==0?dew:innerFire,10,5);
            G(h+1.457f,h+1.622f,.36f,.118f,brass);
            G(h+1.614f,h+1.968f,.097f,.026f,waterglass);
        }
        if(style%3!=1)Tumble(P(.26f*r,h+.446f,r*1.074f),6,.57f);
    }

    internal void OutflowArch(bool shaftSide)
    {
        float s=shaftSide?-1:1;
        foreach(int sign in new[]{-1,1})
        {
            var q=P(2.899f*sign,0,-s*.674f);
            g.Box(q+Vector3.Up*1.5f,P(1.16f,3.718f,1.258f),tracery);
            for(int i=0;i<4;i++)
                g.Box(q+Vector3.Up*(.361f+i*.855f),P(1.291f,.14f,1.384f),i==0?brass:silt);
            Line(q+P(-.41f*sign,.14f,.64f),q+P(-.41f*sign,3.77f,.64f),.117f,copperGreen);
            Tumble(q+P(0,3.532f,.456f),7,.44f);
        }
        var anchor=P(0,2.887f,-s*.68f);
        Arch(anchor,2.323f,.771f,chalkBlue,19);
        Arch(anchor+Vector3.Back*.166f,2.357f,.195f,brass,19);
        Arch(anchor+Vector3.Back*.21f,2.532f,.256f,inkBlue,19);
        Arch(anchor+Vector3.Back*.334f,2.783f,.143f,copperGreen,19);
        Arch(anchor+Vector3.Back*.18f,2.896f,.148f,oldGold,19);
        var q0=anchor+P(0,2.896f,.456f);
        g.Box(q0,P(1.234f,1.234f,.529f),brass,0,.7854f);
        g.Box(q0+Vector3.Back*.082f,P(1.102f,1.102f,.467f),inkBlue,0,.7854f);
        BellBloom(q0+P(0,-.004f,.411f),.71f);
    }

    internal void ChimeGarden()
    {
        Band(P(0,0,0),1.31f,.08f,deepSlip,24);
        Band(P(0,.071f,0),1.19f,.032f,brass,24);
        Band(P(0,.091f,0),1.131f,.027f,seaGlass,24);
        for(int i=0;i<8;i++)
        {
            float a=Tau*i/8f;
            Nail(P(Sin(a),.128f,Cos(a)),.067f,innerFire);
        }
        WaterPillarBand(Vector3.Zero,.121f,.431f,.843f,.382f,oldGold);
        WaterPillarBand(Vector3.Zero,.429f,.571f,.38f,.398f,brass);
        BellBloom(P(0,1.277f,0),1.18f);
        for(int i=0;i<4;i++)
        {
            float a=Tau*i/4f+.37f;
            var root=P(Sin(a)*.66f,.156f,Cos(a)*.66f);
            var head=P(Sin(a)*1.163f,R(.359f,.668f),Cos(a)*1.163f);
            Leaf(root,head,.179f,poolGreen);Nail(head,.071f,opal);
        }
    }
}
