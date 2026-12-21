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

    static readonly Hero Nyra=new("Schattenläuferin","Angriffe aus wechselnden Winkeln laden Fokus für R.","d698fa",905,6.37f,41,29,2.46f,
    [
        new("Mondfuge","Schneide in einem weiten Bogen mit beiden Klingen.",Shape.Arc,8,21,79,2.96f,1.42f,"Zum Rücken drehen"),
        new("Schemen","Hinterlasse am Ziel einen für beide Seiten sichtbaren Anker.",Shape.Disc,5,14,276,6.8f,.59f,"Den Schatten zerschlagen"),
        new("Faltenschritt","Tausche mit dem Schatten nächst dem Zeiger.",Shape.Dash,13,22,166,9.5f,.69f,"Landepunkt sperren"),
        new("Neumond","Ein Ziel und seinen Ort festlegen. Nach 0,5 s einschlagen.",Shape.Disc,30,51,699,6.36f,1.86f,"Aus der Mondsichel laufen"),
        new("Sichelsprung","Wechsle die Seite am gewählten Gegner und schneide ihn.",Shape.Dash,12,24,226,4.87f,1.66f,"Zurückweichen oder fesseln"),
        new("Wundzeichen","Triff einen Gegner. Halbiere die nächste Heilung.",Shape.Ray,6,17,265,7.61f,.48f,"Mit einer kleinen Heilung lösen"),
        new("Rauchfaden","Ein Rauchstreifen blockiert für beide Seiten die direkte Sicht.",Shape.Ray,11,23,328,5.46f,2.47f,"Die Linie überqueren"),
        new("Spiegeltritt","Springe weg. Eine Kopie läuft in der alten Richtung weiter.",Shape.Dash,10,14,252,3.6f,0,"Den hellen Fußring verfolgen",true),
        new("Störklinge","Unterbrich ein Gerät oder eine Falle am Ziel für zwei Sekunden.",Shape.Disc,9,20,237,7.47f,1.52f,"Gerät versetzen"),
        new("Drahtfalle","Die erste Berührung warnt und verlangsamt.",Shape.Disc,9,22,268,6.2f,1.67f,"Über den kurzen Draht springen")
    ],
    [
        Branch("Jagd","Flankenhieb markiert das Opfer","Q verbraucht die Marke für einen zweiten Schnitt","Rückentreffer lassen drei Sekunden lang sichtbare Spuren zurück","R bestraft verwundete Einzelziele. Fehlschläge sperren E"),
        Branch("Täuschung","Der Schatten übernimmt deine letzte Laufrichtung","E nochmals vor dem Tausch antippen täuscht ihn an","Ein getroffener Schemen deckt den Angreifer auf","Zwei Anker mit gemeinsamem Ablauf, E nur noch sieben Meter"),
        Branch("Sabotage","Q verlangsamt neben einer Falle","W spürt Geräte und Fallen im Umkreis auf","E lässt am Absprung eine verzögerte Blendzone zurück","R stört Geräte länger. Ab zwei Helden 64 % Schaden im PvP")
    ],
    [
        new("Schleier","Langsam gehende Reisende werden später entdeckt."),
        new("Hinterhalt erkennen","Zeige allen nahe getarnte Monster."),
        new("Ablenkung","Locke ungebundene Monster von anderen Reisenden weg.")
    ]);
}
