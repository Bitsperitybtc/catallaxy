# Wie eine Region wächst

[Brückenhain und die Glockenauen](GLOCKENAUEN.md) · [Der hängende See](SEE.md) · [Geprüfte Übergänge](../../captures/mvp/M09/region/reise/Erweiterung.log)

## Erst ein Ende, dann der Anschluss

Am Westende steht eine arbeitende Kelter. Solange jenseits der Apfelbäume kein weiteres Tal existiert, gehört der Platz der Ernte. Auf dem Südsteg kommen Boote an. Oben an der gebrochenen Wasserleitung beginnt der Abstieg. Überall kann man umkehren, eine Runde schließen oder einem anderen Menschen einen Ort zeigen. Eine spätere Erweiterung beginnt mit einem Grund, warum sich dort etwas verändert.

Die Oststraße ist das erste ausgeführte Beispiel. Vom Forsthaus über die Weidenbrücke in den Flüsterforst. Am östlichen Kartenrand lässt sich von **Zum Flüsterforst** auf **Fernwege** wechseln. Auf der Fernkarte weist **Glockenauen** auf die andere Seite desselben Übergangs. Man geht einfach weiter. Position, Gruppe und Eingaben bleiben erhalten.

![Übergang am Waldrand](../../captures/mvp/M09/region/reise/Liora-Waldrand.png)

![Rückweg auf der Karte der Fernwege](../../captures/mvp/M09/region/reise/Liora-Handelsweg.png)

## Was zusammengehört

| Baustein | Verantwortung |
| --- | --- |
| [LandSurvey und Contour](../../sim/Play/LandscapePlan.cs) | Vermessener Rand, Straßen, Landmarken und Brücken in Metern. Lokale Kennungen überdauern eine Umbenennung. |
| [LandSheet und LandAtlas](../../sim/Play/LandAtlas.cs) | Das Gebiet beansprucht einen Umriss und bestimmt darin den begehbaren Boden. Das erste Blatt besitzt Vorrang. Ein Anbau kann bereits vermessenen Boden nicht stillschweigend übermalen. |
| [Seam](../../sim/Play/Bellvale.cs) | Die beiden Seiten eines offenen Landwegs. Die Endpunkte liegen auf trockenem Grund im richtigen Gebiet und lassen sich auf der jeweiligen Karte wiederfinden. Die Verbindung muss zu Fuß in jeder Richtung frei sein. |
| [Footpath](../../sim/Play/Footpath.cs) und [ClickRoute](../../sim/Play/ClickRoute.cs) | Die lange Route verwendet das einmal pro Atlas abgeleitete Meter-Raster. Kurze Zeigerbefehle prüfen engere Ecken. Die Welt prüft jeden ausgeführten Schritt selbst. |
| [Kartografie](../../sim/Play/Cartography.cs) | Die Zeichnung hat eine Hin- und Rückrechnung zwischen Bildpunkt und Ort. Eine Nadel gehört zur Weltposition, auch wenn die Karte neu gezeichnet wird. |
| [Bellwalk](../../sim/Play/Bellwalk.cs) und [Bellhouse](../../sim/Play/Bellhouse.cs) | Entdeckungen, Begrüßungen und Andenken bleiben an der Figur. Eine Erinnerung verwendet eine gleichbleibende Kennung. |

### Ein neues Tal

1. **Einen vollständigen Rundweg planen.** Wo läuft man allein? Wo lässt sich zusammen kämpfen? Wie kommt man ohne besondere Klasse zurück? Aus jeder Einmündung muss die nächste Landmarke zu erkennen sein.
2. **Umriss und Landwege anlegen.** Für einen direkten Anbau ein eigenes Blatt mit Begrenzung, Ufer, begehbarem Boden und Kartenprojektion definieren. Den alten Ort behalten. Die neuen Seiten am alten Ort mit einem oder mehreren Übergängen verbinden. `Extend` liefert eine neue Ausgabe des Atlas. Für die neu gebaute Welt verwenden Spiel und Weltprozess dieselbe Ausgabe.
3. **Die Welt sichtbar machen.** Wege, Bauwerke, Wälder, Gelände und Ufer aus den Vermessungsdaten gestalten. Kollision und Sichtfeld bei jedem Engpass prüfen. Der [Kartenbau](../../art/atlas/print.sh) liest die vermessenen Daten der Glockenauen. Eine eigene Illustration, der Übergang auf der Nachbarkarte, Klang, Tiere und persönliche Funde gehören zur Gestaltung des neuen Orts.
4. **Rückwege testen.** An beiden Enden stehen, in beide Richtungen klicken, den längeren Weg laufen, eine Markierung setzen. Danach einen bestehenden Spielstand und einen im neuen Gebiet prüfen. Abschließend mit zwei Gästen im normalen Spiel laufen, darunter eine Person mit noch leerer Karte.

Der Oberflächenstreifen reicht derzeit von −180 bis unter 120 Metern auf der Nord-Süd-Achse. Unterhalb und oberhalb liegen der hängende See, die alte Gießerei und Grauwacht auf eigenen Ebenen der Simulation. Ein weiterer Landstrich kann seitlich wachsen. Für einen großen Kontinent nach Norden oder Süden muss der Höhenraum eine eigene Kennung erhalten oder die Reise über einen eigenen Übergang führen. Das gilt auch für eine Fähre, deren Ziel nicht durchgehend begehbar ist. Die Prüfung eines Landwegs darf dort keine unsichtbare Brücke schaffen.

## Woran die Erweiterung tatsächlich gemessen wird

Der [Test](../../tests/AtlasChecks.cs) erzeugt für sich allein ein Stück Land westlich der Kelter. Die neue Flussquerung liegt abseits der geraden Linie. Ein dort begonnener Rückweg endet in Brückenhain. Die ursprüngliche Welt enthält diesen Ort zu keinem Zeitpunkt.

- Vor dem Anbau werden die Kollisionsregeln des bisherigen Gebiets mit jedem ganzzahligen Bodenpunkt verglichen. Alle 84.162 begehbaren Punkte behalten auch nach dem Anbau ihren bisherigen Eigentümer im Atlas.
- Eine Figur legt am alten Ort eine Markierung an, entdeckt einen Seitenweg und speichert. Sie startet auf der erweiterten Karte, geht über die neue Brücke, setzt eine weitere Nadel, lädt dort neu und kehrt über die Kelter und die östliche Landstraße zurück. Vier Wege und 6.567 Bewegungsbefehle.
- Das Spiel lehnt unter anderem ein abgetrenntes Gebiet, einen Ankunftsort im Wasser, einen mitten im Fluss unterbrochenen Landweg, eine doppelt belegte Kennung und eine außerhalb ihrer Karte liegende Ankunft ab.
- Die automatische Probe prüft Geometrie, Zeigerweg, Eingaben, Markierungen und Speicherung. Eine neue Landschaft braucht weiterhin ihre eigene visuelle Gestaltung und die Spielprobe am Bildschirm.

Im Projektverzeichnis läuft der Versuch mit `.tools/dotnet/dotnet run -c Release --project tests -- --atlas-growth`. Er ist auch Teil von `./catallaxy test`.
