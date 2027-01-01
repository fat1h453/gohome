---
tags:
  - ki-auftrag
  - go-home
status: 9 Pläne offen
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan · Go Home

Stand 01.01.2027. Vor der Umsetzung den Kontext [[CLAUDE]] lesen. Dieser Plan ist die Übersicht. Die Aufträge stehen in [[KI-PLAN-01]] bis [[KI-PLAN-09]].

## Ergänzungen zum Stand vom 01.01.2027

| Thema | Zuständiger Plan | Prüfschritt |
|---|---|---|
| Erweiterte Grafik | [[KI-PLAN-01]] | Sieben Schalter einzeln testen und nach Neustart kontrollieren |
| Flugzeug, Rücken- und Fußdüsen | [[KI-PLAN-03]] | Übergang von Start über Reiseflug bis zum Ausfall ansehen |
| Selbstopfer und Bruchlandung | [[KI-PLAN-04]] und [[KI-PLAN-06]] | Abwehr, Einschlag, Landung und Ton zusammen prüfen |
| Helle Trümmer im All | [[KI-PLAN-05]] | Triebwerk und Rumpfstück beim Vorbeiflug vergleichen |
| Stadtspiegel und Waschstraße | [[KI-PLAN-08]] | Vergleichsbild auch bei ausgeschalteten Spiegelungen prüfen |
| Laufende Dachparty | [[KI-PLAN-09]] | Unter dem Deck warten, auf- und abfahren, erneut einsteigen |

Die Nachträge präzisieren die ursprünglichen Aufträge. Die Abnahme in Unity bleibt offen. Einstellungen stehen in [[Debugmenu]], Prüfgrenzen in [[BUGFIXES]].

## Ausführung

- Logik und Abläufe: Sonnet (Sonnet 5.6)
- Komplexe Konzipierungen: an Opus (Opus 5.6) übergeben
- Modelle und Modellierung: Opus (Opus 5.6), Blender headless über den Blender-MCP
- Reihenfolge: Je Plan in Nummernfolge. Plan 03 vor 04 (gleiches Flugzeugmodell).
- **Delegation:** Jeder KI-Plan wird einzeln umgesetzt. Aufträge mit Opus-Anteil gehen an Opus-Agenten (`model: opus`); Modelle an `blender-opus`.

## Aufträge

| Nr. | Plan | Abschnitte | Ausführung |
|---|---|---|---|
| 01 | [[KI-PLAN-01]] | Chareditor, Menüs und Optionsmenü | Opus, Sonnet |
| 02 | [[KI-PLAN-02]] | Roboterkörper und Werkzeuge | Opus, Sonnet |
| 03 | [[KI-PLAN-03]] | Flugzeug und Roboter im Flug | Opus, Sonnet |
| 04 | [[KI-PLAN-04]] | Bruchlandung und Erde | Opus, Sonnet |
| 05 | [[KI-PLAN-05]] | Intro, Weltall und Sequenzen | Opus, Sonnet |
| 06 | [[KI-PLAN-06]] | Sound beim Alienangriff | Sonnet |
| 07 | [[KI-PLAN-07]] | Schrottplatz: Übergang und Ambiente | Opus, Sonnet |
| 08 | [[KI-PLAN-08]] | Stadt: Spiegel und Vorher-Nachher | Opus, Sonnet |
| 09 | [[KI-PLAN-09]] | Stadt: Party über dem Aufzug | Opus, Sonnet |

## Rahmen

- Keine neuen Pflichteingaben ohne Controller-Belegung. Optionen für Blitzlicht und reduzierte Bewegung gelten weiter.
- Frühere Funktionen bleiben, soweit dieser Plan sie nicht ändert.
- Alle neuen Werte, Zeiten, Effekte, Lautstärken und englischen Texte sind im Debug-Menü P einstellbar und in [[Debugmenu]] beschrieben.
- Bestehende Speicherstände bleiben gültig. Gespeichert wird nur am Speicherterminal.

## Stimmung der Orte (Leitkonzept)

Gilt für jeden Auftrag, der einen dieser Orte berührt: Modelle, Farben, Licht, Wetter, Sound, Musik, Bewegung, Verhalten und Texte. Beide Orte sind klar gegensätzlich.

- **Schrottplatz:** depressiv, verlassen, traurig, trist, verzweifelt. Die Emotion muss ankommen: Man fühlt sich bedrückt.
- **Stadt:** glamourös, teuer, luxuriös, stolz, prollig, arrogant, ignorant, sorglos, wohlhabend, modern, geregelt, sauber, fortschrittlich, geschäftig (Business), lebhaft, belebt, voller Touristen, geschützt. Das muss in jeder Hinsicht transportiert werden.
- **Gegensatz:** Zwei-Klassen-Gesellschaft. Wer vom Schrottplatz kommt, wird in der Stadt nicht akzeptiert und vergisst seine Herkunft nicht ([[KI-PLAN-08]] 04).
- **Abnahme:** Bilder und Tonaufnahme beider Orte nebeneinander bei 1280 × 800: Die Stimmung ist ohne Erklärung erkennbar.



