# 09 · Party und Entwicklung des Bikes

## Dokumentation der Nachträge

Die zugehörigen Pläne beschreiben [Grafikmenü](mds/KI-PLAN-01.md), [Antriebe](mds/KI-PLAN-03.md), [Selbstopfer und Landung](mds/KI-PLAN-04.md), [Weltraumtrümmer](mds/KI-PLAN-05.md), [Ton](mds/KI-PLAN-06.md), [Spiegel](mds/KI-PLAN-08.md) und [Dachparty](mds/KI-PLAN-09.md). Der [Prüfkatalog](mds/BUGFIXES.md) trennt die Datenprüfungen von der offenen Abnahme in Unity.

## Weitere Prüfpunkte

Am rechten Boulevard zwischen Villa und Pokalgarten die NPC-Show prüfen. Die beiden Luxusmaschinen wechseln zwischen Wheelies mit Rauch und Sprüngen. Auf volle Drehungen in beide Richtungen und gerade Landungen vor den Kurven achten. Das dritte Motorrad fährt auf der Loopingbahn. Unter City Look die Anzahl von 0 bis 3, Rauch und Zeiten testen. Am Flughafen frontal und seitlich gegen die beiden geschlossenen Zufahrten fahren. Die Einfahrt in die Stadt bleibt unabhängig davon durchbrechbar.

## Einbau und Prüfstand

Dieses kumulative Update für Where Is Home enthält die gemeinsamen Änderungen aus KI-PLAN 08 und 09 samt Nachträgen. Basis ist 0b8d263 mit den bereits angewendeten Paketen 1–3 und 4–7. Das frühere Paket 8–9 ist nicht zusätzlich erforderlich.

Unity schließen, vorher eine Sicherung anlegen und im Projektstamm mit den Verzeichnissen Unity, Blender und mds entpacken. Eigene Änderungen an gleichnamigen Dateien vor dem Ersetzen vergleichen. Alle erzeugten Modelle und Texturen sind enthalten. Die Einstellungen stehen in mds/Debugmenu.md.

Die Python- und Blender-Generatoren wurden ausgeführt. Die Datenprüfung umfasst Modellindizes, endliche Koordinaten, Radzuordnungen, beide 4096 × 2048 großen RGB-Karten, neue Unity-GUIDs und die Klammerstruktur des geänderten Codes. Der Editor, die .NET-Werkzeuge und der Windows-Build standen hier nicht zur Verfügung. Die Tests im Editor sind vorbereitet. Bildqualität, Ton, Kollisionsgrenzen, Leistung und Kompilierung sind dort noch zu prüfen.

## Party

Die Party läuft schon bei der Einfahrt in die Stadt. Am Aufzug ist die Musik unten leise und wird während der Auffahrt lauter. Die Rückfahrt beendet nur den Besuch. Tanz, Licht und Clown laufen weiter.

Das Bike fährt auf dem Deck standardmäßig höchstens 4 m/s. Unter Sky Party sind Tempolimit und Auftrittsintervall des Schrottclowns einstellbar. Der Schrottclown bittet die Tänzer um Trinkgeld. Beim Verbeugen auf die Blickrichtung der Gäste und die Bälle achten. Für den Dialog auf zwölf Meter nähern und die Gesprächsbereiche von Bar und Rich Girl verlassen.

Nach der Wäsche am Türsteher vorbei zum Aufzug fahren. Auf dem 48 × 40 m großen Deck führen die Wege links zur Bar und rechts zum pinken Coupé. Der Pool liegt hinten rechts, der DJ hinter der Tanzfläche. Die Gäste verwenden den Fahrzeugmaßstab des Spiels.

Mit E oder X den Eimer holen, der Gastgeberin überreichen und nochmals drücken. Der Korken fliegt heraus, anschließend trinkt sie und berührt das Bike mit ihrem Scheibenwischer. Die Karosserie des Bikes erhält nach der Wäsche 30 Prozent Farbe, beim Aufstieg 50 Prozent und nach dem Abschluss 70 Prozent. Die Regler stehen unter Yard Bike. Ein erneuter Besuch erhöht den Wert nicht weiter. Der Fortschritt wird mit dem regulären Terminal-Spielstand gespeichert.

FernHolo.Plan89 prüft die Bilder, die Interaktion und die Lackstufen. Zusätzlich die Wege mit Controller abfahren und bei veränderter Fahrzeuggröße Abstände zu Gästen, Theke, Geländer und Aufzug kontrollieren.

## Intro und Bruchlandung

Der Roboter unterbricht das Feuer 1,45 Sekunden vor dem Treffer, hebt sich schützend über die Kabine und fängt den Schuss mit dem Rücken ab. Beim Absturz bleiben die Arme um die Kabine. Nach dem Aufprall folgt die Kamera dem Speicherarm und dem Terminal. Die Flugzeiten und Höhen unter Robot Crash gelten weiterhin. Die Übergabe wartet auf beide Teile einschließlich des Nachfederns.

Unter Intro Flight mit Final hit prüfen, anschließend mit reduzierter Bewegung wiederholen. FernHolo.Plan47 enthält Bildproben für Schutzpose, Einschlag, Absturz und beide Teile. FernHolo.Plan89 prüft die Mischwerte vor und nach der Fahrt. Für den Hörtest vor dem Aufzug warten und nach einer Rückfahrt erneut einsteigen. Die Unity-Prüfungen wurden hier nicht ausgeführt.

## Erweiterte Grafik

Im Pausenmenü unter Graphics → Advanced graphics lassen sich die sieben Effekte sofort umschalten. Back to graphics führt zurück. Reset graphics auf der Unterseite setzt nur die sieben Effekte zurück. Der Reset auf der Hauptseite setzt auch Auflösung und Bildrate zurück. Die Einstellungen liegen pro Gerät unter fernlicht.screen.fx.* und überstehen einen Spielneustart.

| Schalter | Wirkung | PC / Mobil |
| --- | --- | --- |
| Procedural noise | Leichte Maserung auf nahen Flächen | an / aus |
| Ambient occlusion | Lokale Abschattung aus der vorhandenen Sonnenhöhenkarte. Auf verdeckten Flächen und außerhalb der Karte eingeschränkt. | aus / aus |
| Soft shadows | Gefilterte Schattenkanten. Aus wählt eine einzelne Tiefenabfrage. | an / an |
| Subsurface scattering | Vereinfachtes Durchlicht für markierte Haut und Pflanzen im Gegenlicht | aus / aus |
| Volumetric light | Sonnenlicht im Nebel, sechs Abtastungen pro Strahl, drei bei Simple graphics | aus / aus |
| Motion blur | Kameraschwenks im Spiel. Bei reduzierter Bewegung, im Menü und bei Kameraschnitten aus. | aus / aus |
| Color grading | Farbstimmung je Biom, Stärke unter Display → Screen effects | an / an |

Stadtspiegel verwenden die bisherigen Werte unter P → City Photos. Das Meer verwendet den ursprünglichen Glanz ohne zusätzliche Kamera.

FernHolo.AdvancedGraphics prüft Speicherung und Rücksetzen im Windows-Editor. Zusätzlich am Ufer, in der Stadt, unter Bäumen und bei Kameraschwenks vergleichen. Die Shader wurden mit einem externen HLSL-Testaufbau geprüft. Unity-Import, Bildvergleich und Bildrate sind offen.

## Gestaltung der Antriebe und Trümmer

Flugzeug, Rücken und Füße teilen sich einen kräftigen Düsenrand, sichtbare Rippen und einen gebündelten Strahl mit Schubringen. Die Form bleibt aus der Spielkamera erkennbar. Im All zeigen das helle Triebwerk und das Rumpfstück feinere Rundungen, ein Schaufelrad und ein eingefasstes Bullauge. Die sichtbaren Facetten bleiben Teil des Spielstils.

## Modellquellen

Blender/build_thrust.py erzeugt FluxDrive.bytes. Blender/build_sky.py erzeugt SkyModels.bytes mit den überarbeiteten Modellen skyTurbine und skyFragment. Die fertigen Ressourcen sind enthalten. Beide Generatoren verwenden die Blender-Hilfsdateien des bestehenden Projekts.

Die vorbereiteten Ressourcen genügen zum Spielen. Für den Neuaufbau unter Blender 4.3.2 die Generatoren build_highway.py, build_errands.py, build_planet.py, build_skyclub.py, build_running_gear.py, build_recovery.py, build_badlands.py, build_juniors.py, build_press.py und build_k9.py im Ordner Blender in dieser Reihenfolge verwenden. build_club.py läuft mit Python. build_planet_atlases.py benötigt Python mit NumPy und SciPy.
