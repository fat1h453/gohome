# Potenzielle Probleme

Risiken und Vermutungen, die noch nicht bestätigt sind. Belegte Fehler stehen in [BUGFIXES.md](BUGFIXES.md).

## Steam Deck und Proton

| Nr. | Risiko | Anhaltspunkt | Prüfung |
|---|---|---|---|
| P-01 | Ohne Gamepad-Eingabe ist das Spiel nur über ein Steam-Input-Layout spielbar. | `Update` fragt nur Tastatur und Maus ab. | Mit Controller durchspielen |
| P-02 | Menüs lassen sich mit Controller nicht bedienen. | IMGUI ohne Fokussteuerung; Editor und Todesbildschirm brauchen die Maus. | Jedes Menü ohne Maus öffnen und schließen |
| P-03 | Der Tastenhinweis passt nicht zum Controller. | `Satz13` ist ein Bild der Taste "E". | Sichtprüfung |
| P-04 | Text ist bei 1280x800 zu klein. | Kompassbeschriftung rechnerisch 10 px (`DrawCompass`), Versionszeile der Statistik ca. 12 px. | Screenshot auf dem Gerät |
| P-05 | Schrift sieht anders aus oder Zeichen fehlen. | `hudFont` nutzt die Systemschriften Bahnschrift und Arial, die unter Proton fehlen können. | Unter Proton starten; besser eine Schrift mitliefern |
| P-06 | Seed-Eingabe ohne Tastatur nicht möglich. | `GUI.TextField` in Debug > World. | Bildschirmtastatur testen |
| P-07 | Spielstände werden nicht zwischen PC und Deck übertragen. | `PlayerPrefs` liegt in der Registry, unter Proton im jeweiligen Prefix. | Speicherort vor Veröffentlichung klären |
| P-08 | Häufiges Speichern verursacht Ruckler. | `Save` ruft alle 7 s `PlayerPrefs.Save` auf. | Frametimes messen |

## Leistung

| Nr. | Risiko | Anhaltspunkt |
|---|---|---|
| P-09 | Sehr viele Draw Calls, besonders im Schnee. | Jedes Teil ist ein eigener `Graphics.DrawMesh` ohne Instancing. Im Winter bis zu 1760 Flocken, die zusätzlich in den Schattenpass gehen. |
| P-10 | Teurer Pixel-Shader. | `Island.shader` rechnet je Pixel 9 Schattenabfragen und 8 Lichter mit Lichthof, ohne Backface-Culling. |
| P-11 | CPU-Last je Frame. | `DrawScene` prüft jedes Mal alle Props, also bis zu rund 15.000. |
| P-12 | Collider ohne Nutzen. | Keine Physikabfrage im Code, trotzdem werden `MeshCollider` gebaut und Kapseln je Frame bewegt. |
| P-13 | Speichermüll durch UI. | `DrawCompass`, `DrawSkillStats` und andere erzeugen bei jedem Aufruf neue `GUIStyle`-Objekte. |
| P-14 | Zeitlupe unter 10 fps. | `Tick` verarbeitet höchstens 0,1 s je Frame. |
| P-15 | Shader-Warnung "gradient instruction used in a loop". | `occlusion` nutzt `tex2D` in einer Schleife nach einem vorzeitigen `return`. Vermutlich harmlos; `tex2Dlod` würde sie beseitigen. |

Leistungsdaten vom Steam Deck liegen nicht vor. Vor Optimierungen zuerst messen.

## Welt und Seeds

- **P-16** Neue Props, Tiere oder andere `Rand`-Aufrufe ändern die Welt zu bestehenden Seeds. Für Seed-Kompatibilität zusätzliche Inhalte mit eigenem Zufallsgenerator nach `Layout` platzieren.
- **P-17** Findet `Shuffle`, `Beast` oder `Layout` in den begrenzten Versuchen keinen guten Platz, wird der letzte oder ein Standardwert genommen. Ungünstige Seeds sind möglich. Ein Massentest über viele Seeds fehlt.
- **P-18** Die Grapple-Route hat zwischen Anker 2 und 3 nur 0,8 m Reserve.
- **P-19** Neue Tiere, die nicht hinten angehängt werden, verschieben feste Indizes (Wölfe 7-9, Gorilla 13, Fische ab 14, Krabben ab 21).

## Balance

- **P-20** Nachts wirken zwei Faktoren von 1,55 zusammen (2,40). Eine Krabbe macht dann rund 94 Schaden bei 100 HP Grundleben, und beim Betreten des Wasserbioms erscheinen bis zu acht. Ob beide Faktoren gewollt sind, ist unklar.
- **P-21** Ausholzeit und Angriffspause sinken nachts ebenfalls. Weitere Verschärfung kann unfair werden.
- **P-22** Lebende Tiere bekommen bei Einbruch der Nacht keine zusätzlichen HP: `Wildlife` hebt nur das Maximum (`life`), nicht `health`. Relevant, sobald `nightHp` über 1 liegt.
- **P-23** Maximale Fähigkeiten sind kaum erreichbar: rechnerisch rund 55 Stunden Sprint und 10,5 Stunden Heilung für Stufe 10.
- **P-24** `injury` und die Risse im Anzug nutzen feste HP-Werte (95, 83, 57, 31) statt eines Anteils von `maxLife`.

## Speichern und Einstellungen

- **P-25** `solstice.*` enthält auch Momentwerte. Eine einmal per Regler gesetzte Unverwundbarkeit ("Immunity seconds") gilt bei jedem Start erneut.
- **P-26** Nach dem Ende behält "Quit Game" die Fähigkeitsstufen, "Restart Game" löscht sie.
- **P-27** Änderungen an `companyName` oder `productName` machen vorhandene Spielstände unauffindbar.
- **P-28** Die Statistik-Taste lässt sich auf bereits belegte Tasten legen.

## Werkzeuge und Repository

- **P-29** `Unity-Start.cmd` startet einen vorhandenen Build auch nach Codeänderungen. Vor Tests neu bauen.
- **P-30** `/Windows/` und `Unity-Build.log` stehen nicht in `.gitignore` und könnten versehentlich eingecheckt werden.
- **P-31** `build_run_cycle.py` und `build_scuba_canister.py` sind für Blender 4.3 geschrieben und könnten mit 5.3.1 scheitern. `bake_motion.py` wurde im Arbeitsverzeichnis bereits auf 5.x angepasst; ob das Ergebnis der bisherigen `RunCycle.csv` entspricht, ist hier nicht geprüft.
- **P-32** `bake_motion.py`, `build_run_cycle.py` und `build_scuba_canister.py` schreiben auch in `Fernlicht.html`. Diese Datei soll unverändert bleiben, also vor dem Ausführen anpassen.
- **P-33** Im Repository findet sich kein allgemeiner Export von Blender nach `Lumen.bytes`; nur `build_scuba_canister.py` nennt die Datei. Für neue Modelle wird ein Exporter gebraucht.
- **P-34** Speichert Blender die `.blend`-Datei in neuerer Version, lässt sie sich in 4.3 eventuell nicht mehr öffnen. Vorher sichern.
