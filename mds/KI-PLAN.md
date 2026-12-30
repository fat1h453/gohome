---
tags:
  - ki-auftrag
  - go-home
status: umgesetzt
stand: 2026-12-30
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan · Go Home

Stand 30.12.2026. Vor der Umsetzung den Kontext [[CLAUDE]] lesen. Dieser Plan ist der aktuelle Auftrag. Je Punkt ein Abschnitt; pro Punkt nur den zugehörigen Abschnitt lesen.

**Premisse:** In diesem Universum gibt es nur Fahrzeuge (Car Planet). Das verdreckte, verrostete Motorrad wird gewaschen, lernt springen und kommt dadurch weiter.

## Ausführung

- Logik und Abläufe: Sonnet (Sonnet 5.6)
- Komplexere Konzeptausarbeitungen: an Opus (Opus 5.6) übergeben
- Modelle und Modellierung: Opus (Opus 5.6), Blender headless über den Blender-MCP

## Aufträge

| Nr. | Abschnitt | Ausführung |
|---|---|---|
| 01 | [[#01 · Motorrad neu modellieren]] | Opus, Sonnet |
| 02 | [[#02 · Durchgehendes Rückwärtsschieben]] | Sonnet, Opus |
| 03 | [[#03 · Physik und Sitzanimationen]] | Sonnet, Opus |
| 04 | [[#04 · Fahrzeug-Appartements]] | Opus, Sonnet |
| 05 | [[#05 · Car Planet erweitern]] | Opus, Sonnet |
| 06 | [[#06 · Durchgehender Gassound]] | Sonnet |
| 07 | [[#07 · Waschstraße, Freude und Sprung]] | Sonnet, Opus |
| 08 | [[#08 · Schranke durchbrechen]] | Sonnet, Opus |
| 09 | [[#09 · Polizeisperre]] | Opus, Sonnet |
| 10 | [[#10 · Verbotsschilder]] | Opus, Sonnet |
| 11 | [[#11 · ESC-Menü in Fahrtrichtung]] | Sonnet |
| 12 | [[#12 · Aufsprung aufs Motorrad]] | Sonnet, Opus |
| 13 | [[#13 · Highway-Sicht aus der Stadt]] | Sonnet |
| 14 | [[#14 · Zu langsam für die Schranke]] | Sonnet |
| 15 | [[#15 · Kamera auf dem Motorrad]] | Sonnet |
| 16 | [[#16 · Aufzug und Türsteher]] | Opus, Sonnet |

## Rahmen

- Keine neuen Pflichteingaben ohne Controller-Belegung. Optionen für Blitzlicht und reduzierte Bewegung gelten weiter.
- Frühere Funktionen bleiben, soweit dieser Plan sie nicht ändert.
- Alle neuen Werte, Zeiten, Effekte, Lautstärken und englischen Texte sind im Debug-Menü P einstellbar und in [[Debugmenu]] beschrieben.
- Bestehende Speicherstände bleiben gültig. Gespeichert wird nur am Speicherterminal.
- Die Gerätetests der vorherigen Etappe sind noch offen, siehe [[BUGFIXES]].

## 01 · Motorrad neu modellieren

- **Was:** Das Motorrad ist eine Figur mit einem lila Auge. Ein auffälliger weißer Kratzer zieht sich wie ein Kreis durch das ganze Motorrad. Überall Flecken, Kratzer, Schrammen, Rost und Dreck.
- **Modelle (Opus):** Motorrad komplett neu; lila Auge; weißer Ringkratzer; Schmutzschicht als eigener, abschaltbarer Teil; drehbare Lenkergruppe und Räder; Sitz-, Griff- und Fußpunkte für beide Passagiere.
- **Regler (Debug-Menü P):** Augenfarbe, Leuchtstärke, Blinzeln; Stärke von Ringkratzer und Schmutz.
- **Abnahme:** Auge und Ringkratzer sind bei 1280 × 800 von allen Seiten erkennbar. Das alte Modell erscheint nirgends mehr.

## 02 · Durchgehendes Rückwärtsschieben

- **Was:** Wie bei GTA: Bremse halten bremst, im Stand schiebt die Figur ohne Unterbrechung mit den Beinen zurück, auch bergauf, beim Lenken und nach Kollisionen. Loslassen stoppt, Gas fährt sofort wieder an.
- **Modelle (Opus):** Schleife der Beine beim Schieben.
- **Regler (Debug-Menü P):** Höchsttempo, Anschub, Umschaltverzögerung, Lenkwinkel, Schrittlänge, Schrittlautstärke.
- **Abnahme:** 10 s gehaltener linker Trigger schiebt ohne Aussetzer. Füße gleiten nicht über den Boden.

## 03 · Physik und Sitzanimationen

- **Was:** Fahrphysik und Animationen vervollständigen. Die Sitzanimation spielt derzeit nicht und wird repariert. Lenker, Figur und Inuit folgen der Lenkung. In Kurven neigen sich beide Passagiere mit dem Motorrad. Beschleunigen, Bremsen, Sprung und Landung wirken auf alle.
- **Modelle (Opus):** Sitz-, Lenk-, Brems- und Landeposen für Figur und Inuit, bei Bedarf Gelenke.
- **Regler (Debug-Menü P):** Neigewinkel, Lenkereinschlag, Mitlenken der Körper, Nachlauf, Federung, Sitzversatz je Passagier.
- **Abnahme:** Beide sitzen sichtbar, Hände bleiben an Lenker und Fahrer. Keine Durchdringung in Kurven bei voller Stickauslenkung.

## 04 · Fahrzeug-Appartements

- **Was:** Keine Wohnhäuser. Gewohnt wird in Fahrzeug-Appartements; dazu Villa-Garagen, Flugzeug- und Helikopterlandeplätze. Alle Bewohner sind Fahrzeuge.
- **Modelle (Opus):** Appartement-Türme mit Stellplätzen, Villa-Garagen, Landebahn mit Flugzeugen, Helipads mit Helikoptern, Fernmodelle.
- **Regler (Debug-Menü P):** Dichte, Sichtweite, Start- und Landetakt, Fluggeräusche.
- **Abnahme:** Kein Haus für Menschen mehr. Collider passen. 60 Bilder/s auf dem Steam Deck.

## 05 · Car Planet erweitern

- **Was:** Freie, eigene Ideen machen die Welt lebendiger, z. B. Ladesäulen-Café, Reifen-Friseur, Autokino, Ampel-Orchester, Müllwagen-Butler. Keine echten Marken.
- **Modelle (Opus):** Mindestens drei neue Orte oder Fahrzeugtypen mit eigener Animation.
- **Regler (Debug-Menü P):** An/Aus, Tempo und Lautstärke je Attraktion.
- **Abnahme:** Jeder Ort ist mit dem Motorrad erreichbar, ohne neue Pflichteingabe. 60 Bilder/s.

## 06 · Durchgehender Gassound

- **Was:** Der Motor klingt beim Gasgeben als ein fortlaufender Ton, dessen Höhe und Lautstärke dem Gas folgen. Kein neu gestarteter Kurzclip.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Grundtonhöhe, Tonhöhenspanne, Lautstärke, Ein- und Ausblendzeit.
- **Abnahme:** 30 s Vollgas ohne hörbare Naht oder Neustart. Stumm in Menü und Pause.

## 07 · Waschstraße, Freude und Sprung

- **Was:** Die Waschstraße entfernt den Dreck; das Motorrad bleibt halb schrottreif und verrostet. Danach hält ein Kellner-Auto im Smoking einen Spiegel. Das Motorrad sieht, wie sauber es nach so langer Zeit ist, freut sich, hüpft und dankt dem Spieler unendlich. Ab dann kann es springen und erreicht neue Orte auf dem Planeten. Vorschlag: A-Taste.
- **Modelle (Opus):** Waschstraße, Kellner-Auto mit Smoking und Spiegel, sauberer Rost-Zustand des Motorrads, Freudenhüpfer.
- **Regler (Debug-Menü P):** Waschdauer, Spiegelszene, Hüpfhöhe und -zahl, Dankestexte, Jubellautstärke, Sprungkraft, Abklingzeit, Flugsteuerung.
- **Abnahme:** Kein Sprung vor der Wäsche. Danach sind Dreck weg, Rost und Ringkratzer noch da, und mindestens ein neuer Bereich ist nur per Sprung erreichbar. Spiegelszene mit reduzierter Bewegung ruhig.

## 08 · Schranke durchbrechen

- **Was:** Die Schranke am Stadttor ist zu und öffnet nicht mehr selbst. Mit hohem Tempo bricht man durch; sie zerbricht und ein Alarm geht los.
- **Modelle (Opus):** Geschlossene Schranke, Bruchstücke, Alarmleuchte.
- **Regler (Debug-Menü P):** Mindesttempo, Trümmerflug, Alarmdauer und -lautstärke.
- **Abnahme:** Über dem Mindesttempo bricht sie immer. Alarmlicht folgt der Blitzlicht-Option. Ein Sprung umgeht die Schranke nicht.

## 09 · Polizeisperre

- **Was:** Direkt nach dem Alarm riegelt die Polizei die Schranke mit Polizeiautos, Barrikaden und weiteren Einsatzfahrzeugen ab. Der Highway ist danach dauerhaft unerreichbar. Sie kennt den Täter nicht: keine Verfolgung, keine Festnahme.
- **Modelle (Opus):** Polizeiauto, Einsatzwagen, Barrikaden, Absperrband, suchende Animation.
- **Regler (Debug-Menü P):** Eintreffzeit, Fahrzeugzahl, Sirene, Blaulicht, Ratlos-Texte.
- **Abnahme:** Die Sperre ist auch per Sprung dicht, schließt den Spieler nicht ein und bleibt nach dem Laden bestehen. Blaulicht folgt der Blitzlicht-Option.

## 10 · Verbotsschilder

- **Was:** In der Stadt stehen Symbolschilder: „Schrottkisten verboten“, „Schrottplatz verboten“, „Nur saubere Fahrzeuge“, „Nur Luxusfahrzeuge“. Reine Symbole, die Bedeutung ist ohne Text klar.
- **Modelle (Opus):** Vier Schildtypen mit eigenen Piktogrammen.
- **Regler (Debug-Menü P):** Anzahl, Größe, Leuchtstärke.
- **Abnahme:** Alle vier sind vom Motorrad aus bei 1280 × 800 erkennbar.

## 11 · ESC-Menü in Fahrtrichtung

- **Was:** Bugfix: Das ESC-Menü öffnet immer in Fahrtrichtung, unabhängig von der Kameradrehung.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Abstand, Höhe, Einblendzeit.
- **Abnahme:** Mit Menü-Taste am Controller in vier Richtungen, fahrend und stehend, auch bei verdrehter Kamera korrekt.

## 12 · Aufsprung aufs Motorrad

- **Was:** Bugfix: Die Sprunganimation von Figur und Inuit aufs Motorrad läuft sauber von der Standposition bis in den Sitz.
- **Modelle (Opus):** Absprung-, Flug- und Landeposen.
- **Regler (Debug-Menü P):** Sprungdauer, Bogenhöhe, Versatz des Inuit.
- **Abnahme:** Aufsteigen von beiden Seiten ohne Ruckeln, Teleport oder Durchdringung.

## 13 · Highway-Sicht aus der Stadt

- **Was:** Bugfix: Der Highway sieht beim Blick aus der Stadt zurück gleich aus und clippt nicht.
- **Modelle (Opus):** keine; bei Bedarf passende Fernmodelle.
- **Regler (Debug-Menü P):** Sichtweite, Fernmodell-Distanz, Nebelbeginn.
- **Abnahme:** Kein Aufploppen und kein Formwechsel beim Zurückfahren und Kameraschwenk. 60 Bilder/s.

## 14 · Zu langsam für die Schranke

- **Was:** Unter dem Mindesttempo aus 08 hält die Schranke: Das Motorrad prallt ab, die Schranke wackelt, kein Alarm, neuer Anlauf möglich.
- **Modelle (Opus):** keine (Schranke aus 08)
- **Regler (Debug-Menü P):** Rückstoß, Wackeldauer, Aufprallgeräusch.
- **Abnahme:** Knapp unter dem Wert kein Durchkommen, auch nicht durch Schieben oder mehrfaches Anstoßen.

## 15 · Kamera auf dem Motorrad

- **Was:** Die Kamera lässt sich während der Fahrt mit rechtem Stick und Maus bewegen und kehrt ohne Eingabe weich hinter das Motorrad zurück. Die Sperre beim Erdzoom bleibt.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Empfindlichkeit, Winkelgrenzen, Rückstellzeit und -tempo.
- **Abnahme:** Umsehen beeinflusst die Lenkung nicht. Keine Sicht durch Boden oder Wände.

## 16 · Aufzug und Türsteher

- **Was:** Am Aufzug hängt „Nur saubere Fahrzeuge“. Ein Türsteher-Fahrzeug weist das dreckige Motorrad ab. Nach der Wäsche mustert es das Motorrad, stutzt am Kratzer, poliert kurz sein Monokel und rollt das rote Seil weg. Der Aufzug führt zu einer Aussichtsebene mit Landeplätzen.
- **Modelle (Opus):** Aufzug mit Symbolschild, Türsteher-Fahrzeug, rotes Seil, Aussichtsebene.
- **Regler (Debug-Menü P):** Prüfdauer, Fahrtdauer, Aufzugmusik, Texte des Türstehers.
- **Abnahme:** Vor der Wäsche kein Zutritt, danach immer. Hin- und Rückfahrt bleibt man auf dem Motorrad, komplett mit Controller.
