# Kael im Gegenangriff

Auf den Wurf der Bannkette folgt erst dann ein Sprung, wenn du ein zweites Mal drückst. Der erste Schwerthieb löst Veyras Antwort aus. Pariere kurz vor dem Treffer. Ihr Stoß prallt ab und die Frist für deinen nächsten Hieb verlängert sich. Jetzt hast du Zeit für den Schulterstoß. Dreh dich nach dem Durchbruch zu ihr zurück und lande den zweiten Hieb. Iven holt zum Wurf aus. Zerschlage seinen Splitter mit dem Klingenfang.

```bash
cd ~/catallaxy
./catallaxy kombi
```

**F7** startet die Übung neu. **F8** halbiert das Tempo und schaltet es wieder zurück. **F4** wechselt zwischen A und B, **Tab** zwischen den Bewegungsprofilen. Bleibt die Figur stehen, zuerst die gehaltenen Tasten lösen. **F5** bringt dich zum freien Training, **B** öffnet dort das Buch. Bei der geführten Folge gilt die erste Kael-Vorlage. Die erste Taste des nächsten Schrittes steht oben im hellen Rahmen. Mit der Maus zielen. Eine angezeigte Taste löst selbst keine Aktion aus.

| Aktion | Maus A | Maus B | WASD A | WASD B |
| --- | --- | --- | --- | --- |
| Gehen | Rechtsklick | Rechtsklick | WASD | WASD |
| Kette und Nachzug | E, E | E, E | E, E | E, E |
| Erster Hieb | Q | Q | Q | Q |
| Parade | W | W | F | F |
| Schulterstoß | D | Umschalt + Q | 1 | Umschalt + Q |
| Zweiter Hieb | Q | Q | Q | Q |
| Klingenfang | F | Umschalt + E | 2 | Umschalt + E |

Tasten lassen sich unter Esc anpassen. Für die zusätzliche Mausprobe auf WASD und A stellen. Unter Tasten zuerst Technik 1 anwählen, dann die gewünschte Seitentaste drücken. Für Technik 2 wiederholen. [Kollision](../../captures/mvp/M08/kombi/Seite/Konflikt.png) und [Belegung](../../captures/mvp/M08/kombi/Seite/Maustasten.png). Die normalen Zifferntasten funktionieren auch mit einer einfachen Maus.

[Vergleich mit Ton](../../captures/mvp/M08/kombi/Vergleich.mp4) · [Zeitlupe im Spiel](../../captures/mvp/M08/kombi/Langsam/Kael.mp4) · [Alle sechs Läufe](../../captures/mvp/M08/kombi/Bericht.md) · [Fehlversuche und Simulation](../../captures/mvp/M08/kontrolle/chain.log)

## Welche Frage welcher Versuch beantwortet

**Beginnt die Aktion rechtzeitig?** Im Fenstervergleich treffen die sieben Eingaben auf reguläre Spielfiguren. Der Gegner antwortet auf den ersten Hieb. Nur eine erfolgreiche Parade löst den Konter aus. Alle 42 Befehle in sechs Läufen starten bei Eingang. Ein Zusatzversuch hält die gezielte Aktion, lässt Umschalt vor der Aktion los und bestätigt dieselbe Technik. Vorher zweimal abgebrochen, einmal über Esc und einmal über Rechtsklick. Der Versuch mit M4 und M5 wechselt mitten in der Einrichtung das Profil und wieder zurück. Zwischenstufen, Konflikte und die Wirkung beim nächsten Druck werden geprüft. Alle Eingaben sind geskriptet. Die Filme sind Offline-Aufnahmen.

**Erkennt das Spiel Fehleingaben?** In vier [geskripteten Sitzungen](../../captures/mvp/M08/bedienung/abnahme/Bericht.md) laufen je drei Runden à zehn Paraden. In 48 Fällen steht Kael zu Beginn in der Zielwahl für Feldschliff. Die sechs zu frühen, sechs zu späten und sechs fehlenden Antworten ergeben 18 Fehlschläge. Die übrigen 102 Stöße werden pariert, sechs im letzten erlaubten Schritt. Eine in Schritt T empfangene Taste gelangt mit dem nächsten Weltschritt T+1 in die Simulation. Der Start erfolgte dort ohne zusätzliche Wartezeit. Zeiten bis zum Druck ab dem ersten gezeichneten Signal sind hier reine Prüfdaten. Die [Erfassung](../../captures/mvp/M08/bedienung/abnahme/2/Kael-Paraden-0-Mouse-Reference.png) zeigt die Tastenereignisse und Kampfergebnisse getrennt.

**Verändert eine gestörte Verbindung die Befehle?** Zwei unabhängige lokale Clients spielen dieselben sieben Konfigurationen. Beide beginnen vor jeder Abwehr mit dem Feldschliff. Zwei feste Startwerte, je Richtung künstlich 50 ± 10 ms mit 1 % Verlust im Versuch. Eingabe, Ziel und Rückmeldung mit den autoritativen Daten verglichen. Alle 84 Aufträge beginnen im erlaubten Schritt. 28 Vorbereitungen enden ohne Angebot. Damit ist der Abbruch auch nach Bestätigung durch den Server geprüft. Zeiten enthalten das Abholen der Eingangsdaten und den Takt der Übertragung.

| Lauf | Befehle | Hinweg Median / 95 % / Maximum | Rückweg zu beiden Median / 95 % / Maximum | Zusätzliche Schritte nach Freigabe |
| --- | ---: | --- | --- | ---: |
| [567](../../captures/mvp/M08/bedienung/netz/567.log) | 42 | 6 / 6 / 7 | 6 / 7 / 7 | 0 |
| [192](../../captures/mvp/M08/bedienung/netz/192.log) | 42 | 6 / 6 / 11 | 6 / 7 / 9 | 0 |

Ein Schritt entspricht 16,67 ms. Die beiden Mediane lassen sich nicht zu einem gemessenen Median der Umlaufzeit addieren. Die separate [Langzeitprobe](../../captures/mvp/M07/netz/serie2/Bericht.md) misst den Betrieb mit 32 verbundenen Plätzen.

**Was sagen Menschen?** Die [interaktive Auswertung](../../captures/mvp/M08/bedienung/abnahme/offen.md) hat noch keine Freiwilligen. Ohne ihren Rücklauf bleibt A der vorläufige Standard. Die [Einweisung](SPIELTEST.md) stellt die freie Probe vor die geführte Übung. Für die Reise und den Folgetag sind eigene Aufgaben vorgesehen. Im Lesetest zuerst den erwarteten Einschlag, dann den freien Durchgang wählen. Bei reduzierten Effekten oder Stummschaltung hat die gespeicherte Präferenz Vorrang. [Dreimal gleich](../../captures/mvp/M08/bedienung/geschuetzt/Bericht.md) zählt nicht als Vergleich.

## Prüfbefehle

```bash
./catallaxy test
python3 tests/versuch.py
python3 tests/technik.py captures/mvp/M08/kombi --report
./catallaxy auswertung captures/mvp/M08/bedienung/abnahme --automatic
.tools/dotnet/dotnet run -c Release --project tests -- --keys-online 567
.tools/dotnet/dotnet run -c Release --project tests -- --keys-online 192
```
