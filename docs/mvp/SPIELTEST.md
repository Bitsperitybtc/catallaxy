# Spieltest für die Bedienung

[Versuchsplan und Schwellen](STEUERUNG.md) · [M3 und M8](PLAN.md)

Vorlage für eine freiwillige Sitzung. Für jeden Lauf eine leere Kopie anlegen. Nur lokal speichern, keine Klarnamen. Die menschliche Abnahme ist offen. Die Schaltflächen speichern unter einer Nummer nur Spielaktionen, Anzeigeeinstellungen und Zeitpunkte. Die Programmproben haben eigene Ordner.

| Sitzung | Eintrag |
| --- | --- |
| Testkennung, Build und Datum | |
| Vorerfahrung und vertraute Bewegung | |
| Eingabegeräte und individuelle Belegung | |
| Reihenfolge A/B oder B/A, Profil, Klasse | |
| Übungsdauer je Variante, Szenario und identischer Startwert | |
| Bildrate und simulierte Netzbedingungen | |

## Die drei Übungsrunden

Die Teilnehmer sitzen nacheinander am selben Testrechner. Nur nach Zustimmung zur lokalen Aufzeichnung starten. Für eine Sitzung z. B. in `~/catallaxy` diese Befehle verwenden. Die 1 steht für den ersten Sitz. Nur die Sitznummer und eine zufällige Kennung ordnen die drei Runden einander zu. Bereits gespeicherte Tasten gelten je Bewegungsprofil und Variante. Für W und C in allen drei Runden die gleiche Zuordnung verwenden.

```bash
./catallaxy versuch 1
./catallaxy lesetest 1
./catallaxy auswertung
```

| Sitze | Vorerfahrung laut Beobachtungsbogen | Reihenfolge nach der Referenz | Bewegung |
| --- | --- | --- | --- |
| 1 und 5 | 1 MMO, 5 MOBA | A, B | Maus |
| 2 und 6 | 2 MMO, 6 MOBA | B, A | Maus |
| 3 und 7 | 3 MMO, 7 MOBA | A, B | WASD |
| 4 und 8 | 4 MMO, 8 MOBA | B, A | WASD |

**Enter** beginnt eine Runde nach der Einweisung. Zehn Stöße pro Runde. Bei den vier eingeblendeten Aufforderungen über das Weltrad Feldschliff wählen und vom Zielen aus parieren. **F3** wiederholt einen Versuch. Im Vergleich zählt je Sitz die erste vollständige Reihe mit übereinstimmenden Einstellungen. Reaktionen mit Fokusverlust, Belegungswechsel und fehlendem Bild sind für den Vergleich unbrauchbar. Beim vorzeitigen Beenden bleibt die Reihe unvollständig. **Esc** schließt die Einweisung und die Ergebnisansicht.

Das Bild zeigt je Versuch den Zeitpunkt des Signals, das grüne Zeitfenster und den goldenen Trefferschritt. Weiß steht für den Druck und die Raute für den ausgelösten Skill. Notiere auch zu frühe oder verspätete Eingaben. Die Aufgabe bleibt dieselbe, falls die eigene Parade mit einer anderen Taste belegt wurde. Für alle drei Durchgänge ist Kaels erste Vorlage fest eingestellt. Normale Builds bleiben gespeichert. Die Sonderreihe schreibt keine Änderungen an den Einstellungen zurück.

Die Vergleichszeit beginnt im Spiel bei `FramePostDraw` des ersten tatsächlich gezeichneten Signals. Ein Eingabeereignis beendet die Messung. Bildschirm und Gerät können weitere Verzögerungen verursachen. Die separate Simulationszeit reicht vom Start des gegnerischen Angriffs bis zum eigenen gestarteten W. Der nächste mögliche Schritt kann aufgrund der Abklingzeit später liegen. Fehlen Daten, bleibt das Feld leer. Die Trefferquote umfasst alle zehn Stöße, die Mediane nur erfolgreiche messbare Versuche. Reaktionen nach dem letzten Treffer werden noch 24 Schritte lang protokolliert.

**Lesetest.** Eine Person sieht dreimal dieselbe Szene am Tor. Im Standbild erst den erwarteten Einschlag, dann eine Stelle im sicheren Durchgang anklicken. Die Reihenfolge der Darstellungen wechselt mit der Nummer. Die zweite Entscheidung hat ihre eigene Uhr. Bis zum zweiten Klick erscheint kein Urteil. Erst nach allen drei Durchgängen erscheint der Gesamtwert. Erneute Betrachtung kann die Wahl beeinflussen. Bei stummgeschaltetem Spiel oder einer festen Reduktion der Effekte bleiben diese Einstellungen vorrangig. Doppelte Darstellungen zählen nicht als Dreiervergleich. `./catallaxy gasse` bietet außerhalb des Versuchs eine einzelne Lernrunde mit Erklärung.

**Auswertung.** Unter Linux schreibt Godot in `${XDG_DATA_HOME:-$HOME/.local/share}/godot/app_userdata/Catallaxy/practice`. `./catallaxy auswertung` liest die JSON-Dateien dort und gibt Markdown am Bildschirm aus. Für eine weitere Gruppe einen frischen Testnutzer verwenden oder die zugehörigen Berichte in ein eigenes Verzeichnis kopieren und den Pfad als Argument übergeben. Die Tabellen werden nach Sitz und Profil sortiert. Die Gruppennummer dokumentiert die vorgesehene Einteilung. Vorerfahrung und Begründung separat erfragen. Für die automatisierten Vergleichsläufe gibt es `./catallaxy auswertung captures/mvp/M08/bedienung/abnahme --automatic`. Sie gehen nie in die interaktive Auswertung ein.

## Einzelne Wiederholungen und Reise

Im lokalen Klon öffnen. Der Test bleibt auf diesem Rechner. Die Namen auf dem Bogen sind Pseudonyme. Derselbe Startwert 83 bestimmt die Abstände der zehn Stöße. Die Referenz zuerst spielen. Dann abwechselnd A und B oder B und A. Jeweils dieselbe Bewegung über `--mouse` oder `--wasd` erzwingen. F3 beginnt die Folge neu, F2 wechselt zur freien Jagd mit bewegtem Ziel. F4 wechselt die Belegung. Mit F5 und dann B öffnet sich das Buch im freien Training. Die beiden geführten Übungen verwenden eine feste Vorlage.

```bash
./catallaxy trial ref --mouse
./catallaxy trial a --mouse
./catallaxy trial b --mouse
```

In der Einzelübung startet F3 einen neuen Versuch und protokolliert Simulationsschritte vom ersten Angriffssignal bis zum ersten begonnenen W. Wird der Druck abgefangen oder erfolgt er zu früh, lassen sich die Einzelbefehle im selben Bericht prüfen. Nach zehn Stößen folgt automatisch ein JSON-Bericht im Godot-Nutzerverzeichnis unter `practice` mit Median der erfolgreichen Paraden, fehlenden Eingaben und den Zeitpunkten der Auswahl. Die Übung mit Feldschliff nutzt den Zielmodus zur Ablenkung, die tatsächliche Wirkung prüft ihr draußen im Dorf. Knapp verpasste Treffer und unbeabsichtigte Eingaben gesondert notieren. Bildschirmlatenz ist in dieser Messung nicht enthalten.

Für die Reise `./catallaxy host` starten. In zwei weiteren Fenstern `./catallaxy join --hero Kael --profile A01` und `./catallaxy join --hero Iven --profile B01` starten. Pro Person und neuer Sitzung eine freie Kennung verwenden. Für den Folgetag die Kennung und Klasse beibehalten. Die zweite Person kann im ersten Durchlauf die Lehrperson spielen, damit keine Lösung verraten wird.

**Geführte Wiederholung.** Erst nach der freien Probe `./catallaxy kombi` anbieten. F7 startet neu, F8 schaltet zwischen normalem und halbem Tempo um. F4 wechselt direkt zwischen A und B. Die Hilfe verrät das Ziel und die nächste Aktion. Ein Erfolg hier ist keine selbstständige Buildwahl. [Bedienung und Messgrenzen](BEDIENUNG.md).

## Anweisungen für die spielende Person

1. Wähle eine Klasse und probiere die Einführung aus. Stelle zwei zusätzliche Techniken zusammen, mit denen du dich sicher fühlst. Benutze beide gegen ein bewegliches Ziel.
2. Spiele mit Kael die kurze Paradeübung. Wehre die Stöße ab. Wähle den Feldschliff, sobald die Übung dich dazu auffordert. Bestätige noch keine Platzierung. Du darfst jederzeit reagieren.
3. Bringe mit Iven eine andere Person sicher ins Dorf. Die andere Person möchte zuerst sehen, wohin es geht, und einmal ablehnen. Tauscht die Rollen.
4. Spiele dieselben Aufgaben mit der anderen Belegung. Was konntest du ausführen, ohne nach unten zu sehen? Wo wolltest du etwas anderes tun?
5. Am Folgetag ohne Hilfekarte eine Technik einsetzen, eine Aktion abbrechen und eine Person mitnehmen. Welche Belegung möchtest du behalten? Warum?

## Lokaler Beobachtungsbogen

Für die Reaktionsmessung in allen Varianten denselben Kael, dieselbe Parade und vergleichbare Warnungen verwenden. Vom ersten sichtbaren Angriffssignal bis zum ersten korrekten Tastendruck messen. Abgebrochene und verpasste Versuche getrennt ausweisen. Die vier Tasten der Referenz bleiben unverändert. Dort sind lediglich die beiden Technikplätze gesperrt.

| Beobachtung | Referenz | A · direkt | B · Umschalt |
| --- | --- | --- | --- |
| Gültige Paraden von zehn | | | |
| Median der Reaktionszeiten in ms | | | |
| Verpasste Warnungen und Fehlgriffe | | | |
| Ungewollte Bewegung oder blockierte Abwehr | | | |
| Technikpaar selbst gewählt und eingesetzt | entfällt | | |
| Reise abgelehnt und später abgeschlossen | | | |
| Unbeabsichtigte Übergänge | | | |
| Handkomfort und nötige Hilfestellungen | | | |
| Aufgaben am Folgetag ohne Hilfe | | | |

In M8 zusätzlich mit identischem Belagerungs-Replay fragen, wo der nächste Einschlag landet und welcher Korridor sicher ist. Zeitpunkt der Antwort, gewählte Richtung, tatsächlich sicheren Bereich und Effektstufe notieren. Ohne Ton wiederholen. Keine Hinweise während des Versuchs geben.

## Freie Jagd nach dem Bedienversuch

Zwei kurze Runden mit je einem Fremden anbieten. In einer Runde stehen einzelne Gegner weit auseinander, in der anderen trifft man auf kleine Rudel. Die Reihenfolge zwischen Sitzungen wechseln. Nur das Reiseziel nennen. Keine Fähigkeit vorgeben. Erst danach fragen, was die andere Person erleichtert hat, was man beim nächsten Mal wieder nutzen und worauf man verzichten würde.

| Beobachtung | Erste Runde | Zweite Runde |
| --- | --- | --- |
| Freiwillig angebotene und angenommene Hilfe | | |
| Art und Zahl der gewählten Gegner, Strecke, Zeit, Rückmärsche | | |
| Was hat sich am Weg, Kampf oder Wiedereinstieg geändert? | | |
| Welche Hilfe wurde ohne Hinweis ein zweites Mal genutzt? | | |
| Welche Hilfe wurde bewusst abgelehnt oder aufgehoben und warum? | | |
| Welche Vorbereitung fühlte sich verpflichtend an? | | |

Zum Schluss wichtigste Beobachtung, alternative Erklärung, Änderungsvorschlag und Gegenprobe vermerken. Freitext und Messwerte trennen. Die Entscheidungsregeln stehen im Versuchsplan.
## Sonderprobe für die Klassen

- Spielt Kaels ersten Pfad abwechselnd gegen Nyras Täuschung und Sabotage. Wechselt Figuren und Startseiten. Wer erkennt die echte Landung, wer findet eine Antwort auf die Parade?
- Spielt mit Fenna jeweils Rudel und Hain gegen Tamos Ballistik und Pionier. Beobachtet, ob der Luchs vor dem Schuss zu erkennen ist und ob man den Wächter sinnvoll umsetzen kann.
- Probiert auf der Brücke Nyras Sabotage mit Sichelsprung und Störklinge sowie Tamos Versorgung mit Zündschuss und Dampfstoß. Wiederholt die Aufstellung mit eigener Wahl auf beiden Seiten. Haltet fest, wer den Punkt halten konnte, wodurch ein Versuch abbrach und wer auf den zweiten Treffer reagieren konnte.
