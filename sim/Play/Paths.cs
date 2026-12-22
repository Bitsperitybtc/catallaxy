#nullable enable
using System;

namespace Catallaxy.World;

// References to slots, not physical keys. The first exercise must work as
// soon as the path is opened, regardless of which techniques are equipped.
public record StudyPath(string Goal,string Opening,string Mastery,string Slots,params string[] Titles)
{
    public Slot Affects(int depth)=>Slots[depth-1] switch
    {
        'Q'=>Slot.Q,'W'=>Slot.W,'E'=>Slot.E,'R'=>Slot.R,'-'=>Slot.None,
        _=>throw new ArgumentOutOfRangeException(nameof(depth))
    };
}

public static partial class FieldNotes
{
    static readonly StudyPath[] chapters=[
        new("Im Duell die Seite wechseln",
            "Triff mit Q zweimal denselben Gegner. Ziele für den dritten Hieb auf seinen Fluchtweg.",
            "Zweimal mit Q treffen, seitlich laufen und erneut zuschlagen. Ziele mit dem vierten Q weit nach vorn.",
            "QQWQ","Schnittmarke","Seitenschritt","Atempause","Langer Stich"),
        new("Zwischen Freund und Feind stehen",
            "Blocke mit W kurz vor dem Treffer. Wirf den abgefangenen Schuss mit W zurück.",
            "Zieh dich mit E zu einem Freund. Stelle dich vor ihn und blocke mit W mehrere Treffer ohne Konter.",
            "WWEW","Fester Stand","Rückendeckung","Beistand","Breite Parade"),
        new("Heranziehen und wegstoßen",
            "Triff mit E, zieh mit E nach und bereite im Flug Q vor. Ziele kurz vor der Landung.",
            "Hänge dich mit E ein. Zieh mit E nach und stoße den Gegner weg. Laufe zum Abbrechen quer.",
            "EEEE","Sichtkontakt","Geländeanker","Kettenbremse","Wuchtlandung"),

        new("Einen Kometen genau platzieren",
            "Setze mit W zwei Steine um dein Ziel. Schieße Q durch den ersten zum zweiten.",
            "Setze zweimal W. Verbinde mit E und drehe die Linie mit E. R trifft genau die Mitte.",
            "QQER","Umlenkung","Kreuzfeuer","Drehpunkt","Sternfall"),
        new("Gegner aus der Deckung treiben",
            "Lege W vor einen laufenden Gegner. Triff ihn mit Q, wenn der Rand ihn bremst.",
            "Setze zweimal W quer hinter die Gegner. Schicke mit R eine Welle auf dich zu.",
            "WQER","Brandung","Treibstein","Querstrom","Flutwelle"),
        new("Schüsse fangen und zurückschlagen",
            "Setze W neben einen Freund. Ziehe mit E eine Linie durch ihn, um ihn zu schützen.",
            "Setze mit W zwei Steine um die Gruppe. Lass R Schüsse fangen. Sprenge die Kuppel mit R.",
            "EQWR","Schutzfaden","Nachglühen","Steinwache","Sternenkuppel"),

        new("Auf Distanz ganze Reihen treffen",
            "Halte Q und löse bei Gold. Springe mit E zur Seite und triff die Feder aus dem neuen Winkel.",
            "Bremse mit einem goldenen Q. Ziele mit R durch die Reihe und korrigiere die Bahn mit R.",
            "QQQR","Schwerer Pfeil","Federregen","Fernsicht","Durchschlag"),
        new("Eine Engstelle mit Fallen sperren",
            "Lege W vor den Gegner. Spanne Q, während er in die Falle läuft. Löse bei Gold.",
            "Spanne mit W und W eine Stolperlinie. Schieße mit Q in eine der Schlingen, um sie selbst auszulösen.",
            "WEWW","Jagdzeichen","Falsche Spur","Fernzünder","Stolperlinie"),
        new("Schießen, springen, weiterlaufen",
            "Laufe an, spanne Q und springe mit E quer zum Gegner. Löse noch in der Luft.",
            "Tippe Q dreimal im Laufen. Springe mit E zur Seite und triff die Feder mit dem Grundangriff.",
            "EQQQ","Anlauf","Wechselschritt","Kehrtwende","Dreiersalve"),

        new("Heilung für zwei Orte planen",
            "Lege W auf einen Freund. Schieße mit Q durch die Blüte hindurch auf seinen Angreifer.",
            "Setze W auf den ersten Freund. Lenke mit E die zweite Heilung zum nächsten. R rettet in zwei Wellen.",
            "WWER","Nachklang","Überfluss","Fernklang","Doppelchor"),
        new("Zauber im Ansatz unterbrechen",
            "Triff einen Gegner mit Q. Setze E hinter ihn und rufe die Glocke mit E im goldenen Takt zurück.",
            "Markiere mit Q und trage den Misston mit E weiter. R stört Zauber in der Mitte und heilt nicht.",
            "QQER","Misston","Klangbruch","Widerhall","Stiller Chor"),
        new("Eine fliehende Gruppe begleiten",
            "Setze mit E eine Spur für die Gruppe. Laufe seitlich und hole die Glocke bei Gold mit E zurück.",
            "Lege mit E die schnelle Spur. Laufe mit deinem Chor bei den Verletzten und drücke R bei Gold.",
            "EWER","Schnelle Spur","Wegsegen","Befreiung","Wanderchor"),

        new("Die ganze Front abschirmen",
            "Richte W zum Schützen. Fange seinen Pfeil und stoße mit Q zurück.",
            "Fange mit W den ersten Pfeil. Gehe mit R langsam voran. Die Schilde ziehen mit.",
            "WWWR","Pfeilfang","Schutzkeil","Rückzug","Schildmarsch"),
        new("Die gegnerische Linie aufbrechen",
            "Zeichne den Gegner mit einem Grundangriff vor. Stoße ihn mit Q zurück.",
            "Brich mit R die Deckung. Stürme mit E durch die Lücke und treibe das Ziel mit Q an eine Wand.",
            "QEER","Stoßkraft","Aufprall","Wandtreffer","Belagerung"),
        new("Einen einzelnen Freund beschützen",
            "Richte W auf einen Freund. Stelle dich vor ihn und nutze Q gegen seinen Angreifer.",
            "Binde mit W einen Freund. Folge mit E und stoße mit Q Feinde von ihm weg. Bleibe in seiner Nähe.",
            "WEQW","Schutzbund","Aufschließen","Freiraum","Geteiltes Leid"),

        new("Ein verletztes Ziel isolieren",
            "Setze W hinter das Ziel. Tausche mit E und triff mit Q von der Seite.",
            "Wechsle mit E die Seite. Verbrauche die Marke mit Q. Warte vor R den Ausweichschritt ab.",
            "-Q-R","Jagdmarke","Doppelschnitt","Blutspur","Mondsichel"),
        new("Mit Schatten den Gegner täuschen",
            "Laufe weiter, setze W und ändere die Richtung. Wechsle mit E zum Schatten.",
            "Setze mit W zwei Schatten. Ziele mit E auf einen davon. Drücke E sofort erneut für eine Finte.",
            "WEWW","Läufer","Finte","Verräter","Zwillinge"),
        new("Fallen aufspüren und ausschalten",
            "Locke den Gegner zu einer Falle und bremse ihn dort mit Q.",
            "Finde mit W Fallen. Tausche mit E für die Blendung. Schalte mit R die Geräte dahinter aus.",
            "QWER","Stolpern","Späher","Lichtblitz","Stillstand"),

        new("Ein Ziel von zwei Seiten jagen",
            "Markiere die Beute mit Q. Schicke den Luchs mit W zur anderen Seite.",
            "Markiere mit Q und flankiere mit W. Wechselt euch mit Treffern ab, bevor ihr mit R zuspringt.",
            "QWER","Beute","Flanke","Wechselspiel","Doppelsprung"),
        new("Versteckte Feinde aufstöbern",
            "Schicke mit W den Luchs ins Dickicht. Ziele mit Q auf die erste Bewegung.",
            "Lass den Luchs mit W vorlaufen. Nutze R zur weiten Suche. Die Jagd ruht dabei.",
            "WWQR","Suchlauf","Fährtenlesen","Duftspur","Weite Suche"),
        new("Mit dem Luchs einen Ort halten",
            "Schicke den Luchs mit W vor. Rufe ihn rechtzeitig mit E zurück, um den ersten Treffer abzufangen.",
            "Lass den Luchs mit W Wache stehen. Halte den Ort mit R und schütze die Gruppe.",
            "EW-R","Fellschutz","Auf Posten","Verbunden","Hainwache"),

        new("Ein Ziel ins Schussfeld locken",
            "Baue die Wacht mit W. Triff mit Q, wenn ein Gegner sich dem Schussfeld nähert.",
            "Baue mit W und markiere mit Q. Richte das Gerät mit E aus, bevor du den Strahl mit R abfeuerst.",
            "QWER","Zielmarke","Zielverfolgung","Ausrichten","Brennstrahl"),
        new("Durchgänge verbarrikadieren",
            "Stelle die Wacht mit W zwischen dich und einen Schützen. Triff seitlich mit Q.",
            "Stelle W quer zum Weg. Lade mit Q die Falle am Gerät. Sperre mit R die Mitte und bewache die Seiten.",
            "WEQR","Deckung","Klappschild","Sprengfalle","Barrikade"),
        new("Wärme in Hilfe verwandeln",
            "Baue mit W die Wacht. Erzeuge mit Q Wärme und speichere sie mit E.",
            "Lade mit E die Wacht. Schieße mit Q zu einem Freund. Lass das Gerät mit R die Gruppe versorgen.",
            "EWQR","Wärmespeicher","Reparatur","Weiterleiten","Versorgung")
    ];
    public static StudyPath Path(Kind kind,int branch)=>branch is >=0 and <3 && Catalog.Playable(kind)?
        chapters[(int)kind*3+branch]:throw new ArgumentOutOfRangeException();

    // A readable name for the build wherever the player can recall it.
    public static string Style(Kind kind,Loadout sheet)
    {
        if(Catalog.Sheeted(kind))return $"{Sheet.Spent(sheet)} Skillpunkte";
        if(sheet.Points==0)return "Grundausbildung";
        int main=Dominant(sheet),depth=sheet[main];
        for(int i=0;i<3;i++)if(i!=main && sheet[i]==depth)return "Mischung";
        return Catalog.Get(kind).Paths[main].Name;
    }
    public static int Dominant(Loadout sheet)=>sheet.A>=sheet.B && sheet.A>=sheet.C?0:sheet.B>=sheet.C?1:2;
    public static string Summary(Kind kind,Loadout sheet)
    {
        if(Catalog.Sheeted(kind))return Style(kind,sheet);
        var skills=Catalog.Get(kind).Skills;
        return $"{Style(kind,sheet)}   ·   {skills[4+sheet.First].Name} und {skills[4+sheet.Second].Name}";
    }
}
