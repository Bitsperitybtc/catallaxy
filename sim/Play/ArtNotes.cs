#nullable enable
using System.Collections.Generic;
using System.Globalization;

namespace Catallaxy.World;

// The numbers behind each node of the skill tree, read from the running
// rules. The book compares two sheets line by line.
public static class ArtNotes
{
    static readonly CultureInfo tongue=CultureInfo.GetCultureInfo("de-DE");
    static string Whole(float v)=>((int)v).ToString();
    static string Metres(float v)=>v.ToString("0.0",tongue)+" m";
    static string Seconds(float ticks)=>(ticks/Battle.Hz).ToString("0.0",tongue)+" s";
    static string Share(float v)=>v.ToString("0.#",tongue)+" %";

    // The key an art answers to. Paws belong to the roll.
    public static Slot Key(Loadout kit,Art art)=>kit.A==0 && art==Art.Paws?Slot.Dodge:kit.Key(art);

    // Reads a technique as if it were equipped, also when it is not.
    public static List<(string Name,string Value)> Facts(Battle sim,Unit body,Loadout kit,Art art)
    {
        var old=body.Build;
        Slot slot=Key(kit,art);
        if(slot==Slot.None && !Sheet.Spec(kit,art).Passive){slot=Slot.Q;kit=kit.Put(slot,art);}
        body.Build=kit;
        var rows=new List<(string Name,string Value)>();
        var spec=slot==Slot.None?null:sim.Description(body,slot,ActionStep.First);
        void Row(string name,string value)=>rows.Add((name,value));
        if(kit.A==1)Elements(body,kit,art,spec,Row);else Night(body,kit,art,spec,Row);
        if(spec!=null)Row("Abklingzeit",Seconds(spec.Rest));
        if(slot!=Slot.None && Battle.Cost(body,slot) is >0 and var cost)Row("Kosten",cost+" SP");
        body.Build=old;
        return rows;
    }
    static void Night(Unit u,Loadout kit,Art art,Skill? spec,System.Action<string,string> Row)
    {
        int n=kit.Rank(art);
        string Hit=Whole(Battle.Power(u,art));
        switch(art)
        {
            case Art.Cut:
                Row("Wurf",Hit);Row("Rückweg",Whole(Battle.ReturnPower(u)));
                Row("Wurfweite",Metres(spec!.Reach));Row("Abpraller",Battle.Bounces(n).ToString());break;
            case Art.Shade:
                Row("Stärke der Kopie",Share(100*Battle.ShadeShare(n)));Row("Reichweite",Metres(spec!.Reach));
                Row("Schatten bleibt",Seconds(Battle.ShadeTime(n)));break;
            case Art.Hook:
                Row("Treffer",Hit);Row("Reichweite",Metres(spec!.Reach));Row("Schwung von der Wand",Metres(Battle.SwingLength(n)));
                Row("Ohne Halt",Metres(spec.Reach*.68f));break;
            case Art.Rift:
                Row("Schaden",Hit);Row("In der Mitte",Whole(Battle.Power(u,art)*Battle.MoonCore));
                Row("Je Klinge","+"+Whole(Battle.Power(u,art)*Battle.BladeAnswer));Row("Schatten","+"+Whole(Battle.Power(u,art)*Battle.ShadeAnswer*Battle.ShadeShare(System.Math.Max(1,kit.Rank(Art.Shade)))));
                Row("Hinrichtung unter",Share(100*Battle.Verdict(u)));Row("je Mondphase","+"+Share(2.5f));
                Row("Sprungweite",Metres(spec!.Reach));break;
            case Art.Dance:Row("Hiebe",$"{Battle.DanceHits(n)} × {Hit}");Row("Reichweite",Metres(spec!.Reach));break;
            case Art.Veil:Row("Unsichtbar",Seconds(Battle.VeilTime(n)));Row("Aufflackern","0,5 s");break;
            case Art.Dark:Row("Radius",Metres(spec!.Width));Row("Hält",Seconds(Battle.DuskTime(n)));Row("Reichweite",Metres(spec.Reach));break;
            case Art.Parry:Row("Zeitfenster",Seconds(Battle.ParryTime(n)));Row("Gegenschnitt",Hit);break;
            case Art.Steal:
                Row("Schild",Whole(30+4*n)+" + gestohlener");Row("Tempo",Seconds(Battle.StealTime(n)));
                Row("Letzter Skill","+"+Seconds(Battle.StealRest(n)));Row("Reichweite",Metres(spec!.Reach));break;
            case Art.Venom:
                Row("Je Stapel",Whole(Battle.Power(u,art)*2)+" je Sekunde");Row("Volle fünf",Whole(Battle.Power(u,art)*2*Battle.VenomCap)+" je Sekunde");
                Row("Klingen bleiben giftig",Seconds(Battle.CoatTime(n)));break;
            case Art.Twin:
                Row("Vollmond",Hit);Row("bei fast besiegten Zielen",Whole(Battle.Power(u,art)*2));
                Row("Phasen bleiben",Seconds(Battle.PhaseTime(u)));break;
            case Art.Edge:
                Row("Klingenschaden","+"+Share(1.2f*n));Row("Kritische Wucht","× "+u.Traits.CritPower.ToString("0.00",tongue));
                Row("Schlagreichweite",u.Traits.Reach.ToString("0.00",tongue)+" m");break;
            case Art.Thread:
                Row("Heilung je Sieg",Whole(u.MaxHp*.006f*n));Row("Hinrichtung","+"+Share(.4f*n));
                Row("Seelen",$"{u.Souls} von {Battle.SoulCap}, je +1,5 % Schaden");break;
            case Art.Paws:Row("FLEE","+"+(1.2f*n).ToString("0.0",tongue));Row("Lauftempo","+"+Share(.6f*n));break;
        }
    }
    static void Elements(Unit u,Loadout kit,Art art,Skill? spec,System.Action<string,string> Row)
    {
        int n=kit.Rank(art);
        float power=Battle.MagePower(u,art);
        string Hit=Whole(power);
        string Lasts(Element e)=>Seconds(Battle.EssenceTime(u,e));
        switch(art)
        {
            case Art.Ember:
                Row("Tippen",Hit+" auf "+Metres(9+.1f*n));Row("Volle Lanze",Whole(power*Battle.LanceForce)+" auf "+Metres(Battle.LanceReach(n)));
                Row("Voll geladen nach",Seconds(Battle.FullAt(u)));break;
            case Art.Flood:
                Row("Teich",Metres(Battle.PoolRadius(n))+" Radius, bremst");Row("Voller Strahl",Hit);
                Row("Warnung vor dem Strahl",Seconds(Battle.JetDelay));Row("Teich bleibt",Lasts(Element.Water));break;
            case Art.Rock:
                Row("Hervorbrechen",Hit);Row("Geschobener Fels",Whole(power*Battle.RollForce));
                Row("Fels",Whole(Battle.WallHealth(u,art)*.8f)+" LP");Row("Fels bleibt",Seconds(Battle.StoneTime(u)));
                Row("Voller Ring",Battle.GirdLimit(n)+" Steine, je "+Whole(Battle.GirdGuard(n))+" Schaden abgefangen");break;
            case Art.Concord:Row("Windstoß",Whole(power*Battle.ChordGust));Row("Je Element","+"+Whole(power*Battle.ChordVoice));
                Row("Komet ab drei Elementen","+"+Whole(power*Battle.ChordComet));Row("Höchstens",Whole(power*Battle.ChordCap));Row("Radius",Metres(spec!.Width));break;
            case Art.Orbs:Row("Je Sphäre",Hit);Row("Feuer","brennt · Trunk: lädt schneller");Row("Wasser","nass · Trunk: heilt "+Share(100*Battle.SipHeal));Row("Luft","schiebt, kühlt · Trunk: Tempo");Row("Erde","stößt · Trunk: Stein, Schild");Row("Reichweite",Metres(spec!.Reach));break;
            case Art.Gale:Row("Sprungweite",Metres(spec!.Reach));Row("Wirbel bleibt",Lasts(Element.Air));break;
            case Art.Spring:Row("Schild",Hit);Row("Hält",Seconds(170+4*n));Row("Reichweite",Metres(spec!.Reach));break;
            case Art.Bulwark:Row("Volle Breite",Metres(2*Battle.WallHalf(n)));Row("Hält aus",Whole(Battle.WallHealth(u,art))+" LP");Row("Bleibt",Lasts(Element.Earth));break;
            case Art.Blaze:Row("Brennen",Whole(power*4)+" je Sekunde");Row("Volle Breite",Metres(2*Battle.BlazeHalf(n)));Row("Bleibt",Seconds(Battle.BlazeTime(n)));Row("Stößt Monster ab",(12+2*n)+" Mal");break;
            case Art.Bolt:Row("Entladung",Hit);Row("Im Vorbeilaufen",Whole(power*Battle.PassForce));Row("Springt",Battle.Leaps(n)+" Mal bis "+Metres(Battle.LeapReach));Row("Nasse betäubt",Seconds(Battle.ShockHold));Row("Reichweite",Metres(spec!.Reach));break;
            case Art.Vortex:Row("Radius",Metres(spec!.Width));Row("Hält",Seconds(Battle.VortexTime(n)));Row("Schaden",Whole(power*3)+" je Sekunde");break;
            case Art.Shell:Row("Hält",Seconds(Battle.ShellTime(n)));Row("Reichweite",Metres(spec!.Reach));Row("Kältekreis",Metres(2.9f));break;
            default:
                var e=ElementBook.Of(art);
                Row("Schaden mit "+ElementBook.Names[(int)e],"+"+Share(1.5f*n));
                if(e==Element.Water)Row("SP je Sekunde","+"+(.2f*n).ToString("0.0",tongue));
                if(e==Element.Air){Row("Lauftempo","+"+Share(.6f*n));Row("Aufladezeit","− "+Share(1.2f*n));}
                if(e==Element.Earth){Row("Abwehr","+"+Share(.5f*n));Row("Mauer hält aus",Whole(Battle.WallHealth(u,Art.Bulwark)));}
                break;
        }
    }

    public static (string Name,string Value,string Meaning)[] Status(Unit u)
    {
        var t=u.Traits;
        return
        [
            ("ATK",Whole(u.Kit!.Attack*t.Blade),"Schaden eines Grundangriffs"),
            ("MATK",Share(t.Moon*100),u.Kind==Kind.Thessa?"Kraft aller Zauber":"Kraft von Gift und Vollmond"),
            ("ASPD",t.Aspd.ToString(),(Battle.Hz/t.Interval).ToString("0.00",tongue)+" Angriffe je Sekunde"),
            ("CRIT",Share(t.Crit),"Aufladung je Treffer   ·   × "+t.CritPower.ToString("0.00",tongue)),
            ("FLEE",Share(t.Flee),"Aufladung je Grundangriff auf dich"),
            ("DEF",Share(t.Defence*100),"Weniger Schaden"),
            ("LP",u.MaxHp.ToString(),"Lebenspunkte"),
            ("SP",Whole(t.Sp),(t.Regen*Battle.Hz).ToString("0.0",tongue)+" je Sekunde zurück"),
            ("CAST",Share(100-t.Windup*100),"Kürzeres Ausholen"),
            ("CD",Share(100-t.Haste*100),"Kürzere Abklingzeit"),
            ("RES",Share(t.Tenacity*100),"Kürzere Betäubung"),
            ("MOVE",t.Speed.ToString("0.00",tongue),"Meter je Sekunde")
        ];
    }
}
