#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Catallaxy.World;

// Values are persisted. Append future classes before the explicit creature range.
public enum Kind : byte
{
    Kael, Iven, Liora, Sera, Orren, Nyra, Fenna, Tamo, Thessa,
    Trainer=32, Moss, Otter, Root, Moth, Stag, Cairn, Ram, Newt, Willow, Matriarch, Whale, Founder,
    Bumble, Boar, Crab, Heron, Iria,
    Lynx=64, Turret, Decoy
}

// A and S belong to the classes that arrange their own bar.
public enum Slot : byte { None, Q, W, E, R, D, F, A, S, Dodge, Basic }
public enum Shape : byte { Self, Ray, Arc, Disc, Dash, Ally, Charge }

// The three paths and two technique slots of a class. Classes with a full
// character sheet use Ranks (four bits per art), Stats (seven per value) and
// Bar: which art lies on which of the eight keys, four bits each, zero is free.
public readonly record struct Loadout(byte A,byte B,byte C,byte First,byte Second,
    [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] ulong Ranks=0,
    [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] ulong Stats=0,
    [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] uint Bar=0)
{
    public const int Keys=8;
    public Art On(Slot slot)
    {
        int at=(int)slot-1;
        uint art=Sheet && at is >=0 and <Keys?Bar>>4*at&15:0;
        return art==0?Art.None:(Art)(art-1);
    }
    public Slot Key(Art art)
    {
        for(int i=1;i<=Keys;i++)if(On((Slot)i)==art)return art==Art.None?Slot.None:(Slot)i;
        return Slot.None;
    }
    Loadout Set(Slot slot,Art art)
    {
        int shift=4*((int)slot-1);
        return this with {Bar=Bar&~(15u<<shift)|(art==Art.None?0u:(uint)art+1)<<shift};
    }
    // Lays an art on a key. Whatever lay there takes the place it came from.
    public Loadout Put(Slot slot,Art art)
    {
        var from=Key(art);var there=On(slot);
        var next=from==Slot.None?this:Set(from,there);
        return next.Set(slot,art);
    }
    public Loadout Clear(Slot slot)=>Set(slot,Art.None);
    [JsonIgnore] public bool Sheet=>Ranks!=0;
    [JsonIgnore] public bool Complete=>Sheet || Points==7;
    public int Rank(Art art)=>art==Art.None?0:(int)(Ranks>>(4*(int)art)&15);
    public int Value(Stat stat)=>(int)(Stats>>(7*(int)stat)&127);
    public Loadout With(Art art,int rank)
    {
        int shift=4*(int)art;
        return this with {Ranks=Ranks&~(15UL<<shift)|(ulong)Math.Clamp(rank,0,15)<<shift};
    }
    public Loadout With(Stat stat,int value)
    {
        int shift=7*(int)stat;
        return this with {Stats=Stats&~(127UL<<shift)|(ulong)Math.Clamp(value,0,127)<<shift};
    }
    public int Points => A+B+C;
    public int this[int path]=>path switch {0=>A,1=>B,2=>C,_=>throw new ArgumentOutOfRangeException(nameof(path))};
    public bool Valid(int budget=7,int mask=63) => Sheet?World.Sheet.Valid(this):
        A<=4 && B<=4 && C<=4 && Points<=Math.Clamp(budget,0,7) &&
        First<6 && Second<6 && First!=Second && (mask&(1<<First))!=0 && (mask&(1<<Second))!=0;
    public int Technique(Slot slot) => slot switch { Slot.D=>First, Slot.F=>Second, _=>-1 };
    public static Loadout Template(int index) => index switch {
        0=>new(4,2,1,0,1),1=>new(1,4,2,2,3),2=>new(2,1,4,4,5),_=>throw new ArgumentOutOfRangeException(nameof(index))
    };
    public Loadout Spend(int path,int delta) => path switch {
        0=>this with {A=(byte)Math.Clamp(A+delta,0,4)},1=>this with {B=(byte)Math.Clamp(B+delta,0,4)},
        2=>this with {C=(byte)Math.Clamp(C+delta,0,4)},_=>this
    };
    public override string ToString()=>$"{A}/{B}/{C} · {First+1}+{Second+1}"+(Sheet?$" · {Ranks:x}/{Stats:x}":"");
}

public record Skill(string Name,string Action,Shape Shape,int Impact,int Duration,int Rest,float Reach,float Width,
    string Counter,bool Reactive=false,bool Holds=false,bool Rides=false);
public record PathSpec(string Name,string[] Steps);
public record ServiceSpec(string Name,string Action);
public record Hero(string Title,string Trait,string Color,int Health,float Speed,int Attack,int Interval,float Reach,
    Skill[] Skills,PathSpec[] Paths,ServiceSpec[] Travel)
{
    public Skill SkillAt(Slot s,Loadout build) => s switch {
        <Slot.Dodge when build.Sheet => build.On(s) is var art && art!=Art.None?Skills[(int)art]:Catalog.Free,
        Slot.A or Slot.S => Catalog.Free,
        >=Slot.Q and <=Slot.R => Skills[(int)s-1],
        Slot.D or Slot.F => Skills[4+Math.Clamp(build.Technique(s),0,Skills.Length-5)],
        Slot.Dodge => Catalog.Dodge, _ => Catalog.Basic
    };
}

public static partial class Catalog
{
    public const int Available = 9;
    public static readonly Skill Dodge=new("Ausweichen","Spurt mit kurzer Unverwundbarkeit",Shape.Dash,0,14,132,3.48f,0,"Landung abwarten",true);
    public static readonly Skill Free=new("Freier Platz","Zieh einen Skill aus dem Skillbaum hierher.",Shape.Self,0,1,0,0,0,"");
    public static readonly Skill Basic=new("Grundangriff","Zum Ziel schlagen oder feuern",Shape.Arc,9,25,33,2.77f,1.06f,"Aus der Reichweite laufen");
    static PathSpec Branch(string name,params string[] steps)=>new(name,steps);
    static readonly Hero Kael=new("Eidbrecher","Bewegung und Treffer laden Eidbruch.", "e75949", 1060, 6.05f,46,33,2.77f,
    [
        new("Spalthieb","Jeden Hieb neu zielen. Der dritte hebt Gegner an, außer mit der vierten Duellstufe.",Shape.Arc,10,26,105,3.15f,1.31f,"Dritten Schlag seitlich umgehen"),
        new("Eiserner Eid","Kurz parieren. Nahe Gegner direkt kontern. Auf Distanz erneut zielen und zurückwerfen.",Shape.Self,0,30,162,3.95f,1.6f,"Hieb verzögern",true),
        new("Bannkette","Einhängen und erneut drücken, um hinzuspringen. Im Flug den Hieb vorbereiten.",Shape.Ray,5,18,228,9.6f,.68f,"Seitlich ausweichen"),
        new("Eidbruch","8 s stärker. Hieb, Kette und Abwehr sammeln Siegel. Erneut zielen für Urteil.",Shape.Self,8,18,480,4.2f,0,"Abstand halten"),
        new("Schulterstoß","Kurz vorpreschen und den ersten Gegner seitlich versetzen.",Shape.Dash,10,21,260,3.7f,.86f,"Aus der Bahn treten"),
        new("Klingenfang","Fängt 0,8 s lang das nächste Geschoss. Erneut drücken zum Zurückwerfen.",Shape.Self,0,10,205,1.7f,0,"Zweiten Schuss nachsetzen",true),
        new("Wachwechsel","Mit Partner tauschen. Auf Boden eine Standarte setzen, 4 s zum Zurückkehren.",Shape.Ally,10,18,330,6,1.35f,"Auf neuen Helfer zielen"),
        new("Standhalten","Stand halten, halben Schaden erleiden und Kontrolle abwehren. Erneut drücken zum Lösen.",Shape.Self,0,10,300,0,0,"Außer Reichweite gehen",true),
        new("Hakenschnitt","Das nächste Ziel heranziehen, etwa über die Linie deines Fesselkreises.",Shape.Ray,10,24,235,5.3f,.84f,"Seitlich wegtreten"),
        new("Fesselkreis","Wer die Linie erstmals kreuzt, wird kurz festgehalten. Auch beim Ziehen und Stoßen.",Shape.Disc,15,27,370,6.6f,2.45f,"Im Kreis bleiben oder abwarten")
    ],
    [
        Branch("Duellant","Erster Hieb zeichnet. Zweiter Hieb trifft die Marke für 11 Grundschaden mehr","Marke getroffen? 0,8 s Zeit zum schnellen Seitenschritt durch Querbewegung","Parade verlängert das offene Zeitfenster auf mindestens 1,83 s","Nach dem dritten Hieb ein weiter Stich statt Hochwurf. Zeit zum Zielen 0,82 s"),
        Branch("Schwurwacht","Parade hält Rückstoß auf","Schützt einen Verbündeten hinter dir","Kette verbindet auch mit Helfern","Breite Parade blockt mehrfach. Automatischer Konter und Gegenwurf entfallen."),
        Branch("Kettenjäger","Kette deckt ihr Ziel auf","Kette greift an Ankern im Gelände","Im Flug seitlich laufen, um zu bremsen und den vorbereiteten Hieb abzubrechen","Nachzug reicht 6,2 m und stößt das Ziel knapp 2 m weg")
    ],
    [
        new("Feldschliff","Grundangriff auf zwei kämpfende Tiere aufteilen (70 % und 50 %)."),
        new("Geleit","Nachzügler können schneller zu dir aufschließen."),
        new("Kettensteg","Zwei Ufer für eine kurze Überfahrt verbinden.")
    ]);
    static readonly Hero Iven=new("Runenweber","Ziele durch einen Stein. Der zweite Schuss fesselt Gegner auf deinem Faden.", "4ad7e7",935,5.68f,42,37,7.35f,
    [
        new("Splitter","Durch einen Stein schießen. Erneut zielen, um von dort zu feuern.",Shape.Ray,8,22,55,11.4f,.55f,"Quer zur Flugbahn laufen"),
        new("Steinschrift","Zwei Ladungen. Setze einen Stein und triff Gegner beim Aufschlag.",Shape.Disc,12,22,98,9.4f,1.55f,"Steinrand verlassen"),
        new("Sternenfaden","Ziehe eine Linie zum Ziel oder zwischen deinen Steinen.",Shape.Ray,15,24,205,10,.88f,"Linie rechtzeitig kreuzen"),
        new("Musterbruch","Trifft am Ziel. Steine verstärken und verändern die Fläche.",Shape.Ray,48,64,880,10,2.12f,"Aus der Linie ausbrechen"),
        new("Prisma","Der nächste Splitter fächert am ersten Stein oder direkt am Stab auf.",Shape.Self,0,8,240,0,0,"Hinter dem Fächer bleiben"),
        new("Verdichtung","Ziehe Steine zum Einschlag. Setzt den ersten, falls keiner da ist.",Shape.Disc,27,37,290,9,2.1f,"Zielgebiet verlassen"),
        new("Seitenwind","Versetze den Splitter zur Seite und erhalte ein Nachbild.",Shape.Disc,6,17,200,7,1.7f,"Seitensprung abwarten"),
        new("Rückfluss","Löse den Faden mit Rückstoß auf. Ohne Faden schubst du Gegner weg.",Shape.Self,8,19,250,0,0,"Andere Seite der Linie wählen"),
        new("Schutzzeichen","Schilde im Kreis. Ein gefangener Schuss wird zum Nachbild.",Shape.Disc,0,10,190,7,2.1f,"Nah angreifen",true),
        new("Riss","Springe kurz und hinterlasse einen Stein oder weit zu einem Stein.",Shape.Dash,0,10,285,14,0,"Rune bewachen",true)
    ],
    [
        Branch("Bruch","Der erste Stein lenkt den Splitter zum zweiten","Zweiter Schnittpunkt lädt den Treffer auf","Mit E die Verbindung einmal drehen","Ein Komet trifft nach 1,23 s die Mitte statt der Linie"),
        Branch("Gezeiten","Der Steinrand bremst jeden Gegner einmal 0,4 s","Splitter verschiebt die erste Rune","Der Faden drückt Gegner quer zur Linie","Wandernde Welle mit geringerem Direktschaden"),
        Branch("Siegel","Verbündete am Faden erhalten einen Schild","Splitter verlängert die Lebenszeit einer Rune","Runen melden Feindkontakt","Eine Kuppel schützt die Gruppe. Erneut drücken, um sie zu sprengen")
    ],
    [
        new("Sternenbogen","Ein freiwilliger Heimweg zu einem bekannten Wegstein."),
        new("Rückkehranker","Für eine Reise aus Brückenhain zurück an diesen Ort."),
        new("Wegweiser","Eine begehbare Route zum bekannten Ziel zeigen.")
    ]);
    public static Hero Get(Kind kind)=>kind switch {
        Kind.Kael=>Kael,Kind.Iven=>Iven,Kind.Liora=>Liora,Kind.Sera=>Sera,Kind.Orren=>Orren,Kind.Nyra=>Nyra,Kind.Fenna=>Fenna,Kind.Tamo=>Tamo,Kind.Thessa=>Thessa,
        _=>throw new ArgumentOutOfRangeException(nameof(kind),kind,"No playable kit")
    };
    // Classes that grow by levels, attributes and a skill tree. The others
    // still use seven points on three paths.
    public static bool Sheeted(Kind kind)=>kind is Kind.Nyra or Kind.Thessa;
    public static bool Playable(Kind kind)=>(int)kind<Available;
    public static string Name(Kind kind)=>kind switch {
        Kind.Trainer=>"Stoßwache",Kind.Moss=>"Mooskappe",Kind.Otter=>"Bachotter",Kind.Root=>"Wurzelwicht",
        Kind.Moth=>"Mondfalter",Kind.Stag=>"Dornhirsch",Kind.Cairn=>"Steinhüter",Kind.Ram=>"Wolkenwidder",
        Kind.Newt=>"Rußmolch",Kind.Willow=>"Weidenkönig",Kind.Matriarch=>"Sturmleitkuh",Kind.Whale=>"Wolkenwal",
        Kind.Founder=>"Glockengießer",Kind.Bumble=>"Mosthummel",Kind.Boar=>"Korbkeiler",
        Kind.Crab=>"Porzellankrebs",Kind.Heron=>"Laternenschnabel",Kind.Iria=>"Iria", Kind.Lynx=>"Luchs",Kind.Decoy=>"Trugbild",Kind.Turret=>"Wächter",
        _=>kind.ToString()
    };
}
