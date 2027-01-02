---
tags:
  - ki-auftrag
  - go-home
status: 01 bis 08 umgesetzt, Abnahme von Hand offen
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan · Go Home

Stand 01.01.2027. Vor der Umsetzung den Kontext [[CLAUDE]] lesen. Alle Aufträge der Etappe stehen in diesem Dokument.

## Ausführung

- Logik und Abläufe: Sonnet (Sonnet 5.6)
- Komplexe Konzipierungen (Rennphysik, Arena-Layout, Inszenierungen): an Opus (Opus 5.6) übergeben
- Modelle und Modellierung: `blender-opus`
- Reihenfolge: 01 → 02 (Stadt), dann 03 → 04 → 05 → 06 → 07 → 08 (Physik, Sprung, Arena, Show, Sieg, Status).
- Jeder Abschnitt wird einzeln umgesetzt und geprüft.

| Nr. | Auftrag | Nutzerpunkte | Baut auf |
|---|---|---|---|
| 01 | Stadt: Wetter-Schalter, Looping und Bikes raus | 1, 2 | keine |
| 02 | Car City: Sichtweiten | 5 | 01 |
| 03 | Renntempo und Rennphysik | 3, 4 | keine |
| 04 | Bike-Sprung und tiefe Barriere | 6 | 03 |
| 05 | Riesenarena mit echter Streckenführung | 6, 8 | 02, 03, 04 |
| 06 | Arena-Inszenierung | 9 | 05 |
| 07 | Siegerehrung und Luxuswäsche | 10 | 06 |
| 08 | Siegerstatus: Ekstase und Rost | 7, 11 | 07 |

## Rahmen

- Keine neuen Pflichteingaben ohne Controller-Belegung. Optionen für Blitzlicht und reduzierte Bewegung gelten weiter.
- Frühere Funktionen bleiben, soweit dieser Plan sie nicht ändert.
- Spielwelt ohne erklärende Schrift. Wegweiser, Blicke, Bewegung, Licht und Bildzeichen vermitteln die Handlung. Formen weich und detailreich, Stimmung lebhaft und gemütlich. Kollisionen samt Kamera prüfen.
- Alle neuen Werte, Zeiten, Effekte, Lautstärken und englischen Texte sind im Debug-Menü P einstellbar und in [[Debugmenu]] dokumentiert. Das gehört zur Abnahme jedes Abschnitts.
- Bestehende Speicherstände bleiben gültig. Gespeichert wird nur am Speicherterminal.

## Stimmung der Orte (Leitkonzept)

Gilt für jeden Auftrag, der einen dieser Orte berührt: Modelle, Farben, Licht, Wetter, Sound, Musik, Bewegung, Verhalten und Texte. Beide Orte sind klar gegensätzlich.

- **Schrottplatz:** depressiv, verlassen, traurig, trist, verzweifelt. Die Emotion muss ankommen: Man fühlt sich bedrückt.
- **Stadt:** glamourös, teuer, luxuriös, stolz, prollig, arrogant, ignorant, sorglos, wohlhabend, modern, geregelt, sauber, fortschrittlich, geschäftig (Business), lebhaft, belebt, voller Touristen, geschützt. Das muss in jeder Hinsicht transportiert werden.
- **Gegensatz:** Zwei-Klassen-Gesellschaft. Wer vom Schrottplatz kommt, wird in der Stadt nicht akzeptiert und vergisst seine Herkunft nicht (bis zum Rennsieg, Abschnitt 08).
- **Abnahme:** Bilder und Tonaufnahme beider Orte nebeneinander bei 1280 × 800: Die Stimmung ist ohne Erklärung erkennbar.

## 01 · Stadt: Wetter-Schalter, Looping und Bikes raus

- **Was:** Ein Debug-Schalter deaktiviert nur den Regen in der Stadt. Der Schrottplatz-Look hat einen eigenen, davon unabhängigen Schalter. Der Looping und alle Bikes in der Stadt werden entfernt, samt Kollision, Sound und Abläufen daran. Das Bike des Spielers bleibt.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Regen Stadt an/aus; Schrottplatz-Look an/aus.
- **Abnahme:** Alle vier Schalterkombinationen geprüft, kein Schalter wirkt auf den anderen. In der Stadt weder Looping noch fremde Bikes, keine Lücken oder unsichtbaren Wände. Alte Speicherstände laden. Bild bei 1280 × 800, Menü per Controller bedienbar.

## 02 · Car City: Sichtweiten

- **Was:** Nichts ploppt beim Fahren sichtbar weg oder auf. Jede Objektgruppe in Car City bekommt eine eigene Distanz: Stadion/Arena, NPCs, Fahrzeuge, Tafeln, Werbebanner, Gebäude, Laternen, Bäume, Deko, Lichter, Effekte. Zuerst alle vorhandenen Distanzgrenzen erfassen, damit keine fehlt.
- **Modelle (Opus):** Nur falls für 60 fps nötig: vereinfachte Fernmodelle für große oder häufige Objekte.
- **Regler (Debug-Menü P):** Sichtweite je Gruppe, Gesamtfaktor, Weite der Einblendzone, Zurücksetzen auf Standard.
- **Abnahme:** Rundfahrt durch die Stadt bei Höchsttempo ohne sichtbares Aufploppen mit Standardwerten. Jeder Regler wirkt sofort. 60 fps bei 1280 × 800, Regler per Controller bedienbar.

## 03 · Renntempo und Rennphysik

- **Was:** Die Renngeschwindigkeit ist für das Bike und die Teilnehmer einstellbar. Die Teilnehmer bekommen eine komplette Rennphysik nach Vorbild von Rennspielen: Beschleunigen, Bremsen vor Kurven, Ideallinie, Kurventempo nach Radius, Haftung und Driften, Windschatten, Überholen und Ausweichen, Kollisionen mit Rückstoß, Fehler und Erholung, moderates Gummiband. Feste Simulationsschritte.
- **Modelle (Opus):** Animationen für Lenkeinschlag, Neigung in Kurven, Einfedern und Rempler, soweit vorhandene Modelle das nicht hergeben.
- **Regler (Debug-Menü P):** Höchsttempo Bike; Höchsttempo Teilnehmer; Gesamtfaktor Renntempo; Beschleunigung, Bremskraft, Haftung, Drift, Windschatten, Aggressivität, Fehlerquote, Streuung zwischen Fahrern, Gummiband-Stärke.
- **Abnahme:** Feld beendet ein volles Rennen ohne Steckenbleiben, Durchfahren oder Verlassen der Strecke. Tempo-Regler wirken im laufenden Rennen. Rennen ist gewinnbar und verlierbar. 60 fps auf 1280 × 800, Fahren per Controller.

## 04 · Bike-Sprung und tiefe Barriere

- **Was:** Das Bike kann springen. Die Arenaschranke ist eine tiefe, feste Barriere: Sie hebt sich nie, auch nicht beim Sprung, man springt einfach darüber. Wer dagegen fährt, wird abgebremst und zurückgeworfen.
- **Modelle (Opus):** Tiefe Barriere; Sprunghaltung und Landung für Bike und Fahrer.
- **Regler (Debug-Menü P):** Sprunghöhe, Sprungweite, Schwerkraft, Nachlaufzeit für späten Absprung, Barrierenhöhe, Rückstoß, Lautstärke Absprung und Landung.
- **Abnahme:** Sprung auf eigener Controller-Taste, ohne Doppelbelegung mit bestehender Aktion. Barriere bleibt immer unten, Überspringen gelingt aus normalem Anlauf, Anfahren führt zu keinem Hängenbleiben. Kamera bleibt über der Geometrie (1280 × 800).

## 05 · Riesenarena mit echter Streckenführung

- **Was:** Die Arena wird sehr viel größer, mit langen Kurven und Geraden nach Vorbild einer realen Rennstrecke (Vorschlag: Silverstone, eigene vereinfachte Form, kein Name im Spiel). Die Besucher sind in Originalgröße, also so groß wie die Fahrzeuge in der Stadt; Tribünen und Bauwerk sind entsprechend dimensioniert. Der Startpunkt liegt so, dass das Bike nach dem Eingang vorwärts in die Startbox fährt, ohne Wenden oder Zurücksetzen.
- **Modelle (Opus):** Neue Arena, Strecke mit Randsteinen und Banden, große Tribünen, Eingang, Startbox, Fernmodelle.
- **Regler (Debug-Menü P):** Arenamaßstab, Streckenbreite, Rundenzahl, Besucherzahl, Sichtweiten der Arena (Gruppe aus Abschnitt 02).
- **Abnahme:** Weg Eingang → Startbox nur vorwärts. Runde mit mehreren langen Kurven, Teilnehmer fahren sie sauber. Barriere aus 04 sitzt richtig. Keine Lücken, kein Aufploppen, 60 fps bei voller Tribüne auf 1280 × 800.

## 06 · Arena-Inszenierung

- **Was:** Die Arena lebt: Besucher jubeln und reagieren auf Überholen, Sprünge und Zieleinlauf. Stadiongeräusche mit Sprechchören und Hupen. Verkaufsfahrzeuge fahren durch die Reihen und bieten Snacks an. Drohnenkameras fliegen mit dem Feld. Ein riesiger Bildschirm zeigt das Rennen. Ein Moderator kommentiert sichtbar und hörbar. Dazu Flutlicht, Konfetti, Feuerwerk.
- **Modelle (Opus):** Jubelnde Fahrzeug-Besucher, Snack-Fahrzeuge, Kameradrohnen, Riesenbildschirm, Moderator mit Kanzel, Fahnen und Fan-Schilder ohne Schrift.
- **Regler (Debug-Menü P):** Jubelstärke, Zahl der Snack-Fahrzeuge und Drohnen, Bildschirm an/aus und Bildwechselzeit, Moderator-Häufigkeit und englische Texte, Lautstärken je Geräusch, Konfetti und Feuerwerk.
- **Abnahme:** Jubel folgt den Rennereignissen. Drohnen und Verkäufer behindern weder Fahrer noch Sicht. Blitzlicht- und Bewegungsoption wirken. 60 fps auf 1280 × 800.

## 07 · Siegerehrung und Luxuswäsche

- **Was:** Nach dem Sieg folgt eine inszenierte Preiskrönung mit Podest, Pokal, Moderator, Jubel und Drohnenkameras. Danach die Luxuswäsche: Fahrzeuge schrubben das Bike, ein Feuerwehrwagen schießt eine enorme Wassermenge, Damen-Fahrzeuge putzen und polieren, Kinder-Fahrzeuge wollen Autogramme. Beide Szenen sind überspringbar.
- **Modelle (Opus):** Podest, Pokal, Waschfahrzeuge mit Bürsten, Feuerwehrwagen mit Wasserwerfer, Damen-Fahrzeuge mit Putzzeug, Kinder-Fahrzeuge mit Autogrammkarten, Wasser, Schaum, Glanz.
- **Regler (Debug-Menü P):** Dauer je Szene und Schritt, Wassermenge, Schaum, Glanz, Zahl der Helfer und Kinder, Lautstärken, Szene erneut abspielen.
- **Abnahme:** Ablauf startet genau nach einem Sieg, endet mit freier Steuerung und blockiert auch ohne Texte nicht. Überspringen per Controller. Keine Durchdringungen mit dem Bike, 60 fps auch beim Wasserstrahl (1280 × 800).

## 08 · Siegerstatus: Ekstase und Rost

- **Was:** Nach dem Rennsieg dreht sich in der Stadt jedes Fahrzeug in der Nähe zum Bike und gerät in Ekstase: Hüpfen, Hupen, Scheinwerfer, Herzen; danach fährt es normal weiter. Dazu ein Rost-Fortschritt: Das Bike verliert mit jedem Story-Schritt sichtbar Rost, vom stark verrosteten Anfang bis glänzend nach Sieg und Wäsche.
- **Modelle (Opus):** Rost-Stufen für das Bike; Ekstase-Bewegungen der Stadtfahrzeuge.
- **Regler (Debug-Menü P):** Reaktionsradius, Drehtempo, Dauer und Stärke der Ekstase, Abklingzeit, Lautstärke; Rostanteil je Story-Stufe, Stufe zum Testen wählen.
- **Abnahme:** Ekstase nur nach dem Sieg, ohne Staus oder versperrte Wege. Rost folgt dem Story-Stand, auch nach dem Laden eines alten Speicherstands. 60 fps bei vielen reagierenden Fahrzeugen (1280 × 800).
