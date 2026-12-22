#nullable enable
using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// The lens of the world. Span is the height of the picture in metres at the
// feet of the hero, so zooming means the same everywhere. While exploring the
// lens lies low and looks into the distance. In a fight it rises and steps
// back, because distances have to be read there.
internal partial class Playfield
{
    internal const float Near=7,Far=34,Fov=45;
    const float Calm=.6f,Alert=.86f,Indoors=.8f,Stretch=.24f;
    static readonly float half=Tan(Mathf.DegToRad(Fov*.5f));
    internal static Vector3 GlassUp=new(0,Cos(Calm),-Sin(Calm)),GlassOut=new(0,Sin(Calm),Cos(Calm));
    internal float Span=23;
    float tension;
    readonly record struct Eye(Vector3 At,float Tilt,float Away)
    {
        internal Eye Toward(Eye to,float t)=>new(At.Lerp(to.At,t),Mathf.Lerp(Tilt,to.Tilt,t),Mathf.Lerp(Away,to.Away,t));
    }
    Eye previousEye,nextEye;
    internal float Tilt=>Lens.Rotation.X*-1;
    internal float Extent=>Span*(1+Stretch*tension);
    // Pixels per metre at the feet of the hero, and at any other place.
    internal float Zoom=>810f/Extent;
    internal float ScaleAt(V v)
    {
        float depth=(Lens.Position-Clearing.Ground(v,1)).Dot(Lens.Basis.Z);
        return 405/(half*Max(1,depth));
    }
    // Points behind the lens lie far below the picture.
    internal Vector2 Screen(Vector3 v)=>(Lens.Position-v).Dot(Lens.Basis.Z)<.5f?new(720+(v.X-Lens.Position.X)*60,6000):Lens.UnprojectPosition(v);
    internal Vector2 Screen(V v,float y=0)=>Screen(Clearing.Ground(v,y));
    internal V WorldAt(Vector2 point)
    {
        var o=Lens.ProjectRayOrigin(point);
        var d=Lens.ProjectRayNormal(point);
        // A pointer in the sky means the far end of the land.
        float drop=Min(d.Y,-.09f);
        return new V(o.X-d.X*(o.Y/drop),o.Z-d.Z*(o.Y/drop));
    }
    bool Tense=>Room!=null || InMatch || Hero.InCombat(Time);
    void SetLens()
    {
        Lens.Projection=Camera3D.ProjectionType.Perspective;
        Lens.Fov=Fov;Lens.Near=.3f;Lens.Far=420;
        Place(new(Vector3.Zero,Calm,Span*.5f/half));
    }
    void Place(Eye eye)
    {
        GlassUp=new(0,Cos(eye.Tilt),-Sin(eye.Tilt));GlassOut=new(0,Sin(eye.Tilt),Cos(eye.Tilt));
        Lens.Rotation=new(-eye.Tilt,0,0);
        Lens.Position=eye.At+GlassOut*eye.Away;
    }
    Eye Wanted(Vector3 center,bool reset)
    {
        tension=reset?Tense?1:0:Mathf.MoveToward(tension,Tense?1:0,.012f);
        float ease=Mathf.SmoothStep(0,1,tension);
        // Close to the hero the lens sinks until the sky comes into view.
        float calm=Mathf.Lerp(.27f,Calm,Mathf.SmoothStep(Near,19,Span));
        float tilt=Land?.Occupied!=null?Indoors:Mathf.Lerp(calm,Alert,ease);
        return new(center,tilt,Extent*.5f/half);
    }

    // Integrate the camera once per simulation tick, never feed an
    // interpolated position back into the next tick's spring.
    void AimCamera(Vector3 center,bool reset)
    {
        bool first=!viewReady || reset;
        var target=Wanted(center,first);
        if(first || nextEye.At.DistanceSquaredTo(target.At)>100)previousEye=nextEye=target;
        else
        {
            previousEye=nextEye;
            nextEye=previousEye.Toward(target,smoothFrames && Linked?.267f:.21f);
        }
        viewReady=true;
        Place(nextEye);
    }
}
