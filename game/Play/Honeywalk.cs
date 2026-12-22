#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    // A repeatable walk starting with an empty archive. No inventory setup.
    // The local hunt, path around the brook, menu, house and quest dialogue
    // use exactly the commands accepted by the shared world.
    int orchardPhase,phaseBegan,hunts;
    Unit? quarry;
    void OrchardVisit()
    {
        var visitor=subject!;
        var bag=visitor.Data.Bag;
        var mill=Bellhouse.All[(int)HomeId.Mill];
        int elapsed=Clock-phaseBegan;
        if(!Hero.Alive || Clock>7200 || elapsed>1010)
        {
            GD.PushError($"HONEY_FAIL phase={orchardPhase} hp={Hero.Hp} t={Clock} hero={Hero.At} goal={Destination} at={quarry?.At}");
            GetTree().Quit(1);return;
        }
        void Next(int phase)
        {
            GD.Print($"HONEY {Clock} step={orchardPhase} next={phase} pos={Hero.At} hp={Hero.Hp} hunts={hunts} pearl={bag.Has(Trinket.Wax,true)}");
            orchardPhase=phase;phaseBegan=Clock;Destination=null;
        }
        V move=default,aim=Hero.At+Hero.Face;
        bool attack=false;
        int target=-1;
        bool Walk(V destination)
        {
            aim=destination;
            if(Destination==null && PlanWalk(destination))Destination=PathOrder.End;
            if(Destination==null)throw new InvalidOperationException("Im Obstgarten "+Hero.At+" zu "+destination);
            move=Steering(destination);
            return Destination==null;
        }
        void Click(float x,float y)
        {
            PointerAt(ui.MapPixel(new(x,y)));
            if(!ui.Click(Pointer))throw new InvalidOperationException("Verfehlte Schaltfläche");
        }
        float zoom=orchardPhase switch {
            0 or 1=>21.75f,2=>16.5f,3=>14.7f,4=>15,5=>10.72f,6=>18.29f,_=>16.7f
        };
        if(!streetZoom.HasValue && Land!.Occupied==null)Span=Mathf.Lerp(Span,zoom,.029f);
        switch(orchardPhase)
        {
            case 0:
                if(Clock>36)Next(1);break;
            case 1:
                if(Walk(new(-32,0)))Next(2);break;
            case 2:
                quarry??=show!.Fauna.Where(q=>q.Kind==Kind.Bumble && q.Alive)
                    .OrderBy(q=>V.DistanceSquared(q.Home,Hero.At)).First();
                if(!quarry.Alive)
                {
                    hunts++;
                    if(bag.Has(Trinket.Wax,true))Next(3);
                    else {quarry=null;Next(2);}
                    break;
                }
                aim=quarry.At;
                if(V.Distance(Hero.At,aim)>Battle.SwingReach(Hero,Time)-.29f || !Sim.Sight(Hero,quarry))
                    Walk(quarry.Home);
                else {attack=true;target=quarry.Id;Destination=null;}
                break;
            case 3:
                if(elapsed is 21 or 46 or 83)Snap("Wachs-"+elapsed);
                if(elapsed==151)
                {
                    ui.BrowseBag(true);
                    Open(Layer.Guide);
                    Next(4);
                }
                break;
            case 4:
                if(elapsed==42)Snap("Perle");
                if(elapsed is >=63 and <101)PointerAt(ui.MapPixel(new(1164,540)));
                if(elapsed==103)Click(1164,540);
                if(elapsed==135)Click(1135,124);
                if(elapsed==136)
                {
                    if(bag.Wisp!=Trinket.Wax || Pad.Panel!=Layer.Game)throw new InvalidOperationException("Pippa fehlt");
                    Next(5);
                }
                break;
            case 5:
                if(elapsed==83)Snap("Pippa");
                if(elapsed>144)Next(6);
                break;
            case 6:
                if(elapsed==137)Snap("Rueckweg");
                if(Walk(mill.Apron))Next(7);
                break;
            case 7:
                if(Walk(mill.Hall))Next(8);
                break;
            case 8:
                aim=mill.Tenant;
                if(elapsed==26)Use();
                if(elapsed==71)
                {
                    var anchor=new Vector2(1410,405);
                    PointerAt(anchor+(new Vector2(1145,523)-anchor)*Config.Interface);
                    if(!ui.Click(Pointer))throw new InvalidOperationException("Wachs zeigen");
                }
                if(elapsed==139)Snap("Tessa");
                if(elapsed==275)
                {
                    if(ui.TalkTopic!=2 || !mill.Knows(visitor.Data) || !bag.Has(Trinket.Wax,true) ||
                       bag.Items[Trinket.Wax].Count!=hunts || Figures[Hero.Id].Friend?.Item.Id!=Trinket.Wax)
                        throw new InvalidOperationException("Kein Gespräch über Sonnenwachs");
                    Open(Layer.Game);Next(9);
                }
                break;
            case 9:
                if(elapsed>69)
                {
                    GD.Print($"HONEY_OK t={Clock} path={distance:F2} hero={Hero.Kind} hp={Hero.Hp} kills={hunts} experience={visitor.Data.Experience} at={Hero.At}");
                    CloseGame();return;
                }
                break;
        }
        var start=Hero.At;
        show!.Submit(visitor,new(new(move,aim,Attack:attack,Number:Clock,Selected:target),Outgoing));
        Outgoing=default;
        show.Step();reelFrame=Wire.Inspect(show,visitor);
        distance+=V.Distance(Hero.At,start);
        Land!.Visit(Hero.At,Time);Present(false);
    }
}
