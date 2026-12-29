# Go Home · Projektkontext

## Einstieg

Lies zuerst [KI-PLAN.md](KI-PLAN.md): er ist der aktuelle Auftrag. Quellstand prüfen, nur neue oder geänderte Anforderungen umsetzen. Frühere Funktionen bleiben erhalten, sofern der Plan ihre Entfernung nicht verlangt. `mds/` ist zugleich Obsidian-Vault; Projektpfade beziehen sich auf den Ordner darüber.

## Spiel

Go Home heißt im Code Fernlicht: gemütliches, retro-futuristisches Survival-Spiel. Die Figur strandet im Dschungel, vier Außenbiome wechseln ihre Lage je Seed. Story: Ritteruniversum → Wasserplanet → Gorillaplanet → Autoplanet. Stand: [BESTAND.md](BESTAND.md).

## Architektur

- Unity-Projekt in `Unity/`, Szene `Unity/Assets/Scenes/Lumen.unity`.
- `Fernlicht` ist partielle Klasse unter `Unity/Assets/Scripts`; Hauptdatei und `.meta` beibehalten.
- Bewegung und Zustände in Simulationsschritten. `Graphics.DrawMesh` zeichnet Modelle, Menüs laufen über IMGUI.
- Einstiegspunkte: [ENTWICKLER.md](ENTWICKLER.md). Modelle kommen aus `Blender/` und werden als Ressourcen geladen.
- Spieltexte auf Englisch in `UI/Fernlicht.Texts.cs`. Leere Texte dürfen den Ablauf nicht blockieren. Der Teilemonitor bleibt bildlich.

## Feste Regeln

- Zwischen `Roll` und Ende von `Layout` keine zusätzlichen `Rand`-Aufrufe. Reihenfolge der Weltdaten und Tierindizes erhalten.
- Gespeicherte Konstanten, Optionsschlüssel, `companyName` und `productName` beibehalten.
- Modelle mit passenden Drehpunkten und Kollisionsmaßen exportieren. Bei geänderten KEEP-Modellen die Fernmodelle nachziehen.
- Nur der Knopf am Speicherterminal löst `SaveSession()` aus. Keine echten Spielstände löschen.
- Neue Spiel-, Bild-, Ton- und Platzierungswerte im Debug-Menü P zugänglich machen. Optionen für Blitzlicht und reduzierte Bewegung respektieren.
- Die Beine drehen beim Laufen weiterhin sofort mit.

## Arbeitsweise

- Auf Deutsch kurz und klar antworten. Kommentare Deutsch, Spieltexte Englisch.
- Unity 6000.3.10f1 und Blender 5.3.1 headless. Unity-Tests mit `-batchmode`, alle Tests stumm.
- Fern-Prüfungen einzeln nacheinander, auch bei Projektkopien. Sie teilen Editor-PlayerPrefs.
- Android nur auf ausdrücklichen Auftrag bauen. `Game-Build/` nach Codeänderungen erneuern, sobald ein Build verlangt ist.
- Ziel bleibt Steam Deck: 1280 × 800, 60 Bilder/s, volle Controller-Bedienung. Keine neuen Pflichteingaben ohne Controller-Belegung.
- CSharpier für C#, `Fernlicht.WorldData.*.cs` ausnehmen. Vor einem Push fragen.

## Dokumentation

- [BESTAND.md](BESTAND.md) Architektur und Quellstand · [ENTWICKLER.md](ENTWICKLER.md) Integration, Modellpipeline, Builds · [BUGFIXES.md](BUGFIXES.md) Prüfungen und offene Fehler · [Debugmenu.md](Debugmenu.md) Regler, Schaltflächen, Texte · [RUECKFRAGEN.md](RUECKFRAGEN.md), [POTENZIELLE-PROBLEME.md](POTENZIELLE-PROBLEME.md), [VORSCHLAEGE.md](VORSCHLAEGE.md) für Entscheidungen, Risiken, Ideen.
- Nach Änderungen die betroffenen Dokumente einschließlich README nachführen. Status erst nach tatsächlicher Umsetzung und Prüfung aktualisieren. Keine Test- oder Build-Ergebnisse erfinden.
