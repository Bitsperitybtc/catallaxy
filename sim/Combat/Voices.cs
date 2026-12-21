#nullable enable
namespace Catallaxy.World;
public static partial class Catalog
{
    static readonly Hero Liora=new("Windläuferin","Kreuzwind · Volltreffer und Fallen setzen Federn. Aus einem neuen Winkel treffen.","80dea0",878,6.35f,43,35,7.93f,
    [
        new("Zugwind","Halten und bei Gold lösen. Durchdringt Gegner und setzt eine Feder für Kreuzwind.",Shape.Charge,6,24,94,12.4f,.55f,"Schräg zur Sehne laufen"),
        new("Schlinge","Nach 0,32 s scharf. Fesselt im Kreis und setzt eine Feder.",Shape.Disc,12,24,270,8.2f,1.26f,"Am Ring vorbeigehen"),
        new("Seitensprung","Beim Spannen springen und im Flug schießen. Mit Lauftasten seitlich springen.",Shape.Dash,13,16,294,4.42f,0,"Am Landepunkt abfangen",true),
        new("Himmelsfeder","Fernschuss. Früh erneut drücken, um die Bahn einmal um bis zu 15° zu drehen.",Shape.Ray,51,74,922,18,.82f,"Die Lichtbahn seitlich verlassen"),
        new("Windfahne","Rückenwind für die Gruppe. In Pfeilrichtung schneller laufen und spannen.",Shape.Ray,0,9,180,11,1.08f,"Hinter Deckung bleiben",true),
        new("Nadelpfeil","Unterbrich ein Ausholen oder einen Gesang. Bei Erfolg entsteht eine Feder.",Shape.Ray,5,16,319,11,.39f,"Zum Ausweichen antäuschen"),
        new("Köder","Lockt eigene Verfolger ab und fängt ein einfaches Geschoss. Wirkt nicht auf Eliten.",Shape.Disc,5,12,274,9,.78f,"Auf den Schützen achten"),
        new("Fächerschuss","Fünf Pfeile decken den Kegel auf. Nah am Ziel treffen mehrere.",Shape.Ray,12,24,286,7.5f,.39f,"Vom Fächer entfernen"),
        new("Rutschschritt","Unter einem Schuss durchgleiten. Bei Erfolg Tempo und 36 Spannung.",Shape.Dash,12,14,239,3.8f,0,"Nahkampfangriff oder Bodenzauber",true),
        new("Rückstoßpfeil","Stoße ein nahes Ziel 2,77 m zurück oder direkt in eine Schlinge.",Shape.Ray,9,19,284,4.32f,.74f,"Seitlich ausweichen oder Abstand halten")
    ],
    [
        Branch("Falkenauge","Genau gespannter Pfeil verlangsamt","Goldene Feder hält länger und trifft beim Auslösen weitere Gegner im Umkreis","Bei Deckung wird die Umgebung der Marke kurz aufgedeckt","Himmelsfeder durchdringt mit schmalerer, länger sichtbarer Bahn"),
        Branch("Pfadfinderin","Schlingen enthüllen und beschleunigen deine Gruppe in der Nähe","Der Sprung lenkt Verfolger kurz auf eine falsche Spur","Eigene Pfeile zünden Schlingen aus der Ferne","Zweites W verknüpft zwei Schlingen zur Stolperlinie"),
        Branch("Sturmlauf","Auch ohne gezogenen Bogen bleibt beim Sprung deine Laufspannung erhalten","Nach einem Sprung lässt der Schuss einen Schritt zu","Richtungswechsel vor dem Treffer verkürzt die Erholung","Drei schnelle Schüsse statt Aufladen. Der dritte setzt eine Feder")
    ],
    [
        new("Falkenblick","Zeige den Weg der nächsten sichtbaren Patrouille."),
        new("Sternspur","Hinterlasse deinen Weg für Nachzügler."),
        new("Rückenwind","Beschleunige eine begehbare Strecke in Blickrichtung.")
    ]);

    static readonly Hero Sera=new("Kantorin","Der goldene Takt gibt Tempo. Rufe im Takt die Glocke zurück, um Gegner zu binden.","ffbd84",973,5.74f,38,38,6.55f,
    [
        new("Klangbogen","Durchdringt Gegner. Ziele durch die Blüte von Morgenrot, um sie zu öffnen.",Shape.Ray,10,23,71,9.7f,.93f,"Die Welle seitlich umgehen"),
        new("Morgenrot","Heilt Freunde, trifft Gegner und pflanzt eine Blüte. Klangbogen oder Rückruf öffnet sie.",Shape.Disc,13,25,253,7.22f,2.38f,"Die Gruppe auseinanderziehen"),
        new("Resonanz","Setzt eine Glocke, die Gegner trifft. Erneut drücken, um sie zu dir zurückzuholen.",Shape.Disc,9,19,167,8.6f,1.86f,"Vom Punkt wegtreten"),
        new("Glockenchor","Singe drei Takte bei der Glocke oder bei dir. Mit R jeden Schlag lenken.",Shape.Self,36,142,1040,4.78f,4.78f,"Sera vor dem nächsten Takt unterbrechen"),
        new("Atemzug","Löst Verlangsamung und schützt eine Sekunde vor starken Bremsen. Gibt einen Schild.",Shape.Ally,0,11,220,8,1.36f,"Erst danach bremsen",true),
        new("Auftakt","Gibt dir oder einem Freund Tempo. Öffnet sofort einen goldenen Takt.",Shape.Ally,4,12,250,8,1.36f,"Weg abschneiden"),
        new("Stimmbruch","Trifft einen Gegner. Unterbricht einen Zauber und trifft dann stärker.",Shape.Disc,7,17,300,7,1.19f,"Den ersten Zauber antäuschen",true),
        new("Echo","Ein zweiter Klangbogen fliegt vom Echo auf dein nächstes Ziel.",Shape.Disc,8,19,235,9,1.72f,"Auf tatsächlich bewegte Ziele achten"),
        new("Taktwechsel","Freier kurzer Schritt. Mit Ziel auf der Spur weiter gleiten und einen Schild erhalten.",Shape.Dash,10,14,226,4.34f,1.2f,"Am Ende des Schritts zielen",true),
        new("Refrain","Verlasse den Kreis. Freunde werden geheilt und Verfolger weggestoßen.",Shape.Self,4,16,281,0,2.8f,"Die Gruppe vom Ursprung trennen")
    ],
    [
        Branch("Morgenlied","Morgenrot heilt ein zweites Mal","Überschuss wird zum kurzen Schild","Resonanz holt Nachklang zum Klangpunkt","Zwei starke verzögerte Rettungswellen statt drei Takte"),
        Branch("Dissonanz","Klangbogen deckt auf und hinterlässt einen Misston","Nächster Takt verbraucht den Misston für Schaden","Resonanz trägt den Misston weiter","Der Chor stört im Zentrum Zauber statt zu heilen"),
        Branch("Pilgerlied","Resonanz legt eine schnelle Spur","Morgenrot begleitet die nächste Bewegung","Überqueren der Spur entfernt eine Verlangsamung","Mobiler Chor mit kleinerem Wirkbereich")
    ],
    [
        new("Wiederkehr","Hilf Gefallenen nach dem Kampf auf die Beine."),
        new("Abendchor","Lass alle Rastenden in deiner Nähe schneller genesen."),
        new("Reisesegen","Im nächsten Todesfall ein besuchtes Biwak wählen.")
    ]);
}
