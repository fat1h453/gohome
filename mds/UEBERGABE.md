# Übergabe · Einbau der Stadtmodelle (25 bis 29)

Stand 31.12.2026. Die Modelle sind gebaut (`Blender/build_city_life.py`, `CityLifeModels.bytes`), **aber noch nirgends im C# eingebunden** und nicht im Spiel geprüft. Nach dem Einbau diese Datei löschen.

## Zuerst

- `"CityLifeModels"` in die Ladeliste in `Fernlicht.cs` (z. B. hinter `ErrandModels`). Neue Namen, nichts wird überschrieben.
- `build_city_life.py` und die Ressource in [[ENTWICKLER]] Abschnitt 4 nachtragen.

## 28 · Stadtumgebung

- Gleichnamig überarbeitet, wirkt schon ohne Code: `cityCore`, `cityCore~`, `washArch`, `boutique`, `parkTower`, `tyreSalon`, `villaGarage`, `richTowerA/B/C`, `erVilla`.
- Neu zu zeichnen: `cityDetail0/1/2`, gleiche Matrix wie `cityCore`, nur Nahbereich. Detaildichte = Zahl der Lagen (0 bis 3).
- Laternen-Lichtpunkte: x ±32,9, z = 9 + 10·k (k 0 bis 15); oben y 4,9, seitlich y 4,25 bei z ±0,74. Dort `DrawGlow` mit Reglern Stärke und Farbe.
- **Bildzeit messen:** `cityCore` hat 165k statt 48k Dreiecke und ist immer ganz sichtbar. Sparen: zuerst `cityDetail2` weglassen, dann `small_car` in `build_highway.py` vereinfachen.
- Vorher-Nachher-Bilder aus dem Spiel fehlen.

## 25 · Auspuff

- `exhaustFlameA/B`: Ursprung Rohrmündung, 1 m nach −z, abwechselnd zeichnen, Länge über Skala z, an die Blitzlicht-Option koppeln.
- `exhaustPuff`: Ursprung Mitte.

## 26 · Radio

- `radioBody` (0,43 × 0,21 × 0,16 m, Ursprung unten Mitte, Front +z), `radioKnob` bei (0,150/0,062/0,080) dreht um z, `radioNeedle` bei (0,075/0,128/0,0795) wandert in x um höchstens ±0,085.

## 27 · Bremsen

- `tyreSmokeA/B/C` (Ursprung Mitte). Der Shader kennt keine Deckkraft: durch Schrumpfen ausblenden.
- `brakeMark0..3`: 1 m lang, 0,22 breit, plan bei y 0,014, in z reihbar, 0 frisch bis 3 fast weg. Motorrad x-Skala 0,7. `skidMark` bleibt für den Burnout.
- `rubberCrumbA/B`.

## 29 · Luftverkehr (Blick +z)

- `policeHeli`, `newsHeli` (+ `~`-Fernmodelle, Kufen y 0) mit `DrawLiveCar`.
- `heliRotor` (0/2,72/−0,10) um y, `heliTail` (0,16/1,98/−4,10) um x.
- `policeLight`: Gelenk (0/0,50/1,30), strahlt +z; Lichtkegel und Blaulicht (±0,34/2,2/0,3) per `DrawGlow`.
- `newsCamera`: Gelenk (0/0,50/1,42), Objektiv +z.
- `zeppelin` (19,7 m, Ursprung Hüllenmitte, unten −4,05), `zepProp` (±2,55/−2,55/−1,62) um z, immer genau eins von `zepAdA/B/C` mit gleicher Matrix.
- `BodyOf` ergänzen (sonst Sportwagen-Augen): `policeHeli` `LiveBody(.42f, 1.06f, 1.62f, .95f)`, `newsHeli` `(.46f, 1.02f, 1.78f, .95f)`, `zeppelin` `(1.25f, .35f, 8.05f, 2.6f)`.
- Flughöhe: Türme (|x| 36 bis 65) reichen bis 67 m, Palast (z 170 bis 198) bis 60 m. Überall ab 75 m, tiefer nur über der Allee (|x| < 28, z < 160); Zeppelin dort 4 m Rand.
