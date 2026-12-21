using System;
using System.Collections.Generic;
using System.Diagnostics;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    // Time the first submitted picture containing the requested action.
    // Includes input processing, local world round trip for attacks and
    // drawing. Excludes mouse polling and physical monitor scanout.
    readonly List<string> latencyRows=[];
    int wake,trialSequence,submitted,ackTick;
    int seenAttempts;
    long sent,ackAt;
    bool watchPresent,picture,waitForStart;
    InputEdge timing;
    V sentFrom;
    void TimedInput()
    {
        if(wake==0)
        {
            RenderingServer.FramePostDraw+=TimedPicture;watchPresent=true;
            wake=Clock+125;
            GD.Print($"REACTION_GPU {RenderingServer.GetVideoAdapterName()} size={DisplayServer.WindowGetSize()} msaa={GetViewport().Msaa3D} ticks={Engine.PhysicsTicksPerSecond}");
        }
        int elapsed=Clock-wake;
        if(elapsed<0)return;
        int n=elapsed/47,phase=elapsed%47;
        if(n>=Options.Number("--series-size",40))
        {
            if(phase<15)return;
            foreach(string row in latencyRows)GD.Print(row);
            bool pass=seenAttempts==n*3 && latencyRows.Count==seenAttempts;
            GD.Print($"REACTION_END {(pass?"pass":"fail")} sent={seenAttempts} frames={latencyRows.Count} packets={network!.Packets} bytes={network.Bytes}");
            if(!pass)GetTree().Quit(1);else CloseGame();
            return;
        }
        if(phase is not (0 or 23 or 37))return;
        if(timing!=InputEdge.None)GD.Print($"REACTION_LATE {trialSequence} {timing} no image");
        timing=phase==0?InputEdge.Attack:phase==23?InputEdge.Move:InputEdge.Stop;
        ackAt=0;picture=false;waitForStart=true;
        trialSequence=++seenAttempts;
        submitted=Pad.Sequence+1;
        sentFrom=Hero.At;
        var target=Screen(Hero.At+(phase==0?V.UnitX*5:new V(0,n%2==0?3:-3)));
        sent=Stopwatch.GetTimestamp();
        foreach(bool down in new[]{true,false})
        {
            if(phase==37)
            {
                using var stop=new InputEventKey{Keycode=Key.S,PhysicalKeycode=Key.S,Pressed=down};
                GetViewport().PushInput(stop,true);
            }
            else
            {
                using var click=new InputEventMouseButton{ButtonIndex=phase==0?MouseButton.Left:MouseButton.Right,Position=target,Pressed=down};
                GetViewport().PushInput(click,true);
            }
        }
    }
    void TimedFrame()
    {
        if(timing==InputEdge.None || stopping!=0)return;
        if(ackAt==0 && View!.You.Ack>=submitted)
        {
            ackTick=Clock;
            ackAt=Stopwatch.GetTimestamp();
        }
        if(waitForStart)
        {
            picture=timing switch {
                InputEdge.Attack=>Hero.Action.Slot==Slot.Basic && ackAt!=0,
                InputEdge.Move=>V.Distance(Hero.At,sentFrom)>.006f,
                _=>Destination==null && ackAt!=0
            };
        }
    }
    long drawnAt;
    void TimedPicture()
    {
        if(timing==InputEdge.None || !picture || stopping!=0)return;
        if(waitForStart){drawnAt=Stopwatch.GetTimestamp();waitForStart=false;}
        if(ackAt==0)return;
        double Elapsed(long t)=>(t-sent)*1000d/Stopwatch.Frequency;
        latencyRows.Add(FormattableString.Invariant($"REACTION {trialSequence} {timing} ackMs={Elapsed(ackAt):0.000} frameMs={Elapsed(drawnAt):0.000} tick={ackTick} id={submitted}"));
        timing=InputEdge.None;
    }
}
