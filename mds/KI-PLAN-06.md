---
tags:
  - ki-auftrag
  - go-home
status: umgesetzt
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 06 · Stadt: Leben und POIs

Rahmen und Stimmung: [[KI-PLAN]]. Ausführung: Sonnet (Routinen), Opus (Konzept, Modelle).

Baut auf dem Lageplan aus [[KI-PLAN-05]] auf.

## 01 · Lebhafte, logische Routinen (Punkt 9)

- **Was:** Neue POIs und eine dynamischere Fahrzeugwelt: Fahrzeuge haben Ziel, Aufenthalt und nächsten Zweck (parken, tanken, einkaufen, waschen, Fotos). Keine sinnlosen Schleifen.
- **Modelle (Opus):** POIs, z. B. Café, Boutique, Aussichtspunkt, Fotostand.
- **Regler (Debug-Menü P):** Fahrzeuganzahl, Aufenthaltsdauer je POI, Fahrtempo.
- **Abnahme:** 5 Minuten am Hub beobachten: kein Fahrzeug kreist oder wiederholt sofort dasselbe Ziel, 60 Bilder/s.

## 02 · Keine Luxusmotorräder (Punkt 8)

- **Was:** Die Luxusmotorräder verschwinden aus der Stadt; seine Artgenossen trifft das Bike erst später.
- **Modelle (Opus):** keine (Modelle bleiben ungenutzt erhalten).
- **Regler (Debug-Menü P):** keine.
- **Abnahme:** Kein Motorrad außer dem eigenen in der Stadt.

## 03 · Fußball der Kinder (Punkt 10)

- **Was:** Das Fußballspiel der Kinder ist repariert: Ball wird geschossen und verfolgt, Tore, Jubel, Anstoß, kein Hängen.
- **Modelle (Opus):** Schuss-, Lauf- und Jubelposen, falls fehlend.
- **Regler (Debug-Menü P):** Schussstärke, Balltempo, Feldgröße, Jubeldauer, Sounds.
- **Abnahme:** 5 Minuten Spiel: Ball bleibt im Feld, niemand steckt fest, mehrere Tore.

## 04 · Weibliche Fahrzeuge und Kinder (Punkt 11)

- **Was:** Weibliche Fahrzeuge und Kinderfahrzeuge ergänzen.
- **Modelle (Opus):** Varianten mit Wimpern, Schleifen, eigenen Formen und Farben; kleine Kinderfahrzeuge.
- **Regler (Debug-Menü P):** Anteil je Variante, Stimmen.
- **Abnahme:** Varianten sind auf Abstand erkennbar und haben eigene Routinen.

## 05 · Schleuse und Schrottcontainer (Punkt 12, 13)

- **Was:** Aus einem Gebäude werden Schrottcontainer durch eine Schleuse auf ein Fließband gepumpt. Die Fahrzeuge darin leben noch: sie blinzeln, zucken, rufen.
- **Modelle (Opus):** Schleusengebäude, Container, Fließband, lebende Wracks mit Augen.
- **Regler (Debug-Menü P):** Pumptakt, Bandtempo, Zuckstärke, Rufe und Abstand.
- **Abnahme:** Ablauf Schleuse → Band läuft durchgehend, Augen bewegen sich, Gebäude steht nicht auf dem Platz des Präsidentenhofs.

## 06 · Benzinbrunnen (Punkt 25)

- **Was:** Der Brunnen ist eine Zapfsäule mit Benzinkanistern und sprudelt sichtbar Benzin (bernsteinfarben, zäh, Tropfen, Pfütze), nicht Wasser.
- **Modelle (Opus):** Zapfsäulen-Brunnen mit Kanistern, Strahlen und Becken.
- **Regler (Debug-Menü P):** Strahlhöhe, Menge, Farbe, Zähigkeit, Plätschern.
- **Abnahme:** Im Bild eindeutig Benzin statt Wasser, 60 Bilder/s.

## 07 · Luxus-Tankstelle mit Tankwart (Punkt 26)

- **Was:** Eine edle Tankstelle mit Tankwart, der Fahrzeuge bedient.
- **Modelle (Opus):** Tankstelle, Zapfsäulen, Tankwart mit Animationen (Gruß, Zapfen, Polieren).
- **Regler (Debug-Menü P):** Tankdauer, Grußtext, Sounds, Licht.
- **Abnahme:** Fahrzeuge fahren an, werden bedient und fahren weiter; der Tankwart behandelt das schmutzige Bike abweisend.
