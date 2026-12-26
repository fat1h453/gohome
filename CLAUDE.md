# Fernlicht / Go Home: Einstieg für neue Sessions

Cozy-Survival-Spiel im retro-futuristischen Stil. Die Figur stürzt im Dschungel ab und findet über fünf Biome (Dschungel, Herbst, Wüste, Schnee, Wasser) nach Hause. Diese Datei gibt nur den Überblick, Einzelheiten stehen in den verlinkten Dokumenten.

## Stand (26.12.2026)

- Alle 6 Aufgaben aus dem aktuellen `KI-PLAN.md` sind umgesetzt (Laufanimation, Respawnkanister, Laubgeräusche, Häufigkeit der Atmungskanister, Textseite, neue Tiere), ebenso die 8 Phasen des Vorgängers. Branch: `KD-KI-Entwickler`. Den aktuellen Stand zeigt `git log`.
- Alle Tiere, Pflanzen, Bauten und Questgegenstände sind neu gebaut. Körper, Gesicht, Haare und Kleidung der Spielfigur sind bewusst unverändert.
- Noch nie geprüft: Steam Deck, echter Controller, Klänge nach Gehör, Schwierigkeitswerte (auch Cozy und Hard), Bewegungen in Echtzeit. Offene Punkte: `POTENZIELLE-PROBLEME.md`.

## Vorgaben des Nutzers

- Auf Deutsch antworten, kurz und klar. Der Text im Spiel ist Englisch.
- `KI-PLAN.md` wörtlich umsetzen. Nichts stillschweigend abschwächen, Abweichungen offen nennen.
- **Beim Testen nie Ton:** Unity mit `-batchmode`, das fertige Spiel mit `-mute` starten. Gilt auch für Subagenten.
- Unity und Blender headless verwenden, ein sichtbares Unity nur, wenn es nicht anders geht.
- Das Spiel muss auf Windows und dem Steam Deck (über Proton) gut laufen. Ziel: 60 fps bei 1280x800.
- Code lesbar und auf Dateien verteilt halten, Kommentare auf Deutsch. Nichts darf verloren gehen.
- Vor einem Push fragen.

## Werkzeuge

- Unity 6000.3.10f1: `C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe`
- Blender 5.3.1: `C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe`
- Formatierung mit CSharpier. Die Dateien `Fernlicht.WorldData.*.cs` nicht formatieren.

## Aufbau

Eine einzige Komponente, `Fernlicht`, als `partial class` unter `Unity/Assets/Scripts`. Keine Prefabs, keine Animator, keine UI-Canvases: Gezeichnet wird mit `Graphics.DrawMesh`, Menüs mit IMGUI, gespeichert in PlayerPrefs.

| Aufgabe | Ort |
|---|---|
| Start und Hauptschleife | `Fernlicht.cs` |
| Tiere: Werte, Verhalten, Darstellung | `Creatures/` (`Species`, `Creatures`, `Birds`, `*Rendering`) |
| Figur: Bewegung und Haltung | `Player/` (`Movement`; `BodyMotion`, `Footwork`, `Gestures`) |
| Welt, Kollision, Dekoration, Wetter | `World/` |
| Einstellwerte und Debug-Menü (Taste P) | `Debug/Fernlicht.Tuning.cs`, `Debug/Fernlicht.Tools.cs` |
| Oberfläche, Sprechblasen, HUD-Editor | `UI/` |
| Modelle | `Blender/build_*.py` schreiben `Unity/Assets/Resources/*Models.bytes` |
| Klänge | `Tools/generate_sounds.py` |
| Texte im Spiel | `UI/Fernlicht.Texts.cs`, nie fest in den Code schreiben |
| Respawnkanister (Seestern) | `Player/Fernlicht.RespawnStar.cs`, `Rendering/Fernlicht.StarRendering.cs` |

## Was nicht brechen darf

- **Seeds:** Vor dem Ende von `Layout` keinen `Rand`-Aufruf ergänzen und die Reihenfolge der Weltdaten nicht ändern. `FernCheck` vergleicht fünf bekannte Welten.
- **Tiernummern 0 bis 28** sind fest im Code verdrahtet. Neue Tiere nur hinten anhängen.
- **`Fernlicht.cs`** behält Namen und `.meta`-Datei, die Szene verweist darauf.
- **Speichernamen** in `Tools()`, die Konstanten in `Core/Fernlicht.Constants.cs` sowie `companyName` und `productName` nicht ändern, sonst sind Spielstände verloren.
- **Maße der Modelle:** Drehpunkt, Stammradius, Durchgänge und Größe beibehalten. Die Kollision in `World/Fernlicht.Collision.cs` ist darauf abgestimmt.
- **Fernmodelle:** Nach Änderungen an Modellen aus der Liste `KEEP` auch `Blender/build_far_models.py` ausführen.

## Prüfen und bauen

Das Projekt darf dabei nicht in Unity geöffnet sein. Aus dem Projektordner in PowerShell:

```
& "C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe" -batchmode -quit -projectPath Unity -executeMethod FernCheck.Run -logFile Unity\Logs\check.log | Out-Null
Select-String "FernCheck: |error CS|Exception:" Unity\Logs\check.log
```

| Methode | Zweck |
|---|---|
| `FernCheck.Run` | Seeds, Route, Quest, Einstellwerte, Tierangriffe. Vor jedem Commit. |
| `FernSoak.Run` | Dauertest mit zufälligen Eingaben. Nach Änderungen an Welt, Tieren oder Bewegung. |
| `FernUi.Run` | Bilder und Bedienung aller Menüs. Zielordner: Umgebungsvariable `FERN_OUT`. |
| `FernShot.Run` | Bilder aus dem Spiel nach einer Liste (`FERN_SHOTS`, `FERN_OUT`), Format am Anfang der Datei. |
| `FernMotion.Run` | Misst die Fußbewegung der Figur. Nach Änderungen an der Laufanimation. |
| `FernStar.Run` | Bilder vom Respawnkanister, Zielordner `FERN_OUT`. |
| `FernBuild.Windows` | Baut `Windows/Fernlicht.exe`, zusätzlich `-buildTarget Win64` angeben. |

- Alle Prüfungen (`Fern*`) **nie gleichzeitig** ausführen, auch nicht in Projektkopien: Sie teilen sich die PlayerPrefs des Editors.
- Änderungen am Aussehen immer auf Bildern ansehen, alt gegen neu.
- `Windows/` liegt in Git, damit man das Spiel nach dem Herunterladen direkt starten kann. Nach Codeänderungen neu bauen, `Unity-Start.cmd` startet sonst die alte Fassung. Jeder committete Build vergrößert das Repository um rund 50 MB, also nur fertige Stände committen.
- Ein Probelauf des fertigen Spiels schreibt unter `HKCU\Software\Lumen Transit`. Dort liegen auch echte Spielstände, also nur löschen, wenn der Schlüssel vorher nicht da war.

## Dokumente

| Datei | Inhalt |
|---|---|
| `KI-PLAN.md` | Auftrag und Abnahmekriterien |
| `ENTWICKLER.md` | Code, Regeln, Bauen, Prüfen, Modelle, Schwierigkeit |
| `BESTAND.md` | Bestandsaufnahme aller Systeme, in Teilen älter als der Code |
| `RUECKFRAGEN.md` | Offene Entscheidungen mit den getroffenen Annahmen |
| `BUGFIXES.md`, `POTENZIELLE-PROBLEME.md`, `VORSCHLAEGE.md` | Behobene Fehler, Risiken, Ideen |

Nach größeren Änderungen den Abschnitt "Stand" und die betroffenen Dokumente nachziehen.
