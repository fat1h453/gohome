---
tags:
  - ki-auftrag
  - go-home
status: umgesetzt
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 03 · Blicke und Mimik beim Fahren

Rahmen und Stimmung: [[KI-PLAN]]. Ausführung: Sonnet (Logik), Opus (Augen und Lider).

## 01 · Blick in den Spiegel (Punkt 6)

- **Was:** Schaut man auf einen Spiegel, sehen Char, Inuit und Bike oft nicht in die Blickrichtung. Alle drei folgen zuverlässig.
- **Modelle (Opus):** keine, außer Augen oder Hals reichen im Bereich nicht.
- **Regler (Debug-Menü P):** Blickgeschwindigkeit, größter Kopfwinkel, Reichweite zum Spiegel.
- **Abnahme:** An jedem Spiegel, aus beiden Richtungen, stehend und fahrend: alle drei schauen richtig. Rechter Stick steuert den Blick.

## 02 · Sauberkeit macht arrogant (Punkt 7)

- **Was:** Je sauberer das Bike, desto arroganter sein Blick, wie bei den arroganten Autos (halb gesenkte Lider, gehobene Schnauze). Stufenlos.
- **Modelle (Opus):** Lid- und Blickstellungen des Bikes in Stufen oder als Überblendung.
- **Regler (Debug-Menü P):** Lidstellung und Kopfhöhe bei schmutzig und sauber, Schwellen, Überblendzeit.
- **Abnahme:** Drei Sauberkeitsstufen sind im Bild klar unterscheidbar.

## 03 · Blick des Inuit friert ein (Punkt 23)

- **Was:** Der Blick des Inuit bleibt beim Fahren manchmal nach rechts stehen. Ursache beheben, Blick kehrt immer zurück.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Rückkehrzeit, längste Blickdauer zur Seite.
- **Abnahme:** 10 Minuten Fahren mit Kurven, Spiegeln und Pausen: kein Einfrieren. Prüfung im Code für die Ursache.
