---
tags:
  - dokumentation
  - go-home
beschreibung: Prüfungen und offene Fehler
---

# Prüfstand und offene Unity-Regressionstests

[[CLAUDE|Kontext]] · [[ENTWICKLER|Testumgebung]] · [[POTENZIELLE-PROBLEME|Risiken]]

## Vergleichsporträts am K-Planeten (02.01.2027)

Die dunkle Rückwand des geladenen Rahmens verdeckte die fertigen Fotos. DrawPrintFrame richtet die Goldkante nach vorne aus und setzt das Bild vor die tatsächliche Modellgrenze. FernHolo.MirrorCheck vergleicht jetzt das Helligkeitsmuster der gerenderten Flächen mit den beiden Originalaufnahmen. Alle elf Vergleiche bestanden, darunter der Kamerabot, beide Galerieporträts und beide Fotos auf jeder der vier Werbeseiten.

## Opferung und K-Planet (02.01.2027)

- FernGear.CheckCapsuleAlone hat 457 Prüfungen bestanden. Beim entscheidenden Schuss prüft FernIntroCheck die Sicht auf Waffe und Geschoss, danach wieder die des Roboters. Der Planet erscheint erst nach dem Systemausfall. Kopf und rechter Arm lösen sich aus der letzten Pose vor dem Aufprall.
- FernHolo.ArenaCheck hat die Einfahrt, den Rücksprung zur Stadt nach der Ehrung, das automatische Aufstellen nach einer Niederlage und den lenkabhängigen Drift geprüft.
- FernHolo.YardAndReturnCheck hat beim Sprung aus dem Stand die Bewegung beider Knie geprüft. Das Motorrad wurde angehoben und der Countdown neu gestartet. Lady, Kind und Sportwagen richteten den Blick auf Spike.
- FernHolo.RaceCheck hat mit dem konfigurierten Motorradtempo statt der früheren Testgrenze von 30 m/s bestanden. Der schnelle Fahrer gewann in 92,0 s. Der langsame verlor nach 104,2 s und kam nach 6 s wieder an den Start. Während des magnetischen Transports gilt die Kollisionsmessung am Boden nicht.
- Offen bleiben der Höreindruck und der Test auf dem Steam Deck. Bei voller Tribüne meldete der Editor 24,30 ms für die Zeichenaufrufe im Feld.

## Merge GitHub 9221a31 mit dem lokalen Stand (02.01.2027)

- 01 bis 08 in der GitHub-Fassung. Übernommen vom lokalen Stand: 09 bis 13, fünf Gegnertempos, Sitzhöhenregler, Rücksprung nach dem Sieg und Replay pickup. Die lokale Fassung von 01 bis 08 liegt im Branch `sicherung/vor-merge-2027-01-02`.
- `ArenaModels.bytes` mit `Tools/build_arena.js` neu erzeugt: GitHub-Modelle unverändert, dazu `scrapChopper`.
- Bestanden: `FernHolo.ReturnCheck`, `.ArenaCheck`, `.RaceCheck`, `.CeremonyCheck`, `.VictoryCheck`, `.ShowCheck`, `.CitySight`, `.Heights`, `.Plan47`, `.MirrorCheck`, `.Stage`. `ArenaCheck` erwartet am Palast jetzt die Abholung zum Schrottplatz. Windows-Build erneuert.
- Nicht ausgeführt: CSharpier (nicht installiert), `FernCheck`, `FernPerf`, `RaceStress`, `Hub`.
- Offen: 60 fps auf dem Steam Deck, Controller, Ton und alte Speicherstände von Hand.

## Lokaler Stand vor dem Merge · KI-Plan 01 bis 13 (02.01.2027)

Historisch: Die Prüfungen zu 01 bis 08 betrafen die lokale Fassung, die beim Merge durch die GitHub-Fassung ersetzt wurde.

- Unity 6000.3.10f1 unter Windows, Bildgröße 1280 × 800. FernHolo.ArenaCheck mit 132 Einzelprüfungen und FernHolo.MirrorCheck mit sechs Einzelprüfungen bestanden. Protokolle unter `Unity/Logs/FernHolo.ArenaCheck.log` und `Unity/Logs/FernHolo.MirrorCheck.log`.
- Geprüft wurden unter anderem die vier Wetterkombinationen, der Sprung aus der Fahrt, Rückstoß, Start, Streckenkoordinaten, Sieg, Niederlage, Wiederholung, Abholung, Laufen nach der Landung, Sammeln, Pflanzen und Laden nach dem Speichern an der Lampe. Der Siegtest setzt das Bike schrittweise auf die Ideallinie. Die Gegner fahren selbstständig. Der Spiegeltest prüft den Rostanteil, die Wäsche, Augenfarbe, Spiegelblick und Fotos.
- Die Ausfahrt war durch den unterschiedlich skalierten Rand der Rennstrecke und der Zufahrt blockiert. Die Zufahrt beginnt jetzt vor dem Kollisionsrand. Im Test fährt das Bike nach der Ehrung vom Podest über die Schranke zurück auf die Stadtstraße. Geprüft sind auch die Einfahrt bei −97°, −90° und −83°, fünf getrennte Gegnerwerte und das maximale gemeinsame Tempo.
- Alle acht Sitzhöhenpaare wurden mit unterschiedlichen Fahrer- und Inuitwerten geprüft. FernHolo.Heights hat fünf weitere Prüfungen bestanden, darunter das Abstützen und die Übergänge beim Anfahren, Schieben und Anhalten. Der größte gemessene Bewegung der Hüfte zwischen den festgehaltenen Posen betrug 0,6 cm pro Bild.
- Das Rennbild konnte beim Kamerawechsel auf den Werbetafeln stehen bleiben. Die Rückflugkamera aktualisiert das Bild beim Wechsel sofort. Aufnahmen aller vier Seiten liegen unter `broadcast_0.png` bis `broadcast_3.png`. Weitere Bilder zeigen die einfache Grafik, die Fernansicht, die Feuerwehr, den Müllhelikopter und die Begrüßung.
- Die fünf Samen wurden in Welt 1, 17, 321, 8001 und 42 auf trockenem, freiem Boden geprüft. Der Test setzt die Figur jeweils direkt an die Fundstelle. Die Platzsuche läuft einmal beim Weltaufbau ohne zusätzliche Zufallsaufrufe.
- FernGear.CheckCapsuleAlone meldete 457 erfolgreiche Prüfungen und 0 Fehler. Der erste Batchlauf ohne `-quit` blieb danach offen und wurde vom Zeitlimit beendet. Der Wiederholungslauf mit `-quit` bestand alle 457 Prüfungen und endete mit Rückgabecode 0. Der Windows-Build unter `Game-Build/Fernlicht.exe` wurde erfolgreich aktualisiert. Die Schutzdistanz des Biomplaneten bezieht sich auf den Flug bis zum Landeanflug.
- Die Aufnahmen liegen lokal unter `Unity/Logs/PlanShots`. Beim ersten Lauf ohne Grafikgerät stürzte der Editor beim Rendern ab. Die bestandenen Tests liefen mit Grafikgerät. Für FernHolo immer den Grafikmodus verwenden.
- Offen bleiben insbesondere ein manueller Altspielstandvergleich, Spieltests mit Controller, Tonabnahme und Leistungsprüfung auf dem Steam Deck. Einzelheiten unter [[KI-PLAN]].

## KI-Plan 07 und 08 · Siegerehrung, Wäsche, Siegerstatus (02.01.2027)

- Bestanden: `FernHolo.CeremonyCheck`, `FernHolo.ArenaCheck`, `FernHolo.VictoryCheck`.
- Rost ist von der Regen-Tönung der Reisenden ausgenommen, sonst erschien er blaugrau.
- Offen: 60 fps auf dem Steam Deck, Ton, Controller und Laden eines alten Speicherstands von Hand.

## KI-Plan 06 · Arena-Inszenierung, Code (02.01.2027)

- Neu: `World/Fernlicht.ArenaShow.cs` (Jubel, Snack-Wagen, Kameradrohnen, Moderator, Konfetti, Feuerwerk, Ton) und `World/Fernlicht.ShowScreen.cs` (Riesenbildschirm mit dem echten Rennen). Zwölf neue Klänge aus `Tools/generate_sounds.py`. Regler auf der Seite `Arena Show`.
- Der Bildschirm steht zweimal: hinter der Tribüne am Ende der Zielgeraden und im Innenfeld, beide zeigen dasselbe Bild.
- Bestanden: `FernHolo.ShowCheck`, `FernHolo.ArenaCheck`.
- Offen: Die Modelle (`ArenaShow.bytes`) fehlen noch, bis dahin sind Snack-Wagen, Fanartikel, Kanzel und Bildschirmrahmen unsichtbar. Tonabnahme am Gerät und 60 fps auf dem Steam Deck von Hand prüfen.

## KI-Plan 05 · Riesenarena, Logik (02.01.2027)

- Neu: Streckenplan `Resources/ArenaTrack.txt` aus `Tools/arena_track.py`, gelesen von `World/Fernlicht.ArenaPlan.cs`. Runde 1206 m im Uhrzeigersinn, acht Kurven über 40°, engster Radius 33 m, längste Gerade 250 m. Das alte Rund (`BuildOval`, `raceBowl`) ist entfernt.
- Der Eingang führt geradeaus über die Barriere auf die Zielgerade und in die Startbox. Besucher stehen in Originalgröße auf 2166 Plätzen.
- Heimwärts nimmt jeder Wagen den vordersten freien Startplatz. Vorher versperrten schon geparkte Wagen den Weg.
- Behoben: `CarNoise` griff selten neben die Fahrzeugliste (`IndexOutOfRangeException`), weil `Scatter` durch Rundung knapp unter 0 liegen kann.
- Bestanden: `FernHolo.ArenaCheck`, `FernHolo.RaceCheck`, `FernHolo.RaceStress`, `FernHolo.CitySight`. `FernHolo.Hub` meldet dieselben neun Fehler wie vorher.
- Offen: Die Arenamodelle (`ArenaWorld.bytes`) fehlen noch, bis dahin sind Strecke, Tribünen und Eingang unsichtbar. 60 fps auf dem Steam Deck und die Fahrt am Controller von Hand prüfen.

## KI-Plan 03 · Renntempo und Rennphysik (01.01.2027)

- Neu: `World/Fernlicht.RaceTrack.cs` (Strecke aus Stützpunkten, daraus Krümmung und Ideallinie) und `World/Fernlicht.RacePhysics.cs` (Fahrer, Reifen, Windschatten, Überholen, Stöße, Fehler, Gummiband, Federung). Regler auf der Seite `Race`.
- Das Feld fährt nach der Entscheidung zu Ende und danach sichtbar zurück auf die Startplätze, statt zu springen.
- Im Rennen regelt der Motor des Motorrads am Höchsttempo ab. Vorher verbrauchte Vollgas die Haftung, die in der Kurve fehlte.
- Bestanden: `FernHolo.RaceCheck` (sechs Rennen in der Arena, dazu eine 1269 m lange Probestrecke) und `FernHolo.ArenaCheck`.
- `FernHolo.Hub` meldet neun Fehler (Flughafentor, freie Wege). Ohne diese Änderung sind es dieselben neun.
- Offen: Rennen am Controller und 60 fps auf dem Steam Deck von Hand prüfen.

## KI-Plan 04 · Bike-Sprung und tiefe Barriere (01.01.2027)

- Das hochfahrende Arenator ist durch die feste Barriere `raceHurdle` ersetzt (`Blender/build_hurdle.py`).
- Bestanden: `FernHolo.ArenaCheck` (Abprall, kein Hängenbleiben, sauberer Sprung mit 5 und 11 m/s Anlauf), `FernHolo.RaceCheck`.
- Sprungtaste bleibt die vorhandene (`Jump button: 0 = A, 1 = RB`), ohne zweite Aktion auf dem Motorrad.
- Offen: Gefühl und Ton am Controller von Hand prüfen. Der Polizeiwagen steht neben der Einfahrt nahe an der Barriere.

## KI-Plan 02 · Sichtweiten in Car City (01.01.2027)

- Ursache des Aufploppens: Mehr als 40 m vor der Stadt zeichnete das Spiel nur die Häuser; die ganze Stadt erschien erst ab 190 m.
- Neu: eine Sichtweite je Gruppe mit gerasterter Einblendung (`_SightVanish` in `Island.shader`), Seite `City Sight`.
- Bestanden: `FernHolo.CitySight` (Regler wirken, Anfahrt aus 250 m wächst stetig), `FernHolo.Stage`, `FernHolo.Plan47`.
- Offen: Rundfahrt bei Höchsttempo und 60 fps auf dem Steam Deck von Hand prüfen.

## KI-Plan 01 · Wetter-Schalter, Looping und Stadt-Bikes (01.01.2027)

- Neu: Schalter `Scrapyard look (on/off)`. Der bestehende Regler `localRain` heißt jetzt `City rain (on/off)`. Beide unabhängig.
- Looping und Stunt-Fahrer entfernt (Code, Kollision, Rauch, Regler, `Stunts.bytes`, `build_stunts.py`).
- Bestanden: `FernHolo.Plan47` (alle vier Schalterkombinationen vor und nach dem Tor) und `FernHolo.Stage` (Stadt ohne Looping und fremde Bikes).
- `FernHolo.Stage` scheiterte schon vorher an neun Stadtprüfungen, weil der Test das Tor nicht als durchbrochen setzte. Testaufbau berichtigt.
- Offen: Laden eines alten Speicherstands, Controller-Bedienung und Bild auf dem Steam Deck von Hand.

## 05 · Windows-Abnahme am 01.01.2027

**Bestanden im normal gestarteten Windows-Testplayer.** Unity 6000.3.10f1, Windows 11, Direct3D 12, RTX 5080, Desktop 3840 × 2160. Der separate Build mit `FernBuild.Shot` und eigenem Profil lief auf einem separaten Windows-Desktop. Der Test ruft die Menüfunktionen `SwitchFullscreen` und `TakeResolution` direkt auf. Das ausgelieferte Spiel und dessen Einstellungen blieben unverändert. Kein Eingabetest der Menüknöpfe.

Die Simulation stand für den Bildvergleich in Welt 42 still. Die Aufnahmen stammen aus dem Windows-Bildpuffer am Bildende. Fenster und rahmenloses Vollbild durchliefen bei Tag und bei Nacht jeweils 1280 × 800 → 1280 × 720 → 1024 × 768 → 1280 × 800. Innerhalb des ersten Prozesses ergaben sich bei gleicher Auflösung und Tageszeit keine messbaren Farbunterschiede. Alle 25 Aufnahmen erreichten den Zielmodus und die Zielgröße. Die 64 Stichproben der 2048er Schattenkarte ergaben jedes Mal 1 % hohe und 6 % leere Stellen.

| Neustart | Tatsächlicher Modus | Tatsächliche Größe | Abweichende Pixel am Tag | Abweichende Pixel bei Nacht |
|---|---|---|---|---|
| 1 | Windowed | 1280 × 800 | 172 | 143 |
| 2 | FullScreenWindow | 1280 × 800 | 148 | 120 |

Die Werte zählen Pixel mit einer Summe der absoluten RGB-Differenzen über 24 gegenüber dem ersten Bild derselben Tageszeit und Auflösung. Der Anteil beträgt höchstens 0,017 %. Kein sichtbarer Helligkeitssprung oder Schattenverlust. Bilder, drei Prozessprotokolle und `stats.csv` liegen lokal unter `Unity/Logs/wincheck-visible/`.

**Abweichende Startbedingungen.** Bei einem Vorversuch mit zwei Modusanforderungen im selben Bild blieb die alte Größe erhalten. Im normalen Ablauf erfolgen Umschalten und Übernehmen getrennt. Bei explizit verstecktem Fenster (SW_HIDE) meldete Unity ungültiges Auslesen des Bildpuffers im Fenster und beim Vollbildneustart 3840 × 2160. Diese Vorversuche sind in den 25 Bildern nicht enthalten.

## 01.01.2027 · Zellflug, Butter und Auflösung

Die Nummern 24, 34 und 05 beziehen sich auf `mds/KI-PLAN.md` in Git-Stand `a985865`. Die späteren Pakete verwenden die Nummern anders.

- **24** · `FernHolo.Plan47` bestanden. Die Kamera behält Abstand, Höhe und Sichtfeld bei. Ab dem Aufprall bleibt sie am selben Ort, auch bei der Bergung, beim Aufstehen und nach acht Sekunden ohne Eingabe. Das Vergleichspaar bei 1280 × 800 zeigt 5.901 Pixel über der Farbdifferenzschwelle (0,58 %). Die Figuren wechseln in die Spielhaltung. Regen, Beleuchtung und geparkte Fahrzeuge bleiben im Bild. Der Reifenplanet ist in `47-chapter-14.png` sichtbar. Die beiden RGB-Atlanten des Intros liefern nur die Basisstufe. Unity berechnet die Mipmaps nach dem Hochladen dieser Stufe.
- **34** · `FernHolo.Butter` bestanden. Ein Streich in 1,55 s, Ton beim Ansetzen, Klinge und Hand mit gemeinsamem Griffpunkt. Blender hat `ErrandModels.bytes` neu exportiert. 93 Bilder bei 1280 × 800 mit simulierten 60 Schritten pro Sekunde, einzelne Phasen visuell geprüft. Die Animation startet beim Wechsel auf 120 FPS.
- **05** · `FernHolo.Resolution` bestanden. Bei Verlust der Schattenkarte zeichnet auch der Sparmodus sofort neu. Vier Vergleiche bei Tag und Nacht mit beiden Grafikstufen, jeweils über 960 × 600, 1600 × 1000 und 1024 × 640 zurück zu 1280 × 800. Jeweils null Pixel über der Farbdifferenzschwelle. Das sind Renderziele im Editor. Den anschließenden Windows-Lauf beschreibt die Abnahme oben.
- **Ausrüstung** · `FernHolo.PackBanana` fand bei allen vier Positionen genau eine Banane am Gerät. `FernHolo.RopeSeats` bestanden. Die Rolle dreht den Haken beim Aufsteigen zum Fahrer. In der Bremsprobe bleibt Platz zwischen Schnabel und Gerät. `FernHolo.Sting` zeigt den Knoten aus der Nähe ohne verdeckenden Mast. Die Bilder belegen einzelne Posen, keine vollständige Kollisionsfreiheit.
- **Terminal** · `FernTerminal.CheckAlone` bestanden. Der Test ohne Figurenzeichnung beendet die Eingabesperre der Erdgeste explizit. Gespeichert wird wie im Spiel nur beim Sprung auf den Knopf.

Der Windows-Build mit `FernBuild.Windows` war erfolgreich. Die Bilder liegen lokal unter `Unity/Logs/codex-images/`. Alle Unity-Läufe waren stumm. Es gab keinen Test mit einem echten Steam Deck oder Controller und keine Messung der Bildrate auf dem Gerät. CSharpier und .NET SDK fehlen.

## Nachtrag 08–09 · Prüfstand vom 01.01.2027

**Ausgeführt.** Blender hat die beiden Trümmer und beide Antriebsteile exportiert. Die Prüfung der vier Modelle umfasste Koordinaten, Indizes und Dreiecksflächen. Ein externer HLSL-Test mit ersetzten Unity-Hilfsfunktionen prüfte zwölf Kombinationen aus Shaderstufe, Grafikmodus und Plattformmakros. Klammerstruktur, Menüschlüssel und Shaderzuordnungen wurden statisch geprüft.

**Unity-Abnahme vom 01.01.2027.** Import und Kompilierung erfolgreich. `FernHolo.Plan89`, `FernHolo.Planet`, `FernHolo.Routine`, `FernHolo.Plan47`, `FernHolo.CityLife` und `FernHolo.AdvancedGraphics` bestanden. Im Stadttest aktualisiert die Wetterüberblendung jetzt auch die Musiklautstärke. Die gemessenen Pegel für Sprecher und Stadtmusik lagen bei 0,0145 und 0,0183. Der Ball auf dem Spielfeld normalisiert seine Drehung, die Quaternion-Warnungen blieben im Wiederholungslauf aus. Die folgenden manuellen Bild-, Ton- und Geräteprüfungen bleiben offen.

| Prüfung | Durchführung | Erwartetes Ergebnis |
|---|---|---|
| `FernHolo.AdvancedGraphics` | Im Windows-Editor einzeln starten. Danach die Unterseite mit Maus und Controller bedienen. | Sieben einzeln gespeicherte Werte, korrekte Standards und erreichbare Rückkehr zur Hauptseite. |
| Grafik im Spiel | Denselben Blick am Ufer, unter Bäumen und im Gegenlicht vergleichen. Bei einer Drehung reduzierte Bewegung einschalten. | Schattenkante, Nahschatten und Durchlicht getrennt erkennbar. Keine Bewegungsunschärfe bei reduzierter Bewegung. |
| `FernHolo.Plan47` | Bildproben `89-guard`, `89-intercept`, `89-brace` und `89-parts` ansehen. Mit und ohne Mutterschiff wiederholen. | Der Schuss trifft den Rücken. Die Arme schließen sich um die Kabine. Beide Speicherobjekte erreichen ihre Spiellage. |
| Landung | Armzeit 0,4 s und Kopfzeit 2,1 s wählen, dann tauschen. Trümmerdauer auf 0,3 s setzen. | Beide Teile bleiben sichtbar. Kein Positionssprung beim Aufwachen. Der Knopf lässt sich danach benutzen. |
| `FernHolo.Plan89` | Stadt, Waschstraße und Aufzug durchspielen. Vor dem Aufzug warten, pausieren, hochfahren und zurückkehren. | Musik läuft ohne Neustart. Erst oben beginnen die Dialoge. Die Prüfung vergleicht Mischwerte. Den Ton separat hören. |
| Spiegelvergleich | Mit schmutzigem Bike einfahren, vor dem Vergleich Gas loslassen und erneut Gas geben. | Vorherfoto, Handspiegel und Collage funktionieren weiter. |
| Leistung | Bei 1280 × 800 dieselbe Fahrt mit und ohne Spiegel, Nebellicht und AO messen. | Bildzeiten und Gerät festhalten. Zielwert für 60 Bilder/s ist rund 16,7 ms pro Bild. |
## 01.01.2027 · KI-Plan 06 (neu): Stadt – Leben und POIs

- 12 Wagen mit Typ, Tank, Schmutz und 8 neuen Zielen, 2 Shuttle-Limousinen mit Halt am Hub. Kinderfußball neu gebaut (gab es nicht), Damen- und Kinderfahrzeuge, Schrott-Schleuse, Benzinbrunnen, Tankstelle mit Tankwart. Fremde Motorräder gab es in der Stadt keine.
- Nebenbei behoben: Berührungen der Wagen beim Kreuzen, fehlende berechnete Klänge nach dem Laden.
- Bestanden laut Agentenbericht: `FernHolo.CityPlaces`, `.Football`, `.CityWatch`, `.Hub`, `.HubTraffic`, `.Routine`, `.CarLife`, `.CityLife`, `.Planet`, `.Stage`, `.GateTime`, `.DebugGroups`, `.Motorbike`, `.Gaze`, `FernReload.Run`, `FernUi.Tools`.
- Offen: 60 Bilder/s am Steam Deck nicht belegt (740.000 bis 965.000 Dreiecke vor dem Ausblenden), Klänge nicht gehört, Controller ungeprüft. Die Limousinen fahren weiter eine Runde mit zwei Halten. Der Tankwart betankt auch das saubere Motorrad nicht.

## 01.01.2027 · KI-Plan 06 (neu): Stadt, Leben und POIs

- **Verkehr:** 12 Wagen mit eigenen Zielen, dafür nur noch zwei Limousinen als Shuttle mit Halt am Hub. 27 Ziele. Typ, Tank und Schmutz bestimmen das nächste, die letzten drei sind gesperrt. Längste Fahrt auf der Allee ohne Halt in fünf Minuten: 305 m (eine Runde hat 312 m).
- **Berührungen behoben:** Wer quert, lässt die Längsstraße vor, und Limousinen halten für Querende. In zehn Minuten berührt sich kein Wagen mehr, auch nicht in der Kehre vor dem Hof.
- **Luxusmotorräder:** gab es in der Stadt nicht, auch nicht im Git-Verlauf. Geprüft an acht Orten: kein fremdes Motorrad gezeichnet.
- **Kinderfußball:** gab es vorher nicht, neu gebaut. Fünf Minuten: 5 Tore (kleinstes Feld 8), Ball bleibt im Feld, kein Kind steht über 3 s.
- **Neu:** Espressobar, Hut-Boutique, Fotostand, Aussicht, Karussell, Damen und Kinder, Tankstelle mit Tankwart, Schleuse mit lebenden Wracks (42 Container in fünf Minuten, engster Abstand 2,7 m bei 2,5 m Länge), Benzinbrunnen.
- **Klänge nach dem Laden:** Sirene, Kamera und andere berechnete Klänge entstanden nur beim Start einer neuen Figur, nach dem Laden eines Spielstands fehlten sie. Jetzt beim Programmstart.
- **Leistung:** 740 000 bis 965 000 Dreiecke vor dem Ausblenden, in der Größenordnung von vorher. CPU-Zeit im Editor höchstens 2,3 ms Zeichnen, 0,5 ms Simulation. Grafikkarte und Steam Deck nicht gemessen.
- **Bestanden:** `FernHolo.CityPlaces`, `.Football`, `.CityWatch`, `.Hub`, `.HubTraffic`, `.Routine`, `.CarLife`, `.CityLife`, `.Planet`, `.Stage`, `.GateTime`, `.DebugGroups`, `.Motorbike`, `.Gaze`, `FernReload.Run`, `FernUi.Tools`. Angepasst: Nische Ost endet an der Schleuse, zwei statt sechs Paradewagen, Brunnenmodell, Angeber braucht freie Bahn.
- **Grenzen:** Klänge nicht gehört, nicht mit Controller oder am Steam Deck geprüft, `Game-Build/` nicht erneuert. Der Tankwart tankt das Motorrad nie, auch sauber nicht. Die Limousinen fahren weiter ihre Runde, nur mit zwei Halten.

## 01.01.2027 · KI-Plan 05 (neu): Straßennetz, Hub und Flughafen

- **Stadt:** 12 m breiter je Seite, Hub bei c 96 mit Parkbuchten, Schilderbrücke und Wegweisern, Straßen zu Aufzug, Flughafen und Arena. Etliche Orte sind umgezogen, siehe [[STADTPLAN]]. Der Palast steht 45 m weiter hinten, davor ein noch geschlossener Hof (Plan 09). Die Arenastraße endet an einer Absperrung (Plan 08).
- **Verkehr:** sieben neue Ziele, abgebogen wird nur nach rechts, die Parade hat Vorfahrt. Behoben: Wagen auf der Gegenspur galten als Hindernis.
- **Aufzugschild:** steckte in den Palaststufen. Jetzt Leuchtschild am Kragarm mit einstellbarem Text.
- **Flughafen:** rundum Zaun, Schranke öffnet für Motorrad und Wagen. Beim Bauen gefunden: Dünne Wände ziehen das Motorrad beim Aufsetzen nach einem Sprung hindurch. Zaun und Hecke sind deshalb 1,2 m stark gerechnet.
- **Zwei Bahnen:** Die beiden Flugzeuge überschneiden sich nicht mehr.
- **Leistung:** Häuser in vier Teilen, Augen und Lider ab 90 m weggelassen. CPU-Zeit je Bild im Editor 1,2 bis 1,6 ms Zeichnen, 0,4 ms Simulation. Bis rund 1 Mio. Dreiecke vor dem Ausblenden, Grafikkarte und Steam Deck nicht gemessen.
- **Bestanden:** `FernHolo.Hub`, `.HubTraffic`, `.Routine`, `.CarLife`, `.CityLife`, `.Planet`, `.Stage`, `.GateTime`, `.DebugGroups`, `.Motorbike`, `.BikeCam`, `.Drive`, `.Gaze`, `FernReload.Run`. Alte Koordinaten in vier Prüfungen angepasst. Bilder gesichtet. Flimmern der Fahrbahnen aus vier Blickpunkten per Bildvergleich geprüft.
- **Offen:** In der Kehre vor dem Hof kreuzt die Parade die Spur der anderen Wagen (schon vorher so), dort berühren sich in zehn Minuten ein bis drei Wagen. Nicht mit echtem Controller geprüft, Klang nicht angehört, `Game-Build/` nicht erneuert.

## 01.01.2027 · KI-Plan 04 (neu): Fahren – Kamera, Boden und Körper

- **Kamera:** Stick und Maus wirken beim Fahren jetzt wie zu Fuß (bisher folgte die Kamera allein; „Look around with stick and mouse“ steht neu auf 1). Beim Umsehen war hoch/runter vertauscht. Neuer Schalter „Invert Drive Camera“ (`fernlicht.invertDrive`).
- **Wackeln** nach Tempo und Schäden, aus bei reduzierter Bewegung.
- **Reifen:** Einfedern und Nicken ziehen die Räder nicht mehr unter den Boden.
- **Fahrzeuge:** Gefühle kippen den Rumpf nicht mehr (Regler, Vorgabe 0°), die Rampenneigung gleitet.
- **Rückwärts:** Blick über die Schulter, Beine weiter außen, Hüfte 4 cm höher. Durchdringungsfreiheit nur im Bild geprüft, nicht geometrisch, ohne Gepäckvarianten.
- `FernHolo.Drive`, `.Motorbike`, `.BikeCam` (Prüfung 30 auf ausgeschaltetes Umsehen umgestellt), `.Routine`, `.CityLife`, `.Gaze`, `.Menu` bestanden.

## 01.01.2027 · KI-Plan 03 (neu): Blicke und Mimik beim Fahren

- Stick, Maus und Spiegel lenken Char, Inuit und Motorrad gemeinsam, der Blick kehrt von selbst zurück.
- Ursache des stehenden Blicks: Der Inuit hatte beim Fahren dauerhaft 50° Versatz „am Rucksack vorbei“. Jetzt höchstens 3 s, dann nach vorne.
- Das Motorrad zeigt drei Lidstellungen (schmutzig, angefahren, sauber) und hebt sauber die Lenkpartie. Schmutzig und angefahren unterscheiden sich im Bild nur wenig.
- `FernHolo.Gaze`: Stick beide Seiten und Rückkehr, sechs Spiegel in beiden Richtungen, 200 zufällige Fahrabschnitte ohne stehenden Blick (keine 10 Minuten am Stück). Nicht mit echtem Controller geprüft.

## 01.01.2027 · KI-Plan 02 (neu): Schranke, Spiegel, Fotos und Banner

- **Schranke:** Im Editor (`FernHolo.GateTime`, CPU-Zeit je Simulationsschritt) einmal 24,5 ms beim ersten Bruch gemessen, in Wiederholungen vorher wie nachher höchstens 11 ms (erstes Bild), zweite Durchfahrt 5 ms, dritte 2 ms. Der Ruckler war so nicht verlässlich nachzustellen. Vorsorglich gehen Modelle jetzt beim Start an die Grafikkarte und Klänge in den Speicher. Im Windows-Player nicht gemessen.
- **Spiegel:** Zeichneten schon jedes Bild, zeigten aber nur davor stehende Wagen. Jetzt auch vorbeifahrende, mit vier Reglern. Das eigene Motorrad spiegelt sich nicht.
- **Fotos und Banner:** Die Rahmen der Fotostände hatten keine Bildfläche. Jetzt drei wechselnde Fotos. Flimmergefährdete Schichten (Zeppelin, Banner, Tafeln, Autokino) entschärft.
- `FernHolo.CityLife`, `.Routine`, `.Planet` bestanden, `FernHolo.Pictures` gesichtet. FernPerf nicht ausgeführt (misst die Biome, nicht die Stadt).

## 01.01.2027 · KI-Plan 01 (neu): Opfer des Roboters und Biomplanet

Nach dem entscheidenden Treffer: Gruß an die Figur im Bauch, Armüberladung, Kanonenstrahl auf das Mutterschiff, Ausfall. Der Roboter bleibt mit verbranntem, qualmendem Arm und durchgestrichenen Augen bis zur Bruchlandung bewusstlos. Der Biomplanet ist im ganzen Weltraum im Bild. Der Vorspann dauert mit Vorgaben 67,9 s.

`FernGear.CheckCapsuleAlone`: 435 Prüfungen, 0 Fehler (Grenzen für Dauer und Bildausschnitt an die neue Szene angepasst). Bildfolge aus `FernGear.ShowIntroAlone` gesichtet. Nicht gehört, nicht mit Controller oder am Steam Deck geprüft. Beim Kameraschwenk zum Strahl (51 s) und zurück (54 s) ist der Roboter kurz nur am Bildrand.

## 01.01.2027 · Where Is Home – Figureneditor, Kamera und Erde

Die Werkzeugarme greifen von vorne um die geöffnete Tür. Eimer stehen vor dem Rumpf, die Pinsel begrenzen den Winkel am Würfel. Die Figur schlägt ohne Sprung oder Drehung zu. Der seitliche Knopfsockel am Hals entfällt. ESC übernimmt beim Öffnen die horizontale Kamerarichtung. Erde und Wolkenschale sind feiner modelliert. Der sichtbare Titel kommt aus `look.title`, die interne Speicherkennung bleibt `Fernlicht`.

In einer instrumentierten Kopie des Windows-Players 6000.3.10f1 bei 1280 × 800 geprüft: 1.512 Bilder (zwei Figurtypen, jeweils 108 Schritte für ein bis drei Pinsel, Schnitt, Rasur, Schuhe und Schlag). Keine Treffer der geprüften Werkzeug- und Armvertices gegen Würfel und Rumpfprofil außerhalb des Schultergelenks bei Standardwerten. Die Faust erreichte den Würfel auch bei gedrehter Plattform. Fünf Kamerawinkel beim Öffnen des Menüs bestanden. Beide Erdschichten im Player geladen. Kein vollständiger Dreiecks-Kollisionstest. Unity-Editorprüfungen nicht ausgeführt: Zielversion fehlt, lokale 6000.0.37f1 ohne Licensing Client. Windows-Fenstertitel im Batchmodus nicht sichtbar.

**Statische Prüfung vom 28.12.2026** · 503 zusätzliche Einstellwerte sind eindeutig registriert, mit Verwendung im Quellcode, passender Menüseite und Vorgabe im Wertebereich. Die damals 37 (inzwischen 81) Modelle in `VoyageModels.bytes` haben gültige Indizes und endliche Koordinaten. Alle neu referenzierten Modell- und Klangnamen wurden gefunden. Eine separate stumme Blender-Vorschau umfasste 20 Einzelmodelle. Die Asset-GUIDs wurden auf Duplikate geprüft.

Eine unabhängige Rechenprobe mit Standardwerten erfasste 62.504 Punkte des Zugangs, der Rutschenmittellinie und der Stationsfläche in vier Drehungen, mit beiden Kurvenrichtungen und 13 seitlichen Plateauversätzen. Alle Punkte blieben im Wüstenbereich innerhalb der Insel und auf oder über dem berechneten Gelände. Die Probe erfasst keine prozeduralen Hindernisse. Die Schadensrechnung für S1 ergab 26,5 und 40,9 HP.

## Prüfstand: Car Planet, Stadtroutine (31.12.2026)

`FernHolo.Routine` (neu, `FernRoutine.cs`), `FernHolo.Planet`, `FernHolo.CarLife` und `FernHolo.CityLife` bestanden. Klänge nicht gehört, nicht am Steam Deck geprüft.

- Wagen fahren nach jedem Halt eine Strecke weiter und wählen ein anderes Ziel (15 Minuten: 94 Halte, nie zweimal dasselbe hintereinander). Vor dem Einfädeln warten sie.
- Sechs Spiegel, vier VIP-Plätze mit goldener Aufsichtsdrohne, Lachen und Staunen über das Motorrad, Senderwechsel an Wagen mit Radio.
- Kein Dschungel-Zwitschern mehr auf dem Autoplaneten (er lief intern mit dem Dschungelbiom).
- Waschstraße näher an der Schranke, Spiegelszene von links. Aufzug: neues Schild, kein Seil, der Türsteher rollt seitlich weg.
- Behoben: Wagen in der unteren Kehre bremsten hart vor Paradewagen auf der Außenbahn.

## Prüfstand: Vorspann vom Weltraumbahnhof bis zur Bruchlandung (31.12.2026)

Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, einzeln nacheinander. Bilder angesehen.

| Prüfung | Ergebnis |
|---|---|
| `FernGear.CheckCapsuleAlone` (neu: Vorspann) | 433 Prüfungen erfolgreich, 0 Fehler. 61,1 s vom Hebel bis zum Aufprall; heiles Flugzeug bis zum letzten Treffer, danach das Wrack; 3539 Bilder je Durchlauf (normal und reduzierte Bewegung) ohne Sprung von Flugzeug, Roboter und Kamera über der Grenze |
| `FernReload.Run` | alles in Ordnung |
| `FernHolo.DebugGroups` | BESTANDEN, 146 Seiten, 2933 Regler, keiner ohne Seite |
| `FernBuild.Windows` | Exit 0, „Build Finished, Result: Success“, `Game-Build/` vom 31.12.2026, 04:26 Uhr; das gebaute Spiel wurde nicht gestartet |
| `FernGear.ShowCapsuleAlone`, `.ShowIntroAlone` | Bilder angesehen: Start, Salto, Überschall, Kampf, Trefferwechsel, Anflug; dazu ein Durchlauf mit reduzierter Bewegung ohne Blitzlicht. Erstes Absturzbild bei gleichen Zeitpunkten wie vorher (5 von rund 114.000 Stichpunkten minimal anders) |
| `FernGear.PerfIntroAlone`, 1280 × 800, Entwicklungsrechner, vor Wolkenbank und `planeWhole` | Figureneditor 1,7 ms, Flug und Kampf 1,1 bis 1,5 ms, Anflug 5,7 ms, bisherige Bruchlandung 6,7 ms je Bild |

- **Behoben:** Der letzte Treffer schüttelte Flugzeug und Kamera um mehr als 1 m von Bild zu Bild.
- **Behoben:** Das Flugzeug startete als Wrack. Bis zum letzten Treffer fliegt jetzt `planeWhole`, auch auf der Unterarm-Anzeige. Der Wechsel zu `plane` liegt im Feuerball (`PlaneBreaks`), `planeBurn1` erscheint erst dann.
- **Behoben:** Wüstenfelsen und gestreifter Boden bei rund 56 s. Eine Wolkenbank hinter dem Flugzeug verdeckt sie, bis die Baumkronen im Bild sind.

**Offen**

- Steht der Regler „Explosion size“ (`introBlast`) auf 0, fehlt der Feuerball und der Wechsel zum Wrack ist zu sehen.
- Musik und Klänge nur gemessen (kein Übersteuern), nicht angehört.
- Nicht am Steam Deck und nicht mit echtem Controller getestet.

## Prüfstand: KI-Plan 25 bis 29, Leben der Stadt (31.12.2026)

Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, einzeln nacheinander, 1280 × 800. Bilder angesehen.

| Prüfung | Ergebnis |
|---|---|
| `FernHolo.CityLife` (neu: 25 bis 29) | BESTANDEN. 31 Modelle, 15 Klänge; Bremseffekte nur beim starken Bremsen, Spur plan und nach 18 s weg; Flamme nur mit Blitzlicht-Option; außerhalb der Stadt still; Lautstärken ohne Sprung; Sprecher leiser als die Stadtmusik; Routen in niedrigster Höhe mindestens 11 m über den Dächern und 13 m vom Düsenflugzeug |
| `FernHolo.Planet`, `.CarLife`, `.Motorbike`, `.DebugGroups` | BESTANDEN, 2907 Regler, keiner ohne Seite |
| `FernPerf.Run`, Stadt | 2,00 ms mit den alten Modellen, 1,98 bis 2,03 ms mit den neuen, 1,96 ms nach dem Einbau |
| Bildzeit auf der Allee (`FernHolo.CityLife`) | 3,4 ms ohne, 3,6 ms mit Mobiliar, Laternen, Luftverkehr, Radio und Qualm |

- **Behoben:** Paradewagen fuhren ineinander, wenn der vordere hielt. Sie halten jetzt Abstand.
- **Geändert:** Stadtwagen hielten schlagartig an, jetzt bremsen und beschleunigen sie.

**Offen**

- Am Steam Deck und mit echtem Controller nicht geprüft. Die Bildzeiten stammen vom PC.
- Klänge nur gemessen (Pegel, Übergänge), nicht angehört.
- `Game-Build` nicht erneuert, CSharpier nicht gelaufen (nicht installiert).

## Prüfstand: KI-Plan 19 bis 23, Stachel, Greifhaken, Seil, Bläschen, Spielzeit (31.12.2026)

Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, einzeln nacheinander, 1280 × 800. Eingabe über `InputFrame`, 60 Bilder/s mit Zwischenständen. Bilder angesehen.

| Prüfung | Ergebnis |
|---|---|
| `FernHolo.Sting` (neu: 19, 20) | BESTANDEN. E wirkungslos; aufrecht, von vorne und zu weit weg kein Stachel; angeschlichen genau einer, auch nach der Rückkehr der Biene kein zweiter; Speichern, Laden und Stand ohne das neue Feld; Aufheben, beide Reihenfolgen zum Greifhaken, Endphase, Wurf |
| `FernHolo.PackRope` (neu: 21), Kleidung und Schneeanzug, je acht Bewegungen | BESTANDEN. Rolle und Haken zu Jacke, Armen und Beinen mindestens 6,6 cm (Näherung über Körperscheiben). Gegenprobe mit absichtlich verschobenem Seil schlägt an |
| `FernHolo.RopeSeats` (neu: 21), Stuhl im Iglu und Motorrad | Nur Bilder, keine Messung |
| `FernHolo.Nose` (neu: 22), acht Blickrichtungen, im Stand und im Gehen, auch reduzierte Bewegung | BESTANDEN, Ende genau an der Nase, Bläschen an der HP-Kugel unverändert |
| `FernHolo.PlayTime` (neu: 23) | BESTANDEN. 0 bis zum Aufschlag, Pause zählt nicht, Laden, alter Stand, Knopf |
| `FernHolo.DebugGroups` | BESTANDEN, 138 Seiten, 2843 Regler, keiner ohne Seite |
| `FernUi.Tools`, mit `-quit` | BESTANDEN |
| `FernGear.CheckRopesAlone` (neu), `FernGear.CheckSagaAlone`, `FernBlows.CheckAlone` | Ohne Fehler |
| `FernTerminal.CheckAlone` | Bricht in `CheckSaving` ab (`savedAt` leer), bekannt aus dem Prüfstand zu 01 bis 18 |

- **Behoben:** Ein Schlag galt der Biene immer als Lärm. Dadurch floh sie schon beim Klick, auch aus der Hocke. Mit bloßen Fäusten aus der Hocke ist er jetzt leise.
- **Behoben:** Das Ende des Kombinierens zeigte Haken und Seilrolle ineinander. Jetzt zieht sich der Knoten fest, danach steht ein Modell im Bild.
- **Prüfung angepasst:** `FernQuestCheck` erwartete den Troll nach dem Laden auf Höhe 0. Seit den Hügeln der Ritterinsel steht er absichtlich auf dem Gelände.

**Offen**

- Mit echtem Controller am Steam Deck nicht geprüft, nur die Eingaben dahinter.
- Auf dem Motorrad mit Inuit steckt der Haken in seinem Mantel. Im normalen Spiel kommt das nicht vor, der Autoplanet nimmt alle Gegenstände weg („Car planet takes all items“).
- Beim Abnehmen des Rückengeräts im Pausemenü bleibt die Eisbanane am Körper.
- `Game-Build` nicht erneuert, CSharpier nicht gelaufen (nicht installiert).

## Prüfstand: KI-Plan 30 bis 32, Motorrad (31.12.2026)

Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, einzeln nacheinander, 1280 × 800. Die Folgen laufen wie im Spiel: 60 Bilder/s mit Zwischenständen und Eingabe über `InputFrame`.

| Prüfung | Ergebnis |
|---|---|
| `FernHolo.Lean` (neu: 32), vor der Änderung bei 40° | 15 FEHLER: Hüfte 61 cm, Inuit 37 cm neben der Bank, Fuß 67 cm neben der Raste, Hand 47 cm neben dem Griff |
| `FernHolo.Lean`, danach: links, rechts, Wechsel, Bremsen gerade und in der Kurve, Sprung | BESTANDEN, Hüfte, Hände und Füße höchstens 0,2 cm, Flossen am Fahrer höchstens 1,4 cm. Bilder angesehen |
| `FernHolo.Heights` (neu: 31), alle sieben Haltungen, Halt, Schieben, Anfahren | BESTANDEN, Hüfte höchstens 1,2 cm je Bild, Standfuß höchstens 1,4 cm über dem Boden. Bilder angesehen |
| `FernHolo.BikeCam` (neu: 30) | BESTANDEN, Bilder vom Aufsteigen angesehen |
| `FernHolo.DebugGroups` | BESTANDEN, 135 Seiten, 2812 Regler, keiner ohne Seite |
| `FernHolo.Planet`, `Stage`, `Motorbike` | BESTANDEN |

**Ursache bei 32**

- Motorrad und Figuren hatten verschiedene Drehpunkte: Der Sitzpunkt war schon mit dem Motorrad gekippt, danach drehte sich die Figur noch einmal um einen Punkt 0,9 m (Inuit 0,53 m) unter ihrer Hüfte. Bei 40° wanderte sie dadurch rund 60 cm zur Kurveninnenseite. Die Beine rechneten dagegen mit der Hüfte.
- Die Arme zielten mit der Lage des Oberkörpers aus dem vorigen Bild. Bei Tempo griffen sie um den Weg eines Bildes daneben, auch geradeaus.
- `FernHolo.Seats` zu 12 und 18 hatte nur Bilder ohne Messung.

**Behoben:** Eine einzige Matrix (`BikeFrame`) zeichnet das Motorrad und trägt Bank, Rasten und Griffe. Beide Figuren drehen sich um ihre Hüfte. Bei 31 zog der Halt die Hüfte 17 cm und das Schieben 27 cm in die Bank; jetzt kippt das Motorrad zum Standfuß und die Figur steht auf den Zehen.

**Offen**

- Beim Bremsen berührt die Schnabelspitze des Inuit den Rucksack knapp.
- Beim Schieben sitzt die Hüfte 5 cm tiefer als beim Fahren, die Beine sind kürzer als die Bank hoch.
- Einen Knopf zum Absteigen gibt es im Spiel nicht. Der Übergang zurück zur freien Kamera ist nur mit dem Zustand `Done` geprüft.
- `Game-Build` nicht erneuert, Steam Deck mit Controller und CSharpier nicht gelaufen.

## Prüfstand: KI-Plan 33, Debug-Menü (31.12.2026)

Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, einzeln nacheinander, 1280 × 800.

| Prüfung | Ergebnis |
|---|---|
| Regler vor und nach dem Umbau verglichen (2775 Regler) | Schlüssel, Preset-Schlüssel, Namen, Bereiche und Vorgaben gleich |
| Registry von Spiel und Editor vor und nach den Läufen | byteweise gleich |
| `FernUi.Tools` (neu: Maus, Suche, alle 16 Überpunkte mit Controller-Auswahl) | BESTANDEN, Bilder angesehen |
| `FernHolo.DebugGroups` (prüft jetzt auch jeden Regler) | BESTANDEN, 133 Seiten, kein Regler ohne Seite |
| `FernUi.Run`, nur Bild `options_1` (Erreichbarkeit aller Menü- und Debug-Seiten) | ohne Fehler, 131 s |
| `FernHolo.Menu`, `FernGear.CheckLandAlone` (Optionsmenü, Auflösungsliste) | BESTANDEN |

- **Behoben:** 11 Regler waren im Menü P unsichtbar, weil ihre Seite fehlte: zehn auf „Robot Screen“ und „Delay until camera is free“ (jetzt auf **Camera**).
- `FernUi` suchte den nicht mehr vorhandenen Text „Start expedition“, jetzt den Schlüssel `butter.smooth`.

**Offen:** Bedienung am Steam Deck mit echtem Controller. `Game-Build` nicht erneuert. CSharpier ist nicht installiert.

## Prüfstand: KI-Plan 01 bis 18 (31.12.2026)

Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernHolo.Errands` (neu: 02, 03, 07, 10, 11, 15, 16, 01) | BESTANDEN |
| `FernHolo.Seats` (neu: 12, 18), `CarLife` (neu: 13, 14, 17), `Pot` (neu: 06), `Knob` (04), `Butter` (05) | BESTANDEN, Bilder angesehen |
| `FernHolo.Menu`, `DebugGroups`, `Planet`, `Stage`, `Motorbike`, `Yard`, `Wake`, `FernGear.CheckCourtAlone` | BESTANDEN |
| `FernPerf.Run` (PC, Editor) | gelaufen, Biom 0 und 1 bei 7 bis 9 ms je Bild; die Stadt wurde dabei nicht gemessen |
| `FernCheck.Run` | bricht in `FernTerminal.CheckSaving` ab (`savedAt` leer). Am Commit davor identisch |

**Offen**

- 05 Auflösungswechsel: nicht geändert. Im fensterlosen Lauf nicht nachstellbar; Vergleichsbilder im Fenster fehlen.
- 08 Lavabahn und 09 Froschsprung/Gitarrenhieb: eingebaut, keine eigene Prüfung und keine Bilder.
- 13: 60 Bilder/s in der Stadt mit Fahrzeugalltag nicht gemessen.
- Klang aller neuen Geräusche und der Stadtmusik, Controller und Steam Deck am Gerät.
- CSharpier ist nicht installiert, die Dateien sind nicht formatiert.

## Prüfstand: Car Planet (KI-Plan 01 bis 16)

30.12.2026, Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernHolo.Planet` (neu: 02, 07, 08, 09, 12, 14, 16) | BESTANDEN, Bilder angesehen |
| `FernHolo.Stage`, `Motorbike`, `Yard`, `Wake`, `Thumb`, `Siege`, `Shield`, `Range`, `Eyes` | BESTANDEN |
| `FernPerf.Run` (Editor, nicht das Steam Deck) | Schrottplatz 5,3 ms, Highway 4,9 ms, Stadt 2,2 ms je Bild |
| `FernBuild.Windows` | Build erfolgreich, `Game-Build` erneuert, nicht gestartet |

**Offen**

- Gerätetest auf dem Steam Deck mit Controller, Klang aller neuen Geräusche und des Motortons.
- Nicht automatisch geprüft: 06 Motorton, 11 ESC-Menü, 13 Highway-Sicht beim Zurückblicken, 15 Kamera auf dem Motorrad, 03 Durchdringung bei voller Schräglage.
- Polizei- und neue Fahrzeuge haben keine Fernmodelle (je 6700 bis 9500 Dreiecke).
- CSharpier nicht gelaufen, das Werkzeug ist nicht installiert.
- Blender liegt auf diesem Rechner unter `C:\Program Files (x86)\Steam\steamapps\common\Blender`, Unity unter `C:\Program Files\Unity\Hub\Editor`; `CLAUDE.md` und `ENTWICKLER.md` nennen andere Pfade.

## Prüfstand: Schrottplatz und Stadt (KI-Plan vom 30.12.2026)

30.12.2026, Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernHolo.Stage` (neu, `Editor/FernStage.cs`) | bestanden: Blicksperre, Erde in fünf Welten zu mindestens 92 % frei, keine Stadt vom Platz aus, kein Wagen springt, Durchdrehen, Schieben, freie Fahrt ohne Zaundurchbruch, Stationen gezeichnet. Bilder gesichtet |
| `FernHolo.Motorbike`, `FernHolo.Yard` | bestanden |
| `FernPerf.Run` (PC, 1280 × 800) | Schrottplatz 5,0 ms, Highway 4,7 ms, Stadt 2,7 ms je Bild |

- **Geändert an Prüfungen:** `Motorbike` stellt das Motorrad selbst an den Anlauf, seit man frei fährt, und endet in der Stadt statt wieder auf dem Platz.
- **Behoben beim Prüfen:** Der Regen war unsichtbar, weil Unity ihn weit vom Ursprung ausblendete. Das Motorrad blieb beim Entlangschleifen an Hindernissen kleben.
- **Offen:** Steam Deck (60 fps, Controller, Trigger), Klang von Regen, Stadtmusik, Hupen und Quietschen, Übergang beim Sprung in Bewegung. CSharpier fehlt, die Dateien sind nicht formatiert. Andere Prüfungen als die genannten liefen nicht.

## Prüfstand: Teleskop-Knopf, Zoomstufen, Würfel, Hebel, Erdblick

30.12.2026, Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernGear.CheckCapsuleAlone` | 221 Prüfungen, 0 Fehler, darin neu: Teleskop-Klick, Zoomstufen, zweistufiger Ausstieg, Faust am Würfel, Figur in der Hebel-Szene frei vom Rumpf |
| `FernGear.CheckGaitAlone` | 169 Prüfungen, 0 Fehler; die Prüfungen des Roboterschlags sind durch Faustprüfungen ersetzt |
| `FernGear.CheckLookAlone` | 103 Prüfungen, neu: keine Bewegung während des Blicks zur Erde |
| `FernGear.CheckFeedbackAlone`, `FernHolo.DebugGroups` | bestanden |
| `FernUi.Character`, `ShowCapsuleAlone` | Bilder erzeugt und gesichtet |

- **Behoben:** In der Hebel-Szene ging die Figur durch den Rumpfrand und das Brustblech.
- **Offen:** Rechtsklick, Klang und Controller-Trigger sind nicht automatisch prüfbar und am Gerät zu testen. CSharpier fehlt auf diesem Rechner, die Dateien sind nicht formatiert.

## Prüfstand: Zoom-Teleskop, Würfel, Quit am Roboter, Pinsel, Bart

30.12.2026, Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernGear.CheckCapsuleAlone` | 207 Prüfungen, 0 Fehler, darin neu: Zoom holt und entfernt das Teleskop, Würfel, Typwirbel, Quit-Fläche, Pinselstiele frei von Kopf und Hülle |
| `FernGear.CheckGaitAlone` | 172 Prüfungen, 0 Fehler |
| `FernGear.CheckFeedbackAlone`, `FernHolo.DebugGroups` | bestanden |
| `FernGear.CheckLookAlone` | 101 Prüfungen bestanden; erwartet bei der Schuhfarbe jetzt den Schwenk in der Nahaufnahme |
| `FernUi.Character`, `ShowCapsuleAlone`, `ShowPaintAlone`, `ShowBeardAlone` | Bilder erzeugt und gesichtet |

- **Behoben:** Der Umweg des Arms beim Sprühen und Lackieren führte mit falschem Vorzeichen quer vor der Figur auf die andere Seite.
- **Geändert an Prüfungen:** `CheckGaitAlone` misst den Schlag an der Fassung an der Halsbuchse. Die Prüfung, ob die Hand im Kopf steckt, entfiel, dort ist seit dem Terminalkopf keiner mehr. Das Bildrauschen wird bei eingefahrenem Kopf geprüft.
- **Offen:** Das Bildrauschen nach dem Schlag ist am ausgefahrenen Terminal nicht zu sehen, und das war schon vor diesem Auftrag so. Der lange Bart berührt im Schneeanzug den Kragen.
- **Nicht geprüft:** Mausrad und LT/RT mit echten Geräten, Steam Deck, CSharpier (kein .NET SDK).

## Prüfstand: Teleskop-Porträt, klemmender Hebel, X-Deckel

30.12.2026, Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernGear.CheckCapsuleAlone` | 193 Prüfungen, 0 Fehler. Neu: Teleskop hin und zurück, Zoom- und Schwenkgrenzen, Arm beim Schlag neben dem Hebel, Hebel-Szene bis zum Start |
| `FernGear.CheckLookAlone` | Bestanden, 101 Prüfungen |
| `FernUi.Character` | Durchgelaufen, Bilder angesehen |
| `FernGear.ShowEditorAlone` | Bilder von Halterung, Teleskop, Nahaufnahme, Deckel, Schlag und Hebel angesehen |

**Behoben nebenbei.** Nach einem Start blieb der Hebel für ein weiteres neues Spiel derselben Sitzung eingerastet; `StartGame` stellt ihn jetzt zurück.

**Offen.** Nicht im laufenden Spiel geprüft: Bewegungsablauf, Blende, Klänge, Mausrad, echter Controller, Steam Deck. `FernUi.Run`, `FernCheck.Run`, `FernPerf.Run` nicht gelaufen. CSharpier nicht möglich (kein .NET SDK).

## Prüfstand: Terminalkopf, Sofortfarbe, Brusthebel

30.12.2026, Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernUi.Character` | Farbwahl per Klick und Stick wirkt sofort, X-Klappe führt zurück, Hebel auch in der Nahaufnahme im Bild, Klick zieht und startet. Bilder angesehen |
| `FernGear.CheckCapsuleAlone` | 172 Prüfungen, 0 Fehler |
| `FernGear.CheckLookAlone` | Bestanden, 101 Prüfungen, darunter V-tistics erst nach dem Blick zur Erde |

**Offen.** Nicht im laufenden Spiel geprüft: Bewegungsablauf und Klänge, Bedienung mit echtem Controller und auf dem Steam Deck. Bilder nur in 1920 × 1200 beurteilt (die 1280er Aufnahme von `FernUi.Character` ist falsch skaliert). `FernCheck.Run`, `FernPerf.Run`, `FernGear.ShowPaintAlone` nicht gelaufen. CSharpier nicht möglich (kein .NET SDK).

## Prüfstand: Farbkreis, Schulterhebel, Saugnapf, Lackierpinsel

30.12.2026, Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernGear.CheckLookAlone` | Bestanden, 98 Prüfungen (Schuhfarben, Mischen, Farbwahl, Speichern, alter Spielstand) |
| `FernGear.CheckPlanAlone` | 80 Prüfungen, 0 Fehler |
| `FernGear.CheckCapsuleAlone` | 172 Prüfungen, 0 Fehler. Erwartete neue Kleidungsstücke auf 51 gesenkt, weil `_g1`/`_g2` entfallen sind |
| `FernGear.CheckFeedbackAlone`, `CheckRidersAlone` | Bestanden |
| `FernGear.CheckRescueAlone` | 145 Prüfungen, 0 Fehler |
| `FernUi.Character` | Schulterhebel liegt im Bild, Klick zieht ihn und startet. Farbkreis als Bild angesehen |
| `FernHolo.Dial`, `.Menu`, `.DebugGroups` | Bestanden. Testklick „Pfeil wischt“ auf die FPS-Grenze verlegt |
| `FernMenu.Run`, `FernFigure.Run`, `FernGear.ShowPaintAlone`, `FernPerf.Run` | Liefen durch, Bilder zu Winterschuhen, Dosen, Pinsel und Hebel angesehen |
| `FernCheck.Run` | Nach 180 s abgebrochen (Zeitlimit), bis dahin ohne Fehlermeldung. Zählt nicht als bestanden |

**Build:** Editor-Build `FernBuild.Windows` erfolgreich, `Game-Build` ist erneuert. Der Build selbst wurde nicht gestartet.

**Offen.** Nicht im laufenden Spiel geprüft: Farbkreis und Hebel mit Controller, neue Klänge (Plopp, Klatschen) beim Hören, Bildrate auf dem Steam Deck. CSharpier nicht möglich (kein .NET SDK).

## Prüfstand: Cloud-Auftrag vom 30.12.2026 (10 Punkte)

Umgebung ohne Unity und ohne .NET SDK. **Nichts davon lief im Spiel.** Geprüft wurde der C#-Quelltext mit einem eigenen Typprüfer (Namen, Signaturen, Umwandlungen, doppelte Namen, fehlende Rückgaben; Bezug: die Unity-DLLs aus `Game-Build`). Er ersetzt keinen Unity-Compiler. Modelle wurden mit dem Python-Paket `bpy` 5.3.1 gebaut.

### 1 · Fehlersuche

Behoben, **im Spiel ungeprüft**:

- **Dunkles Bild ohne Schatten nach dem Auflösungswechsel:** Wahrscheinliche Ursache gefunden, nicht bewiesen. Nach `Graphics.ExecuteCommandBuffer` blieb das Schattenbild das aktive Zeichenziel. Weicht die Auflösung vom Bildschirm ab, zeichnet Unity über ein Zwischenbild und kann es dabei mit der Himmelsfarbe löschen. Rot 0,58 liest der Shader als 30 m hohes Dach, alles liegt im Schatten. `PaintShadows` (`Rendering/Fernlicht.Quality.cs`) stellt das Ziel jetzt zurück. Zur Kontrolle auf der Debug-Seite Menus: `Measure shadows` (nahe 100 % covered = Fehler besteht noch) und `Rebuild shadows`.
- **„Die Hand steckt 13 cm im Kopf“ (`FernGear.CheckGaitAlone`):** Der Schlag zielte auf den Knopf, bevor Sprühen oder Laufen den Kopf weiterdrehten. `PosePunch` läuft jetzt als letzte Schicht. Nachgerechnet mit den Modelldaten bei drei Rumpfhöhen: 0,3 cm (erlaubt 3 cm).
- **Sackgasse:** Ein zu Hause platzierter Respawnkanister trug die Figur bei einem Tod auf der Reise nach Hause, der Drache kam nie wieder. Er hilft jetzt an Ort und Stelle.
- **Laden:** Der platzierte Kanister merkte sich den Standplatz nicht (Figur landete am Weltursprung), ein zweiter, getragener ging verloren. Neue Felder in `SessionData`, alte Stände bleiben gültig.
- **Gorilla-Begleiter gegen Vogel:** Ausnahme in jedem Bild (Vögel fehlen in der Artentabelle).
- **Schneeball** blieb im Ritter-Universum in der Luft stehen und sperrte jeden weiteren Wurf.
- **Tastenbelegung** blieb nach „Resume“ scharf und fing die nächste Spieltaste ab.
- **Eishülle der Zelle** im fertigen Build unsichtbar (`Repainted` ergänzt). **Respawnkanister** auf der Reise unsichtbar.
- Affe kam nach einem Treffer im Baum kopfüber wieder. Inuit behielt auf dem Weg ins Iglu die Zielhaltung. Koalas froren an der Reling fest. Gorillas verschwanden beim Sprung ins UFO.
- Auf dem Motorrad galt das Dschungelklima. Der Tastendruck in der Stadt ging bei hoher Bildrate verloren. Motorrad und Inuit wurden zwischen den Simulationsschritten nicht geglättet (Zittern bei 60 Hz).
- `RestartGame` löschte Rückenteil, Schuhe und Bart nicht. Debug-Knopf `Return bee` wirkte nicht, wenn die Biene besiegt war.

### 2 · Motorrad

Neue Fahrphysik in `Story/Fernlicht.BikePhysics.cs`. Mit denselben Formeln außerhalb von Unity durchgerechnet: Vollgas erreicht die Rampenkante nach 2,4 s mit 14 m/s, nötig sind etwa 10,3 m/s; mit 60 % Gas reicht es knapp. Endtempo 28 m/s nach rund 6 s, Bremsweg aus 25 m/s rund 30 m. **Offen:** Fahrgefühl mit Controller und Tastatur, Motorklang, Kamera, Schanzen im Bild, `FernYard` (Motorradteil), Bildrate.

### 3 · Ritterinsel

`realmLand` neu gebaut (63.478 statt 14.411 Dreiecke), Bilder aus Blender angesehen. Die Hügel hebt das Spiel beim Laden mit derselben Formel an, auf der die Figur läuft (`RealmRelief`, `ShapeRealm`). Burg, Graben, Weg, Landeplatz, Drachen- und Trollplatz bleiben auf Höhe 0. Troll und Schild aus alten Ständen werden auf den neuen Boden gesetzt. **Offen:** Ansicht im Spiel, Verfolgung durch den Troll über die Hügel, Bildrate.

### 4 · Landende Tiere

Sitzplätze kommen aus den Modellpunkten (`Creatures/Fernlicht.LandSeats.cs`): Jeder Papagei wird auf Kopf, Frisur, Kapuze, Schulter oder Rückengerät abgesenkt, bis er aufliegt. Dieselbe Rechnung lief außerhalb von Unity für beide Körperformen, beide Anzüge und mehrere Frisuren, das Ergebnis wurde als Bild angesehen: kein Einsinken. Weitere Ursache behoben: Die Flügel sitzender Papageien hingen 35 cm nach unten durch die Figur, sie liegen jetzt an. **Offen:** Ansicht im Spiel beim Gehen und Ducken, Armhaltung mit Vogel, `FernLand`.

### 5, 8 und 10 · Figureneditor

Starthebel, vier neue Barttypen und Symbole in `HeroModels.bytes` gebaut (194 Modelle, die übrigen unverändert) und in Blender angesehen. Das Menü wurde mit derselben Aufteilung und Lichtrechnung außerhalb von Unity nachgezeichnet: textfrei, alle Zeilen passen, dunkles Haar bleibt erkennbar. Alte Spielstände behalten den Vollbart (`characterBeardStyle` fehlt = 0). **Offen:** Ansicht und Bedienung im Spiel mit Maus und Controller, Zug des Hebels samt Klang, Friseur bei den neuen Bärten, `FernLook`, `FernUi`.

### 6 · Pinguin

Der Inuit ist jetzt ein Pinguin (`Blender/inuit_forms.py`), Kleidung, Größe und Rolle sind gleich geblieben. Neu sind die Modelle `belly2` (Bauch mit Saum, staucht sich im Sitzen) und `beak2` (Unterschnabel, öffnet sich beim Reden, Schreien und Hungern). Der Watschelgang steht in `Fernlicht.PenguinWalk.cs`. Der Export mit `bpy` lief durch, `HeroModels.bytes` enthält keine gleichnamigen Modelle. Gang, Sitzen und alle drei Gesichter wurden außerhalb von Unity als Bild angesehen, mit nachgebauten Formeln. Eigene Typprüfung ohne neue Meldung.

**Ungeprüft in Unity.** Rutschen der Füße, Zelle und Zellflug, Griff an den Bauch, Waffe, Winken, Mitfahrt auf dem Motorrad, Banner im Thronsaal, Bildzeit. `FernCell` und `FernRescue` kennen die beiden neuen Teile, liefen aber nicht.

### 7 · Hahn

`roosterCrow.wav` erzeugt und gemessen (3,3 s, Spitze 0,70, keine Übersteuerung). **Offen:** nach Gehör prüfen, Zeitpunkt im Spiel.

## Prüfstand: Figureneditor und Blick zur Erde (30.12.2026)

- **Behoben:** Nach der Landung auf dem Schrottplatz zoomte die Kamera zur Erde. Die Geste vom Aufwachen blieb bei einem frühen Kapitelsprung vorgemerkt und wurde nach der Landung nachgeholt. Sie verfällt jetzt, sobald die Geschichte weiter ist.
- **Behoben:** Schuhfarben waren im fertigen Spiel fehlerhaft, im Editor nicht. Der Build gibt die Farbdaten der Modelle frei, das Umfärben zur Laufzeit konnte sie nicht lesen. Jetzt hat jede Farbe ein eigenes Modell: Lila, Hellgrün, Neongrün. Köpfe, Frisuren und Bärte der Knopfabbilder hatten denselben Lesefehler und bleiben nun lesbar.
- Sichtprüfung im fertigen Programm mit `FernBuild.Shot`: ganzes Editorfenster, drei Schuhfarben in beiden Anzügen und alle Abbilder in Ordnung, keine Lesefehler im Protokoll.
- `FernGear.CheckLookAlone` (neu) bestanden, 201 Prüfungen (auch Bartfarbe mit Friseurbewegung): Blick zur Erde nur nach dem Absturz, keine Antenne im Editor, Schuhfarbe in allen Fassungen und im Spielstand, Ablauf der Werkzeugklänge, Abbilder der Knöpfe.
- Bestanden: `CheckCapsuleAlone` (192), `CheckFeedbackAlone`, `CheckGaitAlone` (175), `CheckRescueAlone` (145), `CheckRidersAlone`, `FernHolo.DebugGroups`.
- Bilder von Fenster, Schuhfarben in beiden Anzügen und Sprühen auf den Schuh angesehen.
- **Build:** Editor-Build `FernBuild.Windows` erfolgreich, `Game-Build` ist mit den Schuhmodellen und den Icons für Rucksack und Schuhe erneuert (30.12.).
- **Offen:** die sechs neuen Klänge beim Hören, Bedienung der neuen Knöpfe am Controller, CSharpier (kein .NET SDK).

## Prüfstand: Zellenflug, Physik und Universum (30.12.2026)

- **Behoben:** Figur und Inuit zitterten in der Eiszelle und ragten durch das Eis. Ursachen waren Kräfte, die mit der schnellen Zellendrehung umliefen, federnde Dauerberührung an der Wand und zu weite Armbewegungen.
- `FernGear.CheckRidersAlone` (neu) bestanden: Körper und Arme bleiben in der Hülle, nur der Greifhaken am Gepäck ragt kurz bis 7,4 cm hinaus. Abstand der beiden mindestens 1,10 m, 7 und 8 Rucke in 1892 Schritten außerhalb der Zusammenstöße. Den Stand vor der Änderung hat die Prüfung nicht gemessen.
- Bestanden: `CheckCellAlone` (194), `CheckRescueAlone` (145), `CheckPlanAlone` (80), `CheckVoyageAlone` (32), `FernHolo.DebugGroups` (117 Seiten).
- 32 Einzelbilder von Start und Flug angesehen. Das Universum kostet 1,63 ms Prozessorzeit je Bild auf dem Entwicklungsrechner.
- **Build:** Editor-Build `FernBuild.Windows` erfolgreich, `Game-Build` ist erneuert. Der Build selbst wurde nicht gestartet.
- **Offen:** Musik und Aufprälle beim Hören, Bildrate auf dem Steam Deck, CSharpier (kein .NET SDK).

## Prüfstand: Filmische Zellen- und Drachensequenz (30.12.2026)

- Bestanden: `FernGear.CheckCellAlone` (194, um Schnittfolge, Zeitlupe und Musik im Drachenflug erweitert), `CheckRescueAlone` (145), `CheckVoyageAlone` (32), `CheckJourneyAlone`, `CheckQuestAlone`, `FernHolo.DebugGroups` (115 Seiten).
- **Geänderte Erwartung:** Während der Bergung spielt `musicRescue`, die Westerngitarre setzt mit der Kopflandung ein. `CheckCellAlone` prüft das jetzt so.
- 120 Einzelbilder aus `FernGear.ShowCinemaAlone` angesehen. Danach wurde am Spielcode nichts mehr geändert.
- **Build:** Editor-Build `FernBuild.Windows` erfolgreich, `Game-Build` ist erneuert. Der Build selbst wurde nicht gestartet.
- **Offen:** Klang der 15 neuen Geräusche und Musikstücke, Kinobalken im laufenden Spiel, Bildrate auf dem Steam Deck, CSharpier (kein .NET SDK).
- **Werkzeug:** `CheckCellAlone` stürzt mit `-nographics` ab, weil es Bilder rendert.

## Prüfstand: Arme, Abbruchknopf, Elfen, Laser, Hunger, Flugdetails (30.12.2026)

Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernGear.CheckFeedbackAlone` (neu) | Bestanden. Arme beim Sprühen und Frisieren vorher bis 49 cm im Rumpf, jetzt höchstens 4 cm Streifberührung; Klimaschaden mit und ohne Elfen; Laserklang; Hand am Bauch; Bilder zu Armen, Knopf und Inuit angesehen |
| `FernGear.CheckSagaAlone` | Alles in Ordnung. Jeti-Antenne aufheben, Drache holt ab (Wartezeit von 2 bis 7 Minuten in der Prüfung auf 0 gesetzt), Flug 33 s, Elfen |
| `FernGear.CheckCapsuleAlone` | 168 Prüfungen, 0 Fehler |
| `FernGear.CheckGaitAlone` | 175 Prüfungen, 0 Fehler |
| `FernCheck.Run` | Nach 180 s abgebrochen (Zeitlimit), bis dahin ohne Fehlermeldung. Zählt nicht als bestanden |

**Offen.** Im laufenden Spiel und am Controller nicht geprüft: Klang des Lasers beim Hören, Knopf samt Schrift im Figureneditor, Detailstufen im Flug (nicht im Bild geprüft, Bildzeit nicht gemessen). CSharpier nicht möglich (kein .NET SDK).

## Prüfstand zum Auftrag vom 30.12.2026 (15 Punkte)

Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernGear.CheckCapsuleAlone` | 168 Prüfungen erfolgreich, 0 Fehler |
| `FernGear.CheckRescueAlone` | 145 Prüfungen, 0 Fehler |
| `FernGear.CheckGaitAlone` | 175 Prüfungen, 0 Fehler |
| `FernGear.CheckPlanAlone`, `CheckVoyageAlone` | 80 und 32 Prüfungen, 0 Fehler |
| `FernSky.Check` | 15 Prüfungen, 0 Fehler |
| `FernHolo.Motorbike`, `.Yard`, `.HeatShield`, `.Menu`, `.DebugGroups`, `.KangarooBoxing` | Bestanden |
| `FernHolo.Kangaroo` | Erster Lauf 1 Fehler (Tritt: 9,2 m weit, 0,7 m hoch), Wiederholung bestanden. Schon früher als wacklig vermerkt |
| `FernGear.ShowEditorAlone` (neu) | Bilder zu Sprühen, Friseur, Rasur und Lauf angesehen |

Nicht geprüft: Bedienung im laufenden Spiel und am Controller, Musik beim Hören, Kamerafahrt zur Erde und Reifenplanet als Bild, neuer Abbruchknopf im Bild. `FernCheck.Run` und `FernPerf.Run` nicht gelaufen. CSharpier nicht möglich (kein .NET SDK).

## Prüfstand zu KI-Auftrag 01, 02, 03 und 09

29.12.2026, Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, alle Prüfungen einzeln nacheinander. Auf Wunsch nur geprüft, `Game-Build/` wurde nicht erneuert.

| Prüfung | Ergebnis |
|---|---|
| `FernHolo.HeatShield` (neu) | Bestanden. Wüste ohne Wasserbogen, Verlust je Sekunde: Schild unten 4,18 HP, oben 2,65 HP (Grundschaden, `sprayBlock` 100) |
| `FernHolo.Dial` (neu) | Bestanden. Drehrichtung, Lösen des Reglers, Zahleneingabe mit Löschen, Grenzen, Vorzeichen, Abbrechen |
| `FernGear.CheckPlanAlone`, `CheckVoyageAlone` | 80 und 32 Prüfungen erfolgreich, 0 Fehler |
| `FernUi.Run` | Exit-Code 0 |
| `FernHolo.Menu` | Bestanden. 108 Seiten, 2145 Regler, 334 Texte |
| `FernMenu.Run` | Exit-Code 0 mit `-quit`. Bilder nicht angesehen |
| `FernCheck.Run` | Zwei Läufe, je eine Meldung: „der Jeti wartet die kürzeste Zeit nicht ab“. Schon aus früheren Prüfständen bekannt, Ursache nicht untersucht. Während des zweiten Laufs wurde `StructureModels.bytes` neu gebaut |

`FernMenu.Run` braucht wie `FernUi.Run` die Option `-quit`, sonst bleibt Unity offen.

**Offen.** 01: Takt, Funken, Aussehen und Klang. 02: Lage und Aussehen des Reglers, Controller-Ablauf der Zahleneingabe, Klang. 03: Bildvergleich nach Apply. Für alle vier: Build und Steam Deck.

## Prüfstand zu KI-Auftrag 05 (Himmel, Erde und Hand)

29.12.2026, Unity 6000.3.10f1 unter Windows, Batchmodus, alle Läufe einzeln nacheinander. `Game-Build/` wurde dafür nicht erneuert.

| Prüfung | Ergebnis |
|---|---|
| `FernSky.Check` (neu) | 15 Prüfungen erfolgreich, 0 Fehler: alle 11 Modelle geladen, Blick nach dem Aufwachen zur Erde, Hand-Geste 1,6 bis 5,0 s. Bilder angesehen: Erde, Wolken, Sterne, Flugobjekte mit Streifen, erhobener Arm |
| `FernGear.CheckCapsuleAlone`, `CheckVoyageAlone` | 165 und 32 Prüfungen erfolgreich, 0 Fehler |
| `FernHolo.Menu` | Bestanden. 109 Seiten, 2162 Regler |
| `FernCheck.Run` | Ohne Fehlermeldung |
| `FernPerf.Run` | 3,9 bis 7,7 ms je Bild bei 1280 × 800 auf dem Entwicklungsrechner |

Der gemalte Ringplanet im Himmelsshader ist entfernt. Die Erde steht in allen Außenwelten am Horizont, Bäume und Berge verdecken sie je nach Standort.

**Offen.** Bildzeit auf einem Steam Deck, Drehsinn der Erde und Bewegungen am laufenden Spiel, Durchlauf von Hand, reduzierte Bewegung nach Augenschein.

## Prüfstand zu KI-Auftrag 04 (Inuit)

29.12.2026, Blender 5.3.1 headless und Unity 6000.3.10f1 unter Windows, Batchmodus, alle Unity-Läufe einzeln nacheinander. `Game-Build/` wurde dafür nicht erneuert.

| Prüfung | Ergebnis |
|---|---|
| Blender, alt gegen neu | Silhouette, Farben und Kleidung gleich, Flächen runder. Drehpunkte unverändert, Maße bis auf rund 2 cm gleich (`harness2` vorn 4 cm flacher). Von 29 Modellen in `StructureModels.bytes` weichen nur die 8 Inuit-Modelle ab |
| Korrektur | Helle Büschel des Kragens stachen durch den Kinnbart. Kragen vorn bis zu 3 cm tiefer, neu exportiert |
| `FernGear.CheckRescueAlone` | 143 Prüfungen erfolgreich, 0 Fehler |
| `FernPerf.Run` | 4,1 bis 8,0 ms je Bild bei 1280 × 800 auf dem Entwicklungsrechner. Der Lauf stellt den Inuit nicht gezielt ins Bild |

Der ganze Inuit hat jetzt 75.174 statt 6.798 Dreiecke (Figur im Schneeanzug rund 81.000). Ein Fernmodell hat er nicht.

**Offen.** Bildzeit mit dem Inuit im Bild auf einem Steam Deck, Ansicht im Spiel samt Winken, Reiben und Rettungsarm. Reicht die Bildrate nicht, zuerst den Pelz in `inuit_forms.py` gröber teilen.

## Prüfstand zu Daumen, Schrottbergen, Quit-Warnung und Menüarm

29.12.2026, Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, alle Prüfungen einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernHolo.ThumbLive`, `FernHolo.Thumb` | Bilder angesehen: Der Daumen klappt sichtbar aus der Faust nach oben |
| `FernHolo.QuitWarning` | Warnung mit „Last saved at“, Datum, Uhrzeit und beiden Knöpfen. Schließen des Menüs verwirft sie |
| `FernHolo.Menu` | Im Ruhezustand kein Arm im Bild, beim Zusammenziehen Daumen und Zeigefinger. Debug-Menü 106 Seiten, 2115 Regler, 325 Texte |
| `FernHolo.Yard`, `FernHolo.Wake` | Bestanden mit den neuen Schrottmodellen |
| `FernHolo.Siege`, `Shield`, `Range`, `Eyes`, `Glow`, `Ape`, `Snail` | Bestanden. `Siege` brach einmal ohne Ausgabe beim Start ab und bestand bei der Wiederholung |
| `FernHolo.Kangaroo` | Wacklig, auch auf dem unveränderten Stand: je drei Läufe alt und neu im Wechsel, alt 2 und neu 2 mit Fehlern |
| `FernEnding.CheckAlone` | Einmal „bei der Begrüßung fehlt lizard“, die Wiederholung bestand, ebenso der unveränderte Stand. Ursache nicht untersucht |
| `Check…Alone` in `FernGear`, `FernWild`, `FernBlows`, `FernNight`, `FernTerminal`, `FernCheck.Run` | Ohne Fehler |
| `FernUi.Run` | Ende mit Exit-Code 0 |
| `Game-Build/` | Mit `FernBuild.Windows` gebaut, 20 s mit `-batchmode` gestartet, keine Ausnahme im Protokoll |

Hinweis für Prüfläufe: `FernWild`, `FernBlows`, `FernNight`, `FernTerminal`, `FernCheck.Run`, `FernEnding` und `FernUi.Run` brauchen `-quit`, sonst bleibt Unity nach bestandener Prüfung offen.

Offen: Bildrate und Bedienung auf einem Steam Deck über Proton, ein Durchlauf von Hand mit Controller.

## Prüfstand zu Schrottplatz, Schild und Wölfen

29.12.2026, Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, alle Prüfungen einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernHolo.Thumb` | Bilder angesehen: Der Daumen steht senkrecht über der Faust |
| `FernHolo.Siege` | In 60 s zielt der Inuit durchgehend auf einen Wolf und besiegt 8 |
| `FernHolo.Shield` | Bilder angesehen: Panzer spiegelt wie Metall, Blockeffekt grün (104 Grad) |
| `FernHolo.Range` | Alle drei Büffel schießen nach 3 bis 4 s wieder, höchstens 0,11 m neben ihrem Platz und zur Scheibe gedreht |
| `FernHolo.Eyes` | Nahaufnahmen der lebenden Fahrzeuge angesehen, Auge, Lid und Karosserie schneiden sich dort nicht sichtbar |
| `FernHolo.Wake` | Aufstehen ohne Sprung (höchstens 0,9 m/s), beide reiben sich den Kopf, danach ist der Schrottplatz frei |
| `FernHolo.Yard` | 195 m Zufallslauf in 120 s: Der Zaun hält, kein Einsinken, der Inuit bleibt höchstens 3,9 m entfernt, Abbruch führt sauber zurück |
| `CheckRescueAlone`, `CheckCapsuleAlone`, `CheckPlanAlone`, `CheckVoyageAlone`, `CheckCellAlone`, `CheckGaitAlone`, `CheckTaleAlone`, `CheckQuestAlone`, `CheckActsAlone`, `CheckJourneyAlone` | Ohne Fehler |
| `CheckSagaAlone` | Eine Meldung: „der Jeti wartet die kürzeste Zeit nicht ab“, bekannt aus früheren Prüfständen, Ursache nicht untersucht |
| `FernUi.Run`, `FernCheck.Run`, `CheckAlone` von `FernWild`, `FernBlows`, `FernNight`, `FernEnding`, `FernTerminal` | Ohne Fehler |
| Klänge | Kein Übersteuern, kein Sprung am Schleifenpunkt der Gitarre gemessen. Gezupfte Töne höchstens 9 Cent verstimmt |
| `Game-Build/` | Regulär mit `FernBuild.Windows` gebaut, 25 s mit `-batchmode` gestartet, keine Ausnahme im Protokoll |

Dabei gefunden und behoben:

- Zwei Wölfe blieben an Hindernissen hängen und der dritte fiel nach zwei Schüssen, der Inuit kämpfte nur 7 % der Zeit.
- Der Propeller des Doppeldeckers schnitt durch dessen Auge.
- Das Metall des Panzers flimmerte im Ritteruniversum.
- `CheckCellAlone` verlangte Stille nach der Landung und erwartet jetzt die Westerngitarre. `CheckRescueAlone` und `CheckPlanAlone` prüfen das ruhende Schlussbild mit **Playable after standing up** auf 0.

Offen: Bildzeit und Bedienung auf einem Steam Deck über Proton, ein Durchlauf von Hand mit Controller, Musik nach Gehör. CSharpier stand nicht zur Verfügung.

## Prüfstand zu Känguru, Schnecke und Hologramm-Menü

29.12.2026, Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, alle Prüfungen einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernHolo.Glow` | Kanister jenseits von 120 m erscheinen bei höherer Glow distance, vorher ohne Wirkung |
| `FernHolo.Ape` | Glas sitzt in vier Haltungen auf dem Kopf |
| `FernHolo.Shoes` | Abstand des Schuhs vom geplanten Fußpunkt im Mittel höchstens 0,2 cm. Beim Gehen höchstens 0,5 cm, beim Rennen 4,2 cm, geduckt 4,8 cm in einzelnen Bildern |
| `FernHolo.Kangaroo` | Tritt wirft 8,2 m weit. Schlag von vorne prallt ab, von hinten reicht einer. Seil fällt. Es springt nachts weiter, das Seil läuft 6 cm über dem Boden durch |
| `FernHolo.Snail` | Angriffe im Rückwärtsgang treffen, eine Eidechse wird überfahren |
| `FernHolo.Menu`, auch mit Schneeanzug | Maus trifft die Tafel ohne Abweichung, alle Gesten, Auswahl des dritten Monitors mit einem Druck, Schlagen endet 2,92 s nach Apply. Das Spiel steht dabei |
| `FernUi.Run` | Ohne Fehler, jedes Element der Optionen und aller 101 Seiten im Debug-Menü mit dem Steuerkreuz erreichbar |
| `FernMenu.Run` | Bilder der Fahrt bei 1280 × 800 und 1920 × 1080 angesehen, auch reduzierte Bewegung und Beenden |
| `CheckQuestAlone`, `CheckTaleAlone`, `CheckActsAlone`, `CheckJourneyAlone`, `CheckSagaAlone`, `CheckPlanAlone`, `CheckVoyageAlone`, `CheckCapsuleAlone`, `CheckCellAlone`, `CheckRescueAlone`, `CheckGaitAlone` | Ohne Fehler |
| `FernBlows`, `FernWild`, `FernEnding`, `FernNight` und `FernTerminal`, je `CheckAlone` | Ohne Fehler |
| `FernCheck.Run` | Letzter Lauf mit einer Meldung: „der Jeti wartet die kürzeste Zeit nicht ab“. Sie steht schon in älteren Prüfständen und fehlte im Lauf davor, hängt also am Zufall. Ursache nicht untersucht. Alle fünf Referenzwelten stimmen |
| `Game-Build/` | Regulär mit `FernBuild.Windows` gebaut, 20 s mit `-batchmode` gestartet, keine Skriptfehler im Protokoll. Mit `-nographics` meldet jeder Build Fehler beim Zeichnen, auch der vorige |
| Hologramm im Windows-Player | Mit einem getrennten Testbuild fotografiert, 1280 × 800: Tafel richtig herum und lesbar, drei echte Monitore mit Namen. 120 Bilder/s am eingestellten Limit auf dem Entwicklungsrechner |

Dabei gefunden und behoben:

- Das Känguru stand in manchen Welten direkt vor einem Hindernis, von hinten kam niemand heran. Es sucht jetzt einen freien Platz. In 20 geprüften Welten gibt es immer eines, der Abstand zum nächsten Hindernis beträgt 1,5 bis 6,5 m.
- Seitliche Schritte mit dem Steuerkreuz sprangen im Debug-Menü teils in eine andere Zeile. Sie bleiben jetzt zuerst in derselben.
- Im Editor war das Bild der Optionen bei skalierter Windows-Anzeige zu groß. Der Build war nicht betroffen.

**Offen.** Bildzeit, Bedienung und Proton auf einem Steam Deck, Wechsel zwischen echten Monitoren samt gespeicherter Wahl, die neuen Klänge anhören, ein Durchlauf von Hand. `FernGear.Run`, `FernSoak` und `FernPerf` liefen nicht.

## Prüfstand zur Neugestaltung der Karte

29.12.2026, Unity 6000.3.10f1 unter Windows, stumm. Auf Wunsch wurden nach dem ersten Lauf von `FernCheck.Run` keine weiteren automatischen Prüfungen ausgeführt.

| Prüfung | Ergebnis |
|---|---|
| `FernCheck.Run`, ein Lauf | Nicht fehlerfrei. Alle fünf Referenzwelten stimmen mit den gespeicherten Fingerabdrücken überein. Gemeldet wurden acht leuchtende Modelle ohne Eintrag in `GlowKinds()` und „der Jeti wartet die kürzeste Zeit nicht ab“. |
| Leuchteinträge | Danach ergänzt, der Lauf wurde nicht wiederholt. Die Meldung zum Jeti steht schon in älteren Prüfständen und wurde nicht weiter untersucht. |
| Durchgänge und Standflächen | An den Modellen gemessen: Ruine, Iglu, Burgtor, Halle, Tempel, Landegrube, Brücke, Stämme, Felsturm, Fangring. Dabei gefunden und behoben: verschlossene Landegrube auf dem Gorillaplaneten, zu enge Sockel an Tempel und Ruine, Stämme im Hallendach. |
| `Game-Build/` | Regulär mit `FernBuild.Windows` gebaut |
| Kurzer Gang durch den fertigen Build | Figureneditor, Wrack, Debug-Seite World Models, Burg, Gorillaplanet, Tempelhalle und Riff angesehen, ohne Skriptfehler im Protokoll |

Herbst, Wüste, Schnee und Wasserbiom wurden als Bilder aus dem Editor angesehen, nicht im fertigen Build. Offen sind Questprüfungen, ein vollständiger Durchlauf, die Bildzeit und das Steam Deck.

## Prüfstand zu KI-PLAN3.md: Fahrzeuge und Bergung auf dem Autoplaneten

29.12.2026, Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, alle Prüfungen einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernGear.CheckRescueAlone` (neu) | 143 Prüfungen erfolgreich, 0 Fehler. Ablauf in 22,6 s, die Zelle dreht sich um 180°, beide fallen durch die Türöffnung und landen auf dem Kopf (tiefster Punkt 1,9 bis 2,5 cm im Boden). Alle Regler der drei neuen Seiten an beiden Grenzen. |
| Überschneidung der Fahrzeuge | 0,0 cm bei sieben Einstellungen mit 31 bis 99 Fahrzeugen, darunter doppelte Größe, kleinster Abstand, Höchstzahl und nahe Grenze |
| `CheckVoyageAlone`, `CheckPlanAlone`, `CheckCellAlone`, `CheckCapsuleAlone`, `CheckGaitAlone` | 31, 80, 167, 165 und 159 Prüfungen erfolgreich, 0 Fehler. Die ersten beiden erwarten jetzt die Bergung vor dem Schlussbild. |
| `CheckJourneyAlone`, `CheckQuestAlone`, `CheckSagaAlone` | „alles in Ordnung“ |
| `FernUi.Run` | Ohne Fehler |
| `FernCheck.Run` | Vier Läufe, zwei „alles in Ordnung“ (einer davon mit dem endgültigen Stand). Zwei brachen mit je einer anderen Meldung ab: „Affe: greift vom Baum aus nicht an“ und „der Jeti wartet die kürzeste Zeit nicht ab“. |
| `Game-Build/` | Regulär mit `FernBuild.Windows` gebaut, enthält KI-PLAN.md bis KI-PLAN3.md. 20 Sekunden ohne Fenster gestartet, ohne Skriptfehler im Protokoll |

Beide Meldungen betreffen Tiere, deren Verhalten an nicht festgelegtem Zufall hängt. KI-PLAN3 ändert weder `Creatures` noch `Core`, und die Meldung zum Jeti steht schon in älteren Prüfständen. Wahrscheinlich schwankt also die Prüfung selbst. Ein Vergleich mit dem Stand davor fehlt.

`CheckCapsuleAlone`, `CheckGaitAlone`, `CheckJourneyAlone` und `CheckQuestAlone` liefen vor dem Einbau der Fernmodelle, alle anderen danach.

Bildzeit im Schlussbild bei 1280 × 800 auf dem Entwicklungsrechner, samt Auslesen des Bildes: 14,8 ms ohne und 14,7 ms mit Fernmodellen. Die Fernmodelle senken die einzeln gezeichneten Dreiecke von 872.000 auf 571.000. Das ersetzt keine Messung auf dem Steam Deck.

**Bildproben.** Bergung von der Bruchlandung bis zur Kopflandung und die Kamerafahrt danach angesehen. Die vier neuen Klänge sind nur gemessen, nicht angehört.

**Offen.** Schwankende Tierprüfungen in `FernCheck.Run`, Durchlauf von Hand, Controller in der Hand und Messung auf einem Steam Deck.

## Prüfstand zu KI-PLAN2.md: Roboterknopf, Random, Tiere, Gang und Jump Boost

29.12.2026, Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, alle Prüfungen einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernGear.CheckGaitAlone` (neu) | 159 Prüfungen erfolgreich, 0 Fehler. Handfläche auf dem Knopf, Bildrauschen, Random mit Maus, Taste und Controller, Schrittbild, Drehung beim Jump Boost trotz Lenken. |
| `CheckCapsuleAlone`, `CheckCellAlone`, `CheckPlanAlone`, `CheckVoyageAlone` | 165, 167, 80 und 30 Prüfungen erfolgreich, 0 Fehler |
| `CheckJourneyAlone`, `CheckQuestAlone`, `CheckSagaAlone` | „alles in Ordnung“ |
| `FernUi.Run` | Ohne Fehler. Der Figureneditor ist bei 1280 × 800 mit dem Knopf Random lesbar. |
| `FernCheck.Run` | „alles in Ordnung“ |
| `FernMotion.Run` | Gehen, Anhalten, Rennen, Wenden und Ducken bei 60 Bildern/s, Filmstreifen angesehen |

Schuhe, gemessen an den gezeichneten Eckpunkten. Früher heißt: dieselben Regler auf den alten Werten.

| Gang | Tiefste Stelle im Boden | Fußspitze hebt | Spitze schleift am Boden |
|---|---|---|---|
| Gehen | 5,6 → 1,1 cm | 12,2 → 13,2 cm | 21 → 3 % der Schwungzeit |
| Ducken | 4,0 → 1,1 cm | 6,1 → 11,1 cm | 41 → 10 % |
| Rennen | 5,9 → 1,1 cm | 21,3 → 27,6 cm | 9 → 4 % |

Bildzeit mit `FernPerf.Run` auf dem Entwicklungsrechner, Vorgaben ohne Wetter, alte gegen neue Tiermodelle: Biom 0 7,23 → 7,17 ms, Biom 1 6,16 → 6,17 ms, Biom 2 3,89 → 3,61 ms, Biom 3 4,87 → 4,96 ms, Biom 4 6,18 → 6,36 ms. Das liegt in der Streuung einzelner Läufe und ersetzt keine Messung auf dem Steam Deck.

**Bildproben.** 26 Tiere und Köpfe vorher und nachher im Spiel aufgenommen. Husky, Rettungshund und Eisbär verdeckt dort eine Eispflanze, sie sind nur als Modell verglichen.

**Offen.** Durchlauf von Hand, Controller in der Hand und Messung auf einem Steam Deck.

## Prüfstand zu KI-PLAN.md: Musik, Zellflug, UFO-Sitz und Fangnetz

29.12.2026, Unity 6000.3.10f1 unter Windows, stumm im Batchmodus, alle Prüfungen einzeln nacheinander.

| Prüfung | Ergebnis |
|---|---|
| `FernGear.CheckCellAlone` (neu) | 167 Prüfungen erfolgreich, 0 Fehler. Kriegsmusik beim Zauber, Trompeten im Weltall, Knall bei jedem Aufprall, Brandgeräusch, Figur kopfüber im UFO-Sitz, Figur ganz im Netz. |
| `CheckPlanAlone`, `CheckVoyageAlone`, `CheckCapsuleAlone` | 80, 30 und 165 Prüfungen erfolgreich, 0 Fehler |
| `CheckJourneyAlone`, `CheckQuestAlone` | Ohne Fehler |
| `CheckSagaAlone` | 1 Meldung: Der Jeti wartet die kürzeste Zeit nicht ab. Bekannt aus früheren Prüfständen. Im Gesamtlauf `FernCheck.Run` mit denselben Abläufen trat sie nicht auf. |
| `FernUi.Run` | Ohne Fehler |
| `FernCheck.Run` | „alles in Ordnung“ |
| Klänge | Die sechs neuen Klänge übersteuern nicht (`Tools/generate_sounds.py --measure`) |
| Bildproben | `ufoSeat`, `cageNet` und `hurl` angesehen |

**In den Prüfungen angepasst.** `CheckTunes` liest die Liste der Musikstücke jetzt aus dem Spiel. Vorher brachen `CheckQuestAlone` und `CheckSagaAlone` an den neuen Stücken ab, weil die Prüfung nur die drei alten kannte.

**Offen.** Hörprobe, Durchlauf von Hand und Messung auf einem Steam Deck.

## Prüfstand zum früheren KI-PLAN.md mit 20 Punkten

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

## Prüfstand zu den neuen Modellen für Figur, Roboter und Terminal

28.12.2026, Unity-Editor 6000.3.10f1 unter Windows 11, stumm mit `-batchmode`. Zum Vergleich lief `FernCheck.Run` am selben Rechner auch mit dem Commit davor (967b268).

| Prüfung | Ergebnis |
|---|---|
| `FernGear.CheckCapsuleAlone` | 55 Prüfungen erfolgreich, 0 Fehler. Neu geprüft: Kopf, Gesicht und sein Flug bis genau in die Lage des Speicherterminals. |
| `FernTerminal.CheckAlone` | Ohne Fehler, 24 Welten |
| `CheckPlanAlone`, `CheckVoyageAlone`, `CheckQuestAlone`, `CheckJourneyAlone`, `CheckTaleAlone`, `CheckActsAlone` | Ohne Fehler |
| `CheckSagaAlone` | 1 Meldung: Der Jeti wartet die kürzeste Zeit nicht ab. Bekannt aus dem Prüfstand zum früheren KI-PLAN.md. |
| `FernCheck.Run` | 3 Meldungen zum Schluss im Dschungel: Ein Affe fehlt am Felsen, beim Dank und beim Schlafen. Im Vergleichsstand dieselben drei und zwei weitere. |
| Bildproben | Figureneditor, Start, Absturz, Terminal bei Tag und Nacht, Speicherarm, Sprungstiefel, Gesichter, Haltungen und Pausenmenü angesehen |
| `Game-Build/` | Regulär mit `FernBuild.Windows` gebaut, 28 Sekunden ohne Fenster gestartet, ohne Skriptfehler im Protokoll |

Offen: Durchlauf von Hand, Klang beim Einrasten des Kopfs, reduzierte Bewegung im Bild und die Bildrate auf dem Steam Deck mit den größeren Modellen.

| ID | Vorgehen | Erwartung |
|---|---|---|
| H1 | Absturz mit und ohne reduzierte Bewegung ansehen. | Der Kopf reißt ab und wird ohne Sprung zum Speicherterminal. Mit reduzierter Bewegung taumelt er nicht. |
| H2 | Terminal umrunden und dagegen laufen. | Kein Durchlaufen des tieferen Gehäuses, der Knopf bleibt erreichbar. |
| H3 | Dschungel am Wrack auf dem Steam Deck bei 1280 × 800 ansehen, auch im Winteranzug. | 60 Bilder/s. |

## Prüfstand zu Gesichtern, neuer Kleidung und Bedienung durch den Roboter

28.12.2026, Unity-Editor 6000.3.10f1 unter Windows 11, stumm mit `-batchmode`.

| Prüfung | Ergebnis |
|---|---|
| `FernGear.CheckCapsuleAlone` | 125 Prüfungen erfolgreich, 0 Fehler. Neu: Zahnrad im Gleichlauf, Werkzeughand, Schlag und Wackeln, reduzierte Bewegung, Mausblick, Controller, Bildschirmtext (auch leer und zu lang), 47 neue Kleidungsstücke. |
| `FernUi.Run` bei 1280 × 800 | 132 Prüfungen in Ordnung. Alle Elemente der 89 Seiten sind mit dem Steuerkreuz erreichbar. |
| `FernTerminal.CheckAlone`, `CheckPlanAlone`, `CheckVoyageAlone`, `CheckQuestAlone`, `CheckJourneyAlone`, `CheckTaleAlone`, `CheckActsAlone`, `CheckSagaAlone` | Ohne Fehler |
| `FernCheck.Run` | 4 Meldungen zum Schluss im Dschungel, alle zu einem fehlenden Affen: am Felsen, beim Dank, bei der Begrüßung und beim Schlafen. Der Lauf davor meldete drei davon. Ursache und Korrektur im nächsten Abschnitt. |
| Bildproben | Beide Köpfe und Körper, neue und zerrissene Kleidung, Schneeanzug, Drehen, Schlag, Mausblick, Salut, Flug auf dem Dach, Absturz, großes Fenster |
| `Game-Build/` | Regulär mit `FernBuild.Windows` gebaut, 28 Sekunden ohne Fenster gestartet, ohne Fehler im Protokoll |

Offen: Durchlauf von Hand, alle neuen Klänge nach Gehör, die echte Maus im fertigen Spiel und die Bildrate auf dem Steam Deck.

| ID | Vorgehen | Erwartung |
|---|---|---|
| K1 | Figur mit Maus, Pfeiltasten und rechtem Stick drehen. | Das Zahnrad läuft gleichzeitig mit und klackt an jedem Zahn, danach wird das Werkzeug wieder zur Hand. |
| K2 | Schnell mehrere Optionen anklicken. | Die Handfläche trifft den roten Knopf, der Bildschirm rauscht kurz, Roboter und Figur wackeln einmal, der Klang passt zum Treffer. |
| K3 | Vom Controller zur Maus wechseln und zurück. | Mit der Maus folgt der Kopf dem Zeiger, mit Controller schaut er sich um. |

## Prüfstand zu Narben, Handweg, Klängen, Knopfschlag und Bauchhöhe

28.12.2026, Unity-Editor 6000.3.10f1 unter Windows 11, stumm mit `-batchmode`, Modelle mit Blender 5.3 ohne Fenster gebaut.

| Ursache oder Auftrag | Umsetzung |
|---|---|
| Die Ruhelage der rechten Hand liegt hinter dem Zahnrad, der Griff davor. Die Hand ging auf geradem Weg mitten durch das Rad. | Sie steigt dahinter hoch, geht darüber nach vorne und greift von oben. Die Ruhelage liegt weiter hinten. |
| Vor dem Schlag holte der Arm 0,26 s aus, schnelle Klicks gingen verloren. | Treffer nach 0,04 s, jeder Klick zählt. |

| Prüfung | Ergebnis |
|---|---|
| `FernGear.CheckCapsuleAlone` | 165 Prüfungen erfolgreich, 0 Fehler. Neu: Abstand der Hand zum Zahnrad am echten Modell in 18 Einstellungen (Bauchhöhe, Hub, Drehrichtung) beim Drehen, Loslassen, Schlagen und Starten, tiefste Berührung 0,0 mm. Treffer nach höchstens 3 Bildern, auch bei schnellen Klicks. Narben und Schmutz je Regler, im Editor keine. |
| Gegenprobe | Mit geradem Handweg meldet dieselbe Prüfung bis zu 49 mm Durchdringung. |
| `FernUi.Run` | 132 Prüfungen in Ordnung, alle Elemente der Menüseiten mit dem Steuerkreuz erreichbar |
| `FernTerminal.CheckAlone`, `CheckPlanAlone`, `CheckVoyageAlone`, `CheckQuestAlone`, `CheckJourneyAlone`, `CheckTaleAlone`, `CheckActsAlone`, `CheckSagaAlone`, `FernCheck.Run` | Ohne Fehler |
| Klänge | Nur gemessen: Zahnrad und Schlag ohne Übersteuerung, Schwerpunkt um 1.500 Hz, beim Schlag 6 % der Energie unter 300 Hz |
| Bildproben | Figureneditor, Handweg, Schlag, Start, Absturz, Gesichter beider Körper mit mehreren Hauttönen und allen Ausdrücken |
| `Game-Build/` | Regulär mit `FernBuild.Windows` gebaut, 28 Sekunden ohne Fenster gestartet, ohne Skriptfehler im Protokoll |

Offen: Klänge nach Gehör, Durchlauf von Hand und die Bildrate auf dem Steam Deck. CSharpier stand nicht zur Verfügung.

| ID | Vorgehen | Erwartung |
|---|---|---|
| N1 | Figur langsam und schnell drehen. | Einzelnes metallisches Klacken je Zahn, bei hohem Tempo ein dichtes Rattern ohne Knarzen. |
| N2 | Optionen mit Maus und Controller schnell wechseln. | Jeder Druck trifft sofort und scheppert blechern. |
| N3 | Nach der Landung Gesicht in Totale und Nahansicht ansehen, auch im Winteranzug und bei wenig HP. | Narben und Schmutz sichtbar, Augen frei, keine flackernden Flächen. |

## Fehlende Affen in der Schlussszene

| Ursache | Korrektur |
|---|---|
| Der Entwickler-Affe untersucht ab dem Dschungelfrieden das Wrack und nimmt an den Szenen nicht teil. `FernEnding` zählte ihn trotzdem mit. Meist fehlte er, bei der Begrüßung nur je nach Standort. | Die Prüfung nimmt ihn aus. |
| Dank und Begrüßung versetzten ihn von der Arbeit zur Figur. | `StartJungleScene` lässt ihn am Wrack. Am Riesenfelsen bleibt für ihn kein Platz mehr frei. |
| Befreundete Tiere liefen geradeaus gegen Hindernisse und gegen die Sperrzone am Wrack. Affen erreichten so ihren Schlafbaum nicht. | `WalkFriend` misst den echten Fortschritt und geht abwechselnd links und rechts herum. Schlafbäume in der Nähe haben Vorrang. |
| Die Prüfung rechnete Bisse von Nachttieren den Affen zu und ließ die Figur beim Warten sterben. | Beides in `FernEnding` behoben. |

28.12.2026: `FernCheck.Run` und `FernEnding.CheckAlone` ohne Fehler, ebenso `CheckPlanAlone`, `CheckVoyageAlone`, `CheckQuestAlone`, `CheckTaleAlone`, `CheckActsAlone`, `CheckSagaAlone` und `CheckCapsuleAlone`. `Game-Build/` neu gebaut und 28 Sekunden ohne Fehler gestartet. Acht weitere Durchläufe des Schlusses in sieben Welten ohne fehlenden Affen.

Offen: In zwei dieser Welten war beim Dank nach 7 s noch eine Eidechse unterwegs, weil sie von weit her kam.

## Korrektur des Trollversatzes

Früher setzte `ResetTroll()` auch einen bewusstlosen Troll zum Lager zurück. Jetzt übernimmt die Methode zuerst die fixierte Lage samt Winkel und setzt `TrollOut`. `SessionData` enthält die drei Werte unabhängig vom Schildbesitz. Bei älteren Spielständen mit Schild dient einmalig die bisherige Lagerposition als Ersatz. Siehe [[KI-PLAN|Plan 1]].

## Wrack und Troll

| ID | Vorgehen | Erwartung |
|---|---|---|
| W1 | Seil vom Känguru holen, Dschungelfrieden auslösen und zurückkehren. | Bis zum Frieden übliche Affenreaktionen. Danach untersucht der Entwickler-Affe die Teile mit Lupe, Recherche, Notizen und Kopfkratzen. |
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

## Prüfungen zum früheren Planstand

Die folgenden Fälle stammen aus dem Auftrag und sind noch nicht als behoben bestätigt.

- Steam Deck: Bildrate, Eingabe und Lesbarkeit bei 1280 × 800 prüfen. Android ist für diesen Auftrag ausgenommen.

## Offene Prüfungen · Kartenmodelle

Der erreichte Stand steht oben. Noch offen:

- Terrain und Umgebung in allen Biomen auf Lücken, Überlappungen und unpassende Kollisionen prüfen.
- Greifhakenroute, Questpositionen und Interaktionspunkte in einem Durchlauf prüfen.
- Prüfen, dass ausgenommene Modelle und ihre Animationen unverändert geladen werden.
- Weltitems auf korrekte Darstellung und Aufhebbarkeit prüfen.
- Bildzeit, Lesbarkeit und Controller-Bedienung auf Steam Deck prüfen. Android bleibt für diesen Auftrag ausgenommen.

## KI-Auftrag · Bugs 03 und 09 (umgesetzt, Prüfung offen)

- **03 · Auflösung macht dunkel** · Nach dem Apply wird jetzt Schattenbild und Schlüsselwort neu gesetzt (`KeepScreen` ruft `ApplyQuality` auf). Helligkeit noch nicht verglichen. Prüfung: Auflösung wechseln, übernehmen, Farben vergleichen.
- **09 · Schild absorbiert Hitze nicht** · Der zusätzliche Wüstenhitzeschaden wird jetzt schon bei angehobenem Schild abgefangen (`ShieldRaised`), nicht erst beim Zielen mit Wasserbogen. `FernHolo.HeatShield` bestanden. Offen am Gerät: Schild hoch, Wasserspray, Schaden vergleichen.

## KI-Auftrag · 01 Iglu und Kochtopf (umgesetzt, Prüfung offen)

- **Modelle:** `cookPot`, `flintStone`, `potDisplay`, `potFish` in `Blender/world_sites.py`, neu gebaut in `WorldModels.bytes` (266 Modelle). Die Namen sind passend zum Code gebaut. Das Format `.bytes` enthält keine Kollision. Der Topf ist nach dem jetzigen Stand durchlaufbar, Kollisionsvorschlag: Quader 1,0 × 0,8 × 1,0 ab Topfunterseite.
- **Leuchtfarben:** Die drei Modelle stehen in `GlowKinds()` beim Regler `glowIgloo`.
- **Logik:** Hunger und Magenknurren, Feuer-Takt mit Funken und Feuerausbruch, schwebender Topf in `World/Fernlicht.IglooPot.cs`. Regler auf den Seiten "Inuit" und "Cook Pot". In Unity übersetzt, Ablauf am Iglu nicht angesehen.
- **Offen:** Aussehen und Klang, Takt, Ansicht bei 1280 × 800 und Steam Deck. Mikrowellentür ist fest, eine Animation bräuchte ein eigenes Modell mit Scharnier. Fernmodelle fehlen. `Game-Build` nicht erneuert.

## KI-Auftrag · 02 Drehregler und Zahleneingabe (umgesetzt, Prüfung offen)

- **Modelle:** `dialKnob` und `dialArm` in `Blender/build_menu_touch.py`, exportiert nach `TouchModels.bytes` (27 Modelle).
- **Logik:** `UI/Fernlicht.Dial.cs` (Ansaugen, Drehen, Knarren) und `UI/Fernlicht.NumberEntry.cs` (Zahleneingabe). Controller: Y öffnet, Steuerkreuz wählt, A drückt, X löscht, Y übernimmt, B oder Start bricht ab. Debug-Seite "Menu Dial".
- **Nachgebessert:** Die Seiten "Cook Pot" und "Menu Dial" fehlten in `ToolPages` und wären im Menü P unsichtbar gewesen. Eingetragen.
- **Geprüft:** Alle Scripts kompilieren mit dem csc aus Unity 6000.3.10f1. `FernHolo.Dial` bestanden.
- **Offen:** Lage und Spiegelung des Reglers bei 1280 × 800 (gerechnet ragt er etwa 26 px ins Fenster), Klang, Controller-Ablauf im Spiel, Länge der Hinweiszeile, Steam Deck.

## KI-Auftrag · 06, 07, 08, 10, 11 (umgesetzt, 29.12.2026)

- **06 · Backflip** · Beim Start aus dem Figureneditor springt der Roboter mit Rückwärtssalto auf das Flugzeug, bei reduzierter Bewegung ohne Salto. Regler auf "Robot Launch". `FernGear.CheckCapsuleAlone` bestanden (168 Prüfungen), Testbilder angesehen.
- **07 · Känguru** · Pogo-Stick-Füße (`build_kangaroo.py`), nach dem Rope Drop Boxtraining am Baum. Regler "Kangaroo Rope" und "Kangaroo Boxing". `FernHolo.Kangaroo` und `FernHolo.KangarooBoxing` bestanden.
- **08 · Debug-Menü** · Seiten in Überpunkte sortiert. `FernHolo.DebugGroups` bestanden. Ohne Regler bleibt nur `keyTravel`, der Wert wird nirgends benutzt.
- **09** war bereits umgesetzt, siehe oben.
- **10 · Motorrad** · Abwürgen, Schläge mit Inuit, Drift, Aufsitzen, Rampe aus Motorhauben, Sprung über den Zaun (`Story/Fernlicht.Motorbike.cs`). `FernHolo.Motorbike` und `FernHolo.Yard` bestanden.
- **11 · Highway und Großstadt** · Modelle in `HighwayModels.bytes` (`Blender/build_highway.py`), am Ende "To be continued", ein Knopf führt zurück auf den Schrottplatz.
- **Gesamtabnahme:** `FernUi.Run` (155 Punkte ok), `FernCheck.Run` (alles in Ordnung, 350 s), `FernPerf.Run` (4,1 bis 7,9 ms je Bild am Entwicklungsrechner). `Game-Build/` neu gebaut und 20 s gestartet, keine Fehler im Protokoll.
- **Offen:** Alles am Steam Deck (60 Bilder/s, Controller-Ablauf, Lesbarkeit), Klang von Motorrad und Boxen. Der Zustand des Motorrads wird nicht gespeichert. Highway und Stadt misst `FernPerf` nicht. CSharpier ist hier nicht installiert.

## Prüfstand zum Auftrag Car Planet, Menü, Figureneditor und Himmel (15 Punkte)

- **1 Laufanimation:** Fuß und Körper nehmen auf Wracks und auf dem Lavadeck dieselbe Bodenhöhe (`StandFloor` in `Player/Fernlicht.Footwork.cs`). Vorher nahmen die Füße nur `H()`. Dabei zeigte sich: `solvedFloor` wird von Kreaturen im selben Bild überschrieben. Die Figur merkt sich deshalb ihre Standhöhe direkt nach ihrer Kollisionsprüfung (`footSolid` in `Player/Fernlicht.Movement.cs`). Neue Wrack-Prüfung `CheckWreckGait` in `Editor/FernGait.cs`: Stand auf dem Dach, Gehen, Ducken und Rennen mit Schrittmessung. `FernGear.CheckGaitAlone` 175 Prüfungen, 0 Fehler. `FernHolo.Motorbike` 9 Schritte ok, `FernGear.CheckCapsuleAlone` 168 ok.
- **2 Motorrad fahren:** Gas, Bremse, Lenkung, Hangabtrieb, ballistischer Zaunsprung, Zurückrollen bei zu wenig Tempo (`Story/Fernlicht.Motorbike.cs`). `FernHolo.Motorbike` ok (9 Schritte, Zaunabstand 0,63 m).
- **3 Rampenbau:** Haken reißt Hauben einzeln ab, je zwei Hauben stützt ein Auto, das unter die Rampe fährt. Kamera folgt dem Haken. Spenderautos zeigen nach dem Abriss den offenen Motorraum (Modelle `junkCarNoHood`, `littleCarNoHood` und Fernmodelle in `VehicleModels.bytes`, Quelle `Blender/build_vehicles.py`, `Blender/build_nohood.py`). `FernHolo.Motorbike` ok. Der Motorraum ist im Bild nicht geprüft.
- **4 Kranauto:** Stimmung `craneMood`. `FernGear.CheckRescueAlone` 145 Prüfungen ok.
- **5 Auflösung dunkel:** Nach dem Übernehmen werden Schattenbild und Menübild neu angelegt (`SettleScreen` in `UI/Fernlicht.ScreenOptions.cs`). Wirkung im echten Fenster nicht geprüft; die Messung im Batchlauf löst Apply nicht aus.
- **6 Drehregler:** Saugnapf-Modell, Griff verschoben (`dialGrip`). `FernHolo.Dial` ok (12 Schritte).
- **7a Plattform dreht mit, 7b Abenteuermusik:** Sockel dreht mit `turnAngle` im Figureneditor; eigene Komposition `score6.wav`. `FernGear.CheckCapsuleAlone` 168 Prüfungen ok.
- **8 Bart:** Schalter für Bart, Modelle `beardM`/`beardF`. Im Editor nicht gesehen.
- **9 Porträt:** Roboter und Figur fahren statt Kamerawechsel. Im Bild nicht geprüft.
- **10 Farbdose:** Linker Arm wird zur Sprühdose. Lage von Dose und Sprühstrahl nicht im Bild geprüft.
- **11 Erde höher:** `earthHeight` 24, `earthReachLift` 16. `FernSky.Check` 15 Prüfungen ok. Baumverdeckung nicht gemessen.
- **12 Kamera bei der Erde:** Kamera hält und zoomt (FOV 42). `FernSky.Check` ok.
- **13/14 Glühwürmchen:** Glühwürmchen je Farbe, Teile-Marker rot/grün. `FernGear.CheckPlanAlone` 80 Prüfungen ok. Nicht im Bild geprüft.
- **Editor-Build:** `Game-Build` ist am 30.12.2026 (02:27) mit dem aktuellen Stand neu gebaut, Log meldet "Build Finished, Result: Success". Die `Fernlicht.exe` selbst wird von Unity nicht neu geschrieben, die Daten und `Assembly-CSharp.dll` schon.
- **Offen:** CSharpier (kein .NET SDK), `pack_windows.py` (kein .NET SDK), Sichtprüfungen im Spiel (Glühwürmchen, Erdhöhe, Bart, Stützautos, Motorraum, Dunkelheit nach dem Auflösungswechsel).

### Nachtrag Sprühdose und Porträt (Sichtprüfung im Editor)

- **Porträt:** Die Fahrt zur Nahaufnahme läuft im Simulationsschritt (`UpdatePortraitDash` in `Story/Fernlicht.CapsuleLaunch.cs`), nicht mehr im Zeichnen. Der Roboter läuft dabei mit Beinschwung und Auf und Ab (`botRunPace`, `botRunStride`, `botRunBob`). Tempo auf 1,6 gesenkt. Bild: Porträt wächst, Full Body wird wieder kleiner. Das Kabinenlicht folgt der Fahrt, sonst lag das Gesicht im Schatten.
- **Sprühdose:** Neues Modell `sprayCanBody` (eingefärbt über `_CharacterTint`) und `sprayCanCap` in `HeroModels.bytes` (Quelle `Blender/hero_robot.py`, `spraybody()` und `spraycap()`). Die Dose zeigt mit der Düse auf den gewählten Teil (`PaintFocus`), steht aufrecht und ist vor dem Unterarm sichtbar. Die linke Handfläche zeigt zur Dose (`leftTurn`). Bild geprüft: Farbe stimmt, Dose sichtbar, Sprühpunkte von der Düse zur Figur.
- **Armdurchdringung:** Die Sprühpose liegt außen vor der Hülle (`PaintArm`), der Arm schneidet nicht mehr durch den Rumpf.
- **Plattform:** Die Beine drehen mit der Plattform (`CapsuleBot.cs`), die untere Kugel durchdringt sie nicht mehr. Bild bei 1,2 rad geprüft.
- **Griff:** Neues Handmodell `armHandGrip` (Faust um die Dose, Quelle `Blender/hero_robot.py`, `bothandgrip()`), wird zum Sprühen statt `armHand` gezeichnet. Die Dose hängt an dieser Hand (`leftHand` in `Rendering/Fernlicht.BotPaint.cs`). Bild geprüft: Finger liegen um den Korpus, Düse zeigt zur Figur.
- **Prüfung:** `FernGear.CheckCapsuleAlone` 168 Prüfungen, 0 Fehler (nach allen Änderungen dieser Runde).
- **Bart (8):** Bild geprüft (`FernGear.ShowBeardAlone`, neu in `Editor/FernBeardShow.cs`): Ohne Schalter kein Bart bei Mann und Frau, mit Schalter Bart bei beiden.
- **Erde (11):** `FernSky.Check` 15 Prüfungen ok, Bild `erde_frei.png`: Erde liegt frei über den Blättern. Baumverdeckung an allen Spawnpunkten nicht gemessen.
- **Stützautos (3):** `FernHolo.Motorbike` 9 Schritte ok, Räder auf der Rampe, Abweichung 0 cm. Es entstehen keine Bilder, der Motorraum und die Stützautos sind nicht im Bild geprüft.

### Nachtrag Laufanimation auf dem Schrottplatz (starre Beine)

- **Ursache:** `LimpLegs` (`Story/Fernlicht.CraneRescue.cs`) überschrieb nach der Bruchlandung `thigh` und `shin` jedes Bild mit der festen Hinkepose. Die Schrittrechnung in `Player/Fernlicht.Footwork.cs` lief zwar, wurde aber nie gezeichnet. Im Bild blieben die Beine starr.
- **Fix:** Die Hinkepose wirkt nur noch im Stand (`* (1 - striding)`). Beim Gehen zeichnen die berechneten Beine.
- **Bild geprüft:** Echte Tasteneingabe (W gehalten) nach dem Absteigen, Vollbilder über einen Schrittzyklus (`FernHolo.RealInputWalk`): Schritte und Schwungbein sichtbar. Vorher waren die Winkel im Zeichnen konstant (−0,020 / 0,060 bzw. −0,120 / 0,180).
- **Prüfung:** `FernGear.CheckRescueAlone` 145 Prüfungen, 0 Fehler. `FernGear.CheckGaitAlone` 172 erfolgreich, 3 Fehler „Die Hand steckt 13 cm im Kopf“. Diese 3 Fehler gibt es auch ohne diesen Fix (geprüft), sie sind nicht durch die Beinänderung entstanden. Behoben im Cloud-Auftrag, siehe oben, Prüfung offen.

## Prüfstand: Landende Tiere und Auflösungs-Dropdown (30.12.2026)

- `FernGear.CheckLandAlone`: bestanden (Stillstand, Gehen, Ducken, sechs Aktionen, feindlicher Dschungel, Glühwürmchen nachts, Auswahl und Schließen der Liste). Bilder `landing_day` und `landing_night` aus `FernGear.ShowLandAlone` angesehen.
- **Danach geändert, ungeprüft:** `WatchScreen` und neues Binden des Schattenbilds, Vorgabe der Glühwürmchengröße 0,55 auf 1, Bildteil von `FernLand.cs`.
- **Offen · dunkles Bild nach Auflösungswechsel:** wahrscheinliche Ursache behoben, siehe oben (Cloud-Auftrag). Im echten Fenster prüfen: Auflösung wechseln, Apply, Helligkeit und Schatten vergleichen, auch nach Neustart.
- **Offen:** Sichtprüfung des Dropdowns, Controller-Ablauf und Klang im Spiel, Glühwürmchen auf dem Körper im Bild, CSharpier (kein .NET SDK).
- **Build:** Seit dem Build vom 30.12.2026 (Burgtiere, Angelbruch, Glühwürmchen) in `Game-Build` enthalten.

## Prüfstand: Burgtiere, Angelbruch und Glühwürmchen (30.12.2026)

- `FernGear.CheckCourtAlone` (neu): 64 Prüfungen, 0 Fehler. Bilder von Frosch, Dachs, Schnecke, Angelbruch und Terminal angesehen.
- Verwandte Prüfungen bestanden: `FernEnding.CheckAlone`, `FernGear.CheckPlanAlone` (80), `CheckTaleAlone`, `CheckQuestAlone`, `CheckVoyageAlone` (32). Danach wurden nur noch Haltung und Modell der Burgschnecke sowie zwei Ansatzpunkte geändert und mit `CheckCourtAlone` erneut geprüft.
- **Build:** Editor-Build `FernBuild.Windows` erfolgreich, `Game-Build` ist erneuert. Der Build selbst wurde nicht gestartet.
- **Offen:** Spiel mit Controller, Klang der fünf neuen Geräusche, Bildrate auf dem Steam Deck, CSharpier (kein .NET SDK). Die Schürze des Dachses ist starr, bei großen Schritten könnte der Oberschenkel durchstoßen.
- **Werkzeug:** Der Blender-MCP meldet „Blender executable not found“. Die Modelle entstanden mit dem direkten, unsichtbaren Blender-Aufruf.

## Autostadt · Kamerabot und Spiegel

- Aufnahme und Handspiegel arbeiten getrennt. Das Bike bleibt für beide Aufnahmen am selben Ort. Der Bot verwirft leere Bilder und versucht die Aufnahme erneut. Die Vergleichskamera hat freien Abstand zur Halle.

## 01.01.2027 · KD-Abgleich 94cc6df und 5a0c343

- Aktive Pläne aus GitHub. Frühere Pläne und lokale Prüfberichte unter Lokal-vor-KD. Die Abnahmen der Einzelstände gelten jeweils für den damaligen Stand.
- Stadtmodell neu exportiert. Die vier Häuserzeilen haben eigene Parkpositionen. Die lokale Motorrad- und Turmgeometrie ist mit den KD-Modellen kombiniert. Live-Spiegel haben Vorrang vor den vereinfachten Spiegelbildern.
- Getrennte Speicherwerte für Foto und Sauberkeit. Dachpartys umschaltbar, siehe [[Debugmenu]]. Freies Umsehen und Blicksteuerung laufen gemeinsam.
- Spiel und Editor mit Unity-Roslyn kompiliert. Im Spiel noch zu prüfen sind Intro, Tor, Verkehr, Spiegel, beide Dachpartys, Sprung und Speichern/Laden. Windows-Build und Steam-Deck-Abnahme stehen aus.

## Plan 08

FernHolo.ArenaCheck in Unity bestanden. Einlass, Startbox, Frühstart, Signal, Sieg auf simulierter Innenlinie, Verschmutzung, Niederlage und Neustart geprüft. Controller und 60 FPS auf Steam Deck offen.

## Plan 09 und Bildzeichen · 01.01.2027

- Status in fernlicht.raceStatus. Fehlender Wert bedeutet kein Sieg. Beim Laden wird der gespeicherte Abschnitt vor der Rückkehr zur Bergung ausgewertet. Das Speicherterminal auf dem Vorplatz ist nach dem Abwurf zugänglich.
- Unity 6000.3.10f1, separate Testkopie. FernHolo.ArenaCheck 18 Prüfungen bestanden, darunter Torkollision, Vorstart, simulierte Innenlinie, Neustart, Torberechtigung, Abwurf, Gehen, Speichern und Wiederherstellen. FernHolo.Party 92 Prüfungen bestanden, inklusive Kontakt am Wischer und Wegprüfung auf dem Deck.
- Sichtkontrolle bei 1280 × 800 an Start, Podest und Hof. Podest zur Bahnmitte versetzt, Krone nach vorn, Gäste weiter auseinander. Rennbegrenzung und Fahrzeugkontakt nutzen die spielinterne Kollision. Vorplatz mit begrenzter Gehfläche und Kollision für Speicherterminal und Alltagsverkehr.
- Offen bleiben durchgehende Controllerfahrt, Steam Deck mit 60 FPS, Tonabnahme, vollständige Prüfung aller Kamera- und Kollisionslagen sowie der älteren Kapitel auf eingebettete Schrift und kantige Modelle. Das Skript Tools/build_arena.js erzeugt die neuen Zusatzmodelle.
Win64 unter Game-Build aktualisiert. 141 Dateien per SHA-256 mit dem Build verglichen. Kurzer stummer Start im Batchmodus ohne protokollierte Ausnahme.

## Intro, Waschstraße und Sitzbank · 01.01.2027

- Der Biomplanet hat eine feste Position. Der abgerissene rechte Arm behält die Brandspuren und den beweglichen Daumen. Kompass und Tageszeit sind wieder im ursprünglichen HUD. Zusätzliche Symbole sind entfernt.
- Die Presse ersetzt Car Renewal in der Ostnische. FernHolo.PressCheck prüft Kollision und Zufahrt und zeichnet vier Phasen.
- Das Nachher-Foto übernimmt sofort den neuen Schmutzstand. Die Iris gewinnt erst mit der Sauberkeit Farbe. Die Werbetürme zeigen auf jeder Seite links vorher und rechts nachher. FernHolo.MirrorCheck prüft Blick, Staunen, Bewegung und Farbrückkehr.
- FernHolo.Heights hat nach Anpassung der Sitzbank beide Bodenkontakte und die Übergänge bestanden. FernGear.CheckCapsuleAlone meldete 457 erfolgreiche Prüfungen. FernTerminal.CheckAlone bestand auch die Platzierungsprüfung über 24 Welten.

### Sprung an der Arena

BikeFly verwendete im Stadtflug die alte Begrenzung auf 32 m neben der Hauptallee. Jetzt hält CityFree das Bike beim Sprung innerhalb derselben Straßen- und Torgrenzen wie bei der Fahrt. FernHolo.ArenaCheck prüft die Position nach dem Absprung.
