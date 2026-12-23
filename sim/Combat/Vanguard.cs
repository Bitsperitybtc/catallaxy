#nullable enable
namespace Catallaxy.World;
public static partial class Catalog
{
    static readonly Hero Orren=new("Bastion","Abfangen lädt Standfestigkeit. Q verbraucht sie für mehr Wucht.","88cedb",1230,5.55f,47,37,2.95f,
    [
        new("Löwenspitze","Gerader Stoß. Grundangriff und E zeichnen ein Ziel vor.",Shape.Ray,12,26,95,3.98f,.79f,"An der Spitze vorbeigehen"),
        new("Hochwacht","Für 0,7 s frontal drei Viertel abfangen. Gehen dreht den Schild langsam.",Shape.Self,0,42,197,2,1.08f,"Flanke ansteuern",true),
        new("Anlauf","Zur gewählten Stelle stürmen. Trifft bei der Ankunft.",Shape.Dash,20,33,265,6.65f,1.46f,"Schräg aus der Bahn ausbrechen"),
        new("Fünf Fahnen","Fünf Schildglieder entfalten sich und sperren Treffer von vorn.",Shape.Ray,25,48,805,1.54f,5.42f,"Durch die Lücken treten oder die Rückseite angreifen"),
        new("Erdanker","Für zwei Sekunden gegen Verschieben schützen.",Shape.Self,0,12,247,0,0,"Mit einer Fessel antworten",true),
        new("Schildkante","Für 0,2 s einen frontalen Ansturm zu Fall bringen.",Shape.Self,0,17,220,2.37f,1.07f,"Früh abbrechen",true),
        new("Wuchttritt","Nahe Angreifer von dir wegstoßen.",Shape.Disc,15,28,277,0,2.91f,"Außerhalb des Kreises warten"),
        new("Lanzenwurf","Das erste Ziel 0,7 s festhalten.",Shape.Ray,11,25,285,9.52f,.51f,"Seitlich ausweichen"),
        new("Deckungslauf","Ein Verbündeter erhält beim Überqueren der Spur einen Schild.",Shape.Ray,6,16,334,7.5f,.99f,"Auf das Ende der Deckung warten"),
        new("Befreiungsschlag","Löse die Fessel eines nahen Gefährten oder deine eigene.",Shape.Ally,0,14,297,5.15f,1.4f,"Zweite Fessel zurückhalten",true)
    ],
    [
        Branch("Bollwerk","W fängt das erste frontale Geschoss vollständig ab","W deckt auch den Keil hinter dem Schild","Block erlaubt einen schnellen geschützten Rückzug","Die fünf Schilde folgen dir. Gehtempo auf 54 % begrenzt"),
        Branch("Rammbock","Q drängt vorgezeichnete Gegner zurück","E hält am ersten Gegner und stößt ihn","Wandkontakt macht das Opfer länger benommen","R bricht feindliche Deckung und Schilde statt selbst zu schützen"),
        Branch("Leibwache","W über einem Gefährten bindet ihn als Partner","E folgt der Bewegung des anvisierten Partners","Q stößt Feinde vom Partner weg","W übernimmt 40 % des Partnerleids bis sechs Meter")
    ],
    [
        new("Feldlager","Einmal hier statt am letzten Wegstein wiederkehren."),
        new("Schildrast","Stillhalten. Eine Patrouille bemerkt die Rastenden nicht."),
        new("Rückzug","Zeige die Richtung zur nächsten sicheren Rast.")
    ]);

    // Numbers per rank live in the rules. These rows carry the names, the
    // shapes for the input layer and the advice for both sides.
    static readonly Hero Nyra=new("Schattenläuferin","Zwei Klingen, ein Schatten, ein Faden. Drei verschiedene Treffer füllen den Mond.","8fa3d8",845,6.1f,30,30,2.4f,
    [
        new("Mondklinge",World.Sheet.ArtBook[0].Idea,Shape.Ray,5,15,26,6.8f,.34f,"Auf den Abpraller und den Rückweg achten",Holds:true),
        new("Schattenbild",World.Sheet.ArtBook[1].Idea,Shape.Disc,4,12,600,6.8f,.59f,"Den Schatten zerschlagen",Holds:true),
        new("Fadenhaken",World.Sheet.ArtBook[2].Idea,Shape.Ray,4,12,540,8.4f,.42f,"Quer zum Faden laufen, Wände und Klingen meiden",Rides:true),
        new("Mondsturz",World.Sheet.ArtBook[3].Idea,Shape.Disc,Battle.LeapTime,Battle.LeapTime+16,1500,6,1.8f,"Aus dem Mondkreis gehen"),
        new("Klingentanz",World.Sheet.ArtBook[4].Idea,Shape.Arc,4,30,560,2.9f,.95f,"Aus dem Wirbel gehen oder fesseln"),
        new("Nebelgang",World.Sheet.ArtBook[5].Idea,Shape.Self,0,4,900,0,0,"Treffer lassen sie aufflackern",true),
        new("Finsternis",World.Sheet.ArtBook[6].Idea,Shape.Disc,6,14,1260,6.5f,3.5f,"Die Kuppel sofort verlassen"),
        new("Gegenschnitt",World.Sheet.ArtBook[7].Idea,Shape.Self,0,26,600,0,0,"Nicht angreifen, solange ihre Klingen gekreuzt sind",true),
        new("Diebesgriff",World.Sheet.ArtBook[8].Idea,Shape.Ally,5,14,720,4.6f,.6f,"Den wichtigsten Skill nicht direkt vorher einsetzen"),
        new("Giftklinge",World.Sheet.ArtBook[9].Idea,Shape.Self,2,8,720,0,0,"Abstand halten, bis das Gift abklingt",true)
    ],
    [],
    [
        new("Schleier","Langsam gehende Reisende werden später entdeckt."),
        new("Hinterhalt erkennen","Zeige allen nahe getarnte Monster."),
        new("Ablenkung","Locke ungebundene Monster von anderen Reisenden weg.")
    ]);
}
