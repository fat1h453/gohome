# Entwickler-Übersicht

Kurzer Einstieg in den Code von Fernlicht / Go Home. Bedienung und Installation stehen in `README.txt`, der Arbeitsplan in `KI-PLAN.md`.

## Werkzeuge

- Unity 6000.3.10f1 mit Windows Build Support
- Blender 5.3.1
- Zielplattformen: Windows und Steam Deck. Auf dem Steam Deck läuft der Windows-Build über Proton.

## Aufbau des Codes

Das Spiel besteht aus einer einzigen Unity-Komponente, `Fernlicht`. Sie ist als `partial class` auf mehrere Dateien unter `Unity/Assets/Scripts` verteilt. Alle Dateien gehören zur selben Klasse und teilen sich ihre Variablen.

| Ordner | Inhalt |
|---|---|
| `Fernlicht.cs` | Start (`Awake`), Hauptschleife (`Update`, `Tick`, `Sim`), Pause und Neustart |
| `Core` | Spielzustand, Konstanten, Datentypen, Mathematik, Speichern, laufender Zustand im Spielstand (`Session`), Zeitpunkt der Speicherung (`SaveTime`) |
| `World` | Weltgenerierung, Weltdaten, Kollision, Klima und Wetter, Gewitter (`Storm`), Häufigkeit der Atmungskanister (`Stations`), Speicherterminal (`Terminal`) mit Knopf (`SaveButton`), Hindernisse der Bäume (`TreeHulls`), Ritter-Universum (`KnightRealm`) |
| `Player` | Bewegung, Interaktion, Gesundheit, Kampf, Aussehen, Gesichtsausdruck (`Expression`), Kleidung (`Outfit`), Animation, Respawnkanister (`RespawnStar`, `Revival`), Aufheben (`Stow`), Waffenwechsel (`WeaponSwitch`), Antenne (`Antenna`) |
| `Creatures` | Tiere, Inuit und ihre Darstellung; Ablauf der Schläge (`Blows`), Wespen und Raketen (`Wasps`), Chromteile und Feuer der Bären (`BearGear`), Ansatzpunkte (`Mounts`), Wiederkehr (`Respawn`), Lianen (`Vines`), Eidechsen (`LizardDarts`), Freude im Vorbeilaufen (`PassingJoy`), Eisbanane, Drache, Ritter und Elfen |
| `Rendering` | Bildaufbau, Kamera, Figuren, Partikel, Leuchtdistanzen (`Glow`), einfache Grafik für Tablets (`Quality`), Darstellung des Terminals (`TerminalRendering`) und des Roboterarms (`RobotArm`), Lichtsignale am Himmel (`StarSky`) |
| `Audio` | Klänge und Mischung, Schritte je Untergrund (`Footsteps`) |
| `UI` | Alle Texte (`Texts`), Introscreen, Optionen, Kompass, Sprechblasen, Hologramm, Schrift des Terminals (`HoloFont`), Figureneditor, Menünavigation |
| `Input` | Tastatur, Controller und Touch |
| `Debug` | Debug-Menü, Einstellwerte, Textseite (`TextTools`) |

`Fernlicht.cs` muss seinen Namen und seine `.meta`-Datei behalten. Die Szene `Lumen.unity` verweist darauf.

## Ablauf eines Bildes

1. `Update` liest die Eingaben und gibt sie an `InputFrame` weiter.
2. `Tick` führt `Sim` in festen Schritten von 1/90 Sekunde aus. Das Spielverhalten hängt dadurch nicht von der Bildrate ab.
3. `Sim` berechnet Bewegung, Biene, Interaktion, Klima, Tiere und Kampf.
4. `DrawScene` zeichnet alle Modelle direkt mit `Graphics.DrawMesh`. Für Modelle gibt es keine GameObjects und keine Prefabs.
5. `OnGUI` zeichnet Menüs und Anzeigen.

## Regeln, die nicht brechen dürfen

- **Reihenfolge der Weltdaten:** `Rand` ist der Zufallsgenerator des Seeds. Ein zusätzlicher Aufruf, ein verschobenes `Prop(...)` oder ein neues `Beast(...)` verändert alle bekannten Seeds.
- **Zufall im Spiel:** `Rand` nutzt den Seed nur zwischen `Roll` und dem Ende von `Layout`. Danach steht `layoutState` auf 0, und `Rand` liefert normale Unity-Zufallszahlen. Aufrufe während des Spiels verändern die Welt also nicht.
- **Reihenfolge der Tiere:** Code greift über feste Nummern auf `creatures` zu, zum Beispiel 7 bis 9 für Wölfe und 13 für den Gorilla. Neue Tiere nur am Ende von `Layout` ergänzen und `Ambush` beachten, das ab Nummer 21 Krabben erwartet.
- **Greifhaken-Route:** Das Tor und die fünf Plattformen drehen sich gemeinsam mit der Wüste. Sie müssen in Reihenfolge erreichbar bleiben, die Reichweite beträgt 37 Meter.
- **Konstanten:** Die Werte in `Core/Fernlicht.Constants.cs` stehen teilweise in Spielständen und dürfen sich nicht ändern.
- **Einstellwerte:** Speichernamen (`key`, `presetKey`) in `Tools()` nicht ändern, sonst gehen gespeicherte Werte verloren.

## Neuen Einstellwert ergänzen

1. Feld mit Vorgabe in der Klasse `Tuning` anlegen (`Debug/Fernlicht.Tuning.cs`).
2. Eine Zeile in `Tools()` ergänzen (`Debug/Fernlicht.Tools.cs`), zum Beispiel:

```
Cfg(PageWeather, nameof(Tuning.lightning), "Lightning frequency", "x", 0, 3),
```

Regler, Speichern, Verwerfen, Zurücksetzen und Presets entstehen daraus von selbst. Zwei weitere Zahlen am Ende sind die Werte für Cozy und Hard. `FernCheck` prüft jeden Eintrag.

## Texte

Jeder Text, den man im Spiel sieht, steht mit Schlüssel, Gruppe und Vorgabe in `UI/Fernlicht.Texts.cs`. Der Code holt ihn mit `Txt("schlüssel")`, Platzhalter `{0}` und `{1}` füllt `Txt(schlüssel, werte)`. Neue Texte dort eintragen, sie erscheinen dann von selbst im Debug-Menü auf der Seite Texts. Ein leerer Text schaltet seine Einblendung ab: Neue Einblendungen vorher mit `Blank()` prüfen. Nicht änderbar sind die Beschriftungen des Debug-Menüs, Tastennamen und Einheiten.

## Respawnkanister

Er hat die Form eines R mit einem Auge in der oberen Öffnung; im Code und in den Modellnamen heißt er weiter `star`. `Player/Fernlicht.RespawnStar.cs` enthält Regeln und Transport, `Player/Fernlicht.Revival.cs` die Hilfe am Todesort und die CO2-Beatmung, `Rendering/Fernlicht.StarRendering.cs` die Darstellung. Er ist entweder fallen gelassen, getragen oder platziert. Reihenfolge in `BeginDeath`:

1. **Getragen** (`BeginRevival`): Er hilft am Todesort beim Aufstehen, beatmet die Figur, winkt und fliegt davon. Ein platzierter bleibt dabei stehen. Kann man dort nicht stehen (Schlucht, Seil, tiefes Wasser), trägt er sie zum nächsten sicheren Punkt.
2. **Platziert** (`BeginRescue`): Er trägt sie zu seinem Platz, beatmet sie unterwegs, umarmt sie, winkt und fliegt davon.
3. **Keiner:** Sterbeanimation und Todesbildschirm.

Die Fälle 1 und 2 laufen in `StateRescue`. Am Terminal gespeichert, steht ein platzierter Kanister nach dem Laden wieder an seinem Platz.

## Leuchtdistanzen

Jede leuchtende Objektart hat einen Regler auf der Debug-Seite Glow, Tierarten auf der Seite Animals, das Terminal auf seiner eigenen. Gemessen wird ab der Spielfigur, beim Terminal ab der Kamera. Ein neues leuchtendes Objekt braucht ein Feld in `Tuning`, eine Zeile in `Tools()` und eine in `GlowKinds()`; die Anleitung steht am Anfang von `Rendering/Fernlicht.Glow.cs`. `FernCheck` meldet leuchtende Modelle ohne Regler.

## Speicherdaten

Alles liegt in den Unity-PlayerPrefs. **Fortschritt schreibt nur `SaveSession()`** (`Core/Fernlicht.Save.cs`), ausgelöst durch die Landung auf dem Knopf am Terminal (`World/Fernlicht.SaveButton.cs`). Quest, Fertigkeiten oder Ausrüstung nirgends sonst speichern, `FernTerminal` prüft das. Lautstärken, Tasten, Anzeige, Texte, Debug-Werte und das zuletzt gewählte Aussehen gelten als Einstellungen und werden wie bisher gespeichert.

"Restart Game" beginnt ein neues Spiel und löscht dabei den Spielstand sofort. Einstellungen, Lautstärken, Tasten, HUD und Texte bleiben.

- `fernlicht.*`: Spielstand, Fertigkeiten, Aussehen, Lautstärken und Anzeigegrößen
- `fernlicht.savedAt`: Zeitpunkt der letzten Speicherung in UTC, neun Nachkommastellen. Die Uhr zählt in Schritten von 100 ns, die letzten zwei sind deshalb immer 0.
- `fernlicht.session`: Seed, Ort, HP, Uhrzeit, Tiere und liegende Gegenstände als JSON. Ein neuer Wert braucht ein Feld in `SessionData` und je eine Zeile in `StoreMoment` und `RestoreMoment`.
- `fernlicht.savedLook`: Aussehen der Figur in diesem Spielstand
- `fernlicht.respawnStar`: Respawnkanister, Teil des Spielstands; `fernlicht.respawnKey`: seine Taste
- `fernlicht.text.*`: im Debug-Menü geänderte Texte
- `nacht.*`: letzte sichere Position beim Speichern (Altbestand, der Ort steht jetzt in `fernlicht.session`)
- `solstice.*`: Einstellwerte aus dem Debug-Menü, gespeichert mit "Save"
- `aurora.*`: ausdrücklich gespeichertes Preset

## Modelle und Bewegungen

- `Lumen.bytes` enthält die ursprünglichen Modelle, neuere liegen in eigenen Dateien (siehe "Neue Modelle"). Den Aufbau beschreibt `LoadMeshes`.
- `RunCycle.csv` enthält 120 Bilder mit je 79 Bewegungskanälen und wird mit `Blender/bake_motion.py` aus `Fernlicht.blend` erzeugt. Die Figur nutzt daraus noch Einzelbewegungen, die Gangarten nicht mehr.
- Die Bewegung der Figur ist reine Darstellung und ändert keine Spielwerte. `Player/Fernlicht.BodyMotion.cs` berechnet die Haltung mit gedämpften Gelenken, `Fernlicht.Footwork.cs` setzt die Füße auf den Boden. Die Schritte hängen an der Blickrichtung, die Beine drehen sich also sofort mit der Figur, `Fernlicht.Gestures.cs` enthält Aufheben, Angeln, Anlegen, Schlag und Treffer.
- Gesicht: vier Modelle je Geschlecht (`Player/Fernlicht.Expression.cs`), Wechsel unter 75, 45 und 20 % der HP, zurück erst 2 % darüber. Die Risse im Winteranzug folgen denselben Stufen (`Player/Fernlicht.Outfit.cs`).
- `Blender/split_boots.py` nicht mehr einzeln ausführen: Es würde die neuen Unterschenkel und Stiefel durch die alten ersetzen. `player_cloth.py` nutzt daraus nur noch die Lesefunktionen.
- Tierangriffe: `Creatures/Fernlicht.Blows.cs` führt je Tier eine Schlaguhr mit Ausholen, Schlag, Durchschwingen und Rückkehr. Haltungen hängen an dieser Uhr, nie direkt an der Ausholzeit, sonst springen sie beim Treffer. Der Zeitpunkt des Schadens ist davon unabhängig.

## Headless bauen

```
"C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe" -batchmode -quit -projectPath Unity -buildTarget Win64 -executeMethod FernBuild.Windows -logFile Unity-Build.log
```

Das Projekt darf dabei nicht im Unity-Editor geöffnet sein. Das Ergebnis liegt in `Game-Build/Fernlicht.exe`.

## Headless prüfen

```
"C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe" -batchmode -quit -projectPath Unity -executeMethod FernCheck.Run -logFile check.log
```

`Assets/Editor/FernCheck.cs` prüft, ob bekannte Seeds dieselbe Welt ergeben, ob die Greifhaken-Route erreichbar ist und ob sich die Quest abschließen lässt. Vor jedem Commit ausführen. Neue Schaltflächen und Regler in Menüs mit `MenuButton`, `MenuSlider` und `MenuToggle` anlegen, sonst sind sie mit dem Controller nicht erreichbar.

`Assets/Editor/FernSoak.cs` (Methode `FernSoak.Run`) spielt 50 Sekunden lang viele Welten mit zufälligen Eingaben durch und meldet Ausnahmen und unmögliche Zustände, zum Beispiel Tiere im Boden. Nach Änderungen an Welt, Tieren oder Bewegung ausführen.

`Assets/Editor/FernUi.cs` (Methode `FernUi.Run`) nimmt alle Menüs und Anzeigen in mehreren Auflösungen auf und bedient sie mit simulierter Maus und simuliertem Controller. Die Umgebungsvariablen stehen am Anfang der Datei.

`Assets/Editor/FernMotion.cs` (Methode `FernMotion.Run`) misst Füße, Knie, Rutschen und Ruckeln beim Gehen, Rennen und Umkehren, wie im Spiel mit 144 und 60 Bildern je Sekunde. Zum Vergleichen von Messwerten ohne `FERN_OUT` starten, sonst zählt das Knie doppelt. Mit `FERN_OUT` entstehen Bildfolgen von der Seite und von hinten sowie eine Tabelle aller Gelenke. Auch hohe Sprint-Stufen prüfen (`sprint5`, `sprint10`), dort ist die Figur mehr als doppelt so schnell. Nach Änderungen an der Figur ausführen.

`Assets/Editor/FernShow.cs` führt die Laufbewegung im sichtbaren Editor vor: Menü "Fernlicht > Laufbewegung vorführen" oder `Unity.exe -projectPath Unity -mute -executeMethod FernShow.Run`. WASD übernimmt die Steuerung, F1 setzt die Vorführung fort.

`Assets/Editor/FernPerf.cs` (Methode `FernPerf.Run`) misst die Zeit je Bild in allen Biomen mit den früheren und den jetzigen Sichtweiten, dazu mit Wetter. Nach Änderungen an Sichtweiten, Modellen oder Wetter ausführen.

`Assets/Editor/FernStar.cs` prüft den Respawnkanister samt Drop-Werten für Tag, Nacht und einzelne Tiere (läuft in `FernCheck` mit). `FernStar.Run` nimmt Bilder vom Tragen, Platzieren und von der Rettung auf (Zielordner `FERN_OUT`).

Diese Prüfungen laufen ebenfalls in `FernCheck` mit, `Run` erzeugt dazu Bilder in `FERN_OUT`:

| Datei | Prüft | `Run` |
|---|---|---|
| `FernFigure.cs` | HP-Schwellen der Gesichter, Kleidung, LEDs, Zufallsfigur | Gesichter, Kleidung, Risse |
| `FernTerminal.cs` | Speichern nur am Terminal, Laden, Platz in jeder Welt, Datum und Zeitzone (allein: `FernTerminal.CheckAlone`) | Terminal bei Tag, Nacht und beim Speichern |
| `FernBlows.cs` | Schläge aller Tiere ohne Sprünge | Messung bei 60, 144 und 360 Bildern je Sekunde (`blows.csv`) und Bildfolgen |
| `FernWelt.cs` | Regen, Gewitter, leere Texte, Leuchtdistanzen | keine |

Diese Prüfungen nacheinander ausführen, nie gleichzeitig, auch nicht in zwei Projektkopien: Sie teilen sich die PlayerPrefs des Unity-Editors und würden sich gegenseitig Testwerte hinterlassen.

Testläufe sind stumm: Mit `-batchmode` spielt das Spiel nie Ton ab, bei einem Lauf mit Fenster hilft `Fernlicht.exe -mute` (`Silent` in `Audio/Fernlicht.Audio.cs`).

## Tag, Nacht und Schwierigkeit

`World/Fernlicht.DayNight.cs` steuert die Zeit. Ein Tag dauert 1200 Sekunden: etwa 7,5 Minuten hell, 5,7 Minuten dunkel, dazwischen je rund 3,4 Minuten Dämmerung. `daylight` läuft von 1 (Tag) bis 0 (Nacht). `NightLevel()` macht daraus den Wert für die Tiere, er steigt erst in der zweiten Hälfte der Dämmerung.

Mit der Nacht ändern sich alle Tiere gleichzeitig. Vorgaben in der Klasse `Tuning`, einstellbar im Debug-Menü:

| Wert | Tag | Nacht |
|---|---|---|
| Schaden | 1 | Tierfaktor 1,55 mal `nightDamageMultiplier` 1,55 = 2,40 |
| Tempo | 1 | 1,24 (`nightRush`) |
| Aufmerksamkeit | 1 | 1,25 (`nightSense`) |
| Ausholzeit (Warnsignal) | 1 | 0,82 |
| Pause zwischen Angriffen | 1 | 0,74 |
| Widerstand gegen Faustschläge | 1 | 1,65 (`armor`) |
| Wiederkehr besiegter Tiere | 1 | 1,5-mal so schnell (`nightRespawn`) |

Die Arten stehen in `Creatures/Fernlicht.Species.cs`. `daySense` macht eine Art tagsüber friedlich: Huskys greifen dann nur an, wenn man sie trifft, Eidechsen und Affen nur, wenn man sie fast berührt.

Vögel und Fische greifen nur nachts an (`smallNight`). Ein Vogel geht vor der Figur in Stellung und zeigt das Warnzeichen. Sein Ziel steht fest, sobald er losstürzt, ein Schritt zur Seite genügt also. Pausen, Warnzeiten und Reichweiten stehen auf der Debug-Seite Wildlife, Schaden und Leben auf der Seite Animals. Dort lassen sich auch Tempo, Alarmradius, Ausholzeit und Angriffspause jeder Tierart einstellen.

Damit Angriffe fair bleiben, kündigt sich jedes Tier an: Warnklang und Zeichen beim Bemerken, sichtbares Ausholen vor dem Biss und ein warmer Bildrand auf der Seite, aus der die Gefahr kommt (`SenseThreat`, Stärke `threatHint`).

Der Weg führt vom Leichten zum Schweren: Dschungel und Herbst mit schwachen Tieren, die Wüste mit Skorpionen und Schlangen, die man noch mit der Faust besiegt. Feuer-Dinos, Eisbären, Wölfe und Haie lassen sich erst mit dem Schneeball-Handschuh besiegen, bis dahin muss man ausweichen.

## Wetter und Bildschirmeffekte

- `World/Fernlicht.Weather.cs`: Liste `weatherLayers`. Eine Schicht ist ein Zeichenaufruf, die Teilchen bewegt `Resources/Weather.shader` auf der Grafikkarte.
- `World/Fernlicht.Storm.cs` und `Resources/Lightning.shader`: Gewitter im Wasserbiom mit Blitz, Donner und Licht auf der Umgebung (`_Flash`, `_FlashDir` in `Island.shader`). Höchstens drei Lichtstöße je Sekunde, auch bei Änderungen einhalten.
- `Rendering/Fernlicht.ScreenEffects.cs` und `Resources/BiomeLens.shader`: Hitzeflimmern, Frost, Tropfen, Lichtbahnen, Blitz. `screenEffects` (0 bis 1) schwächt alles ab, `flashes` dämpft Blitze.
- `Rendering/Fernlicht.Batches.cs`: Feste Weltobjekte werden gesammelt gezeichnet. Das Bild braucht dadurch nur noch etwa halb so viel Rechenzeit.

## Bilder ohne Fenster

`Assets/Editor/FernShot.cs` nimmt Biome, Tiere und einzelne Modelle headless auf. Die Aufrufzeile und das Format der Aufnahmeliste stehen am Anfang der Datei.

## Neue Modelle

Modelle entstehen in `Blender/build_*.py` und landen über `Blender/lumen.py` in eigenen Dateien unter `Resources`:

| Skript | Datei | Inhalt |
|---|---|---|
| `build_creatures.py` | `CreatureModels.bytes` | alle Tiere, Chromteile der Bären, Rakete, Respawnkanister |
| `build_props.py` | `PropModels.bytes` | Felsen, Kakteen, Lampen, Dekoration |
| `build_plants.py` | `PlantModels.bytes` | Bäume, Farne, Gräser, Blüten, Wolken, Berge, samt Fernmodellen |
| `build_structures.py` | `StructureModels.bytes` | Iglu, Ruine, Dock, Wabe, Funkmast, Flugzeug, Shuttle, Werkzeuge, Inuit, Speicherterminal (`term*`) |
| `build_player_gear.py` | `PlayerModels.bytes` | Rückengerät und Ausrüstung; bindet `player_clothes.py` und `player_cloth.py` (Kleidung), `player_faces.py` (Gesichter) und `player_shapes.py` (Grundformen) ein |
| `build_saga_models.py` | `SagaModels.bytes` | Eisbanane, Eisarme, Antenne, Erddrache, Elfen, Kamin, Feuerelefant |
| `build_story_models.py` | `StoryModels.bytes` | Alles hinter der Burg: Eiskristalle, Riff, Kugelfisch, Schiff, Koalas, UFO |
| `build_act_models.py` | `ActModels.bytes` | Eiszelle, Feuerbaum, Banner, Mastfuß, Schemel, Schlund des Kugelfischs |
| `build_tale_models.py` | `TaleModels.bytes` | Diamantsuche: Elster, Rabe, Apotheke, Reaktor, Kuppelhälften, Troll, Lagerfeuer, Schildkröte, Magnet, Teile, Monitor, Kolben, Diamant, Kanone, Pflanzen des Gorillaplaneten |
| `build_realm_models.py` | `RealmModels.bytes` | Holzburg, Ritter, Adel, Königspaar, Waffen, Fahnen |

Kollision, Weltdaten und Kamera sind auf Drehpunkt, Stammradius und Durchgänge der ursprünglichen Modelle abgestimmt. Neue Fassungen müssen diese Maße einhalten.

 Beim Start ersetzen sie gleichnamige Modelle aus `Lumen.bytes`. Zum Zurücknehmen eines Modells genügt es, es aus dem Bauskript zu entfernen und neu zu exportieren.

Häufige Modelle haben eine vereinfachte Fassung für die Ferne (`FarModels.bytes`, gleicher Name mit angehängtem `~`). Pflanzen bringen ihre Fernmodelle aus `build_plants.py` selbst mit. Für alle Modelle aus der Liste `KEEP` nach Änderungen das Skript `Blender/build_far_models.py` neu ausführen, sonst springt das Aussehen beim Wechsel (Regler "Detailed models up to", Vorgabe 70 m). Harte Dekoration bekommt ihr Hindernis in `DecorHull` (`World/Fernlicht.Decor.cs`).

Alle Sichtweiten stehen in der Klasse `Tuning` und auf der Debug-Seite Distance, nie fest im Code. Neue Grenzen dort ergänzen. Der Nebel (`_FogScale`) begrenzt die Sicht zusätzlich.

Das Spiel rechnet 90 Schritte je Sekunde und zeigt Zwischenstände (`Rendering/Fernlicht.Smoothing.cs`). Bekommt etwas Bewegliches eine eigene Position, gehört sie dort dazu, sonst ruckelt es.

Chrom rechnet `Island.shader` selbst (`_Chrome`, `materials[15]`), der Respawnkanister hat eigenes Aufhelllicht (`_Fill`, `materials[16]`).

## Startbildschirm und Unity-Lizenz

Der Hinweis "Made with Unity" ist in `ProjectSettings.asset` abgeschaltet (`m_ShowUnitySplashScreen: 0`). Mit Unity 6 ist das auch in Unity Personal erlaubt. Personal gilt bis 200.000 US-Dollar Umsatz und Finanzierung in zwölf Monaten, darüber ist Unity Pro nötig. Quelle: https://unity.com/en/products/pricing-updates (geprüft am 25.12.2026). Mit einer älteren Unity-Version darf der Hinweis nicht ohne Weiteres entfernt werden.
## Questschluss und Ausrüstung ergänzen

- `Blender/build_quest_gear.py` baut `QuestModels.bytes`: Stiefel, Greifhaken, Handschuh, Iglu-Einrichtung, Felsen.
- `FernEnding.Run` macht Bilder vom Questschluss, `FernGear.Run` von der Ausrüstung (Zielordner `FERN_OUT`). Ihre Regeln laufen in `FernCheck` mit.
- Weitere Arten friedlich machen: `Peaceful(e)`.
- `Island.shader`: `_Indoors` und `_Room` nehmen im Iglu das Tageslicht weg.
- **Kombinieren:** `StartFusion(modell1, modell2, gegenstand, danach)` zeigt nur die Vorführung, der neue Gegenstand gehört der Figur schon vorher. Eine weitere Kombination braucht eine Zeile in `DrawFusionResult`, `StowPlace` und `DrawStow`. Test: Debug > Gear, "Test combining".
## Farbe des Rucksacks

Flächen mit Alpha 120 in `build_player_gear.py` färbt der Shader mit `_PackTint`. `_GaugeYellow` schaltet HP-Kugel (x) und Brustanzeige (y) auf festes Gelb. Regler auf der Debug-Seite Character.
## Tod und Neuladen

`FernReload.Run` prüft im Spielmodus, ob der letzte Spielstand nach dem Tod geladen wird. Diese Methode ohne `-quit` starten, sie beendet Unity selbst. `FernStar.Run` prüft zusätzlich Aufheben, Blinklicht und das Kompasszeichen. Alle Werte stehen auf der Debug-Seite des Kanisters.
## Besiegen, Auftauchen und Baumleben

- `BurrowOf(e)` sagt, wie tief ein Tier im Boden steckt: 0 = frei, 1 = verschwunden. Alles andere (Bild, Klang, Brocken) folgt daraus. Der Shader schneidet das Tier über `_DrillCut` am Bohrer ab.
- Eine neue Tierart braucht nur eine Größe in `BurrowShape`, wenn die aus `Species` nicht passt.
- Affen: `MonkeyPlay` ist ein Ablauf aus den Abschnitten `PlayWalk` bis `PlayDrop`. Wird der Affe wütend, lässt er sich fallen und greift an.
- `FernWild.CheckAlone` prüft das in rund 20 Sekunden, `FernWild.Run` macht Bildstreifen (`FERN_OUT`, mit `FERN_ONLY` nur Teile davon). `FernNight.Check` prüft Nachttiere und Inuit, beim Königstintenfisch samt Übergabe der Eisbanane. Beide laufen in `FernCheck.Run` mit.
- Modelle: `Blender/build_night_creatures.py` (Nachttiere), `Blender/build_quest_gear.py` (Bohrer, Brocken, Ast, Liane, Brauen).
## Pausemenü und Oberfläche

- Ab Escape gilt `StatePaused`, die Spieluhr steht. Die Fahrt ins Display läuft in echter Zeit über `menuRide`.
- "Quit Game" läuft über `quitting` und `farewell`: Die Fahrt läuft rückwärts, dann übernehmen `PoseSleep`, `LayFigure` und `FarewellCamera`. `QuitNow` beendet das Programm. Kann sich die Figur nicht hinlegen (`CanLieDown`), endet das Spiel sofort.
- Menüfarben nur über `theme`, nie fest im Code. Die Farbtöne stehen auf der Debug-Seite Menus.
- `FernMenu.Check` läuft in `FernCheck.Run` mit und prüft auch den Hinweis nach dem Intro und "Quit Game". `FernMenu.Run` macht Bilder der Fahrt (`FERN_OUT`, mit `FERN_MENU` nur einzelne Szenen, `sleep` zeigt das Schlafenlegen).
- Das Display baut `Blender/build_menu_device.py`, die Menüklänge `Tools/generate_sounds.py`.
## Android

- `Unity-Android-Build.cmd` oder `FernBuild.AndroidApk` (mit `-buildTarget Android`) baut `Android-Game-Build/Fernlicht.apk` für ARM64 im Querformat. Dafür braucht Unity das Modul Android Build Support. Die fertige APK liegt nicht in Git.
- Bedienung über Touch-Tasten (`Input/Fernlicht.Input.cs`). USE steht für E: reden, greifen, aufheben. Sprinten und Schleichen rasten auf dem Handy von Haus aus ein.
- **Einfache Grafik** (`Rendering/Fernlicht.Quality.cs`, in den Optionen "Simple graphics"): auf Mobilgeräten von Haus aus an, auf dem PC aus. Sie begrenzt Sichtweiten beim Zeichnen (`Reach`), ohne die Werte im Debug-Menü zu ändern, und schaltet in `Island.shader` und `BiomeLens.shader` das Schlüsselwort `FERN_LITE` ein. Kein `clip()` und kein `discard` in den `FERN_LITE`-Zweig von `Island.shader` schreiben: Schon ein unbenutztes bremst Tablet-Chips.
- **Auflösung:** Mobilgeräte starten mit 720 Zeilen. Läuft das Spiel 5 s lang unter 26 Bildern je Sekunde, schaltet es selbst bis 540 herunter. Wählt der Spieler eine Auflösung, bleibt es dabei.
- **Hindernisse:** `World/Fernlicht.SolidGrid.cs` sucht nur in der Nähe. Ein Hindernis nach dem Weltaufbau nur mit `MoveSolid` verschieben oder `gridStale` setzen. `FernCheck` vergleicht mit der ganzen Liste.
- `FernPhone.Run` vergleicht volle und einfache Grafik auf dem PC. `FERN_SIMPLE=1` macht mit `FernShot` Bilder in einfacher Grafik.
- `_android_build/` ist ein alter Stand und wird dafür nicht gebraucht.
## Drache, Ritter-Universum und Elfen

- Das Ritter-Universum liegt bei `RealmX` in derselben Szene. `RealmPoint(x)` sagt, ob ein Punkt dazugehört. `H`, `Zone` und `Edge` fragen es zuerst ab, die Insel selbst bleibt unverändert. Der Aufbau läuft nach `Layout` ohne `Rand`.
- Der Drache ist ein Ablauf aus Zuständen (`DragonComes` bis `DragonRests`). Solange `DragonHolds` gilt, steuert er Figur und Kamera, Kampf und Klima ruhen.
- Zurück geht es mit einem Sprung auf seinen Rücken (`Creatures/Fernlicht.DragonMount.cs`, `dragonRidden`), nicht mehr mit E. In die Krallen nimmt er die Figur nur bei der Abholung.
- `RealmLife` ersetzt dort Tiere und Klima.
- Solange der Königstintenfisch die Eisbanane anbietet, zeigt `bananaGiver` auf ihn und `TickGift` hält den Ablauf der Niederlage an.
- `FernGear.CheckSagaAlone` prüft Kombinieren, Eisbanane, Jeti, Antenne, Flug, Rückweg und Elfen in rund 15 Sekunden (`Editor/FernSaga.cs`), der gleiche Test läuft in `FernCheck.Run` mit. Bilder: `FernGear.Run` mit `FERN_ONLY`, zum Beispiel `fusion,gift,dragon,flight,castle,hall,folk,elves,icearms,antenna,friends,hip`. Eidechsen, Freude im Vorbeilaufen und stumme Antenne prüft `Editor/FernFriends.cs`, es läuft darin mit.
- **Elfen:** `cart.at` ist die Höhe ihrer Füße in der Luft, nicht der Boden. Feenflügel: `elfWing` aus `build_saga_models.py`.
- `FernBlows.CheckAlone` prüft nur die Tierangriffe und den Neubau einer Welt, `FernBlows.Repeat` misst eine Art mehrmals.

## Die Reise hinter der Burg

- `Story/Fernlicht.Story.cs` hält den Abschnitt (`story`, `storyTime`) und verteilt Zeitschritt, Boden, Licht, Haltung und Zeichnen. Wechsel nur über `StartStory`.
- Alle Orte liegen bei `RealmX`, hintereinander entlang z. `InRealm` bleibt dadurch überall wahr, zu Hause ruhen Tiere, Klima und Wetter.
- `StoryHolds` heißt: Der Ablauf bewegt die Figur. `Swimming` heißt: Der Spieler schwimmt, `Swim` ersetzt `Travel`.
- Drachen beschreibt die Klasse `Drake`. Neue Farbe: Eintrag in `DrakeStyles` und `DrakeGlow`, Effekt in `DrawDrakeEffects`. Umgefärbte Modelle müssen in `Repainted` stehen, sonst sind ihre Farben zur Laufzeit nicht lesbar.
- Zum Ausprobieren haben die Debug-Seiten Castle Fight, Dragon Duel und Water Planet Knöpfe zum Hinspringen.
- Der Meeresboden, die Riffhänge und die Korallen entstehen aus `SeaNodes` und `SeaLinks`. Eine neue Rinne braucht nur dort einen Eintrag.
- `ApeAct` gibt Gorillas der Handlung eine Haltung vor (aufrecht, Hände an festen Punkten), das Tier im Dschungel bleibt unberührt.
- Feste Streuwerte liefert `Scatter`, nie `Rand`, damit sich nichts zwischen zwei Bildern ändert.
- Gemälde im Gorillatempel: `Blender/portrait.png` zeigt die Szene **ohne** Figur. Neu aufnehmen mit `FERN_ONLY=painting` und `FernEnding.Run`, die Datei nach `Blender/` kopieren, dann `build_story_models.py`. Die Figur malt `Story/Fernlicht.Portrait.cs` im Spiel dazu, in der Kleidung vom Wurf. `Freeze` und `Thaw` sichern dabei den Zustand der Figur.
- Im Tempel hält `TempleLimit` die Kamera aus dem Mauerwerk. Wer Maße in `ape_temple` ändert, muss `ApesEdge` und `TempleSolid` anpassen.
- `Blender/face_sculpt.py` baut Lider, Augenhöhlen und Brauen von selbst an jedes `eye()`. Wer ein Tier ergänzt, ruft dazu `snout`, `nostrils`, `pair` und `crease` auf.
- `FernGear.CheckActsAlone` prüft Verfolgung, Schneebälle, Handgegenstände, Bossreise, Eiszelle und Gemälde in rund 20 Sekunden (`Editor/FernActs.cs`). Bilder: `FernGear.Run` mit `FERN_ONLY`, zum Beispiel `inuit,foxes,heads,prison,power,gulp`.
- Die Kuppel des UFOs besteht aus zwei Hälften (`Story/Fernlicht.UfoLid.cs`). `LidInvites` entscheidet, ob sie offen ist, `lidOpen` ist der sichtbare Stand.

## Die Diamantsuche

Ablauf: Zelle des Inuit, Troll, Schildkrötenschild, König, Magnet, Absturz ins Iglu, Erfinder-Affe, Teile, Diamant.

- Einstellwerte und Regler stehen zusammen in `Debug/Fernlicht.TaleTuning.cs` (`TaleTools`), der Troll und der Schild haben die Debug-Seite "Troll / Shield".
- `Story/Fernlicht.RoyalShove.cs`: waagerechter Stoß des Königs vor das Tor, sobald `inuitJailed` gilt. Vorher bleibt es beim Wurf nach oben (`RoyalWrath`).
- `Creatures/Fernlicht.Troll.cs`: Zustände `TrollLazy` bis `TrollHome`. Nur ein Stamm im Weg führt zu `CrashTroll`, dabei fällt der Schild.
- `Player/Fernlicht.TurtleShield.cs`: `ShieldFaces(from)` sagt, ob der ausgerichtete Schild einen Angriff aus dieser Richtung abfängt. `magnetState`: 0 ohne, 1 Magnet haftet, 2 vom Erfinder umgebaut.
- `Story/Fernlicht.MagpieMagnet.cs`: Abprall (`StoryDeflect`), Wurf ins UFO (`StoryHurl`), Absturz zu Hause (`StoryUfoFall`), UFO im Iglu (`ufoInIgloo`), wartendes UFO zu Hause (`ufoHome`).
- `Story/Fernlicht.DiamondCraft.cs`: `craft` 0 bis 3 und `partsHave` (Bits 1 Flocke, 2 Schraube, 4 Muschel, 8 Schnabel). Der Affe ist `inventor` aus `Creatures/Fernlicht.Inventor.cs`, derselbe trägt anfangs das Seil.
- Neue Werte im Spielstand: `shieldOwned`, `magnetState`, `craft`, `partsHave`, `ufoInIgloo`, `ufoHome`. `ResetTale` setzt sie für ein neues Spiel zurück.
- `Audio/Fernlicht.TaleSound.cs`: `TuneNow` wählt die Musik des Ortes, `seaFilter` dämpft unter Wasser alles, `Colossus` lässt Drachen rufen, `SwayCamera` bewegt die Kamera im Drachenflug.
- `Story/Fernlicht.Gunners.cs`: Kanoniere beider Schiffe. Ihre Plätze (`ShipGunSpots`) dürfen nicht auf den Startplätzen der Mannschaft liegen (`ResetCrew`), sonst klemmt dort ein Koala fest.
- Klänge: Liste `TALE_SOUNDS` in `Tools/generate_sounds.py`. Einzelne neu erzeugen: `python Tools/generate_sounds.py name1 name2`.
- Prüfungen: `FernGear.CheckTaleAlone` (Jeti, Bosszeiten, Sprung des Gorillas, `Editor/FernTale.cs`), `FernGear.CheckQuestAlone` (alles ab dem Drachensprung bis zum Diamanten, Musik, Kanoniere, `Editor/FernQuestCheck.cs`), beide unter 15 Sekunden und in `CheckSagaAlone` enthalten. `FernNight.CheckAlone` prüft nur die Nachttiere.
- Bilder: `FernGear.Run` mit `FERN_ONLY`, zum Beispiel `birds,apothecary,holster,offer,lid,cell,shove,troll,rush,shield,deflect,hurl,wreck,workshop,brew,diamond,gunners,wave,rotor,gate` (`Editor/FernQuest.cs`). `FernGear.Run` blendet Pflanzen und Bauten der Insel aus, `Overgrown` holt sie für eine Szene zurück.
