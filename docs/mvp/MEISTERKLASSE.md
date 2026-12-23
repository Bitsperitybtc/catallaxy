# Meisterklasse · Gesamtkonzept für Nyra und Thessa

Stand 22.12.2026. **Noch nicht gebaut**, außer wo „heute“ steht. Alle Zahlen sind Startwerte zum Testen. Die beiden Champions werden der Maßstab für alle weiteren.

## 1 · Was wir erreichen wollen

1. **Ehrfurcht.** Wer zusieht, erkennt Können: Eine Folge von Entscheidungen, die sichtbar aufeinander aufbauen.
2. **Nichts steht allein.** Jeder Skill liest etwas, das ein anderer hinterlassen hat, und hinterlässt selbst etwas.
3. **Jeder Tod ist erklärbar.** Zu jeder Bedrohung gibt es eine Antwort, die jede Klasse hat.
4. **Level 1 läuft, Level 99 beherrscht die Welt.** Es wachsen Möglichkeiten, nicht nur Zahlen.
5. **Balance ist Zahlenarbeit.** Ein Wert ändern, messen, fertig. Kein Eingriff in Regeln.

## 2 · Was die Recherche sagt und was wir daraus machen

| Befund | Folge für uns |
| --- | --- |
| Tiefe entsteht aus Entscheidungen, nicht aus Regelmenge. Verstehen und Mitzählen sind Kosten ([Complexity vs. Depth](https://www.gamedeveloper.com/design/design-101-complexity-vs-depth)) | Eine Reaktionstabelle für alle Zauber statt Sonderregeln je Skill. Kein neuer Zähler ohne gestrichenen alten |
| Zelda setzt auf wenige einheitliche Regeln: Elemente ändern Dinge und einander ([Bericht zum GDC-Vortrag](https://gamesbeat.com/the-legend-of-zelda-breath-of-the-wild-makes-chemistry-just-as-important-as-physics/), nur als Suchzusammenfassung gelesen) | Vier Elemente, vier Dinge. Wer die Tabelle kennt, kennt Thessa |
| Hwei hat zehn Fähigkeiten, jede mit eigenem Zweck. Einfaches Drücken soll trotzdem brauchbar sein ([Riot](https://www.leagueoflegends.com/en-us/news/dev/champion-insights-hwei/)) | Tippen ist immer sinnvoll. Halten und Nachdrücken sind die Meisterschaft |
| Konter soll in der Situation für alle erreichbar sein, nicht nur für einzelne Champions. Wirkung und Gegenwehr wachsen gemeinsam ([Riot](https://www.leagueoflegends.com/en-us/news/dev/quick-gameplay-thoughts-may-14/)) | Jeder Skill bekommt eine Zeile „Antwort“, die mit Laufen, Ausweichen oder Angreifen geht |
| Trefferfläche und Bild müssen übereinstimmen, Wichtiges fällt am meisten auf ([Riot](https://www.leagueoflegends.com/en-us/news/dev/clarity-in-league/)) | Ein Test vergleicht Anzeige und Wirkung. Beim Haken gibt es ihn seit heute |
| Verborgene Regeln, die nur schaden, wenn das Opfer sie nicht kennt, frustrieren ([Zileas](https://lawofgamedesign.com/2014/02/20/zileas-list-of-game-design-anti-fun-patterns/)) | Alles Gefährliche ist am Boden oder am Körper sichtbar |
| Riot prüft Champions in vier Könnensstufen. Zu stark in einer reicht für eine Abschwächung ([Riot](https://www.leagueoflegends.com/en-us/news/dev/dev-balance-framework-update/)) | Wir messen Anfänger, Geübte und Meister getrennt, nicht einen Durchschnitt |
| Dotas Earth Spirit nutzt eine Sache, den Stein, für fast alle Fähigkeiten ([Guide](https://www.strafe.com/articles/read/earth-spirit-guide/)) | Vorbild für Thessas Stein und Nyras Anker |
| Azirs Soldaten waren sehr originell, aber auf Dauer schwer zu balancieren ([Riot, Suchzusammenfassung](https://nexus.leagueoflegends.com/en-us/2017/06/origins-azir/)) | Alles, was wir in die Welt stellen, ist zerstörbar oder läuft ab |
| Ein kurzer Stopp beim Treffer macht ihn spürbar und lesbar ([CritPoints](https://critpoints.net/2017/05/17/hitstophitfreezehitlaghitpausehitshit/)) | Trefferstopp nur im Bild, nie in der Simulation. Online bleibt alles exakt |
| Die Welt von Guild Wars 2 war nicht für Reittiere gebaut, das machte Arbeit ([Interview, Suchzusammenfassung](https://gamesbeat.com/guild-wars-2-path-of-fire-designer-explains-why-their-mounts-stand-out-in-the-mmo-crowd/)) | Weltkräfte bekommen von Anfang an klare Grenzen, siehe Abschnitt 6 |

## 3 · Gemeinsame Grammatik

Diese sechs Regeln gelten für beide und später für alle Klassen.

- **Tippen** ist schnell und sicher. **Halten** ist stärker, sichtbar und abbrechbar mit X. **Nachdrücken** verändert, was schon in der Welt ist.
- **Anzeige gleich Wirkung.** Was beim Druck gezeigt wird, passiert.
- **Warnung nach Wucht.** Bremsen darf sofort wirken. Frei gezielter harter Schaden und Hochwerfen brauchen Flugzeit oder mindestens 0,4 s sichtbare Warnung. Anklickbare Skills sind ausgenommen, treffen dafür schwächer.
- **Obergrenze.** Eine Kette aus Betäuben, Frieren und Hochwerfen hält insgesamt höchstens 1,5 s.
- **Aufbau zahlt.** Ein Skill ohne Vorbereitung ist höchstens mittelstark. Die großen Zahlen gibt es nur aus Kombinationen.
- **Spuren vergehen.** Jedes Ding in der Welt hat Ablauf, Höchstzahl und eine Art, es loszuwerden.

## 4 · Thessa: Die Welt ist ihr Instrument

**Ein Satz:** Thessa stellt Elemente in die Welt und bringt sie im richtigen Moment zum Klingen.

### 4.1 Eine Tabelle für alles

Zeile: was Thessa wirkt. Spalte: was es trifft. Die Regel gilt immer gleich, egal welcher Skill das Element bringt.

| | Wasser (Teich, Nasse) | Stein (Fels, Mauer, Ring) | Flamme | Eis (Boden, Gefrorene) |
| --- | --- | --- | --- | --- |
| **Feuer** | Dampf, nimmt die Sicht | Splitter in Schussrichtung | Lodert auf, brennt weiter | Zerspringt mit Wucht |
| **Wasser** | Teich wird größer | Schlamm, bremst stark | Löscht zu Dampf | Eis hält länger |
| **Luft** | **Gefriert** | Rollt los | Wandert mit dem Wind | Eis splittert flach nach vorn |
| **Erde** | Schlamm | Wächst zusammen | Glutfels, brennt bei Berührung | Eis bricht, wirft hoch |

Blitz ist kein fünftes Element, sondern der Zünder: Er läuft über Nasse, Teiche und eigene Steine und entlädt sich auf Knopfdruck. Er hat keine eigene Sphäre.

**Wichtigste Änderung:** Frieren hängt nicht mehr an einer Taste, sondern an *Luft trifft Wasser*. Dadurch brauchen Wasser und Luft einander. Heute macht das der gehaltene Frost auf W allein. Nass sein ist dabei die Warnung: Wer trocken bleibt, kann nicht eingefroren werden.

### 4.2 Zauber

| Zauber | Tippen | Halten | Nachdrücken | Liest | Antwort des Gegners |
| --- | --- | --- | --- | --- | --- |
| **Glutlanze** | Feuerball | Lanze, doppelte Reichweite | – | Ring: Jeder Schuss nimmt einen Stein mit, wird zum Glutgeschoss und schlägt schwerer ein. Volle Lanze nimmt alle | Quer laufen, Ring herauslocken |
| **Quell** (heute Flut und Frost) | Teich am Zeiger, bremst und macht nass. Kein Schaden | Teich nach 0,2 s, beim Loslassen schießt ein Strahl hoch: Schaden und Hochwerfen | – | Vorhandene Teiche: Der Strahl kommt auch dort | Teich verlassen. Der Strahl braucht immer 0,4 s |
| **Steinring** (heute Felsbruch) | Ein Fels bricht am Zeiger hervor, wirft hoch, bleibt | Thessa zieht drei bis sechs Steine in einen Ring um sich. Jeder fängt einen Schuss ab | Ring zerbricht: Splitter in alle Richtungen, nahe Gegner fliegen weg | Teich unter Thessa: Schlammring, bremst statt zu stoßen | Schwache Schüsse verbrauchen die Steine. Nach dem Zerbrechen angreifen |
| **Sphären** | Älteste schicken | Alle schicken | Auf Thessa selbst: trinken | Element des letzten Zaubers | Siehe 4.3 |
| **Steinwall** | Mauer quer | Breiter, Umschalt längs | Mauer kippt um, Splitter nach vorn | Ring: Die Steine wandern in die Mauer, sie hält mehr aus | Zerschlagen, umlaufen |
| **Feuerwand** | Flammen quer | Breiter | – | Wind trägt sie weiter | Durch Dampf oder Wasser gehen löscht den Brand |
| **Blitzschlag** | Ziel, Fels, Teich oder Ring anklicken, der Strom läuft weiter zum Zeiger | – | Entlädt ihn dort, wo er gerade ist. Nasse sind betäubt, Teiche knistern erst 0,4 s | Nasse, Teiche, eigene Felsen, Steinring | Trocken bleiben, Abstand zu Mitspielern, Felsen zerstören |
| **Sog** | Zieht zur Mitte | – | – | Nimmt Teiche, Flammen und Steine mit, die darin kreisen | Dagegen laufen, er zieht nur stetig |
| **Windsprung** | Sprung | – | Zurück zum Wirbel | Über Wasser: Die Bahn gefriert | Den Wirbel besetzen |
| **Quellsegen** | Schild, darunter ein Teich | – | – | Trinkt eine Wassersphäre für mehr Schild | Schild aussitzen, Teich meiden |
| **Eishülle** | Unverwundbar, unbeweglich | – | Früher aufbrechen | Steinring friert ein und zersplittert mit | Weggehen, beim Aufbrechen zurückkommen |
| **Windstoß** (Leertaste) | Schiebt weg, Thessa fliegt zurück | – | – | Alles in der Tabelle, Zeile Luft | Herauslocken, dann springen |
| **Weltenklang** | Siehe 4.4 | | | | |

**Der Quell als Gedankenspiel.** Beim Halten sieht der Gegner den Teich sofort. Thessa darf den Strahl im Teich noch verschieben und bis zu 1,2 s hinauszögern. Wer zu früh ausweicht, wird getroffen. Wer ruhig bleibt und läuft, kommt heraus.

**Der Ring als Entscheidung.** Dieselben Steine sind Schutz, Munition, Baustoff oder Befreiungsschlag. Man bekommt immer nur eines davon.

### 4.3 Sphären mit Charakter

Höchstens fünf, geladen durch Grundangriffe im Element des letzten Zaubers. Jede Sphäre wird genau einmal verbraucht, auf einem von drei Wegen:

| Element | Geschickt (Ziel anklicken) | Berührt (Gegner läuft hinein) | Getrunken (Thessa anklicken) |
| --- | --- | --- | --- |
| **Feuer** | Brand über drei Sekunden | Kleiner Brand | Nächster Feuerzauber lädt schneller |
| **Wasser** | Macht nass | Macht nass, bremst kurz | Heilt leicht |
| **Luft** | Schiebt weit, kühlt Nasse stark ab. Erst die zweite friert | Schiebt zur Seite | Kurz schneller |
| **Erde** | Rückstoß, unterbricht | Rückstoß | Ein Stein mehr im Ring, sonst kleiner Schild |

- **Schutz mit Preis.** Berührung verbraucht die Sphäre. Ohne Verbrauch wäre das ein Dauerschaden, gegen den Nahkämpfer nichts tun können. Je Gegner löst höchstens alle 0,5 s eine aus.
- **Reihenfolge zählt.** Die vorderste Sphäre fängt ab. Wer „Erde, Erde, Feuer“ lädt, schützt sich anders als „Wasser, Luft“.
- **Heilung bleibt klein.** Eine Wassersphäre gibt rund 3 % Leben, im Wettkampf weniger.
- **Lesbar.** Sphären schweben klein auf Schulterhöhe, der Steinring groß auf Hüfthöhe.

### 4.4 Weltenklang neu (gebaut)

Heute fallen vier Elemente der Reihe nach vom Himmel, egal was vorher war. Der Zauber steht allein. Neu: **Weltenklang bringt alles zum Klingen, was Thessa im Kreis stehen hat.** Teiche schießen hoch, Steine bersten, Flammen lodern auf, Wirbel fallen zusammen. Alles nach 1,1 s Warnung und mit einer gemeinsamen Schadensgrenze.

Leeres Feld: ein schwacher Windstoß. Drei Elemente am selben Ort: das größte Bild im Spiel. Die Antwort ist, das Feld vorher aufzuräumen oder den Kreis zu verlassen.

### 4.5 Kunststücke, die man jahrelang übt

- **Gefrorener Brunnen.** Quell halten, Strahl wirft hoch, Windstoß in den Strahl: Der Gegner friert beim Landen ein.
- **Sechs Schüsse.** Ring, dann sechs Feuerbälle im Takt der Grundangriffe, jeder mit Stein, dazwischen fünf Sphären laden.
- **Glutsturm.** Feuerwand, Sog, Windstoß: Die Flammen kreisen und wandern.
- **Rückwärtsmauer.** Fels hinter sich, Windsprung darüber, Ring zerbrechen: Der Verfolger prallt gegen den Fels.
- **Der Dirigent.** Teich, Fels und Flamme an drei Stellen, Sog holt sie zusammen, Weltenklang.

## 5 · Nyra: Sie ist nie nur an einem Ort

**Ein Satz:** Klingen, Schatten und Mauern sind Anker. Wo ein Anker ist, kann Nyra im nächsten Moment sein.

### 5.1 Vier Regeln für alles

1. **Anker.** Liegende Klingen, der Schatten und harte Wände halten den Faden. Nur eigene Klingen und der eigene Schatten zählen.
2. **Echo.** Der Schatten macht jeden Angriff nach, von seinem Platz aus.
3. **Mond.** Verschiedene Trefferarten füllen den Mond, dieselbe Art zählt nicht zweimal. Voller Mond wird mit dem nächsten Hieb zerrissen.
4. **Dunkelheit.** Im Nebel, in der Kuppel und nachts im Schatten von Bäumen ist Nyra leiser. Licht und Treffer verraten sie.

### 5.2 Skills

| Skill | Tippen | Halten | Nachdrücken | Liest | Antwort des Gegners |
| --- | --- | --- | --- | --- | --- |
| **Mondklinge** | Werfen, prallt ab, bleibt liegen | Bogenwurf: Die Mausbewegung beim Halten krümmt die Bahn um Deckung, die Klinge bleibt am Zeiger liegen | Beide zurückrufen | Schatten wirft mit | Nicht auf der Linie zwischen Nyra und Klinge stehen |
| **Schattenbild** | Schatten vorausschicken | Spiegelgang: Der Schatten läuft spiegelverkehrt zu Nyra | Plätze tauschen | – | Der Schatten ist sichtbar und hat nur wenige Sekunden |
| **Fadenhaken** | Wand, Gegner, Monster, eigene Klinge oder Schatten | – | Im Flug umlenken | Alle Anker. An der Klinge hebt Nyra sie im Vorbeiflug auf | Faden mit einer Mauer blocken, vom Anker wegbleiben |
| **Gegenschnitt** | Parieren | – | – | Schatten in der Nähe: Er führt den Gegenschlag, Nyra bleibt stehen | Mit einem Grundangriff herauslocken |
| **Klingentanz** | Hiebfolge | Länger tanzen, solange SP reichen | – | Am Faden: ein Wirbel. Mit Gift: verteilt es | Weglaufen, Nyra ist dabei langsamer |
| **Giftklinge** | Klingen vergiften | – | – | Klingen, Schatten und Tanz tragen es. Voller Mond lässt es auf einmal wirken | Abstand, bis es ausläuft |
| **Nebelgang** | Unsichtbar | – | Trugbild losschicken | Die Kuppel verlängert ihn | Flächen legen, auf Spuren im Gras achten |
| **Finsternis** | Kuppel | – | Kuppel zieht sich zusammen und zeigt Nyra alle darin | Schatten und Klingen darin kehren sofort zurück | Hinausgehen, der Rand ist sichtbar |
| **Diebesgriff** | Schild und Tempo stehlen | – | Beute mit der nächsten Klinge werfen | Zuletzt benutzter Skill des Ziels | Vorher etwas Unwichtiges wirken |
| **Mondsturz** | Siehe 5.3 | | | | |

**Beute je Klasse.** Der Diebesgriff nimmt eine kleine Eigenheit mit, die die nächste Klinge trägt. Von Thessa eine Sphäre, von Kael einen Rückstoß, von Liora mehr Reichweite. Ein Eintrag je Klasse, bewusst keine kopierten Fähigkeiten.

### 5.3 Mondsturz neu (gebaut)

Nyra steigt auf, der Kreis folgt 0,35 s dem Zeiger und steht dann fest, danach bleibt rund eine halbe Sekunde zum Ausweichen. **Beim Einschlag antwortet jeder Anker im Kreis:** Klingen springen hoch und schneiden, der Schatten stürzt mit. Zwei Klingen und der Schatten füllen so den Mond in einem Moment.

Hingerichtet wird nur unter der sichtbaren Marke am Lebensbalken. Ohne Anker ist es ein Sprung mit mittlerem Schaden.

### 5.4 Kunststücke, die man jahrelang übt

- **Dreieck.** Klinge links, Schatten rechts, Haken an die Klinge, tauschen: vier Orte in rund einer Sekunde.
- **Spiegelschere.** Spiegelgang so laufen, dass Nyra und Schatten den Gegner in die Mitte nehmen, dann Klinge. Beide Würfe kreuzen sich in ihm.
- **Fremder Gegenschlag.** Schatten neben den Gegner, aus der Ferne parieren.
- **Mondfinsternis.** Kuppel, zwei Klingen, Mondsturz: Alle Anker antworten, während draußen niemand etwas sieht.
- **Der Köder.** Klinge offen liegen lassen. Wer sich darauf stellt, um sie zu sperren, steht auf der Linie des Rückrufs.

## 6 · Von Level 1 bis 99

Zwei getrennte Wege. **Kampf** wächst über Skillpunkte im Baum wie heute. **Weltkräfte** kommen fest mit dem Base-Level, kosten keine Punkte und wirken in Wettkämpfen nicht. So darf Level 99 in der Welt göttlich sein, ohne ein Duell zu entscheiden.

| Base | Abschnitt | Nyra | Thessa | Was man fühlt |
| --- | --- | --- | --- | --- |
| 1 | Reisende | Laufen, drei Skills | Laufen, drei Zauber | Die Welt ist groß |
| 10 | Erster Griff | Haken zieht über Zäune und niedrige Mauern | Trittsteine: zwei Steine im flachen Wasser | Ich kann abkürzen |
| 25 | Eigene Wege | Haken schwingt über Bäche und Schluchten | Wasser gefriert unter den Füßen, solange Thessa läuft | Der Fluss ist kein Ende mehr |
| 40 | Über der Welt | Über Dächer und Mauerkronen laufen | Auf einer Welle den Fluss entlang reiten | Gelände wird Straße |
| 55 | Für andere | Faden bleibt kurz als Seil für die Gruppe | Steinbrücke für die Gruppe | Andere brauchen mich |
| 70 | Herrschaft | Schattenschritt: von Schatten zu Schatten in Sichtweite | Windritt: gleiten von jeder Höhe | Ich bin schneller als die Welt |
| 85 | Himmel | Nachtrabe als Flugtier | Sturmwolke als Flugtier | Ich sehe alles von oben |
| 99 | Vollendung | Mondgang: nachts frei über jedes Gelände, eine Spur aus Mondlicht | Wetterruf: Regen, Wind oder Sonne für alle in der Umgebung | Andere bleiben stehen und schauen |

- **Sichtbar.** Bei jedem Abschnitt ändern sich Haltung, Laufstil, Kleidung und Leuchten. Nyras Klingen werden vom Stahl zum Mond. Thessas Sphären und Haar tragen Wetter.
- **Alle Klassen fliegen.** Ab 60 ein Reittier am Boden, ab 85 ein Flugtier. Klassen ohne eigene Wasserkraft kommen damit überall hin. Der Weg dorthin bleibt eigen.
- **Grenzen.** Kein Flug in Gebäuden, Gießerei, versunkenen Hallen, Festungen und Wettkämpfen. Wer angreift oder getroffen wird, landet. Ernte, Kisten und Begegnungen verlangen Füße am Boden.
- **Nichts wird übersprungen.** Hauptwege und Brücken bleiben der schnellste Weg für Neue. Höhere Kräfte öffnen zusätzliche Orte: Inseln, Dächer, Felsnadeln.

**Technische Wahrheit.** Unsere Welt rechnet Positionen in der Ebene. Fliegen heißt: Wasser, Schluchten und Zäune gelten nicht, die Höhe wird gezeichnet. Das reicht für alles in der Tabelle. Kämpfe in mehreren Höhen gehen damit nicht, und ich empfehle sie auch nicht.

## 7 · Konter und Fairness

**Werkzeuge, die jede Klasse hat:** laufen, ausweichen, im Aufladen unterbrechen, Dinge in der Welt zerstören, Sicht nehmen, warten bis etwas abläuft.

| Stärke | Bezahlt mit |
| --- | --- |
| Thessa kontrolliert Raum | Ohne Aufbau schwach, langsam beim Laden, Windstoß selten |
| Thessa schützt sich mit Ring und Sphären | Beides ist dann als Munition weg |
| Nyra ist überall | Jeder Anker ist sichtbar, läuft ab und lässt sich besetzen |
| Nyra richtet hin | Wenig Leben, Marke für alle sichtbar, der Kreis steht vor dem Einschlag still |

**Schwächen gegen spätere Champions.** Jede neue Klasse bekommt mindestens eine Antwort auf Felder (zerstören, durchqueren) und eine auf Beweglichkeit (festhalten, aufdecken). Ein Nachteil von 40 zu 60 ist gewollt, aussichtslos ist nie gewollt.

**Heute ist das nicht erfüllt.** In 360 Bot-Duellen je Paarung gewinnt Nyra 88 % gegen Thessa (vor Ring, Sphärenschutz und Frieren über Luft 95 %) und verliert 84 % gegen Kael. Die neue Nahabwehr hilft also, reicht im Bot-Duell aber noch nicht.

## 8 · Balance per Zahl

- **Eine Tabelle.** Alle Werte beider Champions ziehen aus dem Code in eine Datei: Schaden, Zuwachs je Level, Abklingzeit, Kosten, Reichweite, Breite, Warnung, Dauer, Höchstzahl. Regeln lesen nur noch daraus. Buchtext und Anzeige ebenso, damit nichts auseinanderläuft.
- **Drei Hebel je Champion.** Gesamtschaden, Haltbarkeit und Beweglichkeit lassen sich mit je einer Zahl drehen, Wettkampf getrennt von der Welt.
- **Leitplanken als Test.** Warnzeit mindestens 0,4 s, Kontrollkette höchstens 1,5 s, jedes Level spürbar, Anzeige gleich Wirkung. Verletzt eine Zahl das, schlägt der Test an.
- **Drei Könnensstufen.** Bots als Anfänger, Geübte, Meister. Ziel: gleiche Stufe gegen andere Klassen 40 bis 60 %, Meister gegen Anfänger über 90 %.
- **Bots sind keine Menschen.** Sie zeigen Ausreißer, nicht Spaß. Dein Spielgefühl entscheidet.

## 9 · Aussehen und Bewegung

- **Drei Takte je Skill:** Ausholen, Treffer, Nachklang. Tippen holt kurz aus, Halten sichtbar lang.
- **Trefferstopp.** Zwei bis fünf Bilder nur in der Darstellung, je nach Wucht. Groß nur bei Vollmond, Splittern und Weltenklang.
- **Übergänge.** Jeder Skill bekommt eine Endhaltung, aus der der nächste beginnt. Nyra landet aus dem Haken im Lauf, im Hieb oder im Wurf, nicht immer gleich.
- **Thessa dirigiert.** Jedes Element hat eine Geste: Erde aus der Hüfte, Wasser aus dem Handgelenk, Luft aus der Schulter, Feuer aus der Brust. Gegner lesen das Element an der Haltung.
- **Nyra bleibt still, bis sie zuschlägt.** Tiefe Haltung, harte Pausen, dann ein Bild lang verwischte Bewegung. Der Schatten bewegt sich immer einen Moment später.
- **Ruhe.** Alltägliche Skills werden leiser gezeichnet als heute, damit die großen Momente groß wirken.

**Grenze.** Figuren entstehen per Skript. Bewegungen, Licht und Effekte kann ich deutlich verbessern. Für Modelle auf dem Niveau großer Studios bräuchten wir gekaufte Modelle oder Artists.

## 10 · Was ich bewusst nicht vorschlage

- **Halten auf jeder Taste.** Bei Klick-Skills wie dem Diebesgriff brächte es nur eine Regel mehr.
- **Sphären, die dauerhaft Schaden machen.** Siehe 4.3.
- **Mehr als acht Tasten.** Tiefe kommt aus Verbindungen.
- **Göttliche Kräfte im Wettkampf.** Dort zählt nur Können.

## 11 · Reihenfolge

| Schritt | Inhalt | Danach |
| --- | --- | --- |
| 1 | Wertetabelle und Leitplanken als Tests. Für beide gebaut (`MageTable.cs`, `NightTable.cs`) | – |
| 2 | Thessa: Quell, Steinring, Sphären mit drei Wegen, Luft friert Wasser, Blitz. Gebaut, Bewegungen und Effekte poliert | **Du spielst** |
| 3 | Nyra: Haken an Klinge und Schatten, Bogenwurf, Spiegelgang. Gebaut | **Du spielst** |
| 4 | Weltenklang und Mondsturz neu (gebaut), übrige Verbindungen (offen) | Balance in drei Könnensstufen |
| 5 | Animationen, Effekte, Töne für alles, was geblieben ist | **Du spielst** |
| 6 | Weltkräfte Level 10 bis 55 | – |
| 7 | Weltkräfte 70 bis 99, Reit- und Flugtiere | Maßstab für die übrigen Klassen festhalten |

Grafik kommt nach dem Gefühl. So polieren wir nichts, was du danach wegwirfst. Schritt 2 lässt die Struktur des Skillbaums unverändert, dein Spielstand soll dabei gültig bleiben. Ändert ein späterer Schritt das, sage ich es vorher.
