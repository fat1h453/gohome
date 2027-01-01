# Where Is Home · Steuerzentrale

Gilt für jede Spielanforderung, aus [[KI-PLAN]] oder direkt aus dem Chat. Alle Auftragsanforderungen stehen direkt in `mds/KI-PLAN.md`; jede neue Etappe ersetzt den alten Inhalt. Pro Punkt nur den relevanten Abschnitt lesen (Überschrift per `Grep`, dann `offset`/`limit`). `mds/` ist zugleich Obsidian-Vault; Pfade beziehen sich auf den Ordner darüber. Beim KI-Plan: Quellstand prüfen, nur Neues oder Geändertes umsetzen. Frühere Funktionen bleiben, sofern ihre Entfernung nicht verlangt ist.

## Bearbeitungsstand (01.01.2027, hier weitermachen)

Branch `KD-KI-Entwickler`. Neue Pläne [[KI-PLAN-01]] bis [[KI-PLAN-09]]: **01 bis 06 umgesetzt, geprüft und gepusht** (Einzelheiten in [[BUGFIXES]], Lageplan [[STADTPLAN]]). **Offen: 07 bis 09.** Nach jedem Plan committen und pushen. `Game-Build/` ist noch nicht erneuert (erst nach der Etappe).

**Wünsche des Nutzers:**

- Höchstens ein Subagent gleichzeitig. Laut [[KI-PLAN]] gehen offene Aufträge an Opus, Modelle an `blender-opus`.
- Beim Modellieren Blender **sichtbar** (abweichend von unten), stumm, keine Endlosschleife, Fenster danach schließen. Unity und Tests unsichtbar und stumm.

**Pfade auf dem Rechner vom 01.01.2027** (die Angaben weiter unten sind hier falsch):

- Unity: `C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe`
- Blender: `C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe` (Blender-MCP nicht verfügbar, Direktaufruf). CSharpier fehlt.

Diesen Abschnitt nach jeder Etappe aktualisieren, nach Abschluss entfernen.

**Bekannte Restpunkte:**

- Greifhaken in der Hand (20): kein Clipping nicht sauber belegt, im Bild verdeckt der Mast.
- Ohne „Car planet takes all items“ steckt der Haken auf dem Motorrad im Mantel des Inuit.
- Rucksack im Pausemenü abnehmen: Eisbanane bleibt am Körper.
- Beim Bremsen berührt der Schnabel des Inuit knapp den Rucksack.
- `FernTerminal.CheckAlone` bricht an bekanntem Altfehler ab (`savedAt` leer).
- Nichts mit echtem Controller am Steam Deck getestet. CSharpier fehlt, nichts ist formatiert.

**Wünsche des Nutzers:**

- Höchstens ein Subagent gleichzeitig. Laut [[KI-PLAN]] gehen offene Aufträge an Opus, Modelle an `blender-opus`.
- Beim Modellieren Blender **sichtbar** (abweichend von unten), stumm, keine Endlosschleife, Fenster danach schließen. Unity und Tests unsichtbar und stumm.

**Pfade auf dem Rechner vom 31.12.2026**:

- Unity: `E:\Neuer Ordner\6000.3.10f1\Editor\Unity.exe`
- Blender: `C:\Program Files\Blender Foundation\Blender 5.3\blender.exe` (Blender-MCP war nicht verfügbar, Direktaufruf)

Diesen Abschnitt nach jeder Etappe aktualisieren, nach Abschluss entfernen.

## Ausführung und Limit-Schutz (Claude Pro)

- Hauptagent immer `sonnet`: Steuerung, C#-Logik, UI/Debug-Menü, Unity-Tests, Doku.
- Jede Modellier- oder Blender-Aufgabe zwingend an `blender-opus` (Blender-MCP). Der Hauptagent schreibt keinen Blender-Code.
- Jedes Nachschlagen in großen `.md`-Dateien und jede Quellcode-Suche über `vault-reader` (Haiku).
- Pro Aufgabe nur die direkt betroffenen Dateien lesen.

## Ablauf je Anforderung

1. Betroffene Stellen per `vault-reader` lokalisieren.
2. Falls Modelle oder Assets nötig: `blender-opus` beauftragen.
3. C# unter `Unity/Assets/Scripts/` umsetzen. Alle neuen Werte, Zeiten, Effekte, Lautstärken und englischen Texte im Debug-Menü P einstellbar machen und in [[Debugmenu]] ergänzen.
4. Passende Einzeltests, danach Abschluss (unten).

## Spiel und Architektur

- Where Is Home (im Code Fernlicht): gemütliches, retro-futuristisches Survival. Stand: [[BESTAND]].
- Unity 6000.3.10f1, Szene `Unity/Assets/Scenes/Lumen.unity`. `Fernlicht` ist partielle Klasse; Hauptdatei und `.meta` beibehalten.
- Bewegung und Zustände in Simulationsschritten. Modelle über `Graphics.DrawMesh`, Menüs über IMGUI.
- Modelle aus `Blender/` als Ressourcen; `HeroModels.bytes` überschreibt gleichnamige.
- Spieltexte: `UI/Fernlicht.Texts.cs`. Leere Texte dürfen den Ablauf nicht blockieren. Der Teilemonitor bleibt bildlich.

## Ziel und feste Regeln

- Steam Deck: 1280 × 800, 60 fps, volle Controller-Bedienung, keine neuen Pflichteingaben ohne Controller-Belegung. Kein Android-Build.
- Keine zusätzlichen `Rand`-Aufrufe zwischen `Roll` und Ende von `Layout`; Reihenfolge der Weltdaten und Tierindizes erhalten.
- Gespeicherte Konstanten, Optionsschlüssel, `companyName`, `productName` und bestehende Speicherstände wahren. Nur der Knopf am Speicherterminal löst `SaveSession()` aus.
- Optionen für Blitzlicht und reduzierte Bewegung respektieren.
- „Quit Game“ warnt zuerst mit dem letzten Speicherzeitpunkt. Im Optionsmenü ist der rechte Arm nur beim Drücken zu sehen. Die Beine drehen beim Laufen sofort mit.
- Auf Deutsch kurz und klar antworten. Kommentare Deutsch, Spieltexte Englisch.
- CSharpier auf geänderte C#-Dateien (`Fernlicht.WorldData.*.cs` ausnehmen). Fehlt das Werkzeug oder .NET SDK, nichts installieren, sondern melden.
- Vor `git push` immer fragen.

## Hintergrundprozesse (kein Raustabben aus Vollbildspielen)

- Unity, Blender, Python und Builds immer unsichtbar ohne Fokus-Übernahme starten: PowerShell `Start-Process ... -WindowStyle Hidden`, Python `creationflags=0x08000000`.

## Unity-Prüfungen

- Editor `E:\Neuer Ordner\6000.3.10f1\Editor\Unity.exe`, Projektpfad `Unity`. Immer `-batchmode`, stumm.
- Einzeln nacheinander, nie parallel (gemeinsame Editor-PlayerPrefs, auch bei Projektkopien). Projekt darf nicht im Editor offen sein.
- OHNE `-quit` (beenden sich selbst): `FernHolo.*`, `FernReload.Run`. Alle anderen MIT `-quit`.
- `-nographics` nur, wenn keine Bilder gerendert werden (nicht bei `FernHolo`, `Show*`, `FernShot`, `FernUi`, `FernMenu`, `FernSky`, `FernPerf`; im Zweifel weglassen).
- Höchstens 180 s. Ein Timeout gilt nicht als bestanden.
- Nur Tests zum geänderten Feature (Zuordnung: [[ENTWICKLER]] Abschnitt 4). `FernCheck.Run` und `FernPerf.Run` nur auf Wunsch oder am Ende größerer Etappen.

Vom Projektstamm aus, Tool-Timeout mindestens 200000 ms:

```powershell
$p = Start-Process "E:\Neuer Ordner\6000.3.10f1\Editor\Unity.exe" -ArgumentList '-batchmode -quit -nographics -projectPath Unity -executeMethod FernGear.CheckVoyageAlone -logFile Unity\Logs\check.log' -WindowStyle Hidden -PassThru
$null = $p.Handle
if (-not $p.WaitForExit(180000)) { $p.Kill(); "TIMEOUT" } else { "Exit $($p.ExitCode)" }
Select-String -Path Unity\Logs\check.log -Pattern "BESTANDEN|FEHLER|error CS|Exception:"
```

## Abschluss

- [[BUGFIXES]] (und [[README]], falls betroffen) erst nach bestandener Prüfung aktualisieren. Keine Test- oder Build-Ergebnisse erfinden.
- `Game-Build/` erneuern, sobald ein spielbarer Stand verlangt oder eine Etappe abgeschlossen ist:
  - Regelfall: `py -3 Tools/pack_windows.py` (`python3` gibt es hier nicht; braucht .NET SDK 8).
  - Bei Shader-, Textur-, Szenen- oder Einstellungsänderungen, oder ohne SDK: Editor-Build wie oben mit `-buildTarget Win64 -executeMethod FernBuild.Windows -logFile Unity-Build.log`, mit `-quit -nographics`, im Hintergrund ohne 180-s-Grenze. `Unity-Windows-Build.cmd` nicht unsichtbar starten (`pause` bei Fehlern, anderer Editor-Pfad).

## Dokumente

- [[BESTAND]] Architektur und Stand · [[ENTWICKLER]] Integration, Modellpipeline, Builds · [[BUGFIXES]] Prüfungen, offene Fehler · [[Debugmenu]] Regler, Texte · [[RUECKFRAGEN]], [[POTENZIELLE-PROBLEME]], [[VORSCHLAEGE]] Entscheidungen, Risiken, Ideen.
