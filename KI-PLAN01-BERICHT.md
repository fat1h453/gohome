# KI-Plan 01 · Figureneditor und Optionen

Ausgangspunkt ist der gelieferte Stand 0b8d263. Die Unity- und Blender-Dateien der drei Pakete stimmten überein. Das gemeinsame Archiv wird direkt in den Projektstamm entpackt. Es enthält nur Änderungen und Ergänzungen. Es sind keine Löschungen nötig.

Das Zahnrad öffnet mit Maus oder Controllerfokus und A das vorhandene Pausemenü. Die Menütaste funktioniert zusätzlich direkt im Editor. Zurück über Resume, B oder Escape. Der Editor bleibt geöffnet und seine Uhr pausiert. In der Nahansicht legt der Vertexshader die Armtiefe hinter das Terminal. Das Optionenfenster nutzt eine eigene Ansicht des Bahnhofs.

Eine Seitenwange am Terminal trägt den Saugnapf. Die Achse verläuft nach rechts. Die bereits gegliederte Hand und der vorhandene Daumenballen werden weiterverwendet. Daumen und Zeigefinger folgen der Drehung am gegenüberliegenden Umfang, ihr Endglied endet am berechneten Kontaktpunkt. Die Abstandskorrektur versetzt die Hand gemeinsam. Menüregler stehen unter Editor Icons, Robot Screen und Menu Dial.

## Prüfstand

Das bestehende Prüfprogramm FernGear.CheckCapsuleAlone wurde um Zahnradfläche, Pause und Rückweg erweitert. Offen sind dessen Ausführung, die Shaderkompilierung sowie die Sichtprüfung der Finger frontal und seitlich bei verschiedenen Drehwinkeln. Für die Drehfolge steht FernHolo.Knob bereit. Den Zoom mit allen Werkzeugen und dem geöffneten Farbkreis testen.

Die statische Prüfung der geänderten C#-Dateien auf ausgeglichene Klammern und der 42 neuen Regler auf Deklaration, Registrierung und Verwendung war erfolgreich. Unity 6000.3.10f1, .NET und CSharpier standen nicht zur Verfügung. C#-Kompilierung, Spieltests, Controller-Abnahme und Leistung sind unbestätigt. Kein Windows-Build.

## Betroffene Dateien

- `Unity/Assets/Editor/FernCapsuleCheck.cs`
- `Unity/Assets/Resources/Island.shader`
- `Unity/Assets/Scripts/Debug/Fernlicht.DialTuning.cs`
- `Unity/Assets/Scripts/Debug/Fernlicht.EditorTuning.cs`
- `Unity/Assets/Scripts/Debug/Fernlicht.HandTuning.cs`
- `Unity/Assets/Scripts/Fernlicht.cs`
- `Unity/Assets/Scripts/Input/Fernlicht.Gamepad.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.BotPanel.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.CapsuleBot.cs`
- `Unity/Assets/Scripts/Rendering/Fernlicht.Scene.cs`
- `Unity/Assets/Scripts/Story/Fernlicht.CapsuleLaunch.cs`
- `Unity/Assets/Scripts/UI/Fernlicht.CharacterEditor.cs`
- `Unity/Assets/Scripts/UI/Fernlicht.Dial.cs`
- `Unity/Assets/Scripts/UI/Fernlicht.MenuHologram.cs`
- `Unity/Assets/Scripts/UI/Fernlicht.MenuTouch.cs`
- `Unity/Assets/Scripts/UI/Fernlicht.Overlay.cs`
- `mds/Debugmenu.md`
