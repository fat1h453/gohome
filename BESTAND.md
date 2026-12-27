# Bestand: Fernlicht / Go Home

Stand: Commit `3056909`, vor der Aufteilung des Codes. Die neue Ordnerstruktur beschreibt [ENTWICKLER.md](ENTWICKLER.md). Grundlage ist das Lesen von Code und Projektdateien; das Spiel wurde dafür nicht gestartet. Verwiesen wird auf Methoden- und Feldnamen, weil `Fernlicht.cs` in mehrere partial-Dateien aufgeteilt wird. Was seitdem dazukam, steht in [Abschnitt 18](#18-stand-vom-26122026).

## 1. Aufbau

| Teil | Ort | Inhalt |
|---|---|---|
| Spiellogik, UI, Rendering, Audio | `Unity/Assets/Scripts/Fernlicht*.cs` | eine einzige Klasse `Fernlicht : MonoBehaviour` |
| Weltdaten | `ReadLand`, `PropGroupN` | 145 `Ground`- und rund 15.250 `Prop`-Aufrufe |
| Szene | `Unity/Assets/Scenes/Lumen.unity` | nur ein GameObject mit `Fernlicht`; Kamera, Audio und Welt entstehen zur Laufzeit |
| Modelle | `Resources/Lumen.bytes` | 319 Meshes (ca. 433.000 Vertices), Vertexfarben, keine Texturen; gelesen von `LoadMeshes` |
| Animation | `Resources/RunCycle.csv` | 120 Zeilen mal 79 Spalten; gelesen von `LoadRunCycle` und `RunPose` |
| Shader | `Island`, `CanopyDepth`, `Breath` | Welt/Himmel/Wasser/HP-Kugel, Schattenkarte, Atemdunst |
| Sprechblasen | `spokenLines` in `UI/Fernlicht.Dialogue.cs` | Text im Stil der Oberfläche; die früheren Bilder `Satz0` bis `Satz13` werden nicht mehr geladen |

Built-in Render Pipeline, Gamma-Farbraum, Mono, alte Input-API (`activeInputHandler: 0`). Es gibt keine Prefabs, Animator-Controller oder UI-Canvases.

**`Lumen.bytes`:** int Anzahl, dann je Mesh 16 Byte ASCII-Name, int Vertices, int Indizes, je Vertex 3 float und 4 Byte RGBA, danach int-Indizes. Vertex-Alpha 41 markiert Haut, 82 Haare (`Island.shader`, `vert`).

**`RunCycle.csv`:** Spalten 0-12 Laufen, 13-25 Gehen, 50-62 Sprint (seit der neuen Figurenbewegung ungenutzt, siehe `Player/Fernlicht.BodyMotion.cs`), 26-49 Tier-Loops und Einzelbewegungen, 63-69 Faustschlag, 70-72 Rückstoß, 73-78 Tierangriffe (Fuchs, Eichhörnchen, Käfer, Wolf, Krabbe, Gorilla). Passt die Werteanzahl nicht zu 79 Spalten, greift eine einfache Ersatzbewegung in `RunPose`.

## 2. Start- und Laufzeitpfad

`Awake`: Kamera, Audioquellen, Schattenkarte (2048), Spielstand lesen, Musik- und Ambient-Loops starten, 15 Materialien, Aussehen, Meshes, `Roll(0)` (Seed), `Layout()` (Welt), `StartGame(stored>0)`, `LoadTuning()`, `BuildWorldBodies()`.

- Ohne Spielstand: Charaktereditor, danach Absturzsequenz und `Wake`.
- Mit Spielstand: direkt ins Spiel, immer an der Absturzstelle, mit 30 % Leben und neuer Welt.

`Update` je Frame: Tuning sichern, ggf. `RebuildWorld`, Eingabe, `Tick`, `SyncBodies`, `DrawScene`, Schattenpass (`depthPass`).

`Tick`: fester Simulationsschritt von 1/90 s, höchstens 0,1 s je Frame; `cfg.timeScale` wirkt nur in `state` 1. Danach `Mix`.

`Sim` in `state` 1: `Travel` → `Swarm` (Biene) → `Nearby` (Interaktion) → `Interact` → `Climate` → `Wildlife` → Angriff.

`OnGUI` → `DrawOverlayGUI`: Debug-Menü, sonst Editor, End-/Todesbildschirm, Pausemenü oder HUD.

Gerendert wird je Objekt mit `Graphics.DrawMesh` in `Put`. Die Spiellogik nutzt keine Unity-Physik: Kollision rechnen `Resolve`, `Segment` und die Höhenfunktion `H`. Die Collider aus `BuildWorldBodies` werden nur mitgeführt.

## 3. Zustände

**`state`**

| Wert | Bedeutung |
|---|---|
| 0 | Start/Charaktereditor (`characterEditorOpen`) |
| 1 | Spiel |
| 2 | Pause oder Debug-Menü; Rückkehr über `resumeState` bzw. `debugResumeState` |
| 3 | unbenutzt |
| 4 | Absturzsequenz, endet nach 5,87 s in `Wake` |
| 5 | Abholsequenz am Ende (`ceremony`, 14,1 s) |
| 6 | Endbildschirm |
| 7 | Todesbildschirm |
| 8 | Sterbeanimation, 2,2 s |
| 9 | Rettung durch den Respawnkanister (`StateRescue`) |

**`stage` (Quest)**

| Wert | Bedeutung |
|---|---|
| 0 | Beginn |
| 1 | beide Seile, noch kein Stachel |
| 2 | nur Altbestand, wird beim Laden zu 3 |
| 3 | Greifhaken gebaut |
| 4-6 | nur Altbestand, wird beim Laden zu 3 |
| 7 | Schneeanzug aus der Wüstentruhe |
| 8 | Schneeballhandschuh vom Inuit |
| 9 | Angel fallen gelassen bzw. aufgehoben |
| 10 | Fisch gefangen |
| 11 | Fisch abgegeben, Ende; der letzte Spielstand vom Terminal bleibt erhalten |

**`biome`:** 0 Dschungel, 1 Herbst, 2 Wüste, 3 Winter, 4 Wasser.

**`kind` (Tier):** 1 Fuchs und Eichhörnchen (`id` unterscheidet), 2 Käfer, 3 Wolf, 4 Krabbe, 5 Fisch, 6 Gorilla. Werte 1-4 entsprechen dem Heimatbiom. Die Biene ist kein `Animal`, sondern liegt in den `bee*`-Feldern.

**`slot`:** Schreibposition im Ringpuffer der 100 Partikel (`motes`), kein Inventarplatz.

**Weitere**

- `ropes`: 1 Seil A, 2 Seil B, 3 beide. Ab 3 ist der Haken nutzbar.
- `peak`: aktueller Anker, 0 Tor, 1-5 Felsvorsprünge.
- `action`: 1/2 Seil, 3 Stachel, 7 reden, 9 Fisch abgeben, 10 Haken zum Nachbaranker, 11 Heilstation, 12 Truhe, 13 Haken aus der Wüste, 14 angeln, 15 Angel aufheben, 23 unbenutzt (früher Drache im Ritter-Universum, heute genügt ein Sprung). Gegenstände werden seit dem KI-Plan vom 27.12.2026 durch Berühren aufgehoben, gespeichert wird mit einem Sprung auf den Knopf am Terminal.
- `coat`, `rod`, `laser`, `stinger`: Anzug, Angel, Schneeballhandschuh, Stachel. `laser` ist ein alter Name.
- `speaker`: 0 Spieler, 1 Inuit, 2 Funk, 3 Respawnkanister.
- `dayMode`: 0 automatisch, 1 Tag, 2 Nacht.

## 4. Weltgenerierung und Seed

- `Roll(requested)`: bei 0 ein Zufalls-Seed von 1 bis 999999999, sonst der gewünschte. Zufällige Seeds werden wiederholt, bis die Regionsanordnung von der letzten abweicht (`fernlicht.layout`).
- `Rand` ist während des Aufbaus ein eigener Zufallsgenerator (`layoutState`, Faktor 48271). `Layout` setzt `layoutState` am Ende auf 0; danach nutzt `Rand` `UnityEngine.Random`.
- Reihenfolge: `Roll` → `Shuffle` (Regionen, Gorilla, Teich, Bienenstock, Seile, Inuit, Truhe) → `Layout` (Wasserteich, Anker, Tiere) → `ReadLand` (Boden, Props) → `Sites` → `BuildHulls`.
- **Der Seed bestimmt die Welt nur, solange Reihenfolge und Anzahl aller `Rand`-Aufrufe gleich bleiben.** Schon ein zusätzliches `Prop` verändert alles Nachfolgende.
- `RebuildWorld` (Debug-Menü) baut neu auf und behält Quest, Ausrüstung, Leben, Wasser und Hitze.
- Der Seed steht im Spielstand. Laden stellt dieselbe Welt wieder her, ein neues Spiel würfelt eine neue.

### Rotation der Außenregionen

- Zentrum: Quadrat bis 65 m um den Ursprung, immer Dschungel. Die Außenregionen liegen auf vier Seiten (`Side`: 1 +Z, 2 +X, 3 -Z, 4 -X).
- `north`, `east`, `south`, `west` enthalten jeweils ein anderes Biom 1-4. `Zone` liefert das Biom an einer Weltposition.
- Jedes Biom hat eigene lokale Koordinaten. `RX(k,a,c)`/`RZ(k,a,c)` drehen lokal nach Welt, `Turn(k)` nennt die Vierteldrehungen, `DX`/`DZ` rechnen Welt in Wüstenkoordinaten um.
- `Edge(a,c)` ist der Abstand zur Küste (negativ = Land), `H(x,z)` die Geländehöhe.
- `BuildWorldBodies` passt die Bodenmeshes für Dschungel, Wüste und Wasser an `H` an. Herbst und Winter hängen nicht vom Seed ab.

### Invarianten der Grapple-Route

Anker in Wüstenkoordinaten; `b` = `bendSign` (±1), `s` = `shelfOffset` (-6 bis 6):

| Anker | Position | Höhe | Abstand zum vorigen |
|---|---|---|---|
| 0 Tor | (65, 0) | Boden | - |
| 1 | (96, s) | 5 | höchstens 31,6 m |
| 2 | (116, s+17b) | 11 | 26,2 m |
| 3 | (139, s-5b) | 17 | 31,8 m |
| 4 | (162, s+12b) | 23 | 28,6 m |
| 5 | (185, s-7b) | 29 | 29,8 m |

1. `TetherTarget` erreicht höchstens 37 m, gemessen ab Spieler. Ausgelöst wird bis 4,4 m neben dem Anker. Bei 31,8 m bleiben nur 0,8 m Reserve: **Ankerabstände nicht vergrößern.**
2. Alle Anker, die Truhe (bei Anker 5) und das Tor müssen dieselbe Drehung (`RX(2,..)`), dasselbe `bendSign` und dasselbe `shelfOffset` benutzen.
3. Die Schlucht liegt bei `DX` 67-87. `Travel` sperrt sie für Fußgänger, `H` setzt sie auf -8. Tor (65) und Anker 1 (96) müssen auf den beiden Seiten bleiben.
4. Mit `action` 10 geht es nur zum benachbarten Anker. `action` 13 holt gestürzte Spieler ab `DX` 87 aus bis zu 34 m wieder hoch.
5. `H` formt um jeden Anker ein Plateau mit 11,5 m Radius. Props halten 8 m Abstand (`Prop`).
6. Das Tor (`gateX`/`gateZ`) braucht 7 m freien Platz, die Seile je 3 m.

### Feste Tier-Indizes

`Layout` legt Tiere in fester Reihenfolge an, und anderer Code greift per Index zu:

| Index | Tier | Verwendet in |
|---|---|---|
| 0-3 | Fuchs, 2 Eichhörnchen, Fuchs | - |
| 4-6 | Käfer | - |
| 7-9 | Wölfe | `Guard`, `TestWolf`, `Layout` (9 steht beim Inuit) |
| 10-12 | Krabben | `ResetWorld` (7-12 beim Dekodieren) |
| 13 | Gorilla | `ResetWorld`, `RebuildWorld` |
| 14-20 | Fische | 14 in `ResetWorld`, `RebuildWorld` |
| 21-28 | Krabben des Hinterhalts | `Ambush` |

`Prop` hält Abstand zu den Tieren 0-13. **Neue Arten nur hinten anhängen**, und auch dann ändert sich wegen `Rand` die Welt zu einem Seed.

## 5. Spieler

| Wert | Standard |
|---|---|
| Gehen / Sprint / Schleichen | 2 / 4 / 2,16 m/s |
| Sprungkraft / Schwerkraft | 7,49 / 21,5 |
| Beschleunigung | 14 |
| Im Wasser / beim Zielen | mal 0,71 / mal 0,81 |
| Kollisionsradius, Höhe | 0,304 m; 1,859 m, geduckt 1,44 m |
| Greifhaken | 0,856 je s, also rund 1,17 s, Bogen 6,13 m |

- `Travel` lehnt Schritte ab, die höher als 0,176 m steigen, in die Schlucht führen oder näher als 2,36 m an die Küste kommen.
- Während des Hakenflugs verursacht `Pain` keinen Schaden.
- Verletzung (`injury`) bremst um bis zu 15,4 %.

**Klima (`Climate`), Lebensverlust je Sekunde:** Dschungel 0,18; Herbst 0,58; Wüste 2,65 plus 0,018 je Hitzepunkt; Winter 6,4, mit Anzug 0,51; Wasser 0. An Heilstationen (`wood`, 3,38 m) heilt der Spieler 13 HP/s, nicht in der Wüste und im Winter nur mit Anzug. Hitze steigt um 5/s und fällt um 11/s. `water` sinkt in der Wüste, hat aber keine Wirkung.

## 6. Kampf

- Ohne Handschuh: Faustschlag über `Impact(0)`, 1 Schaden, 2,88 m Reichweite, 0,47 s Abstand. Wirkt nur gegen Fuchs, Eichhörnchen und Käfer.
- Mit Handschuh: `ThrowSnowball`/`TickSnowball`, 3 Schaden, 26 m/s, gerade Flugbahn, 49 m Reichweite, höchstens 3 Würfe/s und immer nur ein Ball gleichzeitig. Trifft alle Tiere außer Fischen.
- `Impact` mit Stufe 1/2 (früherer Laser) wird nicht mehr aufgerufen, damit sind auch `cfg.laserPower` und `cfg.aimRadius` wirkungslos.
- Nach einem Treffer ist der Spieler 0,91 s unverwundbar (`cfg.grace`), nach `Spawn` 3 s.
- Treffer am Spieler brauchen höchstens 2,8 m Abstand (`cfg.bite`), weniger als 1,86 m Höhenunterschied und freie Sicht.

### Gegner

| Tier | Anzahl | Schaden Tag | HP | Schaden volle Nacht | Tempo Verfolgung |
|---|---|---|---|---|---|
| Biene | 1 | 4 | 1 | 9,6 | flieht |
| Fuchs | 2 | 9 | 2 | 21,6 | 4,13 |
| Eichhörnchen | 2 | 9 | 2 | 21,6 | 4,13 |
| Käfer | 3 | 14 | 3 | 33,6 | 4,71 |
| Wolf | 3 | 23 | 3,33 | 55,3 | 6,24 |
| Krabbe | 11 | 39 | 3,5 | 93,7 | 12,4, mit Handschuh 4,8 |
| Fisch | 7 | 0 | 1 | 0 | greift nicht an |
| Gorilla | 1 | 33 | 9 | 79,3 | 5,23 |

- **Aufmerksamkeit (`Wildlife`):** 10,4 m plus `kind`, beim Schleichen 3,7 m, einmal wütend 18 m; nur im Heimatbiom. Der Gorilla bleibt bei 23 m um seinen Platz. Krabben sind im Wasserbiom immer wütend.
- **Angriff:** Ausholzeit (`wind`) 0,45 s, Krabbe 0,32 s, Gorilla 0,77 s; Pause 1,94 s, Gorilla 3,1 s.
- **Hinterhalt (`Ambush`):** Beim Betreten des Wasserbioms werden bis zu acht Krabben 6,7-9,3 m um den Spieler gesetzt.
- **Biene (`Swarm`):** sieht 15 m, hört Schritte und flieht. Der Stachel gelingt nur geduckt von hinten (`CanCatch`). Ab `stage` 2 ist sie inaktiv.
- **Wiederkehr:** 30 s (`cfg.respawnTime`).
- **Inuit (`Guard`):** schießt auf Wölfe im Umkreis von 22 m, 1,8 Schaden alle 0,48 s.
- Vögel (`Creatures/Fernlicht.Birds.cs`) kreisen tagsüber nur. Nachts stößt immer höchstens einer auf die Spielfigur herab. Fische beißen nachts, wenn man neben ihnen im Wasser steht (`FishNibble`).

## 7. Tag und Nacht

- Zyklus 1200 s (`dayCycleSeconds`). `dayPhase` 0 ist Mittag, 0,5 Mitternacht; `daylight = 0,5 + 0,5*cos(2*pi*dayPhase)`. Feste Modi blenden in 8 s über.
- Nachtstärke der Tiere: `Sat((0,52 - daylight) / 0,32)`. Sie beginnt knapp unter halbem Tageslicht und ist etwa 30 % des Zyklus voll.

| Wirkung bei voller Nacht | Faktor |
|---|---|
| Schaden je Tier (`nightDamage`) | 1,55 |
| Schaden global (`cfg.nightDamageMultiplier`) | 1,55, **zusätzlich**, zusammen 2,40 |
| HP je Tier (`nightHp`) | 1,0 |
| Tempo (`cfg.nightRush`) | 1,24 |
| Ausholzeit / Angriffspause | 0,82 / 0,74 |
| Rüstung (`cfg.armor`) | Schaden durch 1,65, nur bei Faust und Inuit, nicht beim Schneeball |

- Audio: Musik wird mit `daylight` multipliziert und ist um Mitternacht stumm. Ambient und Tierlaute sinken bis auf 58 %.
- Optik: `_Daylight` färbt blau und zeigt Sterne; Tieraugen leuchten (`AnimalEyes`).

## 8. Quest und Fortschritt

Vorgesehener Ablauf: zwei Seile und Bienenstachel (Herbst) → Haken → Wüstenroute → Anzug → Inuit im Winter gibt Handschuh → Gorilla (Dschungel) lässt Angel fallen → Fisch (Wasser) → Rückgabe → Abholung.

Die frühere Unterbrechung ab dem Gorilla ist behoben, siehe B-01 in [BUGFIXES.md](BUGFIXES.md).

`Advance` setzt `stage` und füllt Leben, Wasser und Hitze auf.

| Fähigkeit | Fortschritt durch | Bedarf je Stufe | Wirkung | Maximum |
|---|---|---|---|---|
| Sprint | Sekunden im Sprint | 20 * 3^(Stufe-1) | Tempo mal 1,1 je Stufe | 10 |
| HP | geheilte HP | 50 * 3^(Stufe-1) | +10 HP je Stufe | 10 |

## 9. Speichern

`PlayerPrefs`, unter Windows in der Registry unter `HKCU\Software\Lumen Transit\Fernlicht`. Firmen- und Produktname sind Teil des Pfads.

| Schlüssel | Bedeutung |
|---|---|
| `fernlicht.nacht` | Spielstand als Zahl, siehe unten |
| `fernlicht.wild`, `fernlicht.x/z/yaw/ledge` | älteres Format; `wild` wird noch gelesen (`oldSave`) |
| `nacht.x/z/yaw/dropX/dropZ/ledge` | Position, Angel, Anker; wird geschrieben, aber `Restore` wird nirgends aufgerufen |
| `fernlicht.hpSkill*`, `fernlicht.hpPerLevel`, `fernlicht.sprintSkill*` | Fähigkeiten und ihre Einstellungen |
| `fernlicht.character*` | Aussehen; `characterGear` ist die Kopfbedeckung |
| `fernlicht.master/music/effects/nature/bodySounds` | Lautstärken aus dem Optionsmenü |
| `fernlicht.*Scale` | UI-Größen |
| `fernlicht.hpYellowThreshold`, `hpRedThreshold`, `skillTabOffsetX/Y`, `statsKey` | HP-Farben, Anzeigeposition, Taste |
| `fernlicht.savedAt`, `fernlicht.savedLook` | Zeitpunkt der letzten Speicherung (UTC) und Aussehen in diesem Spielstand |
| `fernlicht.respawnStar`, `fernlicht.respawnKey` | Respawnkanister und seine Taste |
| `fernlicht.text.<Schlüssel>` | im Debug-Menü geänderte Texte |
| `fernlicht.layout` | letzte Regionsanordnung |
| `fernlicht.particleDensity2Applied` | einmalige Umstellung der Partikeldichte |
| `solstice.*` | laufende Debug-Werte, automatisch gespeichert (91 Namen in `toolNames`); enthält auch `life`, `water`, `heat`, `invul`, `dayPhase` und Lautstärken |
| `solstice.cfg.animal.<id>.damage/nightDamage/hp/nightHp` | Tierwerte; werden gelesen, aber nie geschrieben (B-02) |
| `aurora.*` | ein gespeichertes Debug-Preset (`Preset`) |
| `*.walkSkill*`, `nacht.animals`, `fernlicht.animals` | Altbestand, wird nur gelöscht |

**Aufbau von `fernlicht.nacht`:** `1 + stage*10 + ropes + 4 (Stachel) + 64000 (Anzug) + 256000 (Angel) + 512000 (Handschuh) + 1024000 (Angel liegt)`. `ResetWorld` leitet Fehlendes aus `stage` ab: ab 7 Anzug, ab 8 Handschuh, ab 10 Angel.

- Fortschritt wird nur am Terminal beim Flugzeugwrack gespeichert (`SaveSession`), nie automatisch.
- `RestartGame` beginnt ein neues Spiel, der Spielstand bleibt bis zum nächsten Speichern liegen. Debug-Werte bleiben.
- Nach dem Tod lädt der letzte Spielstand. `fernlicht.session` enthält Seed, Ort, Uhrzeit, HP, Tiere und liegende Gegenstände (`Core/Fernlicht.Session.cs`).

## 10. Audio

- Drei Kanäle für Einzelklänge (`Sound`): `foley` (Figur), `ambientOut` (Natur), `audioOut` (Effekte). Alles ist 2D; Entfernung wird nur teils über die Lautstärke angedeutet.
- Musik: `score0`-`score4` je Biom, `score5` für das Ende. Alle laufen dauerhaft, `Mix` blendet.
- Ambient je Biom: `ambience_jungle`, `_autumn`, `_blizzard`, `_rainwater`; die Wüste nutzt `air2`. Im Inspector über `biomeAmbience` austauschbar.
- `Tools/generate_ambiences.ps1` erzeugt die Ambient-Dateien.

## 11. Wetter und Effekte

- `Weather`: 34 x 34 m um den Spieler. Grundmenge Winter 880, Wasser 460, Herbst 225, sonst 171, mal `cfg.weather` (Standard 2).
- `_Mood` (`leaf`, `dust`, `snow`, `tide`) blendet Farbe, Nebel, Hitzeflimmern, Polarlicht und Sandschleier im Shader.
- `Burst`, `SpawnBreath` und `SpawnAirBubbles` teilen sich die 100 `motes`.
- `Illuminate` wählt die 8 nächsten Lichter. Positive Stärke ist warm, negative türkis.

## 12. Rückengerät und HP-Kugel

- Meshes `harness0` (normal) und `harness1` (Anzug), Material 11; `harness2` gehört zum Inuit.
- Die Kugel ist kein eigenes Objekt, sondern wird im Shader gezeichnet: Mitte (0; 0,432), Radius 0,100 in Mesh-Koordinaten, nur auf Flächen mit passender Vertexfarbe (`lens` in `Island.shader`: viel Grün und Blau, wenig Rot).
- Farbe: grün bis `hpYellowThreshold` (0,5), gelb bis `hpRedThreshold` (0,2), darunter rot. Der Füllstand folgt `life/maxLife`.
- Level-up über `_LevelPulse`: Läufer bei Sprint, CO2-Zeichen bei HP.
- `orbWorld` (0; 0,432; -0,466) ist der Ansatzpunkt der Statistikprojektion.
- **Ein neues Rückengerät muss Mesh-Namen, Kugelposition und Vertexfarben beibehalten**, oder Shader und `Put` werden mit geändert.

## 13. UI

Alles ist IMGUI: Kompass (`DrawCompass`), Statistik (`DrawSkillStats`, "V-tistics"), Sprechblasen (`DrawBalloon`), Charaktereditor, Pausemenü mit den Seiten AUDIO und INTERFACE SIZE, Todes- und Endbildschirm. Größen sind je Element von 0,6 bis 1,6 einstellbar, Text von 0,7 bis 1,5. Der Text ist Englisch.

## 14. Debug-Menü

Taste P, 28 Seiten: World, Player, Character, Combat, Wildlife, Animals, Inuit, Breathing Canisters, Climate, Weather, Day / night, Camera, Distance, Glow, Audio, Skills, Quest, Actions, Gear, Jungle, Antenna / Dragon, Knights, Elves, Respawn Item, Texts, Terminal, Menus, Hologram. Alle Regler stehen in der Liste `Tools()` und haben Wertebereich und Reset. Änderungen wirken sofort, bleiben aber nur mit "Save" erhalten. Unten: Presets Cozy, Standard, Hard und ein eigenes.

## 15. Eingabe

| Aktion | Taste |
|---|---|
| Bewegen / Umsehen | WASD / Maus oder Pfeiltasten |
| Sprint / Ducken / Springen | Umschalt / C / Leertaste |
| Interagieren | E |
| Angriff / Zielen | linke Maustaste oder F / rechte Maustaste |
| Statistik | V (`statsKey`, änderbar unter Options > Controls) |
| Respawnkanister platzieren | R (`respawnKey`, änderbar unter Options > Controls), Controller R3 |
| Pause / Debug | Esc / P |

Touch-Steuerung ist nur auf Mobilgeräten aktiv (`Application.isMobilePlatform`). Die Controller-Belegung steht in `Input/Fernlicht.Gamepad.cs` und in der `README.txt`.

## 16. Build

- `FernBuild.Windows` baut nach `Game-Build/Fernlicht.exe`, `FernBuild.AndroidApk` nach `Android-Game-Build/Fernlicht.apk` (nicht in Git).
- `Unity-Start.cmd` baut nur, wenn noch kein Build vorhanden ist, und startet ihn dann.
- Ein Headless-Build des unveränderten Stands mit 6000.3.10f1 war laut Auftrag erfolgreich, mit einer Shader-Warnung in `Island.shader`.
- `_android_build/` enthält eine identische Kopie von `Fernlicht.cs`. `Unity-Android-Build.log` zeigt einen Abbruch mit Code 1 auf einem anderen Rechner.
- `Fernlicht.html` ist eine eigene JavaScript-Fassung mit älterem Kampfsystem. Unity-Änderungen kommen dort nicht an.

## 17. Was beim Umbau stabil bleiben muss

1. `Fernlicht.cs` mit `.meta` (GUID `a321e700959e4208985520b8d2fd31e6`) und Klassenname, sonst verliert die Szene ihr Skript.
2. Reihenfolge und Anzahl der `Rand`-Aufrufe von `Roll` bis zum Ende von `Layout`.
3. Ankerabstände und Schluchtgrenzen der Grapple-Route.
4. Tier-Indizes 0-28.
5. Zahlenformat von `fernlicht.nacht` und alle Schlüsselnamen; dazu `companyName` und `productName`.
6. Mesh-Namen (höchstens 16 Zeichen), Vertexfarben-Kennungen und die 79 Animationsspalten.
7. Fester Simulationsschritt von 1/90 s.

## 18. Stand vom 26.12.2026

Die Abschnitte davor beschreiben den Stand vor dem Umbau. Seitdem dazugekommen:

**Weitere Tiere** (Vorgaben für Standard; Werte in `Core/Fernlicht.State.cs`, Verhalten in `Creatures/Fernlicht.Species.cs`)

| Tier | Biom | Anzahl | Schaden Tag | HP |
|---|---|---|---|---|
| Eidechse | Dschungel | 4 | 6 | 2 |
| Affe | Dschungel | 3 | 8 | 2 |
| Husky | Winter | 3 | 14 | 3 |
| Lawinenhund | Winter | 1 | 14 | 4 |
| Eisbär mit brennenden Chrom-Schlagringen | Winter | 2 | 34, dazu 8 durch Feuer | 9 |
| Skorpion | Wüste | 4 | 15 | 3 |
| Schlange | Wüste | 4 | 12 | 2 |
| Feuer-Dino | Wüste | 2 | 30 | 9 |
| Braunbär mit Chromschuhen | Herbst | 2 | 26 | 8 |
| Düsenwespe | Wüste | 4 | 12 je direktem Raketentreffer, 2 Raketen je Angriff | 2 |

Dazu Haie im Wasser (30 Schaden, 6 HP) sowie nachts angreifende Vögel und Fische (je 2 Schaden, 1 HP). `kind` 7 bis 16 steht in `Core/Fernlicht.Constants.cs`.

**Respawnkanister:** knallgelbes R mit einem Auge in der oberen Öffnung, fällt mit 12 % Wahrscheinlichkeit von besiegten Gegnern (seit dem 27.12.2026 nach Tag, Nacht und Tierart einstellbar, Abschnitt 25), höchstens einer im Besitz. Platzieren mit R, Markierung im Kompass. Stirbt die Figur, hilft zuerst der getragene am Todesort beim Aufstehen; nur ohne ihn trägt der platzierte sie zu seinem Platz. Beide beatmen sie mit CO2 auf 60 % Leben, danach gelten 6 s Schutz, und fliegen für immer davon. Code: `Player/Fernlicht.RespawnStar.cs`, `Player/Fernlicht.Revival.cs`.

**Speicherterminal:** schwebt halb kaputt am Flugzeugwrack, der einzige Ort zum Speichern (Sprung auf den Knopf am Roboterarm, `World/Fernlicht.SaveButton.cs`, `Rendering/Fernlicht.RobotArm.cs`). Die Projektion zeigt den Zeitpunkt der letzten Speicherung im Format und in der Zeitzone des Systems, mit neun Nachkommastellen. Code: `World/Fernlicht.Terminal.cs`, `Rendering/Fernlicht.TerminalRendering.cs`, `Core/Fernlicht.SaveTime.cs`, `UI/Fernlicht.HoloFont.cs`.

**Figur:** vier Gesichtsausdrücke je Geschlecht (Wechsel unter 75, 45 und 20 % der HP), zerrissene Startkleidung mit kaputten Gürtel-LEDs, geknickter Antenne und totem Bedienfeld am linken Unterarm, eckige CO2-Anzeige auf der Brust, Winterkleidung aus weiß-blauer Jacke mit Fellkapuze, blauer Plusterhose und braunen Stiefeln. Der Editor beginnt jedes Mal mit einer zufälligen Figur. Code: `Player/Fernlicht.Expression.cs`, `Player/Fernlicht.Outfit.cs`, `RandomizeLook`.

**Wasserbiom:** strömender Regen in zwei Schichten mit Aufschlägen am Boden, Gewitter alle 5 bis 13 s mit sichtbaren Blitzen, die die Umgebung aufhellen. Code: `World/Fernlicht.Storm.cs`.

**Tierangriffe:** Schlag mit Durchschwingen und Rückkehr statt abruptem Ende, Schaden und Tempo wie vorher. Code: `Creatures/Fernlicht.Blows.cs`.

**Leuchtdistanzen:** je Objektart ein Regler, 39 auf der Debug-Seite Glow, dazu je Tierart auf der Seite Animals. Code: `Rendering/Fernlicht.Glow.cs`.

**Atmungskanister:** eigene Debug-Seite Breathing Canisters mit Häufigkeit je Biom (0 bis 3x) und Leuchtdistanz. Bei 1x stehen je nach Seed 10 oder 11 in der Welt, in der Wüste von Haus aus keine. Code: `World/Fernlicht.Stations.cs`.

**Klänge:** eigene Schritte und Landungen auf Laub im Herbst, dazu Rascheln und Blätterfall. Jeder Schritt besteht aus vielen einzeln knickenden und reibenden Blättern, nicht aus Rauschen (`Audio/Fernlicht.Footsteps.cs`). Die Umgebungsschleifen heißen jetzt `bed*_day` und `bed*_night`.

**Texte:** 190 Dialog- und Anzeigetexte in 14 Gruppen, alle auf der Debug-Seite Texts änderbar, ein leerer Text blendet sein Popup aus (`UI/Fernlicht.Texts.cs`).

**Sichtweiten:** 16 Regler auf der Debug-Seite Distance: Modelle, Bäume, Gras, Gelände, Wolken, Dekoration, Effekte, Tiere, Leuchtaugen, Figuren, Lampen, Schatten, Nebel und Sichtbarkeit der Stationen. Messung: `FernPerf`.
## 19. KI-PLAN: Questschluss und Ausrüstung

**Ausrüstung:** Sprungstiefel mit aufladbarem Boost (`Player/Fernlicht.JumpBoots.cs`), neuer Greifhaken (`Player/Fernlicht.Grapple.cs`), Schneeballhandschuh (`Player/Fernlicht.SnowGlove.cs`). Der Gorilla springt im Angriff (`Creatures/Fernlicht.GorillaLeap.cs`), Beute liegt sichtbar in der Welt (`Creatures/Fernlicht.Drops.cs`).

**Absturzstelle:** Feuer und Licht am Wrack (`Rendering/Fernlicht.CrashSite.cs`).

**Questschluss:** Der abgegebene Fisch beendet das Spiel nicht mehr. Der Inuit lädt ins begehbare Iglu ein (`World/Fernlicht.IglooVisit.cs`, `Rendering/Fernlicht.IglooRoom.cs`), danach liegt der Gorilla im Dschungel unter einem Felsen, den die Figur mit der Angel wegschleudert (`Creatures/Fernlicht.BoulderRescue.cs`). Der Ablauf steht in `Core/Fernlicht.Ending.cs`.

**Friedlicher Dschungel:** `JunglePeace` schaltet das Verhalten um, `Peaceful(e)` ist die Liste der freundlichen Arten (`Creatures/Fernlicht.JunglePeace.cs`). Der Gorilla folgt auf Wunsch mit E (`Creatures/Fernlicht.Companion.cs`) und gräbt sich bei einer Niederlage ein (`Creatures/Fernlicht.Burrow.cs`).

**Spielstand:** neu sind `fernlicht.ending`, `fernlicht.apeFollows` und die Stiefel, alle nur über `SaveSession`. Alte Stände der letzten Queststufe beginnen bei der Einladung.
## 20. KI-PLAN2: Figur und Rucksack

- Der Rucksack schwebt ohne Gurte hinter der Figur, ist zerkratzt und hat sechs wählbare Farben (`Player/Fernlicht.BackpackFeedback.cs`, `Appearance.cs`). Gespeichert unter `fernlicht.characterPack`.
- Zerrissene Magenta-Stiefel (`Blender/player_clothes.py`).
- Im Figureneditor dreht man die Figur mit Maus, Finger, Pfeiltasten oder rechtem Stick, die Pfeilknöpfe sind weg.
- Stimme der Figur neu und geschlechtsneutral (`Tools/generate_sounds.py`, Abschnitt "Stimme der Spielfigur").
## 21. KI-PLAN3: Respawnkanister und Tod

- Im Kompass steht ein R mit Auge. Oben am Kanister blinkt ein gelbes Licht, sein Propeller ist im Wellenbereich zu hören.
- Einen platzierten Kanister hebt man mit E wieder auf (`OfferStar`, `LiftStar`).
- Nach der Wiederbelebung ist der CO2-Wert 100 %. Dazu Klänge für Atemgerät und Würgen.
- Ohne Kanister lädt der Tod nach einer Abblende den letzten Spielstand. Gibt es keinen, kommt das bisherige Menü (`EndDeath`, `ReloadSession`).
## 22. KI-PLAN4: Tiere, Verhalten und Besiegen

- **Besiegen:** Kein Tier stirbt mehr sichtbar. Es rennt weg, formt den Unterkörper zum Bohrer und verschwindet im Boden. Nach der Wartezeit bohrt es sich an einer zufälligen Stelle seines Bioms wieder hoch (`Creatures/Fernlicht.Burrow.cs`). Fische und Haie bleiben in ihrem Gewässer, die Biene am Bienenstock. Brocken und Klang richten sich nach dem Biom.
- **Drohhaltung:** Im Angriff werden Tiere größer, zittern und bekommen schräge Brauen und rote Augen (`Eyes`, Wert `threat`).
- **Affen** klettern, hängen kopfüber am Schwanz und schwingen an Lianen zum nächsten Baum. **Papageien** sitzen zwischen den Runden auf Ästen (`Creatures/Fernlicht.TreeLife.cs`).
- **Krabben:** Die acht Krabben des Hinterhalts warten im Boden und graben sich nacheinander aus. Die drei übrigen leben sichtbar an ihrem Platz.
- **Beute:** Seil und Stiefel sieht man schon am lebenden Tier. Das Seil trägt nur ein Affe (`ropeCarrier`). Gefallene Beute schwebt, dreht sich, schwankt und leuchtet (`Hover`, `LootGlow`).
- **Nachttiere:** Eule mit Gummifüßen und Helicarrier-Propellern (Herbst, fliegt), Riesenschnecke auf Panzerketten (Dschungel, bleibt immer feindlich), Jeti auf dem Schwebebrett (Schnee), Königstintenfisch (Wasser). Dateien: `NightCreatures`, `NightCreatureRendering`, `SquidBubbles`.
- **Inuit:** Nachts schläft er bei geschlossener Tür, zu hören ist Schnarchen, dazu steht dort "zZzZzZz" (`InuitSleep`).
## 23. KI-PLAN5: Oberfläche und Optionen

- **Pausemenü:** Die Figur nimmt das Rückengerät samt HP-Kugel ab, die Kamera fährt in dessen Display, dann erscheinen die Optionen in 2D. In der Luft, am Seil, beim Angeln und in Zwischensequenzen erscheinen sie sofort (`UI/Fernlicht.PauseDevice.cs`).
- **Farben:** Pausemenü und Debug-Menü sind gelb, Rahmen und Reglergriffe cyan (`UI/Fernlicht.MenuTheme.cs`). Das Debug-Menü lässt sich weiter ausblenden als bisher.
- **Steuerung:** Sprint Toggle und Crouch Toggle (`Input/Fernlicht.Toggles.cs`).
- **Grafik:** Auflösung, einfache Grafik, Vollbild, Synchronisierung und FPS-Limit (`UI/Fernlicht.ScreenOptions.cs`, `Rendering/Fernlicht.Quality.cs`). Auf Mobilgeräten ohne Vollbild und Synchronisierung.
- **Danger Glow:** aus, bis es das Rucksack-Upgrade gibt. Zum Testen `dangerGlow`.
- **Nacht:** Helligkeit über `nightLight`.
- **Vtistics:** eigene Digitalschrift, Flackern wie eine Projektion, eigene Klänge beim Öffnen und Schließen (`UI/Fernlicht.DigitalFont.cs`, `UI/Fernlicht.Projection.cs`).
## 24. KI-PLAN vom 27.12.2026 (Commit `8b0bc38`)

- **Spielstand:** Der ganze Zustand samt Seed wird am Terminal gespeichert, der Kompass bleibt nach dem Laden gleich (`Core/Fernlicht.Session.cs`). Debug-Werte liegen getrennt davon.
- **Wiederkehr der Tiere:** allgemeine Zeit auf der Seite Wildlife, je Tier eine eigene auf der Seite Animals (`Creatures/Fernlicht.Respawn.cs`).
- **Aufheben:** durch Berühren, der Gegenstand fliegt an seinen Platz am Rucksack (`Player/Fernlicht.Stow.cs`).
- **Fäuste oder Handschuh:** Mausrad, Tasten 1 und 2, am Controller das Steuerkreuz (`Player/Fernlicht.WeaponSwitch.cs`).
- **Affen:** schwingende Lianen (`Creatures/Fernlicht.Vines.cs`), sie schlafen kopfüber im Baum.
- **Bäume:** Stämme haben Hindernisse (`World/Fernlicht.TreeHulls.cs`).
- **Bildrand:** je Biom ein gezeichneter Rand (`Resources/BiomeLens.shader`).
- **Tastenhinweise:** je Kategorie abschaltbar auf der Seite Texts (`UI/Fernlicht.PromptRules.cs`).
- **Respawnkanister:** schickt Lichtfunken in den Himmel, dort breiten sich Kreise aus (`Rendering/Fernlicht.StarSky.cs`).
- **Eisbanane:** kommt vom Königstintenfisch (Übergabe in Abschnitt 25), hängt unten am Rucksack. Der befreundete Gorilla frisst sie und bekommt zwei Eisarme. Nur so besiegt er den Jeti (`Creatures/Fernlicht.IceBanana.cs`).
- **Antenne:** fällt vom Jeti und ersetzt die kaputte. Nach 2 bis 7 Minuten holt der Erddrache die Figur (`Player/Fernlicht.Antenna.cs`, `Creatures/Fernlicht.Dragon.cs`).
- **Ritter-Universum:** eigene Gegend weit außerhalb der Insel (`RealmX`) mit Holzburg, Echsen, Büffeln, Füchsen, Fuchskönig und Pfauenkönigin (`World/Fernlicht.KnightRealm.cs`, `Creatures/Fernlicht.Knights.cs`, `Fernlicht.KnightRendering.cs`). Der wartende Drache trägt die Figur nach einem Sprung auf seinen Rücken zurück.
- **Elfen:** vier Elfen tragen mit dem Winteranzug zwei Kamine mit Feuerelefanten neben der Figur (`Creatures/Fernlicht.Elves.cs`).

## 25. KI-PLAN vom 27.12.2026 (Commit `da5aa53`)

- **Übergabe der Eisbanane:** Der besiegte Königstintenfisch kniet nieder, legt das Zepter ab und hält die Banane mit zwei Armen hin. Bei Annäherung bekommt die Figur sie von selbst, danach bohrt er sich ein. Erst dann läuft seine Zeit bis zur Wiederkehr (`Creatures/Fernlicht.BananaGift.cs`). Kniet er beim Speichern, kniet er auch nach dem Laden.
- **Drop-Wahrscheinlichkeit:** Seite Respawn Item mit getrennten Werten für Tag und Nacht, Seite Animals mit eigenen Werten je Tier. -1 heißt allgemeiner Wert, 0 heißt nie. Fische lassen nur mit einem eigenen Wert etwas fallen (`StarChance` in `Player/Fernlicht.RespawnStar.cs`).
- **Hinweis nach dem Intro:** Text `intro.notice`, Dauer und Schriftgröße auf der Seite Menus (`UI/Fernlicht.Intro.cs`).
- **Quit Game:** Rucksack anziehen, hinlegen, einschlafen, abblenden, Ende (`UI/Fernlicht.Farewell.cs`). Dafür gibt es ein fünftes Gesicht mit geschlossenen Augen (`face04`, `face14`).
- **Kombinieren:** Seil und Stachel verschmelzen groß vor der Kamera zu einem Atom, daraus springt der Greifhaken (`Player/Fernlicht.Fusion.cs`).
- **Roboterarm:** Die Hand leuchtet gelb, solange sie den Daumen zeigt.

## 26. KI-PLAN vom 27.12.2026 (Commit `0cabaaa`)

Neu gegenüber Abschnitt 25, alles andere aus dem Plan war schon umgesetzt:

- **Handschuh an der Hose:** Wer ihn besitzt, aber nicht trägt, hat ihn rechts seitlich an der Hose hängen (`DrawHangingGlove` in `Player/Fernlicht.SnowGlove.cs`, Regler auf der Seite Gear).
- **Antenne:** Im Ritter-Universum sendet sie nichts: kein Funkton, kein Himmelslicht, keine LED, keine Wellen (`AntennaSends`).
- **Vtistics:** Auch der Jump Boost steht in der digitalen Schrift. Jede weitere Fertigkeit nimmt `DrawSkillRows` und bekommt sie damit von selbst.
- **Eidechsen:** kurze Spurts, völlige Starre und schnelle Richtungswechsel, im Dschungel und bei den Rittern (`Creatures/Fernlicht.LizardDarts.cs`, Regler auf der Seite Wildlife). Bei der Verfolgung bleibt das Durchschnittstempo gleich.
- **Elfen:** fliegen mit Feenflügeln, je zwei halten einen Kamin, ein Paar links und eines rechts hinter der Figur (`Creatures/Fernlicht.Elves.cs`, Regler auf der Seite Elves).
- **Freude im Vorbeilaufen:** Jedes befreundete Dschungeltier freut sich jedes Mal, wenn die Figur in seinen Radius kommt. Papageien drehen eine Runde um sie (`Creatures/Fernlicht.PassingJoy.cs`, Regler "Passing by" auf der Seite Jungle).
## 27. KI-PLAN2 vom 27.12.2026 (Commit `0cabaaa`): Holzburg und Drachenkampf

Der Code liegt in `Scripts/Story`, die Modelle baut `Blender/build_story_models.py`.

- **Regeln in der Burg:** Sprungstiefel sind gesperrt, der Schneeball-Handschuh wandert an die Hose (`CastleFight`, Seite Castle Fight).
- **Gegenangriff:** Wer angegriffen wird, wehrt sich genau einmal. Echse: Salto mit gekreuzten Schwertern und Doppelhieb. Büffel: Doppelschuss mit Rückstoß. Fuchs: Rückhandschelle. Büffel sind größer und breiter.
- **König und Königin:** Pfauenfedern fesseln, der Stab wirft die Figur hoch, am höchsten Punkt greift der Drache zu (`RoyalWrath`).
- **Drachenflug:** fünf andersfarbige Drachen mit eigenen Effekten, bunte Wolken, dann der Eisdrache mit dem Inuit im Sattel (`SkyDuel`, `DrakeStyles`, Seite Dragon Duel).
- **Wasserplanet:** Aufschlag, beide Drachen versinken und ertrinken, die Figur schwimmt (`WaterPlanet`, `Swimming`, Seite Water Planet).
## 28. KI-PLAN3 vom 27.12.2026 (Commit `0cabaaa`): Wasserplanet und Piratenschiffe

- **Schwimmen:** Die Federn der Sprungstiefel drehen sich als Antrieb. Gas, Ruder, Ausgleiten und Abdrift wie bei einem Boot, Springen steigt, Ducken sinkt (`Swimming`).
- **Rinnen:** Abzweigungen zwischen Korallen, Aalen und leuchtenden Fischschwärmen. Bildschirme zeigen mit Pfeilen den Weg, ein Kreuz warnt vor der Sackgasse (`Reef`).
- **Kugelfisch:** öffnet das Maul und saugt die Figur ein. Innen liegt dasselbe Gewässer. Nach dem dritten Fisch wird das Bild schwarz (`PufferFish`).
- **Piratenschiff:** Erwachen mit Blinzeln und schwankender Kamera, sechs Koalas mit Säbelarmen und Holzbeinen, Kapitän aus Bambus mit Kanonenhand (`PirateShip`, `KoalaCrew`, Seite Pirate Ship). Jeder Treffer stößt zurück, über die Reling oder nach drei Treffern gehen sie über Bord.
- **UFO:** drei Gorillas mit Piratenhut und Harpune. Ist die Mannschaft weg, brennt das Schiff. Ein Sprung über die rechte Reling trägt zum UFO, dort fällt das Netz, danach Zeitsprung und Blitz (`GorillaUfo`).
## 29. KI-PLAN4 vom 27.12.2026 (Commit `0cabaaa`): Gorillaplanet und Rückkehr

- **Gorillaplanet:** schwebende Insel mit Maya-Tempel, das UFO landet davor in seiner Grube (`ApePlanet`, `ApePlanetRendering`, Seite Gorilla Planet).
- **X-Pfahl:** Magnetfesseln an Händen und Füßen, der Pfahl dreht sich mit der Figur. Sechs Gorillas trommeln und legen die Harpunen an, dann hält der König mit der Bananenkrone alle auf.
- **Ausstellungsraum:** Der König geht voran und wartet, wenn die Figur zurückbleibt. Am Ende der Halle hängt das Gemälde im Rahmen aus goldenen Bananen: Die Figur schleudert mit der Angel den Felsen vom Gorilla. Haut und Haare darin haben die Farben der eigenen Figur.
- **Verbeugung:** Alle zeigen auf die Figur und verbeugen sich, der König übergibt den Zugang zum UFO.
- **Rückflug:** Ein Sprung in die offene Kuppel startet das UFO, es landet vor der Holzburg und bleibt dort stehen (`Homeward`). Ein zweiter Sprung hinein bringt die Figur nach Hause.

## 30. KI-PLAN vom 27.12.2026 (Commit `37bb8b6`): Gesichter, Angeln von Hand, Eiszelle

- **Angel:** Handgegenstand wie Fäuste und Handschuh (Mausrad, Tasten 1 und 2). Die Angriffstaste wirft aus, ein Fisch in Reichweite beißt an, am Riesenfelsen schleudert derselbe Wurf den Felsen. Es gibt absichtlich keinen Hinweis (`Player/Fernlicht.Fishing.cs`).
- **Tiere:** Augen leuchten nur nachts rot. Schneebälle schaden Wintertieren nicht (`snowballWinter`). Fuchs und Eidechsen holen eine weglaufende Figur nach einem Angriff ein (`Creatures/Fernlicht.Pursuit.cs`).
- **Gesichter:** Augenhöhlen, Lider, Brauen, Lippen, Nüstern und Wangen für Tiere und Figur (`Blender/face_sculpt.py`, `Blender/player_faces.py`).
- **Gorilla:** Kraftmoment nach der Eisbanane mit Sprung, Brüllen, Trommeln, herausschießenden Eisarmen und Muskelpose (`Creatures/Fernlicht.ApePower.cs`).
- **Winterbiom:** Elfen sind so klein wie Feen, die Kamine behalten ihre Größe. Der Funkmast des Inuit ist 9 m höher, seine Waffe liegt in der Hand.
- **Antenne:** schweigt ab dem Moment, in dem der Drache zugreift.
- **Kugelfische:** Kamerafahrt durch Maul und Schlund ins nächste Becken, ohne Schwarzbild. Nur der dritte Kugelfisch endet weiter mit der Bewusstlosigkeit.
- **Gemälde:** Die Figur darauf wird im Spiel gemalt und trägt die Kleidung vom Wurf (`Story/Fernlicht.Portrait.cs`, `portraitOutfit` im Spielstand).
- **Akt der Diamantsuche:** Nach dem Rückflug mit dem UFO hängt der Inuit kopfüber in einer holografischen Eiszelle in der Holzburg. Ein Büffel heizt sie mit einem Feuerbaum auf, der König zeigt darauf, die Königin auf ein Banner "Inuitkopf = Diamant" (`Story/Fernlicht.InuitCell.cs`, Seite Diamond Quest). Hier endet die Geschichte vorerst.
- **Debug:** Knöpfe für jeden Questgegenstand samt Fisch, Reise zu Eule, Riesenschnecke, Königstintenfisch und Jeti.

## 31. KI-PLAN vom 27.12.2026 (Commit `bc7a83c`): Neues Spiel, Erfinder, Bosse, Gorillaplanet

- **Neues Spiel:** löscht den Spielstand sofort, Einstellungen bleiben.
- **Erfinder-Affe:** der Affe mit dem Seil ist dicker, schwarz und trägt ein Gehirn im Glas auf dem Kopf (`Creatures/Fernlicht.Inventor.cs`).
- **Biom-Bosse:** Seite Animals, je Boss "nur nachts", "nur tagsüber" oder "immer" (`hours`).
- **Kamin:** Die Feuerelefanten richten einen kleinen Feuerstrahl aus dem Rüssel auf die Figur.
- **Jeti:** erscheint in ausgelosten Abständen (`yetiEveryMin`, `yetiEveryMax`) in der Nähe. Eine liegende Antenne verschwindet, sobald er eine neue verliert (`Creatures/Fernlicht.YetiVisits.cs`).
- **Gorilla:** Sprünge auf Tiere treffen immer und verursachen Flächenschaden (`apeSlamRadius`, `apeSlamPower`).
- **Ritter-Universum:** immer Tag. **Gorillaplanet:** Dschungel mit Bananenbäumen, grünen Tieren und Gorillaweibchen mit pinkem Fell (`Story/Fernlicht.ApeJungle.cs`), die schwebende Fläche am Tempeleingang ist weg.

## 32. KI-PLAN2 vom 27.12.2026 (Commit `bc7a83c`): Drachensprung, Burgbewohner, Zelle

- **Drache:** verneigt sich in der Nähe, ein Sprung setzt die Figur auf seinen Rücken. **UFO:** Die Kuppel öffnet sich nur mit Schlüssel und in der Nähe.
- **Burg:** Elster mit Kapuze und Dolchen neben dem König, Rabe mit Monokel und Kittel am Apothekerstand, daneben der Reaktor-Kanister, der im Umkreis sehr schnell heilt (`Creatures/Fernlicht.Apothecary.cs`).
- **Ritter:** Nahkämpfer schießen nach einem Treffer sofort auf die Figur zu. Büffel haben Holster, der Büffel mit dem Feuerbaum hält keine Revolver.
- **Zelle:** hat Kollision und wackelt bei Schlägen. Der Inuit leidet sichtbar und hörbar. Wer Zelle, König oder Königin schlägt, fliegt waagerecht vor das Tor (`Story/Fernlicht.RoyalShove.cs`).

## 33. KI-PLAN3 vom 27.12.2026 (Commit `bc7a83c`): Troll, Schild, Magnet, Diamant

- **Troll:** steht vor der Burg am Lagerfeuer. Sein Ansturm endet am Baum, dann ist er für diesen Besuch ausgeknockt und verliert den Schild (`Creatures/Fernlicht.Troll.cs`).
- **Schildkrötenschild:** hängt am Arm und wird mit der Zoom-Taste ausgerichtet (`Player/Fernlicht.TurtleShield.cs`).
- **Magnet:** Prallt der Stoß des Königs am Schild ab, trifft er die Elster und ihr Magnet haftet am Schild. Danach wirft der König die Figur ins UFO, es stürzt über dem Wrack ab und steckt im Iglu (`Story/Fernlicht.MagpieMagnet.cs`).
- **Diamant:** Der Erfinder baut den Magneten um und zeigt die Teile auf seinem Monitor. Flocke, Schraube und Muschel zieht der Schild in ihren Biomen an, der Schnabel kommt von der Nachteule. Danach braut er den Diamanten, der groß vor der Kamera erscheint (`Story/Fernlicht.DiamondCraft.cs`). Hier endet die Geschichte vorerst.

## 34. KI-PLAN4 vom 27.12.2026 (Commit `bc7a83c`): Klangwelt der Reise

- **Musik:** königlich in der Burg, episch im Wurf und Drachenflug, Piratenmusik auf dem Schiff. **Drachen:** mysteriöse Laute und lautes Atmen bei der Abholung, kolossale Rufe im Flug (`Audio/Fernlicht.TaleSound.cs`).
- **Wasserplanet:** Unter Wasser klingt alles gedämpft. Die Federn der Sprungstiefel drehen sich als Bootsrotoren.
- **Drachenflug:** Kamera wackelt und schwenkt stärker, der Inuit winkt vom Eisdrachen.
- **Schiffe:** Kanoniere beider Seiten beschießen sich, dazu Schwertgeräusche und Papageien (`Story/Fernlicht.Gunners.cs`).
- **Tempel:** Mit dem UFO-Schlüssel verbeugen sich alle Gorillas, sobald die Figur den Eingang betritt.
