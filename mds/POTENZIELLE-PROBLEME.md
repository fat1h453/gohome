---
tags:
  - dokumentation
  - go-home
beschreibung: Risiken
---

# Risiken bei der Unity-Abnahme

[[CLAUDE|Kontext]] · [[ENTWICKLER|Integration]] · [[BUGFIXES|Prüffälle]]

Die folgenden Punkte ergeben sich aus dem Zusammenspiel der vorhandenen Systeme. Die Spalte rechts beschreibt die im Editor zu prüfende Absicherung.

| Priorität | Was schiefgehen kann | Absicherung und Nachweis |
|---|---|---|
| Hoch | Der Erfinder kann beim Friedenswechsel noch an der Liane hängen, gerade besiegt sein oder eine Dankesgeste ausführen. | Vor dem Rundgang einen gültigen Bodenübergang abwarten. Die gespeicherte Identität beibehalten, den Bauauftrag bei Bedarf vormerken. W1. |
| Hoch | Ein großer Bauradius startet die Analyse, obwohl der Affe noch vom Wrack zurückläuft. | Einstieg in den Bau vom späteren `craftReach` trennen. Analyse an fertige Werkstatt und Arbeitsposition binden. W2–W3. |
| Hoch | Nach Rückkehr ist der Troll bewusstlos, sitzt aber plötzlich am Feuer. Ein pauschales frühes Verlassen von `TickTroll` würde zudem die Schildaufnahme blockieren. | Bewegung und Höhenanpassung im K. o. ausnehmen. `TickRoast` und Berührungsprüfung für `shieldDropped` weiterführen. T1–T3. |
| Hoch | Wenn die alte Antenne schlicht gelöscht wird, kann der Jeti wieder eine abwerfen. Bei separat aktivierter Wiederholung kommt der ertrunkene Drache zurück. | Permanente Verlustmarker vor Beute, Funk, Transport und ruhendem Drachen prüfen. Altes Porträt ausnehmen. D2 und L1. |
| Hoch | Der neue Ruf bleibt wegen `realmVisited` still oder wird durch einen zweiten Timer verdoppelt. | Signal und Abholprüfung verwenden dieselbe ausgewählte Quelle. Bei besetztem Anflug Timer bei null halten. Nie `realmVisited` zur Umgehung löschen. L1–L2. |
| Hoch | `StoryHolds` sperrt höhere Abschnittsnummern und `HomeStory` verwirft unbekannte Heimsequenzen. | Eigene, explizite Bedingungen für Rutsche, Suche, Wartezeit und Audienz. Nach jeder Freigabe einen Bewegungsschritt testen. S3 und Q1. |
| Hoch | Beim langsamen Rutschen oder langen Warten auf die Libelle kann der verbleibende Grundschaden tödlich sein. | Dauer und Startleben gegen den tatsächlichen Verlust messen. Rückweg, Versorgung und rechtzeitige Abholung erreichbar halten. Wartezeit und Fahrt abstimmen, Grundschaden bewahren. S1 und L1. |
| Hoch | Ein Sprung mit Sprungstiefeln überspringt die Bauchfläche in einem Schritt. Ein Absetzen nach der Rutsche zählt fälschlich als Sprung. | Vorige und aktuelle Fußposition schneiden, aktiven Sprung und absteigende Bewegung prüfen. Auswurf beim ersten Kontakt reservieren. F2–F3. |
| Hoch | Die Königin läuft aus dem Auslöser, der König löst den alten Gegenangriff aus oder die Figur steckt im Zellencollider. | Beide während der Audienz am Sitz halten. Zeremonie exklusiv führen und den Eintrittskorridor mit der Eiszelle abstimmen. Q1–Z1. |
| Mittel | Der Autoplanet erbt Gorillagelände, königliche Akteure oder falsche Musik. | Eigener Ort mit getrennten Zeichen- und Simulationswegen. Weltwechsel vor dem ersten Bild vollständig anwenden. A1. |
| Mittel | Extreme Regler machen Anker unerreichbar, die Zelle zu klein oder den Rotor zu groß für den Landeplatz. | Freiraum gegen tatsächliche Modellmaße prüfen. Effektive Werte im Menü anzeigen und ungültige Kombinationen begrenzen. P1–P2. |
| Mittel | Wetter, Spray, Rotor und Zellendrehung erschweren die Orientierung oder belasten die Darstellung. | Sicht auf Hände und Gesichter freihalten. Effekte nach Entfernung begrenzen, keine neuen Listen pro Bild anlegen. Bildzeit und Kameraruhe mit reduzierten Effekten vergleichen. D3 und Z3. |
| Hoch | Der Windows-Stand wurde ohne Unity-Editor zusammengesetzt. Änderungen an Shadern, Szene oder Einstellungen fehlen darin. | Beim nächsten Editorzugang mit `Unity-Windows-Build.cmd` neu bauen und vergleichen. |
| Mittel | Die Höhenansicht im Drachenflug zeichnet mehr Objekte als bisher. | CPU-Zeit in der Prüfung etwa ein Drittel höher als mit der alten Darstellung. Auf dem Steam Deck messen, bei Bedarf Sichtweiten unter **Wreck and Flight** senken. |
| Mittel | Das Herausschieben am Wrack kann Tiere an Bäumen festhalten. | `wreckGap` klein halten. Jagd von Fuchs und Eidechse mitprüfen. |
| Mittel | Ein Schild mit 100 % Abwehr macht einzelne Tierarten harmlos. | Anteile je Art unter **Turtle Shield** abstimmen. Schutz gilt nur in Blickrichtung. |
| Niedrig | Blitzender Diamant, Überschallflug und Einschlag können empfindliche Spieler stören. | Optionen für Blitzlicht und reduzierte Bewegung dämpfen die Effekte. Beide Einstellungen im Flug prüfen. |

## Nachtrag 08–09 · Offene Sichtprüfungen

- **Stadtspiegel.** Bei mehreren sichtbaren Spiegeln die Bildzeiten messen. Breite und Aktualisierungsrate unter City Photos prüfen.
- **Kamerabot.** Bei schwarzen Bildern die Konsole auf Kamerabot-Warnungen prüfen. Alte Spielstände können unbrauchbare Aufnahmen enthalten. Mit schmutzigem Bike vor der Wäsche testen. Nach drei Fehlversuchen bleibt der eigene Podestplatz frei.
- **Licht.** Die Sonnenhöhenkarte bildet verdeckte Flächen eingeschränkt ab. Unter Vordächern, auf steilen Hängen und am Kartenrand auf dunkle Streifen achten. Bei Pflanzen im Gegenlicht die Lesbarkeit der Facetten prüfen.
- **Kamera.** Nach Teleport, Pause und schnellem Schwenk auf Nachziehen achten. Die Schutzpose, den Einschlag und die zwei Flugbahnen auch mit reduzierter Bewegung prüfen.
- **Party.** Bei der Rückfahrt dürfen Besuchsdialoge enden. Tanz und Musik sollen weiterlaufen. Außerhalb der Hörweite ist Stille beabsichtigt.

## Kapselroboter

- Auf sehr schmalen Bildschirmen rückt die Kamera weiter weg. Bei 16:10 passen Fenster und beide Arme nebeneinander, andere Formate sind nicht angesehen. Wird das Fenster in den Optionen vergrößert, rückt der Roboter nach rechts und wird kleiner.
- Der fliegende Arm gleicht seine Größe an `armSize` an. Bei extremen Werten den Sitz des Knopfs und den Übergang in die Ruhelage prüfen.
- Das Aufwachen erfolgt frühestens nach 5,87 s ab Szenenbeginn. Bei langen Flugzeiten wartet es bis 0,62 s nach dem späteren Ende von Kopfbewegung und Armbewegung einschließlich 0,32 s Nachfedern.
- Die neuen Modelle haben mehr Dreiecke: Figur rund 85.000 statt 51.000, im Winteranzug 102.000 statt 59.000 (davon rund 8.000 für Narben und Schmutz), Roboter rund 100.000 statt 36.000, Terminal 13.000 statt 2.000. Die Bildrate auf dem Steam Deck ist damit nicht gemessen. Reicht sie nicht, `Q` und `WR` in `Blender/hero_forms.py` senken und neu bauen.
- Kratzer, Flicken und Risse sind Geometrie der getragenen Modelle. Wer sie ändert, baut mit `Blender/build_heroes.py` neue und getragene Fassung gemeinsam.
- **Belly height** streckt das fertige Modell in der Höhe. An den Enden des Bereichs werden runde Teile wie Schulterringe und Bullauge leicht oval. Für eine dauerhafte Änderung `BELLY` in `Blender/hero_robot.py` und `BotCabin` gemeinsam anpassen.
- Narben und Schmutz folgen der Haut des gesunden Gesichts. Wer Kopf, Nase oder Augen in `face()` ändert, baut sie mit `Blender/build_heroes.py` neu und sieht alle Ausdrücke an.
- Gespeicherte Regler behalten alte Werte. Wer Kamera, Schlagdauer oder Klackwinkel des Roboters schon gespeichert hat, setzt die Seiten Robot Stage, Robot Dial und Robot Punch einmal zurück.
- Das Gehäuse des Terminals ist tiefer als der frühere Rahmen. Sein Hindernis reicht deshalb hinten 0,64 m weit.

## Autoplanet und Bergung

- Die neuen Fahrzeuge haben je 7.000 bis 21.000 Dreiecke statt 1.400 bis 3.300. Ab 20 m zeichnet das Spiel Fernmodelle. Reicht die Bildrate auf dem Steam Deck nicht, **Detailed cars up to** oder die Zahl der Fahrzeuge senken.
- Extreme Werte bei Standplatz und Zelle können den Ausleger durch Schrotthaufen oder den Kraterrand führen. Die Prüfung stellt nur Ablauf, Boden und Landung sicher.
- Bei sehr großen Fahrzeugen und vielen Autos bleiben einige weg, weil der Platz fehlt.

## Kritische Übergänge bei Abbruch

| Zeitpunkt | Sicherer Wiederanlauf in derselben Partie |
|---|---|
| Auftrag angenommen, Aufbau unterbrochen | Zum bestätigten linken Platz zurückkehren und denselben Bau fertigstellen. |
| Gerät noch im Flug | Fund erneut ermöglichen, solange kein Besitz verbucht ist. |
| Funkgerät schon erhalten | Nur den bestehenden Ruf weiterführen. |
| Unterbrochene Fahrt | Sitz lösen, Sprühen neu aus Schildhaltung ableiten und den regulären Rettungsort verwenden. |
| Zeremonie nach Handwechsel | Übergabe nicht wiederholen. Stein der Königin zuordnen und das Einsetzen vollenden. |
| Nach dem Aufprall | Endbild halten. Keine aktive Flugbewegung und keine erneute Freigabe der alten Burgregeln. |

Das Laden eines früheren Terminalstands stellt dessen Inhalt wieder her. Dieser Vorgang ist von einem Abbruch ohne Rücksprung im Fortschritt zu unterscheiden.

## Risiken zum früheren Auftrag

- Musik, Explosionen und Brandgeräusch der Zelle laufen gleichzeitig. Ihr Verhältnis ist nur gemessen, nicht nach Gehör abgestimmt.
- Die neuen Tiermodelle haben rund 3,5-mal so viele Dreiecke wie zuvor (Tierdatei 77.000 → 275.000 über alle Arten). Auf dem Entwicklungsrechner ist kein Unterschied messbar, auf dem Steam Deck nicht geprüft. Reicht die Bildrate dort nicht, die Körnung in `PELT` (`Blender/beast_forms.py`) vergrößern und neu bauen.
- Wer Tiermodelle ändert, vergleicht Drehpunkte und Außenmaße mit dem vorherigen Stand. Trefferflächen und Animationen hängen daran.
- Gespeicherte Regler behalten alte Werte. Wer Robot Punch schon gespeichert hat, setzt die Seite einmal zurück.
- Andere Werte auf **Net and Cross** und **UFO and Igloo** können die Figur wieder durch Netz oder Kuppel ragen lassen. `CheckCellAlone` misst nur die Vorgaben, mit beiden Körpern, mit und ohne Schild.
- Die Bergungssequenz kann Fahrzeuge oder Insassen durch die Umgebung bewegen. Positionen und Übergänge gemeinsam prüfen.
- Mehr Geometrie, Bildrauschen und Feuerspuren können die Bildzeit auf Steam Deck erhöhen. Darstellung bei 1280 × 800 und mit reduzierten Effekten prüfen.

## Risiken · Neugestaltung der Karte

- Ein geänderter Zufallsaufruf kann die Seed-Welt verschieben. Die Reihenfolge der Generierung erhalten und Referenzwelten vergleichen.
- Neue Geometrie kann Wege, Questanker oder Interaktionen verdecken. Modellmaße und Kollisionen gemeinsam prüfen.
- Gemeinsame Ressourcen oder überschreibende Ladefolgen können ausgenommene Modelle verändern. Modellnamen und Quellen vor dem Export zuordnen.
- Detaillierte Vegetation und Terrain können die Bildzeit auf Steam Deck erhöhen. Die neuen Modelle haben oft das Zwei- bis Dreifache an Dreiecken, gemessen ist die Bildzeit nicht. Zuerst **Detailed decoration up to** (World Models) und die Werte auf **Distance** senken.
- Zweige der Tannen und dicke Stämme können dicht vor der Kamera stehen und die Figur verdecken.

## Risiken · Hologramm-Menü und Känguru

| Bereich | Risiko | Gegenmaßnahme |
|---|---|---|
| Optionen als Bild | Die Optionen werden in ein eigenes Bild gezeichnet und auf die Tafel gelegt. Das kostet im Pausemenü einen zusätzlichen Durchgang. | Nur im offenen Menü aktiv. Bildzeit auf dem Steam Deck messen. |
| Mauszeiger | Die Tafel steht schräg, Klicks müssen zurückgerechnet werden. | `FernHolo.Menu` misst die Abweichung am Rucksack und in der Luft. |
| Monitorwechsel | Unity verschiebt das Fenster nur unter Windows, Linux und macOS. Unter Proton meldet das System die Bildschirme eventuell anders. | Bei nur einem gemeldeten Bildschirm bleibt die Wahl ohne Wirkung. Am Dock prüfen. |
| Große Leuchtweite | Eine weit gezogene Kamera senkt die Genauigkeit der Tiefe. | Vorgabe bleibt 120 m, die Kamera folgt nur höheren Werten. |
| Seil | Ohne besiegtes Känguru gibt es kein Seil für den Greifhaken. | Das Känguru kehrt wie andere Tiere zurück. **Drop rope here** im Debug-Menü bleibt. |

## Risiken · Schrottplatz, Schild und Wölfe

| Bereich | Risiko | Gegenmaßnahme |
|---|---|---|
| Bildzeit | Viele Wracks und durchsichtiger Dampf kosten auf dem Steam Deck Zeit, dort nicht gemessen. | Wracks und Zaun haben Fernmodelle, einfache Grafik halbiert den Dampf. Zuerst **Steaming spots** und **Car wrecks** senken. |
| Sackgasse | Der Schrottplatz hat keinen Ausgang und das Terminal steht im Dschungel. | Kapitelsprünge im Debug-Menü. Die nächste Etappe muss einen Weg hinaus bekommen. |
| Hindernisse | Karosserien sind vereinfachte Quader, die Figur kann knapp neben dem Blech stehen. | `FernHolo.Yard` prüft Zaun und Festhängen bei Vorgabewerten. |
| Winterlager | Der Kampf am Iglu ist dauerhaft zu hören, sobald die Figur in der Nähe ist. | **Wolves attacking the camp** auf 0 schaltet ihn ab. |
| Regler | Extreme Werte für **Hand on head** können die Hand in die Kapuze schieben. | Vorgaben beibehalten. |

## Risiken · Daumen, Warnung, Menühand, vollerer Schrottplatz

| Bereich | Risiko | Gegenmaßnahme |
|---|---|---|
| Bildzeit | `carTower` hat 25.000 Dreiecke, dazu mehr Wracks, Schrott und Dampf. Auf dem Steam Deck nicht gemessen. | Fernmodelle vorhanden. Zuerst **Stacked wrecks**, dann **Steaming spots** und **Car wrecks** senken. |
| Beenden | Schließen über Steam oder das Fenster zeigt keine Warnung. | Keine, das Betriebssystem beendet direkt. |
| Menühand | Die Hand verdeckt während eines Drucks kurz einen Teil des Fensters. | **Hand leaves again** erhöhen. |
| Gespeicherte Regler | Früher gespeicherte Werte im Debug-Menü übersteuern die neuen Vorgaben. | **Reset** je Zeile. |
