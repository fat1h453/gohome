---
tags:
  - ki-auftrag
  - go-home
status: Spielablauf umgesetzt, visuelle und Hardware-Abnahme offen
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 09 · Sieg, Status und Präsidentenhof

Rahmen und Stimmung: [[KI-PLAN]]. Ausführung: Opus (Inszenierung, Modelle), Sonnet (Zustände, Speicherstand).

Nach [[KI-PLAN-08]] umsetzen. Der neue Status wird im Speicherstand ergänzt; alte Stände laden ohne ihn.

## 01 · Siegerehrung (Punkt 40)

- **Was:** Das Bike wird gekrönt und ausgezeichnet, alle springen auf, weibliche Fahrzeuge verlieben sich.
- **Modelle (Opus):** Podest, Krone, Pokal, Schleife, Jubelsprünge, Konfetti.
- **Regler (Debug-Menü P):** Dauer, Kamera, Fanfare, Jubel, Texte.
- **Abnahme:** Sequenz läuft nach jedem ersten Sieg vollständig, mit Controller überspringbar.

## 02 · Spezialwäsche (Punkt 41)

- **Was:** Danach bekommt das Bike eine Spezialwäsche, glänzt und blinkt und ist viel sauberer als alle anderen: der Arroganteste. Char und Inuit behalten den tristen Look.
- **Modelle (Opus):** Wäsche-Aufbau, Glanzsterne, arrogantester Blick (Stufe über [[KI-PLAN-03]] 02).
- **Regler (Debug-Menü P):** Waschdauer, Glanzstärke, Funkeltakt, Sounds.
- **Abnahme:** Klarer Vorher-Nachher-Gegensatz zu Char, Inuit und anderen Fahrzeugen.

## 03 · Bewunderung in der Stadt (Punkt 42)

- **Was:** Ab jetzt begeistert das Bike alle: NPCs starren und bewundern es in der Nähe, weibliche Fahrzeuge spielen verrückt, Herzchen erscheinen.
- **Modelle (Opus):** Herzchen-Symbole, Bewunder-Posen.
- **Regler (Debug-Menü P):** Reichweite, Herzchengröße und -rate, Reaktionsdauer, Laute.
- **Abnahme:** Reaktion beginnt und endet mit der Nähe, Verkehr bleibt nicht stecken, 60 Bilder/s.

## 04 · Präsidentenhof und Wachen (Punkt 43, 44)

- **Was:** Vom Hub geradeaus liegt der Präsidentenhof (an der Stelle des heutigen Gebäudes). Nur mit dem neuen Status darf das Bike hin. Schwer bewaffnete Security-Fahrzeuge bewachen ihn.
- **Modelle (Opus):** Palast, Tor, Zaun, Springbrunnen, gepanzerte Wachfahrzeuge mit Waffen.
- **Regler (Debug-Menü P):** Anzahl Wachen, Prüfabstand, Torzeit, Warntexte.
- **Abnahme:** Ohne Status abgewiesen, mit Status geöffnet; Weg nur durch das Tor.

## 05 · Verrat und Einfahrt (Punkt 45, 46, 47)

- **Was:** Rein darf nur das Bike ohne Char und Inuit, die noch nach Schrottplatz aussehen. Das Bike macht auf der Stelle einen Wheelie, wirft beide ab, verrät sie und fährt allein in den Hof. Char und Inuit sind wieder zu Fuß.
- **Modelle (Opus):** Wheelie im Stand, Abwurf und Aufprall von Char und Inuit, verletzte Blicke, Abfahrt.
- **Regler (Debug-Menü P):** Wheelie-Höhe und -Dauer, Abwurfweite, Kamera, Sounds.
- **Abnahme:** Sequenz ohne Clipping; danach Char zu Fuß voll mit Controller steuerbar, kein Softlock, Laden eines Spielstands stellt einen gültigen Zustand her.

## 06 · Fotoshooting mit dem Präsidenten (Nachtrag zu Punkt 47)

- **Was:** Das Bike bleibt vorerst im Präsidentenhof und macht Star-Fotoshootings mit dem Präsidenten. Es kehrt in dieser Etappe nicht zu Char und Inuit zurück; die weitere Logik folgt später.
- **Modelle (Opus):** Präsidentenfahrzeug, Fotografen-Bots mit Blitz, roter Teppich, Posen von Bike und Präsident.
- **Regler (Debug-Menü P):** Posendauer, Blitztakt und -helligkeit, Anzahl Fotografen, Auslöser- und Jubelsounds, Texte.
- **Abnahme:** Durch das Tor oder den Zaun ist das Shooting zu sehen, es wirkt nicht wie eine sinnlose Schleife (wechselnde Posen und Pausen). Blitzoption wirkt. Char bleibt zu Fuß voll spielbar, auch nach dem Laden eines Spielstands.
