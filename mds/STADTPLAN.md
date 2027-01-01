# Stadtplan · Lageplan und Modelle

Stand 01.01.2027, gebaut mit [[KI-PLAN-05]], Abschnitt 6 mit [[KI-PLAN-06]]. Party auf dem Aussichtsdeck ([[KI-PLAN-07]]): [[PARTY]]. Abschnitt 1 beschreibt den Stand davor. Gilt auch für [[KI-PLAN-06]] bis [[KI-PLAN-09]].

**Maße:** Stadtmaß (a, c) in Metern wie `CitySpot`: a = rechts, c = in die Stadt, Ursprung Boden mitten im Prachttor. Drehung wie im Spiel: 0 = Blick nach +c, 90 = nach +a, -90 = nach -a, 180 = zum Tor. „alt → neu“ = Umzug.

## 1 · Heute

- Befahrbar |a| ≤ 31.4, c -14 bis 300. Allee |a| ≤ 6, Parade bei a ±7 (c 20 bis 150), Besorger bei a ±3.5 (c 20 bis 165). Plaza bis a ±32, Gehweg bis 36, Häuser vorne ab 36 (c = 11 + 14.2 k), hinten um 58 (c = 14 + 20.5 k), Außenkante 70.
- `cityCore` ist **ein** Modell (165 000 Dreiecke) mit Boden, Tor, Palast, Häusern, Laternen und Schwebebahn.
- Geradeaus steht der Palast (0, 184), dahinter der offene Flugplatz ohne Zaun (c 196 bis 300).
- Das Schild am Türsteher `signLiftClean` (17.6, 188; 3.4 m breit) ragt in die Palaststufen (bis a 16.5). Das ist das Schild aus 05/03.
- Flugzeug und Düsenflugzeug teilen sich eine Bahn (a -24) und überschneiden sich.
- Kein Platz in der Stadt wird gespeichert (nur `bikeWashed`, `barrierBroken`), Umzüge berühren also keine Speicherstände. Keine dieser Dateien ruft `Rand` auf, es gilt weiter `Scatter`.
- Weder Luxusmotorräder in der Stadt noch ein Kinderfußball sind zu finden (06/02 und 06/03, Befund in Abschnitt 6).

## 2 · Neuer Plan

```
                 c 348  ┌──────────── Flughafen ────────────┐
                        │ Bahn A a-34    Bahn B a-10   Helis │
                 c 244  └──╫ Schranke a-22 ──────────────────┘
   Fußball (06)            ║   Palast (0,229)     Villen (38,207…)
   Kino (-35,196)          ║   PRÄSIDENTENHOF     Aufzug (22,193.5) · Wracks
                 c 172     ║   Tor (0,172)        Türsteher (22,189)
   Café, Pflege, Parkturm  ║        ║             ║  Garten, Aufzugstraße a+22
   Salon                   ║   ┌────╨────┐        ║  Villa
 ARENA ═══ Armstraße c 96 ═╬═══╡   HUB   ╞════════╬══ Nische Ost (Schleuse 06)
   Boutique                    └────╥────┘           Foto, Tankstelle (06)
   Garage, Waschstraße              ║ Allee          Brunnen, Spa
                 c 0            Prachttor
```

- **Breite:** Halbe Breite 32 → **44**, befahrbar |a| ≤ 43.4. Häuserzeilen, Gehweg, Laternen, Mobiliar, Fotostände und Appartementaufzug rücken 12 m nach außen (Gehweg 44 bis 48, Häuser ab 48, Außenkante 82). Die inneren 32 m behalten ihren Boden samt Loch der Tiefgarage.
- **Boden auf y = 0** bis c 244 (statt 200), dahinter `motorLand` wie bisher (c 250 und 325).

### Straßen (Oberkante y 0.03)

| Straße | Lage |
|---|---|
| Hub | Mitte (0, 96), a ±27, c 74 bis 118 |
| Armstraße West (Arena) | c 91.5 bis 100.5, a -27 bis -82 durch eine Lücke in der Häuserzeile, dann Damm bis -96 |
| Armstraße Ost | c 91.5 bis 100.5, a 27 bis 44, dahinter Nische a 44 bis 59, c 88 bis 104 |
| Aufzugstraße | a 17.5 bis 26.5, c 118 bis 184, Vorplatz bis 191 |
| Flughafenstraße | a -26.5 bis -17.5, c 118 bis 244 |

Rechtsverkehr: nach Norden a 24.2 und -19.8, nach Süden a 19.8 und -24.2, nach Westen c 98.2, nach Osten c 93.8.

### Hub

- Parkbuchten 5.5 × 3.2, vier Reihen zu fünf, Mitte a ±13.75, Einfahrt von der Seitenstraße, Nase zur Allee. Mitten c: 76.6, 79.8, 83, 86.2, 89.4 und 103.1, 106.3, 109.5, 112.7, 115.9.
- Je Reihe bleibt die mittlere Bucht (c 83 und 109.5) frei für ankommende Wagen, die übrigen 16 füllt der Regler.
- Schilderbrücke über der Allee (0, 76), Blick nach Süden. Wegweiser: Arena (-29, 103.3), Aufzug (28.2, 119.8), Flughafen (-27.9, 119.4), Hof (9.6, 164).

### Plätze

| Ort | alt → neu (a, c) | Bemerkung |
|---|---|---|
| Waschstraße, Kellner, Garage, Brunnen, Benzinbar | unverändert | (-18, 24), (-12.5, 47), (-20.6, 58.9), (18, 40), (-16, 148) |
| Aufzug, Türsteher, Seil, Aussichtsdeck | unverändert | (22, 193.5), (22, 189), (22, 188), Deck a 12 bis 32, c 196 bis 216 |
| Boutique | (-20, 80) → (-36, 78) | Kunde a + 7.4 |
| Salon | (-23, 103) → (-36, 111) | |
| Pflege | (-15.5, 96) → (-32, 140) | |
| Parkturm | (-20, 125) → (-36, 126) | |
| Café | (-23, 155) → (-37, 155) | |
| Autokino | (0, 268) → (-35, 196) | Wagen 14 m davor |
| Spa, 3 Bühnen | (20, 66/80/94) → (37, 20/34/48) | |
| Villa | (22, 108) → (36.4, 112) | Plattform a 33.2, Zimmer a 39.5 |
| Pokalgarten | (20, 150) → (36, 150) | |
| Appartementaufzug | (33.2, 124.6) → (45.2, 124.6) | Zimmer a 50.5 |
| Spiegel | rechts c 54, 102, 134 → 54, 130, 150; links 72, 88, 124 → 72, 126, 156 | a ±13.8 bleibt |
| VIP-Platz 1 | (13.5, 74) → (13.5, 66) | übrige bleiben |
| Verbotsschilder | links c 14, 46, 120, 136; rechts 30, 62, 120, 140 | a ±10.2 bleibt |
| Fotostände | a ±33.6 → ±45.6 | c bleibt 56.5, 146.5, 66.5, 161.5 |
| Villa-Garagen | (-10, 216), (-10, 236), (6, 232) → (38, 207.5), (38, 221), (38, 234.5) | Hecke (`jumpWall`) c 202, a 17 bis 33 |
| Palast | (0, 184) → (0, 229) | eigenes Modell |
| Helikopter | (23, 242/264) → (23, 262/284) | |
| Aufzugschild | (17.6, 188) → Mast (17.1, 186.2) | Tafel ragt ab 3 m Höhe über den Straßenrand |

### Aufzugecke (05/05)

Wracks a/c: A (30.5, 193.5), B (35.1, 191.8), C (31.6, 198.2), D (35.4, 197.4), Drehung 241 ± 20, Augen auf den Türsteher (22, 189, offen 26.4, 189). Rechts davon bleibt a 38 bis 43.4 frei zur ersten Villa.

### Flughafen (05/04)

- Zaun: a ±44, c 244 bis 348. Einzige Öffnung a -26.6 bis -17.4 bei c 244 mit zwei Schrankenbäumen. Wachhaus (-28.3, 241.5).
- Bahn A a -34, c 252 bis 348 (Düsenflugzeug). Bahn B a -10, c 252 bis 348 (Reiseflugzeug, Stand (-10, 256)).
- Flugbahn Düsenflugzeug (a, Höhe, c): (-34, 0, 266), (-34, 0, 296), (-34, 9, 332), (-18, 22, 374), (42, 28, 360), (56, 28, 288), (30, 26, 220), (-20, 22, 196), (-34, 13, 230). Über dem Zaun mindestens 4 m, über dem Aussichtsdeck 8 m.

### Freihalten für spätere Pläne

| Plan | Fläche |
|---|---|
| 06 Tankstelle | a 28.5 bis 43, c 54 bis 72 |
| 06 Café, neue Boutique | a -43 bis -31, c 10 bis 46 |
| 06 Foto und Aussicht | a 28.5 bis 43, c 74 bis 87 und 158 bis 182 |
| 06 weiterer POI | a 28.5 bis 43, c 128 bis 142 |
| 06 Kinderfußball | a -43 bis -28, c 202 bis 240 |
| 06 Schleuse mit Fließband | Nische a 46 bis 59, c 89 bis 103 (weit weg vom Hof) |
| 06 Benzinbrunnen | ersetzt den Brunnen (18, 40) |
| 08 Arena | Tor (-96, 96), Gelände a -176 bis -96, c 36 bis 156, Türsteher (-93, 96). Eigener Boden nötig, `motorLand` endet bei a -138. Bis dahin Absperrung bei a -94 |
| 09 Präsidentenhof | a ±16.5, c 172 bis 240. Tor (0, 172), Springbrunnen (0, 190), Teppich und Fotos (0, 204), Palast ab c 217 |

## 3 · Fahrzeugrouten

- Parade und Besorger behalten ihre Ovale auf der Allee und fahren geradeaus über den Hub. Die Allee hat Vorfahrt, Querverkehr wartet bei a ±11.
- Abzweigen nur nach rechts, nie durch den Gegenverkehr der eigenen Spur:
  - von der rechten Spur bei c 93.8 nach Osten → Aufzugstraße, Villa, Appartement, Villa-Garage, Buchten Ost. Zurück über c 98.2, Einfädeln rechts bei c 104.
  - von der linken Spur bei c 98.2 nach Westen → Arena, Flughafen, Pflege, Buchten West. Zurück über c 93.8, Einfädeln links bei c 88.
- Ziele 0 bis 11 behalten ihre Nummern. Neu: 12 Villa-Garage (Halt (40.5, 199.5)), 13 Flughafen (Schranke, Halt (-22, 262)), 14 Arena-Vorplatz (Halt (-88, 98.2), dort wenden), 15 bis 18 die freien Buchten.

## 4 · Modelle für Plan 05

**Regeln für alle:** x rechts, y oben, z vorne, Meter, Ursprung am Boden in der Mitte, falls nichts anderes dasteht. Namen höchstens 15 Zeichen samt `~`. Vertexfarben, Palette aus `build_highway.py` (MARBLE, GOLD, NIGHT, GLOW, HOT, PLAZA). Flache Bodenmuster als nebeneinanderliegende Flächen, nicht gestapelt (sonst Flimmern). Schauseite von Schildern +z. Die uncommitteten Änderungen in `build_highway.py`, `build_city_life.py` und `build_planet.py` bleiben erhalten.

### A · `Blender/build_highway.py` → `HighwayModels.bytes` (ändern)

Ursprung aller Teile wie `cityCore`, je nah und `~`. Zusammen höchstens 185 000 Dreiecke nah, 34 000 fern. Zufallszahlen je Haus nicht verschieben (ausgelassene Häuser überspringen, `k` zählt weiter).

| Id | Inhalt |
|---|---|
| `cityCore` | Nur Boden und Tor. `CORRIDOR` 32 → 44, `CITY_END` 200 → 244, `LANE_END` bleibt 170. Zusätzliche Plattenbahn x ±(32 bis 44) im gleichen Muster. Hofgelände x ±16.5, z 170 bis 244 einfache Marmorplatten. Flügelmauern vom Tor bis x ±60 verlängern (Höhe 1.4). `GARAGE_HOLE` unverändert. Kein Palast, keine Häuser, keine Bahn |
| `cityRowLA`, `cityRowLB`, `cityRowRA`, `cityRowRB` | Häuserzeilen links (x < 0) und rechts, A = z < 96, B = z > 96, alles 12 m weiter außen als heute: Sockel y 0.25 von x ±(44 bis 82), Lichtbänder, Gehweg, Gasse, Laternen, Bäume, vordere Häuser (Kante x ±48), hintere um x ±70. Zeilen und Laternen bis z 244 fortsetzen (vorne k bis 15, hinten k bis 10) |
| Lücke West (L) | z 88 bis 104 von x -44 bis -82 auf y 0 mit Plazaboden und Goldkante: vorderes Haus k 6, hinteres Haus k 4, Laternen, Bäume und Gehweg dort weglassen. Unter 6 m Höhe ragt nichts in z 89 bis 103 |
| Nische Ost (R) | z 88 bis 104 von x 44 bis 59 auf y 0: nur vorderes Haus k 6, Laternen, Bäume, Gehweg weglassen. Das hintere Haus k 4 bleibt |
| `GUEST` | bleibt Turm k 8 rechts, Mitte jetzt x 53, z 124.6 |
| `cityTrain` | Schwebebahn, Seite 34 → 46. Die Pfeiler bei z 96 entfallen beidseits |
| `cityPalace` | Palast unverändert, Ursprung Mitte am Boden (ohne die +184). Kein `~` nötig |
| `cityVerge` | Plazastreifen x 0 bis 1, z 0 bis 244, y 0. Das Spiel zieht ihn breit, wenn der Regler die Zeilen weiter hinausschiebt. Kein `~` |

### B · `Blender/build_city_life.py` → `CityLifeModels.bytes` (ändern)

`cityDetail0` bis `2` ersetzen durch `cityDetail0L`, `0R`, `1L`, `1R`, `2L`, `2R` (Ursprung `cityCore`, L = x < 0). Gleiche Stücke an gleichen z, x um 12 m nach außen (±45.0 und ±45.6). Alles zwischen z 88 und 104 erst nach dem Verteilen weglassen, damit die übrigen Plätze und die vier Fotostände (z 56.5, 146.5 links; 66.5, 161.5 rechts) bleiben.

### C · neu `Blender/build_hub.py` → `HubModels.bytes`

Werkzeuge laden wie `build_errands.py` (Zeile 21). Verbeulte Wagen in eigenem Namensraum aus `build_vehicles.py` (Muster `build_nohood.py`).

| Id | Maße und Form | Dreiecke höchstens |
|---|---|---|
| `hubPlaza` | x ±27, z ±22 (Ursprung Hubmitte), Oberkante y 0.03, Rand auf 0 abgeschrägt. Belag ASPHALT/WINE wie Allee, Kreuzung x ±8.3 und z ±4.5 mit Haltelinien und Abbiegepfeilen, Seitenstraßen x ±(17.5 bis 26.5), 20 Buchten nach Abschnitt 2 (z = c - 96) mit weißen Linien, mittlere Bucht je Reihe mit Goldrand, Goldrosette in der Mitte | 6 000 |
| `cityRoad` | x ±4.5, z 0 bis 12, Oberkante 0.03, aneinanderreihbar. Mittelstrich, Bordstein als flaches Marmorband x ±(4.25 bis 4.5), y höchstens 0.05, überfahrbar | 300 |
| `arenaRoad` | Damm x ±5.5, z 0 bis 14, Fahrbahn wie `cityRoad`, Unterkante -1.2, Geländer 1.1 hoch an beiden Seiten | 1 500 |
| `liftCourt` | x ±5.5, z ±3.5, Oberkante 0.03, dunkle Platten, Leuchtpfeile nach +z, freie Fläche für den Türsteher | 600 |
| `cityLamp` | Straßenlaterne, 5 m, Arm und Kopf nach +x (1.4 m), Lichtpunkt genau (1.4, 4.7, 0) | 500 |
| `hubGantry` | Pfeiler x ±9.6 (Radius 0.25), vier Tafeln 4.4 × 1.5, Mitten x -6.9, -2.3, 2.3, 6.9, y 6.6, Front z 0.16, Durchfahrt 5.6 hoch. NIGHT mit Goldrahmen und Lichtkante, leer (Text setzt das Spiel) | 1 200 |
| `hubSign` | Mast 3.4 hoch, eine Tafel 2.8 × 0.8, Mitte y 2.7, beidseitig, Fronten z ±0.10, leer | 300 |
| `liftSign` | Kragarmschild: Mast bei x 0 (Radius 0.12, 4.8 hoch), Tafel x -2.8 bis -0.2, y 3.0 bis 4.6, z ±0.09, dunkles Glas, umlaufende Lichtkante. Symbol sauberes Auto mit Funkeln oben (y 3.9 bis 4.5), Textfeld y 3.1 bis 3.8 leer. Nichts unter y 3.0 außer dem Mast | 900 |
| `glyphA` bis `glyphZ`, `glyph0` bis `glyph9`, `glyphLeft`, `glyphRight`, `glyphUp`, `glyphDash`, `glyphDot`, `glyphBang` | Schlichte fette Druckbuchstaben, Versalhöhe 1.0, Grundlinie y 0, nur Vorderseite bei z 0.01 (kein Relief), weiß. Sichtbar von +z: erster Strich bei x 0, Breite läuft nach **-x** | je 60 |
| `airFence` | Zaunfeld x -2 bis 2, 3.0 hoch, Pfosten bei x -2, schmale Goldstäbe, dunkler Sockel 0.4, Lichtkante oben | 160 |
| `airFenceRun` | sechs Felder am Stück, x -12 bis 12 | 900 |
| `airGate` | zwei Pfeiler, Mitten x ±5.0, 0.8 × 0.8 × 2.4, Ampelkugel obenauf. Dazwischen auf y 0.02 Haltelinie | 700 |
| `airBoom` | Schrankenbaum, Ursprung am Gelenk, Länge 4.5 nach +x, rotweiß mit Leuchtpunkten, hinten Gegengewicht bis x -0.6. Gelenkhöhe im Spiel 1.05 | 400 |
| `airBooth` | Wachhäuschen 2 × 2 × 2.9, Fenster ringsum, Blick +x, auf `guard_booth` aufbauen | 1 200 |
| `courtEdge` | Einfassung des Hofs, Ursprung Mitte (0, 206): Außenmaß x ±16.5, z ±34, Marmorbrüstung 1.1 hoch und 0.3 stark, vorne (z -34) geschlossenes Goldtor x ±4, 3 m hoch. Platzhalter bis Plan 09 | 4 000 |
| `beatCar`, `beatVan`, `beatLittle` | verbeulte `junkCar`, `junkVan`, `littleCar` aus `VehicleModels`: gleiche Länge, Räder, Augenplätze (0.55/0.76/1.78, 0.60/0.97/2.03, 0.55/0.74/1.92). Tiefe Dellen in Haube, Dach, Tür, gesprungene Scheibe, ein platter Reifen, Pflaster über Kreuz, Verband ums Dach, geknickte Antenne. Je `~` mit 16 % | je 15 000 |
| `beatShiner` | blaues Auge: Ring außen um den Augapfel (innen Radius 0.22, außen 0.34, nur vordere Hälfte), violettblau fleckig, Ursprung Augenmitte, Front +z | 200 |
| `beatBumper` | herabhängende Stoßstange 1.5 lang, Ursprung am Gelenk (linkes Ende), hängt nach -x und unten | 300 |

Im Ergebnis melden: Maße, Dreiecke, Gelenkpunkt der Stoßstange je Wagen, Plätze des Mobiliars. Wiederverwendet: `cityBarrier`, `barricade`, `jumpWall`, `runwayStrip`, `helipad`, `villaGarage`, alle Fahrzeuge.

## 5 · Code (Teil 2)

| Datei | Änderung |
|---|---|
| `World/Fernlicht.CityHub.cs` (neu) | Hub, Straßen, Laternen, Wegweiser, geparkte Wagen samt Kollision, Wracks, Aufzugschild, Seite „City Hub“ |
| `World/Fernlicht.CityAirport.cs` (neu) | Zaun, Schranke (Zustand im Simulationsschritt, Klang), Kollision, Seite „City Airport“ |
| `World/Fernlicht.CityText.cs` (neu) | Setzt einen Text einmalig aus `glyph…` zu einem Netz zusammen, schon beim Betreten der Stadt |
| `Story/Fernlicht.City.cs` | `CityStations`, `CitySolids`, `CityFree` (Breite, Armstraße, c bis 346), Zeichnen der Teilmodelle, Hof als fester Block |
| `World/Fernlicht.Planet.cs` | Plätze, Bahnen, Helis, Villen, Kino, Aufzugschild |
| `World/Fernlicht.CarErrands.cs` | Ziele 0 bis 11 umlegen, Ziele 12 bis 18, Vorfahrt am Hub, Flugbahn |
| `CityGlances.cs`, `CityLife.cs`, `GoldDrone.cs`, `PlanetStory.cs` | Spiegel, Mobiliar L/R, Laternen und Fotostände mit Breite, VIP-Platz |
| `Fernlicht.cs`, `UI/Fernlicht.Texts.cs`, `Debug/Fernlicht.DebugChapters.cs` | `HubModels` nach `CityLifeModels` laden, Texte, zwei Seiten |

**Regler „City Hub“:** halbe Stadtbreite (44 bis 56), Hubgröße entlang der Allee (38 bis 46, die Breite bleibt wegen der Anschlüsse), geparkte Wagen (0 bis 16, Standard 8), Laternenhelligkeit, Wegweiser (Helligkeit, Schriftgröße), Aufzugschild (Abstand, Höhe, Größe, Helligkeit), Wracks (Anzahl 0 bis 4, Zittern, Lautstärke, Abstand der Jammerlaute, Hörweite), Häufigkeit der neuen Ziele. **„City Airport“:** Schranke (Auslöseabstand, Offenzeit, Tempo, Lautstärke). **Texte:** ARENA, AIRPORT, PALACE, LIFT, CLEAN CARS ONLY.

**Prüfungen:** neu `FernHolo.Hub`: jeder Ort vom Hub aus mit dem Motorrad erreichbar, kein POI überlappt Straße oder Nachbarn, Zaun an jeder Stelle dicht (auch im Sprung), Schranke öffnet und schließt, 10 Minuten Verkehr ohne Stillstand über 30 s, Schild ohne Berührung, Bildzeit beim Passieren, Bilder 1280 × 800. Angepasst und erneut: `Routine`, `CarLife`, `CityLife` (Dächer aus den Teilmodellen), `Planet` (Garten, Aufzug), `Stage`, `GateTime`, `DebugGroups`, `FernReload.Run`.

## 6 · Plan 06: Leben und POIs

Umgesetzt am 01.01.2027. Maßstäbe (`citySize`, `vehicleScale`) stehen auf 1. Die neuen Wege sind rechnerisch gegen die festen Teile geprüft: überall mindestens 1,3 m von der Wagenmitte (halbe Wagenbreite 1,05). Im Spiel geprüft mit `FernHolo.Hub`, `.HubTraffic` und `.CityPlaces`.

### Befund zu 06/02 und 06/03

- **Luxusmotorräder:** In der Stadt gibt es keine. Durchsucht: Quellcode, Blender-Skripte, Modellnamen aller `.bytes`, Git-Verlauf aller Zweige. Zweiräder sind nur das eigene Motorrad (`bike…`) und `motorBike` (Schrott) auf dem Schrottplatz, das aus der Stadt nicht gezeichnet wird. Auch `cityRow…` enthält nur Limousinen, Vans und Sportwagen. Nichts zu entfernen, nur eine Prüfung ergänzen.
- **Kinderfußball:** Gab es nie, weder Code noch Modelle noch Verlauf. **Neubau.**

### Orte (a, c)

| Ort | Ursprung | Halt (Blick) | fester Block: Mitte, halbe Maße |
|---|---|---|---|
| Tankstelle | (35, 64.5) | Säule 1 (31.6, 64.5) und 2 (37.8, 64.5), Blick 0 | Insel (34.7, 64.5) .6 × 2.7, Shop (41.9, 64.5) 1.3 × 4.6 |
| Fotostand | (35.5, 80.5) | (35.5, 79.5), Blick -90 | Wand (35.5, 75.3) 4.3 × .35, Kamera (35.5, 86) 3.3 × .6 |
| Aussicht | (34, 162.5) | (34, 175) auf y 1.5, Blick 0 | (34, 171.8) 3.1 × 9.3 |
| Karussell | (37.9, 135) | (30.6, 136), Blick 0 | 4.9 × 4.9 |
| Espressobar | (-38, 19.5) | (-30.5, 19.5), Blick 180 | (-38.7, 19.5) 4.4 × 4.3 |
| Hut-Boutique | (-38, 36) | (-30.5, 36), Blick 180 | (-38.5, 36) 4.6 × 4.7 |
| Fußballplatz | (-36.6, 221) | Zuschauer (-28.7, 220), Blick 180 | 5.7 × 14.9 |
| Schleuse | (51.5, 96) | keiner, Motorrad schaut aus a 44 bis 47.5 zu | (53.6, 96) 5.5 × 7.8 |
| Benzinbrunnen | (18, 40) | keiner, 2 badende Wagen bei a 18 ± 3.2, c 40, Blick 0 und 180 | bleibt 5 × 5 |

### Neue Ziele und Wege

Nummern 0 bis 18 bleiben. `eastUp`, `westUp`, `eastDown`, `westDown`, `eastBack` wie in `BuildGoals`. Alle außer der Aussicht werden vorwärts durchfahren.

| Nr. | Ziel | Hinweg | Rückweg |
|---|---|---|---|
| 19 | Säule 1 | (3.5, 53.5) (4.8, 56.4) (7.2, 58.2) (10, 58.8) (27, 58.8) (29.6, 59.4) (31.2, 61) (31.6, 63) Halt | (31.6, 68.5) (30.9, 70.6) (29, 71.3) (11, 71.3) (6.4, 72.2) (4.2, 74) (3.5, 77) |
| 20 | Säule 2 | wie 19 bis (10, 58.8), (24, 58.8) (28, 57.4) (34.5, 57) (37, 58.2) (37.8, 60.6) Halt | (37.8, 68.5) (37, 70.9) (34.8, 71.7) (29, 71.4), weiter wie 19 ab (11, 71.3) |
| 21 | Espresso | (-3.5, 49) (-4.6, 46) (-7, 43.6) (-10, 42.6) (-26.5, 42.6) (-29, 41.6) (-30.4, 39.4) (-30.5, 37) Halt | (-30.5, 14.5) (-29.7, 12.3) (-28, 11.4) (-26.3, 12.3) (-25.5, 14.5) (-25.5, 33.5) (-24.6, 35.8) (-22.4, 36.6) (-8, 36.6) (-5, 35.2) (-3.5, 32) |
| 22 | Hüte | wie 21, Halt schon bei (-30.5, 36) | wie 21 |
| 23 | Foto | `east`, (34, 93.8) (37.4, 93.1) (39.5, 91.2) (40.1, 88.6) (40.1, 83) (39.3, 80.8) (37.4, 79.7) Halt | (33, 79.5) (31.3, 80.5) (30.7, 82.8) (30.7, 94.6) (29.8, 97.1) (27.4, 98.2), `eastBack` |
| 24 | Aussicht | `eastUp`, (24.2, 154.2) (25.2, 157) (27.4, 158.4) (31.2, 158.8) (33.2, 159.8) (34, 162.4) (34, 169.6, y 1.5) Halt | rückwärts denselben Weg bis (27.4, 158.4), (20.5, 157.6), dann vorwärts (19.8, 153), `eastDown` |
| 25 | Karussell | `eastUp`, (24.2, 127.4) (25.1, 130) (27.4, 131.4) (29.6, 132.4) (30.6, 134.2) Halt | (30.6, 138) (29.7, 140.1) (27.4, 141) (22.8, 141) (20.6, 140) (19.8, 137.4), `eastDown` |
| 26 | Fußball schauen | `westUp`, (-19.8, 223.6) (-20.7, 226.8) (-23.2, 228.7) (-26, 228.4) (-28.1, 226.6) (-28.7, 223.8) Halt | (-28.7, 213.6) (-27.8, 211) (-25.6, 209.2) (-24.2, 206.6), `westDown` |

21 und 22 teilen eine Spur: Es ist immer nur eines von beiden vergeben.

### Routinen

- **Wer fährt:** 12 Besorger (heute 8), dafür nur noch 2 statt 6 Paradewagen, zusammen wie bisher 14. Die zwei Limousinen werden Shuttles und halten 12 s am Hub (rechts c 114, links c 108). So kreist niemand mehr ohne Zweck. Der Regler 0 bis 6 bleibt.
- **Zweck:** Jeder Wagen hat einen Typ (Geschäft, Einkauf, Familie, Angeber) mit eigenen Gewichten, dazu Tank und Schmutz, die beim Fahren steigen: leer → Tankstelle, schmutzig → Waschstraße. Die letzten drei Ziele sind gesperrt. Gewählt wird nur, was vor Ablauf einer Runde (312 m) erreichbar ist.
- **Sichtbare Folge:** Neuer Hut nach der Boutique (bis zur Waschstraße), Becher an der Bar, Blitz und Pose am Fotostand.
- **Damen:** zwei Formen in je vier Farben, etwa ein Drittel der Besorger und der Parker am Hub. Lieben Hüte, Espresso, Foto, Spiegel.
- **Kinder:** Bis zu drei Mütter ziehen ein Kind auf ihrer eigenen Spur 3,4 m hinter sich her. Familien fahren nur vorwärts befahrbare Ziele (5 bis 11, 13, 14, 19 bis 23, 25, 26). Am Karussell hüpft das Kind auf den freien Platz und danach zurück.
- **Fußball:** 3 gegen 3 (je ein Torwart). Ein Feldspieler jagt den Ball von hinten, der andere bietet sich an. Schuss mit der Nase (Nicken), Banden prallen ab. Tor → Jubel (Hüpfen, Drehung) → Anstoß. Ball liegt 3 s: Der Nächste schießt. 25 s ohne Berührung: Anstoß. Bei 5 Toren neues Spiel. Posen kommen aus dem Code, keine Modelle.
- **Tankwart:** einer für beide Säulen. Ablauf: Gruß, Zapfen, Polieren, Verbeugung. Der Wagen fährt erst danach. Schmutziges Motorrad: Er dreht sich weg, wedelt mit dem Tuch, hängt die Pistole ein („Not here. You are dripping on the marble.“). Sauber: knappe Höflichkeit.
- **Schleuse:** Hebebühne pumpt den Container hoch, Türen auf, Stößel schiebt ihn aufs Band (Takt 7 s, Band 0,45 m/s), am Ende verschwindet er hinter einem Gummivorhang. Die Wracks blinzeln, zucken und rufen leise, ihre Augen folgen dem Motorrad. Schild „RENEWAL CENTER“.

### Modelle

**Neu `Blender/build_city_fun.py` → `CityFunModels.bytes`**, geladen direkt nach `HubModels`. Werkzeuge laden wie `build_hub.py` Zeile 23 bis 26, Fahrzeuge aus `build_vehicles.py` in eigenem Namensraum wie `garage()` in `build_hub.py`, aber ohne dessen Beschädigungen. Andere Skripte und `.bytes` bleiben unberührt.

**Regeln:** wie Abschnitt 4, mit einer Ausnahme: Bauten stehen fertig gedreht, **x = a und z = c** (Drehung 0 im Spiel). Böden mit Oberkante 0.03, Rand auf 0 abgeschrägt. Außenkante nirgends über |a| 43.0 (nur die Schleuse steht dahinter in der Nische). Namen höchstens 15 Zeichen samt `~`. Fernmodelle mit `thinned` (Anteil 0.16). Textfelder bleiben leer, dunkel (NIGHT) mit Goldrahmen. Stil: Marmor, Gold, sauber, teuer.

**Farbregel für `lady…` und `kid…`:** Der Lack ist reines Grün, Grundton (0.30, 0.80, 0.30), hell (0.45, 0.95, 0.45). Grün liegt damit mindestens 0.2 über Rot und Blau. Das Spiel färbt genau diese Flächen um. Sonst am Modell kein Grün, auch kein SAGE. Räder mit `disc_wheel` (sparsam) statt `wheel`.

#### Fahrzeuge (Front +z, Ursprung Boden Mitte)

| Id | Form | Maße x / y / z | Auge (x, y, z), Größe | Dreiecke nah / `~` |
|---|---|---|---|---|
| `ladyBelle` | rundes Coupé der 50er: geschwungene Kotflügel, schmale Taille, rote Lippen, Schönheitsfleck, cremefarbene Schleife mit Goldknoten (0.8 breit) hinten auf der Dachkante | ±1.02 / 1.45 / -2.15 bis 2.25 | (.58, .66, 2.05), .90 | 9 000 / 1 500 |
| `ladyMini` | kugeliger Kleinwagen, cremefarbene Punkte, Weißwandreifen, Lippen, Schleife seitlich am Dach (+x) | ±.95 / 1.65 / -1.75 bis 1.80 | (.54, .78, 1.62), 1.0 | 8 000 / 1 300 |
| `kidBug` | pausbäckiger Käfer, große runde Kotflügel, Propellermütze | ±.60 / 1.10 / ±1.05 | (.29, .52, .93), .74 | 3 000 / 480 |
| `kidVan` | Minibus mit Zahnlückenlächeln, Ranzen am Heck | ±.60 / 1.25 / ±1.05 | (.30, .62, .98), .74 | 3 000 / 480 |
| `kidRace` | Seifenkistenflitzer mit Startnummernfeld und Fahrradwimpel | ±.62 / .95 (Wimpel bis 1.5) / -1.10 bis 1.12 | (.30, .44, .98), .70 | 3 000 / 480 |
| `hostCar` | Tankwart: schmal, aufrecht, weinrote Livree mit Goldknöpfen, Schirmmütze, Fliege, Schnurrbart, ohne Arme. Schulter (±.56, .95, .25) | ±.60 / 1.80 / -.95 bis .98 | (.27, 1.12, .90), .62 | 5 500 / 900 |

Lampentöpfe wie bei `waiter_car` mit z = Auge - 0.07. Je Modell melden: Dachpunkt für Hut und Radio, Auspuffstelle.

#### Zubehör

| Id | Form, Ursprung | höchstens |
|---|---|---|
| `carLash` | 5 dicke, geschwungene Wimpernkeile, beidseitig sichtbar, Ursprung Augenmitte, sitzt auf der Lidkante von `erLuxLid` (x ±.20, y 0 bis .14, z .18 bis .42) | 120 |
| `carEye~`, `carLid~`, `erLuxLid~` | sparsame Fassungen der vorhandenen Teile, gleiche Maße, Ursprung und Farben | 120 / 140 / 140 |
| `hatSun`, `hatBow` | Sonnenhut mit Band (Ø 1.3, Höhe .4), Fascinator mit Feder (Ø .7, Höhe .6), Ursprung Auflage Mitte | 450 / 350 |
| `hostArm` | Arm in Livree mit weißem Handschuh, Ursprung Schulter, gestreckt nach +z, Länge .95, Radius .07. Für beide Seiten (wird gespiegelt) | 500 |
| `hostCloth` | Poliertuch .35 × .30, leicht gefaltet, Ursprung Griffpunkt | 60 |
| `pumpNozzle` | goldene Zapfpistole, Ursprung Griff, Rohr nach +z, .45 lang | 300 |
| `pumpHose` | Schlauchstück Radius .035, z 0 bis 1, ohne Deckel | 16 |

#### Tankstelle, Foto, Aussicht, Bar, Hüte

| Id | Inhalt (x, z ab Ursprung) | nah / `~` |
|---|---|---|
| `luxStation` | Boden x -6.3 bis 5.5, z ±8, helle Platten, Goldpfeile nach +z in den Spuren x -3.4 und 2.8. Insel x -.9 bis .3, z ±2.7, Höhe .15, darauf zwei beidseitige Zapfsäulen (x -.3, z ±1.1, Höhe 2.0, runde Goldköpfe, Pistolenhalter y 1.1 an x -.7 und .1), zwei schlanke Pfeiler (x -.3, z ±2.3, Radius .2). Dach x -5.3 bis 5.9, z ±5.2, Unterkante 4.6, Stärke .5, Lichtfelder unten, Goldkante, geschwungen. Shop x 5.6 bis 8.0, z ±4.6, Höhe 4.4, Glasfront nach -x mit Regalen. Textfeld an der Dachkante x -5.35, y 4.85, z ±2, .4 hoch | 7 000 / 1 200 |
| `photoStand` | Boden x ±5.3, z -4.9 bis 5.8. Drehscheibe Radius 2.5 flach bei (0, -1). Wand x ±4.3, z -5.5 bis -4.9, Höhe 4.4: Skyline, Lichtbögen, Krone. Schiene x ±2, z 5.5. Zwei Schirmleuchten (±3.0, 4.6), Höhe 2.6. **Frei bleiben** die Spuren x 3.5 bis 5.3 und x -5.3 bis -3.7. Textfeld y 3.7 an der Wand, Front +z, 3 × .5 | 2 500 / 500 |
| `photoCam` | Kamera auf Rollfuß, großes Objektiv nach -z, Blitz obenauf, Höhe 1.7 | 900 |
| `viewDeck` | Rampe x ±2.2, z 0 bis 7, y 0 auf 1.5, Plattform x ±3, z 7 bis 18.5, Oberkante 1.5, Goldgeländer 1.0 mit Glas an drei Seiten und an der Rampe, gemalter Halteplatz bei z 12.5, zwei Blumenschalen vorn außen. Keine Flächen unter der Plattform | 2 500 / 450 |
| `viewScope` | Münzfernrohr 1.4 hoch, Drehpunkt-Ursprung Fuß, Blick +z (Platz im Spiel (2.3, 1.5, 17.3)) | 450 |
| `espBar` | Boden x -5 bis 6.2, z ±4.4. Pavillon x -5 bis 3.6, z ±4.2, Höhe bis 5.5: riesige goldene Siebträgermaschine als Fassade nach +x. Ausgabefenster z ±.9, y 1.0 bis 2.1. Vordach bis x 6.2, Unterkante 2.8, ohne Stützen. Textfeld x 3.7, y 4.6, z ±1.8 | 4 000 / 700 |
| `espTray` | Serviertablett am Scherenarm, Ursprung Wand, 1.9 nach +x, Tablett .5 × .5 | 300 |
| `hatShop` | Boden x -5 bis 4.6, z ±4.8. Bau x -5 bis 3.8, z ±4.6, Höhe 5, rosé und gold, Schaufenster nach +x mit sechs Hüten auf Ständern, Markise, auf dem Dach ein Riesenhut mit Schleife (bis y 7.5). Textfeld x 3.9, y 4.3, z ±1.8 | 4 500 / 800 |

Espresso nutzt `erFuelCup` und `cafeSteam` weiter.

#### Kinder

| Id | Inhalt | nah / `~` |
|---|---|---|
| `kidRide` | Karussellsockel Radius 4.7, y 0 bis .3, Mittelsäule bis 3.4 | 1 200 / 250 |
| `kidRideTop` | dreht sich: Platte Radius 4.4 bei y .35, Dach wie Radkappe (y 3.4 bis 4.8), 5 Goldstangen. Plätze Radius 3.2, alle 72° ab +z, bleiben leer | 1 800 / 350 |
| `ballField` | Kunstrasen in zwei Blautönen (kein Grün) x ±5.3, z ±14.4, weiße Linien, Mittelkreis. Marmorbande ±5.5 / ±14.6, .5 hoch, .2 stark, Goldkante. Tornischen z ±13.6 bis ±14.5 | 1 200 / 300 |
| `ballGoal` | Tor 3.6 breit, 1.7 hoch, .9 tief, Ursprung Mitte Torlinie, Öffnung nach +z, Netz als wenige Stäbe | 450 |
| `playBall` | Ball Radius .32, Ursprung Mitte, weiß mit weinroten Feldern | 240 |
| `ballBoard` | Anzeigetafel, Mast 2.4, Tafel 2.2 × 1.0, Mitte y 2.9, Front +x bei x .12, leer | 200 |

#### Schleuse (Ursprung Nischenmitte)

| Id | Inhalt | nah / `~` |
|---|---|---|
| `lockHouse` | Gebäude x 2.0 bis 7.2, z ±7.4, Höhe 7.5, zwei Schlote bis 9.4, elegante Marmorfassade nach -x, Milchglas mit rotem Schein. Schleusenkammer offen: z 3.1 bis 6.1, y 1.0 bis 3.3, x 2.0 bis 5.0, innen dunkel, Schacht im Boden. Tisch mit Rollen x -.35 bis 2.0, z 3.1 bis 6.1, y 1.0. Glaszylinder für den Kolben (1.7, y 1.2 bis 4.6, z .5), Radius .5. Bandgestell x -2.65 bis -.35, z -7.2 bis 6.4, Oberkante .97. Portal x -3.0 bis 0, z -7.4 bis -4.6, y bis 3.3, Öffnung nach +z 2.5 × 1.9 ab y 1.0, innen schwarz, Gummistreifen. Geländer x -3.2, Höhe .9. Textfeld x 1.95, y 5.9, z ±3 | 5 500 / 900 |
| `lockBelt` | ein Meter Gurt mit Mitnehmer, x ±1.05, z 0 bis 1, y 0 (liegt auf 1.0), aneinanderreihbar | 30 |
| `lockLeaf` | Türblatt z 0 bis 1.5, y 0 bis 2.3, Stärke .12, Warnstreifen, wird gespiegelt | 120 |
| `lockPiston` | Kolben Radius .46, Höhe .5, Stange 2.2 nach oben | 120 |
| `lockCrate` | Container x ±1.1, z ±1.25, y 0 bis 1.5, oben offen, zur Seite -x nur 4 Gitterstäbe, sonst Blech mit Rost | 450 / 90 |
| `lockWreckA` | zwei gequetschte Autogesichter, Blick -x, Füllung x ±.98, z ±1.12, y .08 bis 1.5. Augen (-.98, .72, -.75) (-.98, .72, -.25) und (-.70, 1.28, .35) (-.70, 1.28, .80) | 2 600 / 420 |
| `lockWreckB` | Kleinwagen auf der Seite und einzelne Haube. Augen (-.98, .60, .30) (-.98, 1.05, .30) und einzeln (-.90, 1.20, -.65) | 2 600 / 420 |
| `wreckEye`, `wreckLid` | trübes Auge Radius .15, Iris nach +z, und Lidschale, Ursprung Augenmitte | 130 / 90 |

Basis der Wracks: `husk`, `dent` und `hub` aus `build_scrapyard.py`, danach ausdünnen.

#### Benzinbrunnen (ersetzt `fuelFountain`, das alte Modell bleibt ungenutzt)

| Id | Inhalt | höchstens |
|---|---|---|
| `fuelWell` | Becken wie `fuel_fountain` (Radius 5, Rand .4), Sockel Radius 1.5 bis y .9, darauf altmodische Zapfsäule 1.5 × 3.2 × 1.0 mit Uhr, Kugellampe bis 4.9. Vier rote Kanister mit Goldgriff bei 62°, 118°, 242°, 298° (ab +x Richtung +z), nach außen gekippt, Mündung Radius 2.05, y 2.0. Zwei Zapfpistolen an Schläuchen bei 90° und 270°, Mündung Radius 1.7, y 2.3, schräg nach oben. Unter y 1.6 nichts außerhalb Radius 2.0, dort baden Wagen. Dazu `~` mit 600 | 3 800 |
| `fuelPool` | Spiegel Radius 4.56 auf y .26, Ringwellen, bernsteinfarben | 300 |
| `fuelArc` | zäher Strahl aus dem Kanister: Ursprung Mündung, Ende (0, -1.74, 1.0), Radius .07 oben bis .12 unten, Wülste | 220 |
| `fuelSpurt` | Strahl aus der Pistole: Scheitel .5 über dem Ursprung, Ende (0, -2.1, 1.5), wird in der Höhe gestreckt (1 bis 2.6) | 260 |
| `fuelDrop`, `fuelRing`, `fuelPuddle` | Tropfen .12, Wellenring Radius 1 flach, Pfütze 1.6 × 1.1 mit Regenbogenrand | 40 / 64 / 90 |

**Dreiecke:** neue Bauten und Requisiten zusammen nah höchstens rund 65 000 (dank `~` stehen davon meist unter 30 000 im Bild). Die Fernaugen sparen je weiter entferntem Wagen rund 4 000, bei etwa 30 Wagen über 100 000. Ziel nach Plan 06: nicht mehr als heute.

### Code (Teil 2)

| Datei | Änderung |
|---|---|
| `World/Fernlicht.CityPlaces.cs` (neu) | Foto, Aussicht, Bar, Hüte, Brunnen: Zeichnen mit Fernmodell, feste Teile, Klang, Seite „City Places“ |
| `World/Fernlicht.FuelStation.cs` (neu) | Tankstelle, Tankwart (Zustände im Simulationsschritt), Verhalten zum Motorrad, Seite „Fuel Station“ |
| `World/Fernlicht.CityKids.cs` (neu) | Damen, Kinder, Farben über `Repaint`, Nachfahren, Karussell, Seite „City Kids“ |
| `World/Fernlicht.KidsFootball.cs` (neu) | Ballphysik, Spieler, Tore, Anstoß, Tafel über `SignText`, Seite „Kids Football“ |
| `World/Fernlicht.ScrapLock.cs` (neu) | Takt, Band, Wracks, Rufe, Seite „Scrap Lock“ |
| `World/Fernlicht.CarErrands.cs` | `MaxErrands` 12, Vorfahrt für die Längsstraße beim Kreuzen, Ziele 19 bis 26, `GoalWeight` (heute gilt alles ab 15 als Hub-Bucht), Zweck, Typ, Sperrliste, Rundenlimit, Neigung aus der Steigung des Wegs |
| `World/Fernlicht.HardBraking.cs` | Abstand auch zu nachfahrenden Kindern, Halt der Limousinen |
| `World/Fernlicht.CarPlanet.cs`, `Snobs.cs`, `Audio/Fernlicht.CityRadio.cs`, `CityLife.cs` | `BodyOf`, Fernaugen, Wimpern, `Luxury` für Damen, Dachpunkt, Auspuffstelle |
| `World/Fernlicht.CityHub.cs`, `Story/Fernlicht.City.cs` | Höhe der neuen Böden in `CityRise`, feste Teile, Damen in den Buchten, Brunnen ohne kreisende Wagen |
| `Story/Fernlicht.DrakeStyles.cs` | `Repainted`: `lady…`, `kid…`, `fuelPool`, `fuelArc`, `fuelSpurt`, `fuelDrop` |
| `Fernlicht.cs`, `UI/Fernlicht.Texts.cs`, `Debug/Fernlicht.DebugChapters.cs`, `Debug/Fernlicht.StageTuning.cs` | `CityFunModels`, Texte, fünf Seiten, `cityParade` Vorgabe 2 |

**Regler:** Fahrzeuganzahl, Häufigkeit und Aufenthalt je Ziel, Fahrtempo, Shuttle-Halt. Anteil Damen und Kinder, Stimmen (Lautstärke, Höhe), Wimpern. Schussstärke, Balltempo, Feldgröße (0.7 bis 1), Jubeldauer, Klänge. Pumptakt, Bandtempo (Abstand mindestens 2,9 m), Zuckstärke, Rufe, Hörweite. Strahlhöhe, Menge, Farbe, Zähigkeit, Plätschern. Tankdauer, Grußtexte, Klänge, Licht.

**Prüfungen:** neu `FernHolo.CityPlaces` (Wege frei, jedes Ziel besucht, Schleuse ohne Lücke, Tankwart bedient und weist ab, Bilder), `FernHolo.Football` (5 Minuten: Ball im Feld, mehrere Tore, niemand steht über 10 s) und `FernHolo.CityWatch` (5 Minuten: keine volle Runde ohne Halt, kein Ziel doppelt, kein fremdes Motorrad gezeichnet, Dreiecke und Bildzeit). Anpassen: `Hub` (Nische Ost jetzt bis a 47, zwei Limousinen), `HubTraffic`, `CarLife`, `CityLife`, `Routine`, `Stage`, `DebugGroups`.
