#nullable enable
using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    // Test a dry and a filled edition with the same gestures. A simulated
    // expedition and the two-client checks separately earn the possessions.
    void LakePaper()
    {
        void Need(bool condition,string detail)
        {
            if(condition){paperChecks++;return;}
            throw new InvalidOperationException($"WATER_PAPER_FAIL {detail} t={Clock} scale={Config.Interface} tap={Pointer} layer={Pad.Panel}");
        }
        void Tap(float x,float y)
        {
            PointerAt(ui.MapPixel(new(x,y)));Need(ui.Click(Pointer),"miss");
            PointerAt(new(1412,801));
        }
        var p=subject!;
        var d=p.Data;
        bool dry=Options.Has("--drained");
        if(Clock==1)
        {
            d.Sound=show!.Data.Water!.Id;
            p.HintEnd=0;
            Hero.At=Hero.Prev=Lake.Chime+new V(1.621f,1.98f);
            if(!dry)
            {
                d.Memories.Add(Lake.Fold);
                d.Memories.Add(Lake.Victory);
                d.Bestiary[Kind.Iria]=new(){Seen=1,Kills=1,Counters=6,Weathers=1};
                d.Bag.Items[Trinket.Bell]=new(1,Lake.Pool,1);
                d.Bag.Items[Trinket.Wax]=new(1,Observation.Nest(Kind.Bumble));
                d.Bag.Latest=Trinket.Wax;
            }
        }
        if(Clock==8)Snap("Gartenglocke");
        if(Clock==10)Open(Layer.Map);
        if(Clock==15)
        {
            Need(ui.Paper==Chart.LakeMap,"wrong chart");
            foreach(var k in Lake.Handles)
            {
                if(k is LakeKey.Descend or LakeKey.Wheel)continue;
                var point=Lake.Point(k);
                var ink=Chart.LakeMap.Plot(point);
                PointerAt(ui.MapPixel(new(ink.X,ink.Y)));
                bool expected=!dry || k is not (LakeKey.Rope or LakeKey.Spill);
                Need(ui.MapTarget(out var spot)==expected && V.Distance(point,spot)<.001f,k+" here");
            }
            PointerAt(new(1411,801));Snap("Wasserkarte");
        }
        if(Clock==17)Tap(1058,325);
        if(Clock==22)Tap(1118,654);
        if(Clock==27)
        {
            Need(d.Pins.Contains(Lake.West),"set pin");
            Snap("Kammer");
        }
        if(Clock==30)Tap(1125,656);
        if(Clock==35)
        {
            Need(d.Pins.Count==0,"clear");
            Tap(1073,104);
        }
        if(Clock==40)Tap(631,173);
        if(Clock==44)
        {
            Need(ui.Paper==Chart.LakeMap && ui.MapPixel(new(626,416))!=Vector2.Zero,"atlas tab");
            Tap(1184,105);
        }
        if(Clock==47 && !dry){Open(Layer.Guide);ui.BrowseBag(true);}
        if(Clock==51 && !dry)Tap(505,182);
        if(Clock==54 && !dry)
        {
            Need(ui.Studying==Trinket.Bell,"reward");
            Snap("Zweite-Glocke");Tap(1154,541);
        }
        if(Clock==58 && !dry)Tap(1093,452);
        if(Clock==65 && !dry)
        {
            Need(d.Bag.Worn==Trinket.Bell && d.Bag.Wisp==Trinket.Bell,"wear");
            Tap(845,126);
        }
        if(Clock==72 && !dry)
        {
            Need(ui.SelectedSpecies==Kind.Iria && Pad.Panel==Layer.Guide,"creature");Snap("Feldbuch-Iria");
        }
        if(Clock==75)
        {
            Open(Layer.Game);d.Sound=0;
            Hero.At=Hero.Prev=dry?Bellvale.Mouth:Lake.MillBank;
        }
        if(Clock==88)
        {
            var key=dry?LakeKey.Descend:LakeKey.Wheel;
            PointerAt(Screen(Lake.Point(key),HandleHeight(key)));
            Need(HoverLake(out var aimed) && aimed==key,"outside");
        }
        if(Clock==91)Snap(dry?"Zulauf":"Tilli");
        if(!dry && Clock==94)
        {
            var home=Bellhouse.All[0];Hero.At=Hero.Prev=home.Hall;
        }
        if(!dry && Clock==101)Use();
        if(!dry && Clock==104){Need(Conversation==Bellhouse.All[0],"Tessa");ui.TalkTopic=3;}
        if(!dry && Clock==107)Snap("Papierfisch");
        if(!dry && Clock==110)ui.TalkTopic=4;
        if(!dry && Clock==114)Snap("Antwort");
        if(Clock>=118)
        {
            GD.Print($"WATER_PAPER_OK {paperChecks} dry={dry} scale={Config.Interface}");
            CloseGame();return;
        }
        show!.Submit(p,new(new(default,default,Number:Clock),Outgoing));Outgoing=default;
        show.Step();reelFrame=Wire.Inspect(show,p);
        Land!.Visit(Hero.At,Time);Present(Clock is 1 or 75 or 94);
    }
}
