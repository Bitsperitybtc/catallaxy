#nullable enable
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    bool smoothFrames,viewReady;
    double oldJitter;
    int oldLimit;
    bool changedSync;
    Vector3 previousEye,nextEye;
    Footfall localWalk;
    void BeginGlide()
    {
        if(DisplayServer.GetName()=="headless" || Movie || Demo)return;
        smoothFrames=true;
        oldJitter=Engine.PhysicsJitterFix;
        Engine.PhysicsJitterFix=0;
        var rate=DisplayServer.ScreenGetRefreshRate(DisplayServer.WindowGetCurrentScreen());
        var mode=DisplayServer.WindowGetVsyncMode();
        if(mode==DisplayServer.VSyncMode.Enabled && rate>75)
        {
            changedSync=true;
            oldLimit=Engine.MaxFps;
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            if(Engine.MaxFps==0)Engine.MaxFps=System.Math.Clamp((int)System.Math.Round(rate),75,240);
        }
        if(meter!=null)GD.Print($"FRAME_DISPLAY hz={rate} was={mode} now={DisplayServer.WindowGetVsyncMode()} cap={Engine.MaxFps}");
    }
    void EndGlide()
    {
        if(!smoothFrames)return;
        Engine.PhysicsJitterFix=oldJitter;
        if(!changedSync)return;
        Engine.MaxFps=oldLimit;
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Enabled);
    }
    void FollowSteps(bool first)
    {
        if(!smoothFrames)return;
        localWalk.Advance(Hero.At,playback.LocalStride,
            !first && !Riding && Hero.Alive && !Hero.Hidden);
        if(localWalk.Current!=Hero.At && Sim.Ground is Province p && !p.CanStand(localWalk.Current))
            localWalk.Place(Hero.At);
    }
    internal V Shown(Unit u)=>smoothFrames && Figures.TryGetValue(u.Id,out var model)
        ?u.At+model.Displacement:u.At;
    V CenterOfHero=>smoothFrames && Linked?localWalk.Current:Hero.At;

    // Integrate the camera once per simulation tick, never feed an
    // interpolated position back into the next tick's spring.
    void AimCamera(Vector3 target,bool reset)
    {
        if(!smoothFrames || !Linked)
        {
            Lens.Position=reset || Lens.Position.DistanceSquaredTo(target)>100?target:Lens.Position.Lerp(target,.21f);
            return;
        }
        if(!viewReady || reset || nextEye.DistanceSquaredTo(target)>100)
            previousEye=nextEye=target;
        else
        {
            previousEye=nextEye;
            nextEye=previousEye.Lerp(target,.267f);
        }
        viewReady=true;
        Lens.Position=nextEye;
    }
    void DisplayMotion()
    {
        if(!smoothFrames || !viewReady || !Linked || stopping!=0)return;
        float amount=(float)Engine.GetPhysicsInterpolationFraction();
        Lens.Position=previousEye.Lerp(nextEye,amount);
        foreach(var model in Figures.Values)
            model.Interpolate(amount);
    }
}

internal sealed partial class Puppet
{
    Footfall stride;
    V basePoint;
    Vector3 seat;
    bool anchored,moving;
    int previousTick=-1;
    internal V Displacement {get;private set;}
    internal void ResumePose()
    {
        if(anchored && Displacement!=default)Parent.Position=seat;
        Displacement=default;
        anchored=false;
        moving=false;
    }
    internal void HoldPose(Unit u,int frame,bool reset,Footfall? local)
    {
        if(local.HasValue)stride=local.Value;
        else stride.Advance(u.At,default,!reset && frame==previousTick+1);
        previousTick=frame;
        seat=Parent.Position;
        basePoint=u.At;
        anchored=true;
        moving=stride.Previous!=u.At || stride.Current!=u.At;
    }
    internal void Interpolate(float t)
    {
        if(!moving || !Parent.Visible)return;
        var drift=stride.Between(t)-basePoint;
        if(Displacement==drift)return;
        Displacement=drift;
        Parent.Position=seat+new Vector3(drift.X,0,drift.Y);
    }
}
