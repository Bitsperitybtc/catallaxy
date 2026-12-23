# Catallaxy · Stand des MVP

**Neuer Auftrag vom 21. Dezember.** Jetzt entsteht die [erste Region](../region/GLOCKENAUEN.md) mit einer ummauerten, bewohnbaren Stadt, Umland ringsum, Monstern, persönlicher Beute und einem eigenen Dungeon. M9, Balance und Klassenarbeit pausieren. Die folgenden M-Etappen und Protokolle halten den bisherigen Stand fest.

**Gültiger Umfang.** Kael und Iven zuerst. Die gesamte Ökonomie steht ausschließlich im [Archiv](POST-MVP.md) und bleibt vom Lauf ausgeschlossen. M5 behandelt Erkundung und Monster, M8 das Spielgefühl. Maßgeblich sind [Steuerung](STEUERUNG.md), [Klassen](KLASSEN.md) und [Welt](WELT.md). Die Tabelle und die Prüfprotokolle unten unterscheiden spielbare Inhalte von ausstehenden Prüfungen.

## Ausgangsstand vor M0

- Lokaler Klon in `~/catallaxy` auf main, zum Zeitpunkt der Planung ohne Commit. Quellen und Assets liegen unversioniert vor.
- Godot 4.8 .NET, .NET SDK und Blender 4.5.18 LTS lokal. Das Offline-Duell Kael gegen Veyra ist über `./catallaxy` spielbar. F2 startet die Demo, F3 vergleicht die Modelle, `./catallaxy compare` zeigt beide nebeneinander.
- Bei der ursprünglichen Planung geprüft mit `./catallaxy test`. 22 Kampftests, Build, Szenenstart, 53 Knochen und zehn Clips geladen. Der Klingentest meldete KAEL_MOTION_OK. Das gilt für die vorhandene Demo.
- Spielsimulation in `sim/Duel.cs`, Testspieler in `sim/Sparring.cs`, sichtbare Szene in `game/Clearing.cs`, Modell und Animation unter `art/kael/`. Videos in `captures/kael-vergleich.mp4` und `captures/kael-v2-duell.mp4`.
- Weltpersistenz, echte Mehrspielerprozesse, weitere spielbare Klassen, Talentbäume, Weltfähigkeiten und Gildenschlacht fehlen. Veyra ist eine Gegnerin. Die aktuelle Demo verwendet Q/W/E/R, Leertaste und Grundangriff.

## Etappen

| ID | Ergebnis | Status | Nachweis oder nächste Prüfung |
| --- | --- | --- | --- |
| M0 | Ausgangspunkt | geprüft | Quellen und Assets sichern, Test und Vorschau reproduzieren |
| M1 | Kael und Iven | geprüft | Replay, Eingabepfade A/B, 15 Paare pro Klasse |
| M2 | Gemeinsame, persistente Welt | geprüft | Zwei Fremde, Feldschliff und Portal, Neustart und Wiederbeitritt |
| M3 | Erster spielbarer Abend | geprüft | Solo, gemeinsame Reise, Brücke im 4v4, Spieltest |
| M4 | Vier Klassen und Gilden | geprüft | Liora und Sera, Solo und Gruppe, Wiederbelebung und Rast |
| M5 | Provinz und Monster | geprüft | Acht Arten, zwei Eliten, zwei Bosse und drei Solo-Ziele |
| M6 | Acht Klassen | geprüft | 80 Kampffähigkeiten, 24 Weltfähigkeiten, 96 Talente, 24 Builds |
| M7 | Grauwacht | geprüft | Beide Siegwege, 32 Testclients und Lastprofil |
| M8 | Spielgefühl und Lesbarkeit | geprüft | Acht Signaturen, Bedienversuch, Klang und Balance |
| M9 | Lokaler Test-Build | pausiert | Neuer Vorrang für die erste Region |
| R1 | Brückenhain und die Glockenauen | aktiv | Entwurf und Gelände, Stadt, Häuser, Umland, Tiere, Beute, Dungeon, Reiseprobe |

**Nächste Aufgabe.** R1 · Zuerst Bildzeiten und Nachladeruckler beim Laufen in 2560 × 1600 weiter prüfen. R1.8c und die Reiseprobe bleiben bis dahin zurückgestellt.

## Verlauf

### 20.12.2026 · M0

Sicherung vor der ersten Änderung in `~/catallaxy-baseline-20261220T120338Z-RgU3avde/files`, 52 Dateien einschließlich Aufnahmen. `sha256sum -c ../SHA256SUMS` dort und Abgleich mit dem Original erfolgreich. Werkzeuge und Build-Caches sind ausgenommen. Der lokale Test läuft auf einer separaten Kopie. Rückweg ohne Änderungen am aktuellen Stand über eine Kopie der Sicherung mit dem lokalen `.tools`-Verzeichnis.

`./catallaxy test` mit isoliertem Godot-Nutzerprofil besteht alle 22 Kampftests und die Klingenprüfung, nachdem der erste Versuch in der Schreibsperre für Standardlogs endete. `./catallaxy preview` dauert inklusive Build 27,9 s mit Xvfb und llvmpipe bei 1280×720. Vier Bilder in `captures/mvp/M00` neben System- und Testprotokoll. Normale Kamera in `duel.png`, rote Helmzier, scharfe Silhouetten und kurzer Blick auf Haus und Brücke. Q trifft nach 10/9/17 Schritten, Konter nach 9. Kein Hardware-FPS-Nachweis.

### 20.12.2026 · M1 · Vergleichslauf

`tests/DuelReplay.cs` prüft die gespeicherten 689 Eingaben aus `tests/duel-83.json` gegen 57 Zustände auf dem unveränderten Duell. Seed 83, Sieg, 3 Paraden, 560 Restleben. Kontrolllauf ohne Fähigkeiten scheitert wie erwartet. 1000 Durchläufe samt Prüfungen in 208,24 ms mit .NET 10 Release auf i9-13900HX. Nachweis in `captures/mvp/M01/legacy.log`, erneut mit `dotnet run -c Release --project tests -- --measure-duel` in der lokalen SDK-Umgebung.

### 20.12.2026 · M1 · Regeln und Iven

Neue gemeinsame Simulation unter `sim/Combat` mit Zeitfenstern, einzelnen Geschossen und Feldern, Kael, Iven, ersten Techniken und Talenten. `tests/CombatChecks.cs` prüft automatisiert beide Belegungen, beide Laufarten, die Referenz und die ersten Fähigkeiten. 468 Prüfungen in `captures/mvp/M01/controls.log`, einschließlich 15 Paaren je Klasse × drei Pfade für die Belegung. Das ersetzt keine Begegnungs- und Balanceproben. Kaels Blender-Hilfsfunktionen sind wiederverwendbar. `art/heroes/bake.sh Iven` erzeugt das zweite Modell mit 38 Knochen und 16 Clips. Protokoll in `captures/mvp/M01/iven.log`.

### 20.12.2026 · M1 · Übungshof

`./catallaxy train` und `./catallaxy train --hero Iven`. Übungshof auf der Farnlichtung, B für das Buch, F1–F6 für Klasse und Versuche. Tasten siehe README. `./catallaxy gallery` öffnet die Modellansicht. Kael hat im neuen Raum zusätzliche Posen, Ivens Mantel folgt nach der Sichtprüfung den Beinen. Mit der Bildkontrolle wurden auch überlappende Namensschilder und der zu nahe Hintergrund in der Galerie korrigiert.

`./catallaxy test` besteht, einschließlich 1380 Trainings- und 468 Eingabe-/Kampfprüfungen, 13 Prüfungen in der Godot-Szene und bisheriger Duelltests. Beide Reihenfolgen der Technikplätze und alle 15 Paare mit jedem Talentabschluss pro Klasse ausgeführt. Lokale Daten in `captures/mvp/M01/verification.log`. Vulkan auf der RTX 4070 Laptop, virtuelle Anzeige. Beide Signaturen bei normalem Zoom in `Kael.mp4` und `Iven.mp4` unter `captures/mvp/M01`, 306 Frames mit Stereo-Ton, als Offline-Video. Xvfb meldet fehlendes DRI3. Bei einzelnen Aufnahmen meldete Godot beim Beenden zwei verbliebene Objekte. Im erneuten ausführlichen Durchlauf nicht reproduziert. Laufzeitmessungen folgen separat. Die Gegenprobe mit Netzwerk steht in M2 an, die Akzeptanz durch Menschen ist ungetestet.



### 20.12.2026 · M2 · Speicherung und Transport

`dotnet run -c Release --project tests` prüft unter anderem die Migration von SQLite v1 auf v2, Sicherung und Wiederherstellung sowie zwei Prozessabbrüche direkt vor und nach dem Commit der Welttransaktion. Vorher kein Eintrag, nachher genau einer, Integritätsprüfung jeweils ok. Weitere Fälle in `captures/mvp/M02/storage.log`. Bei einem Zielwechsel wird die alte Bestätigung verworfen. Ein zuerst als absoluter Tick interpretierter Zeitabstand für den Kettensteg wurde korrigiert und mit einer Zwischenmessung getestet.

`dotnet run -c Release --project tests -- --network` mit zwei echten Loopback-Verbindungen. Die Testschicht verzögert vollständige TCP-Nachrichten um 50 ± 10 ms pro Richtung und simuliert 1 % Verlust auf Nachrichtenebene. Aktionen mit Nebenwirkung erhalten dann zusätzliche Verzögerung. Keine Betriebssystem-Paketfilter. Bei der Parade kam der Tastendruck nach fünf Schritten an und begann auf genau diesem Eingangsschritt. Annahme mit Kontrolle der Kampfsperre, Korrektur der Vorhersage und erneutes Verbinden erfolgreich. Messung in `captures/mvp/M02/network.log`. Godot-Integration steht noch aus.

### 20.12.2026 · M2 · Zwei Spielfenster

`./catallaxy solo` startet eine private Welt. `./catallaxy host` und zweimal `./catallaxy join` mit verschiedenen Figuren oder Profilen für das gemeinsame Spiel. Start und Steuerung in README. In `captures/mvp/M02` liegen die Protokolle von Solo und zwei echten Godot-Fenstern mit automatischen Eingaben. Vergleich über `tests/two-windows.sh --rendering-method mobile --rendering-driver vulkan`. Im letzten Lauf beide PAIR_OK, 319 Weltstände, maximal acht Nachrichten in der Warteschlange, kein abgewiesener Client. Der Feldschliff wurde abgelehnt, angenommen und aufgehoben. Nach dem Laufen und der Vorschau wurde die Portalreise abgelehnt, dann von beiden unabhängig bestätigt. Drei Restplätze. 56 weitere technische Prüfungen zu Speicherung, Wegsteinen, Kampfsperren, Gruppen, Schliff und Portal in den Simulationstests.

Das zunächst verdeckte Portal liegt höher, Dach und Baumkronen geben den Blick frei. Das Fachwerkhaus am südöstlichen Dorfrand steht drei Meter weiter vom Pfad weg. Kontrolle in `Kael-portal.png` und `Iven-platz.png`. Vulkan auf der Laptop-GPU, Xvfb und isolierte Testprofile, keine menschliche Einschätzung und keine Plattformfreigabe. Die Fassung enthält noch keine belebte Jagdstrecke.



### 20.12.2026 · M3 · Vier Arten und ihre Gegenwehr

Die echte Welt bevölkert Feld und Ufer über `sim/Play/Wildlife.cs`. Erste Fassung des Feldbuchs mit N. Modelle und eigenständige Skelettteile in `game/Play/Critter.cs`, `RiverAnimal.cs` und `GroveAnimals.cs`. Die Zeitlupe kann über die Aufnahmen unter `captures/mvp/M03` verglichen werden. `dotnet run -c Release --project tests -- --wild` mit einem eigenen SQLite-Speicher pro Szenario. Bei 516 Prüfungen gingen Kael bei regungslosem Warten 105, 93 und 118 Leben am ersten Treffer verloren. Mit Ausweichen gegen Mooskappe und Otter oder zu Fuß durch die Ranken blieb er dabei unverletzt. In 138 Versuchen aus unterschiedlichen Richtungen und Abständen mit 4,8 bis 6,05 m/s und einer halben Sekunde Reaktionszeit war die erste Kreuzzange des Königs ohne Fähigkeit zu öffnen. Nachweis in `beasts.log`. Kein Spielertest.

Korrekturen nach Sichtprüfung an der Neigung des Pilzhutes, der bewaldeten Sichtachse und der Triangulation der Warnkreise beim Zoomen. Die erste Filmfassung von Otter und Wicht meldete am Ende überzählige Godot-Objekte. Ungenutzte Tiergelenke werden jetzt nur noch an der jeweiligen Art erzeugt. Eine weitere Sicht- und Abschlussprüfung folgt.

### 20.12.2026 · M3 · Wege, Musik und Feldlager

Die ersten Techniken werden ab Stufe 2 im Buch über B gewählt, weitere pro Stufe. Die Einweisung bei der Übungsleiterin und Unterstützung über V geben den Umgang mit Weltfähigkeiten frei. Die Wegproben lassen sich wiederholen. H zeigt die Gruppe und den auf Wunsch rufbaren Begleiter bei `./catallaxy solo`. `--alone` für einen Weg ganz allein. Die Figuren konnten sich in der ersten Gruppenprobe vor einer Brücke gegenseitig blockieren. Im Abenteuer können Reisende nun durch andere Reisende der gleichen Seite hindurch. Monster und die Kollisionen im PvP bleiben unverändert.

Unter `captures/mvp/M03` liegen fünf automatische Wege mit und ohne Partner und zwei verschiedenen Zielen in `routen.log` sowie die Bilder und Prozessprotokolle der Versuche mit getrennten Spielfenstern in `zu-zweit` und `schrein`. Die Echtzeitvideos in `solo` und `schrein` haben keinen Ton. Die Eingaben sind beschleunigt geplant, Dauer und Akzeptanz mit Menschen noch offen. `Muehlrad.mp4` zeigt die Landschaft mit eigener Musik und Geräuschen aus dem Spiel im Offline-Render. Kettensteg bleibt. Selbst mit 36 Schritten Vorschau spart er auf dem Weidenweg 1,60 und zum Schrein 6,13 Sekunden. Der Umweg funktioniert jeweils zu Fuß. `kettensteg.log` enthält die Strecken.

Das Feldlager T ermöglicht Duelle und Brückenwacht mit eigenem Build und Gegnern. `dotnet run -c Release --project tests -- --bridge` prüft 534 Fälle einschließlich 3580 deckungsgleicher Schritte mit und ohne mitgebrachte Effekte im Vergleich. `ueben.log` enthält außerdem den Duellsieg. Erster visueller Durchlauf mit zwei Godot-Clients und sechs Bots. Bericht und Zeit stimmten überein. Das Wasser war stellenweise überbelichtet, beim Schließen liefen Schritte mit bereits freigegebener Musik. Beide Ursachen geändert, zweite Prüfung läuft.

### 20.12.2026 · M3 · Start, zwei Wege, 4v4 und Wiederanmeldung

`./catallaxy` öffnet die Figurenwahl mit Solo, Beitreten, Üben und Feldlager. Die alte Demo ist über `./catallaxy play` erreichbar. Der Übergang aus der Auswahl ins Training und mit frischem Profil in eine eigene Welt ist geprüft. Lokale Bedienprobe mit `./catallaxy trial ref`, `trial a`, `trial b` und dem Ablauf in SPIELTEST.md. Die Akzeptanz beider Belegungen bleibt offen. Der Standard ist vorläufig A. Die Versuche mit gesteuerten Eingaben sagen nichts über die benötigte Zeit bei Menschen.

Alle folgenden Nachweise liegen unter `captures/mvp/M03`. Beide Wege mit zwei getrennten Godot-Prozessen, außerdem beide Wege jeweils mit einem Prozess und Begleiter. Schrein mit 166 EP, Weidenkönig mit 255 EP, beide zurück in Brückenhain. In `zu-zweit/heimspiel.mp4` ist die koordinierte Rückreise zu sehen, im separaten Gefecht `4v4/bruecke.mp4` stimmen beide Berichte bei 1523 zu 1800 Schritten überein. Beide Filme in Echtzeit mit zwei Kameras à 960×540, 30 fps Bildschirmaufnahme ohne Ton. Das Wasser bleibt blau und das Beenden erfolgt ohne den vorherigen Tonfehler.

Mit demselben Spielstand nach der Reise und zwei weiteren Weltstarts die Brückenwacht gespielt und den Bericht wieder aufgerufen. Protokolle in `neustart`. Beide Stufe 5, Kael 2/0/0 mit 1+2, Iven 0/2/0 mit 3+4, zwei besuchte Orte, keine Portale, Bericht 36 mit 3538 Schritten, sechs Bots. `./catallaxy test` besteht mit fünf Fortschrittsläufen, darunter 4v4 mit sieben Bots und Wiederanmeldung. Testausgaben in `test.log` und `routen.log`. Das Skript `tests/spielabend.sh` fasst die grafischen Läufe auf temporären Profilen zusammen.



### 20.12.2026 · M4 · Bogen und Glockenspiel

`./catallaxy train --hero Liora` und `--hero Sera` sowie die Galerie und das Abenteuer öffnen beide Figuren. Aus `art/heroes/woodwind.py` und `gestures.py` erzeugt `art/heroes/bake.sh Liora Sera` die beiden Blender-Dateien und GLBs. Liora hat 41 Knochen und 17 Clips mit eigener Sehne und zwei beweglichen Bogenarmen. Sera hat 42 Knochen und 16 Clips mit vier unabhängigen Glocken. Sichtkontrolle frontal, Profil, Rücken, beim Zaubern und in normaler Spielkamera. Der Bogen verdeckte zuerst das Gesicht. Der obere Arm neigt sich nun nach außen. Der Chor wurde mit sieben aufsteigenden Glocken und einem eigenen Ton zum Heilimpuls deutlicher vom Schadenskreis abgesetzt. 315 Bilder je Film mit Stereo-Ton, als Offline-Render unter `captures/mvp/M04/Liora.mp4` und `Sera.mp4`. Die zweite Meldung COMBAT_CAPTURE_OK am Ende betrifft eine letzte Frame-Benachrichtigung beim Schließen, die jetzt ebenfalls ignoriert wird.

`dotnet run -c Release --project tests -- --roles` prüft 60 Bogen- und 45 Klangregeln einschließlich Unterbrechung und Bewachung von Deckung. Die Welt errechnet die Bogenspannung selbst. Das Taktwechsel-Manöver erhält bei fehlendem Pfadpunkt eine Spur ohne Gruppenbonus. Andernfalls wäre die gelernte Technik ohne diesen Punkt nicht einsetzbar. Seras Übungsgruppe wird beim Start initialisiert, damit auch die Wiederholung Verwundete hat. Ein Schritt nach dem Schuss las zuerst die bereits zurückgesetzte Bewegung, behoben im Test für Sturmlauf. Gegenprobe zur Heilung berücksichtigt den tatsächlichen Gegenangriff von 86 Schaden. `rollen.log` und `kampf.log` enthalten die Ergebnisse. In der Netzprobe konnten zufällig vertauschte Startplätze den Abstand über vier Meter vergrößern. Der Prüfweg läuft jetzt quer zu beiden Startplätzen, prüft den Abstand zusätzlich und lässt die Reichweite unverändert. Drei erfolgreiche Durchläufe unter `netz.log`.

Die Grafikprobe `tests/spielabend.sh` startete beim ersten Mal mit zwei gleichzeitig angelegten Godot-Shaderverzeichnissen im gleichen Testprofil. Beide Testfenster bekommen nun pro Skriptaufruf ein getrenntes Benutzerverzeichnis. Der vollständige Lauf am aufbewahrten M3-Stand ist in `captures/mvp/M03/spielabend.log` dokumentiert. Die neuen Weltfähigkeiten und das Miteinander von vier Personen stehen noch aus.

### 20.12.2026 · M4 · Eine Gilde zu viert

`tests/vier.sh --rendering-method mobile --rendering-driver vulkan` öffnet vier getrennte Spielprozesse. Jede Figur startet mit einem frischen Profil. Die von Eingaben gesteuerte Gruppe gründet Schwalbennest, verabredet sich in Gruppe und Gilde, markiert den Weg und besiegt den Weidenkönig. Alle vier haben nach der Heimreise 241 EP, vier Einträge im Feldbuch und keinen Tod. 1110 übertragene Weltstände, höchstens acht wartende Pakete, kein ungültiger Client. `captures/mvp/M04/gilde` enthält den 54-Sekunden-Ausschnitt der Bildschirmaufnahme mit vier Fenstern, ohne Ton, sowie die Protokolle und Bilder. Die Gruppenleiste dient als Zielhilfe. Seras Techniken fielen bei einem zu weit entfernten angewählten Verbündeten auf sie selbst zurück. Jetzt meldet der Server den Fehler und erhält die Abklingzeit. Gegenprobe für drei Fähigkeiten in `tests/CompanyChecks.cs`.

`dotnet run -c Release --project tests -- --party` spielt die Strecke mit jeder der vier Klassen einzeln und ohne Bot, zu viert auch ohne Sera und in einer Gruppe aus vier Seras. Alle haben den Weidenkönig erreicht und besiegt. `jagd.log` enthält die Ergebnisse. `./catallaxy test` besteht einschließlich der 77 Prüfungen für Zustimmung, Rast, Gruppen und die Bewegungshilfen. Gilden werden gespeichert, Nachrichten nur an Berechtigte geschickt und nach dem Trennen verworfen. Die Prognose für frisch eingesetzte Patrouillen begann beim Sollpunkt. Sie beginnt nun an der tatsächlichen Position und berücksichtigt Boden und Tempo. Alle 16 Folgeschritte im Abstand von jeweils 47 Ticks mit der echten Patrouille verglichen. `./catallaxy hilfe-test` prüft alle zwölf bisherigen Angebote mit je zwei ungruppierten, separaten TCP-Clients und den Gegenfall außerhalb der Reichweite. Vorbereitete Startstände in einer flüchtigen Testwelt. Nachweise in `gemeinschaft.log`, `welthilfe.log` und `test.log`.

`Abendchor.mp4` zeigt den Abend am Mühlrad mit drei zeitversetzt eingesetzten Stimmen, stiller Rast auf dem Brückengeländer, Laternen, Ausstieg und lokalem Stummschalten. Offline mit Stereo-Ton, eigener achttaktiger Satz und 160 Simulationsschritte pro Takt. `Abendchor.log` und die Bilder dokumentieren LP und Stimmenzahl. Beim ersten Versuch hatte der Test Kael vor dem Ende der fünfsekündigen Kampfsperre hinsetzen wollen. Die Regel bleibt bestehen, der Test wartet jetzt auf den sicheren Moment und prüft das Sitzen. Bei der Aufnahme wurde zudem ein doppeltes Abmelden einer Bildbenachrichtigung gefunden und behoben. Noch offen bleiben freie Nutzung und Akzeptanz durch Menschen.



### 20. Dezember 2026 · M5 · Quer durch die Provinz

`Terrain`, `Exploration`, `Compass`, `Outlands`, `Highlands`, `Trees`, die Bodenshader, `Weather` und `RidgeAir` erweitern den Weg bis Grauwacht. Versteckte Pfade, Windspiele, eine wiederverwendbare Bergbahn nach dem ersten Aufstieg und gemeinsame Erinnerungen sind über V erreichbar. M zeigt Entdeckungen und Chronik an. Der Felsüberhang lässt den Blick ins Tal frei. Das erste Tal wirkte zu nah, daraufhin kleinere Häuser, tiefer liegende Burg, sanfterer Hang und mehr Tiefe im Fels.

`dotnet run -c Release --project tests -- --hike` prüft die reine Begehbarkeit ohne Gegner und ohne Abkürzungen. Alle vier bisherigen Klassen in beide Richtungen bestanden, knapp 1171 Meter und 194 bis 216 Sekunden pro Richtung. Auch Abbruch, Zustimmung, Kampfsperre und Erinnerung nach dem Neustart geprüft. `captures/mvp/M05/weg.log`, `testA.log` für den Stand der bisherigen Tests und je 17 Bilder aus der normalen Kamera unter `Tag`, `Dunst`, `Nacht`, `Regen`. Über `--country --sights --hero Liora --trace <Ordner> --season <Tick> --pace 12` reproduzierbar. Winzige Partikel lösten einen Fehler bei der Dreieckszerlegung aus. Auf direkte Primitive umgestellt und alle vier Durchläufe wiederholt. Vollständige Reise mit der neuen Tierwelt, Bestiarium, Gießerei, Wal und Soloziele stehen noch aus.

### 20. Dezember 2026 · M5 · Jagd und Rückweg über den Grat

`HighCountry`, `Wildlife`, `Observation` und die neuen Figuren in `game/Play` ergänzen Mondfalter, Dornhirsch, Steinhüter, Wolkenwidder und Sturmleitkuh. Eigene Flügelfächer, Geweih und Hörner, Beine mit inverser Kinematik, aufklappende Steintüren, vier neue Klänge. Die gelbe Front des Hüters mindert 100 auf 25 Schaden, bei geöffnetem Rücken werden daraus 150. Die Bodenzeichen folgen der Geometrie im Weltprozess. Sichtprobe ergab verdeckte Geweihe und eine Tanne über dem Hüter. Namensschilder und Ausblendbereich angepasst. Der erste Widderlauf kreuzte das Ziel und kehrte die Richtung des zweiten um. Die Finte hält jetzt 1,68 m vor dem Ziel, der Stoß reicht bei freier Bahn 4,12 m und im Test mit Wand 0,95 m. Die normale Körperkollision darf einen fest angekündigten Anlauf der Tiere bis zum Einschlag nicht seitlich verschieben. Auch die Begleit-KI weicht Wolken und Geröll aus.

`dotnet run -c Release --project tests -- --mountain` prüft die Gegenwehr mit und ohne Reaktion einschließlich Festlegung der Ziele, Abbruch, Wetter und Netzwerkdarstellung. 631 Prüfungen, siehe `captures/mvp/M05/berg.log`. Die fünf zweispurigen Offline-Clips dort heißen `Moth.mp4`, `Stag.mp4`, `Cairn.mp4`, `Ram.mp4` und `Matriarch.mp4`. Jede Aufnahme zeigt den Konter. Die letzten Lebenspunkte der Elite und des Steinhüters fallen erst auf der langen Route. Über `--study <Art>` und optional `--macro` lassen sich beide Ansichten prüfen.

`--trek` im Testprojekt startet vier Reisen ab leerem Profil ohne Begleitung. Alle vier erreichten ohne Tod 720 EP und erlegten 21 Tiere einschließlich Sturmleitkuh. Dauer 298 bis 343 Sekunden bei automatischer Bedienung. Die erste Version endete am Bahnhof, der Wiedereinstieg war noch am Grat. Der Weg führt nun weiter über die Westbrücke bis zum Dorfstein. `solo.log` enthält den Nachweis nach dem Neustart. Auch die separate Autorität und ein echter Godot-Client mit `--join --hero Kael --trek` erreichten das Ziel über den normalen Eingabepfad. Siehe `reise/ueber-den-grat.mp4` mit knapp 311 Sekunden bei 30 fps, ohne Ton, sowie `reise/Kael.log` und `reise/welt.log`. Das ist ein automatisierter Durchlauf.

Feldbuch N mit Wetterbeobachtungen und Solozielen. Fünf eigene Steinhüter ohne Gegentreffer sowie die Spur der drei Nebelwidder am versteinerten Ei geben wählbare Titel, keine Werteboni. Gruppen und aktive Begleiter zählen bei diesen Prüfungen nicht als Solo. Das Abbestellen eines Gehilfen lässt die Verbindung zur Figur im Dorf bestehen. Nur aktive Begleiter sperren die Wertung. `--records` prüft auch den Titel nach Neustart und eine zweite Runde im selben Nebel. Die kurze Serie der Testwachen in `solo-ziele.log` verwendet angeschlagene Trainingsziele und ist keine Spielzeitangabe. Die Nahbegegnung trägt den Widder als friedliche Nebelbeobachtung ein. Siehe auch das kurze Video `Sternenspur.mp4`. Drittes Ziel folgt im Dungeon.

### 20. Dezember 2026 · M5 · Die versunkene Gießerei

`Foundry`, `Belfry`, `Crucible` und `BellRun` mit eigener Halle, Schlotgalerie, Rußmolch und Glockengießer. V am Förderkorb südlich des Wegs bei x 484. Eine lokale Gruppe mit einer bis vier Figuren einschließlich etwaiger Begleitung. Einzelne Zusage, Wiedereinstieg, verstecktes Hammerlied, erster Kampf mit Abkühlung im Wasser, Schallringe mit offenem Sektor, wechselnde Ventile, danach beides gleichzeitig. Die erste Angriffsphase kann den Kern nur bis 54 % senken. Ein Test mit übergroßem Treffer prüft die Grenze. Das neue Soloziel Kühle Hände verlangt einen Sieg ohne Brand und schaltet den Titel Kaltgießer frei.

`dotnet run -c Release --project tests -- --foundry` und `./catallaxy test` grün, 65 Prüfungen in der Gießerei. Jede bisherige Klasse hat alleine im ersten Anlauf gewonnen. `captures/mvp/M05/giesserei.log`, `test-guss.log`, `Newt.mp4`, `Glockengiesser.mp4`. Letzterer zeigt Iven mit Ton, inklusive Anfahrt, Kampf und Heimweg zum Schacht. Ein verschobener Mittelpunkt zwischen zwei Paketen ist korrigiert, der Test prüft Winkel, Wachstum und Mittelpunkt. Die Anzeige am oberen Rand ist schmaler und hält die Gefechtstaste frei.

`tests/vier.sh --foundry --rendering-method mobile --rendering-driver vulkan --disable-vsync` mit eigenem Speicher und vier frischen Profilen der Stufe 8 direkt am Schacht. Beim Kaltstart mit vier Grafikprozessen war einmal das Startzeitfenster zu kurz, danach einmal der Puffer für Weltstände voll. Das Skript wartet nun vor dem ersten Beitritt bis zu 60 Sekunden. Clientseitig bei Rückstau den ältesten vollständigen Zustand verwerfen, serverseitig unverändert geordnete Befehle. `./catallaxy network` prüft zusätzlich das Nachholen nach 270 Schritten ohne Lesen. Alle vier Godot-Clients erreichten die acht regulären Phasen und die Rückkehr ohne Neustart. `gruppe/glockengiesser.mp4` zeigt alle vier Fenster ab Ankunft der Clients mit 30 fps und ohne Ton. Protokolle der Gruppe inklusive Netztest daneben. Alle Eingaben automatisch.

### 20. Dezember 2026 · M5 · Das Wolkenlied und die Karten

`CloudSong`, `CloudWalk`, `Flight`, `CloudWhale`, `SongStones` und `CloudMusic`. Ein wandernder Wolkenwal, Landeplatz am nördlichen Rand des Grats, drei nacheinander spielbare Klangsteine und ein freiwilliger Flug über das Tal. Die Wanderung kündigt ihn an. Der erste Stein kann ihn auch danach rufen. Die Gruppe darf spontan entstehen. Ein Duett verkürzt die Dauer eines Tons. Pro abgeschlossener Note bleiben 40 Sekunden bis zur nächsten. Der Fortschritt wird mit der Welt gespeichert. Nur die aktive Eingabe bricht bei Trennung ab. Abflug elf Sekunden nach dem Lied, Flugzeit 14,5 Sekunden. Die Kamera folgt den Passagieren, die Welt schützt sie am Landeort. Zweites V zum Aussteigen. Alle zwölf Arten im Feldbuch.

`dotnet run -c Release --project tests -- --whale` in `captures/mvp/M05/klangsteine.log` mit vier Sololäufen und 31 Prüfungen. `--cloud-clients` in `fluggast.log` mit zwei TCP-Clients und beschleunigtem Takt. Der erste steigt zwischen zwei Noten und ein zweites Mal während des Flugs erneut ein. Der zweite kommt ohne Gruppe nach dem ersten Ton und spielt weiter. Zwei Wertungen, ein Chronikeintrag. Der erste Film zeigte einen abgeschnittenen Anflug und einen zurückbleibenden Lebensbalken. Die Landung, Kamerafahrt und die Figuren im Sattel sind korrigiert. `Schatten.mp4` zeigt den Besuch im Dorf und `Wolkenlied.mp4` Lioras komplettes Lied bis zur Rückkehr. Offline mit Ton und 60 Bildern pro Sekunde, letzterer 43,3 Sekunden und −9,8 dB Spitze.

Karte mit Gelände, Flüssen und Abgründen, Orts- und Gruppenmarken. Früher zeigte M im Dungeon den Ausschnitt der Oberfläche und G markierte in der Kartenansicht den Kameraboden. Jetzt gibt es eine eigene Raumkarte. Die inverse Projektion entspricht der Zeichnung, Markierungen auf anderen Ebenen bleiben verborgen. `--country --atlas --trace <Ordner>` prüft die Zeigerposition am Förderkorb und am Kupferventil und rendert fünf Ansichten. Bilder in `karten/`. `./catallaxy test` grün. Die Feste selbst und die gemeinsame Erkundung dort folgen.

### 20.12.2026 · M5 E · Grauwacht und Abschluss der Provinz

`sim/Play/Citadel.cs` beschreibt die begehbaren Ufer, Tore, Türme und Sichtlinien. `game/Play/Ramparts.cs`, `Belfort*.cs` und `CourtGarden.cs` zeichnen die Feste. Die Hohe Pforte öffnet eine friedliche Ebene mit drei Brücken, eigener Karte, Glockenspiel und dem Lied des Wehrs. Die gestrichelte Transparenz der Verdecker hat auf Distanz geflimmert. Nahe der Figur werden jetzt nur die oberen Bauteile entfernt. Das Mosaik der Hauptbrücke bleibt von beiden Holzstegen unterscheidbar. M7 nutzt denselben Grundriss für den Krieg.

`./catallaxy test` und `dotnet run -c Release --project tests -- --trek` in `captures/mvp/M05/abschluss.log`. 55 Festungsprüfungen, 52 Ortsprüfungen, sieben Geheimnisse in sechs Gebieten alleine und zu zweit mit Neustart, vier Solo-Gratwege mit Begegnungen ohne Tod. `./catallaxy network`, `./catallaxy hilfe-test` und `--cloud-clients` in `abschlusspaar.log` bestanden. `--country --keep --hero Liora` ergibt im Offline-Film `Grauwacht.mp4` 62,4 Sekunden aus der Spielkamera mit Ton, beide gemeinsamen Einträge und Rückkehr. Karten und normale Kamera in `karten/` und `Liora-Rundgang-*.png`. Damit ist die technische Abnahme von M5 erreicht. Freie Reisen mit Menschen bleiben offen.



### 20. Dezember 2026 · M6 A · Der Anker und die Lücke

`sim/Combat/{Vanguard,Orren,Nyra}.cs` mit gemeinsamem Trefferzeitpunkt, Ausrüstung, fünf brechbaren Schilden, Partner, Standfestigkeit, Winkelfokus, Ankern und Sicht. Protokollversion 3 überträgt u. a. den beschädigten oder abgeschalteten Zustand der Objekte. `dotnet run -c Release --project tests -- --flank` prüft alle 24 Knoten und beide Seiten von Nyras Q in Schritt 53. Frontal, bei Finte, bei gebrochenem Anker und nach einer Fessel gehen 22 von 88 Schaden durch. Beim Tausch hinter den Schild alle 88. 231 Prüfungen in `captures/mvp/M06/flanke.log`.

`--party` blieb zuerst mit Nyra auf dem Hinweg stehen. Der Testspieler versuchte eine noch unbekannte Technik. Der Server hat sie wie vorgesehen abgewiesen. Der Helfer liest jetzt den Lernstand der Spielfigur, eine eigene Prüfung schützt jede Technikeingabe. Beim ersten Dungeonversuch ohne Entscheidungen für Nyra reichten Grundangriffe nicht. Mit gezieltem Ankern und Winkelfokus gewinnen beide Neuen solo beim ersten Versuch. `sechs.log` enthält den vollständigen Konsolentest, `--trek`, `--hike` und `--party` mit sechs Figuren. Der kurze Weg endet für beide bei 241 EP und vier Einträgen, der lange bei 720 EP und fünf Steinen. Automatische Prüfung. Modellvergleich, Weltfähigkeiten und Balance folgen.

### 20. Dezember 2026 · M6 A · Sonne und Halbmond

`art/heroes/bake.sh Orren Nyra` erzeugt die neuen Originale aus `moon.py` und `footwork.py`. 40 Knochen und 24 Bewegungen für Orren, 38 und 25 für Nyra. Wechselnde Grundangriffe, Kontaktposen, sechs Techniken und drei Weltgesten pro Figur. `./catallaxy train --hero Nyra` oder `--hero Orren`. Hoher Zoom im Hof, `--gallery` für die Nahansicht. Die erste seitliche Aufnahme ließ den Schildwall fast verschwinden. Die fünf Schildflächen sind geneigt, die geschützte Seite hat einen Bodenstreifen, der Durchgang bleibt sichtbar. Keine Kollisionsänderung. Trainingsaufnahme in schräger Aufstellung. Nyra hinterlässt animierte violette Abbilder, der Sprung hat einen hell markierten Ankunftsort. Eigene Töne in `game/Sound.cs`.

`captures/mvp/M06/{Orren,Nyra}.mp4` zeigen beide Signaturen mit Ton bei 60 Bildern/s für 5,25 Sekunden. Spitzen −12,6 und −12,3 dB. `*-gallery.log`, `*-cast-*.png`, `*-4.png`. Der erste Zwischenschritt ist der Trainingsraum. Die neuen Weltaktionen sind noch in Arbeit. Die vollständige Rundumsicht und die Abbruchaufnahmen folgen im gemeinsamen Animationsvergleich.

### 20. Dezember 2026 · M6 A · Weltfähigkeiten

`SafeHaven.cs`, `Creatures.cs`, `Gatherings.cs` und `Camping.cs`. Orrens Zelt bietet eine freiwillige einmalige Rückkehr. Ablehnung, unsicheres, abgelaufenes und ersetztes Lager, erneute Anmeldung, Neustart und der normale Wegstein wurden geprüft. T öffnet jetzt „Gefechte“, damit „Feldlager“ eindeutig Orrens Zelt bezeichnet. Bei Schildrast und beim Schleier ist der Unterschied auf freier Strecke messbar. Die Mooskappe erkennt den stehenden Gast auf 5,1 m, bei angenommenem Schleier auf 2,09 m mit 59 % Gehtempo. Die Schildrast schützt bis zur Bewegung. Schleier und Breitschliff ersetzen sich. Wurzelwichte an drei Nebenwegen tarnen sich, zwei vorher friedliche Patrouillen reagieren auf die Gruppe. Eine aktivierte Ablenkung zieht nur ungebundene normale Tiere und nur auf einem freien Weg ohne andere Reisende. Rückzug nutzt die festen Brücken.

`dotnet run -c Release --project tests -- --shelter` mit 113 Prüfungen in `captures/mvp/M06/lager.log`. Ein Durchlauf fiel aus, weil die beschleunigte Schleife bei noch fehlender zweiter Anmeldung vor dem Empfang 180 Schritte erreichen konnte. Nach der Korrektur drei vollständige Wiederholungen mit je 18 Hilfen à zwei TCP-Clients in `zweierprobe-{1,2,3}.log`. `./catallaxy test` einschließlich des Tests ohne Vorteil bei laufender Sternensuche in `paar1.log`, längere Vergleichswege nach den neuen Patrouillen in `ruhen.log`. Die Nachtwanderung zur Herde und die Gratroute bleiben möglich. Der 20-Sekunden-Film `Feldlager.mp4` zeigt den Besuch mit Zelt, Hinterhalt, Ablenkung und Schildrast. Offline mit Ton über `--country --tent`. Freiwillige wiederholte Nutzung durch Menschen bleibt zu erheben.

### 20.12.2026 · M6 B · Begleiter im Kampf

`sim/Combat/{Retinue,Partners,Fenna,Tamo}.cs` und `tests/{LynxChecks,ForgeChecks}.cs`. Ein angreifbarer Begleiter pro Figur mit wiederverwendeter Kennung und Schadenszuordnung auch im Bestiarium. Der Luchs eröffnet in der Ferne nur auf Befehl eine Jagd. Ohne Ziel folgen beide den Kämpfen ihrer Besitzer. Tamos Schussfeld bleibt gerichtet. Ein Gerät in der Kühlphase erleidet die Hälfte zusätzlich. Die Barrikade prüft beide Seiten, andere Barrikaden und Startplätze. Für die Sprungplatte ist eine eigene Interaktion nötig. Die Weltdaten enthalten jetzt Begleiter, Schussrichtungen und die bisherige Nutzung einer Sprungplatte.

`dotnet run -c Release --project tests -- --retinue` in `captures/mvp/M06/gefaehrten.log`. 126 Fenna- und 100 Tamo-Prüfungen. Getrennte Treffer bei 33 und 51 Schritten, Ausweichen mit normalen Eingaben nach 24 und 42 Schritten, Vertriebenwerden, Unterbrechung, Hitze, Gerät und abgerissene Verbindungen. Beim Abbruch des Sonnenbohrers nimmt das Gerät nach der Warnzeit den gewöhnlichen Beschuss wieder auf. 32 Schaden statt 237. In einem ersten Durchlauf verbrauchte das Gerät auch die Ladung für einen mitlaufenden Spieler. Die Ladung gilt jetzt nur für Spielerfiguren. Die Platte erreicht ihren Zielpunkt im letzten sichtbaren Schritt, reguläres Ausweichen bleibt unverändert. Im Sololauf brach die Teststeuerung zunächst ab, wenn ein Monster zum Luchs wechselte. Sie verfolgt nun auch Angriffe auf Begleiter. `acht.log` dokumentiert die acht Klassen auf den Routen, ohne die späteren Zusatztests. Die beiden neuen Figuren erfordern vor dem nächsten spielbaren Stand noch Modelle, Ton und Weltfähigkeiten.

### 20.12.2026 · M6 B · Werkstatt und Luchs

`art/heroes/{workshop,partners,sculpt,animate}.py`, `game/Play/{Lynx,Watchman,PartnerArt,WorkshopProps,Rigs}.cs` und zusätzliche Klänge in `game/Sound.cs`. Mit `art/heroes/bake.sh Fenna Tamo` erzeugt. Fenna hat 41 Knochen und 25 Clips, Tamo 40 und 24. Die beiden Begleiter haben eigene Gelenke für Gang, Sprung, Rückstoß und Entlüftung. Das linke Waffengelenk bedient den Schraubenschlüssel, ein eigener Kolben reagiert auf dem Schussbild. Originalprojekte unter `art/heroes`, Spielfiguren in `game/models`. Die erste Galerie hatte bei den Begleitern schwarze Flächen. Seit dem Abgleich von Umgebungslicht und Sonne sind Augen, Fell und Messing erkennbar. Der helle Zopf und die kurzen roten Bänder unterscheiden Fenna auf Entfernung besser von Liora. Die Pfeife reserviert den Flankenort jetzt bis zum Ablauf oder einem neuen Befehl, zuvor brach der Luchs von dort sofort wieder auf. Der erste Film zeigte dadurch nur eine kurze zweite Bahn. Verwaiste Beine und Glutpunkte bei anderen Tierarten werden seit der Gegenprobe erst beim passenden Tier angelegt.

`./catallaxy test` mit allen acht Klassen in `captures/mvp/M06/paar2.log`, weitere Solo- und Gruppenläufe in `acht-plus.log`. Mit `--train --hero Fenna` oder Tamo spielen. `--gallery --angles --all --portraits <Ordner>` für acht Richtungen pro Klasse oder `--figure Lynx` beziehungsweise `--figure Turret` für die Begleiter. Sichtprobe in `ansichten`, Übersichten in `acht.jpg`, `acht-richtungen.jpg` und `kumpel.jpg`. `Fenna.mp4` und `Tamo.mp4` sind Offline-Aufnahmen der Übungswiese mit Ton in 1280 × 720, jeweils 315 Bilder bei 60 Hz. Bei der Überprüfung nach dem zweiten Dreh meldete Godot keine verwaisten Knoten mehr. Erster Angriff aus zwei Richtungen und Überhitzung sind sichtbar. Verlangsamte Kontaktanalyse und Prüfung unter Last folgen in M8.

### 20. Dezember 2026 · M6 · Sechs weitere Weltfähigkeiten und gemeinsame Wegprobe

Fenna und Tamo mit allen drei Hilfen in `sim/Play/Trailcraft.cs`, `game/Play/{Watch,TrailSigns,HikingTools,TrailPlay}.cs`. Drei vorherige gelernte PvE-Blätter im Spielstand, zehn Minuten Kessel, Zeit und gewählte Variante überstehen Neuverbindung. Keine Änderung der PvP-Ausbildung oder der Fristen. Protokoll 5. Die Einzeljagd bricht ab, wenn Dritte in die Bahn treten. Erste Paarprobe in `helfer8.log` prüfte die Otter erst nach dem Gegenangriff des Luchses, der das Ziel wechseln lässt. Seitdem prüfen wir explizit den Ankunftsmoment vor dem Gegenangriff sowie in der Regelsuite sieben Möglichkeiten einschließlich Abbruch und Rückkehr. Zwei erfolgreiche Durchläufe in `helfer8-b.log` und `paare24.log`. Mit `./catallaxy hilfe-test` alle 24 Hilfen über je zwei separate lokale TCP-Clients erfolgreich demonstriert. [Nutzen und Nachteile](WELTHILFEN.md) sowie Fragen für die beiden freien menschlichen Jagdrunden ergänzt. Freiwillige Wiederverwendung ist noch offen.

Bei der Filmprobe zeigte sich eine Lücke der Pfeile abseits der Hauptstraße. Sicht über Wasser war noch kein begehbarer Weg. Wegweiser, Rückzug und Fährten folgen jetzt einem begehbaren Pfad mit überprüften Abkürzungen in `sim/Play/Footpath.cs`. Wegweiser von 60 auf bis zu 360 Sekunden verlängert für den Fernweg, endet bei Ankunft. `dotnet run -c Release --project tests -- --paths` mit 148 Strecken, einschließlich Hin- und Rückweg über alle drei regulären Brücken. Den einmaligen Aufbau der Geländekarte erledigt der Client beim Laden. Kein automatischer Lauf.

`captures/mvp/M06/werkzeug.log` kompletter Starttest mit 158 neuen Einzelprüfungen, `wege.log` für die Routen, `dienste.log` für die längeren Läufe. Der Kessel spart am Geröllhang 467 Schritte und auf Gras keinen. Für den Film `--country --beetle` mit Godot Movie Maker. `Spuren.mp4` ist 38,33 Sekunden lang, 1280 × 720 bei 60 Bildern pro Sekunde, inklusive Ton. Besuch der Werkstatt, Spähflug, Übung mit echtem Ausweichmanöver, Lockruf und erfolgreicher Jagd. Die inszenierte Szene ist von den Protokollclients getrennt. Ausstehend sind der systematische Balancevergleich und die Prüfungen im Gedränge.

### 20. Dezember 2026 · M6 · Vorlagen und Knoten

Mit `./catallaxy train --hero Liora --preset 2` ist die Pfadfinderin direkt spielbar. [Alle 24 Vorlagen](BUILDS.md) mit Einsatz und Gegenmittel. `sim/Combat/TalentBook.cs` und `game/Play/Book.cs` zeigen je Knoten den tatsächlichen Unterschied zu seinem Vorgänger. Bei der ersten Sichtprobe schrumpften die längsten Bezeichnungen zu stark. Die Schaltflächen tragen jetzt eigene Fähigkeitssymbole, Pfadlinien und zwei Textzeilen. Neue Sichtprobe mit `--train --books --trace <Ordner>` in `captures/mvp/M06/buch`. `./catallaxy test` mit dem neuen Talentbuch in `buch/start.log`.

`dotnet run -c Release --project tests -- --talents` prüft die gespeicherten Zustände, alle 216 Stufentripel von 0 bis 5 je Klasse gegen das Budget, Entwicklung 1 bis 8, drei Vorlagen, eigenen Entwurf und eine konkrete Wirkung direkt unter und ab jeder der 96 Schwellen. Separate Versuche für Kael, Iven, Liora und Sera in `tests/Talents*.cs`. Für die letzten vier Klassen zusätzlich die angrenzenden Stufen aus den vollständigen Durchläufen der jeweiligen Klassenprüfungen gemessen. 96 von 96, 3346 Zusicherungen in `captures/mvp/M06/knoten.log`. Das belegt die Schaltwirkung, die Balanceprüfung folgt separat.

### 20.12.2026 · M6C, erster Vergleich

`sim/Play/Rival*.cs` arbeitet mit den sichtbaren Beobachtungen eines Spielers bei 20 Hz, einer Reaktionszeit von 9–18 Schritten, Bewegungen aus früheren Blicken und zwei Spielweisen. Die Taktik für die bisherigen Regieaufnahmen bleibt separat. `sim/Play/DuelTape.cs`, `tests/Balance/`, `--rivals` mit 1615 Prüfungen und `dotnet run -c Release --project tests -- --balance <Ordner> 0 50 ref`. Kontrollpunkte alle 30 Schritte und am Ende. Aufgezeichnete Eingaben ohne Bot mit `--balance watch <Datei.json.gz>` erneut abspielen. Die alte Schadensmeldung gab bei spätem Einschlag den bereits neu begonnenen Zauber an. Projektile und Flächen behalten jetzt ihre Herkunft. 56 Bänder der Ausgangsmessung damit unverändert bis zum letzten Kontrollpunkt erneut abgespielt und als Text erhalten.

`captures/mvp/M06/balance/00-ausgang/` ist die unveränderte Vergleichsreihe der Kampfwerte und ersten Botversion, Serie 0. 25.200 Referenzduelle, zusätzliche Spiegel und freie Paare. Iven gegen Liora 870 zu 30. Sera gegen Tamo 818 zu 82. In der Brückenwacht über alle 35 Aufteilungen mit sechs Durchgängen und Seitenwechsel gewinnt Lioras Team 22,1 %, Ivens 65 %. Diese Befunde sind offen. Keine Freigabe. Serie 1 und 2 für spätere Gegenproben freigehalten.

### 20.12.2026 · M6C, Vergleichsreihen und Widerspiel

[Versuchsplan und Änderungsgründe](BALANCE.md). `sim/Combat/Contest.cs` und die klassenbezogenen Treffer, `sim/Play/War.cs`, `game/Play/Battleground.cs`. Die spielbaren Ersatzleute benutzen jetzt dieselbe visuell verzögerte Steuerung wie die Messreihe. Die Taktik der früheren Vorführungen bleibt separat. Die Gruppenskalierung steht beim Beitritt. Gemessen wurden zusätzlich alle Klassen gegen sich selbst, die 15 freien Paare je Pfad, gezielte starke und schwache Kombinationen, Vierergruppen mit und ohne eine einzelne auffällige Auswahl, vier gleiche Klassen gegen alle übrigen Aufstellungen, Druck und Abwarten. Bei `13-front` in 1.680 gemischten Brückenspielen 47,4 bis 52,6 %, gleichzeitig zu viele Zeitabläufe im Tamo-Spiegel. Nur die aktive Flankentaktik von `15-winkel` übernommen. Test in `15-ohne`. Bis hierhin nur Serie 0.

`--competition` und `--bridge` prüfen beide Richtungen des Doppelsprungs, Kontrolle, Reisevorteile, Jagdeffekte, Eliten und Bosse sowie V in der Wiedergabe. Gegenprobe mit Reiseeffekten über 9.319 Schritte auf der Brücke und 537 Schritte im Duell identisch. `tests/balance_report.py` liest die Rohdaten und prüft Seitenwechsel, Vollständigkeit und Budgets. Freigabewerte noch offen.

### 20.12.2026 · M6C, erste unabhängige Reihen

`./catallaxy balance <neuer Ordner> 1`. Messplan und [Auswertung](BALANCE.md), Eingabebänder und 4v4-Rohdaten in `captures/mvp/M06/balance/abnahme`. Zahlen mit Streuung in `Bericht.md` und `zweite/Bericht.md`. Kael gegen Nyra 65,9 % und 64,2 %. Erster Befund im Replay mit beiden Ausgängen geprüft, besonders Kaels erster Pfad bleibt ein Augenmerk. 1.680 gemischte 4v4 mit allen Klassen im Zielbereich. Einzelne freie Kombinationen werden weiter geprüft. Erste unabhängige Serien 1 und 101 damit verbraucht.

`./catallaxy replay` öffnet das geprüfte Eingabeband in Godot über `game/Play/WatchDuel.cs`. Aufnahmen mit Spielton in `captures/mvp/M06/Parade.mp4` und `Sicheln.mp4`. Letzte Zustände 677 Schritte, 222 LP für Kael bzw. 755 Schritte, 276 LP für Nyra. Die kleine Duellarena hat noch sehr glatte Türme und gerade Seitenwände. Für M8 vormerken.

### 20.12.2026 · M6 C · Freie Teams und Wiederholungen

25.200 Brückenspiele mit der gleichen Siebenergruppe über alle 45 Entscheidungen. In der Gegenreihe 31 trifft die erste Wahl jeder Klasse auf die erste Wahl der anderen. Nyra 315 gewinnt dort 64,6 %. Bei zwei starken Optionen für alle 61,3 %, bei zufälliger Auswahl der übrigen 68,9 %. [Vergleich](../../captures/mvp/M06/balance/17-auswahl/Bericht.md) und [Gegenprobe](../../captures/mvp/M06/balance/18-antwort/Bericht.md).

Zwei Eingabebänder der acht Beteiligten in `18-antwort/band` mit Tests über `--balance record` und `--balance play`. Im Neumond mit Sabotageabschluss sinkt die Wucht bei mindestens zwei ungeschützten Spielerzielen auf 64 %. Das erste Band weicht in Schritt 207, das zweite in Schritt 225 ab. Einzelziele und die Störwirkung bleiben erhalten. Gruppenwerte von Liora, Sera, Orren und Nyra im Folgeschritt angepasst. In `20-aufgebot` 3.360 gemischte Proben bei 48,0 bis 52,6 % pro Klasse. Neue Kontrollserie in einer separaten Kopie. Tasten der Duellwiedergabe mit Godot geprüft. Auch nach Sprung zum Ende erscheinen Ergebnis und Endbild. `captures/mvp/M06/band.log`.

### 20.12.2026 · M7 A · Abnahme festgelegt

Ein Team muss über jeden Zugang einzeln an die Glocke gelangen können. Verteidiger müssen Winden zurückdrehen und Türme zurückerobern können. Eigene Bewegung, Ausfall, Kontrolle, Trennung oder Verlust des letzten Turms brechen einen Glockenversuch ab. Chronik, nächste Verteidigung und Rückkehr in die Welt nur einmal schreiben. Erste Abnahme mit festen Eingaben, danach frei spielende Bots und reale Protokollclients.

### 20.12.2026 · M6 C · Klassengegenprobe abgeschlossen

Ergebnisse, Unsicherheit und Schwachstellen in [BALANCE.md](BALANCE.md). `./catallaxy balance <neuer Ordner> 4`, `captures/mvp/M06/balance/ausgleich` und `23-abschluss`. Eine zweite Anpassung verteilt die Wucht von Tamos Dampfstoß und Explosion auf mehrere Ziele. Das Eingabeband in `22-dampf/band/267-nach.log` weicht in Schritt 617 von zweimal 44 auf zweimal 27 LP ab. Gemischte Brückenprobe mit allen acht bei 47,1 bis 53,9 %. Der Vergleich mit zufälligen Builds fällt für einzelne Kombinationen weit günstiger aus als mit vorbereiteten Gegnern. Die Gegenproben und der Testbogen nennen diese Fälle.

Kael gegen Nyra bleibt über der Prüfgrenze in 4 und 104. Bei 90.000 zusätzlichen Duellen 63,9 %, im anderen Grenzfall Fenna gegen Tamo 63,7 %. Die Fälle sind untersucht, die Stärke einzelner Vorlagen bleibt ein Prüfschwerpunkt für die menschlichen Duelle. Nach der präziseren Landekontrolle von M7 erneut mit denselben Startwerten geprüft. `captures/mvp/M07/vergleich` enthält auch 168 wiederholte Eingabebänder. Serien 2 und 102 für M9 bleiben unbenutzt. Die Abnahme betrifft die technische Spielprobe.

### 20.12.2026 · M7 A · Zugang, Türme, Seil und Gildenwechsel

`dotnet run -c Release --project tests -- --siege`. 304 Prüfungen in `tests/SiegeRules.cs` und `BannerChecks.cs`, Protokoll `captures/mvp/M07/regeln.log`. Beide Zugänge einzeln, unterbrochene Kanäle, Truppchat, Rückeroberung, exakte 480 Schritte am Seil, Wellen, Rückkehr, bestehende Gilden, doppelte Schreibversuche und Neustart. Zeitablauf bei 72.000 Schritten. Diese Prüfungen setzen gezielt Positionen und starten die Simulation aus der Datenbank erneut. Die eigenständige Prozessprobe folgt.

Freie Runden mit `--siege-run 83 16 0 0` verwenden dieselben Befehle wie echte Eingaben und einen Weggraphen auf Basis der Spielfläche. `captures/mvp/M07/versuch` enthält den ersten Fehler von Nyras Schattentausch am Turm bei Schritt 1.784 und Startwert 85. Die Gültigkeit des Zielpunkts wird jetzt zusätzlich zur Toleranz des Wegs geprüft. Nachher keine ungültige Platzierung in denselben 36 Runden. In `02-platz` gewinnt der Angriff alle 36. Nach Rückzug und Schutz des Glockenseils in `03-signal` noch 28, mit geduldigeren Angreifern in `04-seil` wieder 33. Noch keine Leistungs- oder Spielabnahme von M7.

### 20.12.2026 · M7 B · Aufstellungen und erste Sichtprobe

`captures/mvp/M07/versuch` führt die Varianten bis 09 weiter. Aus dem Rückraum laufen Angreifer ohne Turm jetzt von vor der Mauer an. 05 und 06 zeigten Botstau vor den geöffneten Seitentoren. Die letzte Wegmarke wird seit 07 auch auf dem letzten halben Meter angesteuert. Im 16v16 gewann der Angriff in 07 noch 27/36. Die Winden dauern dort jetzt 6 statt 4 Sekunden, der Wagen braucht je nach Überzahl 48–96 statt 16–32 Sekunden. Mit zwei zusätzlichen Verteidigern der Glocke nach Turmverlust noch 12/36 in 08, mit einem in 09 nun 17/36. In der 4v4-Übung bleiben die kurzen Wegezeiten. Die Verteidigung behält am Seil eine dritte Figur, solange der Angriff einen Turm hält.

`python3 tests/siege_report.py captures/mvp/M07/serie` prüft die Paare und schreibt [den Bericht](../../captures/mvp/M07/serie/Bericht.md). Bei 12 neuen Startwerten 47/72 Glockensiege im 16v16, 44/72 in der Übung. Drei weitere Startwerte über neun Eröffnungen 32/54 und 42/54. Keine auffällige Wegprobe, mögliche Begünstigung des Angriffs bleibt zu beobachten. Keine Aussage über Menschen. `--siege` jetzt 309 Prüfungen einschließlich anonymer Banner, Folgetermin und Nyras Landepunkt von Startwert 85.

`./catallaxy siege` oder Grauwacht im Startbildschirm. Zwei Fenster mit `--siege-test --paired --duration 1050`, 30 Ersatzspieler. `captures/mvp/M07/sichtprobe` zeigt den Anlauf beider Seiten, noch keine abgeschlossene Runde. Die ersten Bilder zeigen zu viele Namensschilder und Effekte beim Gedränge vor der Brücke.

### 20.12.2026 · M7 C · Die Glocke von Grauwacht

`./catallaxy sturm` spielt Startwert 157 mit Seitentausch und Brücke gegen geteilte Verteidigung. `captures/mvp/M07/Sturmtor.mp4` zeigt alle 5.296 Kampfschritte bis zum dritten Griff ans Seil, 90 Sekunden inklusive Abschluss. 1280 × 720, offline mit Ton. Identische Kennzahlen wie in der freien Serie. Bildvergleich in `captures/mvp/M07/vergleich/Bruecke` bei denselben sechs Zeitpunkten. In der Menge bekommen die eigene Figur, das Ziel und das Seil Vorrang. Siegfarben, Zinnen, Winden, Tore, Türme, Brückenwagen und Glocke folgen dem Weltstand. Im dichtesten Gedränge überlagern sich noch zu viele Effekte. M8 muss das weiter reduzieren.

`./catallaxy load … 99 --rejoin` erzeugt 32 echte TCP-Verbindungen und getrennte Testprofile. Netzprobe 1 in `captures/mvp/M07/netz/probe1` traf die Positions-, Ziel- und HP-Prüfung, verfehlte die Zeit mit 32 Verbindungen um 79 Schritte. Der Wiederbeitritt hat funktioniert. Die Dauer zählt jetzt nur verbundene Teilnehmer und enthält zwei zusätzliche Sekunden. Fünf Ausreißer bis zu 128 ms bei der viersekündlichen Sicherung. Wenn alle online befindlichen Spieler in einer nicht fortsetzbaren Runde sind und keine Wolkenreise läuft, wird der unveränderte Abenteuerstand zwischen Ereignissen jetzt nicht erneut geschrieben. Die Anmeldung, Unterbrechung und das Ergebnis schreiben weiterhin synchron. `--siege` hat 311 erfolgreiche Prüfungen.

### 20.12.2026 · M7 D · Neustart vor und nach der Glocke

`dotnet run -c Release --project tests -- --siege-recovery` beendet zwei echte Unterprozesse hart vor bzw. nach dem SQLite-Commit der Runde 97. Mit 32 Figuren in Schritt 9734. Erster Fall einmal abgebrochen, zweiter einmal gewertet, dreifach neu geöffnet, Sicherung und erneuter Start mit vertauschten Seiten. 38 Prüfungen in `captures/mvp/M07/neustart.log`. Die kurze Netzprobe 2 inklusive Beitritt auf demselben Platz hat bestanden. In der ersten Fensterpartie sind bei Fennas winzigen Effekt-Dreiecken Fehler der Polygonzerlegung aufgetreten. `RuneVfx.Triangle` zeichnet die drei fertigen Eckpunkte jetzt als Primitiv. Gegenproben bei drei Auflösungen in `captures/mvp/M07/splitter`. Noch offen sind die vollständigen Partien und der lange Netzlauf.

### 20.12.2026 · M8 A · Aufbau der Gasse

`sim/Play/Breach.cs` stellt 32 Figuren auf der geschlossenen Westbrücke auf, Positionen, Teilverletzung und Kaels Momentum vorgegeben. Echte Kampfaktionen für alle Beteiligten, keine vorgegebenen Treffer. `dotnet run -c Release --project tests -- --breach` und `./catallaxy gasse`. Die ersten Bilder in `captures/mvp/M08/gasse/entwurf` zeigen acht verschiedene R gleichzeitig im Bild von Schritt 224 bis 231. Orren blockt bei 252, Liora schießt bei 257 und trifft bei 266. Ihre Schneise ist länger als der Schussweg vor dem Tor. Die Warnflächen verdecken Figuren, die Steine verschwinden zu abrupt. Der Versuch mit Mausklick ist für eine spätere menschliche Gegenprobe gedacht.

### 20.12.2026 · M7 E · Zwei volle Partien über TCP

`captures/mvp/M07/grau1` und `grau2`. Je ein eigener Server mit 30 Bots, zwei tatsächliche Godot-Prozesse auf demselben Rechner, Eingaben automatisiert. Pro Fenster 960 × 540. `Tor.mp4` pro Verzeichnis enthält mehrere unbeschleunigte Ausschnitte der gemeinsamen Bildschirmaufnahme ohne Ton. Originaldauer und Prüfsumme der kompletten Aufnahme in `quelle.txt`. Zwei getrennte Spielstände, daher beide Male Runde 7. Keine Spieldatenbank in den Nachweisen.

1. Brücke, Startwert 85, Rammbock bei Schritt 3040. 63 Turmwechsel, 32 Versuche am Seil, alle unterbrochen. Der Dreiecksfehler von M7 D tritt in diesem ersten Lauf dreimal auf. Verteidigung nach 72.000 Schritten, Weltende bei 73.893.
2. Winden, Startwert 157, beide offen bei 628. 61 Turmwechsel und 25 Versuche, 24 unterbrochen. Der letzte war bei Zeitablauf noch im Gang. Wieder Verteidigung nach 72.000 Schritten, Weltende bei 73.898, diesmal keine Grafikfehler. Beide Läufe mit untereinander identischen Ergebnissen in den jeweiligen Clients. In `rueckkehr` jeweils zwei erneute Anmeldungen am neu gestarteten Server mit demselben gesicherten Stand. Dorf, Banner, einmalige Chronik, alle Plätze, Bericht und Folgeverteidigung der Wolkenschilde stimmen.

### 20.12.2026 · M8 B · Echte Trefferflächen in der Welt

`sim/Combat/Reach.cs`, `game/Play/Etching.cs`, `etching.gdshader`. Iven, Liora, Fenna und Nyra haben Bodenmarkierungen, die Figuren von vorn sichtbar lassen. Sera, Orren und Tamo markieren Heilung und Schussfelder. Rote durchgezogene Kanten mit Zacken für Feinde, gebrochene für Verbündete. Der Pfeil prüft vom ersten bis zum letzten Schritt die Sichtlinie der echten Schussregel. Steine senken sich vor dem Einschlag, die Funken am Tor kommen erst danach. Acht Auftaktklänge, persönliche Kanäle, entfernte Fähigkeiten einschließlich laufender Geräusche treten bei Gefahr zurück.

`dotnet run -c Release --project tests -- --breach` hat 708 Prüfungen bestanden. `python3 tests/passage.py captures/mvp/M08/gasse` prüft die drei offline gerenderten Filme. Alle 480 öffentlichen Zustände einschließlich Ereignissen stimmen mit dem ersten Versuch und der Simulation überein. 13 Standbilder von Voll und Stumm sind paarweise bytegleich. Die stumme Tonspur enthält nur Nullen. Zwei automatisierte Linksklicks über X11 treffen Lücke beziehungsweise Warnfeld. Zeiten in `maus` sind von der Steuerung des Tests abhängig und keine Personenmessung. Alle acht Fertigkeiten haben einen eigenen Auftakt, Tonaufruf und Ereignis im selben Simulationsschritt. Hardwarelatenz und menschliche Lesbarkeit offen. Erstes echtes Bildprofil mit 4× MSAA auf dem virtuellen Bildschirm ist deutlich zu langsam.

### 20.12.2026 · M7 F · Alte Eingaben am Kartenwechsel

`captures/mvp/M07/netz/serie1`, 30,27 aktive Minuten, 32 Verbindungen, beide Siegwege, reiner Weltschritt p95 0,151 ms. Der erste Versuch scheiterte am Ankunftstest. Trotz übereinstimmender Pakete bewegten sich bei der ersten Rückkehr 19 von 32 Figuren nach Ende der Schlacht bis zu 3,429 m weiter. Bei der zweiten waren es fünf. `python3 tests/arrivals.py captures/mvp/M07/netz/serie1` prüft die Rohdaten über 21 Stände je Rückkehr.

`sim/Network/{Packets,Loopback,Playback}.cs` binden die Eingaben nun an die Runde. Welt und Vorhersage verwerfen inzwischen überholte Bewegungen und Aktionen, auch die Wiederholung der letzten Bewegung. Protokoll 7, Zustandsformat weiter 6. Vor dem gemeinsamen Spiel beide Prozesse aktualisieren. `dotnet run -c Release --project tests -- --transfer` hat mit echter Verbindung zwölfmal die verspätete Aktion, Neuanmeldung und einen neuen Schritt am richtigen Ort geprüft. `./catallaxy network` bestanden. Vorher und nachher in `netz/wechsel`. Zweiter vollständiger Lauf noch offen.

### 20.12.2026 · M8 C · Messaufbau

`game/project.godot`, `game/Catallaxy.csproj`, `game/Play/{FrameMeter,Playfield,Book,Preferences,SiegeShow}.cs`. Optimierter C#-Build, Vulkan Mobile mit OpenGL-Rückfall, abschaltbare Kantenglättung, 2× MSAA als Mitte und 4× als hohe Stufe. Die vier Wegegraphen entstehen wie auf dem Server vor der Schlacht. Der erste Versuch bei 1080p unter Xvfb ohne DRI3 war auf dem Ausgabepfad langsam. Temporärer, privater Sway-Bildschirm mit Xwayland, DRI3 und Intel-Grafik für die Ausgabe. Die eigentliche 3D-Szene läuft auf einer NVIDIA GeForce RTX 4070 Laptop GPU. Keine Installation für den Desktop nötig.

`captures/mvp/M08/messung` hält die Rohdaten vor der Optimierung der Landschaft. In `synchron` sind Tor und Hof auf etwa 60 Bilder/s begrenzt. Ohne VSync in `offen` ergeben sich nach zwei Sekunden Anlauf rund 109 und 120 Bilder/s. Die Simulation läuft mit 60 Schritten/s weiter. Am Bach wiederholbare Spitzen an Zellgrenzen mit über 12 MB Zuweisungen. Messverfahren und endgültige Wiederholungen folgen. Kein Nachweis der Ausgabe am physischen Bildschirm.

### 20.12.2026 · M8 D · Übergang vom Mühlrad zur Lichtung

`game/Geometry.cs` und `game/Play/Landscape.cs` halten Gras- und Steindaten zwischen Zellen vor, übergeben der Engine direkt den benutzten Teil des Puffers und laden bei normalen Schritten den äußeren Ring verteilt. Ein zusätzliches Feld bleibt gegen Pendeln erhalten. Beim Sprung an einen entfernten Ort wird der neue Ausschnitt sofort aufgebaut. In `--country --horizon --trace ORDNER --length 1330` sind 16 Standbilder bei größtem Abstand an vier Grenzen vor und nach dem Umbau bytegenau gleich. Einzelbilder und beide Prüfsummenreihen in `captures/mvp/M08/messung/weite`.

`tests/frames.py` misst den Bereich nach dem Laden samt erster zwei Sekunden und zusätzlich die laufende Szene ohne diese Anlaufphase. In `messung/offen/Ufer.csv` und `messung/verteilt/Ufer.csv` sinken die verwalteten Speicherzuweisungen zwischen erstem und letztem Bild von 82,21 auf 37,27 MB. Maxima des Schritts in den sieben Ticks ab 481, 719 und 1052 von 19,77 / 17,09 / 20,65 auf 4,60 / 5,00 / 3,32 ms. Die beiden Versuche hatten unterschiedliche Bildbegrenzungen. Sie dienen nur der Engpasssuche. `./catallaxy messen NEUER_ORDNER --fps 120` für drei vollständige Durchläufe. Bei `ohne-dri3` galt noch 4× MSAA.

### 20.12.2026 · M8 E · Anhalten, Gegenzauber und Vergleich

`captures/mvp/M08/messung/reihe1/Bericht.md` zeigt alle 18 Läufe mit `./catallaxy messen ORDNER --fps 120 --gpu 2 --driver x11`. Ufer 119,02 bis 119,99 FPS im Mittel. Die fünf Belagerungsszenen erreichen im 1%-Low 50,33 bis 56,52 FPS. Die Messung gilt vor den neuen Animationen. Die fertige Fassung wird erneut geprüft.

`art/heroes/{encounters,animate,gestures,kael_extra}.py`, `art/kael/bake.py`, neue acht .blend und .glb. Eigene Technik- und Weltgesten, zweiter Grundangriff, Abbremsen je Bein, Treffer, Zauberabbruch und neue Schrittfolge für das Spiel. Die alte Duell-GLB bleibt unangetastet. 60 Schlüssel/s beim Laufen. `game/Play/{MotionProof,Rigs,Blade}.cs` und `./catallaxy test`. 14.967 abgetastete Posen, inklusive beider Fußkontakte. Kael bei 2,32 m pro 24 Schritte vorher bis zu 11,15 mm Verschiebung pro Stützschritt, jetzt unter 0,01 mm. Bei tatsächlichem Klassentempo und wechselnder Geschwindigkeit blieb das Maximum über alle acht unter 2 mm. Keine Aussage über beliebige Richtungswechsel. Siehe `schritt-alt.log`, `schritt-neu.log`, `schritt-wechsel.log`. Frühe Sichtprobe in `klinge`. Die drei Schwertsegmente rasten am Kontakt ein. Die Lichtmarke liegt direkt an der Bruchstelle.

`./catallaxy zauber Fenna` im Übungshof. Tab für den anderen Pfeilzeitpunkt, L für die Deckung durch den Luchs, Pfeiltasten für Klassen und Tempo, Leertaste für Pause, Punkt für einen Schritt, R für Neubeginn, Enter für das Zielen mit der Bogenschützin. In `sim/Play/Signature.cs` laufen alle Beteiligten über die Kampfregeln. Vorbereitet sind Aufstellung, Momentum und Verwundung. `dotnet run -c Release --project tests -- --signature` ergab zunächst einen Treffer auf den Luchs. In der Variante mit Jagdpfeife vor der gemeinsamen Jagd trifft die Nadel Fenna. Jetzt beide Fälle geprüft. `nadel-alt.log` und `nadel.log`. Sera heilt bei rechtzeitiger Nadel nur einmal. `bash tests/needles.sh LEERER_ORDNER` prüft alle acht Klassen mit zwei Laufprofilen, beiden Tastenmodellen und Bildschirmklick in der Übung. 48/48 in `tasten`, intern erzeugte Godot-Ereignisse. Reaktionszeiten von Menschen bleiben offen. Film- und Hörprüfung läuft.

### 20. Dezember · M8 E2 · Ton gegen Kontakt

`tests/takes.py` und `tests/zauber.py`, Bericht und 16 Filme unter `captures/mvp/M08/zauber`. Mit `python3 tests/zauber.py captures/mvp/M08/zauber --report` die MP4-Spuren und Messwerte erneut prüfen, mit `python3 tests/zauber.py LEERER_ORDNER` neu aufnehmen. 34 ungeschnittene Szenen aus Godot mit 459 Bildern je Durchgang, 1920 × 1080, Spielkamera und Nahaufnahme mit derselben Ereignisfolge, Offline-Rendering. Abgleich der Grundangriffe, Schüsse, Zauber und Unterbrechungen mit den Posen und der tatsächlichen Audiospur. Alle 722 unterscheidbaren Ansätze innerhalb eines Bildes. Maximaler Abstand 0,8675 Bilder. Kontaktfolgen für alle acht in beiden Kameras gesichtet. Für Klang am Gerät und menschliches Erkennen steht der Versuch noch aus.

### 20.12.2026 · M7 G · Erobern, zweimal halten und heimkehren

`./catallaxy load LEERER_ORDNER 1800` mit Protokoll 7. Die angefangene Schlacht wird bis zum Ende gespielt. `captures/mvp/M07/netz/serie2/Bericht.md`, zugehörige Rohmessungen und `heimweg.log`. Drei Runden ergeben 48,00 Minuten mit durchgehend allen 32 Verbindungen. 60,00 Weltschritte und 20,00 Zustände pro Sekunde. Nach 28.788 Schritten erstmals Sieger über die Winden, dann zweimal Verteidigung über 72.000 Schritte über beide Zugänge. 115.024 Vergleiche bei zwei Beobachtern ohne Abweichung. Korrektur bei Rückkehr nach 50,94 bis 79,36 ms. Im Vergleich zum Fehler von Serie 1 an allen drei Rückkehrpunkten 0 von 32 mit Bewegung in den 21 Ständen über die nächste Sekunde, geprüft mit `python3 tests/arrivals.py captures/mvp/M07/netz/serie2 --still`. Keine wachsende Schlange. Reiner Weltschritt einschließlich Speicherung p95 0,109 ms, Maximum 2,971 ms. Der vollständige Host mit Protokoll lag einmal über 16,67 ms bei 39,133 ms.

`./catallaxy load LEERER_ORDNER 99 --rejoin` in `netz/probe3`. Teilnehmer 21 kehrt in Runde 97 mit Figur 43 auf Platz 6 zurück. 4.369 Zustandsvergleiche ohne Abweichung. Beide Läufe über lokales TCP mit 50 ± 10 ms künstlicher Verzögerung je Richtung und 1 % simuliertem Ausfall auf Nachrichtenebene. Technischer Nachweis auf diesem Laptop. 32 Personen, andere Computer und reale Netze sind offen.

### 20.12.2026 · M8 F · Am Mühlrad

`./catallaxy chor` öffnet die spielbare Probe im Arbeitsspeicher. In dieser Probe K für Rast, 1–3 für Melodie, Gegenstimme und Bass, M für lokale Stille, X für Ausstieg, Esc für das Ende. Die drei Mitwirkenden sind skriptgesteuert und als Bots markiert. Im Dorf bietet Sera über C den Abendchor an. V öffnet die Annahme mit freier Wahl. `./catallaxy chor --film --mill-view` für die gespielte Szene aus der Nähe. `captures/mvp/M08/Abendrot.mp4` zeigt die normale Kamera mit drei Stimmen, Austritt und lokaler Stummschaltung, 1280 × 720 als Offline-Render.

In `game/Play/{Village,Lanterns,Landscape,Choir,ChoirPractice}.cs`, `steam.gdshader`, `ground.gdshader` und `Grove.cs` schräger Radlauf, Schatten der Schaufeln über der Haustür durch die Uferlampe, Tropfen und Abendlicht. Erster Sonnenstand zeichnete den Schatten fast nur auf den Blumenkasten. Die Laternen starten unterhalb des Rades zum Einsatz jeder Stimme und laufen gemeinsam unter der Brücke durch. Bergbahn und Lichteffekte lagen im Nahbild über der Leiste. `Compass`, `Overlay` und `ExplorationHUD` korrigiert.

`art/heroes/canon.py`, Exportskripte, alle acht Arbeitsdateien und Modelle, `Playfield`, `Rigs`, `MotionProof`. Im Takt bewegte Figuren statt eingefrorener Sitzhaltung beim Gesang. Ein Takt dauert 160 Schritte. Die größte gemessene Fußbewegung war 0,38 mm, die Abweichung der linken Hand einen Takt später unter 0,01 mm. Raum, Tasteneingaben (`./catallaxy chor --choir-test`), X11-Mausprobe auf alle drei Stimmen, Rasten, Ton, Aufhören und Schließen unter `muehle`. `python3 tests/abendlied.py` mit der fertigen MP4-Spur besteht 40 Vergleiche. Bei stummem Chor bleiben Fluss und Rad hörbar. Der neue Aufnahmebefehl `python3 tests/zauber.py ORDNER Orren` bestand separat nochmals mit 62 von 62 Toneinsätzen.

### 20.12.2026 · M8 F2 · Vier am Fluss

`tests/vier.sh --choir --rendering-method mobile --rendering-driver vulkan --disable-vsync` zweimal mit getrennten lokalen Profilen, eigenem Server und vier laufenden Spielfenstern. In `game/Play/{BanksCheck,Expedition,Lanterns}.cs`, `tests/{FoundryChecks,Program}.cs` und dem Vierertest sind Positionen und Freischaltungen vorbereitet. Die Aktionen kommen aus den Clients mit künstlicher Verzögerung von 50 ± 10 ms je Richtung und 1 % Ausfallprofil.

`captures/mvp/M08/ufer` enthält den stummen Fenstermitschnitt Ufer.mp4 und Protokolle. In Lauf 1 meldeten alle vier Fenster Einsätze bei 640, 800 und 960, in der Wiederholung bei 640, 640 und 960. Die drei Stimmen blieben sichtbar, Lioras lokale Stummschaltung änderte den Tonzustand der anderen drei Fenster nicht. Austritte und Ende überall erkannt. Alle Eingaben in dieser Probe waren geskriptet. Tonprüfung der Aufnahme mit Audio separat unter M8 F.

### 20.12.2026 · M8 G1 · Kettensteg und Geleit

`./catallaxy steg` startet eine private Liora mit zwei Bots und dem gewöhnlichen Weltmenü im Arbeitsspeicher. V, Kaels Geleit anzeigen und annehmen. Nach Osten zu Kael laufen, bei den Eisenringen erneut V und den Steg nehmen oder nördlich weitergehen. Sera nimmt die feste Brücke. Die Übung endet über Esc und Beenden. `--march` spielt die Tasten und Dialogentscheidungen automatisch, `--march --foot` lehnt den Hinweg ab. Der Film benutzt die echten Menütasten im Code und vorbereitete Figuren. Der Weltserver und fremde Profile werden für diese Übung nicht geöffnet.

`sim/Play/{Realm,Services}.cs`, `sim/Network/Packets.cs`, `tests/BridgePath.cs` und das Reise- und Namensmenü. Die Rückfahrt zeigte zuvor das falsche Ufer. Beide Wege verwenden jetzt die gleiche Berechnung. Ein Schritt verwirft wie bisher die Vorschau. Die alte Gerade führte bis zu 3,066 m an den Bohlen vorbei. Landstück und Mittellinie nun in 87 Schritten mit passender Blickrichtung. Das optionale Feld Bridge überlebt das Ende der Freigabe auf einem fremden Client bis zur Ankunft. Die Meldung „Gebunden“ entfällt während der Reise. Neue optionale Angaben für den Geleitgeber. Keine neue Startbedingung, Gebühr oder Wegsperre. `dotnet run -c Release --project tests -- --map` prüft sechs Richtungen, späte Annahme mit Ablauf während der Reise, Rückzieher und Fremdansicht per kodiertem Paket. Gleiche Ersparnis 1,60 / 6,13 / 2,08 s. Alle Testfälle der Simulation erneut gelaufen.

`game/Play/{Lashings,Chasm,Highlands,Landscape,Village,Flight,Expedition,RidgeCrossing,Survey,Waymarks,Overlay,ExplorationHUD,Song,Outlands,Playfield}.cs`, beide Geländeshader, Sound und Cue. Große Eisenösen, bewegliche Einzelbohlen, seitliche Ketten, Geröll unter den Laufwegen abgetragen, Bach und Wegweiser. Beim ersten Blick ins Tal ragte eine gerade Wand aus dem Wasser. An der Kante nach beiden Filmen den Zulauf in einen überhängenden Felsbogen gelegt und die Fließrichtung gedreht. Aktuelle Bilder `weit`, alte Fehler `frueh`. `--country --sights --gorges --hero Liora --horizon --trace ORDNER`.

Unter `captures/mvp/M08/steg` beide 16,95-s-Offline-Filme mit Klang, normale Kamera. `Schieferbruch.mp4` und `ZuFuss.mp4` mit reduzierten Effekten im zweiten Lauf. `python3 tests/steg.py captures/mvp/M08/steg TONORDNER` mit aus Godot exportierten `--gallery --wave-dir`-Referenzen prüft 12 identische Stände vor der Abzweigung und zwei korrekte Rückfahrten. Einrasten nach 356,56 statt 357 Bildern in beiden Mischungen. Die Filme sind kein Hardwarebildratentest.

### 20.12.2026 · M8 G2 · Höhenweg und Tal

`sim/Play/{Switchbacks,Terrain}.cs`, `tests/{PassChecks,Program}.cs`. Drei echte Spitzkehren zwischen x 637 und 777 führen zusammenhängend oberhalb der alten Bahn entlang. Die langsame Talstraße ist weiter begehbar. `dotnet run -c Release --project tests -- --pass` prüft Start und Ende, 2,10 m freien Korridor und die wirkliche Bewegung. Höhenweg 183,53 m, Straße 151,55 m. Mit Liora bei leerer Tierwelt 209 bzw. 208 Schritte kürzer, da der Weg das bestehende Geröll umgeht. In der belebten Provinz alle acht Klassen in beide Richtungen mit 16 Durchläufen ohne Feindkontakt. Keine Ausnahme für Bots und kein zusätzlicher Geschwindigkeitsbonus.

`game/Play/{Highlands,Panorama,Flight,Landslide,RidgeInk,Survey,Waymarks,Charts,ProvincialMap,Landscape}.cs` und Bodenmaterial. Geländezeichnung und Bewuchs nutzen dasselbe Abstandsbild, die Karte dieselben Kurvenpunkte wie die Wegprobe. Dicke Steinreihen lichteten sich nach dem ersten Bildvergleich. Gebrochene Schwellen, Schieferfächer, rote Wimpel und Stufen markieren die Abzweige. Grauwacht hat in der Aussicht einen festen Ort. Das frühere wiederholte Einblenden der Festung entlang des Passes ist entfernt. Kleine Brücken, Häuser, Viadukt, Fluss und Baumgruppen in acht getrennt darstellbaren Geländeteilen. Flugkurve zur besseren Sicht über die Dächer korrigiert.

`captures/mvp/M08/pfad` mit `zeiten.log`, `Hoehenweg.mp4` (33,07 s, aktive Tiere, Liora ostwärts 1732 Schritte) und `Dachflug.mp4` (Lied bis zum Ende, 102 EP). Beides Offline-Filme mit Ton. Für Godot `--country --sights --pass-walk --hero Liora --season 1280` bzw. `--country --whale --hero Liora --season 1110`. Westwärts mit `--downhill --season 5210` im Schnee 1733 Schritte bei vollen LP vor der Verfeinerung von Karte und Tal. Der ältere Einzelskript-Filter suchte nur nach SURVEY_OK und war trotz PASS_OK leer. Das Spiel selbst lief bis zum Ende.

### 20.12.2026 · M8 G3 · Hinter der Baumgrenze

`sim/Play/{Wildlife,Windshift,Archive}.cs` und `tests/WindChecks.cs`. Die passive Mooskappe am Waldrand ergänzt die Tierwelt. Wer bei der Böe in acht Metern Entfernung in Ruhe zusieht, erhält eine dauerhafte Notiz. Kein Zufallswurf, keine zusätzliche Belohnung. Optionale Eigenschaft bestehender Feldbucheinträge, alte Bücher bleiben gültig. `dotnet run -c Release --project tests -- --wind` mit 14 Prüfungen einschließlich später Ankunft, Kampf, gemeinsamem Takt, Netzbild und Wiederanlauf. Die übrigen Simulationstests liefen mit der zusätzlichen Kreatur durch.

`game/Play/{Treeline,Critter,Weather,FieldGuide,Rigs,Song,RidgeAir,CourtVisit,Choir,Playfield,Survey}.cs` und `cowl.gdshader`. Erstes Rendering mit überstehendem Gesicht und zu schmalen Blattflächen. Neues Faltenprofil umschließt den Kopf, kleine Blattkanten entfallen vor der Triangulation. Gegenprobe ohne Meldung. Zwei Böen von verschiedenen Seiten, im Buch läuft die Bewegung nach dem Entdecken auch abseits des Ortes. Waldglocke beim Übertritt, Rascheln und vier Hutlaute.

`captures/mvp/M08/wind` mit Windwechsel.mp4 und Mooskappe.mp4, je 13,62 Sekunden mit Ton. Offline aus Godot mit `--country --sights --treeline --hero Liora` und zusätzlich `--close`. Beide ohne Kampf oder verlorene Lebenspunkte. `python3 tests/klang.py` vergleicht den fertigen Film gegen die vom Spiel erzeugten Stimmen, geschätzter Glockenanteil 0,170 → 0,109 → 0,029. Alle vier Hutlaute pro Film innerhalb eines Bildes zum jeweiligen Windstoß. Rohwerte in ton.log.

### 20.12.2026 · M8 G4 · Geläut und Wappen

`./catallaxy heimkehr` rekonstruiert zwei Belagerungen mit 32 Plätzen in derselben lokalen Datenbank, ohne Netzwerk und ohne Nutzerdaten. Aus Sicht von Aki in Brückenhain, dann Liora am Seil, dann wieder Aki. `--close` für die zweite Kamera, `--home-only` für die Sicht der Dorfbewohnerin während des zweiten Gefechts. In der Mitte werden 1468 Schritte der zweiten Schlacht ohne Bilder simuliert. Die Aufstellung des Gassenversuchs bleibt eine separate Übung. Variante 201 mit vertauschten Seiten, 30 Bots und zwei Piloten. Erst Wolkenschilde, danach Distelfalken, zweimal genau 480 Schritte am Seil. Variante 203 beim Folgetermin endete mit erfolgreicher Verteidigung, kein Wechsel. Auch sie bleibt als Prüfung erhalten.

`sim/Play/{War,Archive,SiegeReplay}.cs`, `sim/Network/Packets.cs`, `tests/{Chimes,BannerChecks,Program}.cs`. Optionaler Zeitpunkt des letzten vollständigen Sieges im selben Schreibvorgang wie Chronik und Banner. `dotnet run -c Release --project tests -- --bells`, `--bells 203 hold`, `--siege` und `--breach`. 313 Festungsprüfungen, 708 zur Westgasse und identischer Abdruck mit acht Signaturen. Ein unbeteiligter Besucher sieht die Entscheidung im selben Schritt. Abbruch, spätes Betreten und Neustart lösen kein zweites Geläut aus.

`game/Play/{Homecoming,Playfield,CourtVisit,Choir,Livery,ExplorationHUD}.cs`, `pennon.gdshader`. Übernommene Wappen rollen am Rathaus aus. Licht, Falten, Fransen und Wind am Saum. Erster Schnitt öffnete den letzten automatischen Stand sieben Schritte vor dem vorgesehenen Übergang. Explizites Speichern wie im Test ergänzt. Namensschild über die Wappen versetzt. Vorherbild und beide Offline-Aufnahmen mit Ton unter `captures/mvp/M08/heimkehr`, Ratsplatz.mp4 und Wechsel.mp4 je 20,55 Sekunden. Zwei verschiedene Antworten auf denselben Grundton. `python3 tests/klang.py --home` bestätigt beide in je zwei Zeitfenstern und prüft auf Verwechslung mit allen drei anderen Stimmen. Weltschritte 2119 und 4526 stimmen in Spiel und Simulation überein.

### 20.12.2026 · M8 H · Abwehr messen und die Gasse lesen

`./catallaxy versuch 1`, `./catallaxy lesetest 1`, `./catallaxy auswertung`. Entsprechende Einweisung für alle acht Plätze in [SPIELTEST.md](SPIELTEST.md). Die vier technischen Plätze prüfen beide Reihenfolgen mit Maus und WASD. Die Parade benutzt denselben Aufbau und dieselbe Berechnung der erlaubten Schritte wie im Spiel. Die Messung ab der ersten dargestellten Warnung bis zur Eingabe erfasst weder Bildschirmverzug noch die Mechanik der Taste. Sitzungen mit Fokusverlust, abweichenden Einstellungen, fehlenden Warnungen oder geänderten Tasten bleiben draußen.

`sim/{Combat/Kael,Play/Drill,Play/Practice}.cs`, `game/Play/{DrillCheck,DrillLog,DrillPanel,Playfield,Reading,BreachShow,Book,Overlay,Preferences}.cs`. `./catallaxy test` inklusive 96 Prüfungen zur Parade und acht Animationsreihen erfolgreich. In `captures/mvp/M08/bedienung/abnahme` liegen 12 Runden zu je zehn Stößen. 102 Erfolge inklusive sechs Paraden im letzten Schritt und je sechs absichtlich zu früh, zu spät und ausgelassen. 48 Mal aus der Zielwahl heraus. Eingabe im ersten folgenden Schritt angekommen, null weitere bis zur erlaubten Aktion. `python3 tests/versuch.py` prüft auch defekte und doppelte Berichte. Drei Darstellungen der Gasse mit je zwei Entscheidungen. Die gesonderte Probe unter `geschuetzt` bewahrt reduzierte Effekte und Stummschaltung. Drei gleiche Darstellungen geben keinen Vergleich. Der erste Lauf auf llvmpipe war für eine Bedienprobe zu langsam und wurde abgebrochen. Die Bildproben liefen auf der RTX 4070, die Gasse mit fester Schrittfolge.

`dotnet run -c Release --project tests -- --keys-online 567` und `192`. Unter `bedienung/netz` 2 × 292 Prüfungen auf dem lokalen Netz mit simuliert 50 ± 10 ms je Richtung und 1 % Verlust. Zwei unabhängige Clients, je Lauf 42 Aktionen und 14 abgebrochene Schliffe in sieben Belegungen. 95. Perzentil bis Eingang sechs Schritte, bis zur Rückmeldung weitere sieben, zusätzlich nach Freigabe null. Kein Beleg einer menschlichen Vorliebe. Beide Auswertungen ohne geskriptete Ereignisse bleiben bei null von acht.

### 20.12.2026 · M8 I · Sieben Aktionen, fünf Belegungen und Zeitlupe

`./catallaxy kombi` oder F7 im Training. [Anleitung und Messgrenzen](BEDIENUNG.md), [Balance einschließlich Gegenwehr](BALANCE.md). `sim/Play/{ChainLesson,Practice}.cs`, `sim/Combat/Controls.cs`, `game/Play/{ChainInput,ChainHud,Playfield,Overlay,Preferences}.cs`. Veyra antwortete im Entwurf bereits auf die Kette. Die Übungsgegnerin wartet nun auf den ersten Hieb. Unerlaubtes Verändern der festen Vorlage im Buch geschlossen. Durchbruch, neu ausgerichteter Hieb und Splitterfang folgen den normalen Regeln. F4 wechselt zwischen A und B, F8 wählt halbes Tempo. Das einfache Skalieren der Godot-Zeit änderte die Schrittzahl zunächst nicht. Die Lektion lässt nun jeden zweiten Takt aus. In der Kontrollaufnahme 958 Takte für 479 Schritte und automatische Rückkehr zum normalen Tempo bei F5.

`./catallaxy test`, `tests/ChainTests.cs`, `python3 tests/technik.py captures/mvp/M08/kombi --report`. 22 Prüfungen, darunter neun gezielte Fehlschläge. Sechs geskriptete Filmsitzungen mit Ton und 42 Aktionen bei Erlaubnis. Alle sieben Ziele und Zeitpunkte identisch. 310 Schaden und Splitterfang bei 399. Neuer Doppelfilm Vergleich.mp4 mit 960 Bildern. Alle sechs Einzelläufe aus einer Kopie der Projekteinstellungen mit 1920 × 1080 aufgenommen. Eine doppelte 720p-Probe nach ignorierter Fensteroption abgebrochen. Bildprüfung am Film. Umschalt beim Loslassen, Zielabbruch ohne Laufbefehl und Maustastenkonflikt erfasst.

**Technische Abnahme M8.** Neue 1080p-Gegenprobe der Gasse unter `captures/mvp/M08/tor`. Drei Filme und 480 identische Zustände. Die Bildpaare bei 230 und 252 gesichtet. Die gesonderten Mausklicks stammen aus der ersten Gassenprobe. `captures/mvp/M08/kontrolle` enthält den vollständigen Lauf und die Wiederholungen für Wind, Weg, Glocke und Angriff. 722 Zuordnungen von Ton und Bild nochmals geprüft. Die menschliche Beurteilung von Reaktionszeit, Verständlichkeit, Klassenbalance und Spielspaß ist offen.

### 20.12.2026 · M9 A1 · Lokale Profile und Vorschau

`sim/Play/{Archive,LocalProfiles}.cs` und `tests/ProfileTests.cs`. Die Vorschau liest nur vorhandene Welten mit SQLite im Lesemodus. Der erste Dateiversuch mit File.Move lieferte bei gleichzeitiger Anlage verschiedene Kennungen. Jetzt wird eine vollständige temporäre Datei geschrieben und der endgültige Pfad mit link auf Linux nur belegt, wenn der Name noch frei ist. `dotnet run -c Release --project tests -- --profiles`, 20 Wiederholungen mit je 20 parallelen Aufrufen im selben Prozess, alle 27 Prüfungen bestanden. Noch kein Nachweis mit mehreren Fenstern. Schema 1 bleibt beim Ansehen unverändert. Neuere und beschädigte Dateien sowie die aktive Welt bei offenem Schreibzugriff geprüft. `captures/mvp/M09/profil` enthält die erste Ansicht, die Protokolle und den vollständigen neuen Testlauf. Pfad zum Testprofil für die Grafik kanonisch aufgelöst, der vorherige relative Bestandteil hatte den Shader-Cache blockiert.

### 20.12.2026 · M9 A2 · Wechsel und Wiederanlauf in zwei Fenstern

`game/Play/{Welcome,Expedition,Playfield,Book,Overlay,Gallery}.cs`, `server/Program.cs`, `sim/Play/{Archive,LocalProfiles}.cs` und `tests/fenster.py`. Das Hauptmenü zeigt den Stand pro Profil und Klasse. Die Welt schließt mit dem aufrufenden Fenster über die Eingabepipe, schreibt den Stand fertig und gibt die Datei für den nächsten Start frei. Bei Abbruch sind Enter und Esc sowie die Maustasten der Meldung aktiv. Bei einer Rückkehr entscheidet weiter das gespeicherte Profil über die Klasse. Die lokale Vorschau weist unpassende Profildateien zurück. Der ursprüngliche Test der Wiederaufnahme mit abweichender Klassenwahl hat eine zu strenge Prüfung im Server aufgedeckt.

`python3 tests/fenster.py ZIEL` und zweiter Lauf mit neuem Ziel und `--errors`, Xvfb und XTest mit getrennten lokalen Testverzeichnissen, echte Tastendrücke und Mausklicks im Spielfenster. Zwei erfolgreiche Durchläufe samt zweimaligem Gastbeitritt, drei gestarteten und beendeten Welten, Solo, Üben und Grauwacht. Kael im zweiten Lauf vor und nach Neustart auf (5,7142 / 3,8334). Bei der ersten Probe verlor das virtuelle Fenster den Fokus. Die Prüfhilfe fokussiert jetzt ausdrücklich das eigene Fenster. Die Sicherung gegen verlorene Tastendrücke im Spiel bleibt aktiv. Zweimal die Fehlerfälle durchgespielt, zuletzt auch die einzelnen Meldungstexte geprüft. Kein Server, Doppelanmeldung, belegte Welt, Prozessabbruch, zwei Wiederverbindungen, defekte Datenbank und unlesbares Profil. Dateien blieben erhalten. `./catallaxy test` inklusive 58 Welt- und 29 Profilprüfungen, beide Builds und acht Bewegungsreihen bestanden. Bilder und Protokolle unter `captures/mvp/M09/{wechsel,fehler,profil}`. Bedienung automatisiert, kein menschlicher Versuch.

### 20.12.2026 · M9 B · Die Glockenwarte

`game/Play/{Welcome,Belfry,Insignia,Overlay}.cs`, zwei Shader, Wappen, `project.godot`, `tests/{warte,fenster}.py` und README. Eine eigene 3D-Terrasse mit bewegter Glocke, Wimpel, Schwalben und Ausblick auf die Provinz ersetzt die Nahaufnahme des Dorfwegs im Menü. Die Figuren und Begleiter werden mit den Modellen und Animationen des Spiels geladen. Der erste Bildausschnitt schnitt Kaels erhobene Klinge ab. Jetzt hat jede Figur eine feste Größe, die auch den Gruß zulässt. A und D oder Ziehen drehen, 1 bis 3 erklären die Hilfe, Leertaste wechselt die Geste und G läutet. Auswahl und Gesten ändern keinen Spielstand. Die Kamera im Abenteuer bleibt unverändert.

`python3 tests/warte.py ORDNER --small` erzeugt 16 Ansichten, Titel und Wappen. Wappen und Titel nach neuerzeugtem Export bytegleich. Die hohe Reihe in 1920 × 1080 und die reduzierte in 960 × 540 angesehen. `--movie` ergänzt den Rundgang mit Ton in 1280 × 720 als Offline-Aufnahme. Der Film in [warte](../../captures/mvp/M09/warte/Glockenwarte.mp4) hat 1.786 Bilder und 29,77 Sekunden. `python3 tests/fenster.py ORDNER --gallery` bedient das echte Spiel über ein eigenes X11-Fenster und XTest. Alle acht Klassen, 24 verschiedene Hilfen, acht Grüße, zwei Glockenschläge, Drehung und beide Begleiter bestätigt. Kein Weltstand und keine Profile angelegt. [Alle Texte im Vergleich](../../captures/mvp/M09/warte/steuerung/Welthilfe.jpg). Neuer Zweifensterlauf im selben Ordner, `Durchlauf.log`. Alle Bedienversuche automatisiert.

### 20.12.2026 · M9 C1 und C2 · Tasten und sichere Einstellungen

`sim/Combat/Controls.cs`, `game/Play/{Playfield,BindingInput,SettingsFile,Preferences,Book,Overlay,Welcome,ChainHud}.cs`. Belegte F1 bis F8 bleiben im Training spielbar, für die Übung zusätzlich Strg halten. Eingabe und Ziffernblock-Enter bleiben dem Chat und Menüs vorbehalten. Esc bricht eine laufende Belegung im Menü ab. Beim Fokusverlust wird die Neubelegung abgebrochen, beim Wiederkehren werden inzwischen losgelassene Tasten freigegeben. Die Rückkehr zur Standardbelegung behält Sequenz und Sperren. Bei zusätzlicher Welt-Direkttaste ist Entfernen möglich. Vier Gast- und Testprofile separat vom Hauptprofil geprüft.

`./catallaxy test` mit `--bindings` (1.016 Prüfungen) und `--settings` (162 Prüfungen) erfolgreich. Defekte Einstellungen verwenden sichere Standardwerte. Beim ersten Speichern einer Änderung werden die alten Bytes gesichert, neuere Versionen bleiben schreibgeschützt. Tests mit 25 Defekten und absichtlich belegter Sperre. Ursprünglich scheiterten einige der acht gleichzeitigen Schreiber nach 100 ms an derselben Sperre. Jetzt bereitet jedes Fenster die Datei vorher vor und vergleicht direkt vor dem Umbenennen mit dem gerade gültigen Stand. 20 unabhängige Durchläufe zu acht Prozessen mit acht verschiedenen Figurenvorlagen bestanden. Änderungen an derselben Variante derselben Belegung werden als ganzer Tastensatz gespeichert, die letzte Speicherung gewinnt. `python3 tests/tasten.py ORDNER` in zwei echten Fenstern nacheinander und erneuter Lauf mit dem neuen Speicherformat. F2 statt W startet die Parade, Strg+F2 die Jagd. Die erste Taste nach echtem Fokusverlust kam an. Prüfungen, Bilder und Zweifensterlauf unter [tasten](../../captures/mvp/M09/tasten/).

### 20.12.2026 · M9 C3 · Ziele und verschiedene Anzeigegrößen

Menüs bei 85 bis 115 %, Leiste bei 80 bis 130 %. Die Umrechnung der Mauspositionen umfasst Weltkarte, Gruppenrahmen und Aktionsleiste. 24 anklickbare Hilfen mit eigenem Symbol, Sperrgrund und optionaler Taste. Die Leiste und die Zwischenräume fangen auch zwei Klicks im selben Bild ab. Die große Radbeschriftung saß über den Lebenspunkten, jetzt oberhalb. Die Effekte auf der Reise und die Beobachtungstafel sind von der Gruppenliste getrennt.

Die erste Probe scheiterte bei Fenna nach 40 Schritten. Der Luchs traf im freien Training von selbst und hielt damit die Leiste geschlossen. Das gleiche Band ohne Eingaben über sechs Sekunden ergab vorher 198 Schaden, jetzt 0. Nur im freien Training wartet der Luchs auf Fennas erstes Signal und lässt nach fünf Sekunden ohne weitere Aktion von der Übungspuppe ab. Mit Angriff und Pause nachgeprüft, unveränderter Westtor-Prüfwert. 5.469 Trainingsprüfungen erfolgreich.

[Größenprobe](../../captures/mvp/M09/groesse/) mit drei Lichtungen, drei Kartenläufen und 504 Prüfungen über alle acht Klassen. Zwei echte Fenster mit wechselnden Größen in `python3 tests/oberflaeche.py ZIEL` und zusätzlicher Lauf mit `--options`. Erste Eingabefolge öffnete ungewollt nach der Einladung die Gruppe erneut. Korrigierter Ablauf mit den sechs anklickbaren Menüpunkten, Gruppenbeitritt und Sera am vergrößerten Rand des Gruppenrahmens. Die Welt bestätigte W auf Kael mit 0,00 m Abweichung. Beide bei voller Gesundheit. Eigener Neustart nach 15 Optionen und defekter Datei bestanden.

**Spielrückmeldung vom 20.12.** Unpräzise Bedienung, schwer erkennbarer Zeiger, schwer verständliche Talente, schwache Rückmeldung, wenig Nutzen einzelner Fähigkeiten, unbefriedigende Animation und Welt. Die bisherigen technischen Nachweise bleiben Vergleichsstand. Für Iven, Liora, Sera und Kael haben Eingabe, Tiefe, Kombos und visuelle Qualität Vorrang vor der Verpackung. Die übrigen vier Klassen bleiben spielbar. Nach Änderungen an Regeln, Kamera und Darstellung sind die betroffenen Nachweise erneut zu erbringen.

### 20.12.2026 · M9 D1 · Mausspitze

`game/Play/Quill.cs` zeichnet fünf eigene Zeiger direkt für das Fenstersystem. Esc erlaubt 38, 48, 60, 74 Pixel oder Automatik nach Fensterhöhe. Die Spitze bleibt im oberen linken Eck, beim Zielen sitzt der aktive Punkt in der Mitte. `python3 tests/zeiger.py NEUER_ORDNER` hat auf der isolierten Testanzeige die tatsächlichen XFixes-Koordinaten, die Pixel und die Größe der fünf Formen geprüft. Der erste Zähler las die 32 Bit mit Vorzeichenerweiterung. Mit der korrekten Bitmaske und separaten X11-Aufnahmen stimmen die Spitzen auch nach der Rückkehr zur Auswahl. [Bilder](../../captures/mvp/M09/zeiger/Spitzen.png) · [Fenstermessung](../../captures/mvp/M09/zeiger/Fenster.log). Keine Aussage zur Latenz am physikalischen Monitor.

### 20.12.2026 · M9 D2 · Laufbefehle und Rückmeldung

[Vergleich mit beiden Aufnahmen, Zahlen und Wiederholung](../../captures/mvp/M09/schritt/Bericht.md). Rechte Maustaste wählt Ziel oder Weg, am Boden auch gehalten. Strg schaltet die Höhenkorrektur aus und erlaubt beim Rechtsklick einen Bodenpunkt unter einer Figur. Vorhalt quer zur Blickrichtung bleibt erhalten. Verfolgung und Laufen bleiben auch bei einem Fehlschlag erhalten. Leertaste nimmt bei Maussteuerung die Richtung des Zeigers an. Die Suche benutzt den Boden der Welt, bei jeder Bewegung entscheidet die Simulation über die Kollision. Sichtbare Wegpunkte, gesperrte Position, Zielring mit Schlagrhythmus, Anfragen, Ablehnungen und Voraussetzungen im HUD. Gesperrte Techniken melden den tatsächlichen Versuch an den Client zurück.

`./catallaxy test`, 132 Wegproben, 8 Eingabeprüfungen, Fenster mit Welt und zwei Flussquerungen, Netzprobe und neuer Standardfilm für `./catallaxy replay` bestanden. Für Grundangriffe ist Bewegung nach dem Kontakt möglich, bei geeigneten Fähigkeiten drei Schritte danach. Abklingzeiten und Folgebefehle wurden dafür nicht vorgezogen. Maßgebliche Änderung für PvP. Der bisherige Balancebericht gilt für die damalige Fassung. Die feste Aufnahme des Westtors hat weiter denselben Spielzustand. Die neuen allgemeinen Kampfregeln müssen in den großen Reihen erneut geprüft werden.

### 20. Dezember · M9 D3 · Angriff und Schritt

`./catallaxy schritt` oder F8 im freien Übungshof. [Film, Nachweise und Grenzen](../../captures/mvp/M09/angriff/Bericht.md). Neue Eingabe für den Angriff nahe dem Mauszeiger, Abbruch am Beginn eines Schrittes vor dem Schlag, Gegenprobe genau am Kontakt und danach. `sim/Combat/Controls.cs`, `Battle.cs`, `game/Play/Footwork.cs`, `Steering.cs`, Netzversion 8. Bestehende Belegungen behalten ihre Tasten. Welt und Fenster gemeinsam neu starten.

348 Prüfungen für Schritt und Angriff, 22 im Übungshof, drei gestörte Netzverbindungen, sechs Belegungen mit je sieben Kombobefehlen. Echte Maus-, Belegungs- und Zeigerläufe wiederholt. `./catallaxy test` erfolgreich inklusive 708 Westtorprüfungen. Der letzte Darstellungstest mit 32 Protokollclients steht für diese Version aus.

### 20. Dezember · M9 D4 · Blick und Beinarbeit

[Vergleich mit identischen Eingaben](../../captures/mvp/M09/bogen/Bericht.md). `./catallaxy train --wasd --direct --hero Liora --bow-check` besteht im Normalabstand und mit `--close`. Hüfte und Beine nutzen in `game/Play/Stride.cs` den Laufzyklus, auch rückwärts. Die Schulter behält die Waffenpose. Die Blickrichtung von Welt und Client bleibt beim Spannen am Ziel. Pfeil sitzt an der 3D-Sehne, neues Hörzeichen. 482 Schritte und Angriffsprüfungen, 570 Messungen der Standphase in sechs Richtungen. Ausweichen, Schild und Fehlschläge sind der nächste Schwerpunkt.

### 21. Dezember · M9 D5 · Wirkung und Gegenwehr

[Aufnahmen, Ton und Ergebnis](../../captures/mvp/M09/treffer/Bericht.md). `./catallaxy train --impact-check` prüft ein ununterbrochenes Gefecht zwischen Liora, Kael und Sera. `sim/Combat/Effects.cs`, `Contact.cs`, `game/Play/ImpactHud.cs`, `Recoil.cs`, `ImpactArt.cs` und weitere. Hiebe mit Gewicht am Oberkörper. Die Simulationszeit läuft weiter. Echte Beinahetreffer, Schildanteile, Abdeckung und Fehlschüsse werden getrennt bestätigt. Ein Nachlauf im Lebensbalken lässt den letzten Schaden noch kurz ablesen.

`./catallaxy test` erfolgreich, 70 Wirkungsprüfungen, 13 Klangmessungen. Das Westtor hat wegen zusätzlicher Ereignisse jetzt 709 Prüfungen und einen neuen Zustandswert. Historische Nachweise bleiben unverändert. Später neu aufnehmen. Offener Befund im Klassendesign ist Kaels automatischer Konter außer Reichweite.

### 21.12.2026 · M9 D6 · Reaktionszeit in der Welt

[Messung und Wiederholung](../../captures/mvp/M09/antwort/Bericht.md). `sim/Network/`, `server/Program.cs`, `game/Play/LatencyCheck.cs`, `tests/antwort.sh`, `tests/antwort.py`. Bis acht Verbindungen kann die Welt ihren Zustand bei jedem Schritt weitergeben. Bei Rückstau und größeren Gruppen bleibt der Drei-Schritt-Takt. Spiel und Welt gemeinsam neu starten. Protokoll 9 transportiert auch überlappende Trefferereignisse.

Alle 720 Eingaben bestätigt. Angriff bis zum gezeichneten Zustand p95 von 64,8 auf 30,7 ms bei rund dreifacher Datenmenge. `./catallaxy test`, fünf Wiederholungen mit `--notices` und drei mit `--network` erfolgreich. Zwei Fenster in derselben Welt und ein separater Lauf mit echten Mausbefehlen bestanden. Messung auf dem lokalen Rechner. Große Gruppen und menschliche Reaktion im aktuellen Stand noch gesondert prüfen.

### 21.12.2026 · M9 E1 · Lioras Kreuzwind

[Alter und neuer Lauf, Ton und Eingaben](../../captures/mvp/M09/liora/Bericht.md). `sim/Combat/{Controls,Liora,Feather,Windcraft}.cs`, `art/heroes/{animate,gestures}.py`, `game/Play/{ArcheryShow,BowHud,WindArt,Strokes,Stride}.cs` und weitere. Aus der Luft und beim Absprung schießen. Neue Schusswinkel bringen Bonusschaden, Spannung und kürzere Wartezeiten. Der Köder lenkt während der Jagd ab. Die große Feder lässt sich einmal nachführen. Eine falsche Zuordnung beim Landen löste bisher die zweite Technik ungefragt aus. Für alle sechs Belegungen behoben.

`./catallaxy test` erfolgreich, 1.006 Prüfungen mit `--archer`, 3.787 Modellposen bei Liora. `./catallaxy train --wind-check`, zwei Kreuzwind-Treffer bei 22 Tastenflanken. Vergleich mit demselben Tastenverlauf am Stand D6. Der Gegner in diesem Nachweis reagiert nach Skript. Umfangreiche Balance und menschliche Kontrolle offen.

### 21.12.2026 · M9 E2 · Den Schuss selbst lernen

[Meisterprobe mit Bildern](../../captures/mvp/M09/liora/meister/Bericht.md). `./catallaxy meister Liora` beginnt beim Winkelwechsel. Die Übung baut vier Aufgaben aufeinander auf. Sie wertet die tatsächlichen Gefechtstreffer aus und zeigt die Ursache eines Fehlversuchs an. Die Spielerin kann mit ihren eigenen Tasten wiederholen, nach Wunsch verlangsamen oder sofort zurück in die freie Übung wechseln. `sim/Play/{CombatLesson,WindLesson,Practice}.cs`, `game/Play/{CourseHud,CourseCheck,Overlay,Playfield}.cs`, `tests/LessonTests.cs`.

`./catallaxy test` einschließlich 8.310 Prüfungen in den Meisterproben erfolgreich. Neun Durchläufe über die Eingaben im Client einschließlich drei mit Grafik, einmal mit U/I/O/Y und F6, einmal im halben Tempo. Menschliches Lernen aus den Hinweisen bleibt zu beobachten.

### 21.12.2026 · M9 E3 · Der zweite Versuch

[Übungsduell und Film](../../captures/mvp/M09/duell/Bericht.md) mit `./catallaxy duell Kael Liora`. Auswahl im Hof über F9, dann eigener Kampf. Drei Sekunden zurück, vor den größten Gegentreffer springen oder in Zeitlupe eingreifen. `sim/Play/{PracticeDuel,Practice,Rival,RivalKits,WindPath,Tactics}.cs`, `game/Play/{SparringHud,SparringCheck,Overlay,Playfield}.cs`, Tasten und Duellprüfungen. Vorher ließ Lioras Duellsteuerung den Bogen beim Sprung los. Jetzt reagiert sie auf die sichtbaren Federn über ihre verzögerte Wahrnehmung.

`./catallaxy test` inklusive 39.815 Prüfungen zum Zurückspringen erfolgreich. 64 Paarungen, 128 wiederaufgebaute Szenen. Fenster mit 115 % UI über F9 und direkt mit 100 %, derselbe Pfeil trifft im zweiten Durchgang noch einmal für 270 Schaden. Eigener Ausweichschritt erhält 270 LP. Alle acht Klassen bestehen den Weg zum Pass und zurück. 112 Duelle gegen Liora mit Wiedergabe. 13 von 16 gegen Sera gewonnen, nach den nächsten Überarbeitungen größere Serie nötig.

### 21.12.2026 · M9 F1 · Kael und die Gegenschneide

[Kampf und Technikpaare](../../captures/mvp/M09/kael/Bericht.md) mit Gegenwurf, Nachzug im Flug, steuerbarem Seitenschritt, drei Siegeln vor dem Urteil, Standarte und freiwilligem Lösen. `sim/Combat/{Battle,Kael,Swordplay,Contact,Effects,State}`, Protokoll 10 und Zustandsformat 7, `art/heroes/{kael_extra,swordplay}.py`, `game/Play/{Rigs,Blade,SteelArt,StandardArt,SwordHud,Strokes,Etching,Playfield,EquipmentShow,SwordShow,MotionProof}`, Klang, Kampfleiste, Katalog und Beschreibungen.

`./catallaxy test` erfolgreich einschließlich 339 Prüfungen der Klinge. Alle Techniken in drei Abläufen, Vergleich bei 24 gleichen Eingaben, drei Fassungen mit identischem Ton und 30 geprüften Signalen. 758 Netzschritte mit 100 ± 20 ms und 1 % Verlustvorgabe. Die Aufnahmen zeigen einen möglichen Ablauf gegen feste Befehle. Neue Messreihen für Duelle nach allen vier Überarbeitungen.

### 21.12.2026 · M9 F2 · Kaels Meisterprobe und Duelle

[Vier interaktive Übungen](../../captures/mvp/M09/kael/meister/Bericht.md) mit `./catallaxy meister Kael`. Der erste Treffer des Urteils löst die Füße nach 50 ms und den nächsten Angriff nach rund 133 ms. Bei Fehlschlag weiterhin 350 ms. `sim/Play/{SwordLesson,SwordPath,CombatLesson,Rival,RivalKits,Tactics}`, `sim/Combat/{Battle,Kael,Swordplay}`, `game/Play/CourseCheck`, Eingabefälle und Duelle. 375 Klingenprüfungen, 15.707 Prüfungen der neuen Übungen, sechs Durchläufe mit verschiedenen Belegungen und Tempi ohne Fenster. Zwei Fensterläufe mit Zielvorschau, einer in halbem Tempo und einer mit U/I/O/Y und F6.

Drei Fassungen des Gegners verglichen. Frühes Urteil senkt die Ergebnisse deutlich. Jetzt beurteilt der Gegner die Gelegenheit aus seinen früheren Beobachtungen. 168 wiedergegebene Duelle mit 97 vorbereiteten Hieben und 45 zweiten Brüchen. In der Stichprobe 76 Siege, 6 von 24 gegen Sera und 7 von 24 gegen Liora. Acht Soloreisen zum Pass und zurück, keine Tode. Der Vergleichsfilm in M9 F1 ist auf den verkürzten Ausklang bei Treffer aktualisiert. Die technische Probe erfolgt lokal, Beobachtung mit Spielern und große Balanceprüfung stehen noch aus.

### 21.12.2026 · M9 G1 · Ivens Nachbild

**Spiel.** Zwei Steinschriften mit nacheinander gefüllten Ladungen. Beim Schreiben und Schießen bleiben die Füße frei. E und R funktionieren mit null, einem oder zwei sichtbaren Steinen. Die Vorschau im Mausprofil verfolgt jeden Richtungswechsel. Von einem Stein aus Q erneut lenken. Auf dem Faden bindet ein Treffer. Die zweite Brechung gibt eine stärkere Chance, ein früher Schuss verbraucht sie. Der Schild und die Trefferreaktion lesen die wirkliche Flugrichtung. Alle sechs Techniken erhalten einen unmittelbaren Einsatz. Kuppelbruch entlädt gesammelte Kraft und lässt einen letzten Angriff gegen den Kern zu. Protokoll 11, Zustand 8 überträgt Ladungen, vorbereiteten Fächer und die auslösende Taste von Bodenfeldern und Schüssen. Das schließt die Rückkehrtaste der Standarte ein.

**Gestaltung.** `art/heroes/starfall.py`, Rig und drei bewegliche Teile des Astrolabiums, 34 Clips. `game/Play/Loom*.cs`, `MeridianArt.cs`, `StarfallArt.cs`, `skyglass.gdshader`. Sternkarte und Bodenabbild des Kometen, Schubfront, Kuppelkern, 17 zusätzliche Sounds. Anzeigen für Nachbild, Ladungen, E-Drehung und R-Entladung. Zahlen reservieren Platz für die größte Schrift und Ausweichpositionen. Verfehlte Seitenprojektile melden keinen Fehlschuss mehr.

**Nachweis.** [Filme, Rohprotokolle, Klangmessung](../../captures/mvp/M09/iven/Bericht.md). `--loom` mit 2.886 Prüfungen, 98 Ablenkungen, vier Schildrichtungen und 2-mm-Grenzen. `--stride-check` 8 Prüfungen, `tests/bach.py` im echten Fenster mit 0,113 und 0,046 m Restweg nach gesperrter Technik und nach R. Lokales Netz mit Streuung und Paketverlust, `./catallaxy test` und zusätzliche Abstandsprüfung in den Filmen. Die gemeinsame Eingabespur dient der Demonstration. Meisterprobe, Gegner und erneute Balanceprüfung folgen.

### 21.12.2026 · M9 G2 · Flugrichtung, Gegenwehr und Meisterprobe

[Meisterprobe mit vier Übungen und Duellen](../../captures/mvp/M09/iven/meister/Bericht.md) ab `./catallaxy meister Iven`. Der erste Stein lenkt zum zweiten. Der Ausflug folgt der angelegten Linie. Fliegende Splitter können einen weiteren Schuss laden, während ein abgefangener Pfeil zurückgesendet wird. Die Rückmeldung zeigt nun den Gegenzauber. Ein Runenrand bremst pro Figur einmal für 0,4 s, Aufladen pro Stein 1,63 s. Der einfache Splitter und der Fächer erhalten im Wettkampf 68 Prozent ihrer bisherigen Kraft vor der Rundung. Das Nachbild bleibt voll. `sim/Play/{LoomLesson,LoomPath,Rival,RivalKits,Tactics}`, `sim/Combat/{Effects,Contest,Catalog,Optics}`, `game/Play/{CourseCheck,LoomHud}`, `tests/{LoomLessons,LoomTests,Balance/LoomDuels,TrekChecks}`.

`./catallaxy test` erfolgreich, 3.006 Prüfungen zur Mechanik, in 22.672 Prüfungen der Lektionen 16 gültige und 32 gezielt falsche Lösungen. Sechs Läufe ohne Fenster und zwei in voller Auflösung mit neu belegten Tasten und WASD. Acht Soloreisen zum Pass und zurück, keine Tode. Der bewegliche Gegner gewann anfangs 157/168. Nach den Änderungen 98/168 und mit anderen Startwerten 96/168. Über 335.000 Schritte beider Serien 19 Prozent Zeit unter Verlangsamung. Gegen Tamo zweimal 23/24 und gegen Liora 20/24 und 17/24, beide Paarungen bei M9 erneut prüfen. Weitere Balanceprüfung nach Sera.

### 21.12.2026 · M9 H1 · Seras Glockenchor

**Spiel.** [Filme im Vergleich, Ablauf, Messprotokoll](../../captures/mvp/M09/sera/Bericht.md). Sera kann für Morgenrot und Klangbogen weiterlaufen. Die Blüte öffnet sich durch eine Welle oder die rückkehrende Glocke. Im Takt erhält der Rückruf die Fessel. Echostimme aus einer zweiten Richtung, Abschläge mit wählbarer Verschiebung und Verstärkung, beweglicher Wanderchor, eigener Abbruch. Alle sechs Techniken im Übungshof. `sim/Combat/{Voices,Sera,Cantata,Chimes,Battle,Effects,Contact,TalentBook,State}`, `sim/Network/Packets.cs`, Protokoll 12 mit Zustand 9.

**Bild und Ton.** `art/heroes/{cantata,animate,encounters,gestures,woodwind}.py`, 46 Knochen, 33 Clips. `game/Play/{Rigs,MotionProof,CantataArt,ChoirLights,MorningArt,BelfryArt,Strokes,Etching,CantorHud,Nameplates,ImpactHud,Overlay,ActionReply,RuneVfx,Playfield,CantataShow,EquipmentShow}`, `game/Sound.cs`, `sim/Duel.cs`. Glocke und Taktstöcke am Modell, Blüten, Chorflügel, Orgelpfeifen hinten am Wirkbereich, 20 neue Klänge. Zielvorschau und Taktfenster für die eigenen Tasten. Namensschilder und Zahlen reservieren Platz. Zahlen weichen Hindernissen aus und folgen sichtbaren Empfängern. Schilde melden den Zuwachs oder eine echte Verlängerung.

**Prüfung.** 2.252 Gesangsprüfungen, 182 zur Rückmeldung. 32 Abschläge und 4.281 Posen mit exportiertem Modell. `./catallaxy test` erfolgreich. Zwei Fenster mit 130 und 80 Prozent Leistenmaßstab heilen über die Gruppenliste. Gesonderte Netzprobe mit Streuung und Verlust. In drei 1080p-Aufnahmen deckungsgleicher Kampf und Ton. Sera rettet Kael vor 69 von 70 Schaden. Die angesetzten Ausweichmanöver, Schüsse und Sprünge ersetzen keine Spielprobe.

### 21.12.2026 · M9 H2 · Seras Meisterprobe und Wettkampf

[Übungen, Bilder, Duelle und Reise](../../captures/mvp/M09/sera/meister/Bericht.md) ab `./catallaxy meister Sera`. Rückruf beim Richtungswechsel, Unterbrechung im Anlauf, zwei Stimmen und zwei echte Rettungen im Wanderchor. `sim/Play/{CantataLesson,CombatLesson,SongPath,Rival,RivalKits,Tactics}`, `sim/Combat/{Battle,Chimes,Contest,Sera}`, `game/Play/{CourseCheck,Battleground}`, `tests/{CantataLessons,LessonTests,SongTests,TrekChecks,Balance/SongDuels,Program}`. Rückruf behält nach einer Nahkampfparade die richtige Zuordnung zum Zauber, für beide Zielreihenfolgen geprüft. Wettkampfwerte für eigene Heilung, fremde Heilung und Schilde getrennt.

`./catallaxy test` erfolgreich, 2.270 Gesangsprüfungen, 36.865 Prüfungen der vier neuen Lektionen mit 32 gültigen und 29 gezielt falschen Lösungen. Sechs Läufe ohne Fenster und zwei in voller Auflösung. Acht Soloreisen zum Pass und zurück ohne Tod. Sera gewann mit aktiver neuer Taktik 168/168. Nach Anpassung im Wettkampf 84/168 und 90/168, bei zwei weiteren Startwerten 80/168 und 82/168. Reihe 5 mit 25.200 Duellen und 56 geprüften Aufzeichnungen zeigt unter anderem Iven gegen Tamo 847/900. Diese Reihe dient der Fehlersuche.

### 21.12.2026 · M9 H3 · Bewegliche Gegenwehr

[Aufzeichnungen, Vergleich und alle Paarungen](../../captures/mvp/M09/gegenwehr/Bericht.md). Tamo umkreist sein Ziel und weicht sichtbaren gefährlichen Flächen nach seiner normalen Reaktionszeit aus. `sim/Play/{Rival,RivalKits}`, `tests/Balance/Eyes.cs`. Keine Änderung an Zaubern, Wächtern oder Spielregeln. In Reihe 5 mit 25.200 Duellen gewinnt Iven gegen Tamo 521 statt 847 von 900. Reihe 6 mit 42.336 Duellen bestätigt 932 von 1.512. Eine Zeitüberschreitung Sera gegen Tamo. Weitere Auffälligkeiten in Reihe 6 betreffen Kael gegen Liora und Sera, Iven gegen Liora und Orren, Liora gegen Fenna und Sera gegen Nyra und Fenna. Für den abschließenden Balancevergleich vormerken.

`./catallaxy test` erfolgreich. 2.152 Prüfungen zu Erkennung, Sicht und Wiedergabe. 56 ältere Aufzeichnungen im Kontrollversuch bei 1.899 Messpunkten mit unveränderten Lebenspunkten und Abständen. Zwei Duelle durch die Wiedergabe im Spiel geprüft.

### 21.12.2026 · M9 I1 · Bilder und Aktionen

[Leiste, Beispiele und Test](../../captures/mvp/M09/buch/Leiste.md). 112 eigene Zeichnungen für acht Klassen in `art/seals`, `game/emblem/Arts.png`. Bild, Tasten, radialer Ablauf und aktuelle Aktion in `game/Play/{Overlay,Shortcuts,Book,TravelIcons,SkillCard,CardCheck,Playfield}`. Anweisungen zu Kombinationen und Gegenwehr je nach Talent und Folgeaktion in `sim/Play/{FieldNotes,Drills}`.

`./catallaxy test` erfolgreich, 3.100 Zuordnungen in `tests/FieldChecks`. 504 Klickprüfungen, 336 Karten jeweils über zwei Bilder geprüft. Neuberechnung aller 112 Bilder bytegleich. Die Lesbarkeit beim ersten Mal bleibt im menschlichen Test zu prüfen.

### 21.12.2026 · M9 I2 · Talentbuch

[Vorher und nachher, alle Klassen, Prüfungen und Dorfprobe](../../captures/mvp/M09/buch/Bericht.md). B öffnet 24 bebilderte Spielweisen mit Einsteigerübung und ausgebauter Kombination. 96 Talente mit einzelnem Vergleich, frei verteilbare Punkte, eigene Vorschau der Tasten, Tausch nur auf Wunsch. Das Buch merkt drei frühere Ausbildungen der Figur und trennt Abenteuer, Übung und Wettkampf. Dauerhaftes Lernen hat eine eigene Bestätigung. Neue Zeichnungen in `art/seals`, `game/emblem/Paths.png`. `sim/Play/{Paths,StudyPlan,Realm,Trailcraft}`, `sim/Combat/{TalentBook,Partners}`, `game/Play/{TalentDesk,TalentPaths,LifePaths,Book,BookCheck,Playfield,Overlay,Battleground,TrailSigns}`, `tests/{Program,StudyTests,talentbuch.py}`, README und Spielhilfen.

`./catallaxy test` erfolgreich. 2.443 Ausgangslagen, 17.616 Technikangebote. Alle 96 Talentschwellen in der Kampflogik und 1.584 Bedienprüfungen im Fenster, alle 48 Techniken bei drei Größen. Vier Spielstarts im temporären Dorf mit tatsächlicher Maus und Tastatur. Stufe 1, PvP ohne Übernahme, Bestätigung und Abbruch, Stufe 2 erstes Paar, auf Stufe 3 nur einen Lernplatz vergeben und nach erneutem Start ein früheres Blatt zurückholen. Die zwei Erfahrungsstufen wurden zwischen den Läufen in der Testwelt gesetzt. Der erste Test zeigte eine offene Karte beim Betreten. Sie reagiert nun erst auf gezieltes Zeigen. Beide Bildtafeln bytegleich nachgerechnet.

### 21.12.2026 · M9 J1–J2 · Brückenhain im Tageslicht und beim Abendchor

`game/Play/ground.gdshader`, `lowland.gdshaderinc` und `GardenShadows.cs` legen Sand, Gras, fließendes Wasser, Pflaster und die Windrose in Weltkoordinaten an. Mühle, Gildenhaus mit laufender Uhr, Herberge, Kräuterhaus und Forsthaus erhalten eigene Architektur mit gebogenen Schindeln, Erkern und Laternen. Ein gemeinsames Modell je Haus in `Joinery.cs`, `Homes.cs`, `Lintels.cs`, `FlowerBoxes.cs`. `timber.gdshader` folgt dem Lied und öffnet die Sichtlinie zu verdeckten Figuren. Bei mehr als acht gleichzeitig nahen Figuren wird die ganze Fassade abgesenkt. Unveränderte Weglogik und Kamera.

`dotnet build game` fehlerfrei. Zwei Bildfolgen mit `--country --sights --hero Liora --pace 23 --hamlet` bzw. `--stoops` bei 1600 × 900. 15 Orte, neun Hausansichten, zweimal SURVEY_OK. Der erste Versuch verdeckte Schindeln und ließ ganze Dächer zu früh verschwinden. Jetzt geprüft hinter Uhr, Giebel und Turm. `./catallaxy chor --film` bestätigte die acht Klangzustände einschließlich voller Dreistimmigkeit. [Ansichten](../../captures/mvp/M09/hain/Vergleich.jpg), [Sichtlinie](../../captures/mvp/M09/hain/Liora-Gasse.png), [Abend](../../captures/mvp/M09/hain/Abend.png), [Protokoll](../../captures/mvp/M09/hain/Architektur.log). Brücken und Stände zeigen hier noch den alten Stand. Erneute Zeitmessung nach der übrigen Landschaft offen.

### 21.12.2026 · M9 J3 · Über die Mühlbrücke

`game/Play/Footbridge.cs`, `Street.cs`, `Baskets.cs`, `Market.cs`, `Coach.cs`, `Millrace.cs` und zugehörige Landschaftsteile. Vier Brücken mit den bisherigen Laufbereichen, zwei Auslagen mit bewegten Stoffkanten, Wegweiser, geschnitzte Laternen, fahrbereite Waggons an beiden Stationen, Wasserrad mit nassen Schaufeln im Gischttakt. Die Gleise und Brückenböden bleiben sichtbar, wenn niedrige Gegenstände der Figur die Sicht verstellen. Stände, Waggons und Häuser berücksichtigen die Sichtregel der Simulation.

Der X11-Lauf mit Maus und Tastatur bestand, obwohl der alte Waggon Iven verdeckte. Nach der Korrektur zweimal wiederholt und Bilder geprüft. 24 Kamerapositionen, acht Chorzeitpunkte und zwei Filme mit identischen sieben Etappen, 930 Schritten und 20 EP. [Nachweise](../../captures/mvp/M09/hain/Bruecke.md). Das Dorf hat noch den alten Wegstein. Bildrate erneut mit der fertigen Landschaft messen.

### 21.12.2026 · M9 J4 · Lebendiger Marktplatz, Wegsteine und präziser Stopp

Vier Tauben mit beweglichen Flügeln, eigene Sitzplätze, Flügelschlag und Rückflug, eine Entenfamilie auf dem Kanal, sechs Wegsteine mit funktionsfähigem Ziel am Sockel. `./catallaxy dorf` begleitet Liora über zwei Brücken und den Markt. Neun Wege mit zusammen 55,14 m, vier Abflüge und vier Rückflüge. 54 Projektionen sowie der Wegstein und der freie Bodenklick per Strg in einem echten Fenster geprüft. [Film, Details und Messwerte](../../captures/mvp/M09/hain/Leben.md).

Beim manuellen Laufskript über das Westufer brach der Fortschritt zweimal am Speicherzeitpunkt 720 ab. `sim/Play/Archive.cs`, `Realm.cs` und `server/Program.cs` trennen jetzt die regelmäßige Positionssicherung im lokalen Host von den synchronen Ereignissen. `--checkpoints` prüft 14 Fälle einschließlich erzwungener Pause und Schreibfehler, `--checkpoint-tcp` 66 weitere Schritte über TCP bei laufender Transaktion. Drei Fensterläufe mit unverändertem Zielbereich bestanden. `./catallaxy test` und `--network` erfolgreich. Ereignisse und Abschluss warten weiterhin auf die Festplatte. Die Bildrate nach dem Dorfumbau wird neu gemessen.

### 21.12.2026 · M9 J4b · Einheitlicher Start und erstes Öffnen des Buchs

Nach der Einrichtung führen `./catallaxy`, `./catallaxy play` und der direkte Projektstart zur selben Charakterauswahl. `./catallaxy legacy` erhält den frühen Kael-Vergleich, `./catallaxy compare` die Modellansicht. Der normale Build erzeugt auch das Weltprogramm. Die Startprobe kontrolliert den Einstieg ohne Argumente und den ausdrücklichen Aufruf der alten Szene.

Der [erste Lauf](../../captures/mvp/M09/zeiten/Ankunft/Bericht.md) erfüllte die Leistungsziele, zeigte aber beim ersten Öffnen des Talentbuchs ein Bild mit 185 ms. Die beiden Bildtafeln werden jetzt einmal beim Start vorbereitet. Die längsten Bildabstände von Schritt 1378 bis 1388 betrugen in drei Wiederholungen vor der Änderung 145,0 / 121,6 / 128,0 ms und danach 17,3 / 16,2 / 16,6 ms. Messung bei 1920 × 1080 mit 2× MSAA und maximal 120 FPS im privaten X11-Fenster. Rohdaten unter `captures/mvp/M09/zeiten/{Vorher,Vorladen}`. Der zusätzliche Aufwand beim Start ist in dieser Messung nicht enthalten.

Auf ausdrücklichen Wunsch des Auftraggebers wird dieser Zwischenstand einmalig in das zugehörige Catallaxy-Repository übertragen. Die nicht versionierten Aufnahmen und Testprofile bleiben lokal.

### 21.12.2026 · M9 J5a · Alle Übungen im Spiel

Der auf Wunsch übertragene erste Stand `2d091b2` wurde aus dem Git-Archiv frisch gebaut und getestet. Zusätzlich prüft `tests/start.py` drei echte Fensterstarts ohne gesonderten Szenenbefehl. Weitere Änderungen bleiben lokal. [Szenen, Bilder und Protokolle](../../captures/mvp/M09/einstieg/Auswahl.md).

`game/Play/LessonBoard.cs` verbindet die zwölf Übungen und Vorführungen mit dem Menü. Von der Auswahl über U und über Üben, im Training per Schaltfläche. Enter startet weiterhin den freien Hof. `tests/schule.py` hat mit Iven, Liora und Sera in Gastprofil 1 bei 100, 115 und 85 Prozent alle zwölf Einträge sowie Rückkehr geprüft. Bei 85 Prozent zusätzlich den vollständigen Rundgang und den Wechsel vom Hof in Kaels Konter mit anschließender Wiederherstellung von Sera. `tests/allein.py` belegt die Entscheidung für oder gegen Begleitung bei fünf Einstiegen mit zwei Profilen und einem Neustart. `./catallaxy test` erfolgreich. B im Solo-Eintrag hat eine andere Bedeutung als B im Spiel. Fenna, Orren, Tamo und Nyra haben bisher keine eigenen vierteiligen Meisterproben.

## M9 J5b · Kontakt an Ankern

Kael und Fenna benutzen jetzt die vollständige Flugstrecke zur Prüfung von Ankern. Beim Wegschießen berührt der eigene Startpunkt den Anker kein zweites Mal. Vorschau und Aufschlag folgen derselben Regel. Der Gegenversuch mit dem alten Stand verfehlte den ersten knapp innen gezielten Wurf. Im neuen Stand bestehen alle 468 Prüfungen in `tests/AnchorTests.cs`, darunter 96 Treffer und 96 Fehlschüsse je drei Millimeter neben der Grenze. `./catallaxy test` und der Spielbuild waren erfolgreich. Die optische Überarbeitung des separaten Übungshofs ist zugunsten der Region zurückgestellt.

## R1 · Auftragswechsel

Die erste Region kommt vor dem Rest von M9. Bestehende Spielstände, das gemeinsame Spiel und die bisher erreichbaren Fernziele bleiben erhalten. Die Beute wird persönlich und bleibt vom Handel getrennt. Das Ende der alten Zeitplanung ist damit offen.

## R1.1 · Karte und Laufwege

[Die Glockenauen](../../captures/mvp/M09/region/Glockenauen.png) entstehen aus `sim/Play/Bellvale.cs`, `Bellroads.cs`, `Bellhouse.cs` und `Bellwater.cs`. Das Gelände reicht um Brückenhain herum bis zur Naht im Osten. Der Weg zum Forst geht bei 170 Metern ohne Versatz in die alte Straße über. Vier offene Tore, neun Brücken, zwei Stege zur Blüteninsel und acht Hauseingänge. `bash art/atlas/print.sh` zeichnet die Karte aus denselben Koordinaten.

`dotnet run -c Release --project tests -- --vale` prüft 20.623 Punkte auf 32 Wegen sowie 72 Hin- und Rückwege mit echten Kollisionsschritten. Die erste Gegenprobe fand vier geschnittene Hausecken. Nach dem Biegen der Flussarme fehlte ein Steg. Eine Ecke im Wasser zwischen zwei trockenen Gitterpunkten wird jetzt durch Prüfen der ganzen Schräge erkannt. 132 Klickwege und 151 weitere Wegbeschreibungen liefen durch. `./catallaxy test` erfolgreich. Die 18 Standorte in `--country --sights --vale-scenes` liefen viermal bildgleich nach der Korrektur des Wasserprofils. Ein voriger Absturz beim Freigeben der Objekte beim Schließen ließ sich nach dem Vorziehen der Speicherbereinigung in diesen Läufen nicht wiederholen. Auf diesem Stand sind die Türen noch verschlossen. Die Karte enthält die geplanten Fernzeichen schon vor ihrem Bau.

## R1.2 · Brückenhain und der Ortsplan

Vom Markt aus führen vier verschieden geformte Mosaike über zwölf Stellen im Pflaster zu den Toren. Die Farbtöne und Siegel stimmen mit den Wappen überein. Unter den Mauern fließt der Mühlbach. Die südlichen Türme der Seitentore sind niedrige Wehrdecks, damit die Öffnung auch beim Herankommen zu sehen ist. [Markt](../../captures/mvp/M09/region/stadt/Liora-Markt.png) · [Apfeltor](../../captures/mvp/M09/region/stadt/Liora-West.png) · [Quelltor](../../captures/mvp/M09/region/stadt/Liora-Nord.png) · [Kranichtor](../../captures/mvp/M09/region/stadt/Liora-Sued.png) · [Farntor](../../captures/mvp/M09/region/stadt/Liora-Ost.png)

[Der Rundgang im Film](../../captures/mvp/M09/region/stadt/VierTore.mp4) zeigt die zweite von zwei Runden. Mit der Spielsimulation, 32 Laufzielen und dem normalen Klickweg einmal 338,30 und einmal 338,04 Meter von der Marktbrücke aus. Für diese Aufnahme stehen die Felder leer, die Kamera zoomt behutsam und die Bedienoberfläche ist ausgeblendet. In Solo sitzt die normale Spielkamera auf derselben Karte. Der Rundgang versetzt Liora nur vor dem ersten Schritt. [Hinweg](../../captures/mvp/M09/region/stadt/Hinweg.log) · [Rückweg](../../captures/mvp/M09/region/stadt/Rueckweg.log)

M öffnet die regionale Karte mit Hausplan, Toren und Umland. Unter Fernwege bleibt die alte Strecke erreichbar. Ein Ort lässt sich auf der Karte anklicken, mit einer Nadel versehen und erneut auswählen, um sie zu lösen. Die Nadel markiert den Ort. Ivens Fähigkeit zum Zeichnen eines Wegs bleibt eine eigene Hilfe. Die Übersicht enthält bereits den Entwurf der Landschaft und Türen, an denen noch gearbeitet wird.

`./catallaxy test`, der Netzwerktest auf der lokalen Schnittstelle und der Kartenwechsel zur Gießerei liefen durch. Drei Prüfläufe von `--country --sights --vale-scenes --vale-paper` mit jeweils 64 Prüfungen bei 85, 100 und 115 Prozent UI-Größe. `tests/auen.py` spielte Sera im regulären Menü mit einem frischen lokalen Profil. [Die Markierung am Haus der Pegel](../../captures/mvp/M09/region/stadt/Weiter.png) blieb nach Verlassen und Rückkehr exakt am Eingang, nach dem Entfernen war sie aus dem Speicherstand verschwunden.

## R1.3 · Alle acht Häuser

[Der Rundgang und das Fotoalbum](../../captures/mvp/M09/region/haeuser/Rundgang.md) · [Liora und Iven in der Mühle](../../captures/mvp/M09/region/haeuser/ZuZweit.png)

Rechtsklick auf die Haustür oder V davor führt über die Schwelle. Fenster, Wand, Türen und Möbel haben dieselben Maße in der Spielwelt und im Bild. Besucher heben das Dach jeweils für sich. Beim Verlassen kehrt die vorige Kameragröße zurück. Die Einwohner begrüßen Gäste, wenden sich ihnen zu und reden auf Wunsch. Je zwei Themen mit Bezug zu einem Ort, pro Figur gespeicherte Bekanntschaften und Hilfe bei Yuna. Tessa hat eine Spur im Mehl entdeckt. Draußen tragen die Häuser die Werkzeichen ihrer Bewohner.

Die Wegprobe lief vom Markt über 308,08 Meter zu Fuß in alle acht Häuser. Die zweite Spielfigur steht bei besetztem Ankunftspunkt seitlich im Zimmer. Die Prüfung kontrolliert 482 Laufwege, 3.622 weitere Versuche von wechselnden Standpunkten, Wände, Boden, Türrahmen und 16 gemeinsame Durchgänge mit Fenna, Luchs und Iven. Beim ersten Speichern einer Bekanntschaft kollidierte die Hausnummer mit dem eindeutigen Journaleintrag. Der Eintrag bekommt jetzt immer seine eigene Nummer. Der Küchendienst prüft Raum, Gesundheit und Gefahr auf der Weltseite. Weitere Angebote in der Nähe bleiben über die untere Zeile erreichbar. Netzwerkformat 13.

Die beiden regulären Fenster in `tests/haeuser.py` haben die Mühle gemeinsam betreten, Tessa besucht, eine Nadel gesetzt und die Rückkehr nach erneutem Beitritt und nach dem Neustart der Welt geprüft. Im ersten Durchlauf standen die Figuren übereinander. Die Wiederholung prüft ihren Abstand. Alle 16 Hinweise öffnen bei drei Menügrößen eine Karte mit begehbarem Ziel. `./catallaxy test` und der lokale Netzwerktest liefen durch. Die Hinweise beschreiben auch Tiere und Ziele, die erst in R1.4 bis R1.7 kommen.

## R1.4a · Apfelstieg und Felskante

[Vor dem Apfeltor](../../captures/mvp/M09/region/apfelstieg/Sera-Stieg.png) · [Alte Kelter](../../captures/mvp/M09/region/apfelstieg/Sera-Kelter.png) · [Honigterrassen](../../captures/mvp/M09/region/apfelstieg/Sera-Kuppeln.png) · [Langes Feld](../../captures/mvp/M09/region/apfelstieg/Sera-Bruch.png) · [Westlicher Rand](../../captures/mvp/M09/region/apfelstieg/Sera-Wall.png).

An der Poststraße stehen gestaffelte Trockenmauern, Apfelwagen und zwölf Varianten knorriger Obstbäume. Eine eigene Spindel dreht den Arm der Kelter und senkt den Stempel in den Korb. Die drei Anschläge zitieren die Gläser der Wegwarte. Blüten fliegen von den Kronen, Halme weichen zurück, Richtung und Lautstärke der Bienenstöcke ändern sich beim Vorbeigehen. Der obere Rand folgt der Landvermessung. Die hohen Körper bieten Deckung, hinter den niedrigen wird das Zielen nicht blockiert.

Die Daten der Fundamente gelten für Zeichnung, Sicht, Laufprüfung und das Freihalten des Weges. Die erste Probe entdeckte sechs Überschneidungen. Nach dem Verschieben der Fundamente sind die Straßen zusätzlich mit ihren halben Breiten und 41 cm Randzugabe gegen die neuen Hindernisse geprüft. `--vale` über 20.623 Punkte und 72 Laufwege, 151 weitere Wegbeschreibungen, `./catallaxy test` und 15 Aufnahmen mit `--country --sights --hero Sera --farms --postcard --fixed-eye` erfolgreich. [358,25 m am Stück](../../captures/mvp/M09/region/apfelstieg/Ernteweg.log) vom Apfeltor über beide Imkereien, Kelter und Stege durchs Kranichtor. Die westlichen Tiere und Funde kommen in R1.5 und R1.6.

## R1.4b · Die Wasserleitung am Quellbruch

[Quelltor](../../captures/mvp/M09/region/quellbruch/Sera-Tor.png) · [Kreuzung unter drei Bögen](../../captures/mvp/M09/region/quellbruch/Sera-Zweiter.png) · [Weiße Kaskaden](../../captures/mvp/M09/region/quellbruch/Sera-Fels.png) · [Gebrochener Zulauf](../../captures/mvp/M09/region/quellbruch/Sera-See.png) · [Scherbenhof](../../captures/mvp/M09/region/quellbruch/Sera-Hof.png)

Vom Tor führt eine alte Leitung über die Waldstraße unter drei Gewölben hindurch. Vier der 15 Spannweiten sind gebrochen. Helle Kalkwände, dunkle Tannen, doppelte Fischspeier, der Wasserfall mit Pegelstein und die goldenen Ringe des Scherbenhofes. Die unterbrochene Wasserleitung, die Papierfische und der umgedrehte Glockenkelch sind Hinweise auf den See. Am Zulauf steigen die Tropfen zu den Köpfen hinauf. In der Nische antworten die Töne der Pressspindel. Der Abstieg selbst öffnet mit R1.7.

Beim ersten Durchgang verdeckte ein Rest des Aquädukts den rechten Speier. Dessen Auflage steht jetzt weiter östlich. Nach einer Korrektur des Namens einer Shader-Variablen sind die Bildprüfungen ohne Fehler durchgelaufen. `--country --sights --hero Sera --source --postcard --fixed-eye` hat 18 Ansichten geliefert. `./catallaxy test` erfolgreich, 597 Prüfungen der Laufkarte und 151 weitere Wegbeschreibungen. [353,59 m ohne Versetzen der Figur](../../captures/mvp/M09/region/quellbruch/Wasserweg.log) mit `--country --sights --hero Liora --source-walk --stroll --postcard --season 0` über die beiden Flussarme und am Forst entlang durchs Farntor zurück.

## R1.4c · Seidenschilf und Kranichkai

[78 Sekunden am Wasser](../../captures/mvp/M09/region/seidenschilf/Kranichkai.mp4) · [Halbes Rad](../../captures/mvp/M09/region/seidenschilf/Iven-Rad.png) · [Blüteninsel am Tag](../../captures/mvp/M09/region/seidenschilf/Iven-Insel.png) und [bei Nacht](../../captures/mvp/M09/region/seidenschilf/Iven-Bluete.png) · [Kranichkai](../../captures/mvp/M09/region/seidenschilf/Hafen.png) · [Mondspur](../../captures/mvp/M09/region/seidenschilf/Mond.png)

Elf unterschiedlich eingeschnittene Seen und Altarme, vier Boote mit eigenem Tiefgang und elf Stegabschnitte. Der letzte reicht über die Küstenlinie hinaus. Die neue [Karte](../../captures/mvp/M09/region/Glockenauen.png) folgt den Uferlinien und der Landungsbrücke. Wasserverlauf, Tiefen und Spielerposition bestimmen Schilf, Sprühnebel, Seerosen und Leuchtkäfer. Der Korb schwenkt mit dem Kran und das Seil folgt dem Kopf. Im Westen hängt die Weide über dem Wasser, am Ostufer markieren die Speichen des halben Rads die Havarie.

Die erste Prüfung fand Wasser am Ende des Stegs und Reusen auf der Kurve zum Sommerpfad. Beide korrigiert, 643 Prüfungen, 74 Fahrtrichtungen und 20.687 Straßenpunkte, 151 weitere Wegbeschreibungen, `./catallaxy test` erfolgreich. Zwei Serien à 19 Bilder mit `--country --sights --hero Iven --marsh --fixed-eye --postcard` bei Tageslicht und bei Nacht. Auf der [Westrunde](../../captures/mvp/M09/region/seidenschilf/Westrunde.log) blieben drei Möwen in Reichweite. Beim zweiten Durchgang [über beide Enden des Stegs](../../captures/mvp/M09/region/seidenschilf/BeideSeiten.log) sind alle vier [aufgeflogen](../../captures/mvp/M09/region/seidenschilf/Möwen.png) und gelandet. Iven lief mit `--country --sights --hero Iven --stroll --postcard --marsh-walk --season 9850` 389,55 m vom Süden über das Wrack, den Kai und die Blüteninsel in den Westen der Stadt. Die Vögel auf den Pfosten sind friedlich. Die Jagd im Schilf folgt mit R1.5.

## R1.4d · Farnlichtung und Waldrand

Die Landstraße erreicht über eine intakte Brücke den Weidenkönig und den bisherigen Flüsterforst. Südlich davon geht der schmalere Weg quer [durch einen morschen Stamm](../../captures/mvp/M09/region/farnlichtung/Kael-Innen.png) zum [Wurzelbruch](../../captures/mvp/M09/region/farnlichtung/Kael-Ruine.png). Im Norden klingt der [Gezeitenschrein](../../captures/mvp/M09/region/farnlichtung/Kael-Schrein.png) im Wind. Neu sind auch angeschwemmte Stämme, Kupferfarn, Schichtkanten und überhängende Weiden. Im Kampf legt sich der hohe Farn flach. Der Feldweg ist auf beiden Seiten des Abbruchs von der Straße aus erreichbar. Das alte Paar von Ankerpunkten an der Schlucht bleibt frei.

Die ersten Wegeproben fanden Konflikte mit zwei Stümpfen und Engstellen entlang des Uferwegs und der Zufahrten. Nach der Korrektur stehen in der [Prüfung der Wege](../../captures/mvp/M09/region/farnlichtung/Straßen.log) 36 Linien, 21.765 Punkte und 76 Fahrtrichtungen. `./catallaxy test` erfolgreich, 18 Kamerabilder über `--country --sights --hero Kael --ferns --fixed-eye --postcard`. Die Kamera ist auf dem [Hinweg](../../captures/mvp/M09/region/farnlichtung/Hinweg.log) und [Rückweg](../../captures/mvp/M09/region/farnlichtung/Rückweg.log) mit `--country --sights --hero Kael --stroll --postcard --fern-walk` und zusätzlich `--reverse` über je 40 Ziele mitgelaufen. Hin 406,05 m, zurück 406,04 m. Diese beiden Läufe prüfen den Weg, die Bilder den letzten Stand des Bewuchses. In allen vier Richtungen fehlen noch Teile der Tierwelt und die persönlichen Funde.

## R1.5 · Die Tierwelt der Glockenauen

[Film mit allen vier Jagden](../../captures/mvp/M09/region/tiere/VierSpuren.mp4) · [Vergleich Stehen und Ausweichen](../../captures/mvp/M09/region/tiere/Arten.log) · [Die erste Jagd im Spiel](../../captures/mvp/M09/region/tiere/Jagd.png)

58 zusätzliche Reviere für den West-, Nord-, Süd- und Ostweg. Die Provinz startet mit 92 Tieren. Ein Teil der Tiere wehrt sich erst, wenn jemand angreift. Der erste ruhige Blick genügt für den Eintrag im Feldbuch. Mit **N** und „Zum Revier“ geht es zur Region und zur persönlichen Markierung. Die neue Bewegung, die vier Körper und acht Klangereignisse sind auch in der gemeinsamen Welt enthalten. Damit ein alter Client keine unsichtbaren Angreifer bekommt, erwarten die Fenster und der Weltprozess Protokoll 14. Bestehende Arten haben ihre bisherigen Nummern behalten.

| Art | Abwehr | Beobachtung im Feld |
| --- | --- | --- |
| [Mosthummel](../../captures/mvp/M09/region/tiere/Kael-Bumble-near-82.png) | Zur Seite und hinter die Flügel | Die Blüte biegt sich, die Pollenbeutel werden schwer |
| [Korbkeiler](../../captures/mvp/M09/region/tiere/Kael-Boar-near-8.png) | Die Kurve schneiden | Er scharrt, läuft einen Bogen und verliert drei Äpfel |
| [Porzellankrebs](../../captures/mvp/M09/region/tiere/Kael-Crab-near-8.png) | Zwischen die Scheren, dann die Naht angreifen | Er sortiert Scherben. Die Seite mit der Lücke wechselt |
| [Laternenschnabel](../../captures/mvp/M09/region/tiere/Kael-Heron-near-8.png) | Erst den einen Stich, dann den zweiten auslaufen | Die Kehlleuchte verrät die Richtung |

`dotnet run -c Release --project tests -- --lowland` prüft die Nester samt Patrouillen über eine volle Periode und die Jagden am Originalort. Drei Reviere sind nach dieser Probe versetzt worden. Eine Lücke neben dem Scherbenhaufen war vom Ziel aus nicht erreichbar. Beim Ansetzen prüft der Krebs nun den Weg. Kael nahm im Stand 76, 117, 114 und 166 Schaden. Mit richtiger Bewegung gelangen alle vier Jagden ohne Lebensverlust. Im Film laufen diese vier Versuche einzeln mit `--study Bumble`, `Boar`, `Crab` und `Heron` sowie `--hunt-film --length 502`. Die Kamerafahrt und die reduzierte Oberfläche sind Teil der Aufnahme.

`./catallaxy test` und [lokaler Netzwerktest](../../captures/mvp/M09/region/tiere/Netz.log) erfolgreich. `--country --sights --vale-scenes --field-paper` mit einem gefüllten Buch prüft 16 Arten, acht Zielpunkte und das Entfernen jeder Nadel in drei Menügrößen. Für den [Fenstertest](../../captures/mvp/M09/region/tiere/Fenstertest.log) hat `tests/jagd.py` ein leeres Profil verwendet. Liora ging vom Markt westwärts, kämpfte mit A, nahm die [Mosthummel](../../captures/mvp/M09/region/tiere/Eintrag.png) ins Feldbuch auf und setzte die [Nadel am zweiten Revier](../../captures/mvp/M09/region/tiere/Ziel.png). In der ersten Kartenansicht konnte eine unter der Maus liegende Zeile das gewählte Ziel überdecken. Nach der Korrektur zeigt die Karte das Ziel der Nadel und die Vorschau getrennt. Beim [Neustart](../../captures/mvp/M09/region/tiere/Wiedersehen.png) waren Jagd, Eintrag, 15 EP und Nadel noch da. Das Aufheben der ersten Beute folgt in R1.6.

## R1.6 · Was eine Jagd hinterlässt

[Andenken und Perlen](../region/FUNDE.md) · [30 Sekunden vom Markt zur Honigperle und heim in die Mühle](../../captures/mvp/M09/region/funde/Sonnenwachs.mp4) · [Wegprotokoll](../../captures/mvp/M09/region/funde/Spaziergang.log)

Die acht Arten der Auen hinterlassen persönliche Beute. Der erste Fund wird getragen. Jeder weitere wird mit seiner Herkunft sichtbar, ein Wiederholungsfund erhöht den Zähler. Die Welt prüft die Beteiligung und speichert Beute und Erfahrung zusammen. Auch mehrere Besiegte im selben Schritt sind möglich. Eine eingesetzte Perle ruft einen kleinen, animierten Tiergeist. Er ist in der gemeinsamen Welt sichtbar und zieht sich im Kampf zurück. Er hat weder Ziele noch Kollision oder einen Eintrag in der Kampfsimulation. Im PvP ruhen beide Plätze. Mit **I** oder dem Bild am linken oberen Rand öffnet sich der Beutel. Alle acht Häuser haben ein neues Gespräch zu einem ihrer Fundstücke.

- [Zwei Fenster und Neustart](../../captures/mvp/M09/region/funde/rloot1.log) mit `python3 tests/funde.py <neuer Ordner>`. Liora jagt am Apfeltor und Sera bleibt in der Stadt. Erst lädt Liora Sera über H ein. Beide finden Sonnenwachs, beide ändern die Ausrüstung. Nach dem Neustart der Welt und beider Beitritte sind die unterschiedlichen Belegungen erhalten.
- [Prüfungen](../../captures/mvp/M09/region/funde/Prüfung.log) mit `--finds` im Testprojekt. Alter Spielstand, eigener Tastentausch, Weg, Wasser, Heilung, leises Gehen, Perlen, unerlaubte Auswahl, Gruppenreichweite, Zuschauer und Duell. `--bag-paper` mit einem gefüllten Beutel prüft alle Schaltflächen bei drei Menügrößen. `--wisp-test` zeigt alle acht kleinen Tiere beim Stehen, Reisen und Rasten. Der [Besuch bei Tessa](../../captures/mvp/M09/region/funde/Mühle.png) stammt aus `--rooms --host-test --show-find` bei 115 Prozent. Gesamtlauf `./catallaxy test` und [Netztest](../../captures/mvp/M09/region/funde/lootsock.log) mit Version 15 erfolgreich.
- Für den Film beginnt die Kamera mit `--country --sights --hero Liora --vale-scenes --wax-walk --season 0` bei einer neuen Figur. Vorgegebene Eingaben und eine fahrende Kamera. Beute und Gegner folgen den normalen Regeln. Die zweite Hummel hinterließ die Perle, nach 80,56 Metern hatte Tessa das Wachs gesehen. 1842 Bilder mit Ton bei 60 Bildern pro Sekunde.

## R1.7 · Der hängende See

[Entwurf und Einstieg](../region/SEE.md) · [Einzelreise mit Ton](../../captures/mvp/M09/region/see/DieZweiteGlocke.mp4) · [Zwei Fenster ab dem Markt](../../captures/mvp/M09/region/see/ZuZweit.mp4) · [Belege und Bilder](../../captures/mvp/M09/region/see/Bericht.md)

Durch das Quelltor und den letzten Bogen hinunter. Die Wasserkarte, die Lauffläche, die Sicht und die Figuren im selben Weltprozess folgen dem Wasserstand. Die kleine Glocke im Garten weckt die Stufen, der trockene Weg bleibt offen. Die Schalen können nacheinander oder zugleich gelöst werden. Ein offener Wasserlauf bleibt erhalten, wenn die andere Seite misslingt. Hinter dem Vorhang findet man Tessas Papierfisch. An der Glocke im Norden begegnet die Gruppe Iria. Ein Sturz im Gewölbe führt auf einen trockenen Absatz. Erst der letzte beabsichtigte Ausstieg leert die Anlage. Die zweite Glocke und Tilli werden als persönliche Beute gespeichert.

1. `./catallaxy test` mit 37.421 Bodenproben, 30 Prüfungen des Wasserstands und zwei vollständigen Erkundungen über die Spielbefehle. Ein Gast, ein Neustart und eine durch den Kampf unterbrochene Erkundung werden getrennt geprüft. `--network` mit Protokoll 16 erfolgreich.
2. Die [Aufnahme mit Liora](../../captures/mvp/M09/region/see/DieZweiteGlocke.log) beginnt am oberen Eingang. 420,7 Meter, zwei Atempausen, Heimkehr ohne Lebensverlust. 6.235 Bilder, Tonspitze bei −9,0 dB. Die Karte und der Beutel wurden mit zwei Wasserständen in drei Größen geprüft. 132 Prüfungen. Weitere 89 für das Feldbuch, 17 Arten und neun Kartenverweise.
3. Zwei getrennte Spielclients, Kael und Iven, bilden durch Einladung eine Gruppe und laufen vom Markt über den Quellbruch in die Höhle. Kael verfehlt den ersten Impuls. Iven öffnet den Ostflügel. Nach dem gemeinsamen Kampf und dem Weg über den Überlauf stehen in beiden gespeicherten Beuteln genau eine Glocke und eine Klangperle. 6.042 Zustandsübertragungen, keine abgelehnte Eingabe. [Weltprotokoll](../../captures/mvp/M09/region/see/welt.log)
4. Im normalen Spielfenster kam eine Interaktion zuerst knapp vor der bestätigten Ankunft. Der rechte Mausklick wartet jetzt, bis auch der letzte Weltzustand Nähe und freie Sicht meldet. Der folgende Versuch ab der Charakterwahl erreichte den Garten und lud den Spielstand nach dem Neustart beim Papierfisch mit angehobener Treppe.

### R1.8a · Die Reise und das Gedächtnis der Karte · 21. Dezember

Ein leeres Profil aus der Auswahl bis zum Überlauf. Mit richtigen Rechtsklicks gelaufen, hinter dem Wasserfall nach einem Neustart weitergespielt, im Westen einmal danebengelegen, mit normalen Angriffen gewonnen, nach einem zweiten Neustart am Mühlrad abgekürzt und durch den Schacht ins Freie. [Fensterprobe](../../captures/mvp/M09/region/reise/Fenster.log)

- Bei einem Stau der Festplatte wartete der Weltprozess bis zu vier Sekunden in SQLite. Die Reiseereignisse gehen jetzt mit dem Spielstand in derselben Transaktion an einen Hintergrundschreiber. Ein Licht zeigt an, solange das Sichern aussteht. Schließen wartet auf die Bestätigung. Bei einem Abbruch zählt der letzte bestätigte Stand. Die Bewegung läuft mit höchstens neun unbestätigten Schritten voraus. Das Ziel bleibt bis zur Ankunft in der Welt erhalten.
- [Speicherprobe](../../captures/mvp/M09/region/reise/Speicher.log) mit absichtlich unterbrochener Transaktion, 292 Schritten bei angehaltenem Schreiben und anschließendem Beenden. [Netzprobe](../../captures/mvp/M09/region/reise/Netz.log) mit 310 übertragenen Befehlen. Keine Verwechslung der Profile.
- **M → Entdeckungen** hat [acht Seitenwege](../../captures/mvp/M09/region/reise/Liora-Entdeckungen.png), [drei Erinnerungen unter dem Berg](../../captures/mvp/M09/region/reise/Liora-Seegeschichten.png) und die bisherigen Fernwege. Das Glasauge erkennt die neuen Orte. Ein Eintrag führt zum Kartenpunkt. Hinweise am unteren Rand beziehen sich auf den tatsächlichen Ort, die Beute und die bisherigen Begegnungen. [51 Prüfungen für die Einträge, 726 für das Wegenetz, je 99 für drei Schriftgrößen.](../../captures/mvp/M09/region/reise/Erkundung.log)
- Der erste Lauf in 1080p zeigte einen Stillstand von fast einer Sekunde am Bogen. Der Aufbau beginnt jetzt am Nordweg. Die Umgebung der Mühle bleibt für den Überlauf erhalten. Die nächsten Messungen müssen auch die Startphase und die Zeit zwischen tatsächlich gezeichneten Bildern abdecken.

### R1.8b · Anschluss im Osten und Anreise · 21. Dezember

Auf dem [Waldrand](../../captures/mvp/M09/region/reise/Liora-Waldrand.png) geht die Karte an der gleichen Stelle zu den Fernwegen und zurück. Die [Anleitung zum Erweitern](../region/ERWEITERN.md) beschreibt den Landweg, seine Grenzen und den Versuch mit einem neuen Tal. Alle 84.162 zuvor begehbaren Meterpunkte sind weiterhin erreichbar. 60 Prüfungen zum Anbau und je 106 Prüfungen der Oberfläche bei drei Schriftgrößen. [Protokoll](../../captures/mvp/M09/region/reise/Erweiterung.log)

- Die [Anreisekarte](../../captures/mvp/M09/region/reise/Anreise.png) zeigt den Fortschritt beim Bau der Welt. Die lokale Welt startet parallel. Die Innenräume werden vor dem ersten Schritt eingerichtet. Die Vorbereitung der Musik und der Baumkronen läuft im Hintergrund. Alle 152 ausgegebenen Klangdateien sind mit denen vor der Umstellung bytegleich.
- [Abbruch im ersten Schritt per Esc und im sechsten Schritt per Klick](../../captures/mvp/M09/region/reise/Anreise.log). Sera reist anschließend zweimal auf demselben Platz an. Vier sauber beendete Weltprozesse. Auch Wiederverbindung nach Verbindungsverlust, doppelter Beitritt, belegter Spielstand, beschädigte Testwelt und beschädigtes Profil geprüft. Befehle in [anreise.py](../../tests/anreise.py) und [fenster.py](../../tests/fenster.py).
- `./catallaxy test` mit acht Bewegungssätzen und `--network` mit Protokoll 16 erfolgreich. Die gemessenen Startzeiten schwanken mit der Systemlast. Für die Schlussmessung sind Anreise und laufendes Spiel getrennt zu betrachten.

### Weite und Licht · 22. Dezember

**Kamera.** `game/Play/Sight.cs` ersetzt die Parallelansicht im ganzen Spiel durch eine perspektivische Linse mit 45 Grad. `Span` ist die Bildhöhe in Metern an den Füßen der eigenen Figur, das Mausrad reicht von 7 bis 34. Beim Erkunden steht die Linse flach, im Kampf hebt sie sich und geht 24 % weiter weg. Klickflächen und Trefferkreise rechnen mit der Tiefe (`ScaleAt`, `Point`).

**Duellarena.** `sim/Play/Court.cs`, 50 × 34 m statt 30 × 18 m, punktsymmetrisch mit zehn Mauern und einer Furt. Mauern halten Schritte, Sicht und Geschosse auf, die Furt macht nass und lässt sich einfrieren. Bots laufen um Mauern herum und suchen, wen sie aus den Augen verlieren.

**Bild.** Renderer Forward+ statt Mobile. `game/Daylight.cs` hält Himmel, Dunst, Umgebungsschatten und AgX, `game/Forest.cs` alle Bäume, Büsche, Gräser und Blumen, beides gemeinsam für Welt, Grauwacht, Arenen und Übungshof. Die gemalten Bäume und Schattenkarten sind entfernt. `glade.gdshaderinc` bestimmt Wiese, Erde, Schnee und Wasser je Region. `game/Play/Meadow.cs` pflanzt das offene Land. Südlich von Wegen und Orten stehen im Forst und auf dem Grat weniger Bäume, damit die Sicht frei bleibt. Stein, Getreide, Farn und Schilf stehen im Licht. Fernsicht am Grat, Lava, Gießereiboden und der hängende See behalten ihre eigenen Shader.

**Geprüft.** 59 Testgruppen, Zauberprüfungen für Thessa und Nyra, Wegsteine mit 54 Klickproben, Skillkarten, Tastentest, Weltstart, über 100 Ortsbilder, dazu Nacht und Nebel. Balance mit je 180 Duellen: 25 von 36 Paarungen liegen bei 35 bis 65 %. Grafikzeit bei 1920 × 1080 auf höchster Stufe 6,7 bis 8,0 ms in Lichtung, Forst, Obstgarten und Stadt (RTX 4070 Laptop, wenige Messbilder). Große Bauwerke, Felskanten, Boote und Hängebrücken entstehen im Hintergrund (`Raise`/`Settle` in `Fieldworks.cs`), der Hauptfaden hängt sie nur ein, eines pro Bild. Tierarten werden beim Laden einmal vorbereitet, neue Figuren außerhalb der Sicht erscheinen eine pro Schritt. Gemessen im echten Weltstart mit `--promenade east` vom Marktplatz in den Forst: Einhängen höchstens 10 ms, vorher bis 28 ms am Stück. Offen: der erste Laufbefehl (20 bis 28 ms, einmalig), einzelne Tiere und Speicherbereinigung (meist unter 15 ms, einmal 32 ms bei stark belastetem Rechner). Bildrate am echten Monitor nicht gemessen.

### R1 · Zwischenstand zur Bildruhe · 21. Dezember

Der erste Vergleich mit Nyra führt mit 19 normalen Rechtsklicks über die Marktbrücke und durch die Nord-Süd-Gasse. Im gepushten Regionsstand blieb die Kamera bei 1.136 von 2.434 Bildwechseln auf den geraden Abschnitten stehen. Nach der Trennung von Bewegung und Bildausgabe waren es in einem vergleichbaren Lauf 0 von 2.441. Beide liefen auf der RTX 4070 Laptop bei 2560 × 1600 und maximal 165 Bildern/s auf einer privaten virtuellen Anzeige. Die Messung belegt die Bewegung im Spiel, nicht die tatsächliche Ausgabe auf dem Laptop-Panel. Unter Last sind längere Pausen weiterhin messbar.

Die Welt entscheidet unverändert mit 60 Schritten pro Sekunde. Die Anzeige interpoliert dazwischen, fängt kurze Korrekturen beim Gehen ab und setzt bei Ortswechseln neu an. Im Weltmodus wird bei mehr als 75 Hz und aktiver Standardsynchronisation die Bildrate an die gemeldete Frequenz bis maximal 240 Hz angepasst und VSync abgeschaltet. Beim Verlassen wird die alte Einstellung wiederhergestellt. Glockenklänge und Shader werden vorbereitet. Boden und Felswände entstehen in begrenzten Arbeitsaufträgen, die Szenenknoten bleiben im Hauptthread.

Für einen neuen Vergleich mit einem eigenen leeren Testprofil das gebaute Spiel mit den Spielargumenten `--solo --port 0 --hero Nyra --alone --promenade --frame-log /tmp/catallaxy-lauf.csv` starten. Die Spalten `leg`, `cx/cy`, `hx/hy`, `hx_sim/hy_sim` und `fraction` erfassen Wegabschnitt, Kamera, sichtbare und simulierte Position und den Bruchteil des Simulationsschritts. Der Test `--footfall` deckt acht Bildraten, Korrekturen und Sprünge ab. Für den normalen Start bleibt es bei `./catallaxy`.

Bei der Fortsetzung zuerst die wiederholte Erzeugung gleicher Tiermodelle und die ungleichmäßigen Wartezeiten bei der Bildausgabe untersuchen. Anschließend den normalen Start, die Anreise, die Kamerafahrt und die Reise vom Markt zum See und zurück erneut testen. Die Optimierung ist noch offen.

## Nyra, dritte Fassung: Schatten und Haken

Zehn aktive und vier passive Skills, acht Plätze auf QWER und ASDF, Belegung per Ziehen aus dem Skillbaum. Regeln in `sim/Combat/{Nyra,Sheet}.cs`, Gegenspieler in `sim/Play/NightPath.cs`, Figur in `art/heroes/{night,moves}.py` (`art/heroes/bake.sh Nyra`), Effekte in `game/Play/NightArt.cs`, Anzeige in `NightHud.cs` und `SkillTree.cs`. Zielflächen aller Klassen zeichnen `RuneVfx.cs` und `seal.gdshader`.

Prüfen: `--train --hero Nyra --night-check --rank 1|4|7|10 --from <Schritt> --until <Schritt> --trace <Ordner>`. `--solo --hero Nyra --learn-check` lernt einen Punkt über den Server und braucht einen Spielstand mit freiem Skillpunkt.

Der Landepunkt des Hakens steht seit dem 22.12.2026 mit dem Tastendruck fest (`Bare`, `Arrive`), ein zweiter Druck im Flug lenkt um. `HookPromise` in `tests/ShadowChecks.cs` vergleicht 600 Haken mit ihrer Anzeige. Danach verschob sich Kael gegen Nyra auf 84 % und Nyra gegen Thessa auf 95 %, die übrigen Paarungen um höchstens 6 Punkte. Die folgenden Zahlen sind von davor. Das Zielbild für beide Champions steht in [MEISTERKLASSE.md](MEISTERKLASSE.md).

`--balance <Ordner> 0 20 ref` mit 360 Duellen je Paarung: Kael schlägt Nyra in 73 %, Iven 43 %, Liora 37 %, Sera 36 %, Orren 48 %. Nyra schlägt Fenna in 48 %, Tamo 56 % und Thessa 98 %. 27 von 36 Paarungen liegen zwischen 35 und 65 %. Bei Nyra und Thessa ändern die drei Vorlagen nichts, dort sind weniger Duelle wirklich verschieden. `--nyra-skill`: Der geübte Bot schlägt den Tastendrücker mit derselben Nyra in 78 % von 120 Duellen. Die Zahlen in BALANCE.md stammen von der alten Nyra.

**Bogenwurf, Spiegelgang und Anker (23.12.2026).** Alle Werte stehen in `sim/Combat/NightTable.cs`. Q und W lassen sich halten (`Gather`, `Hurry`): Die gehaltene Zeit zählt als Ausholen, ein kurzer Druck wird höchstens um die Dauer des Tastendrucks später. `Curve` und `Flight` rechnen Flugbahn und Vorschau gemeinsam. Der Spiegelschatten ist ein Schattenfeld mit `Sort=1` um `Unit.Anchor`. Eigene Klingen und der Schatten halten den Faden (`Anchored`, `Snag.Blade`, `Snag.Shade`). Netzprotokoll 21, Spielstände bleiben gültig.

`Arcs`, `Mirrors`, `Anchorage` und `NightNumbers` in `tests/ShadowChecks.cs` prüfen 400 Bogenwürfe gegen ihre Vorschau, den Spiegelpunkt, die Anker und die Leitplanken der Tabelle. Im Spiel laufen die neuen Fälle mit `--night-check --from 699 --until 884`.

`--balance <Ordner> 0 20 ref Nyra` mit 360 Duellen je Paarung: Kael schlägt Nyra in 85 %, Iven 47 %, Liora 38 %, Sera 33 %, Orren 49 %. Nyra schlägt Fenna in 42 %, Tamo 61 % und Thessa 95 %. `--nyra-skill` mit 120 Duellen: 73 % im Spiegelduell. Offen: Kael und Thessa, 4v4 nicht gemessen, kein Mensch hat die neuen Griffe gespielt.

**Mondsturz neu.** Der Kreis folgt dem Zeiger 21 Schritte (`Seek`), steht dann 30 Schritte still. `Answering` liefert Klingen und Schatten, die mit zuschlagen; Regeln, Vorschau und Bodenmarken fragen dieselbe Funktion. Zahlen in `NightTable.cs`. Die Hinrichtungsmarke sieht jetzt auch das Opfer. Im Spiel: `--night-check --from 890 --until 1000`.

`--balance <Ordner> 0 10 ref Nyra` mit 180 Duellen je Paarung: Nyra gewinnt gegen Thessa 95 %, Liora 73 %, Sera 68 %, Tamo 65 %, Iven 60 %, Orren 55 %, Fenna 37 % und Kael 22 %. `--nyra-skill`: 77 % im Spiegelduell.

## Thessa, neunte Klasse

Regeln in `sim/Combat/{Thessa,ElementBook,Sheet}.cs`, Gegenspieler in `sim/Play/ElementPath.cs`, Tests in `tests/ElementChecks.cs`. Effekte in `game/Play/{ElementArt,ElementBrush}.cs` mit `puff`, `element`, `rubble` und `dusk.gdshader`, Anzeige in `ElementHud.cs`. Figur in `art/heroes/{thessa,elements}.py`, gebacken mit `art/heroes/bake.sh Thessa`.

Prüfen: `--train --hero Thessa --element-check --rank 1|5|10 --from <Schritt> --until <Schritt> --trace <Ordner>` wirkt jeden Skill getippt und gehalten über echte Tasten und fotografiert ihn. `dotnet tests/bin/Release/net10.0/Tests.dll --mage` spielt zwei Proben mit Bots: Duell gegen Nyra und Kael, drei Monster allein.

**Zweite Fassung.** Zwölf aktive und vier passive Zauber. Neu sind Feuerwand, Blitzschlag, Sog und Eishülle, Steinwall und Felsbruch sind getrennt. Kontrollstufen und Mauern gelten für alle Klassen (`sim/Combat/Footing.cs`), Sphären in `sim/Combat/Orbs.cs`. Offen: Bruchbalken für Bosse, neuer Weltenklang.

**Dritte Fassung.** Quell mit Strahl, Steinring, Sphären mit drei Wegen, Frieren durch Luft und der lenkbare Blitz (`sim/Combat/Current.cs`). Alle Zahlen in `sim/Combat/MageTable.cs`. Gespielt hat es noch kein Mensch.

**Politur vom 23.12.2026.** Eigene Bewegungen für geworfene Lanze, Strahl, Ring ziehen und brechen, Trinken und Entladen, dazu Haltebewegungen je Element (`art/heroes/elements.py`). Der Druck zum Entladen hat eine eigene Geste (`Puppet.Snap`). Getroffene reiten auf der Wassersäule (`Launch`, `Crest`). Feuer, Blitz und Eis werfen Licht auf Boden und Figuren: acht Lampen ohne Schatten in `ElementBrush`. Boden- und Porzellan-Shader rechnen solche Lampen getrennt vom Sonnenlicht. Kampfregeln und Werte sind unverändert. `--element-check --film` fotografiert jeden dritten Schritt.

`--balance <Ordner> 0 20 ref`: Thessa gewinnt gegen Tamo 85 %, Fenna 69 %, Kael 66 %, Liora 64 %, Sera 51 %, Orren 49 %, Iven 44 % und Nyra 13 %. 4v4 ist nicht gemessen. Der Bot trägt die Eishülle nicht auf der Leiste und lenkt den Blitz kaum.

**Weltenklang neu.** `Choir` in `Thessa.cs` sammelt alles Eigene im Kreis, `Sound` lässt es nach 72 Schritten zugleich losbrechen. Jedes Element zählt je Gegner einmal, `ChordCap` begrenzt die Summe. Im Spiel: `--element-check --from 1590 --until 1720`. Mit 180 Duellen je Paarung gewinnt Thessa gegen Tamo 88 %, Kael 75 %, Liora 63 %, Fenna 63 %, Orren 52 %, Sera 48 %, Iven 22 % und Nyra 5 %. Offen: Nyra und Iven gegen Thessa, 4v4 ist nicht gemessen.

## Protokollvorlage

Für jede Etappe den Status offen, aktiv, blockiert oder geprüft verwenden. Ein Teilnachweis genügt nicht für geprüft.

| Feld | Eintrag |
| --- | --- |
| Datum und Arbeitspaket | |
| Geänderte Dateien und Entscheidungen | |
| Startbefehl und Testbedingungen | |
| Ergebnis und Pfad zum Nachweis | |
| Offener Fehler oder fehlender Nachweis | |
| Nächster konkreter Schritt | |
