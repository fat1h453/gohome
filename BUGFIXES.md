# Bugfixes

Aufgenommen sind nur Fehler, die sich aus Code und Projektdateien eindeutig ergeben. Die Schritte unter "Reproduktion" sind aus dem Code abgeleitet. "Automatisch geprüft" heißt, dass `FernCheck.Run` den Fall headless abdeckt. Vermutungen stehen in [POTENZIELLE-PROBLEME.md](POTENZIELLE-PROBLEME.md).

Priorität: kritisch = Spiel nicht abschließbar, hoch = blockiert Bedienung oder Werkzeuge, mittel = spürbar falsch, niedrig = Randfall oder Kosmetik.

| Nr. | Fehler | Priorität | Status |
|---|---|---|---|
| B-01 | Gorilla lässt keine Angel fallen, Spiel nicht abschließbar | kritisch | behoben, automatisch geprüft |
| B-02 | Tierwerte im Debug-Menü lösen Ausnahme aus | hoch | behoben, automatisch geprüft |
| B-03 | Todesbildschirm ohne Mauszeiger nach Pause beim Sterben | hoch | behoben, im Spiel noch zu testen |
| B-04 | Startskripte suchen Unity 6000.3.9f1 | hoch | behoben; `Unity-Start.cmd` baut und startet das Spiel (geprüft am 25.12.2026), `Unity-Android-Build.cmd` ist nicht gestartet |
| B-05 | Frühes Gespräch mit dem Inuit bringt die Quest durcheinander | mittel | behoben, automatisch geprüft |
| B-06 | Lautstärke aus dem Optionsmenü wird beim Start überschrieben | mittel | behoben, im Spiel noch zu testen |
| B-07 | Schneeball fliegt durch Gelände und blockiert weitere Würfe | mittel | Gelände behoben und automatisch geprüft; weiterhin nur ein Ball gleichzeitig |
| B-08 | Presets speichern nicht alle Werte | niedrig | behoben, automatisch geprüft: Alle Werte stehen in einer Liste |
| B-09 | Regler und Knöpfe ohne Wirkung | niedrig | behoben: "Character setup" wirkt, wirkungslose Regler und Palettenknöpfe sind entfernt |
| B-10 | Heilungs-Rückmeldung rechnet fest mit 100 HP | niedrig | behoben, im Spiel noch zu testen |
| B-11 | Lautstärkeänderung geht bei "Restart Game" verloren | niedrig | behoben, im Spiel noch zu testen |
| B-12 | Kleine Werte für "Healed HP per level" bleiben nicht erhalten | niedrig | behoben, im Spiel noch zu testen |
| B-13 | README nennt falsche Taste für die Statistik | niedrig | behoben |
| B-14 | Krabben stecken im Wasserbiom ineinander | mittel | behoben, auf Bildern geprüft, Schwierigkeit noch nicht gespielt |
| B-15 | Umgebungsschleifen springen hörbar am Schleifenpunkt | niedrig | behoben durch neue Schleifen, gemessen, nicht angehört |
| B-16 | Bäume verdecken im Abspann das Shuttle | niedrig | behoben, mit vier Seeds auf Bildern geprüft |
| B-17 | Beine wirken beim Hin- und Herlaufen magnetisch und hängen beim Rennen nach | mittel | behoben, gemessen und vom Nutzer im Spiel bestätigt |
| B-18 | Wespe hängt hinter Hindernissen fest und greift nie an | mittel | behoben, automatisch geprüft; vor der Auslieferung gefunden |
| B-19 | Figur und Tiere ruckeln, wenn die Bildrate nicht 90 beträgt | mittel | behoben, mit `FernMotion` bei 144 und 60 Bildern gemessen |
| B-20 | Herbstschritte klingen nicht nach Laubblättern | niedrig | Klänge neu erzeugt und gemessen, noch nicht nach Gehör geprüft |
| B-21 | Tiere überspringen den letzten Schlag ihres Angriffs | mittel | behoben, automatisch geprüft und mit `FernBlows` gemessen |
| B-22 | Leerer Text zeigt ein leeres Popup | niedrig | behoben, automatisch geprüft |
| B-23 | Regen bleibt beim Tod in der Luft stehen | niedrig | behoben |
| B-24 | Flammen am Wrack sind nachts grün | niedrig | behoben |
| B-25 | Android-Version ruckelt und ist kaum spielbar | hoch | behoben, auf einem Tablet noch nicht gemessen |
| B-26 | Kompass zeigt nach dem Laden andere Werte | hoch | behoben, automatisch geprüft |
| B-27 | "Load Last Save" öffnet das Pausemenü | mittel | behoben, automatisch geprüft |
| B-28 | Affe hängt neben seiner Liane | mittel | behoben, auf Bildern geprüft |
| B-29 | Leuchtdistanz der Atmungskanister ohne Wirkung | mittel | behoben, auf Bildern geprüft |
| B-30 | Sprungstiefel sitzen beim Laufen und Ducken versetzt | mittel | behoben, auf Bildern geprüft |
| B-31 | Inuit schießt nur auf drei Wölfe | mittel | behoben, automatisch geprüft |
| B-32 | "Zzz" ist spiegelverkehrt | niedrig | behoben, auf Bildern geprüft |
| B-33 | Iglutür lässt sich nachts öffnen | mittel | behoben, automatisch geprüft |
| B-34 | Gleicher Seed ergibt im laufenden Spiel ein anderes Iglu | mittel | behoben, automatisch geprüft |
| B-35 | `FernCheck` meldet manchmal wache Affen | niedrig | behoben, betrifft nur den Test |

## B-01 Gorilla lässt keine Angel fallen

- **Reproduktion:** Handschuh vom Inuit holen, Gorilla mit Schneebällen besiegen.
- **Auswirkung:** Es erscheint keine Angel. Ohne Angel gibt es keinen Fisch und kein Ende. Nur Debug > Gear hilft weiter.
- **Ursache:** Die Angel fällt nur in `Impact` bei Stufe 2 (`rodDropped=true`). Mit Handschuh ruft `Combat` aber immer `ThrowSnowball` auf und kehrt zurück; ohne Handschuh ignoriert `Impact` den Gorilla. `TickSnowball` behandelt den Tod ohne Belohnung. In `Fernlicht.html` ruft `Combat` noch `Impact(2)` auf.
- **Lösung:** Die Todesfolgen aus `Impact` in eine gemeinsame Methode ziehen und auch in `TickSnowball` aufrufen. Dabei beachten: Der Gorilla kehrt nach 30 s zurück, darum die Angel nur vergeben, wenn weder `rod` noch `rodDropped` gesetzt ist, und `stage` nicht zurücksetzen.

## B-02 Tierwerte im Debug-Menü lösen Ausnahme aus

- **Reproduktion:** P > Wildlife, einen Tierregler wie "Fox damage" bewegen, dann mit P, Esc oder Resume schließen.
- **Auswirkung:** `IndexOutOfRangeException` bei jedem Zeichnen. Das Menü lässt sich nicht schließen, bis der alte Wert genau wiederhergestellt ist, und die Tierwerte werden nie gespeichert.
- **Ursache:** `ToolValues` liefert 91 Werte plus 32 Tierwerte, `ToolNames` nur 91 Namen. `CaptureChanges` greift mit demselben Index auf beide zu und läuft vor `debugOpen=false`.
- **Lösung:** In `ToolNames` je Tier `solstice.cfg.animal.<id>.damage`, `.nightDamage`, `.hp`, `.nightHp` anhängen, in der Reihenfolge von `ToolValues`. `LoadTuning` liest diese Schlüssel bereits.

## B-03 Todesbildschirm ohne Mauszeiger

- **Reproduktion:** Sterben und während der 2,2 s langen Sterbeanimation zweimal Esc drücken.
- **Auswirkung:** Der Todesbildschirm erscheint mit gesperrtem, unsichtbarem Zeiger. Die Knöpfe sind nicht erreichbar, und Esc ist dort abgeschaltet.
- **Ursache:** `Pause` ruft beim Fortsetzen immer `Lock(true)` auf, auch für `state` 8. Der Wechsel zu `state` 7 in `Sim` gibt den Zeiger nicht frei.
- **Lösung:** Beim Fortsetzen nur in `state` 1 und 4 sperren und beim Wechsel zu `state` 7 `Lock(false)` aufrufen.

## B-04 Startskripte suchen Unity 6000.3.9f1

- **Reproduktion:** `Unity-Start.cmd` ohne vorhandenen Build oder `Unity-Android-Build.cmd` starten, wenn nur 6000.3.10f1 installiert ist und `UNITY_EDITOR` fehlt.
- **Auswirkung:** Abbruch mit "Unity 6000.3.9f1 was not found".
- **Ursache:** Fester Pfad in beiden Skripten. `ProjectVersion.txt` nennt im erfassten Stand ebenfalls 6000.3.9f1.
- **Lösung:** Beide Skripte, ihre Meldungen und `ProjectVersion.txt` auf 6000.3.10f1 umstellen. Diese Änderung liegt bereits im Arbeitsverzeichnis, ist aber noch nicht eingecheckt und die Skripte sind noch nicht probeweise gelaufen.

## B-05 Frühes Gespräch mit dem Inuit

- **Reproduktion:** Vor dem Fund des Anzugs zum Inuit laufen und E drücken. Bei nah gelegenem Iglu reichen 100 HP dafür aus, wenn die Wölfe nicht treffen.
- **Auswirkung:** `stage` springt auf 8. Die Wüstentruhe verschwindet, der Anzug ist in dieser Sitzung nicht mehr zu bekommen (nach einem Neustart ist er plötzlich da). Wer danach das zweite Seil aufhebt, fällt auf `stage` 1 zurück, mit Stachel auf 3.
- **Ursache:** `Nearby` bietet das Gespräch ohne Prüfung von `stage` an, `Interact` ruft bedingungslos `Advance(8)` auf. Beim Seil setzen `Advance(1)` und `Assemble` den Wert ebenfalls ohne Prüfung.
- **Lösung:** Handschuh erst ab `stage` 7 vergeben und `Advance` nie rückwärts laufen lassen. Zur gewünschten Reihenfolge siehe R-01 in [RUECKFRAGEN.md](RUECKFRAGEN.md).

## B-06 Lautstärke wird beim Start überschrieben

- **Reproduktion:** Im Debug-Menü unter Audio die Musik ändern. Danach im Pausemenü einen anderen Wert einstellen und das Spiel neu starten.
- **Auswirkung:** Es gilt wieder der alte Debug-Wert.
- **Ursache:** Das Optionsmenü schreibt `fernlicht.music` (`SaveMix`), das Debug-Menü `solstice.music`. `Awake` liest erst `fernlicht.*`, danach überschreibt `LoadTuning` mit `solstice.*`. Betrifft alle fünf Lautstärken.
- **Lösung:** Nur eine Schlüsselfamilie verwenden (`fernlicht.*`) und vorhandene `solstice.*`-Werte einmalig übernehmen.

## B-07 Schneeball fliegt durch Gelände

- **Reproduktion:** Handschuh ausrüsten, auf den Boden zielen und mehrmals werfen; oder ein Tier hinter einem Hügel anvisieren.
- **Auswirkung:** Der Ball trifft Tiere durch Hügel hindurch. Nach einem Fehlwurf ist etwa 1,9 s kein weiterer Wurf möglich (49 m bei 26 m/s), obwohl drei Würfe je Sekunde eingestellt sind.
- **Ursache:** `TickSnowball` prüft nur Tiere und `solids` (`Segment`), nicht die Geländehöhe `H`. `ThrowSnowball` erlaubt nur einen Ball gleichzeitig.
- **Lösung:** Ball beenden, sobald er unter `H` liegt, wie es `Impact` für Stufe 1/2 tut. Optional mehrere Bälle zulassen.

## B-08 Presets speichern nicht alle Werte

- **Reproduktion:** "Snowball damage" ändern, Store preset, Wert erneut ändern, Load preset.
- **Auswirkung:** Der Wert wird nicht wiederhergestellt.
- **Ursache:** In `Preset` fehlen `snowballPower`, `snowballFireRate`, `animalDamage`, `nightDamageMultiplier`, alle Tierwerte und die Werte der Seite Skills.
- **Lösung:** `Preset` aus derselben Liste wie `ToolNames`/`ToolValues` speisen.

## B-09 Regler und Knöpfe ohne Wirkung

- **"Character setup"** (Pausemenü): `characterScale` wird gespeichert, aber von `DrawCharacterEditor` nicht benutzt.
- **"Snowball aim tolerance"** (Debug > Combat): `cfg.aimRadius` wirkt nur im nicht mehr erreichbaren Teil von `Impact`.
- **"Glacier", "Dune", "Canopy"** (Debug > Gear): `SetCharacterPalette` färbt Material 8. Körper, Kleidung und Kopf nutzen in `Put` die Materialien 11 und 12, deshalb ändern sich nur Kleinteile wie Seil und Angel.
- **Lösung:** Anschließen oder entfernen.

## B-10 Heilungs-Rückmeldung rechnet mit 100 HP

- **Reproduktion:** HP-Fähigkeit auf mindestens Stufe 2, an einer Heilstation mit mehr als 99 HP stehen.
- **Auswirkung:** Blasen enden bei 99 HP, "I'm feeling great again!" kommt bei 99,9 HP, obwohl die Heilung bis `maxLife` weiterläuft.
- **Ursache:** Feste Grenzen `99` und `99.9` in `Climate`.
- **Lösung:** Auf `maxLife` beziehen.

## B-11 Lautstärke geht bei "Restart Game" verloren

- **Reproduktion:** Pausemenü > Audio, Regler ändern, direkt "Restart Game" drücken.
- **Auswirkung:** Die alte Lautstärke gilt wieder.
- **Ursache:** `RestartGame` ruft `SaveMix` nicht auf; "Quit game" schon.
- **Lösung:** `SaveMix` zu Beginn von `RestartGame` aufrufen.

## B-12 "Healed HP per level" unter 10

- **Reproduktion:** Debug > Skills, Wert auf 5 stellen, Spiel neu starten.
- **Auswirkung:** Der Wert steht auf 10.
- **Ursache:** Der Regler erlaubt 1-600, `LoadTuning` begrenzt auf 10-600.
- **Lösung:** Grenzen angleichen.

## B-13 README

- **Befund:** "Tab displays the amber projection", die Standardtaste ist aber V (`statsKey`).
- **Lösung:** Text anpassen.

## B-14 Krabben stecken ineinander

- **Reproduktion:** Das Wasserbiom betreten und stehen bleiben, bis mehrere Krabben angreifen.
- **Auswirkung:** Bis zu acht Krabben stapeln sich am selben Punkt, einzelne Angriffe sind nicht zu erkennen.
- **Ursache:** Die Tiere laufen alle auf denselben Punkt zu, ein Mindestabstand fehlte.
- **Lösung:** Nur drei Krabben greifen gleichzeitig an, die übrigen umkreisen die Figur mit 4,6 m Abstand und rücken nach (`CrabsCloser`, Wert "Crabs attacking at once" im Debug-Menü). `KeepApart` schiebt nahe Tiere auseinander; das allein reichte im fertigen Player nicht.

## B-15 Hörbarer Sprung in den Umgebungsschleifen

- **Reproduktion:** Im Dschungel oder Wasserbiom stehen und die Schleife bis zum Neubeginn abwarten.
- **Auswirkung:** Der Sprung beträgt im Dschungel das 9,6-Fache, beim Regen das 4,1-Fache eines üblichen Schritts zwischen zwei Abtastwerten.
- **Ursache:** Anfang und Ende der alten Dateien `ambience_*` passen nicht zusammen, die ersten zwei Sekunden wiederholen sich.
- **Lösung:** Neue Schleifen `bed*_day` und `bed*_night` (höchstens 1,9). Die alten Dateien liegen weiter im Projekt, werden aber nicht mehr gespielt.

## B-16 Bäume verdecken im Abspann das Shuttle

- **Reproduktion:** Seed 1 oder 42 laden und die Quest abschließen.
- **Auswirkung:** Eine Tanne steht direkt vor der festen Kamera, vom Shuttle ist kaum etwas zu sehen.
- **Ursache:** Die Kamerafahrt nimmt keine Rücksicht auf den Baumbestand des Seeds.
- **Lösung:** Im Abspann werden Tannen und Eis nahe der Sichtlinie nicht gezeichnet (`HidesRescue`). Geprüft mit den Seeds 1, 42, 12345 und 20261225.

## B-17 Beine wirken magnetisch

- **Reproduktion:** Im Sprint oder Gehen mehrfach schnell die Richtung wechseln.
- **Auswirkung:** Die Füße kleben am Boden und schnellen dann an die neue Stelle, bei Kehrtwenden verdrehen sich die Beine gegen das Becken.
- **Ursache:** Der stehende Fuß war fest in der Welt verankert, während sich der Körper darüber wegdrehte. Ein erster Versuch mit geglätteter Schrittrichtung ließ die Beine nur träger wirken. Beim Rennen sprang außerdem die Hüfte je Schritt um bis zu 5 cm, weil nur das stehende Bein ihre Höhe begrenzte.
- **Lösung:** Die Schritte hängen an der Blickrichtung der Figur (`StepPlace`, `TurnFoot` in `Player/Fernlicht.Footwork.cs`): Dreht sie sich, drehen sich beide Beine sofort mit. Die Blickrichtung folgt der Eingabe statt der trägeren Geschwindigkeit. Beide Beine begrenzen die Hüfthöhe. Dass die Füße bei einer Kehrtwende kurz gleiten, ist gewollt.

## B-18 Wespe hängt hinter Hindernissen fest

- **Reproduktion:** Seed 42, Wüste: neben dem Heimatplatz einer Wespe stehen, sodass ein Hindernis dazwischen liegt.
- **Auswirkung:** Die Wespe ist wütend, kommt aber nicht weiter, sieht die Figur nie und schießt nie.
- **Ursache:** Sie umkreiste die Figur stur in einer Richtung und auf fester Höhe.
- **Lösung:** Ohne freie Schusslinie steigt sie bis zu 3 m höher, und wenn sie feststeckt, dreht sie um (`Creatures/Fernlicht.Wasps.cs`).

## B-19 Figur ruckelt bei 60 oder 144 Bildern

- **Reproduktion:** Auf einem Bildschirm mit 144 Hz geradeaus laufen.
- **Auswirkung:** In gut jedem dritten Bild bewegt sich die Figur gar nicht, das sieht aus wie Zittern.
- **Ursache:** Das Spiel rechnet fest 90 Schritte je Sekunde und zeigte immer den letzten Schritt.
- **Lösung:** Jedes Bild zeigt einen Zwischenstand der letzten beiden Schritte (`Rendering/Fernlicht.Smoothing.cs`). `Update` stellt danach den echten Stand wieder her, die Spielregeln ändern sich nicht.

## B-20 Herbstschritte klingen nicht nach Laub

- **Reproduktion:** Im Herbstbiom gehen und rennen.
- **Auswirkung:** Die Schritte klingen eher nach Kies oder Rauschen.
- **Ursache:** Tausende überlappende Körner je Sekunde ergaben gleichmäßiges Rauschen, über 6 kHz fehlte fast alles. Beim Gehen mischten sich zwei dumpfe ältere Klänge ein, beim Rennen lag der drei Sekunden lange Windstoß `leafswirl` fast ständig darüber.
- **Lösung:** Alle 18 Laubschritte neu erzeugt, jeder aus einzelnen Blättern, die knicken, reiben und nachfallen (`Tools/generate_sounds.py`). Beim Rennen rieseln einzelne Blätter nach (`Audio/Fernlicht.Footsteps.cs`).

## B-21 Tiere überspringen den letzten Schlag

- **Reproduktion:** Den Gorilla angreifen lassen und auf den Moment des Treffers achten.
- **Auswirkung:** Der Arm springt in einem Bild von "ausgeholt" auf "geschlagen", beim Gorilla um 188 cm. Danach endet die Bewegung abrupt.
- **Ursache:** Die Haltung hing direkt am Rest der Ausholzeit, die beim Treffer in einem Simulationsschritt auf null fällt. Der Schlag erreichte seine Spitze erst rund 90 ms nach dem Schaden.
- **Lösung:** Eigene Schlaguhr je Tier mit Ausholen, Schlag, Durchschwingen und Rückkehr (`Creatures/Fernlicht.Blows.cs`). Größter Sprung bei 360 Bildern je Sekunde jetzt 15 cm (Gorilla), bei den meisten Tieren unter 7 cm. Schaden und Angriffstempo sind unverändert.

## B-22 Leerer Text zeigt ein leeres Popup

- **Reproduktion:** Debug > Texts, einen Text leeren und die Stelle im Spiel auslösen.
- **Auswirkung:** Eine leere Sprechblase oder Einblendung erscheint.
- **Ursache:** Kein Aufruf prüfte, ob überhaupt Text da ist.
- **Lösung:** `Blank()` in `UI/Fernlicht.Dialogue.cs`, abgefragt vor jeder Einblendung. Auch Leerzeichen gelten als leer, Sprechlaute entfallen dann ebenfalls.

## B-23 Regen steht beim Tod still

- **Reproduktion:** Im Wasserbiom sterben.
- **Auswirkung:** Die Tropfen bleiben in der Luft stehen.
- **Ursache:** Das Wetter lief nur im normalen Spiel weiter.
- **Lösung:** Wetter und Gewitter laufen auch beim Sterben, im Todesbildschirm und während der Rettung.
## B-24 Flammen am Wrack sind nachts grün

- **Auswirkung:** Die Feuer der Absturzstelle leuchten nachts grünlich.
- **Ursache:** Die Flammenfarbe lag im Bereich, den der Shader als Leuchtfarbe Gelb und Türkis behandelt.
- **Lösung:** Eigene Farben in Orange und Rot (`Blender/build_structures.py`).

## B-25 Android-Version ruckelt und ist kaum spielbar

- **Reproduktion:** APK auf einem Tablet starten und durch Dschungel, Herbst oder Wasserbiom laufen.
- **Ursache:** Das Spiel zeichnete in voller Auflösung des Tablets mit der Grafik für den PC, und die Auflösung ließ sich dort nicht ändern. Dazu verglich sich jedes Tier 90-mal je Sekunde mit allen Hindernissen der Welt.
- **Lösung:** Einfache Grafik und 720 Zeilen auf Mobilgeräten, bei Bedarf automatisch weniger (`Rendering/Fernlicht.Quality.cs`), Suchraster für Hindernisse (`World/Fernlicht.SolidGrid.cs`), weniger Textvergleiche beim Zeichnen.
- **Gemessen auf dem PC (`FernPhone`):** je Bildpunkt 39 bis 60 % weniger Zeit, dazu bei einem Tablet mit 2560x1600 nur noch ein Fünftel der Bildpunkte. Ein Simulationsschritt dauert 0,4 statt rund 0,9 ms, das hilft auch dem PC. Auf einem Tablet selbst ist nichts gemessen.

## B-26 Kompass zeigt nach dem Laden andere Werte

- **Reproduktion:** Am Terminal speichern, das Spiel neu starten.
- **Ursache:** Jeder Start würfelte eine neue Welt, dabei tauschen die Außenregionen ihre Himmelsrichtungen.
- **Lösung:** Der Seed und der ganze Zustand stehen im Spielstand (`Core/Fernlicht.Session.cs`).

## B-27 "Load Last Save" öffnet das Pausemenü

- **Ursache:** Ein geladenes Spiel begann im Zustand "pausiert".
- **Lösung:** Nach dem Laden aus dem Todesbildschirm läuft das Spiel sofort weiter.

## B-28 Affe hängt neben seiner Liane

- **Lösung:** Beide Hände greifen dieselbe Liane. Sie ist jetzt eine Kette aus Gliedern mit Gewicht, schwingt nach und dehnt sich (`Creatures/Fernlicht.Vines.cs`).

## B-29 Leuchtdistanz der Atmungskanister ohne Wirkung

- **Ursache:** Der Nebel und die feste Zeichenweite schluckten das Licht lange vor der eingestellten Entfernung. Das war das vermutete Kameralimit.
- **Lösung:** Zeichenweite und Schein folgen dem Regler, das Leuchten durchdringt den Nebel (`canisterClear`).

## B-30 Sprungstiefel sitzen beim Laufen und Ducken versetzt

- **Lösung:** Der Schaft dreht sich mit dem Schienbein, der Schuh mit dem Fuß. Die alten Schuhe werden nicht mehr mitgezeichnet.

## B-31 Inuit schießt nur auf drei Wölfe

- **Ursache:** Die Wache prüfte nur die Tiernummern 7 bis 9.
- **Lösung:** Sie prüft jedes feindliche Tier des Schneebioms in Reichweite. Ausgenommen ist der Jeti (R-39).

## B-32 "Zzz" ist spiegelverkehrt

- **Lösung:** Die Vorderseite der Buchstaben zeigt zur Kamera.

## B-33 Iglutür lässt sich nachts öffnen

- **Lösung:** Nachts gibt es an der Tür keine Aktion (`inuitLocked`).

## B-34 Gleicher Seed ergibt im laufenden Spiel ein anderes Iglu

- **Reproduktion:** Debug > World, denselben Seed mehrmals mit "Apply seed" bauen.
- **Ursache:** Beim Neubau galt noch der eingeebnete Boden des vorigen Iglus, während der neue Platz gesucht wurde.
- **Lösung:** `Roll` schaltet ihn zuerst ab. `FernBlows.Check` baut die Welt sechsmal neu und vergleicht.

## B-35 `FernCheck` meldet manchmal wache Affen

- **Reproduktion:** `FernCheck.Run` mehrmals starten. In einem von zwölf Durchgängen mit verschiedenen Zufallswerten kam "nachts schläft nicht: monkey". Der Stand davor zeigt dasselbe.
- **Ursache:** Steht ein Affe bei Nachtbeginn rund 40 bis 50 m von seinem Schlafbaum entfernt, bricht er den Weg nach 30 s ab und geht nach einer Pause noch einmal los. Der Test wartete nur 45 s.
- **Lösung:** `FernEnding.CheckSleep` wartet bis zu 100 s. Das Verhalten der Affen ist unverändert.

## B-36 `FernCheck` meldet manchmal springende oder zu früh fröhliche Affen

- **Reproduktion:** Die Affenprüfung mit 14 verschiedenen Zufallswerten. In zwei Läufen kam "springt beim Klettern", immer im ersten Schritt.
- **Ursache:** Der Test setzt den Affen auf seinen Heimatplatz zurück. Steht dort ein Baum dicht daneben, schiebt ihn die Kollision im ersten Schritt weg, und der Test zählte das als Klettern. Beim Vorbeilaufen konnte der Affe in den drei Sekunden selbst in den Radius laufen.
- **Lösung:** `FernWild` misst erst nach diesem Schritt, `FernFriends` prüft den Abstand im Moment der Freude. Die Grenzwerte und das Verhalten der Affen sind unverändert.
- **Offen:** In einem der 14 Läufe griff ein Affe vom Baum aus nicht an ("greift vom Baum aus nicht an"). Nicht weiter untersucht.

## B-37 Die Glaskuppel des UFOs war unsichtbar

- **Reproduktion:** Debug-Seite Pirate Ship, "Captured on the UFO": Nur das Gestell der Kuppel war zu sehen.
- **Ursache:** Der Shader für den Schein liest die Helligkeit aus den UV-Koordinaten, das Modell hatte keine.
- **Lösung:** `DomeGlass` setzt sie beim ersten Zeichnen, mit Lichtstreifen und hellerem Rand oben.

## B-38 Das Ölgemälde flackerte

- **Ursache:** Tausende Pinselstriche lagen als Flächen fast in derselben Ebene übereinander.
- **Lösung:** Das Bild wird einmal in eine Textur gemalt und als eine einzige Fläche gezeigt (`Fernlicht.Portrait.cs`).

## B-39 Verdrehte Beine im UFO und bei den königlichen Füchsen

- **Ursache:** Im UFO liefen die Schritte der Figur mit der Fluggeschwindigkeit weiter. Bei den sitzenden Füchsen kippte die Beugerichtung der Knie, sobald der Oberschenkel nach vorne zeigte.
- **Lösung:** Im UFO steht die Figur auf dem Boden der Kuppel. Die Füchse sitzen an der Lehne, die Füße auf einem Schemel, Umhang und Schweif sind im Sitzen gekürzt.

## B-40 Die Laserwaffe des Inuit hing in der Luft

- **Lösung:** `DrawInuitWeapon` setzt den Griff in die Hand, im Stand und beim Zielen.

## B-41 "Restart Game" ließ den alten Spielstand liegen

- **Lösung:** Ein neues Spiel löscht ihn sofort (KI-PLAN `bc7a83c`).

## B-42 Schwebende Fläche am Tempeleingang und Arm der königlichen Füchse

- **Lösung:** Modell des Tempels und Haltung der Füchse korrigiert, der rechte Arm liegt nicht mehr im Körper.

## B-43 Riesenschnecke blieb in der Figur stehen

- **Ursache:** Näher als 2,2 m holte sie nie aus und fuhr weiter auf den Mittelpunkt der Figur zu. Wer stillstand, wurde nie wieder angegriffen.
- **Lösung:** So nah nimmt sie neuen Anlauf (`SnailLife`). Gefunden mit `FernNight.CheckAlone`.

## B-44 Klang "land" gab es nicht

- **Ursache:** Landung auf dem UFO und auf dem Gorillaplaneten riefen einen Klang auf, der nie erzeugt wurde, und blieben stumm.
- **Lösung:** Dort klingt jetzt `thump`.

## B-45 Viele Klänge ließen sich nicht mehr erzeugen

- **Ursache:** In `Tools/generate_sounds.py` hießen ein Baustein und ein Klang beide `bubble`.
- **Lösung:** Der Baustein heißt `waterdrop`.
