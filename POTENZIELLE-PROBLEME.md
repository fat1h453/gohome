# Potenzielle Probleme

Risiken und Vermutungen, die noch nicht bestätigt sind. Belegte Fehler stehen in [BUGFIXES.md](BUGFIXES.md).

## Steam Deck und Proton

| Nr. | Risiko | Anhaltspunkt | Prüfung |
|---|---|---|---|
| P-01 | Controller-Bedienung ist eingebaut (`Input/Fernlicht.Gamepad.cs`), aber noch mit keinem echten Controller gespielt. | Achsen sind für das Xbox-Layout gesetzt; Steam Input kann sie anders liefern. | Mit Controller durchspielen |
| P-02 | Menüs haben eine Fokussteuerung (`UI/Fernlicht.MenuFocus.cs`), sind aber noch nicht mit echtem Controller bedient. | Nur Elemente über `MenuButton`, `MenuSlider` und `MenuToggle` sind erreichbar. | Jedes Menü ohne Maus öffnen und schließen |
| P-03 | Tastenhinweis wechselt mit dem Eingabegerät, am echten Controller ungeprüft. | `UI/Fernlicht.Hud.cs` | Sichtprüfung |
| P-04 | Text ist auf dem Steam Deck zu klein. | Auf Bildern in 1280x800 gut lesbar, Textgröße einstellbar. Bei 1024x768 nur etwa 15 px hoch. | Auf dem Gerät ansehen |
| P-05 | Schrift sieht anders aus. | Fehlt die Systemschrift, nutzt `UI/Fernlicht.Style.cs` die eingebaute Unity-Schrift. Das ist nur im Bild geprüft. | Unter Proton starten; besser eine Schrift mitliefern |
| P-06 | Seed-Eingabe ohne Tastatur nicht möglich. | `GUI.TextField` in Debug > World. | Bildschirmtastatur testen |
| P-07 | Spielstände werden nicht zwischen PC und Deck übertragen. | `PlayerPrefs` liegt in der Registry, unter Proton im jeweiligen Prefix. | Speicherort vor Veröffentlichung klären |
| P-08 | Erledigt: Das Speichern alle 7 s ist entfallen, gespeichert wird nur am Terminal. | `SaveSession` in `Core/Fernlicht.Save.cs` | |

## Leistung

Gemessen im Editor bei 1280x800 auf einem PC mit Ryzen 7 7800X3D und RX 7900 GRE, Rechenzeit je Bild:

| Biom | vorher | Sammelzeichnen | Endstand mit allen neuen Inhalten |
|---|---|---|---|
| Dschungel | 10,4 ms | 4,7 ms | 4,3 ms |
| Herbst | 10,8 ms | 5,0 ms | 4,2 ms |
| Wüste | 4,1 ms | 2,4 ms | 2,6 ms |
| Schnee | 6,4 ms | 3,6 ms | 3,4 ms |
| Wasser | 7,6 ms | 3,7 ms | 3,6 ms |

Mit Regen, Schnee und Gewitter misst `FernPerf` nach dem Plan vom Commit `74418bf` 5,8 / 5,2 / 3,4 / 4,4 / 5,6 ms (gleiche Reihenfolge). Das Verfahren ist ein anderes, die Zahlen sind mit der Tabelle nicht vergleichbar. Der alte Stand lag im selben Verfahren höchstens 0,5 ms darunter, einzelne Läufe schwanken um 0,3 ms.

Auf dem Steam Deck ist nichts gemessen. Die Werte lassen sich nicht umrechnen.

| Nr. | Risiko | Anhaltspunkt |
|---|---|---|
| P-09 | Erledigt für Weltobjekte und Wetter: Beides wird gesammelt gezeichnet. Einzeln gezeichnet werden weiterhin Tiere, Figur und Dekoration (höchstens 24 Stücke). | `Rendering/Fernlicht.Batches.cs`, `World/Fernlicht.Weather.cs` |
| P-10 | Teurer Pixel-Shader. | `Island.shader` rechnet je Pixel 9 Schattenabfragen und 8 Lichter mit Lichthof, ohne Backface-Culling. |
| P-11 | CPU-Last je Frame. | `DrawScene` prüft jedes Mal alle Props, also bis zu rund 15.000. |
| P-12 | Collider ohne Nutzen. | Keine Physikabfrage im Code, trotzdem werden `MeshCollider` gebaut und Kapseln je Frame bewegt. |
| P-13 | Erledigt: Stile werden einmal angelegt (`UI/Fernlicht.Style.cs`). | |
| P-14 | Zeitlupe unter 10 fps. | `Tick` verarbeitet höchstens 0,1 s je Frame. |
| P-15 | Shader-Warnung "gradient instruction used in a loop". | `occlusion` nutzt `tex2D` in einer Schleife nach einem vorzeitigen `return`. Vermutlich harmlos; `tex2Dlod` würde sie beseitigen. |

Leistungsdaten vom Steam Deck liegen nicht vor. Vor Optimierungen zuerst messen.

## Welt und Seeds

- **P-16** Neue Props, Tiere oder andere `Rand`-Aufrufe ändern die Welt zu bestehenden Seeds. Neue Tierarten und Dekoration nutzen deshalb eigene Zufallsfolgen. `FernCheck` vergleicht fünf bekannte Seeds.
- **P-17** Findet `Shuffle`, `Beast` oder `Layout` in den begrenzten Versuchen keinen guten Platz, wird der letzte oder ein Standardwert genommen. Ungünstige Seeds sind möglich. Ein Massentest über viele Seeds fehlt.
- **P-18** Die Grapple-Route hat zwischen Anker 2 und 3 nur 0,8 m Reserve.
- **P-19** Neue Tiere, die nicht hinten angehängt werden, verschieben feste Indizes (Wölfe 7-9, Gorilla 13, Fische ab 14, Krabben ab 21).

## Balance

- **P-20** Nachts wirken zwei Faktoren von 1,55 zusammen (2,40). Eine Krabbe macht dann rund 94 Schaden bei 100 HP Grundleben. Beim Betreten des Wasserbioms erscheinen bis zu acht, höchstens drei greifen gleichzeitig an. Ob beide Faktoren gewollt sind, ist unklar.
- **P-21** Ausholzeit und Angriffspause sinken nachts ebenfalls. Weitere Verschärfung kann unfair werden.
- **P-22** Lebende Tiere bekommen bei Einbruch der Nacht keine zusätzlichen HP: `Wildlife` hebt nur das Maximum (`life`), nicht `health`. Relevant, sobald `nightHp` über 1 liegt.
- **P-23** Maximale Fähigkeiten sind kaum erreichbar: rechnerisch rund 55 Stunden Sprint und 10,5 Stunden Heilung für Stufe 10.
- **P-24** Teilweise erledigt: Risse und Gesicht richten sich nach dem Anteil an `maxLife`. `injury` (Hinken, Haltung) nutzt weiter feste HP-Werte (ab 95 abwärts).

## Speichern und Einstellungen

- **P-25** Erledigt: Werte aus dem Debug-Menü gelten nur vorübergehend, bis man "Save" drückt.
- **P-26** "Quit Game" verändert den Spielstand nicht. "Restart Game" löscht ihn seit dem Plan `bc7a83c` sofort und ohne Nachfrage.
- **P-27** Änderungen an `companyName` oder `productName` machen vorhandene Spielstände unauffindbar.
- **P-28** Die Statistik-Taste lässt sich auf bereits belegte Tasten legen.

## Werkzeuge und Repository

- **P-29** `Unity-Start.cmd` startet einen vorhandenen Build auch nach Codeänderungen. Vor Tests neu bauen. Am 27.12.2026 neu gebaut.
- **P-30** Erledigt: `Unity-Build.log` steht in `.gitignore`. Der Build in `/Game-Build/` liegt auf Wunsch im Repository.
- **P-31** `build_run_cycle.py` und `build_scuba_canister.py` sind für Blender 4.3 geschrieben und könnten mit 5.3.1 scheitern. `bake_motion.py` wurde im Arbeitsverzeichnis bereits auf 5.x angepasst; ob das Ergebnis der bisherigen `RunCycle.csv` entspricht, ist hier nicht geprüft.
- **P-32** `bake_motion.py`, `build_run_cycle.py` und `build_scuba_canister.py` schreiben auch in `Fernlicht.html`. Diese Datei soll unverändert bleiben, also vor dem Ausführen anpassen.
- **P-33** Erledigt: `Blender/lumen.py` exportiert Modelle in das Format von `Lumen.bytes`.
- **P-34** Speichert Blender die `.blend`-Datei in neuerer Version, lässt sie sich in 4.3 eventuell nicht mehr öffnen. Vorher sichern.

## Neue Inhalte

- **P-35** Die 61 neuen Klänge sind berechnet und nur gemessen, nicht angehört. Glaubwürdigkeit der Tierstimmen und das Verhältnis von Musik, Umgebung und Rufen müssen mit Kopfhörern beurteilt werden.
- **P-36** Harte Dekoration (Solarwracks, Kühlrohre, Masten, vereiste Felsen, Holzstapel, junge Ahorne) ist ein Hindernis. Sie hält Abstand zu Wegen und Questorten, die Kollision ist aber noch nicht im Spiel abgelaufen.
- **P-37** (erledigt) Alle Tiere, Pflanzen, Bauten und Questgegenstände sind neu gebaut. Aus `Lumen.bytes` kommen noch Gelände, Himmel, Meer, einfache Effektformen sowie Haare und Kopfbedeckungen der Spielfigur.
- **P-42** Pflanzen und Tiere sind nur auf Standbildern geprüft: Schwingen im Wind, der Wechsel zum Fernmodell (Vorgabe 70 m) und die Übergänge zwischen Gangarten müssen im Spiel angesehen werden.
- **P-44** Figur: Bei Kehrtwenden gleiten die Füße kurz über den Boden (gewollt). Auf hohen Sprint-Stufen (bis 9,4 m/s) erreicht ein Fuß seinen Platz beim Abstoß um einige Zentimeter nicht.
- **P-43** Bei hohem Tempo rutschen die Füße mancher Tiere leicht, weil die Schrittrate fest an den Weg gekoppelt ist (`Species.step`).
- **P-40** Die Presets Cozy und Hard sowie die Werte der neuen Tiere sind geschätzt, nicht gespielt.
- **P-41** (erledigt) Sprechblasen sind jetzt Text statt Bild und folgen der Textgröße. Die alten Bilder `Satz0` bis `Satz13` liegen noch in `Resources` und vergrößern den Build um ihre Dateigröße, das Spiel lädt sie nicht.
- **P-38** Haltungen, Antenne, Flüssigkeit in der HP-Kugel und Steppenläufer sind nur auf Standbildern geprüft, nicht in Bewegung.
- **P-39** Zwei Lizenzfragen bleiben beim Herausgeber: die Umsatzgrenze von Unity Personal (siehe ENTWICKLER.md) und die Nutzungsrechte an Schriften, falls eine mitgeliefert wird (V-06).
- **P-45** Auch die 33 neuen Klänge (Laubschritte, Seestern, Bär, Wespe, Raketen) sind nur gemessen, nicht angehört. Die Laubschritte wurden auf Wunsch neu erzeugt, weil sie nicht nach Blättern klangen, die neue Fassung muss noch jemand anhören. Klingt sie zu sehr nach Knistern oder Feuer, in `leaf_walk` und `leaf_run` (`Tools/generate_sounds.py`) die Risse je Blatt senken und das Reiben erhöhen.
- **P-46** Drop-Chance (12 %), Raketen, Feuerschaden und Leben der neuen Tiere sind geschätzt, nicht gespielt.
- **P-47** Atmungskanister in der Wüste gibt es nur, wenn man ihren Regler auf der Seite Breathing Canisters hochstellt.
- **P-48** `Feedback(..., dialogue: true)` richtet die Sprechblase am Inuit statt an der Figur aus, zum Beispiel bei "A snow suit!". Bestand schon vorher.
- **P-49** Die Presets Cozy, Standard, Hard und das eigene Preset enthalten keine geänderten Texte.
- **P-50** Die größeren Sichtweiten kosten auf dem Entwicklungsrechner 0,3 bis 1 ms je Bild (`FernPerf`). Auf dem Steam Deck ist das nicht gemessen. Läuft es dort zu langsam, auf der Debug-Seite Distance zuerst "Trees, rocks, plants up to" und "Detailed models up to" senken.
- **P-51** Der Nebel verdeckt in den meisten Biomen fast alles jenseits von 60 bis 90 m. Größere Sichtweiten fallen erst auf, wenn "Fog density" sinkt.
- **P-52** Das Schattenbild umfasst fest rund 50 m um die Kamera, deshalb endet der Regler "Shadows up to" dort.
- **P-53** Regen, Donner und die Klänge des Terminals sind neu und nur gemessen, nicht angehört. Regen ist rund 10 bis 12 dB, Donner rund 6 dB lauter als vorher. Stehen "Rain volume" und "Thunder volume" zusammen über 1, kann es übersteuern.
- **P-54** Fortschritt geht verloren, wenn man ohne Speichern am Terminal beendet oder das Spiel abstürzt. So verlangt es der Plan; der Hinweis nach dem Intro sagt es, beim Beenden warnt nichts davor.
- **P-55** Terminal unter Proton: Datumsformat und Zeitzone kommen über Windows-Aufrufe, die Wine mit den Werten von SteamOS beantworten soll. Ungeprüft. Kennt die Segmentschrift die Zeichen einer Region nicht (zum Beispiel Arabisch), erscheint ein vereinfachtes Datum oder ISO 8601.
- **P-56** Gesichter, Schläge der Tiere, Rettung am Todesort und das schwebende Terminal sind nur gemessen und auf Bildern geprüft, nicht in Echtzeit angesehen.
- **P-57** Kleine Schönheitsfehler: Beim Losfliegen mit dem Respawnkanister bleiben die ersten CO2-Blasen kurz zurück. Krabbe und Käfer klappen beim Tod die Beine schnell weg (war schon so). Der Kompass zeigt den Kanister noch als Stern.
- **P-58** Hohe Boost-Stufen der Sprungstiefel können über Baumstämme tragen.
- **P-59** Erledigt: Liegende Beute (Seil, Stiefel, Eisbanane, Antenne) steht im Spielstand.
- **P-60** Der Gorilla als Begleiter kann im Kampf die Figur verdecken. Sein Kampf ist nur gegen einen Wolf geprüft.
- **P-61** Die neue Stimme der Figur ist nur gemessen, nicht nach Gehör geprüft.
- **P-62** Propeller, Atemgerät und Würgen sind nur gemessen, nicht nach Gehör geprüft.
- **P-63** Bohren, Lianen, Schnarchen und Nachttiere sind nur gemessen, nicht nach Gehör geprüft.
- **P-64** Kletternde Affen und Bohrer sind auf Einzelbildern und mit Messwerten geprüft, nicht in Echtzeit angesehen.
- **P-65** Die Schwierigkeit der vier Nachttiere ist geschätzt und noch nicht gespielt.
- **P-66** Alle Äste an den Dschungelbäumen werden einzeln gezeichnet. Auf dem Steam Deck ist das nicht gemessen.
- **P-67** Auflösung und FPS-Limit sind im fertigen Spiel nicht an mehreren Bildschirmen geprüft, auf dem Steam Deck gar nicht.
- **P-68** Die Menügeräusche und die Klänge des Vtistics-Menüs sind nur gemessen, nicht nach Gehör geprüft.
- **P-69** Die APK lief auf einem Tablet zu langsam (B-25). Die schnellere Fassung ist dort noch nicht gemessen, auch Speicher, Erwärmung und Größe der Touch-Tasten sind ungeprüft.
- **P-70** Einfache Grafik: Der Schatten reicht nur 26 m weit und wird in jedem zweiten Bild erneuert. Bei wenigen Bildern je Sekunde können Schatten bewegter Tiere leicht nachlaufen.
- **P-71** Die Klänge zu Drache, Rittern, Elfen, Eisbanane, Antenne, Speicherknopf, Panzerketten, Propellern und Bohren sind nur gemessen, nicht nach Gehör geprüft.
- **P-72** Drachenflug und Burg sind auf Bildern und mit Messwerten geprüft, nicht in Echtzeit und nicht auf dem Steam Deck. Auf dem Entwicklungsrechner kostet beides weniger Zeit je Bild als der Dschungel (`FernPhone`). Läuft der Flug dort zu langsam, "Flight: fog" auf der Seite Antenna / Dragon erhöhen.
- **P-73** Der Kampf zwischen Gorilla und Jeti ist rechnerisch geprüft (mit Eisarmen gewinnt er, ohne verliert er). Ob er sich spannend anfühlt, ist offen.
- **P-74** Fällt die Antenne an eine unzugängliche Stelle, hilft nur die Debug-Seite Antenna / Dragon. Kniet der Königstintenfisch unerreichbar, hilft "King squid kneels" auf der Seite Gear.
- **P-75** Der Wechsel zwischen Fäusten und Handschuh liegt am Controller auf dem Steuerkreuz (links, rechts), mit einem echten Controller aber ungeprüft.
- **P-76** Kombinieren, Übergabe und Schlafenlegen sind auf Bildern und automatisch geprüft, nicht in Echtzeit angesehen. Die Klänge `fuseWhirl` und `fusePop` sind nur gemessen.
- **P-77** Steht beim Kombinieren etwas dicht vor der Kamera, kann es die Gegenstände kurz verdecken.
- **P-78** Alt+F4 oder das Schließen des Fensters beendet das Spiel ohne Schlafenlegen.
- **P-79** Spurts der Eidechsen, Flug der Elfen und Freude im Vorbeilaufen sind mit Messwerten und Bildern geprüft, nicht in Echtzeit. Wirken die Eidechsen zu hektisch, "Lizards: jerkiness" auf der Seite Wildlife senken.
- **P-80** Drachenkampf und Schwimmen sind mit Messwerten und Einzelbildern geprüft, nicht in Echtzeit. Die 14 neuen Klänge sind nicht nach Gehör geprüft.
- **P-81** Die Reise hinter der Burg wird nicht gespeichert. Wer unterwegs stirbt oder lädt, beginnt wieder beim letzten Speicherknopf.
- **P-82** Das Fahrgefühl beim Schwimmen ist nur automatisch gefahren. Fühlt es sich zu träge oder zu rutschig an: "Rudder", "Grip in turns" und "Throttle" auf der Seite Water Planet.
- **P-83** Das Riff zeichnet bis zu rund 200 Modelle je Bild, auf dem Steam Deck ungemessen. Hilft "Reef visible within".
- **P-84** Gorillaplanet und Rückflug sind mit Messwerten und Einzelbildern geprüft, nicht in Echtzeit. Die 7 neuen Klänge sind nicht nach Gehör geprüft.
- **P-85** Das Gemälde besteht aus rund 31.000 Dreiecken, dazu kommen Tempel und Insel mit rund 24.000. Auf dem Steam Deck ungemessen.
- **P-86** Das wartende UFO wird nicht gespeichert. Nach dem Laden beginnt das Spiel wie immer am letzten Speicherknopf.
- **P-87** Eiszelle, Kugelfisch-Fahrt und Kraftmoment des Gorillas sind mit Einzelbildern geprüft, nicht in Echtzeit.
- **P-88** Die plastischen Gesichter haben mehr Dreiecke. Auf Steam Deck und Android ungemessen.
- **P-89** Angeln ohne Hinweis: Wer den Fisch nicht von allein mit der Angriffstaste fängt, kommt in der Quest nicht weiter. Der Plan will das so.
- **P-90** Musik, Drachenrufe, Tierlaute und der Unterwasserklang der Diamantsuche sind nur technisch geprüft, nie nach Gehör. Lautstärken auf den Debug-Seiten der Orte.
- **P-91** Troll, Magiestoß, Absturz, Werkstatt und Seegefecht sind mit Einzelbildern und Simulation geprüft, nicht in Echtzeit gespielt.
- **P-92** Der Troll muss gegen einen Baum rennen. Auf der Wiese vor der Burg stehen nur wenige, ein Hinweis nennt sie einmal.
- **P-93** Beim Absturz fliegt die Kamera kurz durch Baumkronen.
- **P-94** Der Gorillaplanet hat deutlich mehr Pflanzen. Auf Steam Deck und Android ungemessen.
