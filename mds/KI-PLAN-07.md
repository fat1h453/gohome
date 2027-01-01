---
tags:
  - ki-auftrag
  - go-home
status: umgesetzt, FernHolo.Party bestanden
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 07 · Party, Rich Girl und erster Sprung

Rahmen und Stimmung: [[KI-PLAN]]. Ausführung: Opus (Inszenierung, Modelle), Sonnet (Ablauf).

## 01 · Getränke als Benzinkanister (Punkt 16)

- **Was:** Die Partygetränke sehen wie Benzinkanister aus, vor allem die Champagnerflasche (edler Kanister mit knallendem Verschluss).
- **Modelle (Opus):** Champagnerkanister, Gläser und kleine Kanister.
- **Regler (Debug-Menü P):** Knallstärke, Spritzmenge, Sound.
- **Abnahme:** Kein normales Glas-Flaschenbild mehr; der Knall spritzt Benzin.

## 02 · Hochnäsiges Rich Girl (Punkt 31)

- **Was:** Rich Girl schaut weniger begeistert, eher hochnäsig.
- **Modelle (Opus):** Lider halb gesenkt, Kopf angehoben, knappes Lächeln.
- **Regler (Debug-Menü P):** Lidstellung, Kopfwinkel.
- **Abnahme:** In der Nahaufnahme klar überheblich, nicht fröhlich.

## 03 · Streichel-Kamera und Augen des Bikes (Punkt 17)

- **Was:** Die Kamera filmt seitlich, sodass das Streicheln der Scheibenwischer sichtbar ist. Bei der Berührung reißt das Bike die Augen auf.
- **Modelle (Opus):** Wischer-Streicheln, aufgerissene Augen.
- **Regler (Debug-Menü P):** Kameraabstand, Höhe, Winkel, Streicheldauer, Augengröße.
- **Abnahme:** Berührungspunkt und Augen gleichzeitig im Bild bei 1280 × 800, kein Objekt verdeckt.

## 04 · Sprung erst durch Rich Girl und Champagner (Punkt 18, 32)

- **Was:** Das Bike springt nicht mehr nach der Waschstraße auf, sondern während Rich Girl es streichelt. Nach dem Champagnerknall ist es etwas sauberer (bereits umgesetzt) und kann ab dann selbst springen; damit erreicht es die Rennarena.
- **Modelle (Opus):** Aufsprung-Reaktion beim Streicheln.
- **Regler (Debug-Menü P):** Zeitpunkt und Höhe des Aufsprungs, Sprungkraft, Controller-Belegung Sprung.
- **Abnahme:** Vor der Sequenz kein Sprung möglich, danach per Controller. Bestehende Speicherstände mit Sprungfähigkeit behalten sie.
