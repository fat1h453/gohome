---
tags:
  - ki-auftrag
  - go-home
status: offen
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 08 · Stadt: Spiegel und Vorher-Nachher

Teil von [[KI-PLAN]]. Stand 01.01.2027. Vor der Umsetzung [[CLAUDE]] lesen. Leitkonzept „Stimmung der Orte“ gilt.

## 01 · Echte Spiegel

- **Was:** Die Spiegel der Stadt spiegeln wirklich: Charakter, Inuit, Bike, Fahrzeuge und Umgebung, live und seitenrichtig.
- **Modelle (Opus):** Nur falls nötig: Spiegelflächen und Rahmen anpassen.
- **Regler (Debug-Menü P):** Auflösung der Spiegelung, Bildrate, Sichtweite, Helligkeit, Ein/Aus.
- **Abnahme:** Bewegungen sind im Spiegel synchron sichtbar, auch die per `Graphics.DrawMesh` gezeichneten Modelle und der eigene Regen ([[KI-PLAN-07]] 03). Bei 1280 × 800 mit 60 Bildern/s.

## 02 · Foto-Bot und Vergleich in der Waschstraße

- **Was:** Vor Beginn der Reinigung macht ein fliegender Foto-Bot ein Foto. Nach der Wäsche stehen Foto (vorher) und echter Spiegel (nachher) nebeneinander. Die Kamera hält diesen Vergleichswinkel, bis der Spieler weiterfährt.
- **Modelle (Opus):** Fliegender Foto-Bot (Schweben, Auslösen, Blitz), Fotoständer neben dem Spiegel.
- **Regler (Debug-Menü P):** Anflugzeit, Blitzstärke, Auslöseton, Kamerawinkel und -abstand des Vergleichs, Fotogröße.
- **Abnahme:** Foto zeigt den echten Zustand vor der Wäsche. Kamera bleibt ohne Zeitlimit stehen und löst sich erst beim Gasgeben mit dem Controller. Blitz beachtet die Blitzlicht-Option.

## 03 · Collagen auf dem Ausstellungspodest

- **Was:** Der Foto-Bot macht aus beiden Bildern eine Vorher-Nachher-Collage und stellt sie als Werbung auf das Podest vor der Waschstraße. Daneben stehen Collagen anderer Luxusfahrzeuge, nicht nur Autos. Deren Witz: vorher schon sauber, nachher genauso sauber.
- **Modelle (Opus):** Podest, Bilderrahmen, Bilder verschiedener Luxusfahrzeuge (z. B. Limousine, Sportwagen, Motorrad, Jacht, Hubschrauber, Lastwagen).
- **Regler (Debug-Menü P):** Anzahl der Collagen, Aufstelltempo, Podestposition, englische Bildunterschriften.
- **Abnahme:** Eigene Collage zeigt deutlich den Unterschied, alle anderen keinen. Bei 1280 × 800 aus der Fahrsicht erkennbar.

## 04 · Vergleichsbild als Erinnerung an die Herkunft

**Frühere Vorgabe.** Der folgende Abschnitt beschreibt den ursprünglichen Auftrag. Für die aktuelle Abnahme gilt der Nachtrag zur Waschstraße.

- **Was:** Zwei-Klassen-Gesellschaft: Das eigene Vergleichsbild erinnert den Spieler jederzeit daran, woher er kommt. Ein kleiner Abzug klebt nach der Wäsche sichtbar am Motorrad, die große Collage bleibt in der Stadt und erscheint auf Werbeflächen. Die Reichen reagieren darauf herablassend und ablehnend.
- **Modelle (Opus):** Kleiner Foto-Abzug am Motorrad, Werbeflächen mit Bildfeld, Blick- und Abwendgesten der Fahrzeuge.
- **Regler (Debug-Menü P):** Abzug Ein/Aus und Größe, Anzahl Werbeflächen, Häufigkeit der Reaktionen, englische Kommentare.
- **Abnahme:** Nach der Wäsche ist das Bild beim Fahren und zu Fuß immer am Bike sichtbar, ohne die Sicht zu stören (1280 × 800).

## Nachtrag · Waschstraße und Spiegelqualität

Die große Collage bleibt am Werbepodest. Am Bike selbst hängt im aktuellen Paket kein Foto. Im Vergleich hält der Bot den Vorherabzug neben den Handspiegel. Erst erneutes Gasgeben beendet den Vergleich.

**Abnahme.** Mit schmutzigem Bike in die Waschstraße fahren. Auch mit deaktivierten Live mirrors muss der Bot das eigene schmutzige Bike vor der ersten Bürste und das saubere vor der Ausfahrt erfassen. Am Ausgang müssen Foto und Spiegel frei sichtbar sein. Gas loslassen und erneut drücken. Auf dem ersten Podest links Schmutz, rechts frischen Lack prüfen. Am Terminal speichern und nach dem Laden erneut vergleichen. Bei den Luxusfahrzeugen sind identische Bildhälften beabsichtigt. Beim Weiterfahren zum Aufzug ist die laufende Party aus [[KI-PLAN-09]] schon unten zu hören.
