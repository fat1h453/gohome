# Risiken bei der Unity-Abnahme

[Kontext](CLAUDE.md) · [Integration](ENTWICKLER.md) · [Prüffälle](BUGFIXES.md)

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

## Kapselroboter

- Auf sehr schmalen Bildschirmen rückt die Kamera weiter weg. Bei 16:10 passen Fenster und beide Arme nebeneinander, andere Formate sind nicht angesehen.
- Größe und Lage des Speicherarms sind einstellbar, der Arm am Roboter behält seine Größe. Weicht `armSize` stark ab, wechselt der Arm beim Aufprall sichtbar die Größe.
- Landezeit des Arms und Aufwachen (5,87 s) hängen zusammen. Der Regler endet deshalb bei 2,1 s nach dem Aufprall.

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
