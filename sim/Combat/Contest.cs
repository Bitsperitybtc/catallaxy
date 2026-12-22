#nullable enable
using System;

namespace Catallaxy.World;
public sealed partial class Battle
{
    // One ruleset for players and their companions in duels, on the bridge
    // and in the keep. No lookup by opponent, side, input method or result.
    public int ContestStart;
    // Singing while walking also gives the caster substantially more
    // uptime in a duel. Separate self-sustain from helping an ally.
    public const int CantorDamage=50,CantorSelfWard=50,CantorSelfHeal=40,CantorAllyHeal=65;
    static bool Contest(Unit actor)=>actor.Side is War.West or War.East;
    static int Scale(int raw,int percent)=>raw<=0?0:Math.Max(1,(raw*percent+50)/100);
    int Crowd(Unit u,Field zone,int percent)
    {
        if(!Contest(u))return 100;
        int n=0;
        foreach(var v in Actors)
            if(v.Player && Enemies(u,v) && v.Safe<=Now && zone.Contains(v.At) && ++n==2)return percent;
        return 100;
    }
    // Wide area kits convert a single cast into many hits on team maps.
    // These are static map rules shown at enlistment, never adjusted in play.
    public static int TeamPower(Kind kind)=>kind switch
    {
        Kind.Kael=>92,Kind.Iven=>83,Kind.Liora=>131,Kind.Sera=>73,Kind.Orren=>104,Kind.Nyra=>101,Kind.Thessa=>70,
        Kind.Fenna or Kind.Lynx=>118,Kind.Tamo or Kind.Turret=>112,_=>100
    };
    int Arrival(Unit u,Shot shot)
    {
        if(!Contest(u))return shot.Power;
        // Keep the directed second shot at full value. The inexpensive
        // first hit and the two fan blades carry less.
        if(shot.Kind==ShotKind.Shard)return Scale(shot.Power,68);
        if(shot.Kind is not (ShotKind.Arrow or ShotKind.Pierce))return shot.Power;
        int age=Now-shot.Start;
        // The arrow gains power in flight. Sidestepping is easier at long range.
        return Scale(shot.Power,age>=14?117:age<8?86:100);
    }
    int ContestPower(Unit from,Unit victim,int raw)
    {
        if(!Contest(from))return raw;
        var slot=Source(from);
        // Wide sweeps and ground effects cannot incidentally erase a pet in
        // a scrum. Single target attacks retain full counterplay.
        if(victim.Pet && (from.Kind==Kind.Iven && slot is Slot.W or Slot.E or Slot.R ||
            from.Kind==Kind.Kael && slot is Slot.W or Slot.Q || from.Kind==Kind.Sera && slot is Slot.R or Slot.E))
            raw=Scale(raw,75);
        var kit=from.Build;
        int percent=(from.Kind,slot) switch
        {
            (Kind.Kael,Slot.Q) when from.Action.Step==ActionStep.Follow=>68,
            (Kind.Kael,Slot.Q)=>89,
            (Kind.Kael,Slot.E)=>121,
            (Kind.Kael,_)=>92,
            (Kind.Iven,Slot.W)=>65,
            (Kind.Iven,Slot.Q) when kit.B==4=>96,
            (Kind.Iven,Slot.Q) when kit.C==4=>70,
            (Kind.Iven,Slot.Q)=>77,
            (Kind.Iven,Slot.R or Slot.E) when kit.B==4=>146,
            (Kind.Iven,Slot.R) when kit.A==4=>90,
            (Kind.Liora,Slot.Q)=>kit.C==4?114:126,
            (Kind.Liora,Slot.Basic)=>117,
            (Kind.Sera,_)=>CantorDamage,
            (Kind.Liora,Slot.W)=>120,
            (Kind.Orren,Slot.R) when kit.B==4=>82,
            (Kind.Orren,Slot.Q) when kit.C==4=>109,
            (Kind.Orren,Slot.D or Slot.F)=>86,
            (Kind.Fenna,Slot.R)=>64,
            (Kind.Fenna,Slot.D or Slot.F) when kit.Technique(slot)==1=>64,
            // Her full net runs at arena pace here. The field keeps the raw values.
            (Kind.Nyra,_)=>53,
            (Kind.Thessa,Slot.Basic)=>30,
            (Kind.Thessa,_)=>Skilled(from,slot) switch {Art.Ember=>36,Art.Flood=>34,Art.Rock or Art.Bulwark=>28,Art.Concord=>70,_=>38},
            (Kind.Tamo,Slot.Q)=>135,
            (Kind.Tamo,Slot.Basic)=>123,
            (Kind.Tamo,Slot.D or Slot.F) when kit.Technique(slot) is 0 or 3=>76,
            (Kind.Turret,Slot.Basic)=>139,
            (Kind.Turret,Slot.R)=>133,
            (Kind.Turret,_)=>118,
            _=>100
        };
        if(Ground is Province {Arena:WarMode.Bridge or WarMode.Siege})
            return Scale(raw,(percent*TeamPower(from.Kind)+50)/100);
        return Scale(raw,percent);
    }
}
