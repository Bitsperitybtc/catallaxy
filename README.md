# Catallaxy — The World We Made

Unter Linux x86-64 nach dem Klonen einmal `./setup.sh` ausführen. Die fertigen Figuren und Animationen sind enthalten. Zum Spielen brauchst du kein Blender.

Starte mit `./catallaxy` oder `./catallaxy play`. Wähle eine Figur und **Solo**. Der Spielstand ist pro Profil und Klasse getrennt. Mit den Pfeiltasten auswählen, Enter zum Spielen. Das Menü läuft auch mit der Maus. Mit A und D oder durch Ziehen drehst du die Figur. 1 bis 3 zeigen die Weltfähigkeiten, Leertaste wechselt die Geste, G läutet die Glocke. Tab wechselt zwischen deinem Profil und drei Gastplätzen. [Die Glockenwarte im Film](captures/mvp/M09/warte/Glockenwarte.mp4) zeigt alle acht Figuren.

Für dein erstes Spiel brauchst du **keine Startparameter**. Klicke neben **Solo** auf den Namen der Begleitung oder drücke B, um allein loszuziehen. Die Wahl bleibt pro Profil erhalten. Unterwegs kannst du an einem Wegstein über **H → Gruppe** eine Begleitung rufen oder verabschieden.

Mit **Üben → Alle Übungen** erreichst du die [zwölf Übungen und Vorführungen](captures/mvp/M09/einstieg/Auswahl.md). Auch im freien Übungshof öffnet **Alle Übungen** dieselbe Auswahl. Mit **U** öffnest du sie direkt in der Charakterauswahl. Die Schaltfläche **Frei üben** und die Eingabetaste führen bei gewähltem **Üben** direkt auf den Hof. Die Kurzbefehle in diesem Dokument führen zu denselben Szenen.

Mit **Esc → Zur Auswahl** wechselst du im Spiel den Modus oder die Figur. Beim Verlassen von Solo oder Grauwacht schließt das Fenster die eigene Welt. Das beendet auch den Besuch der Gäste. Startest du die Welt separat mit `./catallaxy host`, bleibt sie beim Wechsel offen. Nach einem Verbindungsabbruch kannst du mit Enter erneut beitreten oder mit Esc zur Auswahl zurückkehren.

**Die Glockenauen.** In **Solo** beginnt die Reise bei der Windrose. Folge den Mosaiken im Pflaster zum Apfeltor, Quelltor, Farntor oder Kranichtor. **M** öffnet die [Karte der Region](captures/mvp/M09/region/Glockenauen.png). Unter **Häuser** vergrößert sich der Stadtplan. Wähle eine Tür und klicke auf **Ort markieren**. Dort kannst du die Nadel auch wieder entfernen. Der [Entwurf der ersten Region](docs/region/GLOCKENAUEN.md) erklärt die Reise und den Ausbau. Den [Stand der Umsetzung](docs/mvp/STATUS.md) findest du unter R1.

**Dein erster Fund.** Hinter dem Apfeltor fliegt eine Mosthummel an der ersten Kurve. Nach der Jagd wandert ihr Sonnenwachs in deinen Beutel. Öffne ihn mit **I** oder dem Symbol neben der Stufe. Der erste Fund ist gleich angelegt. Folge den kleinen Bienen zurück zum Markt oder zeig das Wachs Tessa in der Mühle. Über **N → Tierwelt** findest du die Jagdgründe erneut. Mit etwas Glück bekommst du eine Perle. Wähle im Beutel den passenden Fund und **Rufen**. [Lioras Heimweg im Film](captures/mvp/M09/region/funde/Sonnenwachs.mp4) · [Alle acht Funde und Tiergeister](docs/region/FUNDE.md)

**Der hängende See.** Durchs Quelltor im Norden und den weißen Bögen bis in die Felswand folgen. Rechtsklick auf den gebrochenen Bogen oder **V** davor. Am Fuß der Treppe öffnet **M** die Wasserkarte. Du kannst direkt ins Gewölbe aufbrechen oder nachsehen, was sich hinter dem Wasserfall bewegt. [Das Geheimnis der zweiten Glocke](docs/region/SEE.md) · [Der Weg unter dem Berg mit Ton](captures/mvp/M09/region/see/DieZweiteGlocke.mp4)

**Hausbesuch.** Rechtsklick auf eine Tür oder **V** auf der Stufe. Die Räume gehören zur gleichen Welt wie die Straße. Klicke drinnen auf die Person oder sprich sie mit **V** an. Ein Hinweis führt über **Auf der Karte zeigen** zu einem Ziel. Das Markieren ist freiwillig. Im Gasthaus kocht Yuna. Mit **Zur Tür**, einem Rechtsklick auf die Stufen oder der normalen Bewegung geht es wieder hinaus. [Zu zweit bei Tessa](captures/mvp/M09/region/haeuser/ZuZweit.png) · [Acht Häuser im Film](captures/mvp/M09/region/haeuser/AchtTüren.mp4)

Auf dem [Spaziergang durch Brückenhain](captures/mvp/M09/hain/Rundgang.mp4) begleitet die Kamera Liora durch die Gassen. Mit `./catallaxy dorf` siehst du die Strecke direkt im Spiel. In **Solo** bringt dich ein Rechtsklick auf das Kristalllicht zum Wegstein. Mit Strg steuerst du den Boden dahinter an.

Die Links unter `captures/` verweisen auf lokale Testaufnahmen und Messungen. Sie sind im Git-Checkout nicht enthalten und werden zum Spielen nicht benötigt.

## Erst einmal kämpfen

`./catallaxy train --hero Iven` bringt dich direkt auf die Lichtung. Öffne mit **B** das [neue Talentbuch](captures/mvp/M09/buch/Bericht.md). Wähle **Bruch**, dann **Speichern und üben**. Im Mausprofil mit W zwei Steine um ein Ziel setzen, mit E verbinden und mit dem zweiten E drehen. Der Komet auf R trifft die Mitte. Zeige auf eine Taste unten für die [aktuelle Aktion mit einer passenden Kombination](captures/mvp/M09/buch/Leiste.md).

Mit **F9** öffnest du ein Übungsduell. In einer laufenden Runde springt **F9** drei Sekunden zurück. Zum Üben einzelner Kombinationen gibt es je vier Aufgaben für `./catallaxy meister Kael`, `./catallaxy meister Iven`, `./catallaxy meister Liora` und `./catallaxy meister Sera`.

## Erster Abend

- **Seras Meisterprobe** mit `./catallaxy meister Sera`. [Vier Übungen](captures/mvp/M09/sera/meister/Bericht.md) zur Rettung von Kael, dem Rückruf aus der Bewegung, der Unterbrechung und dem dirigierten Chor. Mit `--part 3` direkt zum doppelten Klangbogen.
- **Seras Glockenchor** mit `./catallaxy train --hero Sera --cantata-check`. [Vorher und jetzt](captures/mvp/M09/sera/Vergleich.mp4) · [Kampf und sechs Techniken](captures/mvp/M09/sera/Bericht.md). W auf die Gruppe und Q durch die Blüte. E hinter den Gegner, seitlich weiterlaufen und bei Gold E zurückrufen. R in jedem Takt erneut lenken.
- **Ivens Meisterprobe** mit `./catallaxy meister Iven`. [Vier Übungen](captures/mvp/M09/iven/meister/Bericht.md) vom gezielten Faden bis zur Drehung nach Lioras Sprung. Mit `--part 3` direkt zur zweiten Brechung.
- **Ivens Nachbild** mit `./catallaxy train --hero Iven --loom-check`. [Vergleich](captures/mvp/M09/iven/Vergleich.mp4) · [Kampf und Techniken](captures/mvp/M09/iven/Bericht.md). W neben den Gegner, E auf die andere Seite, Q durch den Stein. Sobald er gold aufleuchtet mit Q erneut zielen. Das Nachbild hält den Gegner auf dem Faden fest.
- **Kaels Meisterprobe** mit `./catallaxy meister Kael`. [Vier Übungen](captures/mvp/M09/kael/meister/Bericht.md) vom ersten abgefangenen Pfeil bis zum Doppelbruch. `--part 3` beginnt beim Seitenschritt.
- **Kaels Gegenwurf** mit `./catallaxy train --hero Kael --steel-check`. [Vorher und jetzt](captures/mvp/M09/kael/Vergleich.mp4) · [Kampf und Technikpaare](captures/mvp/M09/kael/Bericht.md). Im Mausprofil mit W aus der Ferne parieren und W auf ein Ziel richten. Ist E frei, hakt der Treffer die Kette ein. E zum Nachziehen, Q im Flug zielen. Im Eid mit Hieb, Kette und Abwehr die drei Siegel verdienen. R erneut zielen für den Bodenbruch.
- **Ein Treffer, zwei Ausgänge.** `./catallaxy duell Kael Liora` öffnet das [Übungsduell](captures/mvp/M09/duell/Bericht.md). Wähle die gegnerische Klasse, Kampfstil und Ausbildung links oben. Bewegung oder **V** startet die Runde. Mit **F9** drei Sekunden zurück, **F8** für halbes Tempo. Nach der Runde kannst du direkt [vor dem stärksten Gegentreffer wieder einsteigen](captures/mvp/M09/duell/Nochmal.mp4). **F5** bringt dich ins freie Training zurück.
- **Lioras Kreuzwind** in [sieben Sekunden](captures/mvp/M09/liora/Spiel.mp4). Im freien Training mit `./catallaxy train --hero Liora --preset 1` eine Schlinge legen, Q halten, seitlich springen und im Flug schießen. Den [Winkel wechseln](docs/mvp/KLASSEN.md#2--windläuferin-liora) und mit einem Grundangriff die zweite Feder auslösen.
- **Meisterprobe** mit `./catallaxy meister Liora`. In vier Schritten vom ersten Winkel bis zur Korrektur der Himmelsfeder. **V** wiederholt einen Fehlversuch oder führt weiter. **F8** halbiert das Tempo, **F5** bringt dich ins freie Training zurück. `--part 3` startet direkt beim doppelten Kreuzwind. [Anleitung und Spielszenen](captures/mvp/M09/liora/meister/Bericht.md)
- `./catallaxy schritt` startet Lioras Timingübung. **A** auf den Boden nahe am Gegner, bei der weißen Sichel am Fuß mit der rechten Maustaste weggehen. Vor dem Aufleuchten brichst du den Schuss ab. Im WASD-Profil sind es **3** für den Angriff und **X** für Stopp. Im freien Übungshof schaltet **F8** die Übung ein und aus. [Ablauf in Zeitlupe](captures/mvp/M09/angriff/Schritt.mp4)
- Vom Mühlrad führen nasse Pfoten über die Brücke. Rechtsklick bewegt die Figur oder verfolgt ein Ziel. Links halten für Grundangriffe, Leertaste zum Ausweichen. Rad zum Zoomen, S zum Anhalten. Mit Tab außerhalb eines Kampfes auf WASD wechseln.
- **V** zeigt Aktionen am Ort, Hilfe und Reiseangebote. **C** öffnet die drei Weltfähigkeiten. Erst die Vorschau, dann die Bestätigung. Beim Kampf fällt die Auswahl sofort weg. **J** winken, **G** markieren, **H** Gruppe, **M** Karte und **N** Feldbuch. Mit **B** ab Stufe 2 ein erstes Technikpaar wählen. Ein Wegstein oder das Dorf erlaubt den Wechsel. Dort beginnt auch die nächste Wegprobe über V.
- **T** öffnet die Gefechte. Für ein Duell oder die Brückenwacht in Frieden an einem Wegstein anmelden. Builds hier und im Training haben volle sieben Punkte und sind unabhängig vom Abenteuer. Beim Gefecht zählen 30 Sekunden unbestrittene Kontrolle. Nach fünf Minuten entscheidet der bisherige Vorsprung. Berichte ebenfalls über T.
- Die [Spielprobe](docs/mvp/SPIELTEST.md) führt durch den Vergleich der Belegungen. Die [Aufnahmen](captures/mvp/M03/) zeigen unter anderem den [Heimweg](captures/mvp/M03/zu-zweit/heimspiel.mp4), die [Brückenwacht](captures/mvp/M03/4v4/bruecke.mp4) und das [Mühlrad mit Ton](captures/mvp/M03/Muehlrad.mp4).
- `./catallaxy legacy` startet das ursprüngliche Duell mit Veyra. `./catallaxy solo --hero Iven --alone` startet das Abenteuer ohne Begleiter. Mehrere lokale Fenster siehe [Mehrspieler](#mehrspieler). Laufender Stand und Grenzen in [STATUS.md](docs/mvp/STATUS.md).

**Üben.** Mit `./catallaxy train --hero Liora --preset 2` direkt eine [der 24 Ausbildungen](docs/mvp/BUILDS.md) ausprobieren. Mit B und einem Klick unter **Talente** siehst du die Wirkung vor und nach dem Punkt. F2 startet eine Jagd, F5 setzt die Übung zurück.

## Grauwacht

`./catallaxy siege --hero Kael` öffnet die Aufstellung. Eine Seite wählen. Der erste Beitritt startet den Countdown, freie Plätze übernehmen Bots. `./catallaxy siege --practice` wählt die kurze Burgübung. Wenn der Abenteuerstand fernab eines Rastplatzes liegt, ein frisches Profil mit `--profile Hof` wählen oder zuerst im Abenteuer zurückkehren. Bei laufendem Server über `./catallaxy join --siege` beitreten.

**T** zeigt beide Aufstellungen, **M** den Lageplan. Mit **G** auf der Karte den eigenen Trupp für 18 Sekunden zu einem Ziel schicken. Der Rammbock braucht Überzahl. Alternativ mit **V** beide Winden bedienen. Bei gehaltenem Turm am Glockenseil **V** einmal drücken und acht Sekunden stillhalten. Bewegung, Aktionen, Fessel und Betäubung unterbrechen den Griff. Die Verteidigung kann den letzten Turm zurückerobern. Nach 20 Minuten gewinnt die Verteidigung. In der achtminütigen Übung bleibt das Banner unangetastet.

`./catallaxy sturm` spielt [Kaels Sturm auf das Tor](captures/mvp/M07/Sturmtor.mp4) über die Spielregeln nach. [Der Seitenvergleich](captures/mvp/M07/serie/Bericht.md) wertet beide Zugänge aus.

## Mehrspieler

In drei Terminals im Klon starten. Ohne laufende Welt kann auch zuerst Solo gestartet werden. Ein zweites Fenster kann mit **Beitreten** folgen, solange das erste offen bleibt. Bei gleicher Klasse unterschiedliche Profile wählen.

```bash
./catallaxy host
./catallaxy join --hero Kael --profile Gast1
./catallaxy join --hero Iven --profile Gast2
```

Welt und Clients nutzen nur die lokale Loopback-Adresse. `--port` muss bei allen übereinstimmen. Speicherort und Tests stehen unten. Für die Bedienung sind keine externen Dienste nötig.

**H** öffnet die Gruppenliste und von dort die offenen Gilden. Gilde gründen oder beitreten und die Leitung übergeben. Einladungen im selben Gebiet mit V beantworten. **Enter** öffnet den Chat. **Tab** wechselt zwischen Nähe, Gruppe, Gilde und im Wettkampf dem eigenen Team. Mit **G** eine Stelle auf der Karte markieren und der Gruppe kurz signalisieren. Über den Lebensbalken eines Gruppenmitglieds kann Sera mit W, Atemzug und Auftakt direkt zielen.

**Liora** hält Q bis zur goldenen Sehne, setzt Fallen mit W und springt mit E. Ab Stufe 2 über V am Wegstein die Sternspur lernen. **Sera** kann eine gesetzte Glocke mit E zurückrufen oder bei ihr den Chor beginnen. Mit C eine Wiederkehr für Gefallene vorbereiten. Nach der ersten Wegprobe gibt es am Mühlrad oder auf Reisen den [Abendchor](captures/mvp/M04/Abendchor.mp4). Mit K hinsetzen oder mit V eine Stimme wählen. Bewegen beendet die Rast. Der Chor lässt sich in den Einstellungen einzeln abschalten.

**Orren** richtet W beim Aktivieren zum Zeiger. Rückwärtsgehen hält den Schild frontal. Mit dem ersten Punkt in Leibwache bindet W über einem Verbündeten ihn als Schutzpartner. Die [fünf Schilde](captures/mvp/M06/Orren.mp4) halten Angriffe von vorn auf. **Nyra** setzt den [Schattenanker](captures/mvp/M06/Nyra.mp4) mit W. E tauscht mit dem Schatten nächst dem Zeiger. Ab dem zweiten Punkt in Täuschung täuscht ein weiteres E vor der Landung den Tausch an. Q nach einem Seitenwechsel lädt Fokus für R.

Beim [Feldlager](captures/mvp/M06/Feldlager.mp4) von Orren erst mit V anmelden. Nach einem Tod erneut V drücken und das Zelt wählen. Es bleibt ein vorübergehender Rückweg. Mit Schildrast bemerken gewöhnliche Tiere die Gruppe im Sitzen nicht. Ein Schritt löst den Schutz. Rückzug führt zum nächsten sicheren Rastplatz. Nyras Schleier tauscht Geschwindigkeit gegen geringere Sichtbarkeit und ersetzt einen Breitschliff. In **V** beides getrennt von Reisehilfen ablegen. Mit Hinterhalt erkennen vorab ruhende Wurzelwichte finden. Bei Ablenkung nach dem Weltrad eine freie Stelle nahe der Tiere mit Linksklick auswählen. Dann über V die Illusion auslösen.

**Fenna** schickt den Luchs mit W in die Flanke. Mit Q den Gegner für das Paar markieren und bei der [gemeinsamen Jagd](captures/mvp/M06/Fenna.mp4) auf die zweite Sprungbahn achten. **Tamo** stellt den Wächter mit W auf und bewegt ihn mit E. E auf die eigene Figur holt ihn zurück. Bei [Überdruck](captures/mvp/M06/Tamo.mp4) die Entlüftung einplanen.

Für die [gemeinsame Jagd in der Farnlichtung](captures/mvp/M06/Spuren.mp4) mit **C** erst die Weltfähigkeit anbieten. Die eigene oder eine andere Figur kann anschließend über **V** zustimmen. Fenna braucht eine im Feldbuch bekannte Art zum Fährtenlesen. Beim Lockruf ein einzelnes normales Tier fern von anderen Reisenden anklicken. Die Wildkunde zeigt die Reaktion in einer ungefährlichen Probe. Bei Tamo am Reisekessel zwischen Weg und Gelände wählen. Die Feldwerkstatt merkt sich bis zu drei frühere PvE-Ausbildungen. Zum Speichern am Wegstein mit **B** die Ausbildung wechseln. Für den Spähkäfer auf die gewünschte Seite klicken und am Gerät bleiben. Die [24 Hilfen und ihre Grenzen](docs/mvp/WELTHILFEN.md) lassen sich ohne Gruppenpflicht ausprobieren.

`tests/vier.sh --rendering-method mobile --rendering-driver vulkan` wiederholt den [Gruppenlauf](captures/mvp/M04/gilde/vier.mp4) mit vier Fenstern und einem eigenen lokalen Weltprozess. `./catallaxy hilfe-test` prüft die Weltfähigkeiten mit zwei Protokollclients.

## Hoch zum Grat

Vom Dorf nach Osten über beide Flüsse. Markierungen und Chronik findest du auf **M**, Wetterbeobachtungen und die drei Soloziele unter **N**. Raste in den Biwaks. Zwischen Jägerbiwak und Krähenpass liegt am Südrand des Pfades der Förderkorb. Weiter oben sind die Serpentinen nördlich des Schutts schneller. Besuche den Wegstein am Gipfel und nimm die Talbahn zurück zum Mühlrad. Nun kannst du vom Dorf auch hinauffahren. Hier ist [die ganze Reise](captures/mvp/M05/reise/ueber-den-grat.mp4).

**Versunkene Gießerei** für eine bis vier Figuren. Die Gruppe schon am Schacht bilden, dann fährt jeder einzeln mit **V** hinab. Im Schlot führen dich die Wasseradern durch die Glut. Beim Amboss erst sammeln, dann die Prüfung starten. Durch die offenen Segmente der Ringe laufen. Mit **V** am angezeigten Ventil drehen und einen Moment stillstehen. Wenn der Kern glüht, kannst du angreifen. Nach einer Niederlage gemeinsam über **V** neu versuchen. Die lokale Welt hat jeweils eine aktive Gießerei.

[Iven mit Ton](captures/mvp/M05/Glockengiesser.mp4) · [Vier Fenster](captures/mvp/M05/gruppe/glockengiesser.mp4) · [Sternenspur](captures/mvp/M05/Sternenspur.mp4). Der Dungeon-Test mit vier neuen Profilen am Förderkorb läuft über `tests/vier.sh --foundry --rendering-method mobile --rendering-driver vulkan`.

**Das Wolkenlied.** Den [Schatten im Dorf](captures/mvp/M05/Schatten.mp4) kann man verpassen. Auch dann ruft der Klangstein Bach nördlich des Gratwegs den Wal. Bei den Böen in den geschützten Senken warten, am nächsten Stein **V** drücken und kurz stillhalten. Bis zum nächsten fertigen Ton bleiben 40 Sekunden. Ein Fremder kann jederzeit mitspielen. Nach dem dritten Ton hast du elf Sekunden, um am letzten Stein mit **V** aufzusteigen. Erneut V beendet den [Flug über Grauwacht](captures/mvp/M05/Wolkenlied.mp4).

**Grauwacht erkunden.** Hinter dem höchsten Biwak am Ende der Passstraße liegt die Hohe Pforte. Mit **V** hinab in die Feste, mit **M** den Hofplan öffnen. Spielt zu zweit kurz nacheinander an der Glocke, dann antworten beide Türme. Am südlichen Steg lohnt sich der Blick unter das Wasserrad. [Liora und Sera beim Rundgang](captures/mvp/M05/Grauwacht.mp4) zeigen den Weg vom Pass und zurück.

## Übungshof

Starte im lokalen Klon mit `./catallaxy train` oder `./catallaxy train --hero Iven`. Die Einstellungen gelten pro lokalem Profil auch im Abenteuer. Das Hauptprofil verwendet `user://input.json`, Gäste verwenden `user://profiles/input-Gast1.json` und entsprechende Dateien. Für eine separate Belegung im Training kannst du `--profile Uebung` anhängen. Die alte Demo ist weiterhin über `./catallaxy legacy` erreichbar.

- **F1** wechselt die Klasse, **F2** startet mit einem beweglichen Gegner, **F3** die Übung mit zehn Stößen. **F4** schaltet zwischen Direkttasten, Umschalt-Kombinationen und der Vier-Tasten-Referenz um. **F5** startet eine frische freie Übung. **F6** schreibt einen Bericht ins lokale Verzeichnis `user://practice`.
- **F9** im freien Training startet ein Übungsduell mit deiner aktuellen Auswahl. Der Rücksprung ist auf den Übungshof beschränkt.
- **F7** startet Kaels [Konter und Stoß](captures/mvp/M08/kombi/Vergleich.mp4), **F8** halbiert im Ablauf das Tempo. Eine belegte F-Taste löst deine Aktion aus. Das Übungskürzel funktioniert dann mit Strg und der betreffenden F-Taste. Im Tastenmenü bricht Esc die neue Belegung ab. Das × neben einer Direkttaste für die Welt entfernt sie.
- **B** öffnet die drei Talentpfade. Klicke einen Knoten an, um bis dorthin zu lernen oder ihn und die Folgeknoten zurückzunehmen. Wähle eine Vorlage oder verteile sieben Punkte und belege beide Technikplätze. Speichern übernimmt das Profil.
- Mit **Tab** zwischen Maus und WASD umschalten. **Esc** öffnet Einstellungen und Tastenbelegung. In der Mausbelegung greifen Q/W/E/R, D/F und Leertaste direkt. Im WASD-Profil belegen die Klassenaktionen Q/F/E/R und die Techniken 1/2. Variante B verwendet Umschalt+Q/E für die Techniken.
- **C** öffnet das Weltrad. Im Trainingsraum kann man das Zielen und Abbrechen üben. Eine Reaktion wie Kaels Parade beendet die Auswahl sofort.
- Mit Iven zum Einstieg E über die Gegner ziehen. Der Faden setzt auch ohne Vorbereitung einen Stein. Mit W den zweiten setzen und mit R das Muster brechen. Mit Kael die Kette mit E treffen und erneut E drücken, dann dreimal Q mit neuem Ziel. Im freien Training ist der erste Eidbruch sofort bereit.
- `./catallaxy gallery --hero Iven` zeigt das 3D-Modell. Pfeiltasten wechseln die Figur, A und D drehen sie, Q/W/E/R spielen die Zauberbewegungen. `./art/heroes/bake.sh Iven` erzeugt die zugehörigen Modelle in `art/heroes` und `game/models` neu und überschreibt die Ausgaben. Die separate Kael-Vorlage bleibt unberührt.

## Start unter Linux x86-64

Beim ersten Einrichten werden Bash, curl, unzip, tar und die GNU-Prüfsummenwerkzeuge benötigt. `./setup.sh` lädt Godot 4.8 .NET und das .NET SDK 10.0.405 von den jeweiligen Anbietern, prüft die Archive und entpackt sie lokal nach `.tools/`.

## Ursprüngliches Kael-Duell

- `./catallaxy legacy` startet das alte Duell. Die folgenden Befehle gelten dort.
- **F2** startet die Demo. Ein zweiter Druck startet ein eigenes Duell.
- **F3** wechselt im Duell zwischen den beiden Kael-Modellen. Die Kampfsimulation läuft dabei weiter.
- **Enter** startet sofort ein neues Duell, **Esc** pausiert. Das Mausrad zoomt.

## Kael V2

Mit `./catallaxy compare` treten V1 und V2 nebeneinander auf. Die Modelle erhalten dieselben Posenbefehle. Die drei Q-Angriffe laufen in halber Geschwindigkeit. Leertaste pausiert, Pfeil rechts geht einen Schritt weiter und Esc schließt die Ansicht.

Die [Blender-Datei](art/kael/Kael.blend) enthält das Modell, eine gepackte Textur und alle Actions. In der Datei ist das Skelett für die Modellansicht ausgeblendet. In Blender mit Alt+H einblenden, die Armatur auswählen und im Action Editor den Clip wechseln. Zum Öffnen lokal `.tools/blender/blender art/kael/Kael.blend` verwenden.

- [Entwurf](art/kael/concept.png) und [Bildprompt](art/kael/prompt.txt) dokumentieren die gestalterische Vorlage.
- [model.py](art/kael/model.py) erzeugt die Geometrie, die UV-Textur und 53 Knochen. [bake.py](art/kael/bake.py) legt die Posen fest, löst die Gelenke und exportiert die Clips. Die Schwertspur folgt dem Knochen `Fang`.
- `./art/kael/rebuild.sh` installiert bei Bedarf Blender 4.5.18 LTS lokal. Das Skript **überschreibt** `art/kael/Kael.blend` und `game/kael.glb` aus den Python-Quellen. Handbearbeitete Varianten vorher separat speichern. Das Spiel lädt die fertige GLB direkt und benötigt dafür kein Blender.
- `./catallaxy test` prüft zusätzlich die Animationen beider Modelle über einen vollständigen Ablauf. Bei jedem Q-Treffer und Konter wird die Richtung der V2-Klinge gegen die Zielrichtung geprüft.

## Kämpfen im ursprünglichen Duell

| Eingabe | Aktion |
| --- | --- |
| Rechtsklick auf den Boden | Zielpunkt setzen, Verfolgung lösen |
| Rechtsklick auf Veyra | Verfolgen und in Reichweite automatisch angreifen |
| S | Verfolgung oder Laufbefehl stoppen |
| Linke Maustaste | Zum Zeiger schlagen, für wiederholte Angriffe halten |
| Q | Spalthieb. Erneut drücken für Rückschwung, dann Aufwärtshieb mit Hochschleudern. Jeder Hieb zielt separat. |
| W | Eiserner Eid. In den letzten 13 Simulationsschritten vor einem Treffer parieren. Bei Erfolg folgt ein automatischer Konter. |
| E | Bannkette zum Zeiger werfen. Nach einem Treffer erneut drücken, um zu Veyra zu springen. |
| R | Eidbruch. Bei 100 Momentum für acht Sekunden mehr Schaden, Reichweite, längeres Paradefenster und kürzere Kettenabklingzeit. |
| Leertaste | In Laufrichtung mit WASD oder zum Mauszeiger ausweichen |
| Tab | Zwischen Maussteuerung und WASD wechseln. Bei WASD liegt die Parade auf F. |

**Erster Versuch** — Rechtsklick auf Veyra. Achte auf die kleine gelbe Leiste über ihrem Namen. Drücke W kurz bevor sie voll ist. Nutze das Zeitfenster nach dem Konter für die Q-Folge. Die rote Fläche zeigt, wo Veyra treffen wird. Bei der Finte wechselt sie die Seite und holt erst danach aus.

Laufen, Treffer und erfolgreiche Paraden füllen die gelbe Momentumleiste. Die Eingabe einer Fähigkeit bleibt bis zu neun Schritte gespeichert. Nach dem Treffer kannst du die Erholungsphase eines normalen Angriffs durch eine Bewegung abbrechen.

## Entwicklung

- `./catallaxy test` prüft die Kampflogik und startet die Szene kurz ohne Fenster.
- `./catallaxy preview` rendert vier Spielansichten nach `captures/`. Dafür ist ein Grafikdisplay nötig.
- `./catallaxy legacy --demo` spielt die reproduzierbare Demo. `--film` anstelle von `--demo` aktiviert eine nähere Kamera, die beide Kämpfer im Bild hält.
- `./catallaxy editor` öffnet das Projekt in Godot.

Die Regeln und Veyras Entscheidungen laufen in `sim/Duel.cs` mit 60 Schritten pro Sekunde. Die Demo in `sim/Sparring.cs` nutzt dieselben Befehle und Trefferzonen wie der Spieler, kennt aber die exakten Trefferzeitpunkte. Die Tests vergleichen vier Spielweisen mit jeweils denselben 40 Startwerten. Das sind keine menschlichen Spieltests.

Das Duell ersetzt die Pilzwellen im lokalen Prototyp. Die Lichtung hat eine elliptische Spielfeldgrenze, Brücke und Hütte gehören zur Kulisse. Im Abenteuer läuft die Welt als eigener lokaler Prozess. Handel und Zahlungen sind aus dem MVP ausgeschlossen.

## Speicherort und Wiederholung

Der Standardport ist 42670. In Linux liegt die Standardwelt unter `~/.local/share/godot/app_userdata/Catallaxy/realm.db`. Ein vorhandenes XDG-Datenverzeichnis hat Vorrang. Den Weltprozess zum Sichern mit Strg+C beenden und das Verzeichnis samt `profiles` kopieren. Enter stellt bei Ausfall eine erneute Verbindung her.

`./catallaxy network` testet die Zustandsabgleiche und die Eingaben über zwei Verbindungen. `tests/two-windows.sh` startet zwei sichtbare, gesteuerte Testfenster mit einer eigenen Welt, ohne den eigenen Spielstand zu berühren. `tests/spielabend.sh` prüft zusätzlich die gesamte Dorfstrecke, Brückenwacht und Wiederanmeldung jeweils mit und ohne Partner. Für beide Skripte kann z. B. `--rendering-method mobile --rendering-driver vulkan` angehängt werden.
