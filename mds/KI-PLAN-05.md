---
tags:
  - ki-auftrag
  - go-home
status: offen
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 05 · Intro, Weltall und Sequenzen

Teil von [[KI-PLAN]]. Stand 01.01.2027. Vor der Umsetzung [[CLAUDE]] lesen.

## 01 · Planeten im Weltall schärfer

- **Was:** Bugfix: Die Planeten im Weltall sind unscharf, insbesondere die Erde. Sie werden scharf dargestellt.
- **Modelle (Opus):** Nur falls nötig: Texturen der Erde und Planeten in besserer Auflösung.
- **Regler (Debug-Menü P):** Texturauflösung, Schärfe, Detailstufe der Erde.
- **Abnahme:** Erde im Intro bei 1280 × 800 scharf, ohne Artefakte, bei 60 Bildern/s.

## 02 · Videosequenzen im Debug-Menü abspielbar

- **Was:** Bugfix: Jede Videosequenz ist im Debug-Menü jederzeit abspielbar. Das Intro funktioniert bisher nicht.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Je ein Abspielknopf pro Sequenz.
- **Abnahme:** Jede Sequenz startet per Knopf, auch das Intro. Abbruch mit Controller möglich, bei 1280 × 800 geprüft.

## 03 · Volleres Weltall im Intro

- **Was:** Das Weltall im Intro ist voller: mehr zufällige Planeten, Kometen, Sterne, Weltraummüll, Monde, Saturn, Mars und Venus.
- **Modelle (Opus):** Saturn, Mars, Venus, Mond, Komet, Weltraummüll-Stücke.
- **Regler (Debug-Menü P):** Anzahl je Objekttyp, Zufallssamen, Größe, Sternendichte.
- **Abnahme:** Alle Objekttypen erkennbar, bei jedem Start sichtbar anders. Bei 1280 × 800 mit 60 Bildern/s geprüft.

## 04 · Ruhige Sequenzen ohne Portraitzooms

- **Was:** Betrifft die Drachenrettung, alle Sequenzen ab dem Cell-Launch und den Cell-Drop auf den Schrottplatz. Keine Zooms auf Spieler oder Inuit und generell keine Portraitzooms mehr. Stattdessen einfach und atmosphärisch (Semi-Cozy): ruhige Kamera mit Abstand, Stimmung über Licht, Wetter und Ton. Handlung und Ablauf bleiben.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Kameraabstand, Kamerahöhe, Nachführtempo, Überblendzeit, Lautstärke der Umgebung je Sequenz.
- **Abnahme:** Jede genannte Sequenz läuft ohne Nahaufnahme eines Gesichts oder Oberkörpers durch; Bildfolge bei 1280 × 800 geprüft. Abbruch und Fortsetzen mit Controller wie bisher, reduzierte Bewegung wird beachtet.

## Nachtrag · Vorbeifliegende Trümmer

Die beiden hellen Objekte im Orbit wurden neu modelliert. Beim Triebwerk `skyTurbine` sind Einlauflippe, Innenkanal und Schaufelrad getrennt erkennbar. Das gewölbte Rumpfteil `skyFragment` trägt ein eingefasstes Bullauge, Nieten und Rippen. Die Außenkontur ist feiner abgestuft, die Flächen behalten die für das Spiel typischen Facetten.

**Abnahme.** Unter **P → Intro Flight → Calm flight** den Vorbeiflug ansehen. **Space debris** zum Gegencheck auf 0 stellen und anschließend den Standardwert 12 wiederherstellen. Kometen und Hauptflugzeug separat beurteilen. **Final hit** zeigt den Übergang zur Schutzpose aus [[KI-PLAN-04]].
