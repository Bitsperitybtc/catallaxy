using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Puppet
{
    V away;
    float strength;
    int struck=-100;
    internal void Stagger(Flash f)
    {
        float proposed=f.Spark==Spark.Absorbed?.042f:
            .054f+.142f*Mathf.SmoothStep(25,148,f.Amount)+(f.Slot==Slot.R?.043f:0);
        if(f.Tick==struck && strength>proposed || f.Tick<struck)return;
        away=Battle.Normal(f.Direction,V.UnitX);strength=proposed;struck=f.Tick;
    }
    V Impulse(Unit u,int t)
    {
        float age=t-struck;
        if(!u.Alive || age<0 || age>18 || away==default)return default;
        float kick=.32f*(1-Mathf.SmoothStep(0,4,age))+
            Mathf.SmoothStep(-1,3,age)*(1-Mathf.SmoothStep(3,10,age))
            -.19f*Mathf.SmoothStep(6,11,age)*(1-Mathf.SmoothStep(11,18,age));
        if(!u.Action.Ready && !u.Action.Landed)kick*=.37f;
        if(u.Boss)kick*=.22f;
        else if(u.Elite)kick*=.57f;
        return away*(strength*kick);
    }
}

internal sealed partial class Body
{
    int hitPause=-300;
    public void Strike(int tick)=>hitPause=tick;

    // Hold the authored contact on the attacking rig for two additional
    // display poses, then catch up during its follow-through. A new action
    // always takes over immediately. No action/timer/camera/input is paused.
    int Accent(Unit u,int time)
    {
        var a=u.Action;
        int age=time-hitPause;
        if(a.Ready || !a.Landed || hitPause!=a.Impact || age<1 || age>8)return time;
        return time-(age<=2?age:age<=5?2:age<=7?1:0);
    }

    public void TakeWeight(V world)
    {
        if(world==default)return;
        var axis=Vector3.Up.Cross(new Vector3(world.X,0,world.Y));
        var inRig=rig.GlobalBasis.Inverse()*axis;
        var p=rig.GetBonePose(stride.Spine);
        var parent=rig.GetBoneGlobalPose(stride.Bones[1]).Basis;
        p.Basis=new Basis((parent.Inverse()*inRig).Normalized(),world.Length())*p.Basis;
        rig.SetBonePose(stride.Spine,p);
    }
}

internal sealed partial class Critter
{
    public void TakeWeight(V world)
    {
        if(world==default)return;
        var hit=Vector3.Up.Cross(new Vector3(world.X,0,world.Y));
        body.Basis=new Basis(hit.Normalized(),world.Length()*.39f)*body.Basis;
    }
}
