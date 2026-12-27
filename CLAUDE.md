# Fernlicht / Go Home: Einstieg für neue Sessions

Cozy-Survival-Spiel im retro-futuristischen Stil. Die Figur stürzt im Dschungel ab und findet über fünf Biome (Dschungel, Herbst, Wüste, Schnee, Wasser) nach Hause. Diese Datei gibt nur den Überblick, Einzelheiten stehen in den verlinkten Dokumenten.

## Zuerst: KI-PLAN.md neu lesen

`KI-PLAN.md` ist der aktuelle Auftrag und **ändert sich zwischen den Sessions**. Alte Aufgaben verschwinden, neue kommen dazu, die Nummern beginnen wieder bei 1.

1. `git fetch` ausführen und nachsehen, ob es auf GitHub Neueres gibt. Der Plan wird auch dort geändert.
2. `KI-PLAN.md` immer ganz lesen, nie aus dieser Datei oder dem Gedächtnis auf den Inhalt schließen.
3. Mit `git log -p -3 -- KI-PLAN.md` und dem Abschnitt "Stand" abgleichen: Was ist neu, was schon erledigt?
4. Nur das Neue oder Geänderte umsetzen. Was aus dem Plan verschwunden ist, bleibt im Spiel, außer der Plan verlangt ausdrücklich die Entfernung.
5. Widerspricht der neue Plan dem Code oder dieser Datei, gilt der Plan. Ausnahme ist "Was nicht brechen darf": dann erst nachfragen.
6. `KI-PLAN.md` selbst nicht ändern, sie gehört dem Nutzer.

## Stand (27.12.2026)

- Umgesetzt: `KI-PLAN.md` bis `KI-PLAN4.md` vom Commit `bc7a83c` (27.12.2026): neues Spiel löscht den Spielstand, Erfinder-Affe, Tageszeit der Bosse, Besuche des Jetis, Dschungel auf dem Gorillaplaneten; Sprung auf den Drachen, Kuppel des UFOs, Elster, Apotheke, Sofortangriff der Ritter, Magiestoß; Troll, Schildkrötenschild, Magnet, UFO im Iglu, Diamant; Musik und Klangwelt der Reise, Kanoniere, Verbeugung am Tempel. `Game-Build/` ist auf diesem Stand.
- Umgesetzt: alle 20 Punkte aus dem `KI-PLAN.md` vom Commit `37bb8b6` (27.12.2026): kleine Elfen, Waffe und Mast des Inuit, Debug-Knöpfe für Gegenstände und Bosse, Angeln mit der Angriffstaste, Kraftmoment des Gorillas, plastische Gesichter, rote Augen nur nachts, Verfolgung, nahtloser Kugelfisch, Gemälde mit Kleidung vom Wurf, Beine im UFO, königliche Füchse, Eiszelle des Inuit als Beginn der Diamantsuche.
- Umgesetzt: `KI-PLAN4.md` vom Commit `0cabaaa` (27.12.2026): Gorillaplanet mit Maya-Tempel, X-Pfahl mit Magnetfesseln, König, Gemälde im Ausstellungsraum, Verbeugung, Rückflug mit dem UFO vor die Holzburg.
- Umgesetzt: `KI-PLAN3.md` vom Commit `0cabaaa` (27.12.2026): Federantrieb im Wasser, Riff mit Abzweigungen, drei Kugelfische, Piratenschiff der Koalas, UFO der Gorillas, Netz und Zeitsprung.
- Umgesetzt: `KI-PLAN2.md` vom Commit `0cabaaa` (27.12.2026): Regeln und Gegenangriffe in der Holzburg, Wurf durch das Königspaar, Drachenflug, Kampf mit dem Eisdrachen, Absturz auf dem Wasserplaneten.
- Umgesetzt: `KI-PLAN.md` vom Commit `0cabaaa` (27.12.2026). Neu darin: Handschuh an der Hose, stumme Antenne im Ritter-Universum, digitale Schrift für den Jump Boost, ruckartige Eidechsen, fliegende Elfen, Freude der Dschungeltiere im Vorbeilaufen.
- Umgesetzt: alle 6 Punkte aus dem `KI-PLAN.md` vom Commit `da5aa53` (27.12.2026): Übergabe der Eisbanane, Drop-Wahrscheinlichkeit nach Tag, Nacht und Tierart, Hinweis nach dem Intro, Schlafenlegen bei "Quit Game", Animation beim Kombinieren, leuchtende Roboterhand.
- Umgesetzt: alle 32 Punkte aus dem `KI-PLAN.md` vom Commit `8b0bc38` (27.12.2026): voller Spielstand mit festem Seed, Wiederkehr je Tier, Baumkollision, Lianen, Aufheben durch Berühren, Bildrand, Seite Breathing Canisters, Speicherknopf mit Roboterarm, Winterkleidung, Elfen, Waffenwechsel, Eisbanane, Antenne, Erddrache und Ritter-Universum. Jeder Wert ist im Debug-Menü einstellbar. Die APK liegt auf Wunsch des Nutzers nicht mehr im Repository.
- Umgesetzt: alle 10 Punkte aus dem `KI-PLAN.md` vom Commit `74418bf` samt Debug-Werten (Wasserbiom, Respawnkanister als R, leere Texte, Gesichtsausdrücke, Kleidung, Leuchtdistanzen, Tierangriffe, Respawn-Ablauf, Zufallsfigur im Editor, Speicherterminal), davor die Pläne bis Commit `e56320f`. Branch: `KD-KI-Entwickler`. Den aktuellen Stand zeigt `git log`.
- Umgesetzt: `KI-PLAN.md` aus dem Commit `0f7ac7a` (Sprungstiefel, Greifhaken, Schneeballhandschuh, Absturzstelle, Iglu-Besuch, Gorilla-Rettung, friedlicher Dschungel, Begleiter).
- Umgesetzt: `KI-PLAN2.md` aus dem Commit `0f7ac7a` (schwebender Rucksack mit wählbarer Farbe, Magenta-Stiefel, Figur mit Maus oder Finger drehen, geschlechtsneutrale Stimme).
- Umgesetzt: `KI-PLAN3.md` aus dem Commit `0f7ac7a` (R-Symbol im Kompass, Blinklicht, Propellerklang, Aufheben mit E, Atemgerät, Laden des letzten Spielstands nach dem Tod).
- Umgesetzt: `KI-PLAN4.md` aus dem Commit `0f7ac7a` (Drohhaltung, kletternde Affen, sitzende Papageien, schwebende Beute, Flucht und Bohrer statt Tod, vier Nachttiere, schlafender Inuit).
- Umgesetzt: `KI-PLAN5.md` aus dem Commit `0f7ac7a` (Pausemenü auf dem Rückengerät, gelbe Menüs, Sprint und Crouch Toggle, Auflösung und FPS-Limit, Nachthelligkeit, digitales Vtistics-Menü, Menügeräusche).
- Auf Wunsch des Nutzers: Android läuft flüssiger (einfache Grafik, 720 Zeilen, Suchraster für Hindernisse). Auf einem Tablet ist das noch nicht gemessen, siehe `ENTWICKLER.md`, Abschnitt Android.
- Fortschritt schreibt nur noch `SaveSession`, ausgelöst durch die Landung auf dem Knopf am Terminal beim Flugzeugwrack, keine andere Stelle.
- Auf Wunsch des Nutzers: Beine drehen sich beim Laufen direkt mit (vom Nutzer bestätigt, nicht wieder träge machen).
- Alle Tiere, Pflanzen, Bauten und Questgegenstände sind neu gebaut, ebenso Gesichter, Kleidung und Ausrüstung der Spielfigur. Kopfform, Nase, Ohren und Haare sind unverändert.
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
| Spielstand: Seed, Ort, Tiere, Beute | `Core/Fernlicht.Session.cs` |
| Eisbanane, Drache, Ritter, Elfen | `Creatures/` (`IceBanana`, `BananaGift`, `Dragon`, `Knights`, `KnightRendering`, `Elves`), `World/Fernlicht.KnightRealm.cs` |
| Kombinieren von Gegenständen, Beenden mit Schlafenlegen | `Player/Fernlicht.Fusion.cs`, `UI/Fernlicht.Farewell.cs` |
| Reise hinter der Burg: Burgkampf, Drachenkampf, Wasserplanet, Piratenschiff, Gorillaplanet, Eiszelle des Inuit | `Story/` (Ablauf in `Fernlicht.Story.cs`) |
| Diamantsuche: Troll, Schildkrötenschild, Magnet, Teile, Diamant | `Creatures/Fernlicht.Troll.cs`, `Player/Fernlicht.TurtleShield.cs`, `Story/` (`RoyalShove`, `MagpieMagnet`, `DiamondCraft`), Regler in `Debug/Fernlicht.TaleTuning.cs` |
| Musik und Klangwelt der Reise | `Audio/Fernlicht.TaleSound.cs` |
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
| `FernShow.Run` | Führt die Laufbewegung im sichtbaren Editor vor, mit `-mute` und ohne `-batchmode -quit`. |
| `FernPerf.Run` | Zeit je Bild mit alten und neuen Sichtweiten. |
| `FernPhone.Run` | Volle gegen einfache Grafik (Android) und Dauer der Simulation, unter einer Minute. |
| `FernStar.Run` | Bilder vom Respawnkanister, Zielordner `FERN_OUT`. |
| `FernGear.CheckSagaAlone` | Kombinieren, Eisbanane, Jeti, Antenne, Drachenflug, Ritter-Universum, Elfen und alle Teile der Reise in rund 35 s. Bilder: `FernGear.Run`. |
| `FernGear.CheckJourneyAlone` | Nur die Reise hinter der Burg, unter 15 s. Läuft auch in `CheckSagaAlone` mit. |
| `FernGear.CheckActsAlone` | Verfolgung, Angel, Bossreise, Eiszelle, Gemälde. Läuft auch in `CheckSagaAlone` mit, dort ohne das Gemälde. |
| `FernGear.CheckTaleAlone` | Jeti, Tageszeit der Bosse, Sprung des Gorillas. Läuft auch in `CheckSagaAlone` mit. |
| `FernGear.CheckQuestAlone` | Drachensprung bis Diamant, Musik, Kanoniere, unter 15 s. Läuft auch in `CheckSagaAlone` mit. |
| `FernNight.CheckAlone` | Nur die Nachttiere und der schlafende Inuit. |
| `FernBlows.CheckAlone` | Nur Tierangriffe und Neubau der Welt. |
| `FernReload.Run` | Laden nach dem Tod, ohne `-quit` starten. |
| `FernBuild.Windows` | Baut `Game-Build/Fernlicht.exe`, zusätzlich `-buildTarget Win64` angeben. |

- Alle Prüfungen (`Fern*`) **nie gleichzeitig** ausführen, auch nicht in Projektkopien: Sie teilen sich die PlayerPrefs des Editors.
- Änderungen am Aussehen immer auf Bildern ansehen, alt gegen neu.
- `Game-Build/` (früher `Windows/`) liegt in Git, damit man das Spiel nach dem Herunterladen direkt starten kann. Nach Codeänderungen neu bauen, `Unity-Start.cmd` startet sonst die alte Fassung. Jeder committete Build vergrößert das Repository um rund 50 MB, also nur fertige Stände committen.
- Ein Probelauf des fertigen Spiels schreibt unter `HKCU\Software\Lumen Transit`. Dort liegen auch echte Spielstände, also nur löschen, wenn der Schlüssel vorher nicht da war.

## Dokumente

| Datei | Inhalt |
|---|---|
| `KI-PLAN.md` | Aktueller Auftrag, ändert sich zwischen den Sessions |
| `ENTWICKLER.md` | Code, Regeln, Bauen, Prüfen, Modelle, Schwierigkeit |
| `BESTAND.md` | Bestandsaufnahme aller Systeme, in Teilen älter als der Code |
| `RUECKFRAGEN.md` | Offene Entscheidungen mit den getroffenen Annahmen |
| `BUGFIXES.md`, `POTENZIELLE-PROBLEME.md`, `VORSCHLAEGE.md` | Behobene Fehler, Risiken, Ideen |

Nach größeren Änderungen den Abschnitt "Stand" (mit Datum und Commit des umgesetzten Plans) und **alle** betroffenen Dokumente der Tabelle nachziehen, auch `BESTAND.md`, `BUGFIXES.md` und `VORSCHLAEGE.md`, dazu die `README.txt`.
