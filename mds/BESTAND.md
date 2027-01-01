---
tags:
  - dokumentation
  - go-home
beschreibung: Architektur und Quellstand
---

# Go Home · Was der Unity-Quellstand bereits mitbringt

**28.12.2026 · Quellstand.** Die Übersicht beschreibt den Code und die Ressourcen der vier Kapitel. Prüfergebnisse stehen in [[BUGFIXES|BUGFIXES.md]]. Einstieg über [[CLAUDE|CLAUDE.md]].

## Aktueller Paketstand · 01.01.2027

**Stadt und Party.** Der Musikloop läuft während der aktiven Stadtfahrt. Seine Lautstärke hängt vom Abstand zum Schacht und von der Kabinenhöhe ab. Tanz, Pool, Licht und Clown folgen Musik oder Spielzeit. Erst auf dem Deck laufen Begrüßung und Interaktionen. Beim Verlassen verfallen Eimer und laufende Übergabe. Die erreichten Lackstufen bleiben erhalten.

**Grafik.** Die sieben Einstellungen aus [[Debugmenu#Erweiterte Grafik im Pausenmenü]] gelten pro Gerät. Das Spiel speichert sie unabhängig vom Terminal. Die gewählte Bewegungsunschärfe ruht bei reduzierter Bewegung. Der Spiegelvergleich der Waschstraße bleibt bei deaktivierten Umgebungsspiegeln verfügbar.

**Intro.** Die drei Antriebsarten verwenden dieselbe Düsenform. Im All treiben ein Triebwerk mit Schaufelrad und ein gewölbtes Rumpfstück mit Bullauge vorbei. Vor dem entscheidenden Schuss stellt der Roboter das Feuer ein und hebt seinen Rücken in die Flugbahn. Bei der Bruchlandung umfasst er die geschlossene Kabine. Die Kamera zeigt anschließend, wo die beiden Speicherobjekte landen.

## Spielreihenfolge und Änderungsgrenzen

| Abschnitt | Ausgangspunkt | Änderung im Projekt |
|---|---|---|
| Absturz und Dschungel | Zufallswelt mit festem Seed, Heimbiom am Wrack, Schlafen, Kämpfen, Känguru mit dem Seil, Gorillarettung und friedliche Tiere | [[KI-PLAN|1]] · Derselbe Affe untersucht ab dem Frieden das Wrack. |
| Erste Antenne | Eisbanane für den Gorilla, Eisarme gegen den Jeti, Antenne am Rucksack, automatischer Ruf des Erddrachen und Lichtring zur Burg | Erster Ruf und ursprüngliche Wartezeit bleiben erhalten. |
| Holzburg | Ein Angriff auf das Königspaar führt zum Wurf, der grüne Drache fängt die Figur. Der Inuit reitet den Eisdrachen. | Kapitel 2 · Gewitter, Antennenbruch und misslungener Rettungsgriff während des Flugs. |
| Wasser und Gorillas | Absturz, versinkende Drachen, Schwimmen mit den Sprungstiefeln, Riff, Kugelfisch, Koalas, Gorillas, Tempel, Schlüssel und UFO | Ablauf erhalten. Der Tod des grünen Drachen sperrt seine spätere Wiederkehr. |
| Zweiter Burgbesuch | Der Inuit sitzt in der Eiszelle. Ein Troll bewacht den lebenden Schild. Der König kann die Figur fortstoßen. | [[KI-PLAN|1]] · Der ausgeknockte Troll behält seine Lage über Ortswechsel hinweg. |
| Magnet und Heimkehr | Schild lenkt Magie zur Elster, Magnet haftet am Panzer. Das UFO kracht ins Iglu. Ohne Magnet kann das UFO für eine Rückkehr warten. | Der Magnet löst erst am Entwickler den einmaligen Aufbau links aus. |
| Diamant | Magnetanalyse, drei Teile, vierter Fund, Labor und Präsentation sind vorhanden. | Kapitel 3 · Nach dem Einstecken die Suche nach Ersatzfunk freigeben. |
| Wüste | Rotierendes Wüstenplateau, Schlucht, Greifhakenroute, Hitze, Durst und bestehende Wildtiere | Sprühkühlung, Lavarutsche, verbrannte Zentrale, zweiköpfige Schlange und Funkgerät. |
| Rückflug und Schluss | Bestehende Flugstrecke und königliche Figuren sind wiederverwendbar. | Kapitel 3 und Kapitel 4 · Libelle, Diadem, Abschuss, Autoplanet. |

## Entscheidende Stellen im Code

Alle Pfade beginnen unter `Unity/Assets/Scripts`. Dateinamen mit gekürztem Stamm bezeichnen `Fernlicht.<Name>.cs`.

| Quelle | Verhalten im neuen Quellstand |
|---|---|
| `Core/Ending`, `Creatures/Inventor`, `Creatures/Creatures` | `JunglePeace` entspricht `ending >= EndingTold`. `ChooseInventor` wählt den Entwickler-Affen. Das Seil trägt seit dem 29.12.2026 das Känguru (`Creatures/Kangaroo`). `TickInventor` läuft vor dem normalen Tierverhalten. |
| `Creatures/FieldResearch`, `Story/DiamondCraft` | Ab Dschungelfrieden untersucht der Affe das Wrack. `workshopStage` trennt Rundgang, Montage und fertigen Monitor. Der Aufbau beginnt erst nach der Magnetanalyse. Der linke Standort bleibt fest, die Anzeige wendet sich der Kamera zu. |
| `World/Terminal`, `World/SaveButton` | Flugzeug bei x = −7, z = 9 mit Drehung 2,6 rad. Das Speicherterminal sucht einen freien Ort und verschiebt Hindernis und Knopf. Nur der Knopf ruft `SaveSession` auf. |
| `Creatures/Troll`, `Creatures/Knights` | `TickTrollCrash` bewegt den Troll nach dem Aufprall noch zurück. `PopulateRealm` ruft `ResetTroll` auf. Bei `trollFixed` übernimmt der Neuaufbau Position und Winkel aus der letzten Sturzphase. |
| `Player/TurtleShield` | `shieldOwned` ist der Besitz. `ShieldReady` berücksichtigt unter anderem Angel und Wegstecken. `shieldUp` ist der interpolierte Hebegrad. `DrawTurtle` setzt Kopf und Beine relativ zum Schild. |
| `Story/SkyDuel`, `Story/WaterPlanet` | Flugfortschritt über `DuelPart`, Eisdrachenanflug bei 0,36, Kampf ab 0,43, Sturz ab 0,84. `CrashIntoSea` ruft `EnterSea` auf. Die Drachen versinken bereits. |
| `World/Weather`, `World/KnightRealm` | `Weather()` zeichnet im Reich kein normales Biomwetter. Dort läuft `RealmLife` anstelle von `Climate`. |
| `Player/Antenna`, `Creatures/Dragon` | Besitz und Senden sind getrennt. `RadioReady` gibt den zweiten Ruf frei. Die Libelle nutzt dieselben Transportphasen und fliegt nach der Landung wieder weg. |
| `World/Climate` | Der ungeschützte Wüstenverlust pro Sekunde ist `(cfg.desert + heat * cfg.heatDamage) * cfg.exposure`. Der Sprühschutz reduziert nur den Hitzeterm. Durst läuft getrennt. |
| `Story/InuitCell`, `Story/RoyalShove`, `Creatures/Knights` | Die Eiszelle ist am Burgort verankert. Auf Angriffe folgt ein Stoß vor das Tor. Bei der Rückkehr mit der Libelle bleiben die Herrscher für die Übergabe am Thron. |
| `Core/Session` | `SessionData` enthält unter anderem Inventor-Index, Antenne, Reichsbesuch, Gefangenschaft, Schildbesitz, Magnet, Rezept, Teile und UFO. Das Schema enthält auch die Endlage des Trolls, den abgelegten Schild, den Werkstattstand und die Funkreise. |

## Rezept als Referenz für Regressionstests

| Zustand | Voraussetzung | Ergebnis |
|---|---|---|
| `CraftNone = 0` | Werkstatt fertig und Magnet am Schild | `ActTune` modifiziert ihn zu `MagnetTuned`. |
| `CraftParts = 1` | Flocke aus Schnee (Bit 1), Käferschraube über Dschungelmagnet oder Käferbeute (Bit 2), rauchende Muschel aus Wasser (Bit 4) | Bei Maske 7 folgt `ActTinker`. |
| `CraftBeak = 2` | Schnabel der Nachteule im Herbst (Bit 8) | Bei vollständiger Maske 15 beginnt `ActBrew`. |
| `CraftDone = 3` | Explosion bei der Herstellung | `ActShow` zeigt den Stein noch. Erst danach folgen `EndCraft` und `StartStow("diamond", …)`. |

Die neue Geschichte setzt hier an. Eine spätere Übergabe an die Königin ändert den Rezeptstand nicht. Details zur Trennung von Besitz und Fortschritt stehen in [[ENTWICKLER|ENTWICKLER.md]].

## Kapselroboter vor dem Absturz

| Abschnitt | Verhalten | Code unter `Unity/Assets/Scripts` |
|---|---|---|
| Figureneditor | Der Roboter steht auf der Plattform eines Weltraumbahnhofs, dahinter Startbahn, Tower und Hangars. Die Figur steht in seinem offenen Bauch. Sein Kopf ist das noch heile Speicherterminal, Augen und Mund leuchten auf der Bildröhre. Rumpf breit und hoch, Arme und Beine kurz. Über den Haaren der Figur bleibt in der Kabine Luft. Darunter steht einstellbarer Text. Der Kopf folgt der Maus, mit Controller schaut er sich um. | `Rendering/CapsuleBot`, `Rendering/CapsuleService`, `Story/CapsuleLaunch` |
| Drehen | Dreht sich die Figur, formt der Roboter die rechte Hand zum Werkzeug und dreht am Zahnrad mit. Die Hand steigt hinter dem Rad hoch, geht darüber nach vorne und greift von oben in die Zähne, zurück genauso. An jedem Zahn klackt eine Sperrklinke. | `Rendering/CapsuleService` |
| Auswahl | Bei jeder Auswahl schlägt er ohne Ausholen mit der Handfläche auf den roten Knopf an seinem Kopf, der Arm ist nach vorne angewinkelt. Es scheppert blechern, der Bildschirm zeigt kurz Bildrauschen. Jeder Klick löst einen Treffer aus. Roboter und Figur wackeln einmal gemeinsam. | `Rendering/CapsuleService`, `Rendering/BotStatic`, `UI/CharacterEditor` |
| Kleidung | Im Editor fabrikneu. Nach der Bruchlandung zerrissen: Unterarmdisplay gesprungen, Rückengerät zerkratzt, linker Atembehälter schräg abgerissen, HP-Glas mit Sprung, Schneeanzug geflickt und fleckig. | `Rendering/CapsuleService`, `Blender/hero_player.py` |
| Gesicht | Im Editor sauber. Nach der Bruchlandung genähte Narben an Stirn und Wange, Schnitte an Braue, Nase, Schläfe und Kinn, dazu Schmutz und Ruß. Das gilt für alle Ausdrücke, auch im Schlaf und unter der Kapuze. | `Player/Expression`, `Rendering/PersonRendering`, `Blender/hero_player.py` |
| Start | Beide Türhälften schließen, der linke Unterarm kommt hoch, der rechte Zeigefinger drückt dreimal den grünen Knopf. Danach salutiert er. Das Flugzeug rollt an und hebt ab, der Roboter landet mit einem Rückwärtssalto bäuchlings auf dem Dach. | `Story/CapsuleLaunch` |
| Vorspann | Eine Filmsequenz ohne Schnitt, rund 61 s vom Hebel bis zum Aufprall: Steigflug durch die Wolken, Schallmauer, ruhiger Flug über der Erde, Angriff der Außerirdischen mit Mutterschiff, der Roboter schießt zurück, letzter Treffer, Trudeln, Wiedereintritt. Drei eigene Musikstücke (friedlich, Kampf, tragisch). Jede Taste überspringt bis zur Bruchlandung. Reduzierte Bewegung lässt Salto, Wackeln und Trudeln weg, ohne Blitzlicht sind Explosionen gedämpft. | `Story/SpaceFlight`, `Rendering/SpaceFlight` |
| Bruchlandung | Die Kamera folgt Arm und Kopf gemeinsam. Der Arm federt am Speicherknopf nach, der Kopf schwebt am Terminalplatz. Übrige Trümmer verglühen. | `Rendering/CapsuleBot`, `Rendering/Camera` |

Unterarm, Hand und Knopf sind dieselben Modelle wie am Speicherarm (`Rendering/RobotArm`). `botHead` und `termFrame` entstehen aus derselben Form, einmal heil und einmal mit Bruchstelle. Spielfigur, Roboter und Terminal liegen in `HeroModels.bytes`. Speicherstände und `SaveSession` bleiben unverändert. Beim Laden eines Spielstands entfällt der Ablauf.

## Suche im Debug-Menü

Über der Seite steht ein Suchfeld. Mit Suchbegriff zeigt das Menü nur Treffer aus allen Seiten, ohne Begriff die gewählte Seite. Umsetzung in `Debug/Fernlicht.ToolSearch.cs`, Einbindung in `Debug/Fernlicht.DebugMenu.cs`. Regler, Schlüssel und Vorgaben sind unverändert. Alle Punkte beschreibt [[Debugmenu|Debugmenu.md]].

## Umsetzung des früheren Plans mit 20 Punkten

Die Nummern entsprechen den Abschnitten des Plans vom 28.12.2026 (im Verlauf von KI-PLAN.md). Pfade beginnen unter `Unity/Assets/Scripts`. Die Spalte rechts nennt die Seite im Debug-Menü P.

| Nr. | Verhalten im Spiel | Quelle | Regler |
|---|---|---|---|
| 1 | Das Wrack knistert, lauter mit der Nähe. | `Rendering/CrashSite` | Wreck and Flight |
| 2 | Tiere werden aus Rumpf, Flügeln und Schlafplätzen darunter herausgeschoben. Der Entwickler-Affe darf zum Untersuchen näher heran. | `Creatures/Approach` | Wreck and Flight |
| 3 | Beim Erscheinen des Drachen bebt die Karte. | `Creatures/Dragon`, `Creatures/Approach` | Wreck and Flight |
| 4 | Im Drachenflug wird die Welt aus der Höhe mit festen Sichtweiten je Objektart gezeichnet. Biomwechsel blenden Objekte nicht mehr aus. | `Rendering/HighView`, `World/Decor` | Wreck and Flight |
| 5 | Nach der Landung bei den Gorillas bleibt die Figur im Netz (`StoryCaged`). | `Story/ApePlanet` | Net and Cross |
| 6 | Embryonalstellung im Netz. Kreuz und Kamera zeigen zum Tempel, die Wachen laden am Eingang nach und zielen. | `Story/ApePlanet`, `Story/ApePlanetRendering` | Net and Cross |
| 7 | Der König kommt im letzten Moment durch das Tor und führt die Figur in die Halle. | `Story/ApePlanet` | Net and Cross |
| 8 | Nach der Gemäldeszene verbeugt er sich mit dem UFO-Schlüssel. Im Radius wird der Schlüssel automatisch genommen. | `Story/ApePlanet`, `Player/Stow` | Royal Portrait |
| 9 | Der Pilotensitz hängt kopfüber an der Kuppel und teilt sich mit ihr. | `Story/UfoLid` | UFO and Igloo |
| 10 | Das UFO hebt sichtbar mit der Figur ab. Der Absturz am Iglu hat Taumeln, Einschlag, Nachrutschen und Hüpfer der Figur. | `Story/Homeward`, `Story/MagpieMagnet` | UFO and Igloo |
| 11 | Erst nach der Magnetanalyse entsteht das Terminal. Glühwürmchen tragen es, jedes mit eigener Farbe. Fehlende Teile markiert ein rotes, abgegebene ein grünes Tier, beim Wechsel fliegen sie. | `Creatures/FieldResearch`, `Story/DiamondCraft`, `Story/GlowBugs` | Workshop Air |
| 12 | Der Diamant schwebt über dem Rucksack, dreht sich, leuchtet und blitzt. | `Player/Stow` | Jewel on Pack |
| 13 | Der Schildkrötenschild fängt je Tierart einen eigenen Anteil des Schadens ab. | `Player/ShieldBlock` | Turtle Shield |
| 14 | Der erhobene Schild spritzt in der Wüste einen Wasserbogen über die Figur. Darunter sinkt die Hitze. | `World/TurtleShower`, `World/Climate` | Turtle Shield, Turtle Spray |
| 15 | Die Libelle beschleunigt, neigt sich und bremst wie ein Hubschrauber. | `Creatures/Dragon`, `Creatures/Approach` | Wreck and Flight, Dragonfly |
| 16 | Die Flugkamera weicht Bäumen, Felsen und Gelände aus. | `Rendering/Camera` | Wreck and Flight |
| 17 | Bei der Ankunft im Ritteruniversum sind die Fäuste ausgerüstet. | `Creatures/Approach`, `World/KnightRealm` | Wreck and Flight |
| 18 | Ob Atmungskanister Levelpunkte geben, ist einstellbar. | `Creatures/Apothecary` | Wreck and Flight |
| 19 | Der König stößt die Figur auch mit Diamant im Gepäck vor das Tor, wenn sie ihn angreift. | `Story/RoyalShove` | bestehende Werte |
| 20 | Die Zelle prallt an Himmelskörpern ab, taumelt, wird überschallschnell und schlägt mit Krater ein. Auf dem Autoplaneten: Schrottplatz mit Bagger und Kran, lebende Autos, Bettler mit Bechern, Grenze und reiche Hälfte. Beide Insassen schreien mit verzerrten Gesichtern. | `Story/CrownFlight`, `Story/CellTumble`, `World/CarPlanet`, `Rendering/Voyage`, `Rendering/PersonRendering` | Cell Tumble, Panic Faces, Scrapyard, Living Cars, Rich and Poor |

## Umsetzung des Plans zu Zellflug und Figuren

Die Nummern entsprechen einem früheren Stand von KI-PLAN.md im Verlauf, 29.12.2026.

| Nr. | Verhalten im Spiel | Quelle | Regler |
|---|---|---|---|
| 1 | Mit dem Zauber des Fuchskönigs setzt Kriegsmusik (`musicWar`) ein und läuft bis zum Start der Zelle. | `Audio/CellSound`, `Audio/TaleSound` | Cell Sound |
| 2 | Im Universum spielt Trompetenmusik (`musicTrumpets`), der Einschlag schneidet sie ab. Jeder Aufprall löst eine von drei Explosionen aus, auch der Einschlag und die Hüpfer im Krater. Solange die Zelle Feuer zieht, läuft `cellBurn` als Schleife. | `Audio/CellSound`, `Story/CellTumble`, `Story/CrownFlight` | Cell Sound |
| 3 | Die Figur springt kopfüber in die Kuppel und sitzt mit angewinkelten Beinen kopfüber im Pilotensitz. Die Sitzhälften schließen sich um sie. Sie folgt dem Rumpf im Flug, im Griff der Königsmagie und im Absturz. | `Story/UfoSeat`, `Story/UfoLid` | UFO and Igloo |
| 4 | Das Fangnetz ist ein geschlossener, oben verschnürter Beutel. Die Figur liegt eingerollt ganz darin, der Schildkrötenschild liegt auf ihr. | `Story/UfoSeat`, `Blender/build_story_models.py` | Net and Cross |

## Umsetzung von KI-PLAN2.md

Stand 29.12.2026.

| Punkt | Verhalten im Spiel | Quelle | Regler |
|---|---|---|---|
| Roboterknopf | Die Handfläche trifft den Knopf, der Ellbogen steht vor dem Körper. Danach rauscht der Bildschirm 0,4 s digital. | `Rendering/CapsuleService`, `Rendering/CapsuleBot`, `Rendering/BotStatic` | Robot Punch |
| Charaktereditor | Der Knopf **Random** würfelt Modell, Haut, Frisur und Farben. Mausklick, Controller über Steuerkreuz und A oder direkt X, Tastatur R. | `UI/CharacterEditor`, `Player/Appearance`, `Input/Gamepad` | Texts |
| Tiere | Alle Tiere, Reittiere und Tierköpfe haben runde Formen, Fell-, Schuppen- oder Federstruktur, feinere Augen, weiche Schatten und genähte Flicken. Namen, Drehpunkte und Außenmaße bleiben. | `Blender/beast_forms.py`, `Blender/build_creatures.py`, `Blender/face_sculpt.py` | Tierseiten |
| Gehen und Ducken | Der Schuh rollt über seine Spitze ab, hebt früher ab und schwingt frei nach vorne. | `Player/Footwork` | Footwork |
| Jump Boost | Lenken unterbricht die Drehung nicht mehr. Bei der Landung schaut die Figur wieder nach vorne. | `Player/JumpBoots` | Footwork |

## Umsetzung von KI-PLAN3.md

Stand 29.12.2026.

| Punkt | Verhalten im Spiel | Quelle | Regler |
|---|---|---|---|
| Fahrzeuge | Alle Fahrzeuge des Autoplaneten haben neue, runde Modelle mit Rost, Beulen und Zierleisten. Autokran und Bagger haben jetzt auch Augen. Weit entfernte Autos nutzen Fernmodelle. | `Blender/build_vehicles.py`, `World/CarPlanet` | Living Cars |
| Kein Clippen | Jedes stehende Fahrzeug sucht den nächsten freien Platz neben Krater, Haufen, Kran, Grenze, Straße und anderen Fahrzeugen. Auf der Straße gelten feste Abstände. | `World/CarParking` | Living Cars |
| Bergung | Nach der Bruchlandung greift der Autokran die verbogene Zelle mit einer Gabel, hebt sie aus dem Krater und schwenkt sie zur Seite. | `Story/CraneRescue` | Crane Rescue |
| Abschlepphaken | Ein beschädigtes Abschleppauto fährt vor, schießt den Haken in den Ring der Zellentür und reißt sie ab. | `Story/CraneRescue` | Tow Hook |
| Kopflandung | Der Kran dreht die Zelle kopfüber. Figur und Inuit rutschen heraus, landen auf dem Kopf, strampeln und kippen auf den Rücken. Beide stehen auf. Ab dem Zellstart bleiben Abstand, Höhe und Sichtfeld gleich. Wetter, Fahrzeuge und Geräusche des Schrottplatzes laufen bis ins freie Spiel weiter. | `Story/CraneRescue` | Head Landing |

## Früherer Auftrag · Kartenmodelle

Stand 29.12.2026. `WorldModels.bytes` enthält 266 Modelle und ersetzt beim Laden die gleichnamigen älteren. Namen, Drehpunkte und Maße entsprechen den Vorgängern. Laufhöhe und Kollision rechnet der Code weiter selbst aus `H()` und den festen Hindernissen.

| Gruppe | Neu modelliert | Quelle in `Blender/` |
|---|---|---|
| Terrain | 145 Bodenplatten aller fünf Biome mit gemalten Flächen, kleinem Relief, Kieseln, Laub und Eissplittern | `world_land.py`, im Spiel `World/LandForms` |
| Natur | Bäume, Palmen, Tannen, Bananenstauden, Farne, Gras je Biom, Blumen, Seerosen, Kakteen, Felsen, Eis, Felsnadeln, Wolken, Berge, Pfützen, Wasserfall und die Dekoration | `world_nature.py` |
| Weltitems | Atmungskanister, Laterne, Kiste, Truhe, Erdklumpen, Felsbrocken, Fass, Fackel, Zielscheibe | `world_sites.py` |
| Bauten der Insel | Wrack, Iglu mit Einrichtung und Tür, Funkmast, Ruine, Greifhakenstation, Waben, Baumstämme, Felsturm und Ast der Angelroute | `world_sites.py` |
| Andere Orte | Holzburg samt Insel, Brücke und Bäumen, Korallen, Tang, Insel und Tempel des Gorillaplaneten | `world_sites.py` |
| Fernmodelle | 32 Modelle mit angehängtem `~`, darunter alle großen Dekorationen | alle drei |

Unverändert bleiben Spielfigur, Charaktere, Tiere, Kapselroboter, Terminal, Fahrzeuge und Autoplanet, Werkstatt und Wüstenzentrale (`WorkshopModels`, `VoyageModels`) sowie die Figuren-Ausrüstung mit Greifhaken, Seil, Angel, Stachel, Handschuh und Stiefeln.

## Früherer Auftrag · Känguru, Schnecke und Hologramm-Menü

Stand 29.12.2026. Die Nummern entsprechen den Abschnitten in [[KI-PLAN|KI-PLAN.md]].

| Nr. | Verhalten im Spiel | Quelle | Regler |
|---|---|---|---|
| 1 | Die Kamera zeichnet mindestens 420 m weit und folgt größeren Leuchtweiten. Der ferne Schein der Kanister dringt durch Hügel und Wald. Einstellbar bis 5000 m. | `Rendering/Glow`, `Resources/Hologram.shader` | Breathing Canisters, Distance |
| 2 | Das Glas mit dem Gehirn sitzt auf dem Kopf und macht jede Kopfbewegung mit. | `Creatures/Inventor`, `Creatures/SpeciesRendering` | Inventor |
| 3 | Ein Känguru springt im Dschungel Tag und Nacht Seil. Es sieht und hört die Figur und tritt sie mit beiden Beinen weg. Von hinten reicht ein Schlag, dann liegt es k. o. da und das Seil fällt. Von vorne prallen Schläge ab. | `Creatures/Kangaroo`, `Blender/build_kangaroo.py` | Kangaroo, Kangaroo Rope |
| 4 | Der Schuh folgt dem Schienbein, das Knie beugt sich ohne Sprünge. | `Player/Footwork` | Footwork |
| 5 | Die Riesenschnecke greift auch rückwärts driftend an und piepst dabei. Tiere in ihrer Spur liegen kurz platt da. | `Creatures/NightCreatures`, `Creatures/NightCreatureRendering` | Snail Reverse |
| 6 | Die Figur nimmt den Rucksack ab, das Display wirft eine schräg stehende Tafel mit erhabenen Schaltflächen in die Karte. Ohne Platz oder ohne Rucksack in der Hand schwebt die Tafel vor der Kamera. | `UI/MenuHologram`, `UI/PauseDevice`, `Resources/MenuHologram.shader` | Menu Hologram, Menus |
| 7, 9 | Zeile **Monitor** auf der Seite Graphics. Je Bildschirm ein Monitormodell mit Namen, ein Druck verschiebt das Spiel dorthin. Die Wahl bleibt gespeichert. | `UI/Monitors`, `Blender/build_menu_touch.py` | Monitors |
| 8 | Antippen, Wischen und Ziehen mit der rechten Hand, auch bei Tastatur und Controller. | `UI/MenuTouch` | Menu Touch |
| 10 | Nach Apply schlägt sie 3 s lang seitlich gegen die Tafel, das Bild wackelt. | `UI/MenuTouch` | Menu Touch |
| 11 | Vollbild aus: zwei Finger ziehen sich zusammen. Vollbild an: sie gehen auseinander. | `UI/MenuTouch` | Menu Touch |

## Früherer Auftrag · Schrottplatz, Schild und Wölfe

| Punkt | Umsetzung |
|---|---|
| 1 · Daumen | `DrawArmHand` legte den Daumen beim Zeigen wie bei einer Faust quer vor die Finger. Beim Zeigen steht er jetzt senkrecht über der Faust. |
| 2 · Wölfe | `Creatures/Fernlicht.WolfSiege.cs`: Bis zu drei Wölfe kommen vor das Iglu, umkreisen den Inuit und stoßen vor. Ein Wolf hält dort acht Schüsse aus, besiegte kehren nach wenigen Sekunden zurück. Wer an einem Hindernis hängt, gräbt sich ein und kommt woanders heraus. Ohne freie Schusslinie behält der Inuit den Wolf im Visier. |
| 3 · Metallschild | `_Metal` in `Island.shader`: Spiegelung in der Farbe des Panzers. Kopf und Beine bleiben matt. |
| 4 · Blockeffekt | `DrawBlockFlash` in `Player/Fernlicht.ShieldBlock.cs`: grüne Hülle, die sich vom Panzer löst, dazu grüne Funken. Gilt auch beim Block gegen den Troll. |
| 5 · Büffel | `ReturnsToRange` in `Creatures/Fernlicht.Knights.cs`: zurück an den Platz, zur Scheibe drehen, erst dann schießen. |
| 6 · Schrottplatz | `World/Fernlicht.ScrapYard.cs`, Modelle in `ScrapyardModels.bytes` aus `Blender/build_scrapyard.py`. Zaun an drei Seiten mit verschlossenem Tor, rechts die Grenzmauer. Vorgabe 26 Autoleichen, davon finden 25 Platz. |
| 6 · Aufstehen | `Story/Fernlicht.YardWake.cs`: liegen, aufstehen, Kopf reiben, Freigabe. Danach folgt der Inuit der Figur auf ihrer eigenen Spur. |
| 7 · Burgmusik | `musicRoyal`: Krönungsmusik mit punktierten Trompeten, Orgel, Cembalo, Pauken und Chor, 91 s. |
| 8 · Schrottplatzmusik | `musicWestern`: gezupfte Gitarre in a-Moll, 58 s, ab der Bergung zu hören. |
| 9 · Autoaugen | `eyes()` in `Blender/build_vehicles.py`: Auge und Lid sind Kugelschalen um dieselbe Mitte. Der Propeller des Doppeldeckers sitzt auf einem Ring um das Auge. |

## Aktueller Auftrag · Daumen, Warnung beim Beenden, Menühand

| Punkt | Umsetzung |
|---|---|
| 1 · Daumen | Die Hand fährt als Faust hoch, dreht sich zum Betrachter, dann schnellt der Daumen sichtbar nach oben (`Rendering/Fernlicht.RobotArm.cs`). Neuer Daumen in `HeroModels.bytes` und `SagaModels.bytes`, dünne dunkle Stütze statt der hellen Stange. |
| 2 bis 5 | Wölfe, Metallschild, grüner Blockeffekt und Büffel waren vorhanden und wurden erneut geprüft. |
| 6 · Schrottplatz | Vier neue Modelle (`carTower`, `wreckNose`, `girderPile`, `tyreStack`) samt Fernmodellen, mehr Wracks, Schrott und Dampfstellen. Zaun, Aufstehen und Kopfreiben bleiben. |
| 7 · Beenden | `UI/Fernlicht.QuitWarning.cs`: „Last saved at“ mit Datum, Uhrzeit und Zeitzone, Knöpfe „I'm good“ und „Oh sh#@“, auch auf dem Todesbildschirm. |
| 8 · Menühand | Der rechte Arm ist im offenen Menü unsichtbar. Für jeden Druck kommt die Hand kurz aus der unteren rechten Ecke. Beim Vollbild liegen Daumen und Zeigefinger per inverser Kinematik auf der Tafel. |

## Aktueller KI-PLAN · 05 Himmel, Erde und Hand

`Rendering/Fernlicht.Heaven.cs` ersetzt den gemalten Ringplaneten: Erde mit Wolkenschale, Flugobjekte mit Streifen, Sternschnuppen, alles aus der Spielzeit ohne `Rand`. Modelle in `SkyModels.bytes` (`Blender/build_sky.py`). Nach der Bruchlandung schaut die Figur zur Erde und hebt die Hand (`Player/Fernlicht.Gestures.cs`). Regler auf der Seite Sky.

## KI-Auftrag 06 bis 11 (29.12.2026)

| Ort | Inhalt |
|---|---|
| `Story/CapsuleLaunch` | Rückwärtssalto auf das Flugzeug |
| `Creatures/Kangaroo` | Pogo-Stick-Füße (`kangFoot`, `kangSpring`, `kangPad`), Boxtraining nach dem Rope Drop |
| `Debug/DebugMenu`, `Debug/DebugChapters` | Debug-Menü, Liste mit auf- und zuklappbaren Überpunkten (`ToolChapters`) |
| `Story/Motorbike`, `Debug/BikeTuning` | Motorrad, Rampe, Highway, Stadt |
| `Story/Rider`, `Story/BikeCamera`, `Debug/RiderTuning` | Sitzen, Neigen und Sitzhöhe je Fahrzustand, feste Kamera auf dem Motorrad |
| `Blender/build_highway.py` | `bikeRust`, `carHood`, `hwRoad`, `hwLamp`, `cityCore` in `HighwayModels.bytes` |

## Auftrag vom 30.12.2026 · Arme, Abbruchknopf, Elfen, Laser, Hunger, Flugdetails

| Thema | Stand | Ort |
|---|---|---|
| Roboterarme | Weichen im Figureneditor dem Rumpf aus: Ellbogen nach vorne, Segmente fahren aus, Werkzeuge bleiben am Kopf | `Rendering/BotReach` |
| Abbruchknopf | Modelle `cancelBase` und `cancelCap`, in ein eigenes Bild gerendert, Taste drückt ein | `Rendering/CancelModel`, `UI/CharacterEditor`, `Blender/hero_robot.py` |
| Elfen | Im Winterbiom bleibt mit Winterkleidung der gewöhnliche Klimaschaden (wie Dschungel), keine Heilung mehr | `World/Climate`, `Creatures/Elves` |
| Laserpistole | Eigener, im Speicher erzeugter Schussklang für den Inuit, am Iglu und auf dem Eisdrachen | `Audio/LaserSound`, `Creatures/Guard`, `Story/SkyDuel` |
| Hunger des Inuit | Kopf `head2Hungry`, leicht gebeugt; beim Knurren hält und reibt die freie Hand den Bauch | `World/IglooPot`, `Rendering/PersonRendering`, `Blender/inuit_forms.py` |
| Flug | Volle Detailstufe bis 320 m, kein Zurückschalten bis zur Landung | `Rendering/HighView` |

## Auftrag vom 30.12.2026 · Figureneditor, Kamera, Motorrad, Fehler

| Thema | Stand | Ort |
|---|---|---|
| Sprühen | Dose in der Hand, Zeigefinger drückt den Sprühkopf, Düse direkt am gefärbten Teil (Haut, Haar, Bart, Rucksack). Für den Rucksack dreht sich die Plattform. | `Rendering/BotPaint` |
| Friseur | Frisurwechsel mit Schere und Kamm, Bartwechsel mit Schaum, Trimmer und Klinge | `Rendering/BotBarber` |
| Figureneditor | Bartfarben mit „kein Bart“, Random mit Bart, Abbruchknopf, Debug-Menü P, Actionmusik, Porträt durchs Teleskop | `UI/CharacterEditor`, `Story/CapsuleLaunch`, `Audio` |
| Knöpfe im Figureneditor | Abbilder statt Text für Grundkopf, Frisur, Bart, Rucksack- und Schuhfarbe, Schuhfarbe mit Sprühdose, eigene Klänge für Dose, Schere, Kamm, Trimmer und Rasiermesser. Jede Wahl in der Bartzeile spielt die Friseurbewegung. Keine Antenne am Rucksack. Schuhe in Lila (Original), Hellgrün und Neongrün, je Farbe ein eigenes Modell aus `ShoeModels.bytes`. Die Schuhfarbe gilt nicht für die Sprungstiefel. | `UI/LookPictures`, `UI/CharacterEditor` |
| Nach der Bruchlandung | Weiche Kamerafahrt zur Erde und zurück, Erde rückt auf freie Sicht | `Rendering/Camera`, `Rendering/Heaven` |
| Motorrad | Gas, Luftwiderstand, Einspurmodell beim Lenken, Schräglage, Federung, Nickbewegung in der Luft | `Story/Motorbike` |
| Fehler | Känguru hoppelt nach dem Seil weiter; unter dem Schildkrötenwasser nur Grundschaden; Beine laufen auf dem Schrottplatz | `Creatures`, `World/Climate`, `Story/CraneRescue` |
| Autoplanet | Erscheint am Himmel als riesiger Reifen (`roadGlobe`) | `Blender/build_vehicles.py` |

## Auftrag · Farbkreis, Schulterhebel, Saugnapf, Lackierpinsel

Ersetzt ältere Angaben zu Farbzeilen, Winterknopf, Hebel und Drehregler. Prüfungen: [[BUGFIXES]].

| Thema | Stand | Ort |
|---|---|---|
| Farbwahl | Haut, Haar, Bart, Rucksack und Schuhe frei als RGB, je ein Farbkreis rechts in der Zeile. Alte Spielstände behalten ihre Farben. | `Player/LookColors`, `UI/ColorPicker` |
| Mischen | Bis zu drei reine R-, G- und B-Dosen in einer Faust, nur die benötigten Kanäle | `Rendering/BotPaint` |
| Haut | Weiße Eimer mit überquellender Farbe, breiter Pinsel, schnelle Striche | `Rendering/BotBrush` |
| Starthebel | Auf der Brust des Roboters, in der Nahaufnahme unten rechts | `Rendering/LeverModel` |
| Drehregler | Saugnapf am rechten Bildschirmrand, Daumen und Zeigefinger drehen das Rädchen | `UI/Dial`, `UI/MenuTouch` |
| Winteranzug | Normale Schuhe in der gewählten Farbe, kein Knopf im Editor | `Player/Outfit` |
| Bärte | Jeder Typ ein zusammenhängendes Netz | `Blender/hero_player.py` |
| Inuit | Ohne Rucksack | `Rendering/PersonRendering`, `Story/InuitCell` |

## Auftrag vom 30.12.2026 · Filmische Zellen- und Drachensequenz

| Thema | Stand | Ort |
|---|---|---|
| Kamera | Schnittfolge für Start, Weltall (Schnitt auf den Aufprall), Sturz und Bergung, dazu Einstellungen im Drachenflug: Gesicht in den Krallen, Begleitflug, Wolkenmeer, Auftritt des Eisdrachen, Handgriff, Sturz. Kinobalken und kurze Zeitlupen. | `Story/Cinema`, `Rendering/Voyage` |
| Mienen | Schreck, Anspannung, Staunen, Benommenheit und Erleichterung für Figur und Inuit, im Drachenflug für die Figur. | `Story/Cinema`, `Rendering/PersonRendering` |
| Laute | Je fünf neue Laute für Figur und Inuit (`heroGasp`, `friendGasp` usw.), passend zur Miene. | `Story/Cinema` |
| Musik | `musicSoar` im ruhigen Drachenflug, `musicEpic` ab dem Eisdrachen. `musicRescue` während der Bergung, die Westerngitarre setzt erst mit der Kopflandung ein. Akzente: `cineBraam`, `cineRise`, `cineSwell`. | `Audio/TaleSound`, `Audio/CellSound`, `Tools/generate_sounds.py` |

### Zellenflug: Physik und Universum

| Teil | Umsetzung | Stelle |
|---|---|---|
| Insassen | Beide kreisen gemeinsam mit der Zelle, die Fliehkraft drückt sie auseinander an die Wand. Kapsel aus Kopf und Füßen bleibt in der Eishülle, langsame Berührungen federn nicht. | `Story/CellPhysics` |
| Universum | Nebel, Sternenfeld, Galaxien, Asteroidengürtel, Verkehr, Kometen, Gefecht, Begleitdrachen. | `Story/LivingSpace` |
| Zusammenstöße | Elf Arten: Ringplanet, Felsbrocken, UFO, Stern, Sonde, Drache, Komet, Raumschiff, Wasserplanet, Sternschauer, Kapselkonvoi. Jeder dritte Schlag ist besonders groß, mit Zeitlupe und Blechstoß. | `Story/LivingSpace`, `Story/CellTumble` |
| Klang | `musicTrumpets` mit 158 Schlägen je Minute, Trommeln und Blechstößen; `cellBoom0` bis `2` mit Subbass und zweiter Druckwelle. | `Tools/generate_sounds.py` |

Regler: Debug-Seiten Cinema, Cell Physics, Living Space. Reduzierte Bewegung behält die frühere ruhige Kamera der Zellensequenz.

## Auftrag vom 30.12.2026 · Burgtiere, Angelbruch und Glühwürmchen

| Thema | Stand | Ort |
|---|---|---|
| Frosch-Barde | Spielt im Burghof Laute, hüpft im Takt und bläht die Schallblase. Schlägt zurück wie die übrigen Bewohner. | `Creatures/CourtAnimals`, `Creatures/Knights` |
| Dachs-Schmied | Schmiedet neben der Thronhalle an Amboss und Esse, mit Funken im Takt der Schläge. | `Creatures/CourtAnimals`, `World/KnightRealm` |
| Burgschnecke | Kriecht mit einer kleinen Burg als Haus über die Wiese vor dem Graben, lässt eine Schleimspur zurück und versteckt sich vor Rennenden und Treffern. | `Creatures/CourtAnimals` |
| Angelbruch | Nach dem Wurf des Felsens zerbricht die Angel und verlässt das Inventar. Abgeleitet aus `ending`, kein neuer Speicherschlüssel. Ältere Stände, in denen die Angel nach dem Wurf noch vermerkt ist, behalten sie. | `Player/RodBreak`, `Creatures/BoulderRescue`, `Core/Save` |
| Glühwürmchen am Terminal | Neues Modell mit Deckflügeln, Hautflügeln und Laterne. Zwölf Trägerfarben ohne Wiederholung. Die Marker unter den Teilebildern sind rote und grüne Tiere, die beim Abgeben fliegend tauschen. | `Story/GlowBugs`, `Story/DiamondCraft` |

Modelle: `CourtModels.bytes` aus `Blender/build_court_models.py`, `BugModels.bytes` aus `Blender/build_glow_bug.py`. Die Burgschnecke heißt dort `burg*`, weil `snail*` der Reifenschnecke gehört.

## Auftrag vom 30.12.2026 · Landende Tiere und Auflösungs-Dropdown

| Thema | Stand | Ort |
|---|---|---|
| Landende Tiere | Im freundlichen Dschungel landen nach 6 s Stillstand bis zu 7 Papageien auf Kopf, Schultern, Händen und Rucksack, nachts zusätzlich Glühwürmchen. Gehen und Ducken stören nicht. Springen, Rennen, Angreifen, Interagieren, Zielen, Werkzeugwechsel, Gespräch und Treffer scheuchen sie auf. | `Creatures/Landing`, `Creatures/Birds`, `Debug/LandTuning` |
| Auflösung | Dropdown statt Pfeilreihe auf der Seite Graphics. A oder Klick wählt, B, Escape oder das Feld schließt. Übernommen wird weiter erst mit Apply. | `UI/ResolutionList`, `UI/ScreenOptions`, `Debug/DropTuning` |
| Bildgrößenwechsel | Jeder Wechsel (auch Alt+Enter, Monitor) legt das Schattenbild neu an und bindet es neu an die Materialien (`WatchScreen`, `SettleScreen`). Vorsorge gegen das dunkle Bild, Wirkung ungeprüft. | `UI/ScreenOptions` |

## Auftrag vom 30.12.2026 · Fahrphysik, Pinguin, Starthebel, Bärte, Hahn

Nichts davon lief bisher in Unity, siehe [[BUGFIXES]].

| Thema | Stand | Ort |
|---|---|---|
| Fehler | Schattenbild nach Auflösungswechsel (wahrscheinliche Ursache behoben), Roboterhand im Kopf, Respawnkanister auf Reisen und nach dem Laden, Gorilla gegen Vogel, Schneeball im Ritteruniversum und weitere | Liste in [[BUGFIXES]] |
| Motorrad | Gewichtsverlagerung, Haftungsgrenze, Schräglage, Drift mit der Hinterradbremse, Federweg, ballistische Sprünge mit sauberer oder unsauberer Landung, zwei Schanzen auf dem Highway, gebogene Rampe, Motorklang mit Gängen, mitgehende Kamera. Kein Sturz, die Leitplanke bremst nur. | `Story/BikePhysics`, `Story/Motorbike` |
| Ritterplanet | Feineres Gelände mit Wegen, Ufern, Felsrand und Bewuchs, sanfte Hügel außerhalb der festen Orte | `World/KnightRealm`, `Blender/world_sites.py` |
| Landende Tiere | Sitzplätze aus den Modellpunkten von Anzug, Frisur, Kapuze und Rückengerät, anliegende Flügel | `Creatures/LandSeats` |
| Figureneditor | Links nur Symbole und Abbilder. Start ist ein gelber Hebel, der beim Klick sichtbar gezogen wird. | `UI/CharacterEditor`, `UI/LookPictures`, `Rendering/LeverModel` |
| Bärte | Fünf Barttypen je Körperform, Zeile über der Bartfarbe, ganz links „kein Bart“. Spielstände ohne Angabe behalten den Vollbart. | `Player/Appearance`, `Blender/hero_player.py` |
| Inuit | Pinguin auf zwei Beinen in der bisherigen Kleidung. Er watschelt über den Standfuß, der Schnabel bewegt sich, der Bauch staucht sich im Sitzen. | `Rendering/PenguinWalk`, `Rendering/PersonRendering`, `Blender/inuit_forms.py` |
| Hahn | Kräht auf dem Heimatplaneten beim Morgengrauen, in jedem Biom gleich laut | `World/DayNight`, `Debug/RoosterTuning` |

## Auftrag · Teleskop in die Linse, Zoom, Würfel, Quit am Roboter

| Punkt | Stand | Ort |
|---|---|---|
| Porträt | Kein Porträt- und kein Teleskop-Knopf mehr: Hineinzoomen (Mausrad, RT) setzt das Teleskop vor die Linse, Herauszoomen über den Anfang nimmt es wieder ab. Geht auch bei offenem Farbkreis, ebenso das Drehen. | `Rendering/Scope`, `UI/CharacterEditor` |
| Zufall | Würfel am Hals statt rotem Knopf: Schlag und Wirbel nur beim Zufall. Beim Typwechsel wirbelt die Figur, mitten darin wechselt das Modell. | `Rendering/BotDie`, `Blender/hero_robot.py` |
| Quit | Kleiner roter Knopf auf der Brust links vom Hebel, Rückfrage wie bisher. Die unterste Knopfzeile ist weg. | `Rendering/CancelModel`, `UI/CharacterEditor` |
| Lackierpinsel | Stecken fest in der Faust, ziehen am Ende erst vom Gesicht weg. Der Arm läuft auf seiner eigenen Seite vorne herum. | `Rendering/BotBrush` |
| Langer Bart | Kürzer und nach vorne gewölbt. Im Schneeanzug liegt der Ansatz weiter im Kragen an. | `Blender/hero_player.py` |

## Auftrag · Terminalkopf, Sofortfarbe, Brusthebel

| Punkt | Stand | Ort |
|---|---|---|
| Figureneditor | Die Knöpfe liegen auf dem Terminalkopf, den der Roboter am hydraulischen Hals nach links hält. Textfrei. Beim Start fährt der Kopf zurück. | `Rendering/BotPanel`, `UI/CharacterEditor` |
| Farbwahl | Keine Apply/Back-Knöpfe: jede Wahl wirkt sofort mit Animation. Zurück über die X-Klappe, B oder Esc. | `UI/ColorPicker` |
| Starthebel | Breiter Hebel mit Flugzeugsymbol auf der Brust. Er klemmt: Der Roboter rüttelt, die Figur hängt sich mit an, erst dann beginnt der Start. | `Rendering/LeverModel`, `Rendering/LeverStruggle` |
| Porträt | Kein Lauf des Roboters mehr: Er hält ein Teleskop in die Kamera, die Nahaufnahme lässt sich schwenken und zoomen. | `Rendering/Scope` |
| X am Farbkreis | Immer da, ohne offenen Farbkreis unter einem Klappdeckel. | `Rendering/BotPanel` |
| V-tistics | Klappt nach dem Absturz erst auf, wenn der Blick zur Erde vorbei ist. | `Player/Gestures` |

## Auftrag · Teleskop-Knopf, Zoomstufen, Würfel in der Kabine

| Bereich | Stand | Dateien |
|---|---|---|
| Teleskop | Anklickbar mit Hover-Glühen wie der Hebel, in der Nahaufnahme klein oben rechts. Zoom in Stufen mit eigenen Klängen, zweistufiger Ausstieg, rechte Maustaste schließt Farbkreis oder Teleskop. | `Rendering/Scope`, `UI/CharacterEditor` |
| Würfel | Oben rechts in der Kabine; die Figur boxt dagegen. Der Roboterschlag entfällt. | `Rendering/BotDie`, `Rendering/PersonRendering` |
| Hebel | Sprung erst aus der Kabine, dann vor dem Rumpf hoch; Hängepose ohne Durchdringung. | `Rendering/LeverStruggle` |
| Tempo | Debug-Seite Editor Speed. | `Debug/ScopeTuning` |
| Aufwachen | Keine Bewegung, bis der Blick zur Erde und die Kamerafahrt vorbei sind. | `Player/Movement`, `Player/Gestures` |

## Auftrag vom 30.12.2026 · Schrottplatz und Stadt

| Stelle | Inhalt |
|---|---|
| `Story/YardRide` | freie Fahrt mit Collidern, durchdrehendes Hinterrad, Schieben mit den Beinen |
| `Story/Rider` | Sitzhaltung von Figur und Inuit |
| `Story/City` | befahrbare Stadt, Stationen, Verkehr, Collider |
| `World/YardWeather` | Regen, grauer Himmel, Pfützen, Pampa; globale Shaderwerte `_Gloom`, `_Haze`, `_Warm` in `Island.shader` |
| `Blender/build_city.py` | `CityModels.bytes` |
| `Blender/build_highway.py` | `cityCore` als befahrbarer Boulevard |

Highway und Stadt werden erst ab dem Sprung gezeichnet, auf dem Platz fehlt die reiche Seite. „To be continued“ und die Rückkehr aus der Stadt gibt es nicht mehr.

## Auftrag vom 30.12.2026 · Car Planet

| Stelle | Inhalt |
|---|---|
| `Story/PlanetStory` | Aufsteigen, Umsehen, Schranke, Alarm, Sprung, Wäsche, Türsteher, Aufzug; Spielstand `fernlicht.bikeWashed`, `fernlicht.barrierBroken` |
| `World/Planet` | neues Motorrad, Polizeisperre, Schilder, Attraktionen, Flugplatz, erzeugte Klänge |
| `Debug/PlanetTuning` | Regler der Etappe |
| `Blender/build_planet.py` | `PlanetModels.bytes` |
| `Editor/FernPlanet.cs` | Prüfung `FernHolo.Planet` |

Der Motor ist ein erzeugter, nahtloser Schleifenton ohne Gänge. Hinter dem Palast liegt seit KI-Plan 05 der umzäunte Flughafen (z 244 bis 348).

## Auftrag vom 31.12.2026 · KI-Plan 01 bis 18

| Stelle | Inhalt |
|---|---|
| `World/CarErrands` | Alltag der Fahrzeuge: Rundfahrt, fünf Ziele, Flugzeug |
| `World/Snobs` | arrogante Luxuswagen |
| `World/CityPlaces`, `World/FuelStation`, `World/CityKids`, `World/KidsFootball`, `World/PressLine` | Espressobar, Hüte, Foto, Aussicht, Benzinbrunnen; Tankwart; Damen, Kinder, Karussell; Kinderfußball; Schrottfahrzeugpresse mit Fließband. Lage: [[STADTPLAN]] |
| `World/CityHub`, `World/CityAirport`, `World/CityText` | Hub, Straßen, Wegweiser, Aufzugschild, verbeulte Wagen; Zaun und Schranke; Schrift in der Welt. Lage: [[STADTPLAN]] |
| `World/CityLife` | Straßenmobiliar, Laternen, Motoren, Fehlzündungen mit Flamme, Tonquellen der Stadt |
| `World/HardBraking` | Bremsspuren, Qualm, Krümel, Quietschen; Stadtwagen bremsen mit Verzögerung |
| `World/CityAir` | Hubschrauber und Zeppelin auf zwei Routen |
| `Audio/CityRadio` | Radios mit Senderwechsel und Untertiteln |
| `World/IglooPot` | Reiben, Funken, Feuer, Luke, Fisch |
| `World/LavaCourse` | Boden und Geländer der Lavabahn, Verbrennung |
| `Story/CourtStrikes` | Froschsprünge, Gitarrenhieb, Uppercut |
| `Story/TyrePlanet` | drehender Reifenplanet |
| `Input/LookHold` | Kamera erst nach der Animation |
| `Audio/PenguinVoice`, `Audio/RichMusic` | erzeugte Pinguinrufe und Stadtmusik |
| `Player/GearLoss` | Gegenstände weg auf dem Autoplaneten |
| `UI/Butter` | Ein Butterstrich beim Wechsel auf mindestens 120 FPS |
| `Creatures/BeeSting` | Schlag von hinten aus der Hocke, Wegflug der Biene, fallender Stachel |
| `Player/PackRope` | Seil und Haken unter dem Rückengerät, fertiger Greifhaken |
| `Rendering/NoseBubbles` | CO₂-Bläschen vom Kanister in die Nase |
| `Debug/PlayTime` | Spielzeit ab dem Aufschlag |
| `Blender/build_errands.py` | `ErrandModels.bytes` |
| `Blender/build_city_life.py` | `CityLifeModels.bytes` |

Hinkepose (`LimpLegs`) gilt nicht auf dem Motorradsattel; sie überschrieb dort die Sitzbeine.

