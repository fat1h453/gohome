# Go Home · Kontext für die nächste Unity-Session

**Quellstand vom 29.12.2026.** Känguru, rückwärts driftende Schnecke und Hologramm-Menü sind umgesetzt, offene Prüfungen stehen im Abschnitt „Aktueller Auftrag“ am Ende. Einstieg in der Simulation ist `TickContinuation` in `Core/Fernlicht.Continuation.cs`. Im Spiel öffnet P die Einstellungen. Das Suchfeld oben zeigt nur Treffer, sobald etwas darin steht. Alle Punkte beschreibt [Debugmenu.md](Debugmenu.md). Mit den Pfeilen zu **Story shortcuts** blättern. Diese Sprünge ersetzen den augenblicklichen Testzustand. Die bestehende Speicherung am rechten Terminal bleibt separat.

Der Windows-Stand in `Game-Build/` ist seit den neuen Modellen für Figur, Roboter und Terminal ein regulärer Build mit dem Unity-Editor unter Windows. Frühere Stände entstanden mit `Tools/pack_windows.py` und wurden unter Wine geprüft. CSharpier stand nicht zur Verfügung. Ein Durchlauf von Hand und die Bildrate auf einem Steam Deck stehen aus. Den Prüfstand dokumentiert [BUGFIXES.md](BUGFIXES.md).

Go Home heißt im Code Fernlicht. Der Spieler strandet mit einem Flugzeug im Dschungel. Vier Außenbiome wechseln je Seed ihre Himmelsrichtung. Die Geschichte führt vom Wrack ins Ritteruniversum, über Wasserplanet und Gorillaplanet zurück zur Burg und mit dem Magneten nach Hause. Die neue Etappe endet auf dem Autoplaneten: Nach der Bruchlandung birgt ein Autokran die Eiszelle, und beide Insassen landen auf dem Kopf. Die Fortsetzung bleibt offen.

Vor dem Absturz steht der Kapselroboter: Er trägt die Figur im Figureneditor im Bauch, dreht am Zahnrad mit der Figur mit, schlägt bei jeder Auswahl sofort mit der Handfläche auf den roten Knopf am Kopf (danach kurz Bildrauschen), folgt mit dem Kopf der Maus, ruft beim Start das Flugzeug, salutiert, legt sich bäuchlings als Triebwerk auf das Dach und zerbricht beim Aufprall. Sein linker Arm ist der Speicherarm am Wrack, sein Kopf das Speicherterminal. Figur, Roboter und Terminal kommen aus `Blender/build_heroes.py` (`HeroModels.bytes`, zuletzt geladen). Ablauf in `Story/Fernlicht.CapsuleLaunch.cs`, Darstellung in `Rendering/Fernlicht.CapsuleBot.cs`, Bedienung des Editors in `Rendering/Fernlicht.CapsuleService.cs`, Regler auf den Seiten **Traveler Outfit** und **Robot Stage** bis **Robot Crash**, Prüfung mit `FernGear.CheckCapsuleAlone`. Im Editor ist die Kleidung fabrikneu (Modelle mit `n_` davor), nach der Bruchlandung zerrissen, samt Unterarmdisplay, Rückengerät und Schneeanzug. Dasselbe gilt für das Gesicht: im Editor sauber, danach Narben (`scar01` bis `scar13`) und Schmutz (`grime01` bis `grime13`) als eigene Modelle über jedem Ausdruck, Regler auf der Seite **Character**. Der Bauch ist gegenüber dem ersten Entwurf 0,24 m höher (`BELLY` in `Blender/hero_robot.py`, `BotCabin` im Code, Regler **Belly height**). Die rechte Hand geht über das Zahnrad, nie hindurch. `CheckCapsuleAlone` misst das am Modell. Männliche und weibliche Köpfe und Körper bleiben klar unterscheidbar und erwachsen.

## Kapitel und Abnahme

| Kapitel | Inhalt |
|---|---|
| 1 · Wrack und Troll | Entwickler-Affe ab Dschungelfrieden, Werkstatt links, Speicherterminal rechts. Der Troll behält seine endgültige Lage. |
| 2 · Drachenkampf | Gleichzeitiges Unwetter, Blitz zerstört die Antenne, der Rettungsversuch des Inuit scheitert. |
| 3 · Wüste und Rückflug | Schild kühlt, Lavafahrt, Schaltzentrale, zweiköpfige Schlange, Funkgerät und Roboterlibelle. |
| 4 · Diadem und Eiszelle | Übergabe am Sitz der Königin, Königsmagie, gemeinsamer Flug, Autoplanet, Schlussbild. |

Der aktuelle Auftrag steht in KI-PLAN.md. Frühere Angaben beschreiben den bisherigen Quellstand.

Die Nummern gliedern die Arbeit. Im Spiel findet der Trollkampf nach dem Drachenkampf statt. Die [Bestandsaufnahme](BESTAND.md) ordnet die Änderungen den bestehenden Systemen zu. [Entwicklerhinweise](ENTWICKLER.md) regeln Zustände, Speichern, Debug-Menü, Prüfung und Windows-Stand. [Festlegungen](RUECKFRAGEN.md) kennzeichnen Auslegungen, [Fehlerfälle](BUGFIXES.md) die offenen Regressionstests, [Risiken](POTENZIELLE-PROBLEME.md) die Grenzfälle und [Vorschläge](VORSCHLAEGE.md) optionale Inszenierung. Der kurze Projekteinstieg steht in [README.txt](README.txt).

## Dauerhafte Arbeitsregeln

- Direkte Aufträge haben Vorrang. Kurz auf Deutsch antworten, Abweichungen nennen. Deutsche Kommentare, englische Spieltexte über `UI/Fernlicht.Texts.cs`. Leere Texte dürfen den Ablauf nie blockieren. Der Teilemonitor bleibt rein bildlich.
- Unity 6000.3.10f1, Blender 5.3.1. Headless arbeiten. Tests immer stumm, Unity mit `-batchmode`. Alle Fern-Prüfungen einzeln nacheinander ausführen, auch bei Projektkopien. Sie teilen Editor-PlayerPrefs. Keine echten Spielstände löschen. Android nur auf ausdrücklichen Auftrag bauen. `Game-Build/` nach Codeänderungen erneuern, sobald ein Build verlangt ist.
- Eine Szene `Unity/Assets/Scenes/Lumen.unity`, eine Komponente `Fernlicht` als partielle Klasse unter `Unity/Assets/Scripts`. Namen und Meta-Datei der Hauptklasse erhalten. Bewegung im Simulationsschritt, Modelle über `Graphics.DrawMesh`, Bedienung über IMGUI. Keine zweite Szenenarchitektur einführen.
- Kein zusätzlicher `Rand` zwischen `Roll` und dem Ende von `Layout`. Reihenfolge der Weltdaten, Tierindizes 0–28, gespeicherte Konstanten, Optionsschlüssel, `companyName` und `productName` beibehalten. Modelle mit passenden Drehpunkten und Kollisionsmaßen exportieren. Bei geänderten KEEP-Modellen die Fernmodelle nachziehen.
- Nur der Knopf am Speicherterminal darf `SaveSession()` auslösen. Im Debug-Menü P alle neuen Spiel-, Bild-, Ton- und Platzierungswerte zugänglich machen. Optionen für Blitzlicht und reduzierte Bewegung respektieren. Die Beine drehen weiterhin sofort mit.
- Das Spiel bleibt Steam-Deck-verifizierbar: 60 Bilder/s bei 1280 × 800, vollständig mit Controller spielbar, keine neuen Pflichteingaben ohne Controller-Belegung. CSharpier für C# verwenden, `Fernlicht.WorldData.*.cs` ausnehmen. Vor einem Push fragen.
- Bei weiteren Änderungen die betroffenen Dokumente einschließlich README nachführen. Neue Regler, Schaltflächen und Texte auch in [Debugmenu.md](Debugmenu.md) beschreiben. Status erst mit tatsächlicher Änderung, Prüfbeleg und gegebenenfalls vorhandenem Commit aktualisieren. Keine Test- oder Build-Ergebnisse erfinden.



## Aktueller Auftrag · Känguru, Schnecke und Hologramm-Menü

Verbindlich ist [KI-PLAN.md](KI-PLAN.md) mit elf Punkten. Alle sind im Quellstand, Einzelheiten in [BESTAND.md](BESTAND.md) und [ENTWICKLER.md](ENTWICKLER.md).

- **Känguru** (`Creatures/Fernlicht.Kangaroo.cs`): springt im Dschungel mit dem Seil, tritt die Figur weg, geht nach einem Schlag von hinten k. o. und verliert das Seil. Der Entwickler-Affe hat kein Seil mehr.
- **ESC-Menü** (`UI/Fernlicht.MenuHologram.cs`): das Display des Rucksacks projiziert die Optionen als 2.5D-Tafel in die Karte. Die rechte Hand der Figur tippt, wischt und zieht (`UI/Fernlicht.MenuTouch.cs`). Neue Optionen weiter wie bisher in IMGUI zeichnen, die Tafel übernimmt sie von selbst.
- **Monitorauswahl** (`UI/Fernlicht.Monitors.cs`) auf der Seite Graphics, je Bildschirm ein Monitormodell.
- Riesenschnecke, Schuhe, Affenglas und Leuchtweite der Kanister: Punkte 1, 2, 4 und 5 in [BESTAND.md](BESTAND.md).
- Regler in `Debug/Fernlicht.HoloTuning.cs`, Seiten **Kangaroo**, **Kangaroo Rope**, **Snail Reverse**, **Menu Hologram**, **Menu Touch**, **Monitors**. Prüfungen in `Editor/FernHolo.cs`.

Offen: Bildzeit und Bedienung auf einem Steam Deck über Proton, Wechsel zwischen echten Monitoren, Durchlauf von Hand, siehe [BUGFIXES.md](BUGFIXES.md).

## Früherer Auftrag · Kartenmodelle

Umgesetzt: 262 Modelle in `WorldModels.bytes` aus `Blender/build_world.py`, Gelände über `ShapeLand` in `World/Fernlicht.LandForms.cs`, Regler auf der Seite **World Models**, Windows-Stand erneuert. Einzelheiten in [BESTAND.md](BESTAND.md) und [ENTWICKLER.md](ENTWICKLER.md).

Blender im Headless-Modus verwenden, Android ignorieren.
