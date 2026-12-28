# Go Home · Was der Unity-Quellstand bereits mitbringt

**28.12.2026 · Quellstand.** Die Übersicht beschreibt den Code und die Ressourcen der vier Kapitel. Prüfergebnisse stehen in [BUGFIXES.md](BUGFIXES.md). Einstieg über [CLAUDE.md](CLAUDE.md).

## Spielreihenfolge und Änderungsgrenzen

| Abschnitt | Ausgangspunkt | Änderung im Projekt |
|---|---|---|
| Absturz und Dschungel | Zufallswelt mit festem Seed, Heimbiom am Wrack, Schlafen, Kämpfen, Seilträger, Gorillarettung und friedliche Tiere | [1](KI-PLAN.md) · Derselbe Affe untersucht ab dem Frieden das Wrack. |
| Erste Antenne | Eisbanane für den Gorilla, Eisarme gegen den Jeti, Antenne am Rucksack, automatischer Ruf des Erddrachen und Lichtring zur Burg | Erster Ruf und ursprüngliche Wartezeit bleiben erhalten. |
| Holzburg | Ein Angriff auf das Königspaar führt zum Wurf, der grüne Drache fängt die Figur. Der Inuit reitet den Eisdrachen. | [2](KI-PLAN2.md) · Gewitter, Antennenbruch und misslungener Rettungsgriff während des Flugs. |
| Wasser und Gorillas | Absturz, versinkende Drachen, Schwimmen mit den Sprungstiefeln, Riff, Kugelfisch, Koalas, Gorillas, Tempel, Schlüssel und UFO | Ablauf erhalten. Der Tod des grünen Drachen sperrt seine spätere Wiederkehr. |
| Zweiter Burgbesuch | Der Inuit sitzt in der Eiszelle. Ein Troll bewacht den lebenden Schild. Der König kann die Figur fortstoßen. | [1](KI-PLAN.md) · Der ausgeknockte Troll behält seine Lage über Ortswechsel hinweg. |
| Magnet und Heimkehr | Schild lenkt Magie zur Elster, Magnet haftet am Panzer. Das UFO kracht ins Iglu. Ohne Magnet kann das UFO für eine Rückkehr warten. | Der Magnet löst erst am Entwickler den einmaligen Aufbau links aus. |
| Diamant | Magnetanalyse, drei Teile, vierter Fund, Labor und Präsentation sind vorhanden. | [3](KI-PLAN3.md) · Nach dem Einstecken die Suche nach Ersatzfunk freigeben. |
| Wüste | Rotierendes Wüstenplateau, Schlucht, Greifhakenroute, Hitze, Durst und bestehende Wildtiere | Sprühkühlung, Lavarutsche, verbrannte Zentrale, zweiköpfige Schlange und Funkgerät. |
| Rückflug und Schluss | Bestehende Flugstrecke und königliche Figuren sind wiederverwendbar. | [3](KI-PLAN3.md) und [4](KI-PLAN4.md) · Libelle, Diadem, Abschuss, Autoplanet. |

## Entscheidende Stellen im Code

Alle Pfade beginnen unter `Unity/Assets/Scripts`. Dateinamen mit gekürztem Stamm bezeichnen `Fernlicht.<Name>.cs`.

| Quelle | Verhalten im neuen Quellstand |
|---|---|
| `Core/Ending`, `Creatures/Inventor`, `Creatures/Creatures` | `JunglePeace` entspricht `ending >= EndingTold`. `ChooseInventor` wählt den Seilträger. `TickInventor` läuft vor dem normalen Tierverhalten. |
| `Creatures/FieldResearch`, `Story/DiamondCraft` | Ab Dschungelfrieden untersucht der Affe das Wrack. `workshopStage` trennt Rundgang, Montage und fertigen Monitor. Der linke Standort bleibt fest, die Anzeige wendet sich der Kamera zu. |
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
