#nullable enable
using System;

namespace Catallaxy.World;
public static partial class FieldNotes
{
    // One concrete attempt for each ability. Keep references to other
    // techniques conditional, since players can mix any two of the six.
    static readonly string[][] exercises=
    [
        [
            "Triff zweimal dieselbe Figur. Ziele für den dritten Hieb auf ihre Flanke.",
            "Warte, bis der Pfeil fast bei dir ist. Wirf ihn mit W zurück.",
            "Drücke E nach dem Treffer erneut. Ziele im Flug mit Q auf die Landestelle.",
            "Kette, Hieb, Parade. Dann mit R durch die Reihe zielen.",
            "Triff die Seite eines Gegners. Richte dann Q auf seine neue Position.",
            "Fange einen Pfeil. Ziele mit derselben Taste auf einen anderen Gegner.",
            "Setze die Standarte vor dem Angriff. Kehre nach dem dritten Hieb zurück.",
            "Fange einen Stoß ab und drücke sofort erneut, um weiterzulaufen.",
            "Ziehe den Gegner aus der Deckung und pariere seinen ersten Angriff.",
            "Lege den Rand quer über den Fluchtweg. Treibe dein Ziel darüber."
        ],
        [
            "Setze mit W einen Stein. Schieße hindurch und ziele bei Gold vom Stein aus.",
            "Setze den Stein neben das Ziel. Ziehe mit E eine Linie hindurch.",
            "Lege den Faden durch den Gegner. Triff ihn darauf mit dem zweiten Q.",
            "Lege die Steine auf zwei Seiten einer Gruppe und löse R aus.",
            "Schieße danach mit Q durch einen Stein. Lass den Fächer dahinter aufgehen.",
            "Ziehe beide Steine an einen Engpass und schließe ihn mit E.",
            "Setze den Seitenwind neben deine Schusslinie. Lenke Q in den Wind.",
            "Triff mit E. Warte, bis dein Ziel wieder an der Linie steht, und stoße zurück.",
            "Fange einen Pfeil im Kreis. Schieße mit Q vom Zeichen zurück.",
            "Setze mit W einen Stein hinter die Front. Springe später genau dorthin."
        ],
        [
            "Bei Gold lösen. Springe mit E zur Seite und triff die Feder erneut.",
            "Lege sie vor ein laufendes Ziel. Spanne Q, während es hineinläuft.",
            "Halte Q und springe seitlich. Löse den Schuss noch in der Luft.",
            "Ziele auf die Landung. Korrigiere mit R.",
            "Setze die Bahn über deinen Weg und spanne Q in Laufrichtung.",
            "Triff beim Ausholen. Wechsle dann die Seite und löse die Feder aus.",
            "Lege den Köder in eine Schusslinie. Nutze die Atempause zum Spannen.",
            "Fange einen nahen Gegner mit W. Triff ihn mit mehreren Pfeilen.",
            "Gleite dem Pfeil entgegen und nutze die gewonnene Spannung für Q.",
            "Lege W knapp hinter den Gegner. Stoße ihn in den scharfen Ring."
        ],
        [
            "Setze W zwischen euch. Schieße durch die Blüte auf einen Gegner.",
            "Lege den Kreis über Freund und Feind. Öffne die Blüte mit Q.",
            "Ziele hinter den Gegner. Laufe seitlich und hole die Glocke bei Gold.",
            "Beobachte den goldenen Takt und gib mit R den nächsten Einsatz.",
            "Wähle einen gebremsten Gefährten über die Gruppe und löse ihn.",
            "Setze E hinter einen Gegner. Eröffne den Takt und rufe die Glocke.",
            "Warte auf den Beginn eines starken Zaubers. Triff vor dem Abschuss.",
            "Setze das Echo seitlich. Ziele mit Q so, dass sich beide Wellen kreuzen.",
            "Setze die Glocke vor dich. Ziele zum Gleiten direkt auf ihre Spur.",
            "Lege den Kreis zwischen euch. Verlasse ihn, wenn Verfolger nah sind."
        ],
        [
            "Beginne mit einem Grundangriff. Nutze die Markierung für Q.",
            "Gehe langsam rückwärts. Halte den Schild in der Schusslinie.",
            "Stürme zum Gegner und nutze den vorbereiteten Stoß mit Q.",
            "Stelle die Linie quer in einen Engpass. Bewache eine ihrer Flanken.",
            "Verankere dich vor dem Rückstoß und halte mit W die Front.",
            "Drehe dich zum anlaufenden Gegner. Triff kurz vor dem Zusammenprall.",
            "Lass die Verfolger herankommen. Treibe sie von einem Freund weg.",
            "Halte das Ziel mit der Lanze fest. Schließe mit E auf.",
            "Kreuze den Weg eines fliehenden Gefährten mit der Spur.",
            "Warte auf die Fessel. Ziele auf deinen Freund oder direkt auf dich."
        ],
        [
            "Wirf beide Klingen und rufe sie mit derselben Taste zurück. Steh so, dass das Ziel auf dem Rückweg liegt.",
            "Schick den Schatten hinter das Ziel. Wirf die Klinge, beide treffen aus zwei Richtungen. Dann tausche.",
            "Ziele auf eine Wand und halte den Zeiger danach dorthin, wo du landen willst. Wirf im Flug die Klinge.",
            "Fülle den Mond mit drei verschiedenen Treffern. Beende es unter der roten Marke am Lebensbalken.",
            "Bleibe dicht am Ziel und folge ihm mit dem Zeiger. Mit einer Wand dahinter hält der letzte Hieb es fest.",
            "Umlaufe dein Ziel im Nebel. Der erste Hieb springt hin und trifft kritisch.",
            "Lege die Kuppel zwischen dich und die Schützen. Kämpfe mit einem Gegner allein darin.",
            "Warte auf das Ausholen und drücke erst dann. Danach stehst du hinter dem Angreifer.",
            "Warte, bis dein Gegner einen Schild oder seinen wichtigsten Skill nutzt. Dann stiehl beides.",
            "Vergifte deine Klingen, staple das Gift am ersten Gegner und wirf die Klinge durch ihn auf den nächsten."
        ],
        [
            "Schicke den Luchs mit W voraus. Triff dieselbe Beute mit dem Speer.",
            "Gib dem Luchs eine Seite vor. Greife von der anderen Seite an.",
            "Hol den Luchs rechtzeitig zurück. Er muss dich vor dem Treffer erreichen.",
            "Baut mit abwechselnden Treffern Bindung auf. Kreuze beide Sprungbahnen.",
            "Rufe den Luchs auf die andere Flanke. Greife das Ziel von vorn an.",
            "Wirf zuerst Q. Triff die markierte Beute aus der Nähe.",
            "Lies die jüngste Bewegung, bevor du den Luchs losschickst.",
            "Erzeuge mit W zwei Verstecke und springe vom einen ins andere.",
            "Rufe den Luchs in die Flugbahn eines ankommenden Pfeils.",
            "Lege den Kreis vor die Gruppe, wenn sie ein bremsendes Feld durchquert."
        ],
        [
            "Baue mit W deinen Wächter. Ziele mit Q in den Weg des Gegners.",
            "Decke eine Seite ab. Feuere von der anderen Seite mit Q.",
            "Versetze das Gerät aus der Gefahr. Ziele zum Bergen auf dich.",
            "Erst W. Halte den Kessel kühl, solange du auf eine Gelegenheit wartest.",
            "Zünde den Bolzen an einem Ziel im Engpass. Sperre den Rückweg.",
            "Ziele vom Wächter aus an einer Deckung vorbei.",
            "Setze die Platte vor die Gruppe. Betritt sie und drücke V.",
            "Warte auf den Nahkämpfer. Stoße ihn in das Schussfeld der Wacht.",
            "Gehe in Deckung. Bleibe bis zum Ende der Kühlung stehen.",
            "Lenke einen Pfeil von der Wacht ab und richte sie dann mit E neu aus."
        ],
        [
            "Halte die Taste und lass im hellen Feld des Balkens los. Tippe, wenn jemand zu nah steht.",
            "Tippe auf dein Ziel und halte danach auf dieselbe Stelle. Der Nasse friert ein.",
            "Setze den Felsen vor die Füße deines Gegners oder zwischen euch. Schiebe ihn mit dem Windstoß los.",
            "Halte dein Ziel erst mit Frost oder Sog fest. Dann lege den Weltenklang auf die Stelle.",
            "Triff mit Grundangriffen. Klicke dein Ziel an: Tippen schickt eine Sphäre, Halten alle.",
            "Klicke mit den Sphären ein Ziel außer Reichweite an und springe hin. Sie fliegen bei der Ankunft los.",
            "Klicke einen Freund an. Wer in den Teich unter ihm läuft, wird nass.",
            "Lass die Mauer hinter deinem Gegner wachsen und stoße ihn mit dem Windstoß dagegen.",
            "Lege die Flammen quer in den Weg einer Monstergruppe und bleibe dahinter.",
            "Mach erst mehrere Gegner mit der Welle nass. Dann klicke einen von ihnen an.",
            "Setze den Sog zwischen Gegner und einen Felsen. Danach trifft der Weltenklang alle auf einmal.",
            "Warte auf den stärksten Angriff deines Gegners und schließe dich erst dann ein."
        ]
    ];

    public static string Drill(Kind kind,Loadout sheet,int index)
    {
        if(index<0)return "Rolle quer durch den Angriff. Entscheide schon vorher, wo du landen willst.";
        if((uint)index>=exercises[(int)kind].Length || !Catalog.Playable(kind))throw new ArgumentOutOfRangeException();
        bool Has(int k)=>sheet.First==k || sheet.Second==k;
        return (kind,index) switch
        {
            (Kind.Kael,1) when sheet.B==4=>"Stelle dich vor einen Freund. Blocke zweimal, ohne ihm den Rücken zuzukehren.",
            (Kind.Kael,8) when Has(5)=>"Ziehe das Ziel über den Rand des Fesselkreises. Gehe mit Q nach.",
            (Kind.Kael,9) when Has(4)=>"Setze den Rand zwischen euch und ziehe das Ziel mit Hakenschnitt darüber.",
            (Kind.Iven,3) when sheet.C==4=>"Fange Schüsse im Kern. Drücke erneut, bevor die Angreifer entkommen.",
            (Kind.Iven,3) when sheet.B==4=>"Lege die Linie hinter eine Gruppe und schicke die Welle auf dich zu.",
            (Kind.Liora,0) when sheet.C==4=>"Springe mit E zur Seite und triff die Feder aus dem neuen Winkel.",
            (Kind.Liora,1) when sheet.C==4=>"Lege sie vor das Ziel. Triff bei der Fessel aus einem zweiten Winkel.",
            (Kind.Liora,2) when sheet.C==4=>"Nach dem dritten Pfeil seitlich springen und mit einem Grundangriff treffen.",
            (Kind.Liora,4) when sheet.C==4=>"Setze die Bahn über deinen Weg und feuere die drei Pfeile im Laufen.",
            (Kind.Liora,6) when sheet.C==4=>"Lass den Köder den ersten Pfeil nehmen und antworte mit drei Schüssen.",
            (Kind.Sera,1) when sheet.A>=3=>"Lege W auf den ersten Freund. Schicke mit E die zweite Heilung zum nächsten.",
            (Kind.Sera,3) when sheet.B==4=>"Lenke die Mitte beim nächsten Einsatz auf einen zaubernden Gegner.",
            (Kind.Sera,3) when sheet.C==4=>"Laufe mit den Verletzten und verstärke die Schläge bei Gold mit R.",
            (Kind.Orren,3) when sheet.B==4=>"Triff die gegnerische Schutzlinie und stürme mit E durch die Bresche.",
            (Kind.Fenna,3) when sheet.B==4=>"Schicke den Luchs vor euch. Prüfe das Gelände vor dem Angriff.",
            (Kind.Fenna,3) when sheet.C==4=>"Lass den Luchs eure Stellung schützen und verteidige den Rand mit Q.",
            (Kind.Fenna,5) when sheet.A==0=>"Triff die Beute aus der Nähe. Für die Fessel brauchst du Rudel auf Stufe 1.",
            (Kind.Tamo,3) when sheet.A==4=>"Baue mit W seitlich auf und richte R vom Gerät aus auf eine Gegnerreihe.",
            (Kind.Tamo,3) when sheet.B==4=>"Baue mit W auf offenem Boden. Falte die Wacht quer zum Angriff aus.",
            (Kind.Tamo,3) when sheet.C==4=>"Stelle den Wächter mit W bei der Gruppe auf. Lass ihn Verletzte heilen.",
            _=>exercises[(int)kind][index]
        };
    }
}
