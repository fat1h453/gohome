---
tags:
  - ki-auftrag
  - go-home
status: 01 bis 09 spielbar, Abnahme siehe BUGFIXES
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan · Go Home

Stand 01.01.2027. Vor der Umsetzung den Kontext [[CLAUDE]] lesen. Dieser Plan ist die Übersicht. Die Aufträge stehen in [[KI-PLAN-01]] bis [[KI-PLAN-09]].

## Ausführung

- Logik und Abläufe: Sonnet (Sonnet 5.6)
- Komplexe Konzipierungen: an Opus (Opus 5.6) übergeben
- Modelle und Modellierung: Opus (Opus 5.6), Blender headless über den Blender-MCP
- Reihenfolge: 01 bis 04 sind unabhängig. Dann 05 → 06 → 07 → 08 → 09 (Straßen, Leben, Sprung, Rennen, Status).
- **Delegation:** Jeder KI-Plan wird einzeln umgesetzt. Aufträge mit Opus-Anteil gehen an Opus-Agenten (`model: opus`); Modelle an `blender-opus`.

## Aufträge

| Nr. | Plan | Punkte | Ausführung |
|---|---|---|---|
| 01 | [[KI-PLAN-01]] | Intro: Opfer des Roboters und Biomplanet (1, 2) | Opus, Sonnet |
| 02 | [[KI-PLAN-02]] | Stadt: Ruckler, Spiegel und Bilder (3 bis 5) | Sonnet, Opus |
| 03 | [[KI-PLAN-03]] | Blicke und Mimik beim Fahren (6, 7, 23) | Sonnet, Opus |
| 04 | [[KI-PLAN-04]] | Fahren: Kamera, Boden und Körper (19 bis 22, 24) | Sonnet, Opus |
| 05 | [[KI-PLAN-05]] | Stadt: Straßennetz, Hub und Flughafen (9, 14, 15, 27 bis 30) | Opus, Sonnet |
| 06 | [[KI-PLAN-06]] | Stadt: Leben und POIs (8 bis 13, 25, 26) | Sonnet, Opus |
| 07 | [[KI-PLAN-07]] | Party, Rich Girl und erster Sprung (16 bis 18, 31, 32) | Opus, Sonnet |
| 08 | [[KI-PLAN-08]] | Rennarena (33 bis 39) | Opus, Sonnet |
| 09 | [[KI-PLAN-09]] | Sieg, Status und Präsidentenhof (40 bis 47) | Opus, Sonnet |

## Rahmen

- Keine neuen Pflichteingaben ohne Controller-Belegung. Optionen für Blitzlicht und reduzierte Bewegung gelten weiter.
- Frühere Funktionen bleiben, soweit dieser Plan sie nicht ändert.
- Spielwelt ohne erklärende Schrift. Wegweiser, Blicke, Bewegung, Licht und Bildzeichen vermitteln die Handlung. Formen weich und detailreich, Stimmung lebhaft und gemütlich. Kollisionen samt Kamera prüfen. Technische Einstellungen in [[Debugmenu]].
- Bestehende Speicherstände bleiben gültig. Gespeichert wird nur am Speicherterminal.

## Stimmung der Orte (Leitkonzept)

Gilt für jeden Auftrag, der einen dieser Orte berührt: Modelle, Farben, Licht, Wetter, Sound, Musik, Bewegung, Verhalten und Texte. Beide Orte sind klar gegensätzlich.

- **Schrottplatz:** depressiv, verlassen, traurig, trist, verzweifelt. Die Emotion muss ankommen: Man fühlt sich bedrückt.
- **Stadt:** glamourös, teuer, luxuriös, stolz, prollig, arrogant, ignorant, sorglos, wohlhabend, modern, geregelt, sauber, fortschrittlich, geschäftig (Business), lebhaft, belebt, voller Touristen, geschützt. Das muss in jeder Hinsicht transportiert werden.
- **Gegensatz:** Zwei-Klassen-Gesellschaft. Wer vom Schrottplatz kommt, wird in der Stadt nicht akzeptiert und vergisst seine Herkunft nicht (bis zum Rennsieg, [[KI-PLAN-09]]).
- **Abnahme:** Bilder und Tonaufnahme beider Orte nebeneinander bei 1280 × 800: Die Stimmung ist ohne Erklärung erkennbar.



