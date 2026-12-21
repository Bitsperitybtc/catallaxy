#nullable enable
namespace Catallaxy.World;
public static partial class Catalog
{
    static readonly Hero Fenna=new("Wildhüterin","Trefft abwechselnd. Die Bindung verstärkt eure gemeinsame Jagd.","c3e477",1008,5.91f,38,34,2.95f,
    [
        new("Blattspeer","Wirf die Spitze nach dem ersten Gegner auf der Bahn.",Shape.Ray,9,23,105,9.28f,.57f,"Seitlich aus der Wurfbahn treten"),
        new("Auf leisen Pfoten","Schicke den Luchs zum Zeiger. Er jagt ein Ziel kurz selbst.",Shape.Disc,7,17,178,9.54f,2.31f,"Vom Ziel lösen und den Luchs vertreiben"),
        new("Heimkehr","Der Luchs eilt zurück und schirmt dich bei Ankunft ab.",Shape.Self,0,13,258,0,1.4f,"Nach dem Rückruf neu angreifen",true),
        new("Zwillingsjagd","Zwei sichtbare Sprünge kreuzen sich am Ziel. Bindung verstärkt sie.",Shape.Dash,33,57,827,6.17f,.91f,"Außerhalb beider Spuren stehen"),
        new("Jagdpfeife","Rufe deinen Gefährten an die andere Flanke.",Shape.Disc,4,13,175,6.3f,1.32f,"Den neuen Winkel beobachten"),
        new("Fangstoß","Ein harter Stoß. Eine Jagdmarke hält das Ziel kurz fest.",Shape.Ray,10,19,255,4.35f,.83f,"Nach der Marke fernbleiben"),
        new("Witterung","Lies anonyme frische Spuren rund um deinen Standort.",Shape.Self,3,14,231,0,9.8f,"Im Verborgenen stehen bleiben"),
        new("Buschlauf","Springe zwischen nahen Deckungen oder deinen Suchfeldern.",Shape.Dash,11,17,291,6.46f,1.65f,"Die zweite Deckung bewachen"),
        new("Rudelruf","Der Luchs springt herbei, um ein Geschoss abzufangen.",Shape.Self,0,11,245,0,2.27f,"Zweiten Schuss verzögern",true),
        new("Schutzkreis","Der Kreis verringert Verlangsamungen deiner Gruppe.",Shape.Disc,10,22,307,5.86f,3.21f,"Außerhalb des Kreises stellen")
    ],
    [
        Branch("Rudel","Q markiert die Beute","W beschreibt im Anlauf einen Bogen","E führt die Wechselkette bei der Ankunft fort","Die Sprünge treffen mit 0,3 s Abstand"),
        Branch("Fährte","W sucht am Ziel nach versteckten Feinden","Die Fährte zeigt die Laufrichtung","Q hinterlässt am Getroffenen eine Duftspur","R sucht weit um den Luchs. Angriffe ruhen"),
        Branch("Hain","E fängt an der Seite des Luchses den ersten Treffer ab","W ohne Ziel lässt den Luchs den Ort bewachen","Wechselschläge heilen den Gefährten","R macht den Luchs zum Wächter. Er schützt am Ort und jagt nicht")
    ],
    [
        new("Fährtenlesen","Spüre die nächste Gruppe einer bekannten Tierart auf."),
        new("Lockruf","Rufe ein einzelnes normales Tier aus dem Rudel zu dir."),
        new("Wildkunde","Zeige die gefährlichste Bewegung vor der Jagd.")
    ]);
    static readonly Hero Tamo=new("Tüftler","Schüsse erzeugen Hitze. Bei 100 schweigt das Gerät, bis es abkühlt.","ffab58",950,5.68f,37,37,6.59f,
    [
        new("Glühbolzen","Feuere geradeaus. Erzeugt 17 Hitze.",Shape.Ray,8,23,99,10.43f,.52f,"Quer laufen"),
        new("Messingwacht","Baue einen Wächter mit begrenzter Lebensdauer und Schussfeld.",Shape.Disc,16,27,373,6.82f,.81f,"Gerät angreifen oder seitlich umrunden"),
        new("Umsetzen","Versetze den Wächter. Auf dich selbst zielen, um ihn zu bergen.",Shape.Disc,10,20,155,7.23f,.88f,"Beim Neuaufbau treffen"),
        new("Überdruck","Der Wächter feuert schneller, dann muss er auskühlen.",Shape.Disc,27,47,826,10.82f,2.26f,"Rote Entlüftung abwarten"),
        new("Zündschuss","Markiert den Einschlag für eine zweite Explosion.",Shape.Ray,8,21,261,8.86f,.52f,"Einschlagsort verlassen"),
        new("Leitstrahl","Richte einen einzelnen präzisen Schuss des Geräts aus.",Shape.Ray,14,23,236,10,.53f,"Aus der Linie treten"),
        new("Sprungplatte","Am Start freiwillig V drücken, um dem Pfeil zu folgen.",Shape.Dash,8,21,398,4.12f,1.29f,"Ankunftspunkt überwachen"),
        new("Dampfstoß","Drücke Verfolger mit einem Dampfring zurück.",Shape.Disc,13,28,292,0,3.25f,"Gegen Rückstoß absichern"),
        new("Kühlventil","Für eine kurze Entlüftung stillhalten. Bewegung bricht ab.",Shape.Self,30,40,287,0,0,"Mit einer Unterbrechung antworten"),
        new("Ablenker","Wehre den ersten Schuss am Gerät ab.",Shape.Self,0,12,270,0,1.64f,"Mit einem kleinen Geschoss auslösen",true)
    ],
    [
        Branch("Ballistik","Q markiert den Gegner","W zielt bevorzugt auf die Markierung","E richtet das Schussfeld zum Zeiger","R kündigt einen langen, starken Strahl mit Kühlpause an"),
        Branch("Pionier","W stellt eine niedrige Deckung vor das Gerät","E klappt die Deckung auf die andere Seite","Q lädt eine Sprengfalle am Gerät","R entfaltet eine kurze Barrikade mit freien Seiten"),
        Branch("Versorgung","E speichert Wärme als Ladung","W sendet einen Reparaturimpuls","Q leitet die Ladung an einen Verbündeten auf der Bahn","R beendet den Beschuss und versorgt die Gruppe um den Wächter")
    ],
    [
        new("Reisekessel","Wähle schnelleres Laufen auf Wegen oder sicheren Tritt."),
        new("Feldwerkstatt","Wechsle unterwegs in Ruhe auf eine gespeicherte Ausbildung."),
        new("Spähkäfer","Sieh am Gerät, welche Monster an der Gabelung warten.")
    ]);
}
