# KI-Plan 03 · Flug und Flugzeug

Ausgangspunkt ist der gelieferte Stand 0b8d263. Die Unity- und Blender-Dateien der drei Pakete stimmten überein. Das gemeinsame Archiv wird direkt in den Projektstamm entpackt. Es enthält nur Änderungen und Ergänzungen. Es sind keine Löschungen nötig.

Nach dem Andocken streckt der Roboter die Arme vor und schließt die Fäuste. Im Kampf übernimmt die Zielsteuerung. Die Stiefel ziehen sich am Sprunggelenk zurück und geben die Düsen frei. Vor der Bruchlandung wird die ursprüngliche Haltung wiederhergestellt. Das Wrackmodell bleibt erhalten.

Das neue Flugzeug hat zusätzliche Rumpfquerschnitte, Flügelfugen, Nieten, Fensterbeschläge, Düsendetails und Leitwerksmarkierungen. Die Dachmulde wird in Unity anhand der Kapselmaße geformt. Surface sharpness verstärkt die Unterschiede der benachbarten Vertexfarben. Die Werte für Detailstufe, Einbau und Flughaltung stehen unter Robot Launch. Für einen erneuten Export aus dem Projektstamm genügt `blender -b -noaudio -P Blender/build_flight_fit.py`.

## Prüfstand

Blender 4.3.2 hat fünf Modelle zweimal bytegleich exportiert. Die feine Variante hat 33.892 Dreiecke, die einfache 11.144. Indizes, gültige Koordinaten und die Übereinstimmung der 1.082 Beinpunkte vor der Umwandlung wurden geprüft. Die beiden Bilder zeigen das alte und neue Modell in Blender mit identischer Kamera bei 1280 × 800. Die Dachform wurde dafür mit der Standardformel nachgebildet. Die Unity-Beleuchtung und der Schärferegler sind darin nicht simuliert.

Ein separater Blender-Test der nachgebildeten Dachform prüfte Dreiecksüberschneidungen mit Rumpf, beiden geschlossenen Türhälften und Becken. Beide Detailstufen und die jeweiligen Grenzwerte von Tiefe, Rumpfstreckung, Längsversatz, Breite und Neigung ergaben 256 Bauteilprüfungen ohne Überschneidung. Das deckt weder Zwischenbilder noch Arme, Kopf oder Ausrüstung ab.

FernGear.CheckCapsuleAlone prüft über FernIntroCheck zusätzlich die neuen Modelle, Flugpose und Rückstellung. Offen sind die Ausführung in Unity, die Bildfolge im Kampf und bei der Landung mit FernGear.ShowIntroAlone sowie die Bildrate auf dem Steam Deck.

Die statische Prüfung der geänderten C#-Dateien auf ausgeglichene Klammern und der 42 neuen Regler auf Deklaration, Registrierung und Verwendung war erfolgreich. Unity 6000.3.10f1, .NET und CSharpier standen nicht zur Verfügung. C#-Kompilierung, Spieltests, Controller-Abnahme und Leistung sind unbestätigt. Kein Windows-Build.

## Betroffene Dateien

- `Blender/build_flight_fit.py`
- `Blender/hero_robot.py`
- `Blender/world_sites.py`
- `Unity/Assets/Editor/FernIntroCheck.cs`
- `Unity/Assets/Resources/FlightFit.bytes`
- `Unity/Assets/Resources/FlightFit.bytes.meta`
- `Unity/Assets/Scripts/Debug/Fernlicht.EditorTuning.cs`
- `Unity/Assets/Scripts/Fernlicht.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.CapsuleBot.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.Scene.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.SpaceFlight.cs`
- `Unity/Assets/Scripts/Story/Fernlicht.CapsuleLaunch.cs`
- `Unity/Assets/Scripts/Story/Fernlicht.SpaceFlight.cs`
- `mds/Debugmenu.md`
- `mds/KI-PLAN03/Flugzeug-vorher.png`
- `mds/KI-PLAN03/Flugzeug-nachher.png`
