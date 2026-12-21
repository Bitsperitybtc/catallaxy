# Auftrag für den Persistent Mode

## Änderung vom 21. Dezember

Der neue Auftrag hat Vorrang. Zuerst entsteht die [erste Region](../region/GLOCKENAUEN.md). Der Abschluss von M9, die erneute Balance und der Einzelentwurf der Klassen ruhen. Persönliche Beute gehört jetzt zum Spiel. Markt, Geld, Handel und Herstellung bleiben zurückgestellt. Am 21. Dezember wurde der Stand `2d091b2` einmal auf ausdrücklichen Wunsch übertragen. Alle weiteren Arbeiten bleiben lokal.

## Bisheriges Ziel

Arbeite im lokalen Klon `~/catallaxy` an **Catallaxy – The World We Made**. Entwickle den in [PLAN.md](PLAN.md) beschriebenen lokalen Spieltest-Build bis einschließlich M9. Lies [STEUERUNG.md](STEUERUNG.md), [KLASSEN.md](KLASSEN.md) und [WELT.md](WELT.md) für die spielerische Abnahme. Führe [STATUS.md](STATUS.md) als Arbeitsprotokoll. [POST-MVP.md](POST-MVP.md) ist ausschließlich ein Ideenarchiv und vom Auftrag ausgeschlossen. Übernimm Programmierung, Originalgrafiken, Blender-Modelle, Animationen, Audio, Tests und Dokumentation selbst. Ein Plan, ein Mockup oder ein erfolgreicher Build allein erfüllt das Ziel nicht.

## Erster Durchlauf

1. Prüfe Arbeitsverzeichnis, lokale Anweisungen, vorhandene Dateien und Git-Status. Lies den Spielplan, die drei Designdokumente und den Fortschrittsstand. Die Ausgangsfassung liegt lokal und kann vollständig unversioniert sein. Behandle sie als wertvolle Nutzerdaten. Vor der ersten Änderung eine wiederherstellbare, datierte Kopie der Quellen und Originalassets außerhalb des Quellbaums anlegen und anhand eines Dateiverzeichnisses prüfen. Keine Schlüssel oder fremden Projekte einsammeln.
2. Prüfe die vorhandenen Werkzeuge und starte `./catallaxy test`. Führe für M0 auch `./catallaxy preview` aus, nachdem frühere Aufnahmen gesichert wurden. Dokumentiere Messbedingungen. Godot, .NET und Blender liegen im aktuellen Klon unter `.tools/`. Installiere nur fehlende erforderliche Werkzeuge aus offiziellen Quellen lokal. Kein pauschales Neuaufsetzen.
3. Erste Änderung für M1 nach der Bestandsaufnahme ist ein reproduzierbarer Kampf von Kael gegen die bisherige Veyra. Zeichne Startwert und Eingaben auf, spiele sie ohne Grafik ab und vergleiche Zustände an mehreren festgelegten Zeitpunkten. Nutze diesen Test als Schutz beim Herauslösen der allgemeinen Kampflogik. Erhalte die bisherige Demo und den Modellvergleich über erreichbare Startoptionen.
4. Teste mit Kaels Parade die Eingabepfade A und B, bevor du weitere Klassen vervielfältigst. Erst zwei Techniken, dann die übrigen. Binde den Runenweber Iven als zweite Klasse ein. Prüfe Splitter, Rune, Gegenwehr und den Abbruch einer Weltaktion. Baue beide Bäume und den vollständigen Trainingsraum. Erhalte in M1 eine reproduzierbare Eingabeübung mit der bisherigen Vier-Tasten-Belegung als Referenz.
5. Baue ab M2 zuerst den gemeinsamen Moment. Zwei fremde Spieler können einander über Kaels Feldschliff und Ivens Sternenbogen helfen. Wirkung gegen einzelne und mehrere Monster, Reise, Ablehnung, Gefahrenabbruch und sichere Ankunft prüfen. M3 demonstriert die Erfahrung sowohl mit als auch ohne Schlacht. Die Kartenprobe in STEUERUNG.md entscheidet über den Kettensteg. Folge danach den weiteren Etappen aus PLAN.md.

## Arbeitsweise über längere Läufe

- Zu Beginn jeder Fortsetzung zuerst den letzten Stand in STATUS.md lesen und mit Dateien, Git-Status und den zuletzt genannten Tests abgleichen. Bereits nachgewiesene Arbeit erhalten. Bei Abweichungen die Ursache klären und den Stand korrigieren.
- Wähle die erste offene, ausführbare Aufgabe mit dem größten spielbaren Nutzen. Halte die Schritte so klein, dass die letzte lauffähige Fassung wiederherstellbar bleibt. Pro Schritt erst konkretes Abnahmekriterium, dann Umsetzung, Test und sichtbare Prüfung. Bei Grafik und Animation das Spiel tatsächlich rendern und das Ergebnis ansehen.
- Verändere weder Spielregeln noch Tests heimlich, damit ein Messwert passt. Dokumentiere Anpassungen mit Grund, alter und neuer Wirkung. Behalte einen festen Vergleichslauf und andere Startwerte für Gegenproben. Zeige den Unterschied in einem Replay, wenn Timing, Kollisionsregeln oder Balance betroffen sind.
- Nach jedem abgeschlossenen Arbeitspaket und vor jeder Unterbrechung STATUS.md aktualisieren. Notiere konkrete Pfade, kurze Startbefehle, letzte Ergebnisse, offene Mängel und genau die nächste ausführbare Aufgabe. Lege neue Berichte und Medien in eigenen Unterordnern von `captures/mvp/Mxx/` ab. Halte den aktuellen Abschnitt kompakt, archiviere ältere Details bei Bedarf.
- Jede Klasse braucht eine spielbare Eigenheit, ein lesbares Gegenmittel und einen nützlichen oder verspielten Moment für andere. Jede Zone braucht ein erkennbares Bild und einen eigenen Klang. Arbeite an einer vollständigen Begegnung, bevor du ihre Inhalte vervielfältigst. In M8 werden diese Qualitäten im Zusammenspiel geprüft.
- Verwende den [Testbogen](SPIELTEST.md) für reale Rückmeldungen. Ohne verfügbare Freiwillige den Versuch startbereit machen und die Akzeptanz als offen kennzeichnen. Keinen Testwert erfinden. Wegen fehlender Teilnehmer keine unabhängige Entwicklungsarbeit anhalten.
- Wenn ein Ansatz scheitert, Fehler eingrenzen und eine sinnvolle Alternative ausprobieren. Bei einem echten externen Hindernis den blockierten Teil samt Nachweis markieren und unabhängige Aufgaben weiterbearbeiten. Ein fehlender Grafikprozessor verhindert keine Kampftests.
- Beim Erreichen von M3 einen besonders einfach startbaren Zwischenstand herstellen und dokumentieren. Danach selbstständig bis M9 fortfahren. Keine routinemäßige Rückfrage nach jeder Etappe. Rückfragen nur bei einer echten Produktentscheidung, fehlender Berechtigung oder einem Konflikt, der sich nicht aus den vorhandenen Vorgaben lösen lässt.

## Grenzen

- Nur lokal entwickeln. Keine Commits, Pushes, Pull Requests, öffentlichen Deployments oder Veröffentlichungen. Keine vorhandenen Nutzeränderungen verwerfen. Keine destruktiven Git-Befehle. Keine externen Konten einrichten, kostenpflichtigen Dienste buchen oder Nachrichten an andere Personen senden.
- Mehrspielerprozesse zunächst ausschließlich auf Loopback. Keine öffentlichen Server oder Relays. Lokale Testclients, lokale Datenbanken und temporäre Testschlüssel getrennt von echten Nutzerprofilen halten. Ein öffentlicher Betrieb braucht einen gesonderten Auftrag.
- Die gesamte Ökonomie ist Post-MVP. Keine Entwicklung, kein Testaufbau und keine Integrationsvorbereitung dafür. Das gilt auch für lokales Testgeld, Handwerk und Ressourcensysteme. Das separate Experiment in Bitsperity bleibt unberührt.
- Technische Details sind anpassbar, solange die einschlägige Abnahme erhalten bleibt. Keine der acht Klassen, die Skilltrees, die freie Erkundung, die Weltfähigkeiten, die Qualitätsprüfung der Steuerung oder die Gildenschlacht stillschweigend streichen. Menschliche Spieltests und reale Hardwaremessungen dürfen nicht durch Botdaten oder Offline-Rendering als bestanden deklariert werden.

## Abschluss

Der lokale Auftrag endet nach M9, wenn die ausführbaren Kriterien nachgewiesen sind. Offene technische Abnahmen ausdrücklich als Teilstand ausweisen. Sind nur menschliche Tests oder Messungen auf nicht verfügbarer Zielhardware übrig, übergib den spielbaren Kandidaten mit genau diesen offenen Punkten. Keine Freigabe für Echtgeld oder öffentlichen Betrieb ableiten.

Der Abschlussbericht enthält Startanleitung, belegte Ergebnisse je Etappe, Steuerung, einen durchgängigen Solo-Durchlauf, einen Mehrspielerlauf, eine Belagerungsaufnahme, eine gemeinsame Reise zweier Fremder, den Vergleich der Bedienvarianten, Monster- und Zauberclips, Leistungsmessungen, bekannte Fehler und priorisierte nächste Verbesserungen.
