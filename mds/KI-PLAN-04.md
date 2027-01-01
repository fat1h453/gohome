---
tags:
  - ki-auftrag
  - go-home
status: umgesetzt
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 04 · Fahren: Kamera, Boden und Körper

Rahmen und Stimmung: [[KI-PLAN]]. Ausführung: Sonnet (Code), Opus (Posen und Räder).

## 01 · Kamera invertieren beim Fahren (Punkt 20)

- **Was:** Die Kamera ist beim Fahren invertiert und verwirrt. Standard: wie zu Fuß. Optionsschalter „Invert Drive Camera“ für die Fahrkamera.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Schalter auch im Debug-Menü, Empfindlichkeit beim Fahren.
- **Abnahme:** Schalter mit Controller bedienbar, wirkt sofort, bleibt nach Neustart (neuer Optionsschlüssel, vorhandene unverändert).

## 02 · Kamerawackeln (Punkt 21)

- **Was:** Die Kamera wackelt leicht beim Fahren und stärker, wenn das Bike wegen Defekten vibriert.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Stärke und Frequenz Fahrt und Defekt, Abhängigkeit vom Tempo.
- **Abnahme:** Wackeln folgt Tempo und Defekt, im Stand ohne Defekt ruhig. Reduzierte Bewegung schaltet es ab.

## 03 · Rückwärtsgang ohne Clipping (Punkt 22)

- **Was:** Beim Rückwärtsfahren steckt der Char im Bike. Pose korrigieren.
- **Modelle (Opus):** Rückwärts-Pose des Chars (Blick über die Schulter, Beine neben dem Bike).
- **Regler (Debug-Menü P):** Sitzhöhe und Beinabstand rückwärts.
- **Abnahme:** Rückwärts geradeaus und in Kurven, von allen Seiten: keine Durchdringung, mit und ohne Gepäck.

## 04 · Reifen nach dem Sprung (Punkt 19)

- **Was:** Nach Sprung und Landung dürfen die Reifen beim Weiterfahren nicht in den Boden sinken.
- **Modelle (Opus):** keine, außer Federung braucht eigene Teile.
- **Regler (Debug-Menü P):** Federweg, Landedauer.
- **Abnahme:** Sprünge auf eben, Rampe, Bordstein: Reifen stehen danach bündig auf dem Boden.

## 05 · Fahrzeuge bündig am Boden (Punkt 24)

- **Was:** Fahrzeuge fahren gekippt und liegen nicht bündig auf. Alle Fahrzeuge folgen mit allen Rädern der Bodenneigung.
- **Modelle (Opus):** Nur falls Ursprung oder Radhöhen in den Modellen falsch sind.
- **Regler (Debug-Menü P):** Anpasstempo der Neigung, größte Neigung.
- **Abnahme:** Alle Fahrzeugtypen auf eben, an Kanten und Steigungen: kein Rad schwebt oder versinkt.
