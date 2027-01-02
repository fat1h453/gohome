---
tags:
  - ki-auftrag
  - go-home
status: 01 bis 13 in Arbeit, Unity-Tests bestanden, Abnahme offen
stand: 2027-01-02
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan · Go Home

Stand 02.01.2027. Vor der Umsetzung den Kontext [[CLAUDE]] lesen. Alle Aufträge der Etappe stehen in diesem Dokument.

## Umsetzungsstand vom 02.01.2027

Die ursprünglichen Aufträge und Abnahmekriterien stehen unten. Die Unity-Prüfungen sind in [[BUGFIXES]] beschrieben, die Regler in [[Debugmenu]]. Die Abnahme auf dem Steam Deck mit Controller und 60 Bildern/s steht für alle Punkte aus.

| Nr. | Im Spiel | Noch zu prüfen oder zu ergänzen |
|---|---|---|
| 01 | Zwei Wetterschalter, Stuntbetrieb mit Looping und Kollision entfernt | Rundfahrt und Tonvergleich |
| 02 | Einblendzone für Stadtmodelle, Licht, Werbung, Verkehr und Zuschauer, auch in einfacher Grafik | Rundfahrt mit Höchsttempo |
| 03 | Feste Rennschritte, Kurventempo, Überholen, Windschatten, Rempler und fünf einzeln einstellbare Gegner | Balance im selbst gefahrenen Rennen |
| 04 | Schranke mit Rückstoß, Einfahrt aus drei Winkeln und Rücksprung nach dem Sieg geprüft | Kameraführung am Controller |
| 05 | Verlängerte Strecke, Wechselkurven, Fernmodell und durchgängige Ausfahrt | Sichtprüfung der gesamten Runde |
| 06 | Zuschauer, Fahnen, Schilder, Verkäufer, Kameradrohnen, Livebild, vier englische Ansagen, Stadionrufe und Feuerwerk | Tonmischung im laufenden Rennen |
| 07 | Beide Szenen einzeln überspringbar, Helfer, Kinder, Bürsten, Feuerwehr mit Wasserstrahl, Schaum und Poliertücher | Abstände bei abweichenden Fahrzeuggrößen |
| 08 | Reaktionen auch für andere Fahrzeugtypen, Rostmuster auf dem Lack getrennt von Schmutz | Dichter Verkehr und historische Speicherstände |
| 09 | Fester Mittelpunkt, Abstand zur Roboterflugbahn vor dem Landeanflug, Landeort folgt Größe und Position | Sichtprüfung bei extremen Koordinaten |
| 10 | Wartezeit, Müllhelikopter mit drei Hebemagneten und durchgehendem Rotorgeräusch, Abwurf und freie Steuerung | Lautstärke und Greifer im Spiel |
| 11 | Aufstehen, Helfer mit seitlichem Abstand, bewegte Decke und Lampe | Alternative Landepositionen |
| 12 | Vier Bildschirmseiten, Wechsel zur Flugkamera ohne altes Rennbild, Spottreaktion mit Ton | Blickwinkel aus fahrenden Fahrzeugen |
| 13 | Freie Saatplätze beim Weltaufbau, Sammeln, Pflanzen, drei Wachstumsstufen und Speicherstand | Fußwege in weiteren Welten |

### Ergänzungen aus dem Spieltest

Unter **P → City life → Arena** lässt sich das Grundtempo jedes Gegners separat ändern. Nach dem Sieg führt die Fahrt vom Podest geradeaus zur festen Schranke. Mit Anlauf zurück in die Stadt springen. Unter **P → Motorcycle → Rider Height** gibt es für acht Fahrzustände je einen Höhenregler für Fahrer und Inuit. **Free ride** hält die Geradeausfahrt fest und **Auto** gibt die Steuerung wieder frei. Bedienung und Standardwerte stehen in [[Debugmenu]].

## Ausführung

- Logik und Abläufe: Sonnet (Sonnet 5.6)
- Komplexe Konzipierungen (Rennphysik, Arena-Layout, Inszenierungen): an Opus (Opus 5.6) übergeben
- Modelle und Modellierung: `blender-opus`
- Reihenfolge: 01 → 02 (Stadt), dann 03 → 04 → 05 → 06 → 07 → 08 (Physik, Sprung, Arena, Show, Sieg, Status), danach 09 → 10 → 11 → 12 → 13 (Planet, Abholung, Ideen).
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
| 09 | Biomplanet mit festem Standort | Neu 1 | keine |
| 10 | Rauswurf und Müllhelikopter | Neu 2 | keine |
| 11 | Schrottplatz-Empfang nach dem Rauswurf | Neu 3 (Idee) | 10 |
| 12 | Stadtbildschirme zeigen den Rauswurf | Neu 3 (Idee) | 10 |
| 13 | Fundstücke vom Biomplaneten | Neu 3 (Idee) | 09 |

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

## 09 · Biomplanet mit festem Standort

- **Was:** Der Biomplanet hat einen festen Platz im Universum. Er wandert nicht mit und rückt nie neben den Roboter, auch nicht nach Reise, Neustart oder Laden.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Position des Planeten (X, Y, Z), Mindestabstand zum Roboter, sichtbare Größe aus der Ferne.
- **Abnahme:** Position vor und nach Reise, Neustart und altem Speicherstand identisch; Mindestabstand zum Roboter immer eingehalten. Planet bleibt erreichbar. Weltdaten-Reihenfolge und `Rand`-Aufrufe unverändert. Sichtprüfung bei 1280 × 800, Anflug per Controller.

## 10 · Rauswurf und Müllhelikopter

- **Was:** Nachdem Bike-Char und Inuit abgeworfen wurden, liegen sie X Sekunden da. Dann kommt ein Müllhelikopter, greift beide und wirft sie über dem Schrottplatz ab. Danach ist die Steuerung wieder frei.
- **Modelle (Opus):** Müllhelikopter mit drehendem Rotor und Greifer; Animationen für Liegen, Hochheben, Baumeln und Aufprall.
- **Regler (Debug-Menü P):** Wartezeit X (Standard 5 s), Anflug- und Flugtempo, Flughöhe, Abwurfpunkt, Abwurfhöhe, Lautstärke Rotor, Greifer und Aufprall, Szene erneut abspielen.
- **Abnahme:** Beide werden immer abgeholt und landen begehbar auf dem Schrottplatz, Bike inklusive. Keine Durchdringungen, kein Hängenbleiben, Optionen für Blitzlicht und reduzierte Bewegung wirken. 60 fps bei 1280 × 800, keine neue Pflichteingabe ohne Controller-Belegung.

## 11 · Schrottplatz-Empfang nach dem Rauswurf

- **Was:** Nach dem Aufprall rappeln sich beide langsam auf. Rostige Fahrzeuge heben den Kopf, eines schiebt ihnen wortlos eine Decke und eine flackernde Lampe zu.
- **Modelle (Opus):** Decke, Flackerlampe, Aufsteh- und Tröstbewegungen.
- **Regler (Debug-Menü P):** An/aus, Dauer, Zahl der Helfer, Lampenhelligkeit, Lautstärke.
- **Abnahme:** Läuft nur nach 10, überspringbar per Controller, blockiert keine Wege. 60 fps bei 1280 × 800.

## 12 · Stadtbildschirme zeigen den Rauswurf

- **Was:** Während des Helikopterflugs zeigen Werbetafeln der Stadt das Bild der beiden, Passanten-Fahrzeuge drehen sich spöttisch weg. Rein bildlich, ohne Schrift.
- **Modelle (Opus):** Kopfschütteln und Wegdrehen der Stadtfahrzeuge.
- **Regler (Debug-Menü P):** An/aus, Reaktionsradius, Anzeigedauer, Lautstärke Gelächter und Hupen.
- **Abnahme:** Nur während des Rauswurfs, danach normaler Bildwechsel, keine Staus. 60 fps bei 1280 × 800.

## 13 · Fundstücke vom Biomplaneten

- **Was:** Auf dem Biomplaneten liegen wenige leuchtende Samen. Auf dem Schrottplatz eingepflanzt, wächst daraus dauerhaft etwas Grün als Zeichen der Hoffnung.
- **Modelle (Opus):** Leuchtsamen, drei Wachstumsstufen, Pflanzstelle aus Altreifen.
- **Regler (Debug-Menü P):** Zahl der Samen, Wachstumszeit, Leuchtstärke, Lautstärke.
- **Abnahme:** Aufheben und Pflanzen mit vorhandener Aktionstaste des Controllers. Pflanzstand bleibt nach Speichern am Terminal, alte Speicherstände laden. 60 fps bei 1280 × 800.
