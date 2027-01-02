---
tags:
  - dokumentation
  - go-home
beschreibung: Integration, Modellpipeline, Builds
---

# Entwicklung · Unity-Integration und Planstand

[[CLAUDE|Kontext]] · [[BESTAND|Quellstand]] · [[BUGFIXES|Prüfkatalog]]

## Integration des Nachtrags 08–09

Das Paket ergänzt den Stand mit 01–03 und 04–07. Die folgenden Pfade beginnen unter `Unity/Assets`. Die beiden Dateien namens `Fernlicht.SpaceFlight.cs` gehören in unterschiedliche Ordner.

| Bereich | Einstieg und Aufgabe |
|---|---|
| Grafikmenü | `Scripts/UI/Fernlicht.ScreenOptions.cs` zeichnet die Unterseite. `Fernlicht.Overlay.cs` unterscheidet den Menüfokus. `Fernlicht.Texts.cs` enthält Namen und Hinweise. |
| Einstellungen | `Scripts/Rendering/Fernlicht.Quality.cs` lädt die Schalter über `LoadQuality`. `SaveEffects` speichert alle Werte und ruft `ApplyEffects` auf. Die Reihenfolge von `effectNames` und den Indexkonstanten muss übereinstimmen. |
| Oberflächen | `Resources/Island.shader` verwendet die Sonnenhöhenkarte für Schatten, lokale Abschattung und Nebellicht. `_FernSurface` enthält in der Reihenfolge x, y, z, w die Schalter für Struktur, AO, Schattenfilter und Durchlicht. Haut verwendet die Farbkennung 41, Pflanzen die Materialart 3. |
| Kamera | `Rendering/Fernlicht.Scene.cs` aktualisiert die Drehbewegung nach dem Zeichnen der Welt. `Resources/BiomeLens.shader` verarbeitet `_FernTurn` und `_FernGrade`. Der Kameraeffekt arbeitet ohne Bewegungsvektoren einzelner Objekte. |
| Spiegel | `Rendering/Fernlicht.CityPhotos.cs` berechnet die Stadtspiegel mit den Werten aus City Photos. Die Fotoaufnahme bleibt separat. |
| Party | `Story/Fernlicht.Club.cs` trennt die Spielzeit von `visitAge`. `Audio/Fernlicht.ClubMusic.cs` berechnet `ClubMix`. `Audio/Fernlicht.TaleSound.cs` blendet die Stadtmusik mit dem Gegenwert aus. |
| Selbstopfer | `Story/Fernlicht.SpaceFlight.cs` steuert Feuerpause, Haltung und Bildausschnitt. `Rendering/Fernlicht.SpaceFlight.cs` richtet Geschoss und Einschlag auf `ShieldPoint`. Ohne Mutterschiff feuert der letzte Jäger. |
| Landung | `Rendering/Fernlicht.CapsuleBot.cs` zeichnet Arm und Kopf unabhängig von der Trümmerdauer. `Rendering/Fernlicht.Camera.cs` folgt ihrer Mitte. `Scripts/Fernlicht.cs` wartet mit der Steuerungsübergabe bis nach beiden Landungen. |

### Modelle und Formensprache

Die Generatoren liegen unter `Blender/` im Projektstamm. `build_thrust.py` erzeugt `FluxDrive.bytes` mit `fluxCollar` und `fluxStream`. `build_sky.py` erzeugt `SkyModels.bytes` mit `skyTurbine` und `skyFragment`. Beide Ressourcen sind im Paket enthalten. Bei Änderungen die vorhandenen Unity-Metadateien beibehalten.

Die Silhouette bleibt aus der Spielkamera lesbar. Ein gerollter Düsenrand, kräftige Rippen und getrennte Schubringe kennzeichnen den Antrieb. Triebwerk und Rumpfstück behalten sichtbare Facetten. Für Schadensfeuer und Wiedereintritt bleibt die eigene Flammendarstellung bestehen. Nach einem Neuaufbau die Übergänge aus [[BUGFIXES]] kontrollieren.

## Bisheriger Quellstand

| Aufgabe | Neue Datei unter `Unity/Assets/Scripts` |
|---|---|
| Rundgang, Handposen, Bauplatz und Wegsuche | `Creatures/Fernlicht.FieldResearch.cs` |
| Blitz, Frösteln und Rettungsversuch | `Story/Fernlicht.Tempest.cs` |
| Begehbarer Zugang, Fahrt, Sprühstrahl und Rückweg | `World/Fernlicht.LavaCourse.cs` |
| Wölbung, Auswurf, Funkruf, Station und Libelle | `Story/Fernlicht.RadioRecovery.cs` |
| Audienz, Magie, Reise, Aufprall und beide Insassen | `Story/Fernlicht.CrownFlight.cs` |
| Modelle, Kameras, Effekte und Ton | `Rendering/Fernlicht.Voyage.cs`, `Rendering/Fernlicht.ChapterEffects.cs` |
| Ablauf, Rücksetzen und ältere Speicherstände | `Core/Fernlicht.Continuation.cs` |
| Regler und Sprünge | `Debug/Fernlicht.ContinuationTuning.cs`, `Debug/Fernlicht.ChapterJumps.cs` |
| Volltextsuche im Debug-Menü | `Debug/Fernlicht.ToolSearch.cs` |
| Schadensanteile des Schilds | `Player/Fernlicht.ShieldBlock.cs` |
| Wasserbogen der Schildkröte | `World/Fernlicht.TurtleShower.cs` |
| Welt aus der Höhe im Drachenflug | `Rendering/Fernlicht.HighView.cs` |
| Freiraum am Wrack, Beben, Fäuste, Flugverhalten der Libelle | `Creatures/Fernlicht.Approach.cs` |
| Abpraller und Taumeln der Zelle | `Story/Fernlicht.CellTumble.cs` |
| Insassen der Zelle: Fliehkraft, Hülle, Haltung | `Story/Fernlicht.CellPhysics.cs` |
| Belebtes Universum, elf Zusammenstöße, Druckwelle | `Story/Fernlicht.LivingSpace.cs` |
| Schrottplatz, Fahrzeuge, Grenze und reiche Hälfte | `World/Fernlicht.CarPlanet.cs` |
| Kapselroboter: Darstellung und Bruchlandung | `Rendering/Fernlicht.CapsuleBot.cs` |
| Kapselroboter: Zahnrad, Schlag, Blick, Bildschirmtext, neue Kleidung | `Rendering/Fernlicht.CapsuleService.cs` |
| Kapselroboter: Start aus dem Figureneditor | `Story/Fernlicht.CapsuleLaunch.cs` |
| 135 Regler zum Plan, 64 zu Kapselroboter und Kleidung | `Debug/Fernlicht.PlanTuning.cs` |

## 1. Zuständigkeiten und Ablauf

Das Projekt liegt in `Unity/`. Eine Instanz von `Fernlicht` steuert die Szene `Lumen`. Alle folgenden Dateien unter `Unity/Assets/Scripts` gehören zur selben partiellen Klasse. Kleine neue Abschnitte nach Aufgabe trennen. Im Simulationsschritt Zustände wechseln, bei der Darstellung nur Posen und Modelle aus den Zuständen ableiten.

| Arbeit | Bestehender Einstieg | Integration |
|---|---|---|
| Entwickler und Terminal | `Creatures/Fernlicht.Inventor.cs`, `Story/Fernlicht.DiamondCraft.cs`, `World/Fernlicht.Terminal.cs` | Rundgang, Bauauftrag, fester Monitoranker und Lageprüfung neben dem Wrack |
| Troll | `Creatures/Fernlicht.Troll.cs`, `Player/Fernlicht.TurtleShield.cs` | Unveränderliche Endlage und Schildablage unabhängig vom Lager |
| Unwetter | `Story/Fernlicht.SkyDuel.cs`, `World/Fernlicht.Weather.cs`, `World/Fernlicht.Storm.cs` | Zwei Wetterschichten, gezielter Einschlag und abgestimmter Griff |
| Wüste | `World/Fernlicht.WorldGeneration.cs`, `World/Fernlicht.Climate.cs`, `Player/Fernlicht.Movement.cs` | Bahn im gedrehten Wüstenbiom, Schildfahrt, Kühlbedingung und Landefläche |
| Funkgerät und Libelle | `Player/Fernlicht.Antenna.cs`, `Creatures/Fernlicht.Dragon.cs`, `Audio/Fernlicht.TaleSound.cs` | Zweite Funkquelle, gemeinsamer Flugweg, fahrzeugspezifische Darstellung und Geräusche |
| Audienz | `Creatures/Fernlicht.Knights.cs`, `Story/Fernlicht.InuitCell.cs`, `Story/Fernlicht.RoyalWrath.cs` | Sitzanker, Handwechsel, Diadem, magischer Transport |
| Flug und Ankunft | `Story/Fernlicht.Story.cs`, `World/Fernlicht.KnightRealm.cs`, `Player/Fernlicht.Expression.cs` | Zellenraum, zwei Insassen, eigener Ort für den Autoplaneten und stabiles Schlussbild |

### Reihenfolge im Simulationsschritt

`Fernlicht.cs` ruft unter anderem `TickDragon`, `TickStory`, `TickShield` und `Travel` auf. Danach folgen `RealmLife` oder `Climate` und die Tierlogik der Heimwelt. Drei Regeln verhindern Doppelbewegung oder ausgelassene Übergänge.

1. Pro Schritt führt genau ein System die Spielerposition. Beim Aufsitzen oder Aufnehmen vorherige Eingabeflanken verwerfen. Nach der Landung Geschwindigkeiten, Bodenzustand und Blick sauber übergeben. Eine aktive Rutsche sperrt die normale Bewegung und den Greifhaken. Die Klimarechnung bleibt aktiv.
2. `TickContinuation` übernimmt im festen Simulationsschritt die Fahrt, den Auswurf oder die Audienz samt Flug. Die alten Story-Nummern bleiben erhalten. Die unabhängigen Zustände `returnStage` und `courtScene` lassen Erkundung und Weg zum Thron frei.
3. `PlaceAt` erkennt ab z = 6000 den eigenen Bereich `PlaceMotors`. Ab `SpaceScene` übernimmt `DrawDeepSpace` die Umgebung. Die Körper der Insassen bewegen sich in lokalen Koordinaten der Zelle.

**Start.** Der Knopf im Figureneditor ruft `LaunchCapsule()`. `TickCapsule` läuft aus `Update`, weil die Simulation im Editor steht, und endet in `BeginFromCharacterEditor()`. Die Zeitmarken nach dem Ruf hängen von `botSaluteTime` ab. `SmashButton()` startet den Schlag mit der Handfläche, er trifft nach `botPunchHit` Sekunden (0 = im selben Bild), Klang und Wackeln beginnen in `LandPunch()`. `PunchReach()` liefert den Weg der Faust. Höhen am Rumpf hängen von `BotStretch` und `BotRise` ab, neue Armhaltungen darum relativ zu `BotRise` angeben. Den Weg der Hand am Zahnrad bestimmt `PoseService`, das Zahnrad folgt jeder Änderung von `turnAngle`. Beim Zeichnen der Figur tauscht `dress` jedes Modell gegen die Fassung mit `n_` davor, Material und Verhalten bleiben gleich. Prüfungen dürfen diese Methode weiterhin direkt aufrufen. `ArmPose()` ist die gemeinsame Ruhelage für Speicherarm und abgerissenen Arm.

## 2. Fortschritt und flüchtige Zustände

Die Zustandsverwaltung hält den bestehenden Rezeptstand und die spätere Verwendung des Steins getrennt. Die Tabelle enthält neue Felder sowie bestehende Laufzeitwerte, die zusätzlich gespeichert werden sollen.

| Daten | Schreiben | Wiederherstellen |
|---|---|---|
| `workshopStage` | Ungebaut → Auftrag angenommen → fertig | Bei angenommenem Auftrag den Bau am linken Platz erneut aufnehmen. Bei fertigem Terminal direkt aufstellen. Rundgang aus `JunglePeace` ableiten. |
| `trollFixed`, `trollRestAt`, `trollRestDir` | Genau einmal beim Übergang in `TrollOut`, nach dem Rückschritt | Vor der Standardplatzierung anwenden. Nullposition ist kein Erkennungsmerkmal. Keinen weiteren Bodenabgleich auf die gespeicherten Werte rechnen. |
| `shieldDropped`, `shieldDrop` | Beim Fallenlassen und Aufheben zusammen mit `shieldOwned` | Ein besessener Schild hat Vorrang. Einen liegenden Schild ohne erneuten Flug an seiner letzten Stelle zeigen. |
| `mastBroken`, `greenDragonLost` | Einschlag und anschließend Wassereintritt getrennt markieren | Den alten Ruf und erneute Jeti-Antennen sperren. Das Gemälde vom früheren Wurf bleibt historisch korrekt. |
| `returnStage` | Noch gesperrt → Suche → Funkgerät erhalten und Ruf aktiv → Burg erreicht → Stein übergeben → Zellenflug → gelandet | Je Stufe eindeutigen Besitzer des Funkgeräts und Diamanten sowie die erlaubten Trigger ableiten. Keine parallelen Abholungen. |
| `returnWait` | Restzeit der neuen Funkquelle | Einmal gewählte Wartezeit fortsetzen. Bei null und blockierter Abholung bereit bleiben. |

Die Phasen vor der Übergabe des Funkgeräts, einzelne Kamerafahrten, Wetterpartikel, Sitzmatrizen und Animationszeiten sind flüchtig. Bei einem Abbruch das letzte sichere Ziel herstellen. Ein laufender Libellenanflug vor dem Griff darf aus einem noch aktiven Ruf wieder beginnen. Ab Ankunft darf derselbe Ruf nie erneut starten. Für den Diamanten gilt nach der vollendeten Präsentation und vor der Übergabe genau ein Besitz. Das bloße Erreichen von `CraftDone` während der Explosion ist für den Fund noch zu früh.

### Speichern und Laden

- `SessionData`, `StoreMoment` und `RestoreMoment` in `Core/Fernlicht.Session.cs` gemeinsam ergänzen. Schemafeld für die Erkennung alter Daten verwenden. Bestehende Schlüssel und Feldbedeutungen bewahren. Das Geländelayout muss vor der Platzierung bereit sein, der Inventor-Index auf einen gültigen Affen zeigen.
- Nur der bestehende Sprungknopf rechts schreibt die Partie über `SaveSession`. Ein Spieler kann nach dem Diamanten am Wrack speichern. Am Thron oder nach der Landung entsteht kein automatischer Speicherpunkt. Ein früherer Spielstand behält seinen damaligen Fortschritt. Technische Tests dürfen auch im Speicher Momentaufnahmen der späteren Stufen prüfen.
- Bei alten Daten mit laufender Teilequest oder fertigem Diamanten die Werkstatt als fertig behandeln. `MagnetPlain` allein löst zunächst den Bau in Reichweite aus. Bei `CraftDone` ohne Rückkehrdaten die Suche freigeben. `inuitJailed`, ein fortgeschrittenes Rezept oder der Questmagnet belegen den zurückliegenden Absturz. `realmVisited` allein genügt dafür nicht.
- Ein alter Stand mit Schildbesitz belegt den besiegten Troll, enthält aber keine Sturzkoordinaten. Einmal den bisherigen Ruheplatz als Ersatz verwenden und fixieren. Keine angebliche historische Position rekonstruieren. Bei neuen Daten zählt ausschließlich die tatsächliche Endlage.
- `ResetStory`, `ResetSkyDuel`, `ResetTroll`, `PopulateRealm` und ein erneuter Weltaufbau dürfen erreichte Meilensteine nicht löschen. Bei `LoadSession` Standardwerte initialisieren, dann den gewählten Stand vollständig wiederherstellen. Eine neue Partie startet ohne die neuen Fortschritte. Bei Wiederbelebung innerhalb derselben Partie den Zustand erhalten.

## 3. Debug-Menü P für alle Änderungen

[[Debugmenu|Debugmenu.md]] beschreibt jede Seite, jeden Regler, jede Schaltfläche und jeden Text. Neue Einträge dort ergänzen.

**Suche.** `ToolSearch.cs` ersetzt die Seite durch Treffer, sobald `toolSearch` Text enthält. `FindTools()` baut die Liste nur bei geändertem Begriff neu auf. Regler kommen aus `Tools()`, Texte aus der Textliste. Schaltflächen findet die Suche, indem sie `DrawToolHead` im Filtermodus aufruft. Dort dürfen Schaltflächen deshalb nur über `ToolNote`, `DrawGrid` und `GridButton` entstehen. Zeilen außerhalb des sichtbaren Bereichs werden nicht gezeichnet, bleiben aber für das Steuerkreuz angemeldet.

Das Menü enthält 503 Werte zu den vier Kapiteln und 135 zum Plan zusätzlich zu den bisherigen Werkzeugen. Jede Einstellung erhält einen `Cfg`-Eintrag. `Tools()` führt diese mit den bestehenden Seiten zusammen. Die Liste links gliedert die Seiten in auf- und zuklappbare Überpunkte (`ToolChapters` in `Debug/Fernlicht.DebugChapters.cs`). Die Schultertasten wechseln einzelne Seiten, Y springt zwischen Seite und Liste. Die Seiten enthalten unter anderem folgende Einträge.

- **Story shortcuts** bietet 17 Sprünge und zeigt den laufenden Fortschritt. Die Sprünge ersetzen den Testzustand und speichern das Spiel nicht.
- **Inventor** enthält die Abstände am Wrack und den Trollsturz. **Gestures** regelt die vier Aktionen. **Duel Storm** und **Air details** ergänzen die regulären Flugeinstellungen.
- **Turtle Spray** enthält auch den Hitzefaktor. **Lava Slide**, **Radio Station** und **Dragonfly** betreffen den Weg zur Burg. Die Bahn wird während der Fahrt festgehalten.
- **Royal Audience**, **Cell Flight**, **Panic**, **Flight details** und **Car Planet** betreffen das Finale. Die Insassenplätze werden beim Öffnen der Zelle übernommen.
- **Wreck and Flight**, **Turtle Shield**, **Net and Cross**, **Royal Portrait**, **UFO and Igloo**, **Workshop Air**, **Jewel on Pack**, **Cell Tumble**, **Panic Faces**, **Scrapyard**, **Living Cars** und **Rich and Poor** enthalten die 135 Regler zu KI-PLAN.md. Sie stehen in `PlanTuning.cs`: je Wert ein Feld in `Tuning` und eine Zeile in `PlanTools()`.
- **Traveler Outfit**, **Robot Stage**, **Robot Gaze**, **Robot Text**, **Robot Dial**, **Robot Punch**, **Robot Launch** und **Robot Crash** enthalten zusammen 62 Werte zu Kleidung und Kapselroboter.
- **Cell Sound** und je einige Werte in **UFO and Igloo** und **Net and Cross** enthalten die 13 neuen Regler zum damaligen KI-PLAN.md.
- **Footwork** und drei Werte in **Robot Punch** enthalten die 11 neuen Regler zu KI-PLAN2.md.
- **Crane Rescue**, **Tow Hook**, **Head Landing** und zwei Werte in **Living Cars** enthalten die 35 neuen Regler zu KI-PLAN3.md.
- Die Seiten **XYZ**, **poses**, **Cam**, **SFX**, **FX** und **Story hints** regeln Details. Die englischen Hinweise sind unter **Texts** verfügbar. Sicherheitsschranken begrenzen die tatsächlich nutzbaren Maße etwa für Zellengröße, Rutschenlänge und Abstände. Lokale Modellkorrekturen verändern keine Fortschrittsbedingungen.

Zusätzlich die folgenden Werte je betroffenem Objekt oder Effekt einzeln zugänglich machen. Bezugspunkt und Einheit im englischen Menü nennen. Neue Regler sollen bei Normalstellung das beschriebene Spiel ergeben.

| Gemeinsam geltender Umfang | Bedienelemente und Startbereich |
|---|---|
| Orte und Requisiten | Lokale Versätze X/Y/Z je Anker, Drehung je Achse, Maßstab, sichtbarer Abstand und freie Kollisionszone. Start bei entworfener Pose, Feinversatz ±5 m, große Wüstenanker ±40 m, Winkel ±180°, Größe 0,25–4×. |
| Animation | Einblendzeit, Ausblendzeit, Wiederholtakt, Bewegungsweite und Geschwindigkeit je Aktion. Start 0,2 s bzw. 1×, Übergänge 0–3 s und Faktoren 0,1–4×. |
| Kamera | Je Einstellung Abstand, Höhe, Blickziel, FOV, Übergang, Schwenk-, Roll- und Rüttelanteil. Start mit bestehender Kamera, 1–40 m, −5–20 m, 30–100°, 0–5 s, Anteile 0–100 %. |
| Effekte | Stärke, Farbton, Reichweite, Dauer und Partikelbudget je Effekt, z. B. Funken, Tropfen, Dampf, Rauch, Eis und Rotorstaub. 0–3×, 0–360°, 0–60 m, 0–12 s und 0–200 Teilchen je Ausstoß. |
| Ton | Lautstärke je Ereignis und Schleife, Abstand, Abklingzeit und Wiederholpause. 0–2×, 1–100 m, 0–5 s, 0–15 s. Eigene Stimmen für Spieler und Inuit, getrennte Regler für Donner, Bruch, Wasser, Lava, Funk, Rotor, Magie, Zellenschläge und Landung. |
| Texte | Englische Schlüssel für Wüstenziel, fehlenden Schild, sicheren Abholplatz, Rückflug und Schlussbild unter Texts. Einblendzeit pro Hinweis 0–15 s. Das Endbild bleibt auch ohne Text bestehen. |

**Verhalten der Regler.** Live-Vorschau, Zurücksetzen, Save, Discard, Cozy, Standard, Hard und eigenes Preset prüfen. Neue Einstellungen als getrennte Parameter behandeln. Zählwerte ganzzahlig, Minima höchstens so groß wie Maxima, Flugmarken streng aufsteigend. Bei Verschiebung von Geometrie die Kollision mitführen. Für einen belegten Sitz oder eine befahrene Bahn erst am sicheren Übergang neu platzieren und den Zeitpunkt im Menü angeben. Unmögliche Kombinationen auf den nächsten gültigen Wert begrenzen. Fortschrittsregeln wie die dauerhafte Bewusstlosigkeit erhalten keinen regulären Ablauf-Timer.

**Sprungziele für Tests.** Vor Frieden, Rundgang, Magnet am Wrack, Troll unmittelbar vor Aufprall, Duell vor Blitz, Rettungsgriff, Diamant verstaut, Einstieg mit und ohne Schild, Schaltzentrale, Funkruf, Libellenlandung, Thron, Abschuss, Flug und Endbild. Jede Aktion setzt ihre Voraussetzungen im laufenden Test, blendet aktive Zustände ein und schreibt keinen Spielstand. Gewählte Startwerte und tatsächliche Laufzeitwerte nebeneinander anzeigen.

## 4. Modelle, Darstellung und Prüfung

`Tools/build_voyage.py` erzeugt `VoyageModels.bytes` mit 81 Modellen und die synthetischen Klänge der Etappe (Schreie, Hupe, Motoren, Flattern, Überschall, Einschläge, Wrackfeuer, Kapselroboter) mit der Python-Standardbibliothek. Die fertigen Dateien liegen in `Unity/Assets/Resources`.

`Blender/build_shoes.py` (Aufruf `py -3` oder in Blender, legt dort die Szene `GoHome_Schuhe` an) erzeugt daraus `ShoeModels.bytes`: 8 neutrale Schuhfassungen `_t`, die das Spiel über `_PackTint` färbt. Nach Änderungen an den Schuhen erneut ausführen.

Wer im Spiel Punkte oder Farben eines Modells liest, muss es in `Repainted` eintragen. Sonst gibt der fertige Build die Daten frei, im Editor fällt das nicht auf.

`Blender/build_heroes.py` erzeugt `HeroModels.bytes` mit 215 Modellen: Spielfigur in beiden Anzügen, neu (`n_`) und zerrissen, fünf Gesichter je Geschlecht, je drei Stufen Narben (`scar`) und Schmutz (`grime`), Frisuren, Rückengerät, Kapselroboter, Speicherarm und Terminal. Die Formen stehen in `hero_forms.py`, `hero_player.py` und `hero_robot.py`. Zur Spraydose und zum Friseur gehören `armGripIndex` (Zeigefinger einzeln), `sprayCanCap`, `sprayCanHead` und die `barber*`-Werkzeuge; Modellnamen haben höchstens 16 Zeichen. `Tools/make_action_music.py` erzeugt `score7.wav` (Actionmusik im Figureneditor). `FernGear.ShowEditorAlone` (`Editor/FernEditorShow.cs`) rendert Sprühen, Friseur, Rasur, Teleskop, Deckel, Schlag und Hebel-Szene nach `FERN_OUT`. `cancelBase` und `cancelCap` (Abbruchknopf) entstehen ebenfalls in `hero_robot.py`; die Rumpfmaße für das Ausweichen der Arme stehen zusätzlich in `Rendering/Fernlicht.BotReach.cs` und müssen bei Änderungen an `hk`, `GATE` oder `DEEP` mitgehen. `FernGear.CheckFeedbackAlone` (`Editor/FernFeedback.cs`, ohne `-nographics`) prüft Arme, Knopf, Elfenklima, Laser und Hunger. Die Datei steht am Ende der Ladeliste und ersetzt gleichnamige Modelle älterer Dateien. Wer Figur, Roboter oder Terminal ändert, ändert sie dort, nicht in `build_player_gear.py`, `build_saga_models.py`, `build_structures.py` oder `build_voyage.py`. `Q` und `WR` in `hero_forms.py` steuern die Zahl der Dreiecke.

Der Inuit steht in `Blender/inuit_forms.py` (Formenbaukasten aus `hero_forms.py`) und wird von `build_structures.py` nach `StructureModels.bytes` gebaut (32 Modelle). Er ist ein Pinguin: Köpfe `head2`, `head2Sad`, `head2Hungry`, Unterschnabel `beak2` mit Drehpunkt `JAW` (im Spiel `BeakJoint`), Bauch `belly2` mit Ursprung bei y = −0,16 im Rumpf. Beide Drehpunkte müssen in `inuit_forms.py` und `Rendering/Fernlicht.PenguinWalk.cs` gleich sein.

`Blender/build_sting_gear.py` erzeugt `StingModels.bytes` (19 Modelle): Biene beim Treffer und auf der Flucht, Hinterleib ohne Stachel, fallender Stachel, `grappleHook` (Ursprung am Seilende), `grappleDone` mit den Teilen `fuseHook`, `fuseCoil`, `fuseKnot0` bis `7` im selben Koordinatensystem und das Seil am Rückengerät (`packSling`, `packRope`, `packHook`). Mitte und Halbachse von `grappleDone` und die Drehachse `SLING` stehen auch in `Player/Fernlicht.PackRope.cs` und müssen übereinstimmen.

`Blender/build_city_life.py` erzeugt `CityLifeModels.bytes` (33 Modelle): Auspuffflamme und Rauch, Reifenqualm, Bremsspur in vier Stufen, Krümel, Radio mit Regler und Zeiger, Straßenmobiliar `cityDetail0L` bis `2R` (links und rechts getrennt), Polizei- und Nachrichtenhubschrauber, Zeppelin, Fotos `photoShotA` bis `C`. Geladen hinter `ErrandModels`. Gezeichnet in `World/Fernlicht.CityLife.cs`, `HardBraking.cs`, `CityAir.cs` und `Audio/Fernlicht.CityRadio.cs`. Klänge: `CITY_SOUNDS` in `Tools/generate_sounds.py`. Türme reichen bis 67 m: Neue Flugrouten gegen `FernHolo.CityLife` prüfen.

`Blender/build_hub.py` erzeugt `HubModels.bytes` (64 Modelle): Hub, Straßen, Laternen, Schilder, Zaun und Schranke, Hofeinfassung, verbeulte Wagen und die Buchstaben `glyph…`. Geladen hinter `CityLifeModels`. Gezeichnet in `World/Fernlicht.CityHub.cs` und `CityAirport.cs`, Schrift in der Spielwelt setzt `World/Fernlicht.CityText.cs` (`SignText`). `build_highway.py` liefert die Stadt jetzt in Teilen: `cityCore` (Boden, Tor), `cityRowLA/LB/RA/RB`, `cityTrain`, `cityPalace`, `cityVerge`. Lage aller Orte: [[STADTPLAN]].

`Blender/build_city_fun.py` erzeugt `CityFunModels.bytes` (65 Modelle): Damen (`lady…`), Kinder (`kid…`), Tankwart, neue Orte, Fußball, Schleuse, Benzinbrunnen und sparsame Fernaugen (`carEye~`, `carLid~`, `erLuxLid~`). Geladen hinter `HubModels`. Der grüne Lack von `lady…` und `kid…` wird beim Start umgefärbt (`PaintCityCars`), Modellnamen tragen danach die Farbnummer: `ladyBelle#2`, fern `ladyBelle~#2`. `ShapeOf` liefert die Form ohne Nummer.

`Blender/build_sky.py` erzeugt `SkyModels.bytes` (Erde, Wolkenschale, acht Flugobjekte, Schweif). Gezeichnet wird in `Rendering/Fernlicht.Heaven.cs` mit `_Kind 4` aus `Island.shader`: ohne Nebel, Tiefenwerte hinter allem Gelände, Wolken und Schweife über die Vertex-Deckkraft, Alpha 200 leuchtet selbst. Die Himmelskuppel schreibt dafür keine Tiefe. Prüfung: `FernSky.Check`, Bilder nach `FERN_OUT`.

`Blender/build_spaceport.py` erzeugt `SpaceportModels.bytes`: Weltraumbahnhof, Jäger, Mutterschiff, Geschosse, Explosionen, Wolkendecke, die Schäden am Flugzeug und das heile Flugzeug `planeWhole`. Es kommt aus `world_sites.plane(whole=True)`, derselben Funktion wie das Wrack `plane`: Änderungen an Ursprung, Umriss oder Triebwerken gelten für beide, danach auch `SpaceportModels.bytes` neu bauen. Ab `PlaneBreaks` (0,14 s nach `FlightDoom`, im Feuerball) wird `plane` gezeichnet. `planeBurn1` passt nur auf dessen geknickten Flügel. Ablauf in `Story/Fernlicht.SpaceFlight.cs` (Marken, Kurs, Kamera, Kampf, Musik), Zeichnen in `Rendering/Fernlicht.SpaceFlight.cs`, Regler in `Debug/Fernlicht.SpaceFlightTuning.cs`. Alles hängt an `launchTime`; `FlightLands` wechselt im Weiß der Wolken vom Bahnhof in die Absturzwelt, `BotGone` übergibt an die Bruchlandung. Den schwarzen Himmel zeichnet `Island.shader` (`_Space`), das Weiß `BiomeLens.shader` (`_Veil`). Im Anflug liegt hinter dem Flugzeug eine Wolkenbank (`CloudBank`, `_CloudBank` und `_CloudNear` in `Island.shader`), die bei `BotGone` ganz weg ist. Musik und Klänge: `INTRO_MUSIC` und `INTRO_SOUNDS` in `Tools/generate_sounds.py`.

`Blender/build_vehicles.py` erzeugt auf dieselbe Weise `VehicleModels.bytes` mit 47 Modellen: die Bewohner des Autoplaneten, Autokran mit Gabel, Abschleppauto mit Winde und Haken, die verbogene Zelle mit loser Tür, das Schrottfeld ohne Kisten in der Gasse der Bergung und 11 Fernmodelle mit angehängtem `~`. Die Datei steht in der Ladeliste hinter `VoyageModels` und ersetzt dessen Fahrzeuge. Wer Voyage-Modelle neu baut, baut danach auch die Fahrzeuge neu, weil das Schrottfeld daraus stammt. Augenplätze stehen in `BodyOf` in `CarPlanet.cs`, Türmaße oben in `CraneRescue.cs`. Beide müssen zum Modell passen.

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python-exit-code 3 --python Blender\build_heroes.py
```

Tiere, Reittiere und Tierköpfe entstehen weiter in `Blender/build_creatures.py`, `build_night_creatures.py`, `build_realm_models.py`, `build_tale_models.py`, `build_saga_models.py` und `build_story_models.py`. `Model` erbt dort von `Beast` in `beast_forms.py`: Steht ein Name in `PELT`, werden dieselben Aufrufe (`loft`, `ball`, `spike`, `box`, `tube`) feiner und bekommen Fell, Schuppen oder Federn, dazu weiche Schatten. Flicken stehen in `QUILTS`. Alle übrigen Modelle dieser Dateien bleiben unverändert.

Für die visuelle Abnahme vorhandene Bauteile aus `TaleModels.bytes`, `WorkshopModels.bytes`, `RealmModels.bytes` und den weiteren Ressourcen prüfen. Für neue Geometrie die vorhandenen Generatoren in `Blender/` oder `Tools/` ergänzen. Lupe, Stift und Block benötigen Handanker. Der Schlange getrennte Hälse, Mäuler und eine bewegliche Wölbung geben. Bei der Libelle Rotor und Greifer unabhängig führen. Im Diadem eine Fassung für das vorhandene Diamantmodell vorsehen. Bei neuen Ressourcen die Ladeliste in `Fernlicht.cs` ergänzen. Geometrie und Trefferflächen aus denselben Maßen ableiten.

Vor den Prüfungen das Projekt im interaktiven Editor schließen. Beispiel aus dem Ordner GoHome in PowerShell für den späteren Implementierungstest.

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe"
& $unity -batchmode -quit -projectPath Unity -executeMethod FernGear.CheckVoyageAlone -logFile Unity\Logs\check.log | Out-Null
Select-String -Path Unity\Logs\check.log -Pattern "FernVoyage: |error CS|Exception:"
```

Prüfungen einzeln und stumm ausführen. In `Unity/Assets/Editor/FernQuestCheck.cs` wurden `CheckParts`, `CheckTroll` und `CheckQuestSave` erweitert. Bestehende Hilfssprünge auf Frieden, Bauphase und spätere Questvoraussetzungen abstimmen. Neben Sprungtests einen zusammenhängenden Durchlauf ohne Debug-Freischaltung vorsehen.

| Bestehender Einstieg | Vorgesehene Prüfung nach Umsetzung |
|---|---|
| `FernCheck.Run` | Fünf Referenzwelten, alte Routen und alle Werkzeuge |
| `FernEnding.CheckAlone` | Nur der Schluss im Dschungel, rund 45 s |
| `FernGear.CheckCourtAlone` | Frosch-Barde, Dachs-Schmied, Burgschnecke, Angelbruch samt Speichern, Glühwürmchen am Terminal. Mit `FERN_OUT` zusätzlich Bilder, dann ohne `-nographics` |
| `FernGear.CheckPlanAlone` | Die 20 Punkte des früheren Plans, soweit sie sich ohne Bild prüfen lassen |
| `FernGear.CheckCapsuleAlone` | Kapselroboter vom Figureneditor bis zum liegenden Arm und zum schwebenden Terminal, Abstand der Hand zum Zahnrad, Narben und Schmutz. Dazu der Vorspann (`FernIntroCheck.cs`): Länge, Sprünge von Flugzeug, Roboter und Kamera Bild für Bild, Musik je Abschnitt, Überspringen, Grenzwerte der Regler |
| `FernGear.ShowIntroAlone` | Bilder des ganzen Vorspanns und des Figureneditors in 1280 × 800, Zielordner in `FERN_OUT`, ohne `-nographics`. `FERN_PART`: Anfang der Bildnamen, `FERN_CALM=1`: reduzierte Bewegung ohne Blitzlicht |
| `FernGear.PerfIntroAlone` | Zeit je Bild in jedem Abschnitt des Vorspanns, ohne `-nographics` |
| `FernGear.ShowCapsuleAlone` | Bilder davon in 1280 × 800, Zielordner in `FERN_OUT` |
| `FernGear.CheckLookAlone` | Blick zur Erde nur nach dem Absturz, Figureneditor ohne Antenne, Schuhfarbe samt Spielstand, Werkzeugklänge, Abbilder der Knöpfe. Bilder in `FERN_OUT`, ohne `-nographics` |
| `FernUi.Character` | Nur der Figureneditor als Bild, 12 s |
| `FernBuild.Shot` | Testbuild nach `FERN_SHOT_DIR` mit eigenem Produktnamen. `FernlichtShot.exe -batchmode` speichert Editorfenster, Schuhfarben und Knopfabbilder aus dem fertigen Programm nach `FERN_OUT` |
| `FernBuild.Windows` mit `FERN_BUILD_DIR` | Baut in einen anderen Ordner, falls das Spiel gerade läuft |
| `FernGear.CheckRidersAlone` | Insassen im Zellenflug: jeder fünfte Eckpunkt aller gezeichneten Körperteile gegen die Eishülle, Abstand der beiden, Rucke je Schritt, Zeichenzeit des Universums. Rendert Bilder, deshalb ohne `-nographics` |
| `FernGear.CheckCellAlone` | Figur im Fangnetz und kopfüber im UFO-Sitz, gemessen an allen Eckpunkten der gezeichneten Modelle, sowie Musik, Explosionen und Brandgeräusch der Zelle, Schnittfolge, Zeitlupe und Musik des Drachenflugs. Rendert Bilder, deshalb ohne `-nographics`. Einzelbilder der ganzen Sequenz: `FernGear.ShowCinemaAlone` mit `FERN_OUT` |
| `FernGear.CheckGaitAlone` | Handfläche am Roboterknopf, Bildrauschen, Random, Schuhe beim Gehen, Ducken und Rennen, Drehung beim Jump Boost |
| `FernGear.ShowGaitAlone` | Bilder davon, Zielordner in `FERN_OUT` |
| `FernGear.CheckRescueAlone` | Bergung der Zelle, Kopflandung an den gezeichneten Eckpunkten, alle Regler der drei Seiten an ihren Grenzen, Überschneidung aller Fahrzeuge bei sieben Einstellungen |
| `FernGear.ShowRescueAlone` | Bilder davon, Zielordner in `FERN_OUT`, Zeitpunkte in Sekunden in `FERN_ONLY` |
| `FernHolo.Glow`, `.Ape`, `.Shoes`, `.Kangaroo`, `.Snail`, `.Menu` | Je ein Teil des aktuellen Auftrags mit Messung und Bildern in `FERN_OUT`. Ohne `-quit` starten. `FERN_COAT=1` prüft das Menü mit Schneeanzug |
| `FernHolo.Hub`, `.HubTraffic` | Straßennetz und Flughafen: freie Wege, Erreichbarkeit, Zaun im Sprung, Schranke, Aufzugschild, Bildzeit, Bilder (150 s); zehn Minuten Verkehr. Ohne `-quit` |
| `FernHolo.CityPlaces`, `.Football`, `.CityWatch` | Stadtleben: Orte mit Gästen, Tankwart, Karussell, Brunnen, Schleuse, Bilder; fünf Minuten Kinderfußball; fünf Minuten am Hub ohne Kreisen, kein fremdes Motorrad, Dreiecke und CPU-Zeit. Ohne `-quit` |
| `FernHolo.RaceCheck`, `.RaceStress`, `.ArenaCheck`, `.ArenaApproach` | Volle Rennen des Feldes über die echte Fahrphysik: Streckenform, Ankunft aller, Streckenverlassen, Durchdringen, Steckenbleiben, Tempo-Regler im Rennen, Sieg und Niederlage, Bilder (rund 80 s); dasselbe mit extremen Reglern, Breiten und Maßstäben (rund 100 s); Abstand zur Stadt, dichte Banden, Weg vom Eingang in die Startbox nur vorwärts, Start, Ehrung, Speichern; Bilder der Zufahrt und der ganzen Runde. Ohne `-quit`. Neue Strecke: `Tools/arena_track.py` ändern und starten, danach `Blender/build_arena_world.py` |
| `FernHolo.ReturnCheck` | KI-Plan 09 bis 13: Samen, Planet, Sitzregler, Gegnertempos, Rücksprung nach dem Sieg, Abholung, Garten, Speichern und Laden. Ohne `-quit` |
| `FernHolo.ShowCheck` | Inszenierung der Arena: Jubel folgt einem echten Rennen, Drohnen und Snack-Wagen neben der Fahrbahn bei allen Maßen, Bewegungs- und Blitzlichtoption, Großbildschirm, Moderator, Bildzeit, Bilder. Nennt fehlende Modelle. Ohne `-quit` |
| `FernHolo.CityLife` | Leben der Stadt: Modelle und Klänge, Bremsen, Spuren, Flamme und Blitzlicht-Option, Radio, Flugrouten gegen die Dächer, Bildzeit, Bilder. Ohne `-quit` |
| `FernHolo.Resolution` | Tag und Nacht, beide Grafikstufen, wechselnde Renderziele und Verlust der Schattenkarte. Der Test nutzt den echten Schattenpass. Den Windows-Moduswechsel separat prüfen. |
| `FernHolo.Butter` | FPS-Schwelle und 93 Bilder im 1/60-s-Takt. Modelle aus `Blender/build_errands.py`, Griff und Verformung in `UI/Fernlicht.Butter.cs`. |
| `FernHolo.PackBanana` | Prüft die Position der Banane relativ zum Rucksack in vier Phasen des Abnehmens. |
| `FernHolo.Plan47` | Flug, Sichtfeld, Standort ab dem Aufprall, Bildvergleich vor und nach der Freigabe und ruhige Kamera ohne Eingabe. Kamera in `Rendering/Fernlicht.Voyage.cs`, Freigabe in `Story/Fernlicht.YardWake.cs`. |
| `FernHolo.Sting`, `.PackRope`, `.RopeSeats`, `.Nose`, `.PlayTime` | Stachel, Kombinieren und Wurf; Seil unter dem Rucksack mit Abstandsmessung; Sitzen und Motorrad; Bläschen zur Nase; Spielzeit samt Menüseiten. In `Editor/FernSting.cs`, ohne `-quit`, Bilder nach `FERN_OUT` |
| `FernGear.CheckRopesAlone` | Seil, Stachel, Greifhaken und alte Spielstände aus `FernCheck`, 10 s |
| `FernGear.CheckQuestAlone` | Trollort, Schild, Terminal und Rezept sowie neue Anschlussfälle |
| `FernGear.CheckJourneyAlone` und `FernGear.CheckSagaAlone` | Bisherige Reise bis zur Rückkehr nach Hause |
| `FernReload.Run` | Laden nach Tod, ohne `-quit` starten |
| `FernUi.Run`, `FernGear.Run` und `FernShot.Run` | Menüseiten und Vergleichsbilder der Schlüsselposen über `FERN_OUT` und die jeweiligen Szenenlisten |
| `FernSoak.Run` und `FernPerf.Run` | Dauerlauf und Bildzeit bei gleichzeitigem Wetter, Wasserfächer und Fahrzeugen |

Ergebnisse je Fall mit Seed, Einstellungen und erstem fehlerhaftem Zustand festhalten. Den erreichten Stand führt [[BUGFIXES|BUGFIXES.md]].

Die Prüfungen setzen voraus, dass `Awake` beim Anlegen der Komponente nicht von selbst läuft, wie im Editor ohne Spielmodus. Wer sie in einem gebauten Player ausführt, muss das Objekt inaktiv anlegen. Sonst entsteht zuerst eine Zufallswelt und Fingerabdrücke, Tierzahlen und Startwerte stimmen nicht.

## 5. Windows-Stand ohne Unity-Editor

Regulär baut `Unity-Windows-Build.cmd` mit Unity. Fehlt der Editor, erneuert dieses Werkzeug den vorhandenen Player.

```bash
python3 Tools/pack_windows.py
```

Es braucht das .NET SDK 8 und einen Mono-Player derselben Unity-Version in `Game-Build/`. Es übersetzt die Quellen mit Roslyn, ersetzt `Assembly-CSharp.dll` und trägt neue oder geänderte `.bytes`-, `.csv`- und `.wav`-Dateien in die Ressourcen ein. Shader, Texturen, Szene und Projekteinstellungen übernimmt es nicht. Nach Änderungen daran ist ein Editor-Build nötig.

## 6. Steam Deck

- Auflösung 1280 × 800, Ziel 60 Bilder/s. Autoplanet, Zellenflug und Höhenansicht zeichnen über dieselben gebündelten Aufrufe wie die übrige Welt. Entfernte Dekoration wird im Flug über Sichtweiten begrenzt (`flightSight`, `flightGrass`, `flightDecor`, `flightAnimals`).
- Die neuen Szenen verlangen keine zusätzliche Taste. Schlüssel, Terminal und Übergaben lösen durch Annäherung aus. Zielen mit dem Schild nutzt die vorhandene Controller-Belegung.
- Das Spiel läuft als Windows-Player über Proton. Auf einem echten Gerät sind Bildrate, Akkulaufzeit, Standby und Lesbarkeit noch zu prüfen.

## Früherer Auftrag · Zellflug, Figuren und Autoplanet

KI-PLAN.md ist umgesetzt: `UfoSeat.cs` legt Sitz- und Netzhaltung über `figureTurn` und `FoldLegs` fest, `CellSound.cs` wählt die Musik nach `courtScene`. Die Klänge erzeugt `Tools/generate_sounds.py` (`CELL_SOUNDS`), das Netz `capture_net()` in `Blender/build_story_models.py`. KI-PLAN2.md ist umgesetzt: `BotStatic.cs` zeichnet das Bildrauschen, `RollLook()` würfelt das Aussehen, `Ankle()` in `Footwork.cs` rollt den Schuh über seine Spitze, `TickSpin()` in `JumpBoots.cs` führt die Drehung getrennt von der Lenkung. KI-PLAN3.md ist umgesetzt:

- `CraneRescue.cs` führt Kran, Zelle, Haken, Tür und beide Insassen. Alle Posen hängen nur von `RescueClock` ab, die Zeitpunkte setzt `BuildBeats()` aus den Reglern. Nach dem Laden oder einem Sprung steht die Uhr am Ende.
- `courtScene` hat dafür den Wert 8 (`RescueScene`), das Schlussbild ist jetzt 9. Gespeichert wird weiterhin nur `returnStage`, alte Spielstände laden das Schlussbild.
- `CarParking.cs` vergibt die Stellplätze. Neue feste Objekte auf dem Autoplaneten in `ParkVehicles()` als `Lot` eintragen, neue Regler mit Einfluss auf die Plätze in `ParkingPrint()`.
- Die Klänge erzeugt `Tools/generate_sounds.py` (`RESCUE_SOUNDS`).
- Neue Werte über die vorhandene Tuning-Struktur und Debug-Seiten anbieten. Windows über Proton und Controller-Bedienung für Steam Deck berücksichtigen. Keine Android-Builds für diesen Auftrag.


## Früherer Auftrag · Neugestaltung der Karte

`Blender/build_world.py` erzeugt `WorldModels.bytes` aus `world_land.py`, `world_nature.py` und `world_sites.py`, die Formen stehen in `world_forms.py`. Als Argumente gehen Zieldatei und auf Wunsch einzelne Modellnamen. Die Datei steht in der Ladeliste vor `WorkshopModels`, damit Werkstatt, Reise, Fahrzeuge und Figuren ihre Modelle behalten. Fernmodelle entstehen mit denselben Funktionen, `FAR` vergröbert dabei alle Grundformen.

Die Bodenplatten enthalten nur Farbe und Relief über der Geländehöhe. `ShapeLand` in `World/LandForms` addiert `H()` und legt Ufer und Gesteinsbänder darüber. Deshalb passen Boden und Füße für jeden Seed zusammen. Wer eine alte Bodenplatte mit absoluter Höhe lädt, bekommt die Höhe doppelt. Leuchtfarben neuer Modelle brauchen eine Zeile in `GlowKinds()`, `FernWelt` prüft das.

- Modellbestand nach Terrain, Weltitems, Umgebung und ausgenommenen Assets aufteilen. Quellen und Ressourcen der bestehenden Blender- und Unity-Pipeline zuordnen.
- Terrain und Umgebungsobjekte im Headless-Modus bearbeiten. Bereits neu modellierte Inhalte und die ausdrücklich ausgenommene Figuren-Ausrüstung nicht überschreiben.
- Bei neuen Modellen Ladefolge, Namen, Maßstab, Drehpunkte, Material und Kollision mit den bisherigen Verwendungen abgleichen. Seed-Reihenfolge, Wege und Interaktionspunkte erhalten.
- Neue konfigurierbare Werte über die bestehende Tuning- und Debug-Menü-Struktur ergänzen. Einstellungen und Einheiten in Debugmenu.md dokumentieren.
- Windows/Proton bei 1280 × 800 und Controller-Bedienung für Steam Deck berücksichtigen. Keine Android-Builds für diesen Auftrag.
- Die Abschnitte zu früheren KI-Plänen beschreiben den bisherigen Stand.

## Früherer Auftrag · Känguru, Schnecke und Hologramm-Menü

| Aufgabe | Datei unter `Unity/Assets/Scripts` |
|---|---|
| Känguru: Verhalten, Tritt, Seilspringen, Darstellung | `Creatures/Fernlicht.Kangaroo.cs` |
| Leuchtweite und Kameradistanz | `Rendering/Fernlicht.Glow.cs` |
| Tafel, Projektion, Umrechnung der Maus | `UI/Fernlicht.MenuHologram.cs` |
| Gesten der rechten Hand, Schläge nach Apply | `UI/Fernlicht.MenuTouch.cs` |
| Monitorauswahl | `UI/Fernlicht.Monitors.cs` |
| Alle neuen Regler | `Debug/Fernlicht.HoloTuning.cs` |

**Tafel.** `DrawPauseMenu()` zeichnet die Optionen beim Neuzeichnen in `menuPicture`. `DrawPlate` meldet dabei jede Schaltfläche, daraus baut `BuildMenuMesh` die erhabenen Flächen. `DrawMenuProjection()` stellt das Netz am Ende von `DrawScene` in die Karte. Für alle anderen Ereignisse rechnet `MenuPoint` die Maus auf das flache Bild um. Neue Optionen brauchen dafür nichts Zusätzliches. Prüfungen mit festen Bildpunkten setzen `uiFlatTest`.

**Skalierung.** Im Editor rechnet Unity nach dem Wechsel in das eigene Bild die Anzeigeskalierung von Windows ein. `DrawPauseMenu` gleicht das nur im Editor aus.

**Gesten.** `ShowTap`, `ShowSwipe` und `ShowPinch` starten die Bewegung, `StartSlap` die Schläge. Sie verändern keine Einstellung und halten keine Eingabe auf.

**Modelle.** `Blender/build_kangaroo.py` erzeugt `KangarooModels.bytes`, `Blender/build_menu_touch.py` erzeugt `TouchModels.bytes` mit Hand, Monitor und Drehregler (`dialSuction`, `dialHandle`). Beide laufen headless. Die neuen Klänge stammen aus `Tools/generate_sounds.py`.

**Speichern.** Die Monitorwahl liegt als Option unter `fernlicht.screen.monitor`. Am Spielstand ändert sich nichts.

## Früherer Auftrag · Schrottplatz, Schild und Wölfe

- `returnStage` hat den neuen Wert 7 (`YardFree`): Die Figur läuft frei auf dem Schrottplatz. `courtScene` ist dabei 0, `InYard` fasst beides zusammen. Ein geladener Stand beginnt beim Aufstehen und gibt danach wieder frei. Mit **Playable after standing up** auf 0 bleibt das frühere Schlussbild.
- `AbortExcursion` setzt beim Verlassen des Schrottplatzes auf das Kapitel vor der Königin zurück.
- Auf dem Schrottplatz benutzen `Resolve` und `Segment` die Liste `yardSolids` statt `solids`. Neue feste Objekte dort in `BuildYardSolids()` eintragen, neue Regler mit Einfluss auf die Plätze in `YardPrint()`.
- `Hologram.shader` kennt zwei weitere Arten: 6 Dampf (deckt den Hintergrund ab) und 7 Hülle (leuchtender Rand um ein Modell ohne UV).
- Das Metall des Panzers nimmt seine Normale aus dem Raum des Modells. Die Normale aus Weltkoordinaten rauscht weit vom Ursprung, zum Beispiel im Ritteruniversum.
- Modelle: `blender --background --factory-startup --python Blender/build_scrapyard.py`. Klänge: `python Tools/generate_sounds.py musicRoyal musicWestern`.
- Prüfungen in `Editor/FernYard.cs`, einzeln über `-executeMethod`: `FernHolo.Thumb`, `.Siege`, `.Shield`, `.Range`, `.Eyes`, `.Wake`, `.Yard`. Bilder nach `FERN_OUT`.

## Aktueller Auftrag · Daumen, Warnung beim Beenden, Menühand

- `HeroModels.bytes` wird nach `SagaModels.bytes` geladen und überschreibt `armThumb`, `armHand` und `armFinger`. Maßgeblich ist `Blender/hero_robot.py` mit `build_heroes.py`. `armRod` kommt nur aus `build_saga_models.py`.
- „Quit Game“ ruft `AskQuit`, erst „I'm good“ ruft `QuitGame`. Das Fenster schließen über das Betriebssystem oder Steam geht an der Warnung vorbei.
- `quitAsk` wird in `Toggle`, `Pause` und `CloseSubMenu` (Escape, B) verworfen.
- Die Menühand zeichnet `DrawFloatingHand`, auch mit Rückengerät. `MenuArmHidden` unterdrückt den rechten Arm der Figur. Die Fingerglieder `pinchseg*` und `pinchtip*` sind .040 lang und werden in `PinchFinger` ausgerichtet. Neue Modellpräfixe mit Hautfarbe in `TraitOf` (`Rendering/Fernlicht.Quality.cs`) als Kopfmaterial eintragen.
- Neue Regler: `Debug/Fernlicht.SaveTuning.cs` und `Fernlicht.YardTuning.cs`.
- Blender MCP findet Blender erst, wenn beim MCP-Server `BLENDER_PATH` gesetzt ist. Ohne das laufen die Skripte mit `blender.exe --background`.
- Prüfungen zusätzlich: `FernHolo.ThumbLive` (echter Druck, Spielkamera) und `.QuitWarning` in `Editor/FernPlanSave.cs`.

## Aktueller Auftrag · Salto, Pogo-Känguru, Motorrad und Stadt

- Neue Seite im Debug-Menü: nur in `ToolChapters` (`Debug/Fernlicht.DebugChapters.cs`) beim passenden Überpunkt eintragen, höchstens 17 je Überpunkt. `ToolPages` entsteht daraus. Regler mit unbekanntem Seitennamen sind unsichtbar, `FernHolo.DebugGroups` meldet sie. `FernUi.Tools` prüft Maus, Suche und Controller des Menüs in rund 25 s und legt Bilder in `FERN_OUT` ab.
- Motorrad: Ablauf und Zustände in `Story/Fernlicht.Motorbike.cs`, Test `FernHolo.Motorbike` (Bilder `_motorrad`, `_stadt`).
- Sitzen und Neigen: `Story/Fernlicht.Rider.cs`. Alles auf dem Motorrad hängt an `BikeFrame`, Drehpunkt der Figuren ist ihre Hüfte. Tests `FernHolo.Lean` (misst Hüfte, Hände, Füße im System des Motorrads), `Heights`, `BikeCam` in `Editor/FernLean.cs`, je unter 180 s, ohne `-quit`.
- Känguru: Tests `FernHolo.Kangaroo`, `FernHolo.KangarooBoxing`.
- `FernCheck.Run` braucht länger als 180 s (hier 350 s).

## Landende Tiere und Auflösungsliste (30.12.2026)

- Reihenfolge: `TickGuests` läuft in `Sim` vor `Travel`, also bevor `jump`, `use` und `tap` zurückgesetzt werden. `LandBlend` hängt am Ende von `BirdMood` und gilt damit für Simulation und Bild. Sitzende Vögel zeichnet `DrawLanded` nach der Figur aus `torsoMatrix` und `ropeHands`, `DrawBirds` überspringt sie.
- Eine neue Spieleraktion, die die Tiere aufscheuchen soll, in `LandScare` (`Creatures/Fernlicht.Landing.cs`) eintragen.
- Glühwürmchen nutzen das vorhandene Modell `firefly`, neue Modelle gibt es nicht. Die Verteilung nutzt kein `Rand`.
- Offene Auflösungsliste: Menükennung 72, `DropNumber` schließt sie mit.
- Prüfungen in `Editor/FernLand.cs`, ohne `-nographics`: `FernGear.CheckLandAlone` (Landen, Aufscheuchen, Liste) und `FernGear.ShowLandAlone` (Bilder nach `FERN_OUT`).

## Fahrphysik, Pinguin, Starthebel, Bärte, Hahn (30.12.2026)

- **Motorrad:** `Story/Fernlicht.BikePhysics.cs` rechnet Rollen (`BikeRoll`), Flug (`BikeFly`) und Aufsetzen (`BikeTouchDown`), `Motorbike.cs` nur noch den Ablauf. Die Rampe ist gebogen, Höhe und Winkel kommen aus `KickHeight` und `KickSlope`. Prüfung: `FernYard`, `FernHolo.Motorbike`.
- **Ritterinsel:** `realmLand` ist flach gebaut. `ShapeRealm` hebt beim Laden die Punkte um `RealmRelief` an, dieselbe Formel liefert die Laufhöhe. Neue feste Orte in `RealmFlats` eintragen, sonst liegen sie auf einem Hügel.
- **Sitzplätze:** `Creatures/Fernlicht.LandSeats.cs` senkt jedes Tier auf die Modellpunkte ab. Modelle, die dafür gelesen werden, stehen in `SeatShape`.
- **Pinguin:** `PenguinShift` dreht den Körper um den Standfuß. `PenguinPhase` leitet die Schrittphase aus der Schrittlänge ab, nicht aus `GaitRate`.
- **Starthebel und Symbole:** Modelle in `Blender/hero_robot.py`, gezeichnet in `Rendering/Fernlicht.LeverModel.cs` und `UI/Fernlicht.LookPictures.cs`. Bärte: `beardkind` in `hero_player.py`, Modelle `beardM1` bis `beardM4` und `beardF1` bis `beardF4`, Schlüssel `fernlicht.characterBeardStyle` (0 = Vollbart).
- **Hahn:** `TickRooster` in `World/Fernlicht.DayNight.cs`, Klang `roosterCrow` aus `Tools/generate_sounds.py`.
- **Export ohne Blender:** Die Skripte laufen auch mit dem Python-Paket `bpy` 5.3.1, zum Beispiel `python Blender/build_heroes.py`. Unveränderte Quellen ergaben dabei dieselben Dateien wie im Projekt. Die Ausgaben dieses Auftrags sind eingecheckt, ein neuer Export ist nicht nötig. Falls doch, im Projektstamm:

```powershell
$b = "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
foreach ($s in "build_heroes", "build_structures", "build_world") {
  & $b --background --factory-startup --python-exit-code 3 --python "Blender\$s.py"
}
```

- **Empfohlene Prüfungen:** `FernGear.CheckGaitAlone`, `CheckLandAlone`, `CheckLookAlone`, `CheckFeedbackAlone`, `CheckCellAlone`, `CheckRescueAlone`, `CheckRidersAlone`, `FernUi.Character`, `FernHolo.Motorbike`, `FernReload.Run`. Danach Editor-Build, weil sich Ressourcen und Klänge geändert haben.
