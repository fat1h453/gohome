# Where Is Home · Update 04–07

1. Projekt sichern und Unity schließen. Zuerst KI-PLAN1-3-FINISHED.rar anwenden, sofern noch nicht geschehen.
2. Dieses Archiv in den Projektstamm mit den Verzeichnissen Unity, Blender und mds entpacken. Es enthält ausschließlich neue und geänderte Dateien. Abweichende eigene Änderungen vorher zusammenführen. Ein Überschreiben ersetzt die jeweiligen Dateien vollständig.
3. Das Unterverzeichnis Unity in Unity 6000.3.10f1 öffnen. Konsole prüfen. Debug-Sprünge ersetzen den laufenden Spielzustand. Ungespeicherter Fortschritt kann verloren gehen.
4. Zur Abnahme in einer Projektkopie die Editor-Methode `FernHolo.Plan47` mit `-batchmode -muteaudio -projectPath <Unity-Projekt> -executeMethod FernHolo.Plan47` ausführen. Grafik aktiviert lassen. Der Test beendet den Editor selbst und schreibt Bilder nach FERN_OUT oder Temp/FernHolo. Weitere Prüfungen sind FernHolo.Stage, FernHolo.Errands und FernHolo.Planet. Getrennt ausführen. Für Hörtests das Spiel mit Ton starten.

## Geprüft

- Vier RAR-Quellen entpackt und dateiweise verglichen. Neue Modelle auf Indexgrenzen, Dreiecke und endliche Koordinaten geprüft. 1.420 Modellnamen im Ressourcenbestand ausgewertet. Das RGB-Raster umfasst 1.572.864 Bytes.
- Neue GUIDs auf Eindeutigkeit geprüft. Klammerprüfung für geänderte C#- und Shaderdateien sowie statische Zuordnung der Regler zu Feldern und Verwendungen bestanden. Signalzeiten separat nachgerechnet.
- Unity, .NET SDK und CSharpier standen nicht zur Verfügung. Kein C#- oder Shader-Build, kein Editor-Test, keine Sicht- oder Hörabnahme, kein Controller- oder Steam-Deck-Test. 60 fps bei 1280 × 800 sind ein Ziel und noch nicht belegt. Kein Windows-Build.

## Gemeinsame Änderungen gegenüber 1–3

- `Blender/build_sky.py`
- `Unity/Assets/Editor/FernErrands.cs`
- `Unity/Assets/Editor/FernStage.cs`
- `Unity/Assets/Resources/EarthAtlas.bytes`
- `Unity/Assets/Resources/EarthAtlas.bytes.meta`
- `Unity/Assets/Resources/Island.shader`
- `Unity/Assets/Resources/Orbit.bytes`
- `Unity/Assets/Resources/Orbit.bytes.meta`
- `Unity/Assets/Resources/Weather.shader`
- `Unity/Assets/Scripts/Audio/Fernlicht.RichMusic.cs`
- `Unity/Assets/Scripts/Audio/Fernlicht.TaleSound.cs`
- `Unity/Assets/Scripts/Debug/Fernlicht.ChapterJumps.cs`
- `Unity/Assets/Scripts/Debug/Fernlicht.DebugChapters.cs`
- `Unity/Assets/Scripts/Debug/Fernlicht.DebugMenu.cs`
- `Unity/Assets/Scripts/Debug/Fernlicht.PlanTuning.cs`
- `Unity/Assets/Scripts/Debug/Fernlicht.SpaceFlightTuning.cs`
- `Unity/Assets/Scripts/Fernlicht.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.Camera.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.CapsuleBot.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.ChapterEffects.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.Heaven.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.Scene.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.SpaceFlight.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.Voyage.cs`
- `Unity/Assets/Scripts/Story/Fernlicht.CapsuleLaunch.cs`
- `Unity/Assets/Scripts/Story/Fernlicht.Cinema.cs`
- `Unity/Assets/Scripts/Story/Fernlicht.City.cs`
- `Unity/Assets/Scripts/Story/Fernlicht.CrownFlight.cs`
- `Unity/Assets/Scripts/Story/Fernlicht.Motorbike.cs`
- `Unity/Assets/Scripts/Story/Fernlicht.SpaceFlight.cs`
- `Unity/Assets/Scripts/Story/Fernlicht.Story.cs`
- `Unity/Assets/Scripts/Story/Fernlicht.YardWake.cs`
- `Unity/Assets/Scripts/UI/Fernlicht.Intro.cs`
- `Unity/Assets/Scripts/World/Fernlicht.CarPlanet.cs`
- `Unity/Assets/Scripts/World/Fernlicht.YardWeather.cs`
- `mds/Debugmenu.md`
