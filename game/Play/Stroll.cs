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
    (V At,int Hold,float Zoom)[] circuit=[
        (new(-10.016f,3.717f),166,9.81f),(new(-11.49f,-1.05f),61,15.2f),
        (new(-2.575f,.28f),80,21.4f),(new(4.683f,.385f),105,14.4f),
        (new(8.82f,3.126f),0,17.41f),(new(6.52f,7.23f),96,15.122f),
        (new(4.956f,9.926f),0,18.42f),(new(-3.432f,10.05f),39,23),
        (new(-10.354f,10.137f),96,16.3f),(new(-10.013f,3.773f),127,10.11f)];
    // Enter and leave by every arch. Both river arms are crossed on foot.
    static (V At,int Hold,float Zoom)[] WardWalk()=>[
        (new(-3,1.3f),65,20),(new(-22,0),0,17),(new(-31,0),14,18.4f),(new(-39,0),27,21),
        (new(-23,0),0,20),(new(-23,-13),0,21),(new(-19,-16.3f),0,18),
        (new(-6,-16.3f),0,18),(new(0,-18),0,17),(new(0,-28),20,20),(new(0,-37),26,21),
        (new(0,-22.3f),0,20),(new(14,-22.3f),0,21),(new(24.8f,-17),0,19),(new(25.3f,-3),0,19),
        (Province.OnRoad(30),14,17),(Province.OnRoad(41),28,22),(new(24.61f,4.51f),0,19),
        (new(24.6f,16),0,17),(new(16,19.5f),0,19),(new(8.7f,21.6f),16,17),
        (new(0,21),0,18),(new(0,27),16,20),(new(.79f,35),27,22),(new(0,11.31f),0,19),
        (new(-4.3f,10),0,16),(new(-11,10),0,16),(new(-11,19),0,16),
        (new(-21,17),0,18),(new(-24,7),0,20),(new(-23,0),0,17),
        (new(-11,0),0,15),(new(-3,1.3f),81,19)];
    (V At,int Hold,float Zoom)[] HomeWalk()
    {
        var path=new System.Collections.Generic.List<(V,int,float)>{(new(-3,1.3f),61,21)};
        void See(HomeId id)
        {
            var h=Bellhouse.All[(int)id];
            path.Add((h.Apron,23,16));path.Add((h.Hall,161,10));path.Add((h.Apron,7,18));
        }
        See(HomeId.Mill);
        path.Add((new(-20,-3),0,17));path.Add((new(-21,-16),0,18));See(HomeId.Gauges);
        path.Add((new(-9,-16.3f),0,16));path.Add((new(0,-16.3f),8,19));See(HomeId.Guild);
        if(Options.Has("--short-walk")){path.Add((new(1,.26f),82,19));return [..path];}
        See(HomeId.Kiln);
        path.Add((new(24.4f,-3.6f),0,20));path.Add((new(25.1f,16.3f),0,20));
        See(HomeId.Inn);See(HomeId.Boats);
        path.Add((new(0,21),8,21));path.Add((new(-5,21),0,21));See(HomeId.Herbalist);
        path.Add((new(-8,10),0,19));path.Add((new(-2,10),0,21));
        path.Add((Province.OnRoad(20),0,21));path.Add((Province.OnRoad(39),12,21));
        path.Add((Province.OnRoad(69),0,21));See(HomeId.Lodge);
        path.Add((Province.OnRoad(80),69,20));
        return [..path];
    }
    int leg,waitUntil;
    float distance;
    void OpenWalk()
    {
        sightIndex=0;
        Postcard=Options.Has("--postcard");
        if(Options.Has("--city-walk"))
        {
            circuit=WardWalk();
            if(Options.Has("--reverse"))Array.Reverse(circuit);
        }
        if(Options.Has("--house-walk"))circuit=HomeWalk();
        if(Options.Has("--marsh-walk"))circuit=MarshWalk();
        if(Options.Has("--fern-walk"))
        {
            circuit=FernWalk();
            if(Options.Has("--reverse"))Array.Reverse(circuit);
        }
        if(Options.Has("--source-walk"))circuit=SourceWalk();
        if(Options.Has("--apple-walk"))circuit=HarvestWalk();
        var first=circuit[0];
        Hero.At=Hero.Prev=first.At;Hero.Face=new(.84f,.42f);
        Lens.Size=first.Zoom;
        waitUntil=first.Hold;
        Land!.Visit(Hero.At,Time);Present(true);
    }

    void Stroll()
    {
        if(Clock>circuit.Length*(Options.Has("--house-walk")?266:158) || !Hero.Alive || Hero.InCombat(Time) || !Province.Open(Hero.At))
        {
            GD.PushError($"STROLL_FAIL {Clock} leg={leg} x={Hero.At} end={Destination}");GetTree().Quit(1);return;
        }
        if(Destination==null && Clock>=waitUntil)
        {
            if(leg+1==circuit.Length)
            {
                if(Options.Has("--marsh-walk"))
                {
                    GD.Print($"GULLS departures={Land!.Departures} returns={Land.Landings}");
                    if(!Config.Reduced && (Land.Departures<4 || Land.Departures!=Land.Landings))
                    {GD.PushError("STROLL_FAIL missing seagull");GetTree().Quit(1);return;}
                }
                GD.Print($"STROLL_OK {Clock} length={distance:F2} takeoff={Land!.DoveFlights} return={Land.DoveReturns}");
                FinishLesson();return;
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
        if(!Options.Has("--house-walk") || !streetZoom.HasValue && Land!.Occupied==null)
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
