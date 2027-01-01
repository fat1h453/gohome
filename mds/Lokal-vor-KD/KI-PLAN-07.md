---
tags:
  - ki-auftrag
  - go-home
status: offen
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 07 · Schrottplatz: Übergang und Ambiente

Teil von [[KI-PLAN]]. Stand 01.01.2027. Vor der Umsetzung [[CLAUDE]] lesen. Kamera der Sequenzen: [[KI-PLAN-05]] Abschnitt 04.

## 01 · Fließender Übergang vom Intro ins Gameplay

- **Was:** Die Schrottplatz-Introsequenz geht ohne Schnitt oder Sprung ins Gameplay über. Die Welt sieht in beiden gleich aus: gleicher Regen, gleiches Colorgrading, gleiches Licht. Gebäude, die es nur im Intro gibt, entfallen.
- **Modelle (Opus):** keine neuen; Intro nutzt die Gameplay-Welt.
- **Regler (Debug-Menü P):** Dauer der Kameraübergabe, Regenstärke, Colorgrading (ein gemeinsamer Satz für Intro und Gameplay).
- **Abnahme:** Letztes Introbild und erstes Gameplaybild bei 1280 × 800 nebeneinander: gleiche Gebäude, Wetter und Farben. Steuerung per Controller sofort nach der Übergabe.

## 02 · Ambiente bis zur Schranke

- **Was:** Colorgrading, Wetter, Musik und Umgebungsklang des Schrottplatzes bleiben, bis die Schranke durchbrochen ist. Erst dann wechselt die Welt zur Stadt.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Überblendzeit für Farben, Wetter und Musik beim Durchbruch, Lautstärken.
- **Abnahme:** Bis direkt vor der Schranke kein Stadtanteil in Bild und Ton; der Wechsel startet mit dem Durchbruch, auch nach Laden eines Spielstands richtig.

## 03 · Schrottplatz haftet an Charakter, Inuit und Bike

- **Was:** Nach der Schranke behalten Charakter, Inuit und Motorrad das Schrottplatz-Colorgrading und einen gezielten Regen, der nur auf sie fällt. Die Stadt um sie herum bleibt hell und trocken.
- **Modelle (Opus):** Nur falls nötig: kleine Regenwolke und Tropfeneffekte.
- **Regler (Debug-Menü P):** Stärke des Gradings auf den Figuren, Regenradius, Tropfenmenge, Regenlautstärke, Ein/Aus.
- **Abnahme:** In der ganzen Stadt, auch in Innenräumen, sind die drei erkennbar trist und nass, Umgebung und Fahrzeuge daneben nicht. Bei 1280 × 800 mit 60 Bildern/s.
