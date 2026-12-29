# KI-Plan für das Unity-Spiel Go Home

Lies vor der Umsetzung die Kontextdatei CLAUDE.md. Ignoriere den Android-Build. Das Spiel soll für Steam Deck verifizierbar sein.

## 1. Gesamte Karte neu gestalten

Modelliere die gesamte Karte neu. Dazu gehören das Terrain aller Biome, die Weltitems und die Umgebungsobjekte. Die neuen Modelle sollen zum gemütlichen, retro-futuristischen Stil der bereits überarbeiteten Figuren und Tiere passen.

Erfasse vor dem Umbau die vorhandenen Modelle und ihre Verwendung. Unterscheide Weltmodelle von den bereits neu modellierten oder ausdrücklich ausgenommenen Assets.

## 2. Bestehende Modelle erhalten

Von der Neugestaltung ausgenommen sind alle heute bereits neu modellierten Inhalte sowie insbesondere

- Spielfigur und andere Charaktere
- Tiere
- Roboter
- Autos
- Ausrüstung und alle weiteren Modelle der Spielfigur, etwa Jump Boots und CO2-Rucksack

Verwende diese Modelle weiter. Bei Weltitems gilt die Neugestaltung nur für Modelle, die nicht zur ausgenommenen Figuren-Ausrüstung gehören.

## 3. Welt und Spielmechanik

Erhalte die bestehende Biome-Aufteilung, Weltgenerierung, Seeds und Spielmechanik. Stimme neue Terrain- und Umgebungsmodelle auf die vorhandenen Kollisionsflächen, Wege, Questpositionen und Interaktionspunkte ab. Die Karte muss weiterhin vollständig begehbar und spielbar sein.

## 4. Blender

Modelliere in Blender im Headless-Modus ohne sichtbare Oberfläche. Nutze die bestehende Export- und Ladepipeline. Achte beim Austausch der Weltmodelle auf Maßstab, Drehpunkte, Materialien und die passenden Kollisionsmaße.

## 5. Steam Deck und Debug-Menü

Berücksichtige bei der Modellgestaltung die Darstellung und Leistung auf dem Steam Deck. Ziel bleiben 1280 × 800 und 60 Bilder pro Sekunde sowie vollständige Controller-Bedienung. Die tatsächliche Verifizierbarkeit muss am fertigen Windows-Build über Proton geprüft werden.

Alle Werte sollen im Debug-Menü konfigurierbar sein.
