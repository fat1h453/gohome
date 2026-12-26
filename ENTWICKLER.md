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
| `Core` | Spielzustand, Konstanten, Datentypen, Mathematik, Speichern |
| `World` | Weltgenerierung, Weltdaten, Kollision, Klima und Wetter, Häufigkeit der Atmungskanister (`Stations`) |
| `Player` | Bewegung, Interaktion, Gesundheit, Kampf, Aussehen, Animation, Respawnkanister (`RespawnStar`) |
| `Creatures` | Tiere, Inuit und ihre Darstellung; Wespen und Raketen (`Wasps`), Chromteile und Feuer der Bären (`BearGear`), Ansatzpunkte (`Mounts`) |
| `Rendering` | Bildaufbau, Kamera, Figuren, Partikel |
| `Audio` | Klänge und Mischung, Schritte je Untergrund (`Footsteps`) |
| `UI` | Alle Texte (`Texts`), Introscreen, Optionen, Kompass, Sprechblasen, Hologramm, Figureneditor, Menünavigation |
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
Cfg(PageWeather, nameof(Tuning.lightning), "Lightning", "x", 0, 3),
```

Regler, Speichern, Verwerfen, Zurücksetzen und Presets entstehen daraus von selbst. Zwei weitere Zahlen am Ende sind die Werte für Cozy und Hard. `FernCheck` prüft jeden Eintrag.

## Texte

Jeder Text, den man im Spiel sieht, steht mit Schlüssel, Gruppe und Vorgabe in `UI/Fernlicht.Texts.cs`. Der Code holt ihn mit `Txt("schlüssel")`, Platzhalter `{0}` und `{1}` füllt `Txt(schlüssel, werte)`. Neue Texte dort eintragen, sie erscheinen dann von selbst im Debug-Menü auf der Seite Texts. Nicht änderbar sind die Beschriftungen des Debug-Menüs, Tastennamen und Einheiten.

## Respawnkanister

`Player/Fernlicht.RespawnStar.cs` enthält Ablauf und Regeln, `Rendering/Fernlicht.StarRendering.cs` die Darstellung. Er ist entweder fallen gelassen, getragen oder platziert. Stirbt die Figur, während einer platziert ist, ruft `BeginDeath` statt der Sterbeanimation `BeginRescue` auf (`StateRescue`): anfliegen, anheben, tragen, umarmen, winken, davonfliegen. Beim nächsten Start liegt ein platzierter Kanister wieder im Rucksack, weil jeder Start eine neue Welt erzeugt.

## Speicherdaten

Alles liegt in den Unity-PlayerPrefs:

- `fernlicht.*`: Spielstand, Fertigkeiten, Aussehen, Lautstärken und Anzeigegrößen
- `fernlicht.respawnStar`, `fernlicht.respawnKey`: Respawnkanister und seine Taste
- `fernlicht.text.*`: im Debug-Menü geänderte Texte
- `nacht.*`: letzte sichere Position
- `solstice.*`: Einstellwerte aus dem Debug-Menü, gespeichert mit "Save"
- `aurora.*`: ausdrücklich gespeichertes Preset

## Modelle und Bewegungen

- `Lumen.bytes` enthält die ursprünglichen Modelle, neuere liegen in eigenen Dateien (siehe "Neue Modelle"). Den Aufbau beschreibt `LoadMeshes`.
- `RunCycle.csv` enthält 120 Bilder mit je 79 Bewegungskanälen und wird mit `Blender/bake_motion.py` aus `Fernlicht.blend` erzeugt. Die Figur nutzt daraus noch Einzelbewegungen, die Gangarten nicht mehr.
- Die Bewegung der Figur ist reine Darstellung und ändert keine Spielwerte. `Player/Fernlicht.BodyMotion.cs` berechnet die Haltung mit gedämpften Gelenken, `Fernlicht.Footwork.cs` setzt die Füße auf den Boden. Die Schritte hängen an der Blickrichtung, die Beine drehen sich also sofort mit der Figur, `Fernlicht.Gestures.cs` enthält Aufheben, Angeln, Anlegen, Schlag und Treffer.
- Die Stiefel sind eigene Modelle. `Blender/split_boots.py` trennt sie vom Schienbein, `build_player_gear.py` ruft es am Ende auf.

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

`Assets/Editor/FernMotion.cs` (Methode `FernMotion.Run`) misst Füße, Knie, Rutschen und Ruckeln beim Gehen, Rennen und Umkehren, wie im Spiel mit 144 und 60 Bildern je Sekunde. Mit `FERN_OUT` entstehen Bildfolgen von der Seite und von hinten sowie eine Tabelle aller Gelenke. Auch hohe Sprint-Stufen prüfen (`sprint5`, `sprint10`), dort ist die Figur mehr als doppelt so schnell. Nach Änderungen an der Figur ausführen.

`Assets/Editor/FernShow.cs` führt die Laufbewegung im sichtbaren Editor vor: Menü "Fernlicht > Laufbewegung vorführen" oder `Unity.exe -projectPath Unity -mute -executeMethod FernShow.Run`. WASD übernimmt die Steuerung, F1 setzt die Vorführung fort.

`Assets/Editor/FernPerf.cs` (Methode `FernPerf.Run`) misst die Zeit je Bild in allen Biomen mit den früheren und den jetzigen Sichtweiten. Nach Änderungen an Sichtweiten oder Modellen ausführen.

`Assets/Editor/FernStar.cs` prüft den Respawnkanister (läuft in `FernCheck` mit). `FernStar.Run` nimmt Bilder vom Tragen, Platzieren und von der Rettung auf (Zielordner `FERN_OUT`).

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
| `build_structures.py` | `StructureModels.bytes` | Iglu, Ruine, Dock, Wabe, Funkmast, Flugzeug, Shuttle, Werkzeuge, Inuit |
| `build_player_gear.py` | `PlayerModels.bytes` | Rückengerät und Ausrüstung |

Kollision, Weltdaten und Kamera sind auf Drehpunkt, Stammradius und Durchgänge der ursprünglichen Modelle abgestimmt. Neue Fassungen müssen diese Maße einhalten.

 Beim Start ersetzen sie gleichnamige Modelle aus `Lumen.bytes`. Zum Zurücknehmen eines Modells genügt es, es aus dem Bauskript zu entfernen und neu zu exportieren.

Häufige Modelle haben eine vereinfachte Fassung für die Ferne (`FarModels.bytes`, gleicher Name mit angehängtem `~`). Pflanzen bringen ihre Fernmodelle aus `build_plants.py` selbst mit. Für alle Modelle aus der Liste `KEEP` nach Änderungen das Skript `Blender/build_far_models.py` neu ausführen, sonst springt das Aussehen beim Wechsel (Regler "Detailed models up to", Vorgabe 70 m). Harte Dekoration bekommt ihr Hindernis in `DecorHull` (`World/Fernlicht.Decor.cs`).

Alle Sichtweiten stehen in der Klasse `Tuning` und auf der Debug-Seite Distance, nie fest im Code. Neue Grenzen dort ergänzen. Der Nebel (`_FogScale`) begrenzt die Sicht zusätzlich.

Das Spiel rechnet 90 Schritte je Sekunde und zeigt Zwischenstände (`Rendering/Fernlicht.Smoothing.cs`). Bekommt etwas Bewegliches eine eigene Position, gehört sie dort dazu, sonst ruckelt es.

Chrom rechnet `Island.shader` selbst (`_Chrome`, `materials[15]`), der Seestern hat eigenes Aufhelllicht (`_Fill`, `materials[16]`).

## Startbildschirm und Unity-Lizenz

Der Hinweis "Made with Unity" ist in `ProjectSettings.asset` abgeschaltet (`m_ShowUnitySplashScreen: 0`). Mit Unity 6 ist das auch in Unity Personal erlaubt. Personal gilt bis 200.000 US-Dollar Umsatz und Finanzierung in zwölf Monaten, darüber ist Unity Pro nötig. Quelle: https://unity.com/en/products/pricing-updates (geprüft am 25.12.2026). Mit einer älteren Unity-Version darf der Hinweis nicht ohne Weiteres entfernt werden.
