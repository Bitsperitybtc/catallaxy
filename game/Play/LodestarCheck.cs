using System;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    int stoneVisit,stoneBegin=-1,stoneTests;
    void VisitStones()
    {
        if(stoneVisit==6)
        {
            GD.Print($"LODESTAR_OK active={stoneVisit} projections={stoneTests}");CloseGame();return;
        }
        var stop=Province.Places[stoneVisit];
        var origin=Landscape.Origin(stop);
        var aim=Landscape.Approach(stop);
        bool Require(bool pass,string why)
        {
            if(!pass)
            {
                GD.PushError($"LODESTAR_FAIL stone={stop.Id} test={why} frame={Clock} hero={Hero.At} point={Pointer} focus={Focus} end={ClickPoint} raw={groundAim}");
                GetTree().Quit(1);
            }
            return pass;
        }
        if(stoneBegin<0)
        {
            stoneBegin=Clock;
            var near=stop.At+new V(-4.14f,.476f);
            if(!Require(Province.Open(near),"setup") || !Require(Province.Open(aim),"landing"))return;
            Hero.At=Hero.Prev=near;
            Land!.Visit(Hero.At,Time);Present(true);
            float old=Lens.Size;
            // Use the live camera projection. Check raw targeting, then the
            // attack order and the actual click route for each visible part.
            foreach(float zoom in new[]{7f,23f,31f})
            {
                Lens.Size=zoom;
                foreach(float h in new[]{.22f,1.58f,2.053f})
                {
                    PointerAt(Screen(origin,h));
                    var raw=WorldAt(Pointer);
                    if(!Require(HoverStone(out var seen) && seen.Id==stop.Id,"hover"))return;
                    if(!Require(V.Distance(raw,Aim)<.005f,"aim"))return;
                    MouseOrder(true);
                    if(!Require(V.Distance(PathOrder.Requested,raw)<.005f,"attack"))return;
                    MouseOrder(false);
                    if(!Require(Destination==aim && V.Distance(raw,Aim)<.005f,"walk"))return;
                    stoneTests++;
                }
                PointerAt(Screen(origin+new V(-.988f,0),1.26f));
                if(!Require(!HoverStone(out _),"outside"))return;
            }
            Lens.Size=old;
            PointerAt(Screen(origin,1.586f));MouseOrder(false);
            if(!Require(Destination==aim,"route"))return;
        }
        int age=Clock-stoneBegin;
        var turn=age>23 && Destination is V point?Steering(point):default;
        show!.Submit(subject!,new(new(turn,aim,Number:Clock)));
        show.Step();reelFrame=Wire.Inspect(show,subject!);
        Land!.Visit(Hero.At,Time);Present(false);
        PointerAt(age<28?Screen(origin,1.591f):new Vector2(1021,631));
        if(age is 17 or 56 or 94)Snap(stop.Id+"-"+age);
        if(age<98)return;
        if(!Require(Destination==null && V.Distance(aim,Hero.At)<.14f,"arrival") ||
           !Require(subject!.Data.Visited.Contains(stop.Id) && subject.Data.Home==stop.Id,"save"))return;
        GD.Print($"STONE {stop.Id} home={subject!.Data.Home} t={Clock} gap={V.Distance(aim,Hero.At):F3} delta={V.Distance(stop.At,Hero.At):F3}");
        stoneVisit++;stoneBegin=-1;
    }
}
