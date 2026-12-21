using System;
using static System.MathF;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    void Mechanisms(V hero,int tick)
    {
        if(world.View?.People.Arena is not {Fort:{} keep} war || !world.InMatch)
        {
            if(cart!=null)cart.Visible=false;
            for(int i=0;i<2;i++)
            {
                occupation[i].Visible=false;
                standards[i].Visible=true;standards[i].Scale=Vector3.One;
                drums[i].Rotation=default;
            }
            return;
        }
        if(cart==null)BuildRam();
        cart!.Visible=true;
        var pos=Siege.Cart(keep.Ram)-War.Center;
        if(war.Id!=escorted || Abs(pos.X-travel)>.134f || keep.Push<=keep.Stop)travel=pos.X;
        else travel=Mathf.Lerp(travel,pos.X,.48f);
        escorted=war.Id;
        float distance=travel+56.7f;
        int age=keep.RamAt<0?-1:tick-war.Start-keep.RamAt;
        float strike=age>=0?Exp(-age*.059f)*Sin(age*.353f):0;
        float wheel=-distance/.692f;
        cart.Position=P(travel-.062f*strike,.032f,0);
        carriagePaint.SetShaderParameter("escort",new Vector2(hero.X,hero.Y));
        foreach(var axle in axles)axle.Rotation=P(0,0,wheel);
        float bump=Sin(wheel*6);
        chassis.Position=P(0,.026f*bump,0);
        chassis.Rotation=P(.023f*Cos(wheel*3),0,.014f*bump);
        float progress=keep.Ram/(float)Siege.Run;
        float angle=Sin(distance*5)*(.111f+.084f*progress);
        if(age>=0)angle=-.182f*strike;
        else if(progress>.976f)angle=-.46f*Sin((1-progress)*PI/.024f);
        pendulum.Rotation=P(0,0,angle);
        for(int i=0;i<2;i++)
        {
            float turn=keep.Latched(i)?1:0;
            if(keep.Work(i) is Hoist grip)
            {
                float t=Math.Clamp((tick-grip.Start)/(float)(grip.End-grip.Start),0,1);
                turn=grip.Team==War.West?t:1-t;
            }
            drums[i].Rotation=P(0,0,-turn*Tau*2.7f);
            var beacon=keep.Tower(i);
            bool rivals=beacon.Owner==War.West;
            occupation[i].Visible=rivals;standards[i].Visible=!rivals;
            var banner=rivals?occupation[i]:standards[i];
            banner.Rotation=P(.062f*Sin(tick*.044f+i),.095f*Sin(tick*.051f+2.7f*i),0);
            banner.Scale=P(1,1-.67f*beacon.Change/Siege.Claim,1);
        }
    }

    void HandWheel(int index,Vector3 peg)
    {
        var g=new Geometry();
        var tip=P(0,.924f,.27f);
        g.Pole(P(0,.924f,0),tip,.087f,.071f,iron,7);
        g.Ball(tip,Vector3.One*.107f,bellGold,6,5);
        for(int k=0;k<16;k++)
        {
            Vector3 Side(int n)=>P(Sin(Tau*n/16),Cos(Tau*n/16),0);
            g.Pole(Side(k)*.747f,Side(k+1)*.747f,.091f,.091f,brass,5);
            if(k%2==0)g.Pole(Vector3.Zero,Side(k),.057f,.079f,beam,5);
            if(k%4==0)g.Pole(Side(k)*.836f,Side(k)*1.018f,.086f,.061f,tileGold,6);
        }
        drums[index]=g.Build(castle!);drums[index].Position=peg;
    }
}
