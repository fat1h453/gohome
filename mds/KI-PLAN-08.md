---
tags:
  - ki-auftrag
  - go-home
status: umgesetzt, ArenaCheck bestanden, Geräteabnahme offen
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 08 · Rennarena

Rahmen und Stimmung: [[KI-PLAN]]. Ausführung: Opus (Konzept, Modelle, Renn-KI), Sonnet (Ablauf).

Nach [[KI-PLAN-05]] und [[KI-PLAN-07]] umsetzen (Straße und Sprung).

## 01 · Arena und Türsteher (Punkt 33)

- **Was:** Große Rennarena links der Stadt, Straße vom Hub dorthin. Der Türsteher lässt nur springende Fahrzeuge ein: Man muss vor ihm einmal springen.
- **Modelle (Opus):** Arena mit Piste, Tribünen, Boxen, Tor, Türsteher.
- **Regler (Debug-Menü P):** Prüfabstand des Türstehers, Torzeit, Texte, Publikumslautstärke.
- **Abnahme:** Ohne Sprung abgewiesen, mit Sprung eingelassen, nur mit Controller.

## 02 · Boxen und Startbox (Punkt 34, 35)

- **Was:** Rennfahrzeuge stehen bereits in ihren Boxen, alle belegt bis auf die des Bikes. Das Rennen beginnt erst, wenn das Bike in seiner Startbox steht.
- **Modelle (Opus):** Rennfahrzeuge (arrogant), Boxenschilder, freie Startbox mit Markierung.
- **Regler (Debug-Menü P):** Anzahl Gegner, Größe der Startzone, Wartezeit.
- **Abnahme:** Kein Start außerhalb der Box; freie Box ist sofort erkennbar.

## 03 · Countdown und Renn-Drohne (Punkt 36)

- **Was:** Signale und Texte zählen „3… 2… 1…“, dann schießt eine Drohne an der Startlinie mit der Signalpistole nach oben.
- **Modelle (Opus):** Drohne mit Signalpistole, Leuchtkugel, Startampel.
- **Regler (Debug-Menü P):** Countdown-Abstand, Texte, Pieptöne, Schuss, Leuchtdauer, Blitz.
- **Abnahme:** Niemand fährt vor dem Schuss, auch der Spieler nicht; Blitzoption wirkt.

## 04 · Rennen im Dreck (Punkt 37, 38, 39)

- **Was:** Auf der Piste liegen Pfützen und Dreck. Die eitlen Gegner weichen aus, nehmen Umwege, blockieren sich und bauen Unfälle. Dem Bike ist Dreck egal, deshalb gewinnt man, wird dabei aber wieder schmutzig.
- **Modelle (Opus):** Pfützen, Schlamm, Spritzer, Ausweich-, Ekel- und Unfallposen.
- **Regler (Debug-Menü P):** Rundenzahl, Gegnertempo, Ausweichradius, Unfallhäufigkeit, Verschmutzung je Pfütze.
- **Abnahme:** Wer durch den Dreck fährt, gewinnt verlässlich; wer ausweicht, kann verlieren. Nach Niederlage neu startbar. Sauberkeit sinkt sichtbar, 60 Bilder/s.
