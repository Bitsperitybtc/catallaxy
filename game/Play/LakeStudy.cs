#nullable enable
using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    // Deliberately isolated camera probe for the two bowls. The only staged
    // transitions are the two camera cuts. Both marks and misses are live.
    void OpenScore()
    {
        sightIndex=0;
        var p=subject!;
        p.Data.Sound=show!.Data.Water!.Id;
        Hero.At=Hero.Prev=Lake.West+new V(-1.194f,2.079f);
        Land!.Visit(Hero.At,Time);Present(true);
    }
    void ReadScore()
    {
        var before=show!.Reservoir!;
        var p=subject!;
        if(Clock==549)Hero.At=Hero.Prev=Lake.East+new V(.722f,2.12f);
        if(Clock==901)Hero.At=Hero.Prev=Lake.Junction+new V(1.71f,2.197f);
        Request cmd=Clock switch
        {
            22 or 225=>Lake.Touch(LakeKey.Lotus,before),
            570=>Lake.Touch(LakeKey.Porcelain,before),_=>default
        };
        V move=default;
        int wing=Clock<549?0:1;
        var n=Lake.Answer(wing,before.Wing(wing));
        if(Clock>225 && n.Shape!=Wake.None && Time-n.Begin>24)
        {
            var q=n.Lead(Hero.At);
            if(V.Distance(Hero.At,q)>.29f)move=q-Hero.At;
        }
        show.Submit(p,new(new(move,Hero.At+move,Number:Clock),cmd));
        show.Step();reelFrame=Wire.Inspect(show,p);
        Land!.Visit(Hero.At,Time);Present(Clock is 549 or 901);
        var now=show.Reservoir!;
        if(Clock is 179 or 382 or 518 or 727 or 862 or 1024)
            GD.Print($"SCORE {Clock} pos={Lake.Plan(Hero.At)} {now.Water} {now.West} {now.East}");
        if(Clock is 48 or 154 or 184 or 251 or 363 or 394 or 475 or 523 or 561 or 611 or 708 or 742 or 824 or 892 or 933 or 994)
            Snap("Schale-"+Clock);
        if(Clock!=1024)return;
        if(!now.Water.Flows(LakeWay.Gallery,Time))
        {
            GD.PushError("SCORE_FAIL "+now);GetTree().Quit(1);return;
        }
        GD.Print("SCORE_OK 2 × 2");CloseGame();
    }
}
