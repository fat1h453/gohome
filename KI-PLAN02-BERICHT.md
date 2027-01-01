# KI-Plan 02 · Roboter und Werkzeuge

Ausgangspunkt ist der gelieferte Stand 0b8d263. Die Unity- und Blender-Dateien der drei Pakete stimmten überein. Das gemeinsame Archiv wird direkt in den Projektstamm entpackt. Es enthält nur Änderungen und Ergänzungen. Es sind keine Löschungen nötig.

Kamm, Schere, Schaumspender, Trimmer und Messer haben getrennte Anstellwinkel. Unter Robot Barber zeigt Preview 1 das Frisieren, 2 den Trimmer und 3 die Rasur an, solange P geöffnet ist. 0 beendet die Vorschau. Die Schlagrichtung wird aus Schulter und Ziel bestimmt. Die Drehkorrektur erfolgt um die Schlagachse. Der Bogen verschwindet am Trefferpunkt.

Beim Ausfahren hebt sich der Monitor über das Halsgelenk. Die Zwischenpunkte der Hydraulik bleiben hinter dem ausgefahrenen Bildschirm. Beim Flugzeugruf fahren die Ellbogen seitlich vor die Brust. Die Fingerspitze zielt auf die transformierte Knopfoberseite. Regler stehen unter Robot Die, Robot Screen und Robot Launch.

## Prüfstand

Die Maße von Kopf, Buchse, Bildschirm und Hand wurden aus den Modellressourcen ausgelesen. Für die Posen wurden die vorhandenen Gelenke und Modelle verwendet. Offen sind die Unity-Bildfolgen von vorn und von der Seite, der Schlag mit gedrehter Plattform, die Monitordrehung und die drei Tastendrücke mit extremen Reglerwerten. Vorhandene Einstiege sind FernGear.ShowEditorAlone und FernGear.ShowCapsuleAlone mit FERN_OUT als Bildordner.

Die statische Prüfung der geänderten C#-Dateien auf ausgeglichene Klammern und der 42 neuen Regler auf Deklaration, Registrierung und Verwendung war erfolgreich. Unity 6000.3.10f1, .NET und CSharpier standen nicht zur Verfügung. C#-Kompilierung, Spieltests, Controller-Abnahme und Leistung sind unbestätigt. Kein Windows-Build.

## Betroffene Dateien

- `Unity/Assets/Scripts/Debug/Fernlicht.EditorTuning.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.BotBarber.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.BotPanel.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.CapsuleBot.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.CapsuleService.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.PersonRendering.cs`
- `Unity/Assets/Scripts/Story/Fernlicht.CapsuleLaunch.cs`
- `mds/Debugmenu.md`
