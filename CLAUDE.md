# Go Home · Kontext für die nächste Unity-Session

**28.12.2026 · Unity-Quellstand mit allen vier Kapiteln.** Die Pläne beschreiben die Spielregeln und die Sollwerte für die Abnahme. Einstieg in der Simulation ist `TickContinuation` in `Core/Fernlicht.Continuation.cs`. Im Spiel öffnet P die Einstellungen. Mit den Pfeilen zu **Story shortcuts** blättern. Diese Sprünge ersetzen den augenblicklichen Testzustand. Die bestehende Speicherung am rechten Terminal bleibt separat.

Die neuen Ressourcen, die Zuordnung der 503 Regler und die Wüstengeometrie wurden außerhalb von Unity geprüft. Der Unity-Editor und CSharpier standen in der Arbeitsumgebung nicht zur Verfügung. Kompilierung, Simulationsprüfungen, Kameras, Leistung und Spielablauf im Editor bleiben zu prüfen. Den Prüfstand dokumentiert [BUGFIXES.md](BUGFIXES.md).

Go Home heißt im Code Fernlicht. Der Spieler strandet mit einem Flugzeug im Dschungel. Vier Außenbiome wechseln je Seed ihre Himmelsrichtung. Die Geschichte führt vom Wrack ins Ritteruniversum, über Wasserplanet und Gorillaplanet zurück zur Burg und mit dem Magneten nach Hause. Die neue Etappe endet mit der Bruchlandung der Eiszelle auf dem Autoplaneten. Die Fortsetzung bleibt offen.

## Kapitel und Abnahme

| Reihenfolge | Verbindliches Ziel |
|---|---|
| [1 · Wrack und Troll](KI-PLAN.md) | Entwickler-Affe ab Dschungelfrieden, Werkstatt links, Speicherterminal rechts. Der Troll behält seine endgültige Lage. |
| [2 · Drachenkampf](KI-PLAN2.md) | Gleichzeitiges Unwetter, Blitz zerstört die Antenne, der Rettungsversuch des Inuit scheitert. |
| [3 · Wüste und Rückflug](KI-PLAN3.md) | Schild kühlt, Lavafahrt, Schaltzentrale, zweiköpfige Schlange, Funkgerät und Roboterlibelle. |
| [4 · Diadem und Eiszelle](KI-PLAN4.md) | Übergabe am Sitz der Königin, Königsmagie, gemeinsamer Flug, Autoplanet, Schlussbild. |

Die Nummern gliedern die Arbeit. Im Spiel findet der Trollkampf nach dem Drachenkampf statt. Die [Bestandsaufnahme](BESTAND.md) ordnet die Änderungen den bestehenden Systemen zu. [Entwicklerhinweise](ENTWICKLER.md) regeln Zustände, Speichern, Debug-Menü und Prüfung für **alle vier** Pläne. [Festlegungen](RUECKFRAGEN.md) kennzeichnen Auslegungen, [Fehlerfälle](BUGFIXES.md) die offenen Regressionstests, [Risiken](POTENZIELLE-PROBLEME.md) die Grenzfälle und [Vorschläge](VORSCHLAEGE.md) optionale Inszenierung. Der kurze Projekteinstieg steht in [README.txt](README.txt).

## Dauerhafte Arbeitsregeln

- Direkte Aufträge haben Vorrang. Kurz auf Deutsch antworten, Abweichungen nennen. Deutsche Kommentare, englische Spieltexte über `UI/Fernlicht.Texts.cs`. Leere Texte dürfen den Ablauf nie blockieren. Der Teilemonitor bleibt rein bildlich.
- Unity 6000.3.10f1, Blender 5.3.1. Headless arbeiten. Tests immer stumm, Unity mit `-batchmode`. Alle Fern-Prüfungen einzeln nacheinander ausführen, auch bei Projektkopien. Sie teilen Editor-PlayerPrefs. Keine echten Spielstände löschen. In diesem Auftrag sämtliche Builds auslassen.
- Eine Szene `Unity/Assets/Scenes/Lumen.unity`, eine Komponente `Fernlicht` als partielle Klasse unter `Unity/Assets/Scripts`. Namen und Meta-Datei der Hauptklasse erhalten. Bewegung im Simulationsschritt, Modelle über `Graphics.DrawMesh`, Bedienung über IMGUI. Keine zweite Szenenarchitektur einführen.
- Kein zusätzlicher `Rand` zwischen `Roll` und dem Ende von `Layout`. Reihenfolge der Weltdaten, Tierindizes 0–28, gespeicherte Konstanten, Optionsschlüssel, `companyName` und `productName` beibehalten. Modelle mit passenden Drehpunkten und Kollisionsmaßen exportieren. Bei geänderten KEEP-Modellen die Fernmodelle nachziehen.
- Nur der Knopf am Speicherterminal darf `SaveSession()` auslösen. Im Debug-Menü P alle neuen Spiel-, Bild-, Ton- und Platzierungswerte zugänglich machen. Optionen für Blitzlicht und reduzierte Bewegung respektieren. Die Beine drehen weiterhin sofort mit.
- Ziel sind 60 Bilder/s bei 1280 × 800 auf Windows und Steam Deck. CSharpier für C# verwenden, `Fernlicht.WorldData.*.cs` ausnehmen. Vor einem Push fragen.
- Bei weiteren Änderungen die betroffenen Dokumente einschließlich README nachführen. Status erst mit tatsächlicher Änderung, Prüfbeleg und gegebenenfalls vorhandenem Commit aktualisieren. Keine Test- oder Build-Ergebnisse erfinden.
