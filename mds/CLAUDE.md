# Go Home · Projektkontext

## Einstieg

Lies zuerst [KI-PLAN.md](KI-PLAN.md). Der Plan ist der aktuelle Auftrag.
Prüfe den Quellstand und setze nur die neuen oder geänderten Anforderungen um.
Frühere Funktionen bleiben erhalten, sofern der Plan ihre Entfernung nicht verlangt.
Die Dokumente in `mds/` sind zugleich der Obsidian-Vault. Projektpfade beziehen sich auf den Ordner darüber.

## Spiel

Go Home heißt im Code Fernlicht. Es ist ein gemütliches, retro-futuristisches Survival-Spiel.
Die Figur strandet im Dschungel. Vier Außenbiome wechseln ihre Lage je Seed.
Die Geschichte führt über Ritteruniversum, Wasserplanet und Gorillaplanet zum Autoplaneten.
Details zum erreichten Stand stehen in [BESTAND.md](BESTAND.md).

## Architektur

- Unity-Projekt in `Unity/`, Szene `Unity/Assets/Scenes/Lumen.unity`.
- `Fernlicht` ist eine partielle Klasse unter `Unity/Assets/Scripts`. Hauptdatei und `.meta` beibehalten.
- Bewegung und Zustände laufen in Simulationsschritten. Modelle zeichnet `Graphics.DrawMesh`, Menüs laufen über IMGUI.
- Einstiegspunkte nach Bereich stehen in [ENTWICKLER.md](ENTWICKLER.md). Modelle kommen aus `Blender/` und werden als Ressourcen geladen.
- Spieltexte stehen auf Englisch in `UI/Fernlicht.Texts.cs`. Leere Texte dürfen den Ablauf nicht blockieren. Der Teilemonitor bleibt bildlich.

## Feste Regeln

- Zwischen `Roll` und Ende von `Layout` keine zusätzlichen `Rand`-Aufrufe einführen. Reihenfolge der Weltdaten und bestehende Tierindizes erhalten.
- Gespeicherte Konstanten, Optionsschlüssel, `companyName` und `productName` beibehalten.
- Modelle mit passenden Drehpunkten und Kollisionsmaßen exportieren. Bei geänderten KEEP-Modellen die Fernmodelle nachziehen.
- Nur der Knopf am Speicherterminal darf `SaveSession()` auslösen. Keine echten Spielstände löschen.
- Alle neuen Spiel-, Bild-, Ton- und Platzierungswerte im Debug-Menü P zugänglich machen. Optionen für Blitzlicht und reduzierte Bewegung respektieren.
- Die Beine drehen beim Laufen weiterhin sofort mit.

## Arbeitsweise

- Auf Deutsch kurz und klar antworten. Kommentare auf Deutsch, Spieltexte auf Englisch.
- Unity 6000.3.10f1 und Blender 5.3.1 headless verwenden. Unity-Tests mit `-batchmode`, alle Tests stumm.
- Fern-Prüfungen einzeln nacheinander ausführen, auch bei Projektkopien. Sie teilen Editor-PlayerPrefs.
- Android nur auf ausdrücklichen Auftrag bauen. `Game-Build/` nach Codeänderungen erneuern, sobald ein Build verlangt ist.
- Steam Deck bleibt Ziel. 1280 × 800, 60 Bilder/s und vollständige Controller-Bedienung berücksichtigen. Keine neuen Pflichteingaben ohne Controller-Belegung.
- CSharpier für C# verwenden, `Fernlicht.WorldData.*.cs` ausnehmen. Vor einem Push fragen.

## Dokumentation

- [BESTAND.md](BESTAND.md) beschreibt Architektur und bisherigen Quellstand.
- [ENTWICKLER.md](ENTWICKLER.md) enthält Integration, Modellpipeline und Build-Abläufe.
- [BUGFIXES.md](BUGFIXES.md) hält Prüfungen und offene Fehlerfälle fest.
- [Debugmenu.md](Debugmenu.md) beschreibt Regler, Schaltflächen und Texte.
- [RUECKFRAGEN.md](RUECKFRAGEN.md), [POTENZIELLE-PROBLEME.md](POTENZIELLE-PROBLEME.md) und [VORSCHLAEGE.md](VORSCHLAEGE.md) sammeln Entscheidungen, Risiken und Ideen.
- Nach Änderungen die betroffenen Dokumente einschließlich README nachführen. Status erst nach tatsächlicher Umsetzung und Prüfung aktualisieren. Keine Test- oder Build-Ergebnisse erfinden.
