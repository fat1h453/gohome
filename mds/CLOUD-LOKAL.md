---
tags:
  - go-home
  - arbeitsweise
stand: 2026-12-30
beschreibung: Abgrenzung zwischen Umsetzung in der Cloud und lokal
---

# Cloud oder lokal?

Gilt für künftige Anforderungen an Go Home. **Cloud** ist eine Claude-Code-Sitzung in einem Linux-Container ohne Grafikkarte und ohne Unity-Editor. **Lokal** ist der Windows-Rechner mit Unity 6000.3.10f1 und Blender 5.3.1 ([[CLAUDE]]).

## Kurzregel

- **Cloud:** Alles, was sich in Textdateien ändern und durch Übersetzen oder Rechnen belegen lässt.
- **Lokal:** Alles, was den Unity-Editor, eine Grafikkarte, Ohren, Hände oder das Steam Deck braucht.
- **Beides:** In der Cloud bauen, lokal abnehmen. Bis dahin bleibt der Punkt in [[BUGFIXES]] „Offen“.

## Nach Art der Anforderung

| Anforderung | Umsetzen | Abnehmen | Anmerkung |
|---|---|---|---|
| Spiellogik, Zustände, Abläufe, Fehlerbehebung in C# | Cloud | Lokal | Unity-Prüfungen nur lokal verbindlich |
| Debug-Menü P, Regler, englische Spieltexte | Cloud | Lokal | Lesbarkeit und Bedienung ansehen |
| Doku, Planung, Code-Durchsicht | Cloud | Cloud | Keine lokale Abnahme nötig |
| Modelle aus den Python-Skripten (`Blender/`, `Tools/`) | Cloud | Lokal | Cloud mit dem Paket `bpy` statt Blender-MCP |
| Modellieren nach Augenmaß, Arbeit in `Fernlicht.blend` | Lokal | Lokal | Braucht die Ansicht in Blender |
| Erzeugte Klänge und Musik (`.wav`) | Cloud | Lokal | Werte messbar, Klang nur nach Gehör |
| Shader, Texturen, Szene, Projekteinstellungen | Lokal | Lokal | Editor-Build nötig. Quelltext ändern geht in der Cloud, bleibt aber ungeprüft |
| Neue oder geänderte serialisierte Felder von `Fernlicht` | Lokal | Lokal | `pack_windows.py` kann das nicht |
| Kamera, Animationsgefühl, Fahrgefühl, Timing | Beides | Lokal | Cloud rechnet vor, lokal wird gespielt |
| Bildrate, Standby, Akku auf dem Steam Deck | Lokal | Lokal | Echtes Gerät |
| Controller, Bildschirmtastatur, mehrere Monitore | Beides | Lokal | Echte Hardware |

## Was die Cloud braucht

| Baustein | Stand am 30.12.2026 |
|---|---|
| Python 3.13 | Vorhanden |
| Git LFS (`git lfs pull`) | Geprüft, lädt die `.assets` in `Game-Build/`. Ohne diesen Schritt sind es nur Verweisdateien |
| `bpy` 5.3.1 | Auf PyPI verfügbar, nicht vorinstalliert. Laut [[ENTWICKLER]] liefern unveränderte Skripte dieselben Dateien |
| .NET SDK 8 | Nicht vorinstalliert. Nötig für Übersetzung, `Tools/pack_windows.py` und CSharpier |
| Wine | Nicht vorinstalliert. Nötig, um Prüfungen im Windows-Player auszuführen |

Nach [[CLAUDE]] wird Fehlendes nicht ohne Erlaubnis installiert, sondern gemeldet. Wer Übersetzen und Packen regelmäßig in der Cloud will, trägt die Installation in das Setup-Skript der Cloud-Umgebung ein.

## Prüfen in der Cloud

Ein früherer Lauf am 28.12.2026 ([[BUGFIXES]]) hat den Code mit Roslyn übersetzt und Prüfungen stumm unter Wine im vorhandenen Windows-Player ausgeführt. Das wurde für dieses Dokument nicht nachgestellt.

- Belegbar: Übersetzung ohne Fehler, viele Logikprüfungen, Fingerabdrücke der Referenzwelten, CPU-Zeit, einzelne Bildproben.
- Damals nicht möglich: `FernTerminal` stürzte ab, `FernWelt` und `FernPerf` lieferten in einer Minute kein Ergebnis, Texte fehlten in Bildproben.
- Nie belegbar: Grafikkartenzeit, Hörprobe, Controller, Steam Deck, Editor-Build.

Ein Ergebnis aus Wine wird als solches gekennzeichnet und ersetzt keine lokale Prüfung.

## Übergabe von Cloud nach lokal

1. Die Cloud arbeitet auf einem eigenen Branch, pusht nach Freigabe und nennt die offenen Prüfungen.
2. Lokal den Branch holen, `git lfs pull` ausführen, Unity-Editor schließen.
3. Die genannten Prüfungen einzeln ausführen (Zuordnung: [[ENTWICKLER]] Abschnitt 4).
4. Bei Shader-, Textur-, Szenen- oder Einstellungsänderungen den Editor-Build ausführen.
5. Ergebnis in [[BUGFIXES]] eintragen.

Cloud und lokal nicht gleichzeitig an `Game-Build/` oder an denselben `.bytes`-Dateien arbeiten lassen. Binärdateien lassen sich nicht zusammenführen.

## Bekannte Stolperstelle

`Tools/pack_windows.py` sucht den C#-Compiler nur unter `/usr/lib/dotnet`, also unter Linux. Der in [[CLAUDE]] genannte Regelfall `py -3 Tools/pack_windows.py` kann unter Windows deshalb so nicht übersetzen. Lokal bis zu einer Anpassung den Editor-Build nutzen oder mit `--dll` eine fertige Assembly übergeben.
