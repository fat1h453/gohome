# Go Home · Was der Unity-Quellstand bereits mitbringt

**28.12.2026 · Quellstand.** Die Übersicht beschreibt den Code und die Ressourcen der vier Kapitel. Prüfergebnisse stehen in [BUGFIXES.md](BUGFIXES.md). Einstieg über [CLAUDE.md](CLAUDE.md).

## Spielreihenfolge und Änderungsgrenzen

| Abschnitt | Ausgangspunkt | Änderung im Projekt |
|---|---|---|
| Absturz und Dschungel | Zufallswelt mit festem Seed, Heimbiom am Wrack, Schlafen, Kämpfen, Seilträger, Gorillarettung und friedliche Tiere | [1](KI-PLAN.md) · Derselbe Affe untersucht ab dem Frieden das Wrack. |
| Erste Antenne | Eisbanane für den Gorilla, Eisarme gegen den Jeti, Antenne am Rucksack, automatischer Ruf des Erddrachen und Lichtring zur Burg | Erster Ruf und ursprüngliche Wartezeit bleiben erhalten. |
| Holzburg | Ein Angriff auf das Königspaar führt zum Wurf, der grüne Drache fängt die Figur. Der Inuit reitet den Eisdrachen. | Kapitel 2 · Gewitter, Antennenbruch und misslungener Rettungsgriff während des Flugs. |
| Wasser und Gorillas | Absturz, versinkende Drachen, Schwimmen mit den Sprungstiefeln, Riff, Kugelfisch, Koalas, Gorillas, Tempel, Schlüssel und UFO | Ablauf erhalten. Der Tod des grünen Drachen sperrt seine spätere Wiederkehr. |
| Zweiter Burgbesuch | Der Inuit sitzt in der Eiszelle. Ein Troll bewacht den lebenden Schild. Der König kann die Figur fortstoßen. | [1](KI-PLAN.md) · Der ausgeknockte Troll behält seine Lage über Ortswechsel hinweg. |
| Magnet und Heimkehr | Schild lenkt Magie zur Elster, Magnet haftet am Panzer. Das UFO kracht ins Iglu. Ohne Magnet kann das UFO für eine Rückkehr warten. | Der Magnet löst erst am Entwickler den einmaligen Aufbau links aus. |
| Diamant | Magnetanalyse, drei Teile, vierter Fund, Labor und Präsentation sind vorhanden. | Kapitel 3 · Nach dem Einstecken die Suche nach Ersatzfunk freigeben. |
| Wüste | Rotierendes Wüstenplateau, Schlucht, Greifhakenroute, Hitze, Durst und bestehende Wildtiere | Sprühkühlung, Lavarutsche, verbrannte Zentrale, zweiköpfige Schlange und Funkgerät. |
| Rückflug und Schluss | Bestehende Flugstrecke und königliche Figuren sind wiederverwendbar. | Kapitel 3 und Kapitel 4 · Libelle, Diadem, Abschuss, Autoplanet. |

## Entscheidende Stellen im Code

Alle Pfade beginnen unter `Unity/Assets/Scripts`. Dateinamen mit gekürztem Stamm bezeichnen `Fernlicht.<Name>.cs`.

| Quelle | Verhalten im neuen Quellstand |
|---|---|
| `Core/Ending`, `Creatures/Inventor`, `Creatures/Creatures` | `JunglePeace` entspricht `ending >= EndingTold`. `ChooseInventor` wählt den Seilträger. `TickInventor` läuft vor dem normalen Tierverhalten. |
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

Die neue Geschichte setzt hier an. Eine spätere Übergabe an die Königin ändert den Rezeptstand nicht. Details zur Trennung von Besitz und Fortschritt stehen in [ENTWICKLER.md](ENTWICKLER.md).

## Kapselroboter vor dem Absturz

| Abschnitt | Verhalten | Code unter `Unity/Assets/Scripts` |
|---|---|---|
| Figureneditor | Der Roboter schwebt im All. Die Figur steht in seinem offenen Bauch. Rumpf breit und hoch, Kopf, Arme und Beine kurz. | `Rendering/CapsuleBot`, `Story/CapsuleLaunch` |
| Start | Beide Türhälften schließen, der linke Unterarm kommt hoch, der rechte Zeigefinger drückt dreimal den grünen Knopf. Das Flugzeug kommt, der Roboter steigt auf und fliegt mit. 6,8 s, jede Taste überspringt. | `Story/CapsuleLaunch` |
| Bruchlandung | Beim Aufprall fliegen alle Teile auseinander und verglühen. Der linke Arm landet genau in der Ruhelage des Speicherarms. Die Kamera folgt ihm. | `Rendering/CapsuleBot`, `Rendering/Camera` |

Unterarm, Hand und Knopf sind dieselben Modelle wie am Speicherarm (`Rendering/RobotArm`). Speicherstände und `SaveSession` bleiben unverändert. Beim Laden eines Spielstands entfällt der Ablauf.

## Suche im Debug-Menü

Über den Reitern steht ein Suchfeld. Mit Suchbegriff zeigt das Menü nur Treffer aus allen 82 Seiten, ohne Begriff die gewählte Seite. Umsetzung in `Debug/Fernlicht.ToolSearch.cs`, Einbindung in `Debug/Fernlicht.DebugMenu.cs`. Regler, Schlüssel und Vorgaben sind unverändert. Alle Punkte beschreibt [Debugmenu.md](Debugmenu.md).

## Umsetzung von KI-PLAN.md

Die Nummern entsprechen den Abschnitten in [KI-PLAN.md](KI-PLAN.md). Pfade beginnen unter `Unity/Assets/Scripts`. Die Spalte rechts nennt die Seite im Debug-Menü P.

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
| 11 | Erst nach der Magnetanalyse entsteht das Terminal. Schmetterlinge tragen es, Beine hat es nicht. | `Creatures/FieldResearch`, `Story/DiamondCraft` | Workshop Air |
| 12 | Der Diamant schwebt über dem Rucksack, dreht sich, leuchtet und blitzt. | `Player/Stow` | Jewel on Pack |
| 13 | Der Schildkrötenschild fängt je Tierart einen eigenen Anteil des Schadens ab. | `Player/ShieldBlock` | Turtle Shield |
| 14 | Der erhobene Schild spritzt in der Wüste einen Wasserbogen über die Figur. Darunter sinkt die Hitze. | `World/TurtleShower`, `World/Climate` | Turtle Shield, Turtle Spray |
| 15 | Die Libelle beschleunigt, neigt sich und bremst wie ein Hubschrauber. | `Creatures/Dragon`, `Creatures/Approach` | Wreck and Flight, Dragonfly |
| 16 | Die Flugkamera weicht Bäumen, Felsen und Gelände aus. | `Rendering/Camera` | Wreck and Flight |
| 17 | Bei der Ankunft im Ritteruniversum sind die Fäuste ausgerüstet. | `Creatures/Approach`, `World/KnightRealm` | Wreck and Flight |
| 18 | Ob Atmungskanister Levelpunkte geben, ist einstellbar. | `Creatures/Apothecary` | Wreck and Flight |
| 19 | Der König stößt die Figur auch mit Diamant im Gepäck vor das Tor, wenn sie ihn angreift. | `Story/RoyalShove` | bestehende Werte |
| 20 | Die Zelle prallt an Himmelskörpern ab, taumelt, wird überschallschnell und schlägt mit Krater ein. Auf dem Autoplaneten: Schrottplatz mit Bagger und Kran, lebende Autos, Bettler mit Bechern, Grenze und reiche Hälfte. Beide Insassen schreien mit verzerrten Gesichtern. | `Story/CrownFlight`, `Story/CellTumble`, `World/CarPlanet`, `Rendering/Voyage`, `Rendering/PersonRendering` | Cell Tumble, Panic Faces, Scrapyard, Living Cars, Rich and Poor |
