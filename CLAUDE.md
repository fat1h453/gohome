# Go Home · Kontext für die nächste Unity-Session

**28.12.2026 · Unity-Quellstand mit allen vier Kapiteln und den 20 Punkten aus [KI-PLAN.md](KI-PLAN.md).** Der Plan beschreibt die Spielregeln für die Abnahme. Einstieg in der Simulation ist `TickContinuation` in `Core/Fernlicht.Continuation.cs`. Im Spiel öffnet P die Einstellungen. Das Suchfeld oben zeigt nur Treffer, sobald etwas darin steht. Alle Punkte beschreibt [Debugmenu.md](Debugmenu.md). Mit den Pfeilen zu **Story shortcuts** blättern. Diese Sprünge ersetzen den augenblicklichen Testzustand. Die bestehende Speicherung am rechten Terminal bleibt separat.

Der Unity-Editor und CSharpier standen in der Arbeitsumgebung nicht zur Verfügung. Der Windows-Stand in `Game-Build/` entstand deshalb mit `Tools/pack_windows.py` aus dem vorhandenen Player, neu übersetztem C# und neu eingetragenen Ressourcen. Die Prüfungen liefen in diesem Player unter Wine. Ein regulärer Editor-Build, ein Durchlauf von Hand und die Bildrate auf einem Steam Deck stehen aus. Den Prüfstand dokumentiert [BUGFIXES.md](BUGFIXES.md).

Go Home heißt im Code Fernlicht. Der Spieler strandet mit einem Flugzeug im Dschungel. Vier Außenbiome wechseln je Seed ihre Himmelsrichtung. Die Geschichte führt vom Wrack ins Ritteruniversum, über Wasserplanet und Gorillaplanet zurück zur Burg und mit dem Magneten nach Hause. Die neue Etappe endet mit der Bruchlandung der Eiszelle auf dem Autoplaneten. Die Fortsetzung bleibt offen.

Vor dem Absturz steht der Kapselroboter: Er trägt die Figur im Figureneditor im Bauch, ruft beim Start das Flugzeug und zerbricht beim Aufprall. Sein linker Arm ist der Speicherarm am Wrack. Ablauf in `Story/Fernlicht.CapsuleLaunch.cs`, Darstellung in `Rendering/Fernlicht.CapsuleBot.cs`, Regler auf der Seite **Capsule Robot**, Prüfung mit `FernGear.CheckCapsuleAlone`.

## Kapitel und Abnahme

| Kapitel | Inhalt |
|---|---|
| 1 · Wrack und Troll | Entwickler-Affe ab Dschungelfrieden, Werkstatt links, Speicherterminal rechts. Der Troll behält seine endgültige Lage. |
| 2 · Drachenkampf | Gleichzeitiges Unwetter, Blitz zerstört die Antenne, der Rettungsversuch des Inuit scheitert. |
| 3 · Wüste und Rückflug | Schild kühlt, Lavafahrt, Schaltzentrale, zweiköpfige Schlange, Funkgerät und Roboterlibelle. |
| 4 · Diadem und Eiszelle | Übergabe am Sitz der Königin, Königsmagie, gemeinsamer Flug, Autoplanet, Schlussbild. |

Aktuell verbindlich ist [KI-PLAN.md](KI-PLAN.md) mit 20 Punkten zu allen Kapiteln. Die früheren Einzelpläne 2 bis 4 liegen nicht mehr im Repository. Ihre Regeln stehen in Bestandsaufnahme, Festlegungen und Prüfkatalog.

Die Nummern gliedern die Arbeit. Im Spiel findet der Trollkampf nach dem Drachenkampf statt. Die [Bestandsaufnahme](BESTAND.md) ordnet die Änderungen den bestehenden Systemen zu. [Entwicklerhinweise](ENTWICKLER.md) regeln Zustände, Speichern, Debug-Menü, Prüfung und Windows-Stand. [Festlegungen](RUECKFRAGEN.md) kennzeichnen Auslegungen, [Fehlerfälle](BUGFIXES.md) die offenen Regressionstests, [Risiken](POTENZIELLE-PROBLEME.md) die Grenzfälle und [Vorschläge](VORSCHLAEGE.md) optionale Inszenierung. Der kurze Projekteinstieg steht in [README.txt](README.txt).

## Dauerhafte Arbeitsregeln

- Direkte Aufträge haben Vorrang. Kurz auf Deutsch antworten, Abweichungen nennen. Deutsche Kommentare, englische Spieltexte über `UI/Fernlicht.Texts.cs`. Leere Texte dürfen den Ablauf nie blockieren. Der Teilemonitor bleibt rein bildlich.
- Unity 6000.3.10f1, Blender 5.3.1. Headless arbeiten. Tests immer stumm, Unity mit `-batchmode`. Alle Fern-Prüfungen einzeln nacheinander ausführen, auch bei Projektkopien. Sie teilen Editor-PlayerPrefs. Keine echten Spielstände löschen. Android nur auf ausdrücklichen Auftrag bauen. `Game-Build/` nach Codeänderungen erneuern, sobald ein Build verlangt ist.
- Eine Szene `Unity/Assets/Scenes/Lumen.unity`, eine Komponente `Fernlicht` als partielle Klasse unter `Unity/Assets/Scripts`. Namen und Meta-Datei der Hauptklasse erhalten. Bewegung im Simulationsschritt, Modelle über `Graphics.DrawMesh`, Bedienung über IMGUI. Keine zweite Szenenarchitektur einführen.
- Kein zusätzlicher `Rand` zwischen `Roll` und dem Ende von `Layout`. Reihenfolge der Weltdaten, Tierindizes 0–28, gespeicherte Konstanten, Optionsschlüssel, `companyName` und `productName` beibehalten. Modelle mit passenden Drehpunkten und Kollisionsmaßen exportieren. Bei geänderten KEEP-Modellen die Fernmodelle nachziehen.
- Nur der Knopf am Speicherterminal darf `SaveSession()` auslösen. Im Debug-Menü P alle neuen Spiel-, Bild-, Ton- und Platzierungswerte zugänglich machen. Optionen für Blitzlicht und reduzierte Bewegung respektieren. Die Beine drehen weiterhin sofort mit.
- Das Spiel bleibt Steam-Deck-verifizierbar: 60 Bilder/s bei 1280 × 800, vollständig mit Controller spielbar, keine neuen Pflichteingaben ohne Controller-Belegung. CSharpier für C# verwenden, `Fernlicht.WorldData.*.cs` ausnehmen. Vor einem Push fragen.
- Bei weiteren Änderungen die betroffenen Dokumente einschließlich README nachführen. Neue Regler, Schaltflächen und Texte auch in [Debugmenu.md](Debugmenu.md) beschreiben. Status erst mit tatsächlicher Änderung, Prüfbeleg und gegebenenfalls vorhandenem Commit aktualisieren. Keine Test- oder Build-Ergebnisse erfinden.
