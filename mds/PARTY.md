# Party · Konzept und Modelle zu KI-Plan 07

Stand 01.01.2027. Auftrag: [[KI-PLAN-07]], Stadt: [[STADTPLAN]]. Teil 1 (Analyse, Konzept, Modellliste). Spielcode und Modelle sind noch unverändert.

## 1 · Befund

- **Party, Rich Girl, Champagner und Streichel-Szene gibt es nicht.** Weder im Quellcode noch in den Blender-Skripten noch im Git-Verlauf aller lokal vorhandenen Zweige. Sie standen nur als Auftrag im früheren KI-PLAN-09 „Party über dem Aufzug“ (Commit `0b8d263`), der mit `7070aa6` ersetzt wurde, bevor ihn jemand umsetzte. Auch „nach Champagner etwas sauberer (bereits umgesetzt)“ trifft nicht zu. **Alles hier ist Neubau.**
- **Ort vorhanden:** Der Aufzug führt auf das leere Aussichtsdeck `skyDeck` (a 12 bis 32, c 196 bis 216, Höhe 12.5). Der Türsteher lässt nur mit `bikeWashed` hinauf.
- **Waschstraße** (`TickWash` in `Story/Fernlicht.PlanetStory.cs`): setzt `bikeWashed`, dann Spiegelszene mit vier Freudenhüpfern (`JoyLift`) und dem Text „Now I can jump. Press A!“. Der Schmutz verschwindet ganz.
- **Sprung** (`BikeJump`): hängt nur an `bikeWashed`. A springt, X bremst hinten (`BikeSlides`). Gespeichert sind nur `fernlicht.bikeWashed` und `fernlicht.barrierBroken`.
- **Lidstufen** (`Story/Fernlicht.RideGaze.cs`): `bikePride` 0 schmutzig, `prideCheer` .45 angefahren, 1 gewaschen. Lider -34°, -12°, 7°.
- **Wiederverwendbar:** `hostCar` mit `hostArm`, `ladyBelle#…`, `ladyMini#…`, `luxCar`, `sportCar`, `fuelDrop`, `foam`, `carEye`, `DrawGlow`, `SignText`, `MakeClip`.

## 2 · Festlegungen

- **Sauberkeit wird ein Wert** `bikeClean` (0 bis 1), den auch 08 (sinkt im Rennen) und 09 (Spezialwäsche) nutzen. `bikeWashed` bleibt für Türsteher, Aufzug und Tankwart.

| Stufe | `bikeClean` | Lid | Restschmutz |
|---|---|---|---|
| schmutzig | 0 (angefahren zählt für den Blick .25) | -34° | 100 % |
| gewaschen | .5 | -12° | 30 % |
| **Champagner (mittlere der drei sauberen Stufen)** | .75 | -2° | 10 % |
| Spezialwäsche (Plan 09) | 1 | 7° | 0 % |

- **Folge:** Nur gewaschen ist das Motorrad künftig etwas weniger arrogant und nicht mehr makellos. Sonst wäre „nach Champagner sauberer“ nicht sichtbar, denn hinauf kommt man nur gewaschen. Alle Werte sind Regler.
- **Reihenfolge:** Streicheln → Augen auf → Aufsprung → die Landung rüttelt den Kanister → Knall → Benzin spritzt → sauberer → Sprung frei.
- **Kein Eimer zu holen:** Der Kellner bringt den Kanister. Das war im alten Plan anders, ist im neuen nicht verlangt.
- **Kein Pool:** stand nur im alten Plan.
- **Speicherstand:** neu `fernlicht.bikeJumps` und `fernlicht.bikeClean`. Fehlt `bikeJumps`, gilt der Wert von `bikeWashed`: Alte Stände behalten den Sprung und gelten als Champagner-Stufe.

## 3 · Lageplan

Deckmaß (x, z) in Metern ab Deckmitte, Oberkante y 0: a = 22 + x, c = 206 + z, Höhe 12.5. Drehung wie im Spiel: 0 = Blick nach +z, 90 = nach +x. Befahrbar ±9.58, Zugang vom Aufzug bei x ±2, z -10.

```
 z 9.6 ┌────────────────────────────┐
       │      DJ (-2.2,8.7)    Tanzfläche
       │      Pult (-2.2,7.1)   (6.2,6.2) R 3.2
       │ Kellner              ·Kamera (1.5,5.1)
       │ (-6.2,4.4)  (-1.7,2.9)     │
       │ Bar         ● Halt (0,1) ◄ Rich Girl (2.75,1.62)
       │ (-8.15,-1)  Gäste          │
       │             (-4,-.9)       Smoking B (6.6,-2.5)
       │             (-4,-3.6)      Smoking A (6.4,-7)
 z -10 └──────────┤ Aufzug ├────────┘
```

| Ort | Mitte (x, z) | Drehung | fester Block, halbe Maße |
|---|---|---|---|
| Haltemarke | (0, 1) | 0 | keiner |
| Rich Girl | (2.75, 1.62), Nase bei x .95 | -90 | (2.73, 1.62) 1.78 × .98 |
| Kellner (`hostCar`) | wartet (-6.2, 4.4), bringt (-1.7, 2.9) | 90, dort 125 | bewegt, .6 × .95 |
| Bar | (-8.15, -1) | 0 | 1.5 × 4 |
| Barkeeper (`hostCar`) | (-8.15, -1) | 90 | in der Bar |
| Gäste an der Bar (`ladyBelle#1`, `sportCar`) | (-4, -3.6), (-4, -.9) | -90 | je 2.3 × 1.05 |
| Smokinggäste (`luxCar`, `superCar`) | A (6.4, -7), B (6.6, -2.5) | -35, -60 | 2.2 × 2.5, 2.55 × 2.1 |
| Pult, DJ (`hostCar` mit `djPhones`) | (-2.2, 7.1), (-2.2, 8.7) | 180 | 1.9 × .4, .6 × 1 |
| Tänzerinnen (`ladyMini#2`, `ladyBelle#3`) | (5, 7.6), (7.5, 4.3) | frei drehend | Kreis 2.1 |

Abstand Motorrad zu Rich Girl: .5 m zwischen Lenkerende und Nase. Links bleibt zwischen Gästen und Motorrad 1.3 m frei. Die Wagen sind mit ihren echten Modellmaßen gegeneinander geprüft: keine Überschneidung.

## 4 · Ablauf

**Betreten:** Gäste schauen her, lachen leise, die Musik dumpft kurz ab. Rich Girl ist durch Pink, lange Haare und einen Lichtkegel sofort zu erkennen.

**Auslöser:** auf der Haltemarke (±.9, ±1.3 m, unter 1 m/s, Drehung unter 35°) X oder E. Ohne Eingabe startet es nach 3 s Stehen von selbst. Leere Texte blockieren nichts. Erneut X springt ans Ende und setzt alles wie nach vollem Ablauf.

| s | Bild | Kamera |
|---|---|---|
| 0 | Motorrad gleitet in .6 s auf (0, 1), Drehung 0. Sie mustert es: Kopf hoch, Lider halb, Blick von oben. „Ugh. How... authentic.“ | 1: Nahaufnahme (-.9, 1.25, 3.4) auf ihre Augen (1.1, .95, 1.62) |
| 1.8 | Der rechte Wischer fährt aus, der Kellner rollt los | gleitet zu 2 |
| 2.8 | **Berührung:** Augen springen auf (`bikeEyeWide`), leises Quietschen, drei Striche über den Lampenhelm (3.2 s) | 2: Seitlich zum Wischer |
| 4.2 | **Aufsprung** .45 m, danach ein kleiner Hüpfer. Der Wischer bleibt am Helm, denn sein Ziel hängt am Motorrad | 2 |
| 6.2 | Der Kanister zittert, der Wischer fährt ein | 2 |
| 7.0 | **Knall:** Korken fliegt im Bogen, Schaum und Benzintropfen treffen das Motorrad (1.6 s). `bikeClean` steigt, `bikeJumps` = wahr, beides sofort | 2, kurzer Ruck |
| 8.8 | „Hm. Almost presentable.“ Augen wieder normal, Stufe Champagner | 2 |
| 10.5 | frei, Hinweis „A jump“ (Tastatur: Space) | Verfolger |

- **Kamera 2:** blickt auf den Berührpunkt (.2, 1.15, 1.62), Abstand 3.7, Höhe 1.5, Winkel 22° von der Motorradnase zum Rich Girl hin, also bei (1.5, 1.5, 5.1). Sie sieht das Auge von vorn, den Wischer von der Seite, rechts ihr Gesicht, links den Kellner. Reduzierte Bewegung: kein Ruck, Hüpfer × .25. Ohne Blitzlicht kein Leuchten beim Knall.
- **Danach** schaut sie weg. Die Szene wiederholt sich nicht, die Party läuft weiter.

## 5 · Modelle

**Neu `Blender/build_party.py` → `PartyModels.bytes`.** Laden wie `build_city_fun.py`, indem dessen Text bis zur Zeile `SOLID = ` ausgeführt wird (gibt `shell`, `auto`, `pot`, `lips`, `bow`, `guard`, `rim`, `disc_wheel`, `Plain`, `FAR`, Palette). Die übrigen Skripte und `.bytes` bleiben unberührt.

**Regeln:** x rechts, y oben, z vorne, Meter, Ursprung am Boden in der Mitte, falls nichts anderes dasteht. Namen höchstens 15 Zeichen samt `~`. Wo zwei Grenzen stehen, gibt es ein Fernmodell `~`, mit `FAR` gröber gebaut, nicht reduziert. Vertexfarben, flache Muster nebeneinander statt gestapelt. Keine Schrift. Stil: Marmor, Gold, Weinrot, Nachtblau, Bernstein für Benzin.

### A · Getränke (Punkt 16)

Erkennbar Benzinkanister: Kastenform mit schräger Schulter, Tragegriff und eingeprägtem X auf beiden Seiten. Nirgends eine runde Glasflasche.

| Id | Form und Maße | Dreiecke |
|---|---|---|
| `champCan` | Edler Kanister: Körper x ±.21, y 0 bis .54, z ±.10, Lack tief Weinrot bis Schwarz, X-Prägung und Kanten gold, zwei geschwungene Goldgriffe. Aus der Mitte wächst ein Champagnerhals y .54 bis .84 (Radius .05 auf .035) mit Goldfolie. Emblem: goldene Zapfsäule mit Krone. Mündung genau (0, .84, 0), offen | 1 400 / 220 |
| `champCork` | Verschluss: Pilzkorken, oben wie ein goldener Tankdeckel geriffelt, Drahtkorb. Ursprung Unterseite, Höhe .10, Radius .05 | 220 |
| `champFoam` | Schaumfontäne: Ursprung Mündung, y 0 bis 1, Radius .04 unten, .26 oben, wolkig, creme bis bernstein. Spiel streckt y | 300 |
| `champBlob` | Schaumflocke, Radius .12, Ursprung Mitte | 60 |
| `champBucket` | Kühler: goldene Felge als Eimer, Radius .32, Höhe .40, sichtbare Eiswürfel. Mitte frei für `champCan` (Loch x ±.23, z ±.12, Boden y .10) | 900 / 150 |
| `canGlass` | Krug: kleiner Kristallkanister x ±.08, y 0 bis .20, z ±.045, Griff +x, bernstein gefüllt mit hellem Rand | 260 |
| `canFlute` | Sektglas: Miniaturkanister x ±.045, z ±.03 auf Stiel und Fuß (Radius .055), Höhe .30, bernstein gefüllt | 220 |
| `canMini` | Trinkkanister .16 × .22 × .07, rot oder gold lackiert, Griff, kurzer Trinkhalm | 180 |
| `canTray` | Goldtablett Radius .38 mit zwei `canFlute`, zwei `canGlass`, zwei `canMini`, Ursprung Unterseite | 1 300 / 200 |

### B · Rich Girl (Punkt 31)

Auf `lady_mini` aufbauen, aber eindeutig anders: knallpink mit Roségold, keine Punkte, keine Schleife.

| Id | Form und Maße | Dreiecke |
|---|---|---|
| `richGirl` | Karosserie **ohne Räder**, x ±.95, y bis 1.65, z -1.75 bis 1.80. Radhäuser vorne so tief geschlossen, dass beim Anheben um 8° (Drehpunkt (0, .33, -1.04)) kein Loch sichtbar wird. Augenplätze wie `ladyMini` (±.54, .78, 1.62), Größe 1, Lampentöpfe mit Goldring. **Mund:** geschlossen, knappes einseitiges Lächeln, rechter Winkel leicht hoch, glänzend pink. **Brauen:** schmal, auf dem Lack über den Lampen, die linke (-x) deutlich höher. Wangenrouge, Perlenohrringe an den Spiegeln, kleines Diadem. Lange blonde Strähnen vom Dach beidseits der Scheibe bis y .75, freie Sicht durch die Frontscheibe. Wischergelenke auf goldenen Sockeln, Gelenkpunkte genau (±.28, 1.07, 1.02) | 11 000 / 1 800 |
| `girlHair` | Lange Lockenmähne, Ursprung am Dachansatz (im Wagen (0, 1.48, -.45)), fällt nach hinten bis z -1.55 und y -.95 (relativ), x ±.62. Schwingt ±8° um x und z ohne Lücke am Ansatz, mit Goldspange | 2 200 / 350 |
| `girlWheel` | Rad, Ursprung Nabe, Achse x, Außenseite +x, Radius .33, Breite ±.125, Weißwand, Strassfelge. Plätze (±.775, .33, 1.02 und -1.04) | 500 / 90 |
| `girlLid` | Oberlid nach `lux_lid` in `build_errands.py`: gleiche Radien .208/.217, Ursprung Augenmitte, 0° = halb gesenkt, 70° = zu. Pinkfarbener Lidschatten, dicker Lidstrich, lange geschwungene Wimpern. Links und rechts gleich | 1 400 / 160 |
| `girlRod` | Teleskopstange z 0 bis 1, Radius .020 auf .016, chrom, ohne Deckel. Spiel streckt z | 40 |
| `girlJoint` | Goldkugel Radius .032 | 60 |
| `girlBlade` | Wischerblatt .62 lang entlang z (±.31), Ursprung Halter Mitte oben, weiche Gummilippe unten bei y -.07, Halter gold, Lippe pink | 180 |

### C · Augen des Motorrads (Punkt 17)

| Id | Form | Dreiecke |
|---|---|---|
| `bikeEyeWide` | wie `bikeEyeball` in `build_planet.py` (Radius .2), aber Schwarz nur bis 36° statt 54°, danach Weiß, Glanzlichter größer | wie Original |
| `bikeIrisWide` | wie `bikeIris` (Radius .2025, grau, Spiel färbt lila), Pupille 0 bis 11°, Ring bis 38° | wie Original |

Das Lid dreht das Spiel dabei auf -80°, es verschwindet im Helm. Die Augengröße wächst höchstens auf 1.18, sonst stößt das Auge an den Schirm.

### D · Deck und Gäste

| Id | Form und Maße | Dreiecke |
|---|---|---|
| `partyDeck` | **ersetzt `skyDeck`** (bleibt ungenutzt in `PlanetModels`). Gleiche Platte 20 × 20, Oberkante y 0, Unterbau bis -2.2, gleiches Geländer und dieselbe Lücke x ±2.5 bei z -9.86. Statt Hubschrauber- und Flugzeugfeld: dunkler Marmor mit Goldadern, weinroter Läufer x ±1.2 von z -10 bis -.6, Goldrosette Radius 1.3 um (0, 1) mit Pfeil nach +z. Am Geländer Lichtergirlande y 1.3 bis 2.4, vorn zwischen x ±3 keine. Alle Muster höchstens .01 über y 0 | 5 000 / 800 |
| `partyBar` | Ursprung Barmitte. Theke x 1.10 bis 1.45, z ±4, Höhe 1.0, Front Goldlamellen mit Licht. Regal x -1.50 bis -1.20, Höhe 2.7, hinterleuchtet, darin rund 20 vereinfachte Edelkanister. Gang dazwischen leer (x -1.20 bis 1.10, dort steht der 1.93 lange Barkeeper). Auf der Theke bei z -2.8 eine Pyramide aus zehn Trinkkanistern, bei z 2.9 freier Platz Radius .35 für `champBucket`. Dachkante y 2.9 über dem Regal, nichts über der Theke | 5 500 / 900 |
| `partyFloor` | Tanzfläche: Rahmen und Goldrand 6.4 × 6.4, zwei Masten in den Ecken (-3, 3) und (3, -3), dazwischen ein Bogen mit Aufhängung genau (0, 4.0, 0). Auf y .01 kein Feld, das füllen die Kacheln | 900 / 200 |
| `partyTilesA`, `partyTilesB` | Schachbrett 6 × 6 Felder zu je 1 m, A und B ergänzen sich, x und z ±3, y .01, reines Weißgrau (.9), das Spiel färbt | je 40 |
| `partyBall` | Discokugel Radius .45, Spiegelfelder in drei Silbertönen, Ursprung Mitte, Stiel bis y .7 | 700 / 120 |
| `partyDesk` | Ursprung Pultmitte. Pult x ±1.3, z ±.35, Höhe 1.05, zwei Plattenteller aus Felgen bei (±.6, 1.05, 0), Mischpult mit Zapfsäulenuhren, Schauseite -z mit Lichtbalken. Boxentürme x ±(1.35 bis 1.9), Höhe 1.9, Membranen aus Reifen | 2 600 / 420 |
| `djPhones` | Kopfhörer für `hostCar`: Muscheln an (±.38, 1.28, .06), Bügel über die Mütze bis y 1.83. Ursprung wie `hostCar` | 300 |
| `tuxBow` | Fliege, .46 breit, Ursprung Rückseite Mitte, Schauseite +z, schwarz mit Goldknoten | 160 |
| `tuxHat` | Zylinder Höhe .42, Krempe Radius .38, Ursprung Auflage Mitte | 220 |

**Melden:** Maße und Dreiecke aller Teile. Für `luxCar` und `superCar` je den Platz der Fliege (Nase, mittig unter den Augen) und des Zylinders (Dach). Für `bikeSteer` per Strahl zwei Punkte samt Normalen auf der Oberfläche: Helmseite nahe (.24, 1.06, .60) und Schirmoberseite nahe (.10, 1.26, .70). Dort streicht der Wischer entlang.

**Kontrollbilder:** Rich Girl von vorn und schräg bei Kopf 0°, 5° und 8° mit Augen (`carEye` in den Lampen) und `girlLid` bei 8°. Alle Getränke nebeneinander. Motorrad mit weiten Augen. Ganzes Deck von oben.

**Summe:** neue Teile nah höchstens rund 36 000.

## 6 · Code (Teil 2)

| Datei | Änderung |
|---|---|
| `World/Fernlicht.Party.cs` (neu) | Lage, Gäste, Tanz (Hüpfen und Drehen, Räder bleiben sonst am Boden), DJ, Bar, Musik und Bass über `MakeClip`, feste Teile `PartySolids`, Seite „Party“. Gezeichnet und gerechnet nur bei `onDeck` oder im Aufzug, von unten nur Deck, Kugel und Licht |
| `Story/Fernlicht.RichGirl.cs` (neu) | Ablauf `girlClock` im Simulationsschritt, eigenes Zeichnen (Karosserie um die Hinterachse angehoben, Räder getrennt, Lider, Wischer als zwei gestreckte Stangen mit Gelenk), Kellner, Knall, Tropfen, Kamera, Überspringen, Seite „Rich Girl“ |
| `Story/Fernlicht.PlanetStory.cs` | `bikeJumps`, `bikeClean`, Speichern, Laden mit Übernahme alter Stände, `CalmPlanet`. `BikeJump`, `BikeSlides` hängen an `bikeJumps`, `BikeBusy` auch an der Szene. Wäsche ohne Hüpfer, `JoyLift` gehört jetzt dem Aufsprung |
| `Core/Fernlicht.Save.cs` | beide Schlüssel in `SessionKeys` |
| `Story/Fernlicht.RideGaze.cs` | `bikePride` folgt `bikeClean`, vierter Lidwert `prideChampagneLid` |
| `World/Fernlicht.Planet.cs` | `Dirt` nach `bikeClean`, `partyDeck` statt `skyDeck`, weite Augen |
| `Story/Fernlicht.City.cs` | `CityFree` auf dem Deck mit `PartySolids`, `TickParty` |
| `Story/Fernlicht.Motorbike.cs`, `BikeCamera.cs` | zwei Einstellungen der Szene (`bikeShot` 4 und 5, weicher Übergang), Hinweis nach `bikeJumps` |
| `Fernlicht.cs` | `PartyModels` nach `CityFunModels`, Sprungtaste nach Regler |
| `UI/Fernlicht.Texts.cs`, `Debug/Fernlicht.DebugChapters.cs`, `Debug/Fernlicht.DebugMenu.cs` | Texte, zwei Seiten unter „City life“, Knöpfe „Start scene“, „Pop the cork“, „Reset jump“ |

- **Taste X:** ist nach der Freischaltung auch Hinterradbremse. Im Stand hat sie dort keine Wirkung, es gibt keinen Konflikt. `use` wird beim Auslösen verbraucht.
- **Sprungtaste:** Regler 0 = A (Vorgabe), 1 = RB. Y (Statistik), B und X sind belegt.
- **Texte:** `girl.look`, `girl.pet`, `girl.after`, `girl.idle0` bis `2`, `party.guest0` bis `3`, `party.prompt`, `bike.jumpPad`, `bike.jumpKeys`. `bike.thanks3` ohne Sprunghinweis. Bestehende Schlüssel `bike.washedPad`, `bike.washedKeys` gelten nach der Freischaltung.

**Regler „Rich Girl“:** Lidstellung (8°), Kopfwinkel (5°), Haarschwung. Kamera: Abstand 3.7, Höhe 1.5, Winkel 22°. Streicheldauer 3.2 s, Anzahl Striche, Augengröße 1.18, Zeitpunkt des Aufsprungs (1.4 s nach der Berührung), Höhe .45, Hüpfer. Automatischer Start nach 3 s. Knallstärke, Spritzmenge, Schaumdauer, Korkenflug, Lautstärken für Knall, Zischen, Quietschen. **„Party“:** Gäste je Art, Musik, Takt, Lichtfarben und Tempo, Blickreichweite, Lachen. **Vorhanden, erweitert:** Sprungkraft, Sprungpause, Sprungtaste (Seite „Highway“), Sauberkeit, Restschmutz und Lid je Stufe („Ride Gaze“).

**Prüfungen:** neu `FernHolo.Party`:

- kein Sprung vor der Wäsche, nach der Wäsche und vor dem Knall, danach mit A
- Übernahme alter Stände (`bikeWashed` ohne neuen Schlüssel), neuer Stand ohne Szene, Abbruch mitten in der Szene
- Auslösen per Taste, automatisch, mit leeren Texten, Überspringen
- Berührpunkt und Auge gleichzeitig im Bild und unverdeckt (Strahl von der Kamera), Wischer höchstens 3 cm vom Helm, auch im Aufsprung
- alle festen Teile frei von Haltemarke und Weg, Rückfahrt in den Aufzug möglich
- Dreiecke und CPU-Zeit auf dem Deck, Bilder 1280 × 800: Nahaufnahme, Berührung, Aufsprung, Knall, Totale, vier Sauberkeitsstufen

Anpassen: `Planet` (Prüfung 07: Sprung), `Gaze` (Stufen), `Stage`, `Routine`, `CityPlaces`, `Hub`, `CityLife` (setzen `bikeWashed`, Flugrouten gegen den Bogen, 4.5 m über dem Deck). Dazu `DebugGroups`, `FernReload.Run`.

**Schnittstelle für 08 und 09:** `bikeJumps` (Einlass der Arena prüft einen echten Sprung), `bikeClean` (sinkt je Pfütze, 1 nach der Spezialwäsche).

## KD-Abgleich

FernHolo.Party in Unity 6000.3.10f1 mit 92 erfolgreichen Prüfungen. Knallpegel reduziert. Bei ausbleibendem Fotobild läuft die Wäsche nach einer Wartefrist weiter. Im Spiegel zum Weiterfahren Gas lösen und erneut drücken. Wischerabstand im Test höchstens 0,2 cm. Hardware-Abnahme am Steam Deck offen.
