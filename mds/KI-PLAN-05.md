---
tags:
  - ki-auftrag
  - go-home
status: umgesetzt
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 05 · Stadt: Straßennetz, Hub und Flughafen

Rahmen und Stimmung: [[KI-PLAN]]. Ausführung: Opus (Lageplan, Modelle), Sonnet (Wege, Kollision).

Zuerst ein Lageplan: Hub in der Mitte, links Rennarena ([[KI-PLAN-08]]), geradeaus Präsidentenhof ([[KI-PLAN-09]]), dazu Aufzug und Flughafen. Das Gebäude, das heute geradeaus steht, macht dem Hof Platz. Weltdaten-Reihenfolge und Rand-Regel beachten.

## 01 · Breitere Stadt und Hub-Kreuzung (Punkt 9, 14, 27)

- **Was:** Die Stadt wird breiter. In der Mitte liegt ein offener Parkplatz, der zugleich Kreuzung und Hub ist; von dort fährt man die Quests an.
- **Modelle (Opus):** Breitere Straßen, Kreuzung mit Parkbuchten, Markierungen, Wegweiser.
- **Regler (Debug-Menü P):** Stadtbreite, Hubgröße, Anzahl parkender Fahrzeuge.
- **Abnahme:** Jedes Questziel ist vom Hub aus erreichbar und ausgeschildert, Verkehr quert ohne Stau.

## 02 · Straße zum Aufzug (Punkt 28)

- **Was:** Eine klare Straße führt vom Hub zum Aufzug.
- **Modelle (Opus):** Straße, Bordsteine, Laternen, Wegweiser.
- **Regler (Debug-Menü P):** Laternenhelligkeit, Wegweisertext.
- **Abnahme:** Durchgehend befahrbar, keine Hindernisse, Verkehr nutzt sie logisch.

## 03 · Modernes Schild am Fahrzeug (Punkt 29)

- **Was:** Das Schild neben dem Fahrzeug wirkt moderner und steckt nicht im Gebäude.
- **Modelle (Opus):** Neues Leuchtschild.
- **Regler (Debug-Menü P):** Abstand, Höhe, Helligkeit, Text.
- **Abnahme:** Von allen Seiten kein Clipping, Text bei 1280 × 800 lesbar.

## 04 · Umzäunter Flughafen (Punkt 15)

- **Was:** Der gesamte Flughafen ist umzäunt und hat eine Schranke, nicht nur der eine Landeplatz.
- **Modelle (Opus):** Zaunteile, Pfosten, Schranke, Wachhäuschen.
- **Regler (Debug-Menü P):** Öffnungszeit und Tempo der Schranke, Sound.
- **Abnahme:** Kein Durchkommen außer an der Schranke, kein Ruckler beim Passieren (siehe [[KI-PLAN-02]] 01).

## 05 · Verprügelte Schrottfahrzeuge am Aufzug (Punkt 30)

- **Was:** Rechts vom Aufzug stehen in der Ecke vom Türsteher verprügelte Schrottfahrzeuge: verbeult, jammernd, eingeschüchtert.
- **Modelle (Opus):** Verbeulte Varianten mit Pflastern, blauen Augen, hängenden Teilen.
- **Regler (Debug-Menü P):** Anzahl, Zitterstärke, Jammerlaute und Abstand.
- **Abnahme:** Die Ursache ist ohne Text erkennbar (Blick zum Türsteher), nichts blockiert den Weg.
