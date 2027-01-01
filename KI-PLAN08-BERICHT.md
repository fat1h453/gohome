# 08 · Fahrt, Stadt und Waschstraße

## Weitere Prüfpunkte

Am rechten Boulevard zwischen Villa und Pokalgarten die NPC-Show prüfen. Die beiden Luxusmaschinen wechseln zwischen Wheelies mit Rauch und Sprüngen. Auf volle Drehungen in beide Richtungen und gerade Landungen vor den Kurven achten. Das dritte Motorrad fährt auf der Loopingbahn. Unter City Look die Anzahl von 0 bis 3, Rauch und Zeiten testen. Am Flughafen frontal und seitlich gegen die beiden geschlossenen Zufahrten fahren. Die Einfahrt in die Stadt bleibt unabhängig davon durchbrechbar.

## Einbau und Prüfstand

Dieses kumulative Update für Where Is Home enthält die gemeinsamen Änderungen aus KI-PLAN 08 und 09 samt Nachträgen. Basis ist 0b8d263 mit den bereits angewendeten Paketen 1–3 und 4–7. Das frühere Paket 8–9 ist nicht zusätzlich erforderlich.

Unity schließen, vorher eine Sicherung anlegen und im Projektstamm mit den Verzeichnissen Unity, Blender und mds entpacken. Eigene Änderungen an gleichnamigen Dateien vor dem Ersetzen vergleichen. Alle erzeugten Modelle und Texturen sind enthalten. Die Einstellungen stehen in mds/Debugmenu.md.

Die Python- und Blender-Generatoren wurden ausgeführt. Die Datenprüfung umfasst Modellindizes, endliche Koordinaten, Radzuordnungen, beide 4096 × 2048 großen RGB-Karten, neue Unity-GUIDs und die Klammerstruktur des geänderten Codes. Der Editor, die .NET-Werkzeuge und der Windows-Build standen hier nicht zur Verfügung. Die Tests im Editor sind vorbereitet. Bildqualität, Ton, Kollisionsgrenzen, Leistung und Kompilierung sind dort noch zu prüfen.

## Abnahmefahrt

1. Im Intro sind die Erde und ein eigener, gleichbleibender Zielglobus mit fünf Biomen zu sehen. Die Landkarte im Weltraum ist eine feste Gestaltung. Die einzelnen Spielwelten behalten ihre bisherigen Seeds.
2. Auf dem Highway die Kamera mit Maus oder rechtem Stick schwenken. Die Seitenstreifen zeigen Ödland, Müll, Ratten, Kakteen und eine Festnahme. Nach dem Durchbruch mit gehaltenem Gas die Bremsung bis zum Stillstand beobachten.
3. Links in die Waschstraße einfahren. Das schmutzige Bike wird ausgerichtet und fotografiert. Nach der Wäsche zeigt der Bot den alten Zustand neben dem Handspiegel. Erst jetzt Gas loslassen und erneut drücken. Der Bot faltet die zwei Fotos zur Collage und fliegt zum Werbepodest. Am Motorrad hängt keine Bildplakette. Frühere Spielstände ohne Foto enthalten kein rekonstruierbares Vorherbild.
4. Rechts liegen Kinderfußball, Spielzeug aus Frontteilen eines Wracks und der Spritbrunnen. Zwei Luxuswagen verschütten Sprit, die anderen spielen im Becken. Zwei blasse Fahrzeuge flehen mit leeren Bechern. Die Streife weist sie ab. Hundestreifen schnüffeln und bellen bei Annäherung. Der Ton wird im Spiel erzeugt.
5. Die Gold-Drohne reagiert auf längeres Stehen am Boulevard und auf VIP-Plätzen. Unabhängig davon erscheinen bettelnde Schrottwagen. Eine Aufsicht hebt sie magnetisch auf einen Transportanhänger. Die Sperre öffnet die Mitte für den Transport. Links vor dem Palast presst die Anlage Wracks zu Ballen. Zwei Hubschrauber liefern diese zum Schrottplatz. Die sichtbaren Ballen sind auf drei begrenzt.
6. In der Luft sind unterschiedliche Flugrouten und ein Augenballon mit fotografierenden Passagieren zu sehen. Globale Blitze und reduzierte Bewegung beachten.

## Technik

Für fahrende Wagen bestimmen zurückgelegter Weg, Kurvenradius und Radabstand die Raddrehung, Lenkung und Neigung. Die Fahrwege sind geführt. Unity-Kollisionskörper ergänzen die eigenen Spielabfragen. Für Fahrzeuge und bewegliche Objekte werden vereinfachte Körper verwendet. Statische Flächen erhalten MeshCollider. Effekte wie Licht, Schaum, Dampf und Spritzer bleiben durchlässig. Die räumliche Aktivierung folgt den geladenen und sichtbaren Bereichen. Die Tiefgarage hat getrennte Wandflächen. Stellplätze nutzen dieselben Varianten wie die NPCs.

Editor-Prüfungen mit Grafik einzeln über FernHolo.Plan47, FernHolo.Planet, FernHolo.Routine und FernHolo.Plan89 ausführen. Insbesondere die Spiegel mit unterschiedlichen Blickwinkeln, den Kamerawechsel, die Durchfahrt an der Sperre und die Bildrate in der Stadt prüfen.

## Spiegel und Grafikoptionen

Die Stadtspiegel verwenden die bisherigen Einstellungen unter **P → City Photos**. Die Aufnahmen und der Vergleichsspiegel bleiben unabhängig von den Grafikoptionen.

Der Kamerabot erfasst das eigene Bike und die Personen separat von Halle, Verkehr und Spiegeln. Er prüft die Aufnahme auf Fahrzeug, Kontrast und sichtbare Bilddetails. Nach einem Fehlversuch zeichnet er direkt in die Bildtextur. Nach insgesamt drei Fehlversuchen läuft die Wäsche weiter und die Konsole meldet den Fehler. Der erste Platz bleibt dann frei. Die Vergleichskamera steht außerhalb der Halle.

FernHolo.Plan89 prüft die beiden Abzüge und die Ablage am Podest. Alte Spielstände ohne brauchbares Vorherfoto benötigen einen Durchgang ab einem Stand vor der Wäsche. Ein früheres Fremdmotiv mit genügend Kontrast kann die Bildprüfung weiterhin passieren.

Die sieben Grafikoptionen, Standardwerte und Abhängigkeiten stehen in [Debugmenu.md](mds/Debugmenu.md). Die Weiterfahrt zum Aufzug, die laufende Party und das Intro beschreibt [KI-PLAN09-BERICHT.md](KI-PLAN09-BERICHT.md).

## Enthaltene Änderungen

Die Liste umfasst das vollständige kumulative Paket einschließlich der beiden Berichte und der ergänzten Projektdokumentation.

- Blender/build_airfence.py
- Blender/build_badlands.py
- Blender/build_clown.py
- Blender/build_club.py
- Blender/build_errands.py
- Blender/build_highway.py
- Blender/build_juniors.py
- Blender/build_k9.py
- Blender/build_planet_atlases.py
- Blender/build_press.py
- Blender/build_recovery.py
- Blender/build_running_gear.py
- Blender/build_sky.py
- Blender/build_skyclub.py
- Blender/build_stunts.py
- Blender/build_thrust.py
- KI-PLAN08-BERICHT.md
- KI-PLAN09-BERICHT.md
- Unity/Assets/Editor/FernPlanet.cs
- Unity/Assets/Editor/FernRoutine.cs
- Unity/Assets/Editor/FernStage.cs
- Unity/Assets/Resources/AirFence.bytes
- Unity/Assets/Resources/AirFence.bytes.meta
- Unity/Assets/Resources/Badlands.bytes
- Unity/Assets/Resources/Badlands.bytes.meta
- Unity/Assets/Resources/Bays_cityCore.txt
- Unity/Assets/Resources/Bays_cityCore.txt.meta
- Unity/Assets/Resources/Bays_richTowerA.txt
- Unity/Assets/Resources/Bays_richTowerA.txt.meta
- Unity/Assets/Resources/Bays_richTowerB.txt
- Unity/Assets/Resources/Bays_richTowerB.txt.meta
- Unity/Assets/Resources/Bays_richTowerC.txt
- Unity/Assets/Resources/Bays_richTowerC.txt.meta
- Unity/Assets/Resources/Bays_villaGarage.txt
- Unity/Assets/Resources/Bays_villaGarage.txt.meta
- Unity/Assets/Resources/BiomeLens.shader
- Unity/Assets/Resources/ClubModels.bytes
- Unity/Assets/Resources/ClubModels.bytes.meta
- Unity/Assets/Resources/ClubPrint.shader
- Unity/Assets/Resources/ClubPrint.shader.meta
- Unity/Assets/Resources/EarthAtlas.bytes
- Unity/Assets/Resources/ErrandModels.bytes
- Unity/Assets/Resources/FluxDrive.bytes
- Unity/Assets/Resources/FluxDrive.bytes.meta
- Unity/Assets/Resources/HighwayModels.bytes
- Unity/Assets/Resources/Island.shader
- Unity/Assets/Resources/Juniors.bytes
- Unity/Assets/Resources/Juniors.bytes.meta
- Unity/Assets/Resources/K9Models.bytes
- Unity/Assets/Resources/K9Models.bytes.meta
- Unity/Assets/Resources/LandingAtlas.bytes
- Unity/Assets/Resources/LandingAtlas.bytes.meta
- Unity/Assets/Resources/Pierrot.bytes
- Unity/Assets/Resources/Pierrot.bytes.meta
- Unity/Assets/Resources/PlanetModels.bytes
- Unity/Assets/Resources/PressLine.bytes
- Unity/Assets/Resources/PressLine.bytes.meta
- Unity/Assets/Resources/Recovery.bytes
- Unity/Assets/Resources/Recovery.bytes.meta
- Unity/Assets/Resources/RunningGear.bytes
- Unity/Assets/Resources/RunningGear.bytes.meta
- Unity/Assets/Resources/SkyClub.bytes
- Unity/Assets/Resources/SkyClub.bytes.meta
- Unity/Assets/Resources/SkyModels.bytes
- Unity/Assets/Resources/SkyModels.bytes.meta
- Unity/Assets/Resources/Stunts.bytes
- Unity/Assets/Resources/Stunts.bytes.meta
- Unity/Assets/Scripts/Audio/Fernlicht.ClubMusic.cs
- Unity/Assets/Scripts/Audio/Fernlicht.ClubMusic.cs.meta
- Unity/Assets/Scripts/Audio/Fernlicht.TaleSound.cs
- Unity/Assets/Scripts/Core/Fernlicht.Save.cs
- Unity/Assets/Scripts/Debug/Fernlicht.ClubTuning.cs
- Unity/Assets/Scripts/Debug/Fernlicht.ClubTuning.cs.meta
- Unity/Assets/Scripts/Debug/Fernlicht.DebugChapters.cs
- Unity/Assets/Scripts/Debug/Fernlicht.PlanetTuning.cs
- Unity/Assets/Scripts/Debug/Fernlicht.SpaceFlightTuning.cs
- Unity/Assets/Scripts/Debug/Fernlicht.Tools.cs
- Unity/Assets/Scripts/Fernlicht.cs
- Unity/Assets/Scripts/Rendering/Fernlicht.Batches.cs
- Unity/Assets/Scripts/Rendering/Fernlicht.Camera.cs
- Unity/Assets/Scripts/Rendering/Fernlicht.CapsuleBot.cs
- Unity/Assets/Scripts/Rendering/Fernlicht.CityPhotos.cs
- Unity/Assets/Scripts/Rendering/Fernlicht.CityPhotos.cs.meta
- Unity/Assets/Scripts/Rendering/Fernlicht.PersonRendering.cs
- Unity/Assets/Scripts/Rendering/Fernlicht.Quality.cs
- Unity/Assets/Scripts/Rendering/Fernlicht.Scene.cs
- Unity/Assets/Scripts/Rendering/Fernlicht.SpaceFlight.cs
- Unity/Assets/Scripts/Story/Fernlicht.BikeCamera.cs
- Unity/Assets/Scripts/Story/Fernlicht.BikePhysics.cs
- Unity/Assets/Scripts/Story/Fernlicht.City.cs
- Unity/Assets/Scripts/Story/Fernlicht.Club.cs
- Unity/Assets/Scripts/Story/Fernlicht.Club.cs.meta
- Unity/Assets/Scripts/Story/Fernlicht.Motorbike.cs
- Unity/Assets/Scripts/Story/Fernlicht.PlanetStory.cs
- Unity/Assets/Scripts/Story/Fernlicht.Rider.cs
- Unity/Assets/Scripts/Story/Fernlicht.SpaceFlight.cs
- Unity/Assets/Scripts/UI/Fernlicht.Overlay.cs
- Unity/Assets/Scripts/UI/Fernlicht.ScreenOptions.cs
- Unity/Assets/Scripts/UI/Fernlicht.Texts.cs
- Unity/Assets/Scripts/World/Fernlicht.AxleMap.cs
- Unity/Assets/Scripts/World/Fernlicht.AxleMap.cs.meta
- Unity/Assets/Scripts/World/Fernlicht.Badlands.cs
- Unity/Assets/Scripts/World/Fernlicht.Badlands.cs.meta
- Unity/Assets/Scripts/World/Fernlicht.CarErrands.cs
- Unity/Assets/Scripts/World/Fernlicht.CarPlanet.cs
- Unity/Assets/Scripts/World/Fernlicht.CityAir.cs
- Unity/Assets/Scripts/World/Fernlicht.CityGlances.cs
- Unity/Assets/Scripts/World/Fernlicht.CityLife.cs
- Unity/Assets/Scripts/World/Fernlicht.FuelFeast.cs
- Unity/Assets/Scripts/World/Fernlicht.FuelFeast.cs.meta
- Unity/Assets/Scripts/World/Fernlicht.GoldDrone.cs
- Unity/Assets/Scripts/World/Fernlicht.HardBraking.cs
- Unity/Assets/Scripts/World/Fernlicht.Juniors.cs
- Unity/Assets/Scripts/World/Fernlicht.Juniors.cs.meta
- Unity/Assets/Scripts/World/Fernlicht.MotorColliders.cs
- Unity/Assets/Scripts/World/Fernlicht.MotorColliders.cs.meta
- Unity/Assets/Scripts/World/Fernlicht.Planet.cs
- Unity/Assets/Scripts/World/Fernlicht.PoliceDogs.cs
- Unity/Assets/Scripts/World/Fernlicht.PoliceDogs.cs.meta
- Unity/Assets/Scripts/World/Fernlicht.PressLine.cs
- Unity/Assets/Scripts/World/Fernlicht.PressLine.cs.meta
- Unity/Assets/Scripts/World/Fernlicht.Recovery.cs
- Unity/Assets/Scripts/World/Fernlicht.Recovery.cs.meta
- Unity/Assets/Scripts/World/Fernlicht.ScrapYard.cs
- Unity/Assets/Scripts/World/Fernlicht.Snobs.cs
- Unity/Assets/Scripts/World/Fernlicht.Stunts.cs
- Unity/Assets/Scripts/World/Fernlicht.Stunts.cs.meta
- Unity/Assets/Scripts/World/Fernlicht.VehicleMotion.cs
- Unity/Assets/Scripts/World/Fernlicht.VehicleMotion.cs.meta
- Unity/Assets/Scripts/World/Fernlicht.YardWeather.cs
- mds/BESTAND.md
- mds/BUGFIXES.md
- mds/CLAUDE.md
- mds/Debugmenu.md
- mds/ENTWICKLER.md
- mds/KI-PLAN-01.md
- mds/KI-PLAN-03.md
- mds/KI-PLAN-04.md
- mds/KI-PLAN-05.md
- mds/KI-PLAN-06.md
- mds/KI-PLAN-08.md
- mds/KI-PLAN-09.md
- mds/KI-PLAN.md
- mds/POTENZIELLE-PROBLEME.md
- mds/README.md
