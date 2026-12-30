---
tags:
  - ki-auftrag
  - go-home
status: umgesetzt
stand: 2026-12-30
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan · Go Home

Stand 30.12.2026. Vor der Umsetzung den Kontext [[CLAUDE]] lesen. Dieser Plan ist der aktuelle Auftrag. Alle Anforderungen stehen direkt in dieser Datei, je Punkt ein Abschnitt. Pro Punkt nur den zugehörigen Abschnitt lesen.

Der Android-Build ist ausgenommen. Das Spiel muss auf dem Steam Deck verifizierbar sein.

**Premisse:** Auf dem Schrottplatz ist alles mechanisch, fast kaputt und traurig. Er liegt in der Pampa, ringsum ist nichts. Erst hinter dem Highway kommt die luxuriöse Stadt, in der alles glänzt und jeder glücklich ist. Dieser Spalt zwischen Arm und Reich ist der Kern der Etappe.

## Ausführung

- Logik und Abläufe: Sonnet (Sonnet 5.6)
- Modelle und Modellierung: Opus (Opus 5.6), Blender 5.3.1 headless über den Blender-MCP

## Aufträge

| Nr. | Abschnitt | Inhalt | Ausführung |
|---|---|---|---|
| 01 | [[#01 · Kamera beim Erdzoom sperren]] | keine manuelle Kamera während des Zooms | Sonnet |
| 02 | [[#02 · Erde nach dem Absturz sichtbar]] | Erde nie vollständig verdeckt | Sonnet |
| 03 | [[#03 · Schrottplatz: Premisse und Pampa]] | mechanisch, fast kaputt, ringsum nichts | Opus, Sonnet |
| 04 | [[#04 · Traurige Fahrzeuge]] | kein Springen, depressiv, leise Freude | Sonnet, Opus |
| 05 | [[#05 · Tristes Wetter und Regen]] | nur auf dem Schrottplatz | Sonnet |
| 06 | [[#06 · Motorradfahr-Animation]] | Figur und Inuit fahren sichtbar mit | Sonnet, Opus |
| 07 | [[#07 · Freie Fahrt auf dem Schrottplatz]] | nur Collider begrenzen | Sonnet |
| 08 | [[#08 · Durchdrehende Reifen]] | Gas im Stand qualmt | Sonnet, Opus |
| 09 | [[#09 · Rückwärts mit den Beinen]] | manuell zurückschieben | Sonnet |
| 10 | [[#10 · Die luxuriöse Stadt]] | befahrbare Fahrzeugstadt statt „To be continued“ | Opus, Sonnet |
| 11 | [[#11 · Alles im Debug-Menü]] | alle neuen Werte und Texte | Sonnet |

## Rahmen

- Keine neuen Pflichteingaben ohne Controller-Belegung. Optionen für Blitzlicht und reduzierte Bewegung gelten weiter.
- Frühere Funktionen bleiben, soweit dieser Plan sie nicht ändert.
- Die Geräteprüfungen der vorherigen Etappe sind noch offen, siehe [[BUGFIXES]].
- Status erst nach tatsächlicher Umsetzung und Prüfung in [[BUGFIXES]] eintragen.

## 01 · Kamera beim Erdzoom sperren

Status: umgesetzt, Gerätetest offen

- Solange der Kamerazoom zur Erde läuft (Hin, Halten, Zurück), bewegen Stick und Maus die Kamera nicht.
- Danach ist die Steuerung sofort wieder frei, ohne Kamerasprung durch aufgestaute Eingaben.
- Ansatz: `EarthReachCamera()` in `Rendering/Fernlicht.Camera.cs`.

Abnahme: Während des Zooms bleibt das Bild trotz Eingabe ruhig.

## 02 · Erde nach dem Absturz sichtbar

Status: umgesetzt, Gerätetest offen

- Nach dem Flugzeugabsturz darf die Erde nie vollständig verdeckt sein, weder von Bäumen noch von Gelände, Wrack oder Figur. Sonst hat die Kamerafahrt keinen Sinn.
- Ansatz: Die vorhandene Ausweichlogik (`EarthBearing`, `ClearestShift`, `TreesBefore` in `Rendering/Fernlicht.Heaven.cs`) auf alle Verdecker erweitern. Weltdaten und `Rand`-Folge bleiben unverändert.

Abnahme: An mehreren Absturzstellen ist beim Zoom der größte Teil der Erde zu sehen.

## 03 · Schrottplatz: Premisse und Pampa

Status: umgesetzt, Gerätetest offen

- Alles auf dem Schrottplatz ist mechanisch und fast kaputt: Rost, lose Teile, stotternde Antriebe, flackernde Lampen, quietschende Gelenke. Nichts läuft automatisch oder glatt.
- Ringsum ist nur leere Pampa: keine Stadt, keine Skyline, keine Lichter am Horizont.
- Die Stadt wird erst am Ende des Highways sichtbar.

Abnahme: Vom Schrottplatz aus ist in keiner Richtung etwas von der Stadt zu sehen.

## 04 · Traurige Fahrzeuge

Status: umgesetzt, Gerätetest offen

- Die Fahrzeuge springen nicht mehr, auch nicht beim Betteln (`begHop`) und beim Jubel (`BikeCheers`).
- Sie wirken depressiv: hängende Front, gesenkte trübe Scheinwerfer, langsames Seufzen, matter Blick zum Boden.
- Springt das Motorrad an, zeigen sie nur leise Freude: schwaches Blinken und leichtes Wippen, solange man fährt. Die Räder bleiben am Boden.
- Ansatz: `DrawLiveCar` in `World/Fernlicht.CarPlanet.cs`.

Abnahme: Kein Fahrzeug hebt vom Boden ab. Die Stimmung ist ohne Text erkennbar.

## 05 · Tristes Wetter und Regen

Status: umgesetzt, Gerätetest offen

- Auf dem Schrottplatz herrschen dauerhaft grauer Himmel, gedämpftes Licht, Dunst und ein schwerer, trister Regen mit Pfützen und leisem Prasseln.
- Dieses Wetter gibt es nur dort. Highway und Stadt sind trocken und klar. Die anderen Gebiete behalten ihr bisheriges Wetter.
- Der Übergang beim Sprung über den Zaun ist deutlich spürbar.
- Ansatz: `World/Fernlicht.Weather.cs`, `World/Fernlicht.Storm.cs`.

Abnahme: 60 Bilder/s auch bei vollem Regen. Ein Blitz, falls vorhanden, folgt der Blitzlicht-Option.

## 06 · Motorradfahr-Animation

Status: umgesetzt, Gerätetest offen

- Figur und Inuit stehen nicht mehr im Motorrad, sondern sitzen sichtbar darauf.
- Fahrer: Hände am Lenker, Knie angewinkelt, Füße auf den Rasten, Fuß am Boden beim Halt.
- Beifahrer: sitzt hinten und hält sich am Fahrer fest.
- Beide reagieren auf Beschleunigen, Bremsen, Kurvenlage, Sprung und Landung.
- Ansatz: `SeatSpot`, `SitOnBike`, `TickSeated` in `Story/Fernlicht.Motorbike.cs`. Gelenke oder Posenmodelle bei Bedarf durch Opus.

Abnahme: In keiner Kameraansicht durchdringen Beine oder Körper das Motorrad.

## 07 · Freie Fahrt auf dem Schrottplatz

Status: umgesetzt, Gerätetest offen

- Mit dem Motorrad ist der ganze Schrottplatz befahrbar. Nur Collider begrenzen die Fahrt, keine Spur und keine Lenkgrenze.
- Zaun, Wracks, Schrotthaufen und Aufbauten erhalten passende Collider. Niemand fährt durch sie hindurch oder bleibt dauerhaft hängen.
- Rampe und Sprung über den Zaun funktionieren weiter. Auf dem Highway bleibt die Fahrbahnbegrenzung.
- Ansatz: `BikeEdge` und `bikeTurnMost` in `Story/Fernlicht.BikePhysics.cs`, `World/Fernlicht.Collision.cs`.

Abnahme: Jede freie Fläche ist erreichbar, auch mit vollem Lenkeinschlag im Kreis.

## 08 · Durchdrehende Reifen

Status: umgesetzt, Gerätetest offen

- Gas im Stand lässt das Hinterrad durchdrehen und qualmen. Danach greift der Reifen und das Motorrad fährt los.
- Mit Qualm, Quietschen, Reifenspur und leichtem Ausbrechen des Hecks. Bei Nässe zusätzlich Spritzwasser.
- Eingabe wie bisher: Gas oder rechter Trigger.

Abnahme: Der Effekt erscheint nur beim Anfahren aus dem Stand.

## 09 · Rückwärts mit den Beinen

Status: umgesetzt, Gerätetest offen

- Kein motorischer Rückwärtsgang. Zurück geht es nur durch Schieben mit den Beinen.
- Im Stand Bremse oder linken Trigger halten: Die Figur stößt sich Schritt für Schritt nach hinten ab, langsam und ruckweise, Lenken bleibt möglich.
- Loslassen stoppt sofort.
- Ansatz: `bikeReverse` in `Story/Fernlicht.BikePhysics.cs`.

Abnahme: Die Beine bewegen sich passend zur Strecke, ohne über den Boden zu gleiten.

## 10 · Die luxuriöse Stadt

Status: umgesetzt, Gerätetest offen

### Auftrag

- „To be continued“ erscheint nirgends mehr, weder auf dem Schrottplatz noch in der Stadt. Auch die Vermerke „Fortsetzung folgt“ entfallen.
- Am Ende des Highways fährt man ohne Schnitt in die Stadt und bleibt auf dem Motorrad. Die Stadt ist frei befahrbar, begrenzt durch Collider.
- In der Stadt gibt es nur Fahrzeuge: keine Menschen, keine Tiere, keine anderen Wesen. Figur und Inuit sind Gäste auf dem rostigen Motorrad.
- Alles läuft mit Fahrzeugen, mühelos und vollautomatisch. Alle sind glücklich und leben in Saus und Braus.

### Konzept (Spielraum erlaubt)

| Ort | Was passiert | Gegenbild zum Schrottplatz |
|---|---|---|
| Stadttor | Schranke öffnet von selbst, roter Teppich rollt aus, Drohnen mit Konfetti | verschlossener Zaun |
| Waschpalast | Schaum, Bürsten und Politurroboter für jedes Auto, auch für das Motorrad | Rost und Dauerregen |
| Sprit-Brunnen | Treibstoff sprudelt aus goldenen Brunnen, Autos baden darin | leere Tanks |
| Teile-Boutique | Greifarme tauschen makellose Felgen nur zum Spaß, die alten fliegen weg | Teile aus Wracks reißen |
| Werkstatt-Spa | Fahrzeuge liegen auf Hebebühnen und werden massiert | Haken reißt Motorhauben ab |
| Parkturm | Lift parkt, dreht und präsentiert Sportwagen wie Schmuck | Schrotthaufen |
| Parade | Stretchlimousinen, Hupkonzert, Feuerwerk aus Auspuffrohren | Motor, der abwürgt |

- Leitmotiv: warmes Licht, sauberer Lack, sanfte Musik, geschmeidige Bewegungen. Das verrostete Motorrad fällt darin sichtbar auf.
- Die Fahrzeuge grüßen freundlich (Lichthupe, Hupe), ohne den Gegensatz zu bemerken.
- Eigene Entwürfe, keine echten Marken oder Automodelle.

### Ausführung

| Teil | Modell | Aufgabe |
|---|---|---|
| Gebäude, Stationen, Luxusfahrzeuge | Opus | Blender, headless, Fernmodelle nach [[BESTAND]] |
| Einfahrt, befahrbare Straßen, Collider | Sonnet | ersetzt das bisherige Halten am Stadtrand |
| Automatik und Verkehr | Sonnet | Abläufe der Stationen, Fahrwege |
| Entfernen von „To be continued“ | Sonnet | `DrawToBeContinued`, `story.toBeContinued`, `bike.more`, `LeaveCity` |

### Abnahme

- Übergang und Stadt laufen auf dem Steam Deck mit 60 Bildern/s. `FernPerf` misst Highway und Stadt mit.
- Jede Station ist mit dem Motorrad erreichbar. Man steigt nie ab.
- Speicherstände bleiben unberührt.

## 11 · Alles im Debug-Menü

Status: umgesetzt, Gerätetest offen

- Jeder neue Wert, jede Zeit, jeder Effekt, jede Lautstärke und jeder englische Text ist im Debug-Menü P einstellbar und in [[Debugmenu]] beschrieben.
- Dazu gehören: Kamerasperre, Sichtbarkeit der Erde, Stimmung der Fahrzeuge, Regen und Licht, Sitzposen, Fahrbereich, Reifenqualm, Schiebetempo, Stadt und Stationen.
- Sortiert in die vorhandenen Überpunkte, mit dem Controller bedienbar.
