#nullable enable
using System;
using static System.MathF;

namespace Catallaxy.World;

public enum Element:byte { Fire,Water,Air,Earth }
// Thessa's half of the character sheet. Every element owns one column of the
// tree. The orbs and the great chord belong to all of them.
public static class ElementBook
{
    public static readonly StatSpec[] Stats=
    [
        new("STR","Stärke","Schaden des Stabs und Haltbarkeit von Fels und Mauer."),
        new("AGI","Beweglichkeit","Angriffstempo, Lauftempo und FLEE gegen Grundangriffe."),
        new("VIT","Vitalität","Lebenspunkte, Abwehr und kürzere Betäubung."),
        new("INT","Geist","Schaden aller Zauber. Mehr SP und schnellere Erholung."),
        new("DEX","Geschick","Schneller voll aufgeladen und kürzere Abklingzeit."),
        new("LUK","Glück","Lädt den kritischen Zauber schneller auf. Kein Zufall: Der KRIT-Balken zeigt ihn an.")
    ];

    public static readonly ArtSpec[] Arts=
    [
        new("Glutlanze","Tippen: schneller Feuerball. Halten: eine Lanze mit doppelter Reichweite. Feuer sprengt Felsen zu Splittern und macht aus Wasser Dampf.",-2,0,[],
            [(4,"Voll geladen durchschlägt die Lanze jedes Ziel"),(7,"Im perfekten Moment explodiert sie an jedem Ziel"),(10,"Ein Feuerdrache, breiter und mit mehr Reichweite")]),
        new("Quell","Tippen: ein Teich, der nass macht und bremst. Halten: Der Teich kommt sofort, beim Loslassen schießt ein Strahl daraus hoch und wirft Gegner in die Luft.",-1,0,[],
            [(4,"Der Strahl ist breiter"),(7,"Er schießt aus allen deinen Teichen zugleich"),(10,"Danach ist es ringsum nass und eiskalt")]),
        new("Steinring","Tippen: Ein Fels bricht hervor, wirft hoch und bleibt stehen. Halten: Steine kreisen um dich, fangen Schüsse ab und laden dein Feuer. Nochmal drücken: Der Ring zerbricht und stößt Gegner weg.",2,0,[],
            [(4,"Fünf Steine im Ring, zwei Felsen zugleich"),(7,"Der Einschlag bremst im weiten Kreis"),(10,"Sechs Steine im Ring, drei Felsen zugleich")]),
        new("Weltenklang","Alles, was du im Kreis stehen hast, bricht zugleich los: Teiche, Eis, Steine, Flammen, Wirbel. Drei verschiedene Elemente rufen den Kometen. Ohne Aufbau nur ein Windstoß.",2,3,[(Art.Stone,1)],
            [(4,"Der Kreis bremst alle darin"),(7,"Zieht Gegner und deine Elemente zur Mitte"),(10,"Nach dem Kometen hallt der Klang noch einmal nach")]),
        new("Sphären","Grundangriffe laden bis zu fünf im zuletzt genutzten Element. Tippen schickt eine, Halten alle. Klick auf dich: trinken. Berührung löst eine aus.",-2,3,[],
            [(4,"Ein perfekt geladener Zauber lädt sofort eine Sphäre"),(7,"Sphären springen auch auf Trockene weiter"),(10,"Nach fünf Sphären kehrt die erste zurück")]),
        new("Windsprung","Schnell zur gewählten Stelle. Wasser auf dem Weg gefriert und trägt dich. Am Start bleibt ein Wirbel, der Verbündete schneller macht.",1,1,[(Art.Bolt,1)],
            [(4,"Die Landung stößt Gegner weg"),(7,"Ein zweiter Sprung ohne Kosten"),(10,"Der Wirbel saugt Gegner an")]),
        new("Quellsegen","Verbündeten oder dich selbst anklicken. Ein Schild aus Wasser, darunter ein Teich.",-1,1,[(Art.Flood,2)],
            [(4,"Löst Fesseln und Verlangsamung"),(7,"Schützt auch den nächsten Verbündeten"),(10,"Heilt beim Auftragen")]),
        new("Steinwall","Eine Mauer quer vor deinem Zeiger. Halten macht sie breiter, Umschalt dreht sie längs. Sie hält Gegner und Schüsse auf.",2,1,[(Art.Rock,2)],
            [(4,"Wer im Weg steht, wird gebremst"),(7,"Die Mauer schließt sich an beiden Enden"),(10,"Verbündete an der Mauer sind geschützt")]),
        new("Feuerwand","Flammen quer vor deinem Zeiger. Halten macht sie breiter, Umschalt dreht sie längs. Wer durchgeht, brennt. Kleine Monster prallen ab.",-2,1,[(Art.Ember,2)],
            [(4,"Brennt zwei Sekunden länger"),(7,"Deine Feuerbälle werden darin größer"),(10,"Wer brennt, wird auch gebremst")]),
        new("Blitzschlag","Läuft vom Ziel weiter über Nasse, Teiche und deine Steine, immer zum Zeiger hin. Nochmal drücken entlädt den Blitz dort, wo er gerade ist, und betäubt Nasse.",1,0,[],
            [(4,"Springt sechs Mal statt drei Mal"),(7,"Trifft die Entladung mehrere, lädt sie eine Luftsphäre"),(10,"Nach der ersten Entladung läuft er noch einmal weiter")]),
        new("Sog","Ein Wirbel zieht Gegner, Monster und deine Felsen in die Mitte. Er zieht stetig, wer dagegen läuft, kommt frei.",1,3,[(Art.Breeze,2)],
            [(4,"Größerer Wirbel"),(7,"Zieht deine Teiche und Flammen mit"),(10,"Am Ende stößt er alle in die Luft")]),
        new("Eishülle","Dich oder Verbündete in Eis schließen. Unverwundbar, aber unbeweglich. Danach ist es ringsum eiskalt.",-1,3,[(Art.Tide,2)],
            [(4,"Heilt, solange das Eis hält"),(7,"Das Aufbrechen macht Gegner nass"),(10,"Löst alles, was dich festhält")]),
        new("Feuerherz","Mehr Schaden mit Feuer.",-2,2,[(Art.Blaze,1)],
            [(5,"Brennende Gegner nehmen von Feuer mehr Schaden"),(10,"Der perfekte Moment trifft noch härter")],true),
        new("Gezeiten","Mehr Schaden mit Wasser. Teiche und Eis bleiben länger, SP kehren schneller zurück.",-1,2,[(Art.Spring,1)],
            [(5,"An jedem Wasser kehren SP doppelt so schnell zurück"),(10,"Zerspringendes Eis trifft Gegner daneben")],true),
        new("Windkunde","Mehr Schaden mit Luft. Schneller laufen und aufladen.",1,2,[(Art.Gale,1)],
            [(5,"Windstoß ist eine Sekunde früher bereit"),(10,"Windstoß schiebt ein Viertel weiter")],true),
        new("Erdkunde","Mehr Schaden mit Erde. Mehr Abwehr, zähere Felsen und Mauern.",2,2,[(Art.Bulwark,1)],
            [(5,"Felsen stehen fünf Sekunden länger"),(10,"Wer gegen Hartes prallt, ist länger betäubt")],true)
    ];

    public static readonly string[] Names=["Feuer","Wasser","Luft","Erde"];

    public static Element Of(Art art)=>art switch
    {
        Art.Ember or Art.Blaze or Art.Flame=>Element.Fire,Art.Flood or Art.Spring or Art.Shell or Art.Tide=>Element.Water,
        Art.Orbs or Art.Gale or Art.Bolt or Art.Vortex or Art.Breeze=>Element.Air,_=>Element.Earth
    };
    static Art Lore(Element e)=>e switch {Element.Fire=>Art.Flame,Element.Water=>Art.Tide,Element.Air=>Art.Breeze,_=>Art.Stone};
    public static float Skill(Loadout kit,Element e)=>1+.015f*kit.Rank(Lore(e));
    public static readonly Primer Primer=new(Stats,Arts,
        Sheet.Make([1,1,1,0,0,0,0,0,0,0,0,0,0,0,0,0],[1,1,1,1,1,1],[Art.Ember,Art.Flood,Art.Rock],1),
        Sheet.Make([10,7,7,7,7,4,1,4,4,4,1,1,2,2,2,1],[9,30,45,90,70,30],[Art.Ember,Art.Flood,Art.Rock,Art.Concord,Art.Orbs,Art.Gale,Art.Bulwark,Art.Bolt],1),
        [
            (Art.Orbs,1),(Art.Bolt,1),(Art.Ember,2),(Art.Flood,2),(Art.Rock,2),(Art.Gale,1),(Art.Bulwark,1),(Art.Stone,1),(Art.Concord,1),(Art.Ember,4),
            (Art.Flood,4),(Art.Orbs,4),(Art.Bolt,4),(Art.Concord,4),(Art.Ember,10),(Art.Rock,4),(Art.Gale,4),(Art.Bulwark,4),(Art.Flood,7),(Art.Orbs,7),
            (Art.Rock,7),(Art.Concord,7),(Art.Blaze,4),(Art.Spring,1),(Art.Tide,2),(Art.Breeze,2),(Art.Shell,1),(Art.Vortex,1),(Art.Flame,2)
        ],
        [(Stat.Int,90),(Stat.Dex,70),(Stat.Vit,45),(Stat.Agi,30),(Stat.Luk,30)]);

    public static Derived Derive(Loadout kit,Hero body)
    {
        int str=kit.Value(Stat.Str),agi=kit.Value(Stat.Agi),vit=kit.Value(Stat.Vit),
            mind=kit.Value(Stat.Int),dex=kit.Value(Stat.Dex),luk=kit.Value(Stat.Luk);
        int wind=kit.Rank(Art.Breeze),stone=kit.Rank(Art.Stone),tide=kit.Rank(Art.Tide);
        float magic=mind+(mind/7)*(mind/7);
        return new(
            Blade:1+(str+mind*.35f)*.0014f,
            Moon:1+magic*.0011f,
            Interval:body.Interval*Max(.6f,1-(agi+dex*.25f)*.0034f),
            Windup:(1-dex*.0032f)*(1-wind*.012f),
            Haste:1-dex*.0022f,
            Flee:Min(28,agi*.16f+luk*.03f),
            Crit:Min(50,luk*.4f),
            CritPower:1.35f+luk*.0015f,
            Defence:vit*.0018f+stone*.005f,
            Tenacity:vit*.004f,
            Health:(int)(body.Health*MageTable.Health*(.94f+vit*.0036f+stone*.004f)),
            Sp:100+mind*.8f,
            Regen:(8+mind*.05f+tide*.2f)/Battle.Hz,
            Speed:body.Speed*MageTable.Speed*(1+wind*.006f+agi*.0004f),
            Reach:body.Reach);
    }
}
