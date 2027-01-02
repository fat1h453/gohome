# Where Is Home · Steuerzentrale

Gilt für jede Spielanforderung, aus [[KI-PLAN]] oder direkt aus dem Chat. Alle Auftragsanforderungen stehen direkt in `mds/KI-PLAN.md`; jede neue Etappe ersetzt den alten Inhalt. Pro Punkt nur den relevanten Abschnitt lesen (Überschrift per `Grep`, dann `offset`/`limit`). `mds/` ist zugleich Obsidian-Vault; Pfade beziehen sich auf den Ordner darüber. Beim KI-Plan: Quellstand prüfen, nur Neues oder Geändertes umsetzen. Frühere Funktionen bleiben, sofern ihre Entfernung nicht verlangt ist.

## Bearbeitungsstand (02.01.2027)

Branch `KD-KI-Entwickler`, Stand GitHub 9221a31 und lokaler Stand am 02.01.2027 zusammengeführt. [[KI-PLAN]] 01 bis 13 sind umgesetzt (Prüfungen: [[BUGFIXES]]). Für 01 bis 08 gilt die Fassung von GitHub, 09 bis 13 und die Ergänzungen aus dem Spieltest kommen vom lokalen Stand. Offen ist die Abnahme von Hand: Steam Deck mit 60 fps, Ton, Controller, alte Speicherstände. Aktuelle Vorgabe für die Spielwelt sind Bilder und Umgebung statt Text. Keine kantigen Ersatzmodelle.

Nachtrag vom 02.01.2027 zu Intro und K-Planet in [[BUGFIXES]]. Neue Regler für Energieübertragung, automatischen Drift, Renntempo, Ton und Rücktransport in [[Debugmenu]]. Die Hinkepose greift auf dem Schrottplatz nur am Boden. FernHolo.MirrorCheck prüft nun auch die sichtbaren Vergleichsporträts auf den Werbetafeln.

**Wünsche des Nutzers:**

- Höchstens ein Subagent gleichzeitig. Token sparen: Subagenten nur, wenn nötig, Tests gezielt. Laut [[KI-PLAN]] gehen offene Aufträge an Opus, Modelle an `blender-opus`.
- Beim Modellieren Blender **sichtbar** (abweichend von unten), stumm, keine Endlosschleife, Fenster danach schließen. Unity und Tests unsichtbar und stumm.

**Pfade auf dem Rechner vom 31.12.2026**:

- Unity wird gesucht, siehe „Unity-Prüfungen“.
- Blender wird gesucht, siehe „Blender-Aufruf“. Blender-MCP war nicht verfügbar, Direktaufruf.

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

- Den Editor sucht der Aufruf unten selbst (Version aus `ProjectVersion.txt`), Projektpfad `Unity`. Immer `-batchmode`, stumm.
- Einzeln nacheinander, nie parallel (gemeinsame Editor-PlayerPrefs, auch bei Projektkopien). Projekt darf nicht im Editor offen sein.
- OHNE `-quit` (beenden sich selbst): `FernHolo.*`, `FernReload.Run`. Alle anderen MIT `-quit`.
- `-nographics` nur, wenn keine Bilder gerendert werden (nicht bei `FernHolo`, `Show*`, `FernShot`, `FernUi`, `FernMenu`, `FernSky`, `FernPerf`; im Zweifel weglassen).
- Höchstens 180 s. Ein Timeout gilt nicht als bestanden.
- Nur Tests zum geänderten Feature (Zuordnung: [[ENTWICKLER]] Abschnitt 4). `FernCheck.Run` und `FernPerf.Run` nur auf Wunsch oder am Ende größerer Etappen.

Vom Projektstamm aus, Tool-Timeout mindestens 200000 ms:

```powershell
# Editor passend zur Projektversion suchen: Hub-Standard, eigener Hub-Ordner, dann alle Laufwerke
$v = (Select-String Unity\ProjectSettings\ProjectVersion.txt -Pattern '^m_EditorVersion: (.+)$').Matches[0].Groups[1].Value
$roots = @("$env:ProgramFiles\Unity\Hub\Editor")
$second = "$env:APPDATA\UnityHub\secondaryInstallPath.json"
if (Test-Path $second) { $roots += Get-Content $second -Raw | ConvertFrom-Json }
$roots += Get-PSDrive -PSProvider FileSystem | ForEach-Object { "$($_.Root)Unity\Hub\Editor"; "$($_.Root)Neuer Ordner" }
$unity = $roots | Where-Object { $_ } | ForEach-Object { Join-Path $_ "$v\Editor\Unity.exe" } | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $unity) { throw "Unity $v nicht gefunden" }

$p = Start-Process $unity -ArgumentList '-batchmode -quit -nographics -projectPath Unity -executeMethod FernGear.CheckVoyageAlone -logFile Unity\Logs\check.log' -WindowStyle Hidden -PassThru
$null = $p.Handle
if (-not $p.WaitForExit(180000)) { $p.Kill(); "TIMEOUT" } else { "Exit $($p.ExitCode)" }
Select-String -Path Unity\Logs\check.log -Pattern "BESTANDEN|FEHLER|error CS|Exception:"
```

## Blender-Aufruf

Gilt auch für `blender-opus`. Blender selbst suchen (Installer-Ordner und Steam-Bibliotheken, neueste Version):

```powershell
$roots = @("$env:ProgramFiles\Blender Foundation\Blender*")
$steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
if ($steam) {
  $libs = @($steam)
  $vdf = "$steam\steamapps\libraryfolders.vdf"
  if (Test-Path $vdf) { $libs += (Select-String $vdf -Pattern '"path"\s+"(.+)"').Matches | ForEach-Object { $_.Groups[1].Value.Replace('\\','\') } }
  $roots += $libs | ForEach-Object { "$_\steamapps\common\Blender" }
}
$blender = $roots | ForEach-Object { Get-Item "$_\blender.exe" -ErrorAction SilentlyContinue } | Sort-Object { $_.VersionInfo.FileVersion } -Descending | Select-Object -First 1 -ExpandProperty FullName
if (-not $blender) { throw "Blender nicht gefunden" }
```

## Abschluss

- [[BUGFIXES]] (und [[README]], falls betroffen) erst nach bestandener Prüfung aktualisieren. Keine Test- oder Build-Ergebnisse erfinden.
- `Game-Build/` erneuern, sobald ein spielbarer Stand verlangt oder eine Etappe abgeschlossen ist:
  - Regelfall: `py -3 Tools/pack_windows.py` (`python3` gibt es hier nicht; braucht .NET SDK 8).
  - Bei Shader-, Textur-, Szenen- oder Einstellungsänderungen, oder ohne SDK: Editor-Build wie oben mit `-buildTarget Win64 -executeMethod FernBuild.Windows -logFile Unity-Build.log`, mit `-quit -nographics`, im Hintergrund ohne 180-s-Grenze. `Unity-Windows-Build.cmd` nicht unsichtbar starten (`pause` bei Fehlern, anderer Editor-Pfad).

## Dokumente

- [[BESTAND]] Architektur und Stand · [[ENTWICKLER]] Integration, Modellpipeline, Builds · [[BUGFIXES]] Prüfungen, offene Fehler · [[Debugmenu]] Regler, Texte · [[RUECKFRAGEN]], [[POTENZIELLE-PROBLEME]], [[VORSCHLAEGE]] Entscheidungen, Risiken, Ideen.
- [[KI-PAKETE]] KI-Pläne als RAR an externe Agenten geben.
