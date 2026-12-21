#nullable enable
using System;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Critter
{
    Bellcarp? miniature;
    void ShowCarp(int now)
    {
        float t=now/60f;
        hips.Position=P(0,1.94f+.172f*Sin(t*2.83f),0);
        hips.Rotation=P(.116f*Cos(t*2.2f),.081f*Sin(t*2.137f),-.114f*Sin(t*3.59f));
        miniature!.Show(now,.013f,.088f+.321f*Pow(.5f+.5f*Cos(t*2.65f),2),0,0,0,0);
    }
}

internal sealed partial class Cistern
{
    Bellcarp queen=null!;
    Node3D carpShadow=null!;
    readonly static V across=V.UnitX;
    System.Collections.Generic.IEnumerable<string> PrepareQueen()
    {
        queen=new(Root,true);
        foreach(string part in queen.Shape())yield return part;
        Root.AddChild(carpShadow=new());
        var shape=Pixels.Shade();
        Pixels.Shadow(carpShadow,shape,P(0,.067f,0),4.43f);
        Pixels.Shadow(carpShadow,shape,P(0,.063f,-1.233f),3.493f);
        Pixels.Shadow(carpShadow,shape,P(0,.057f,-3.239f),2.419f);
        queen.Root.Visible=carpShadow.Visible=false;
    }
    void IriaPose(V viewer,int time,LakeView? view)
    {
        var song=view?.Iria??default;
        bool active=song.Active;
        bool home=view?.Water.Returned>0;
        bool nearby=V.DistanceSquared(Lake.Pool,viewer)<45*45;
        int age=time-song.Since;
        bool departing=song.Phase==Tide.Clear && age<133;
        if(!nearby || view==null || !view.Water.Flows(LakeWay.Gallery,time) || home && !departing)
        {
            queen.Root.Visible=carpShadow.Visible=false;
            return;
        }
        var body=queen.Root;
        body.Visible=true;
        float t=time/60f;
        float f=Math.Clamp(age/(float)Math.Max(1,song.Until-song.Since),0,1);
        float speed=0,opening=0,pitch=0,bank=0,dive=0,blink=0,haze=.306f,through=0;
        float high=6.01f+.362f*Cos(1.37f*t);
        float a=t*.394f+.451f;
        float scale=1.179f;
        V offset=new(8.463f*Sin(a),4.113f+2.331f*Sin(2*a));
        V face=Battle.Normal(new V(8.463f*Cos(a),4.662f*Cos(2*a)),across);
        bank=.141f*Sin(a*3.8f);pitch=.11f*Sin(t*2.92f);
        if(song.Phase==Tide.Lost)through=1-Mathf.SmoothStep(26,113,age);
        if(active || departing)
        {
            var axis=song.Axis;
            var gap=Lake.Window(song);
            scale=1.084f;
            float entering=1-Mathf.SmoothStep(1,34,age);
            switch(song.Phase)
            {
                case Tide.Fin:
                    offset=-axis*(14.721f-f*6.993f);
                    face=axis;bank=Sin(f*PI)*.371f;
                    high=6.47f+2.11f*entering-2.614f*f*f;
                    pitch=.081f+f*.251f;
                    through=.018f+.843f*entering;
                    speed=.331f+.769f*Pow(f,4);
                    dive=.78f*Mathf.SmoothStep(.63f,1,f);
                    break;
                case Tide.Dive:
                    offset=axis*(-7.728f+26.12f*f);
                    face=axis;
                    bank=-.411f*Sin(f*PI);
                    high=3.861f-6.841f*f+1.23f*Sin(f*PI);
                    pitch=.23f+.451f*f;
                    haze=.107f;speed=1.23f;dive=1;
                    through=Mathf.SmoothStep(.69f,1,f);
                    break;
                case Tide.Flood:
                    offset=Battle.Rotate(gap,-3.884f+2.813f*f)*11.8f;
                    face=Battle.Side(offset);
                    high=6.73f+.333f*Sin(t*2.8f);
                    speed=.784f;bank=.478f;
                    through=.186f+.812f*entering;
                    break;
                case Tide.Ebb:
                    offset=Battle.Rotate(gap,-1.071f+1.071f*f)*(11.8f-8.19f*f*f);
                    face=Battle.Side(offset);
                    through=.186f*(1-f);
                    high=6.72f-4.676f*f*f;
                    pitch=.003f+.314f*f;
                    bank=.478f*(1-f);
                    speed=.77f-.61f*f;
                    haze=.49f*(1-f);
                    break;
                case Tide.Gills:
                    var carp=world.Sim.At(song.Actor);
                    // The vulnerable organs stay directly above the hit circle.
                    offset=(carp?.At??Lake.Gill(song))-Lake.Pool;
                    face=carp?.Face??Battle.Side(gap);
                    opening=Mathf.SmoothStep(0,14,age)*(1-Mathf.SmoothStep(.876f,1,f));
                    if(carp!=null)blink=1-Mathf.SmoothStep(1,14,time-carp.LastHit);
                    pitch=.191f*entering-.063f+.069f*Sin(t*2.417f)-blink*.154f;
                    high=1.627f+.158f*Sin(t*3.172f)+.481f*entering;
                    bank=.094f*Cos(t*2.13f)+blink*.122f;
                    through=haze=0;
                    break;
                case Tide.Clear:
                    float leave=Math.Clamp(age/133f,0,1);
                    float roll=Mathf.SmoothStep(.14f,.95f,leave);
                    offset=gap*3.61f+Battle.Side(gap)*roll*6.283f;
                    face=Battle.Rotate(Battle.Side(gap),roll*.937f);
                    high=1.661f+roll*10.08f;
                    pitch=-.119f-.853f*Sin(PI*roll);
                    bank=.569f*roll;
                    opening=1-roll;haze=roll;
                    through=Mathf.SmoothStep(.351f,1,leave);
                    blink=1-Mathf.SmoothStep(0,.22f,leave);
                    break;
            }
        }
        V point=Lake.Pool+offset;
        float yaw=Atan2(face.X,face.Y);
        body.Position=Plumb(point,high);
        body.Scale=Vector3.One*scale;
        body.Rotation=P(pitch,yaw,bank);
        carpShadow.Visible=through<.69f && Lake.InPool(point);
        carpShadow.Position=Plumb(point);
        carpShadow.Rotation=P(0,yaw,0);
        float spread=1+high*.031f;
        carpShadow.Scale=P(.876f*spread,1,1.27f*spread);
        queen.Show(time,speed,opening,dive,blink,through,haze,viewer);
    }
}
