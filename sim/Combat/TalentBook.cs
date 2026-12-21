using System.Collections.Generic;

namespace Catallaxy.World;
public static partial class Catalog
{
    // One baseline for the state immediately below each skill threshold.
    // The corresponding result is the same text as the selectable node.
    static readonly Dictionary<Kind,string[]> PriorRanks=new()
    {
        [Kind.Kael]=[
            "Die ersten beiden Hiebe treffen unabhängig voneinander.",
            "Der Rückschwung öffnet die Marke ohne zusätzlichen Laufschub.",
            "Eine Parade gibt keine zusätzliche Zeit für die Schlagfolge.",
            "Der dritte Schlag hebt Gegner an und schließt die Folge ab.",
            "Während der Parade kann man dich verschieben.",
            "Die Parade schützt nur dich.",
            "Die Kette greift an Gegnern.",
            "Ein geblockter Angriff erlaubt einen Nahkonter oder Gegenwurf.",
            "Die Kette hält den Gegner bei verlorener Sicht nicht sichtbar.",
            "Nur eine getroffene Figur kann die Kette halten.",
            "Du bist bis zur Landung an den Zug gebunden.",
            "Der Nachzug reicht 9 m und lässt das Ziel an Ort und Stelle."
        ],
        [Kind.Iven]=[
            "Der Splitter gibt ein Nachbild und fliegt geradeaus.",
            "Auch nach zwei Runen bleibt die Stärke des Splitters gleich.",
            "Die Position der zweiten Rune legt die Verbindung fest.",
            "Der Einschlag trifft die gesamte Verbindung nach 0,8 s.",
            "Über den Rand einer Rune kann man im Lauftempo gehen.",
            "Die Rune bleibt beim Durchflug eines Splitters liegen.",
            "Der Faden verursacht einen Treffer ohne Verschiebung.",
            "Auf dem Faden schlägt eine einzige Linie ein.",
            "Eigene Verbündete können den Faden ohne Effekt betreten.",
            "Der Durchflug ändert die verbleibende Zeit der Rune nicht.",
            "Nach dem Setzen der Rune gibt es keine weitere Sichtmeldung.",
            "R verwendet die Verbindung für einen direkten Treffer."
        ],
        [Kind.Liora]=[
            "Der präzise Schuss durchdringt, bremst aber niemanden.",
            "Deine Feder hält 3,4 s. Kreuzwind trifft ein einzelnes Ziel.",
            "Eine markierte Figur kann die Sicht durch Deckung unterbrechen.",
            "Himmelsfeder wird nach 0,85 s ausgelöst und endet am ersten Ziel.",
            "Eine Schlinge hält fest, ohne das Ziel aufzudecken.",
            "Verfolger laufen nach deinem Sprung direkt auf dich zu.",
            "Eine Schlinge löst nur durch Berührung aus.",
            "Eine Schlinge deckt allein ihren Kreis ab.",
            "Springst du ohne gezogenen Bogen, verlierst du die gesammelte Spannung.",
            "Beim Abschuss nach dem Sprung bleibst du an der Landestelle.",
            "Die Erholung dauert bei einem Richtungswechsel gleich lange.",
            "Du hältst einen Pfeil für einen durchdringenden Schuss."
        ],
        [Kind.Sera]=[
            "Morgenrot heilt einmal beim Eintreffen.",
            "Heilung über das Maximum hinaus verfällt.",
            "Das Echo bleibt an der ursprünglichen Stelle.",
            "Der Chor hat drei gleichmäßige Takte.",
            "Klangbogen deckt verborgene Ziele nicht auf.",
            "Ein Misston zeigt den Gegner. Ein zweiter Treffer erneuert die Markierung.",
            "Resonanz lässt den Misston auf dem ersten Ziel.",
            "Im Chor heilst du Freunde und triffst Gegner.",
            "Resonanz verstärkt den Chor an einem festen Ort.",
            "Morgenrot wirkt beim Eintreffen auf die gesamte Fläche.",
            "Verlangsamungen bleiben beim Kreuzen der Spur erhalten.",
            "Der Chor bleibt im Kreis mit 4,78 m Radius."
        ],
        [Kind.Orren]=[
            "Bei frontalem Beschuss kommt ein Rest durch.",
            "Nur der Schildträger selbst ist gedeckt.",
            "Nach dem Block bleibt der Schild schwer und verschiebbar.",
            "Die fünf Schilde bleiben am Ort ihrer Entfaltung stehen.",
            "Ein Grundangriff bereitet Q vor, verschiebt den Gegner aber noch nicht.",
            "Du läufst mit dem Schild bis zur gewählten Position.",
            "Wand und freies Feld geben dieselbe kurze Betäubung.",
            "R errichtet eine eigene Schutzlinie.",
            "W hält den Schild in der gewählten Richtung.",
            "Der Anlauf endet am vorher anvisierten Ort.",
            "Q richtet den Stoß nach deiner Position aus.",
            "Schaden am Schutzpartner trifft ausschließlich ihn."
        ],
        [Kind.Nyra]=[
            "Ein Seitenwechsel lädt Fokus ohne bleibende Marke.",
            "Q trifft das markierte Ziel einmal.",
            "Der Gegner kann sich nach dem Rückenangriff unbemerkt entfernen.",
            "R trifft alle im Kreis. Ein Fehlschlag lässt E unverändert.",
            "Ein neuer Schemen wartet still am gewählten Punkt.",
            "Der begonnene Tausch wird immer ausgeführt.",
            "Ein gegnerischer Treffer zerstört den Schatten.",
            "Es gibt einen Anker und eine längere Tauschreichweite.",
            "Q wirkt neben Fallen wie auf offenem Boden.",
            "Der Schemen verrät keine versteckten Fallen.",
            "Beim Tausch bleibt am Abflugort nur der Schatten.",
            "R konzentriert sich auf Schaden an getroffenen Gegnern."
        ],
        [Kind.Fenna]=[
            "Der Speer trifft ohne Jagdmarke.",
            "Dein Luchs läuft auf direktem Weg zur Flanke.",
            "Ein erneutes Treffen am Luchs beginnt eine neue Wechselfolge.",
            "Beide Sprünge treffen gleichzeitig.",
            "Der Sprung prüft die Stelle ohne zusätzliche Sicht.",
            "Die Pfoten verraten den Ort der letzten Bewegung.",
            "Die Spur endet dort, wo der Speer auftrifft.",
            "Bei R stürzen sich beide auf ihre Ziele.",
            "Ein Sprung zum Luchs gibt dir einen begrenzten Schild.",
            "Ohne Beute kehrt der Luchs von der gewählten Stelle zurück.",
            "Wechselschläge bauen nur die Jagdenergie auf.",
            "Der Luchs verlässt seinen Posten für den gemeinsamen Angriff."
        ],
        [Kind.Tamo]=[
            "Der Glühbolzen trifft ohne Zielvorgabe für das Gerät.",
            "Der Wächter wählt sein nächstes Ziel im Schussfeld.",
            "Die Ausrichtung bleibt beim Umsetzen erhalten.",
            "Überdruck feuert eine schnelle Salve mit anschließender Pause.",
            "Der Wächter steht frei im Schussfeld.",
            "Die neue Deckung weist in die Zielrichtung.",
            "Ein Bolzen löst am Gerät keine zweite Gefahr aus.",
            "Die niedrige Deckung lässt Figuren passieren.",
            "Beim Umsetzen bleibt die erzeugte Wärme im Kessel.",
            "Der Aufbau des Wächters stellt keine Lebenspunkte wieder her.",
            "Die Ladung bleibt am Gerät.",
            "Im Überdruck beschießt der Wächter weiter seine Gegner."
        ]
    };
    public static string Prior(Kind kind,int branch,int depth)=>PriorRanks[kind][branch*4+depth-1];
}
