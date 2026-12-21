using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    // One circuit through Brückenhain with the real click route planner.
    // The survey sets the first position once. Every subsequent metre is walked.
    internal bool Postcard;
    static readonly (V At,int Hold,float Zoom)[] circuit=[
        (new(-10.016f,3.717f),166,9.81f),(new(-11.49f,-1.05f),61,15.2f),
        (new(-2.575f,.28f),80,21.4f),(new(4.683f,.385f),105,14.4f),
        (new(8.82f,3.126f),0,17.41f),(new(6.52f,7.23f),96,15.122f),
        (new(4.956f,9.926f),0,18.42f),(new(-3.432f,10.05f),39,23),
        (new(-10.354f,10.137f),96,16.3f),(new(-10.013f,3.773f),127,10.11f)];
    int leg,waitUntil;
    float distance;
    void OpenWalk()
    {
        sightIndex=0;
        Postcard=Options.Has("--postcard");
        var first=circuit[0];
        Hero.At=Hero.Prev=first.At;Hero.Face=new(.84f,.42f);
        Lens.Size=first.Zoom;
        waitUntil=first.Hold;
        Land!.Visit(Hero.At,Time);Present(true);
    }

    void Stroll()
    {
        if(Clock>1480 || !Hero.Alive || Hero.InCombat(Time) || !Province.Open(Hero.At))
        {
            GD.PushError($"STROLL_FAIL {Clock} leg={leg} x={Hero.At} end={Destination}");GetTree().Quit(1);return;
        }
        if(Destination==null && Clock>=waitUntil)
        {
            if(leg+1==circuit.Length)
            {
                GD.Print($"STROLL_OK {Clock} length={distance:F2} takeoff={Land!.DoveFlights} return={Land.DoveReturns}");
                CloseGame();return;
            }
            leg++;
            var step=circuit[leg];
            if(!PlanWalk(step.At) || PathOrder.Adjusted)
            {
                GD.PushError($"STROLL_FAIL {Clock} step={leg} end={PathOrder.End}");
                GetTree().Quit(1);return;
            }
            Destination=PathOrder.End;
        }
        var end=circuit[leg].At;
        Lens.Size=Mathf.Lerp(Lens.Size,circuit[leg].Zoom,.022f);
        V start=Hero.At;
        var turn=Destination==null?default:Steering(end);
        if(Destination==null && Clock>=waitUntil)
        {
            GD.Print($"WALK {Clock} leg={leg} position={Hero.At} goal={end} gap={V.Distance(end,start):F3}");
            waitUntil=Clock+circuit[leg].Hold;
            Snap("Steg-"+leg);
        }
        var facing=Destination!=null?end:start+(leg switch{
            0 or 1 or 5 or 9=>new V(3,.67f),3=>new V(.61f,-.89f),_=>new V(-1,.391f)});
        show!.Submit(subject!,new(new(turn,facing,Number:Clock)));
        show.Step();reelFrame=Wire.Inspect(show,subject!);
        distance+=V.Distance(Hero.At,start);
        Land!.Visit(Hero.At,Time);Present(false);
        if(Clock is 24 or 99 or 322 or 436 or 510)Snap("Runde-"+Clock);
    }
}
