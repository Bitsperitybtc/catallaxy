# Catallaxy · The World We Made

**Aktueller Schwerpunkt am 21. Dezember** ist [Brückenhain und die Glockenauen](../region/GLOCKENAUEN.md). Der neue Plan ersetzt die restliche Reihenfolge bis zur Abnahme der ersten Region. Die bisherigen Etappen bleiben als Referenz erhalten. Persönliche Beute ist neu hinzugekommen. Balance, weiterer Klassenentwurf und der Abschluss von M9 warten.

## Was am Ende spielbar sein soll

Du verlässt Brückenhain und triffst am Bach einen fremden Ritter. Er bietet dir einen Feldschliff an. Du probierst ihn an zwei bereits angreifenden Mooskappen aus und siehst, wie beim ersten Treffer Funken auf die zweite überspringen. Zwei Stunden später findest du ihn am Schiefergrat wieder und öffnest ihm ein Portal nach Hause. Am Abend kämpft ihr auf verschiedenen Seiten um dieselbe Brücke. Du erkennst ihn am roten Helmbusch und weißt noch, wie geduldig er seine Parade hält.

**Das Ziel ist ein lokales Multiplayer-Rollenspiel mit präzisen, gut lesbaren Kämpfen.** Die Welt muss auch an einem Abend tragen, an dem man nur umherzieht und anderen hilft. Im Duell entscheiden Bewegung, Timing und vorausschauende Auswahl. In großen Schlachten erkennt man noch, wo man stehen darf. Gestaltung, Klang, Monster und die Freude an den eigenen Fähigkeiten werden ab der ersten spielbaren Strecke mitgeprüft.

**Umfang.** Eine zusammenhängende Provinz, acht Klassen, drei Talentpfade je Klasse, 13 aktive Fähigkeiten je Klasse, Solo-Abenteuer, Gruppenspiel und 16v16. M3 ist der erste vollständige Spielabend, M9 der lokale Test-Build für Linux x86-64. Zahlen und Tasten sind überprüfbare Entwurfsentscheidungen. Die Akzeptanz der Steuerung ist offen.

**Die gesamte Ökonomie ist [Post-MVP](POST-MVP.md).** Kein Handwerk, keine Berufe, keine handelbaren Gegenstände, kein Ressourcen- oder Geldkreislauf und kein Handelsversuch. Auch keine vorbereitenden Schnittstellen dafür. Persönlicher Spielfortschritt und vorübergehende Kampfzustände bleiben Teil des Spiels.

- [Bedienung, Portalregeln und Test mit Menschen](STEUERUNG.md)
- [Stil, Monster, Soloziele und große Zauber](WELT.md)
- [Klassen, Skilltrees und Balance](KLASSEN.md)
- [Ausführungsauftrag für den Persistent Mode](AUFTRAG.md)
- [Fortschritt, Nachweise und nächster Schritt](STATUS.md)

## Drei Arten zu spielen

| Zeit | Was ich tun kann | Was bleibt |
| --- | --- | --- |
| 10 Minuten | Eine Technik ausprobieren, jemanden mitnehmen oder ein Duell spielen | Gespeicherte Talente, ein kennengelernter Konter, ein konkretes Ziel |
| 30–60 Minuten | Allein eine entfernte Route meistern oder zu viert einen Boss besiegen | Entdeckte Wege, neue Spielweisen, Bestiarium und persönliche Bestzeiten |
| Ein Gildenabend | Gruppe bilden, Rollen absprechen, eine Festung angreifen und einen Gegenangriff abwehren | Banner, Chronik und ein befristetes Verteidigungsrecht ohne dauerhaften Kraftbonus |

Jede Route muss auch bei leerem Server Freude machen. Eine Person kann die Welt erkunden, Gruppenplätze mit Bots auffüllen und einen Krieg starten. Zwei getrennte Spielclients können derselben Welt beitreten und miteinander oder gegeneinander spielen. Bots sind erkennbar und für reproduzierbare Tests steuerbar.

## So prüfen wir den ersten Spielabend

Für M3 beginnt der Test mit einem leeren Profil und einem zweiten Client. Die Minuten sind ein Ziel für den Spielfluss. Wartezeiten dürfen nicht künstlich verlängert werden.

| Minute | Handlung und sichtbares Ergebnis |
| --- | --- |
| 0–3 | Kael oder Iven wählen. Am Mühlrad führt eine Spur nasser Pfoten zur Brücke. Laufen, Zielen und Ausweichen ohne externe Anleitung lernen. |
| 3–10 | Zwei unterschiedliche Gegner beobachten und bekämpfen. Stufe 2 erreichen und erste Talentwahl und Technikpaar im nächsten Versuch ausprobieren. Kael bietet Iven einen Feldschliff an. An einer einzelnen Mooskappe und an einem Paar vergleichen, wann man den Schliff behalten möchte. |
| 10–16 | Weiter zum Weidenkönig. Hier gilt wieder der gewöhnliche Grundangriff. Ein Fremder kann freiwillig mithelfen. Beide erhalten ihren eigenen Bestiariumseintrag. |
| 16–20 | Iven öffnet den Sternenbogen nach Brückenhain. Ein zweiter Client prüft das Ziel, lehnt zunächst ab und reist anschließend freiwillig mit. Im Sololauf übernimmt ein Bot die fehlende Rolle. |
| 20–28 | Für die Übungsschlacht eine Seite wählen. Zwei Clients und sechs Bots kämpfen um die Brücke. Eine Seite gewinnt durch 30 Sekunden kumulierte Kontrolle. Nach fünf Minuten entscheidet die längere Kontrolle, bei Gleichstand der nächste unbestrittene Kontrollpunkt. |
| Danach | Weltprozess und Spiel wieder starten. Karte, entdeckte Orte, Talentwahl, Techniken und Brückenergebnis prüfen. Abgelaufene Portale bleiben geschlossen. |

Ein zweiter Durchlauf folgt nur den Pfoten, entdeckt den Schrein und hilft einem Nachzügler mit Geleit beim Aufschließen. Auch ohne Schlacht soll ein bleibendes Erlebnis entstehen. Bei unklarer Wegführung oder fehlendem Grund zur Rückkehr zuerst M3 verbessern.

## Die erste Provinz

Eine zusammenhängende Region mit gegensätzlichen Orten. Die bestehende Farnlichtung bleibt als Übungsplatz und Referenz erhalten. Zu Fuß erreichbar sind alle folgenden Orte, auch wenn intern zwischen Zonen geladen wird.

| Ort | Was ihn erkennbar macht | Warum man zurückkommt |
| --- | --- | --- |
| Brückenhain | Windspiele, Mühlrad, Gildenhalle, Laternenstege | Sicherer Treffpunkt, Chor, Duelle, Training und Buildwechsel |
| Farnlichtung | Bach, Holzbrücke, Fachwerkhaus, helle Wiesen | Einstiegsroute, Bachotter, Gegner mit gut lesbaren Angriffen |
| Flüsterforst | Hohlwege, überwachsene Statuen, leuchtende Sporen | Hinterhalte, Nachtwanderungen, ein versteckter Schrein und eine Abkürzung |
| Schiefergrat | Aufgegebene Loren, Nebel, große Sichtachsen | Langer Solo-Weg, Sternenherde, gefährliche Elitegegner und ein Biwak |
| Versunkene Gießerei | Vertikale Schächte, glühende Kanäle | Kurzer Dungeon für 1–4, zwei Begegnungen und der mehrphasige Glockengießer |
| Feste Grauwacht | Brücke, Torhaus, Mühlgraben und Innenhof | Gildenschlacht mit mehreren Angriffsrichtungen |

**Weite entsteht durch Reiseentscheidungen.** Der direkte Weg zum Schiefergrat dauert beim ersten Besuch etwa drei bis fünf Minuten. Planbare Begegnungen, ein gefährlicher Abstecher und eine freischaltbare Rückroute geben der Distanz einen Zweck. Keine Teleportpflicht, keine täglichen Aufgaben als Voraussetzung. Die Karte merkt sich Wege und Schreine. Ein Biwak ermöglicht einen kurzen Wiedereinstieg weit draußen.

**Atmosphäre.** Warme, kleinteilige, gemalte Landschaften und ausdrucksstarke 3D-Figuren. Dorfstimmen und Mühlrad weichen Wind, Wasser und einzelnen Tierlauten. Pro Gebiet ein eigener Klang, ein markanter Orientierungspunkt und eine unverwechselbare Silhouette. Vordere Baumkronen blenden bei Verdeckung aus. Im Kampf haben Warnungen und Körperbewegungen Vorrang vor Partikeln. Eigene Entwürfe, Musik und Modelle. Keine kopierten Karten, Figuren oder Sounds.

**PvE und Fortschritt.** Acht reguläre Arten, zwei Eliten, ein wandernder Weltboss, ein Dungeonboss und drei wiederholbare Solo-Herausforderungen sind in [WELT.md](WELT.md) beschrieben. Jede Klasse kann allein bestehen. Nach dem Tod ist der Wiedereinstieg am letzten sicheren Ort möglich. Abseits freiwilliger Duelle und der aktiven Belagerungszone ist PvE sicher vor anderen Spielern.

## Die erste Gildenschlacht

**Die Glocke von Grauwacht** dauert höchstens 20 Minuten. Zwei Gilden mit je vier Gruppen à vier Personen spielen 16 gegen 16. Eine Trainingsvariante läuft 4 gegen 4. In der vollständigen Variante sind alle Plätze durch echte Clients belegbar.

1. **Zugang.** Angreifer eskortieren einen Rammbock an der Brücke oder öffnen über zwei unterbrechbare Winden den Mühlgraben. Die Verteidiger können umgruppieren. Kein einzelner Ausgang lässt sich dauerhaft blockieren.
2. **Innenhof.** Zwei Signaltürme beeinflussen Verstärkungspunkte. Die verteidigende Gilde kann sie zurückholen. Ein kleiner Trupp kann abseits der Hauptgruppe den Kampf verändern.
3. **Glocke.** Angreifer müssen bei mindestens einem gehaltenen Turm die Glocke acht Sekunden lang läuten. Kontrolleffekte unterbrechen den Kanal. Verteidiger gewinnen bei Zeitablauf. Gemeinsame Wiederbelebungswellen, geschützter Ausstieg und ein kurzer Schutz bis zur ersten eigenen Aktion verhindern das Abfangen direkt am Start.
4. **Folgen.** Siegerbanner und Chronik bleiben nach Neustart sichtbar. Beim nächsten Termin übernimmt der Sieger die Verteidigung. Bei Serverabbruch wird eine unvollständige Runde annulliert, doppelte Ergebnisse werden verworfen.

Gruppeneinladung, Gildenbeitritt, Rollen für Leitung und Mitglieder, Gruppen- und Gildenchat, Kartenmarkierungen, Verbündetenfarben, Zielanzeige, Todesursache und ein Abschlussbericht gehören dazu. Der Bericht erfasst unter anderem Rettungen, Kontrolle und Beiträge an Zielen. Reine Abschüsse dürfen die Zusammenarbeit nicht verdrängen.

## Reihenfolge und Abnahme

Jede Zeile liefert ein Ergebnis, das sich separat starten oder reproduzieren lässt. Erst den kleinsten Weg durch alle Systeme bauen, dann Inhalte vervielfachen. Die Bezeichnungen der neuen Startbefehle sind Zielvorgaben. Aktuell vorhandene Befehle stehen in der [README](../../README.md).

| Etappe | Bauen | Nachweis zum Abschluss |
| --- | --- | --- |
| M0 · Ausgangspunkt | Vorhandenen Prototyp sichern, Start und Tests reproduzieren. Versionen, Kael gegen Veyra, normales Kamerabild, Trefferzeiten und Laufzeit messen. | Unabhängig wiederholbarer Prüflauf, Rückweg zum Duell, protokollierte Umgebung und Vergleichsaufnahme. |
| M1 · Kampf und Eingabe | Kael gegen Veyra reproduzierbar aufzeichnen, Regeln verallgemeinern, Iven als zweite spielbare Klasse einführen. Beide mit Kern, Techniken, Skilltree und eigener Signatur. Zwei Eingabevarianten im selben Trainingsraum. | Drei Builds je Klasse, 15 Technikpaare je Klasse geprüft, Kern und Abwehr bleiben erreichbar. Eingabe- und Abbruchtests aus STEUERUNG.md grün. Replay endet reproduzierbar. Zwei Signaturclips im normalen Zoom. |
| M2 · Gemeinsame Welt | Lokaler C#-Weltprozess und zwei getrennte Godot-Clients. Profile, Gruppe, Bewegung, Tod, Wiederverbindung, erste Fassung von Feldschliff und Sternenbogen. | Fremde können einander ohne Gruppenpflicht helfen. Schliff annehmen, ablehnen und entfernen. Portalannahme, Ablehnung, letzter Platz, Ablauf und Abbruch bei Gefahr getestet. Profil, Meisterschaft und Wege überstehen Neustart. |
| M3 · Erster Spielabend | Brückenhain, Farnlichtung, Seitenweg, die ersten drei Monster aus WELT.md, Weidenkönig und 4v4. Kael und Iven mit je drei nutzbaren Weltfähigkeiten. | Beide obigen Durchläufe, mit zwei Clients und alleine mit Bots. Kartenprobe für den Kettensteg und 4v4 ohne übernommene Vorteile. Aufnahme von Atmosphäre, Monsterkonter, gemeinsamer Reise und Gefecht. Lokaler Bedienversuch für Menschen startbereit. |
| M4 · Gruppenrollen | Liora und Sera vollständig ergänzen. Heilung, Unterbrechungen, Sicht, Gilden, Pings, Chat, gemeinsames Musizieren und Gruppenwerkzeuge. | Vier Klassen bestehen die Solo-Route und lösen zu viert eine Begegnung. Keine Pflichtrolle. Am Mühlrad mit Abendchor schneller erholen. Mitsingen, später einsteigen, aufhören und stummschalten sind freiwillig. |
| M5 · Die Ferne | Provinz vollständig begehbar, restliche Arten, zweite Elite, Dungeon, Weltboss, Bestiarium, Wetter, regionale Musik, Biwaks und Solo-Herausforderungen. | Soloreise vom Dorf zum Grat mit Rückweg, Dungeon mit einer und vier Figuren, Boss mit Wiederbeitritt. Je Gebiet eine erinnerbare Szene, ein Geheimnis und eine gemeinsame Handlung. |
| M6 · Acht Klassen | Orren und Nyra, danach Fenna und Tamo. Je Paar erst Prototyp und Gegenproben, dann Modell, Talente, Audio und Animation. | Acht spielbare Klassen, 96 wirksame Talentknoten, 24 dokumentierte Builds, 80 Kampffähigkeiten und 24 Weltfähigkeiten. Jede Klasse besteht die [Balanceprüfung](KLASSEN.md) und den technischen [Praxistest für Weltfähigkeiten](STEUERUNG.md). |
| M7 · Grauwacht | Vollständige Belagerung, Zugänge, Türme, Glocke, Wiederbelebung, Chronik und Gildenwechsel. | Beide Seiten können gewinnen. Automatisierte Runden mit 32 Protokollclients und gesondert zwei sichtbaren Clients plus 30 Bots. Eroberung, Zeitablauf, Abbruch, Wiederbeitritt und Folgetermin nachweisen. |
| M8 · Spielgefühl und Lesbarkeit | Alle drei Szenen aus WELT.md, Übergänge, Treffergefühl, Klang und die acht großen Zauber in der Menge abstimmen. Balance und Bedienung einschließlich menschlicher Gegenprobe vorbereiten und gefundene Mängel beheben. | Derselbe 16v16-Moment in drei Darstellungen, acht gleichzeitig sichtbare Signaturen, Einzelclips aller Klassen, Eingabe- und Balancebericht. Menschliche Befunde getrennt von automatischen Tests ausweisen. |
| M9 · Spieltest-Build | Ein Startmenü für Solo, Beitreten, Üben und Belagerung. Bedienvarianten, Barrierefreiheit, Balance, Wiederanlauf und Fehlerfälle über alle Systeme prüfen. | Frischer lokaler Start mit Anleitung, fortsetzbarer Spielstand, vollständige Tests, Messbericht, Vergleichsvideos, bekannte Grenzen und ein menschlich spielbares Testprogramm. |

## Wenn eine Etappe blockiert ist

M0 bis M3 bilden die gemeinsame Grundlage. Danach bauen M4 und M5 auf M3 auf. M6 braucht die Gruppenregeln aus M4 und für die vollständige Solo-Abnahme die Inhalte aus M5. Die Festung kann ab M4 mit vier Klassen prototypisiert werden. Der abschließende M7-Test benutzt alle acht. M8 verbessert das Zusammenspiel aus M6 und M7. Frühere Etappen müssen bereits ansehnlich und spielbar sein. M9 führt die Ergebnisse zusammen.

## Technische Mindestqualität

- C#-Simulation mit 60 Schritten pro Sekunde, von der Darstellung getrennt. Die Welt entscheidet über Kampf und Bewegung. Eingaben nummerieren, lokale Bewegung vorhersagen und korrigieren, andere Figuren interpolieren. Netzfrequenz getrennt messen. Kein Lockstep-Zwang über unterschiedliche Rechner.
- Speicherung mit Transaktionen, Schema-Versionen und getesteten Migrationen. Unverwechselbare IDs für Entdeckungen, Portalübertritte und Kriegsergebnisse. Ein Prozessabbruch vor und nach dem Schreiben darf weder verdoppeln noch unbemerkt löschen. Sicherungen wiederherstellen und prüfen.
- 30 Minuten Belagerungslast inklusive Folgerunde mit 32 verbundenen Testclients. Auf dem dokumentierten Testsystem liegt die reine Server-Schrittdauer im 95. Perzentil unter 16,67 ms. Keine dauerhaft anwachsende Warteschlange. Test mit 100 ms Umlaufzeit, 20 ms Schwankung und 1 % Paketverlust. Nach Stabilisierung stimmen beide Clients innerhalb einer Sekunde bei Position, HP und Zielen mit der Welt überein.
- Ziel für eine benannte Hardware-GPU bei 1080p und mittlerem Detailgrad sind 60 FPS im normalen Spiel und mindestens 45 FPS im Belagerungsstress im 1%-Low. Hardware, Szene und Messverfahren festhalten. Offline-Video, Software-Rendering und reine Simulation separat ausweisen. Keine ungemessenen Leistungsversprechen.
- Tasten frei belegbar, UI skalierbar, getrennte Lautstärkeregler, reduzierte Blitze und Kamerabewegung, Teamfarben mit zusätzlichen Formen. Lesbarkeit aus normaler Kampfkamera vor Nahaufnahme.
- Für den lokalen Lauf sind Bot- und Prozessnachweise möglich. Die Aussagen über menschliche Spielbalance, Spaß und 32 gleichzeitig spielende Menschen bleiben offen bis zu echten Tests. Abschlussbericht trennt nachweislich erfüllte Kriterien, technisch blockierte Prüfungen und offene menschliche Abnahme.

## Was warten kann

Öffentlicher MMO-Betrieb, mehrere Kontinente, Ranglisten, Matchmaking, öffentliche Infrastruktur, Housing, Reittiere und zusätzliche Klassen. Das lokale Spiel muss ohne laufende externe Dienste starten.
