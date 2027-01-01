---
tags:
  - ki-auftrag
  - go-home
status: offen
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 02 · Roboterkörper und Werkzeuge

Teil von [[KI-PLAN]]. Stand 01.01.2027. Vor der Umsetzung [[CLAUDE]] lesen.

## 01 · Hände beim Frisieren und Bartschneiden

- **Was:** Beim Frisieren und Bartschneiden arbeiten die Hände seitlicher, sodass alle Arbeitsgeräte erkennbar sind. Kein Clipping durch den Roboterkörper o. Ä.
- **Modelle (Opus):** Angepasste Handposen bzw. Armhaltung, falls die Winkel allein nicht reichen.
- **Regler (Debug-Menü P):** Handwinkel je Gerät, Seitenversatz, Armdrehung, Live-Vorschau.
- **Abnahme:** Jedes Gerät in der Bildfolge frontal und seitlich erkennbar. Kein Clipping an Körper und Kopf. Mit Controller bei 1280 × 800 geprüft.

## 02 · Arm beim Schlagen gegen Würfel

- **Was:** Bugfix: Der Charakterarm verdreht sich beim Schlagen gegen den Würfel. Der Arm richtet sich auf den Würfel aus.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Ausrichtungswinkel, Drehkorrektur, Schlagweg.
- **Abnahme:** Bildfolge des Schlags zeigt die Faust in Trefferrichtung, ohne Verdrehung. Mit Controller bei 1280 × 800 geprüft.

## 03 · Monitordrehung ohne Halsclipping

- **Was:** Bugfix: Beim Drehen des Monitors clippt der Roboter durch den Hals. Die Lösung funktioniert auch bei geänderten Debug-Werten.
- **Modelle (Opus):** Nur falls nötig: Halsgeometrie bzw. Monitorachse.
- **Regler (Debug-Menü P):** Drehwinkel min/max, Drehpunkt, Halsabstand, Drehtempo.
- **Abnahme:** Monitor dreht voll nach links und rechts ohne Clipping. Extremwerte im Debug-Menü P geprüft. Mit Controller bei 1280 × 800.

## 04 · Armdruck auf den Flugzeugbutton ohne Brustclipping

- **Was:** Bugfix: Beim Drücken des Flugzeugbuttons clippt der Roboterarm durch die Brust. Die Lösung funktioniert auch bei geänderten Debug-Werten.
- **Modelle (Opus):** Drückpose mit Abstand zur Brust.
- **Regler (Debug-Menü P):** Armwinkel der Drückpose, Reichweite, Brustabstand, Drücktiefe.
- **Abnahme:** Bildfolge des Drückens von vorne und seitlich ohne Clipping. Extremwerte im Debug-Menü P geprüft. Mit Controller bei 1280 × 800.

