#nullable enable
using System.Linq;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    // Network probe. Both windows start with a normal local profile at
    // the market. Each sends only the same orders as a keyboard client.
    int firstWaterFrame,nextWaterAsk,lastWaterStage=-1;
    Tide lastTide;
    bool waterReady;

    Order LakeTrip(Order raw)
    {
        if(firstWaterFrame==0)firstWaterFrame=Time;
        var scene=View!;
        bool paired=Options.Has("--paired");
        int seat=paired && Hero.Kind==Kind.Iven?1:0;
        if(Time-firstWaterFrame>14800)
        {
            GD.PushError($"RESERVOIR_TIMEOUT {Hero.Kind} stage {pilgrimage?.Stage} at {Hero.At} {scene.You.Hint}");
            GetTree().Quit(1);return raw;
        }
        if(!waterReady)
        {
            if(Time-firstWaterFrame<72)return raw;
            if(paired)
            {
                var other=scene.People.Players.FirstOrDefault(b=>b.Id!=Hero.Id && !b.Bot);
                if(other==null)return raw;
                var me=scene.People.Players.First(b=>b.Id==Hero.Id);
                if(me.Group<0 || other.Group!=me.Group)
                {
                    if(Time<nextWaterAsk)return raw;
                    if(seat==0)Send(new(Verb.Invite,other.Id));
                    else if(scene.You.Inviter==other.Id)Send(new(Verb.Accept,-2,other.Id));
                    nextWaterAsk=Time+23;
                    return raw;
                }
                GD.Print($"WATER_PARTY {Hero.Kind} group={me.Group} at={Hero.At}");
            }
            waterReady=true;
            pilgrimage=new(paired?2:1,seat,Options.Has("--mistake"));
            pilgrimage.Log=s=>GD.Print("RESERVOIR "+s);
        }
        var route=pilgrimage!;
        if(route.Done)
        {
            var d=scene.You.Data;
            if(!d.Bag.Has(Trinket.Bell,true) || !d.Memories.Contains(Lake.Fold) || !d.Memories.Contains(Lake.Homecoming)
                || V.Distance(Hero.At,Lake.MillBank)>2 || route.Rings<3)
            {
                GD.PushError($"RESERVOIR_FAIL {Hero.Kind} {Hero.At} {scene.You.Hint}");
                GetTree().Quit(1);
            }
            else
            {
                GD.Print($"RESERVOIR_OK {Hero.Kind} people={(paired?2:1)} ticks={Time-firstWaterFrame} hp={Hero.Hp} rings={route.Rings} losses={route.Wipes} {Hero.At} {d.Bag.Latest}");
                CloseGame();
            }
            return raw;
        }
        Message order;
        try{order=route.Decide(scene);}
        catch(System.InvalidOperationException ex)
        {
            GD.PushError($"RESERVOIR_PATH {Hero.Kind} {ex.Message}");
            GetTree().Quit(1);return raw;
        }
        if(order.Request.Verb!=Verb.None)Send(order.Request);
        if(route.Stage!=lastWaterStage)
        {
            lastWaterStage=route.Stage;
            if(lastWaterStage is 1 or 3 or 8 or 12 or 14 or 21 or 27 or 32)Snap("Weg-"+lastWaterStage);
        }
        if(scene.People.Lake is {} water && water.Iria.Phase!=lastTide && Time-water.Iria.Since>=17)
        {
            lastTide=water.Iria.Phase;
            if(water.Iria.Turn==0 || lastTide==Tide.Clear)Snap("Weg-"+lastTide);
        }
        return order.Command with{Number=raw.Number};
    }
}
