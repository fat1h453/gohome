# Prüfstand und offene Unity-Regressionstests

[Kontext](CLAUDE.md) · [Testumgebung](ENTWICKLER.md) · [Risiken](POTENZIELLE-PROBLEME.md)

**Statische Prüfung vom 28.12.2026** · 503 zusätzliche Einstellwerte sind eindeutig registriert, mit Verwendung im Quellcode, passender Menüseite und Vorgabe im Wertebereich. Die damals 37 (inzwischen 81) Modelle in `VoyageModels.bytes` haben gültige Indizes und endliche Koordinaten. Alle neu referenzierten Modell- und Klangnamen wurden gefunden. Eine separate stumme Blender-Vorschau umfasste 20 Einzelmodelle. Die Asset-GUIDs wurden auf Duplikate geprüft.

Eine unabhängige Rechenprobe mit Standardwerten erfasste 62.504 Punkte des Zugangs, der Rutschenmittellinie und der Stationsfläche in vier Drehungen, mit beiden Kurvenrichtungen und 13 seitlichen Plateauversätzen. Alle Punkte blieben im Wüstenbereich innerhalb der Insel und auf oder über dem berechneten Gelände. Die Probe erfasst keine prozeduralen Hindernisse. Die Schadensrechnung für S1 ergab 26,5 und 40,9 HP.

## Prüfstand zu KI-PLAN.md

**Umgebung.** 28.12.2026, Linux-Container ohne Unity-Editor. Quellen und Editorprüfungen wurden mit Roslyn übersetzt und im vorhandenen Windows-Player (Unity 6000.3.10f1) stumm unter Wine ausgeführt. `Awake` lief dabei wie im Editor nur auf ausdrücklichen Aufruf. Zum Vergleich lief ein Teil der Reihen auch mit dem Commit vor der Umsetzung.

| Prüfung | Ergebnis |
|---|---|
| Übersetzung des Spielcodes | Ohne Fehler |
| `FernGear.CheckPlanAlone` (neu) | 80 Prüfungen erfolgreich, 0 Fehler |
| `FernGear.CheckVoyageAlone` | 30 Prüfungen erfolgreich |
| `FernGear.CheckQuestAlone`, `CheckJourneyAlone`, `CheckTaleAlone`, `CheckActsAlone` | Ohne Fehler |
| Fingerabdrücke der fünf Referenzwelten | Stimmen mit den Sollwerten in `FernCheck.cs` überein |
| Teile von `FernCheck.Run`: Kleintiere, Raketen, Bären, Stationen, Tiere, `FernStar`, `FernFigure`, `FernBlows`, `FernWild`, `FernEnding`, `FernNight`, `FernMenu`, `FernGear` | Ohne Fehler |
| `FernGear.CheckSagaAlone` | 1 Meldung: Der Jeti wartet die kürzeste Zeit nicht ab. Im Vergleichsstand ebenso vorhanden, dort zusätzlich zwei Meldungen zur Antenne. |
| `CheckQuest` in `FernCheck` | 3 Meldungen zum Schluss im Dschungel: ein Affe fehlt beim Felsen und beim Schlafen, der Gorilla kommt nicht nach. Im Vergleichsstand 5 Meldungen, darunter dieselben. |
| `CheckSettings` in `FernCheck` | 237 Meldungen zu Startwerten der Tiere. Im Vergleichsstand dieselbe Anzahl. |
| Bildproben | Netz und Tempel, König, Sitz, UFO-Absturz, Terminal, Diamant, Schild, Drachenflug, Libelle, Zellenflug und Autoplanet angesehen |
| `Game-Build/` | Kopie 28 Sekunden gestartet, ohne Skriptfehler im Protokoll |

CPU-Zeit für das Zusammenstellen eines Bildes in dieser Umgebung: Dschungel 2,8 ms, Autoplanet 0,6 ms, Zellenflug 0,4 ms. Der Drachenflug braucht mit der stabilen Darstellung 3,0 bis 6,7 ms statt 2,4 bis 5,6 ms. Die Werte enthalten keine Grafikkartenzeit und ersetzen keine Messung auf dem Steam Deck.

**Nicht abgeschlossen.** `FernTerminal` stürzt unter Wine in einer dort nicht vorhandenen Windows-Funktion ab, mit dem Vergleichsstand ebenso. `FernWelt` und `FernPerf` lieferten in dieser Umgebung innerhalb einer Minute kein Ergebnis. Editor-Build, Durchlauf von Hand, Hörprobe, Controller-Durchlauf und Messung auf einem Steam Deck stehen aus.

**In den Prüfungen angepasst.** Der Figureneditor wird vor den Abläufen geschlossen. Der Test zum Umlenken legt die Angel weg. Der Jeti-Test setzt den Antennenbruch zurück. Bei der Ankunft im Ritteruniversum erwartet die Reiseprüfung jetzt Fäuste statt Handschuh (Punkt 17).

## Prüfstand zum Kapselroboter

28.12.2026, dieselbe Umgebung wie oben.

| Prüfung | Ergebnis |
|---|---|
| `FernGear.CheckCapsuleAlone` (neu) | 44 Prüfungen erfolgreich, 0 Fehler. Modelle, Klänge, Ablauf bei Tempo 0,4, 1 und 3, Übergang in den Absturz, Lage des Arms, Aufwachen, kein Speichern. |
| `CheckPlanAlone`, `CheckVoyageAlone`, `CheckQuestAlone`, `CheckJourneyAlone`, `CheckTaleAlone`, `CheckActsAlone`, `CheckSagaAlone` | Ohne Fehler |
| Fingerabdrücke der fünf Referenzwelten | Unverändert |
| Teile von `FernCheck.Run` wie oben | Ohne Fehler, außer `CheckQuest` mit 2 der bekannten Meldungen zum Schluss im Dschungel |
| Bildproben | Figureneditor mit Fenster bei 1280 × 800, Nahaufnahme, Start und Absturz angesehen |
| `Game-Build/` | Erneuert, Kopie 28 Sekunden gestartet, ohne Skriptfehler im Protokoll |

Offen: Überspringen mit Taste und Controller, Klang, Bildrate und das Bild auf dem Steam Deck. Die Texte fehlen in den Bildproben unter Wine, der Hinweis zum Überspringen wurde deshalb nicht gesehen.

| ID | Vorgehen | Erwartung |
|---|---|---|
| K1 | Figur ändern, drehen, Nahaufnahme und Winteranzug wählen, danach starten. | Figur bleibt im Bauch und ragt nirgends heraus. Beim Start dreht sie sich nach vorne, bevor sich der Bauch schließt. |
| K2 | Start einmal ansehen, einmal mit Taste, einmal mit A überspringen. | Beide Wege führen in dieselbe Absturzsequenz. Der Druck auf Start überspringt nicht. |
| K3 | Absturz mit und ohne reduzierte Bewegung ansehen, dann den Arm betreten. | Nur der linke Arm bleibt. Kein Sprung in seiner Lage beim Aufwachen, der Knopf speichert wie bisher. |

## Prüfstand zur Suche im Debug-Menü

28.12.2026, dieselbe Umgebung wie oben. `FernUi` lief mit angepasster Ereignisübergabe, weil dem Player eine Methode des Editors fehlt.

| Prüfung | Ergebnis |
|---|---|
| `FernUi.CheckSearch` (neu) | Ohne Fehler: Begriffe grenzen ein, Unsinn liefert nichts, Schaltflächen, Texte und Seitennamen werden gefunden, Regler in der Trefferliste ändert den Wert, Open page, Clear, Discard und X auf dem Suchfeld wirken |
| `FernUi.CheckReach` bei 1280 × 800 | Alle Elemente der 82 Seiten, der Optionen und einer Trefferliste sind mit dem Steuerkreuz erreichbar |
| `CheckPlanAlone`, `CheckCapsuleAlone`, `CheckVoyageAlone`, `CheckQuestAlone`, `CheckJourneyAlone`, `CheckTaleAlone`, `CheckActsAlone` | Ohne Fehler |
| `CheckSagaAlone` | 1 Meldung: Der Jeti wartet die kürzeste Zeit nicht ab. Sie trat schon im Vergleichsstand zu KI-PLAN.md auf. |
| Teile von `FernCheck.Run`: Einstellungen, Schläge, Wildtiere, Menü | Ohne Fehler, außer `CheckQuest` mit den 2 bekannten Meldungen |
| Bildproben | Trefferliste und Seite Hologram bei 1280 × 800 angesehen. Die Menüschrift fehlt unter Wine. |
| `Debugmenu.md` | Aus der laufenden Regler- und Textliste erzeugt: 1820 Regler und 315 Texte, jeder mit Beschreibung |
| `Game-Build/` | Erneuert, Kopie 28 Sekunden gestartet, ohne Skriptfehler im Protokoll |

Offen: Texteingabe mit echter Tastatur und mit der Bildschirmtastatur des Steam Decks, Esc und B, Lesbarkeit der Beschriftung.

| ID | Vorgehen | Erwartung |
|---|---|---|
| M1 | P öffnen, Strg+F, `wolf speed` tippen, einen Regler ändern, Esc zweimal. | Nur passende Zeilen. Erstes Esc leert die Suche, das zweite schließt das Menü. |
| M2 | Auf dem Steam Deck das Suchfeld mit A wählen, mit STEAM+X tippen, Treffer ansteuern, X auf dem Suchfeld. | Bedienung ohne Maus. Danach steht wieder die vorherige Seite. |

## Korrektur des Trollversatzes

Früher setzte `ResetTroll()` auch einen bewusstlosen Troll zum Lager zurück. Jetzt übernimmt die Methode zuerst die fixierte Lage samt Winkel und setzt `TrollOut`. `SessionData` enthält die drei Werte unabhängig vom Schildbesitz. Bei älteren Spielständen mit Schild dient einmalig die bisherige Lagerposition als Ersatz. Siehe [Plan 1](KI-PLAN.md).

## Wrack und Troll

| ID | Vorgehen | Erwartung |
|---|---|---|
| W1 | Vor dem Frieden Seilträger beobachten, Seil erhalten, Dschungelfrieden auslösen und zurückkehren. | Bis zum Frieden übliche Affenreaktionen. Danach untersucht genau derselbe Affe die Teile mit Lupe, Recherche, Notizen und Kopfkratzen. |
| W2 | Ohne Magnet nahe herangehen. Dann mit Magnet bei Radius + 0,01 m, exakt am Radius und direkt daneben testen. Während der Montage mehrfach ein- und austreten. | Ohne Magnet und außerhalb kein Bau. Auf der Grenze startet ein einziger Aufbau, ohne Zielen oder Taste. |
| W3 | Zwei Layouts mit Hindernissen testen. Beim Bau und nach Fertigstellung rechts speichern und laden. Alle Teile abgeben. | Links ein fester Monitor, Mitte Wrack, rechts funktionierender Knopf. Symbolfolge 3 → Schnabel → Diamant. Nur rechts ändert sich der Speicherzeitpunkt. |
| T1 | Troll an unterschiedlichen Bäumen zu Fall bringen. Nach dem letzten Rückschritt Position und Winkel aufzeichnen. Gegen ihn laufen und ihn treffen. | Keine Änderung der Körpertransformation, kein erneuter Angriff, genau ein Schild. |
| T2 | Vor Aufnahme Burg verlassen, neu betreten, Schild holen, erneut verlassen und später mit der Libelle zurückkehren. | Fortlaufend `TrollOut` an derselben Stelle, zunächst genau ein erreichbarer Schild, nach Aufnahme keiner am Boden. |
| T3 | Nach Rückkehr rechts speichern, laden und zum Troll gehen. Mit einem alten Stand mit Schildbesitz und anschließend frischer Partie wiederholen. | Neue Daten behalten alle drei Koordinaten und den Winkel. Altdaten erhalten einen festen Ersatzort. Eine neue Partie enthält keinen alten K. o. |

## Kampf und Wetter

| ID | Vorgehen | Erwartung |
|---|---|---|
| D1 | Langsamen und schnellen Flug aufnehmen. Über mehrere Schlagwechsel den Abstand messen. | Regen, Schnee, Blitze, Donnerereignisse und Frösteln überlagern sich. Die mittlere Distanz sinkt. |
| D2 | Umgebungsblitze auf null, Blitzlicht aus. Unmittelbar vor und nach dem Treffer pausieren. | Exakt ein Antennenbruch. Der defekte Mast bleibt sichtbar, keine neue Jeti-Antenne. Bild und Ton können den Fortschritt nicht verhindern. |
| D3 | Griffszenen mit großer und kleiner Eisdrachengröße vergleichen. Bis zum Schwimmen weiterspielen. | Inuit winkt, greift, zieht und verliert den Spieler. Keine Schüsse während des Griffs. Ein Wassereintritt, keine Gewitterschleife unter Wasser. |

## Wüste, Gerät und Rückflug

| ID | Vorgehen | Erwartung |
|---|---|---|
| S1 | Ohne Heilquelle, Hitze 80, Heizung 0, Grundrate 2,65 und Faktor 1 jeweils zehn Sekunden mit gehobenem und gesenktem Schild messen. | 26,5 gegenüber 40,9 HP Verlust, innerhalb eines Simulationsschritts. Bei deaktivierten Tropfen unveränderte Wirkung. |
| S2 | Ohne Schild, mit getragenem Schild und mit vorher gezückter Angel auf den Einstieg gehen. Während der Fahrt Zielen loslassen. | Ohne Schild keine Fahrt. Mit Besitz automatisch aufsitzen. Panzer unten, Sitz oben, Wasser aus dem Mund, beide drehen zusammen. |
| S3 | Während der Fahrt pausieren, bei geringer Gesundheit sterben, Wiederbelebung und regulären Ausstieg getrennt testen. | Standardschaden bleibt aktiv. Kein doppelter Schild, kein blockierter Blick, keine ungewollte zweite Fahrt. |
| F1 | Vor dem Diamanten zur Station rutschen, auf den Bauch springen, zum Wrack zurücklaufen. | Alle fünf Gerätegruppen sichtbar, zwei Köpfe und eine Wölbung. Kein vorzeitiger Ruf. Rückweg frei. |
| F2 | Nach dem Diamanten seitlich berühren, schlagen, am Kopf landen, dann mit normalem Sprung und Sprungstiefeln auf die Wölbung springen. | Nur eine absteigende Bauchlandung löst aus. Ein Gerät wandert durch den Hals und kommt aus einem Maul. |
| F3 | Auswurf vor dem Fang abbrechen, erneut auslösen, nach Erhalt wiederholt springen. | Vor Besitz wiederholbar. Nach Besitz keine Beule, kein Duplikat und genau ein Abholtimer. |
| L1 | Alten Drachenruf vor dem Duell testen. Nach dem Duell `dragonAgain` aktivieren. Mit Funkgerät und kurzer Wartezeit unter einem Dach warten, dann ins Freie gehen. | Erster Drache wie bisher. Später ausschließlich die Roboterlibelle. Sie wartet auf freien Raum und nimmt den Spieler automatisch auf. |
| L2 | Im Warten rechts speichern und laden. Bis zur Burg mitfliegen. | Restzeit bleibt bestehen. Ein Lichtring, eine Landung, keine Drachenpose oder Drachenstimme. Spieler frei, Inuit gefangen, Troll am alten Ort. |

## Audienz und Schlussbild

| ID | Vorgehen | Erwartung |
|---|---|---|
| Q1 | Früher Burgbesuch, später hinter dem Thron und neben dem König stehen. Dann vor den Sitz der Königin gehen. | Nur am richtigen Sitz mit Diamant nach der Libelle beginnt die Übergabe. |
| Q2 | Während der Übergabe Angriff und Zielen halten. Am Handwechsel pausieren. | Genau ein Stein wandert von der Figur zur Königin und aufs Diadem. Erst danach bewegt die Königsmagie den Spieler. |
| Z1 | Zelle vor und nach dem Verschließen von beiden Seiten prüfen. | Beide Personen befinden sich vollständig in einer Zelle. Feuer, alter Gefangener und ortsfeste Kollision bleiben nicht als Kopie zurück. |
| Z2 | Flug mit maximal zulässiger Drehung, kleinster zulässiger Zelle und beiden Figurenvarianten prüfen. | Körper wechseln die Seiten, reagieren auf Stöße, bleiben im Innenraum. Beide Gesichter zeigen Angst und beide Arme fuchteln. |
| Z3 | Reduzierte Bewegung, stumme Prüfung, Pause während des Flugs. Ereignisse für beide Schreistimmen protokollieren. | Ruhiger Horizont bei sichtbarer Zellendrehung, zwei getrennte Stimmenereignisse, keine fortlaufenden Timer in Pause. |
| A1 | Bis zum Stillstand und weitere 60 Sekunden warten. Mit leerem Schlusstext wiederholen. | Nur Autos, LKWs, Motorräder und Bobbycars neben der Zelle. Kein neuer Auftrag, kein zweiter Aufprall, Pause und Beenden verfügbar. |

## Übergreifende Abnahme

- **P1** · Jeden neuen Regler mit Minimum, Vorgabe und Maximum prüfen. Save, Discard, Reset und eigenes Preset durchlaufen. Sichtbar geänderte Geometrie muss mit der zugehörigen Kollision übereinstimmen.
- **P2** · Alle Referenzseeds und die vier Wüstenrichtungen abdecken. Prüfen, dass der frühere Weg zum Winteranzug und beide Terminals erreichbar bleiben.
- **P3** · Einmal vom neuen Spiel bis zum Autoplaneten ohne Sprungziele spielen. Die Reihenfolge von Antennenbruch, Trollsturz, Diamant, Funkgerät, Diadem und Landung protokollieren.
