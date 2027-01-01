---
tags:
  - ki-auftrag
  - go-home
status: offen
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 03 · Flugzeug und Roboter im Flug

Teil von [[KI-PLAN]]. Stand 01.01.2027. Vor der Umsetzung [[CLAUDE]] lesen.

## 01 · Superman-Pose auf dem Flugzeug

- **Was:** Der Roboter hält das Flugzeug nicht fest, sondern streckt beide Arme nach vorne, Fäuste geballt, in Superman-Pose. Kurz vor dem entscheidenden Treffer wechselt er in die Schutzpose aus [[KI-PLAN-04]].
- **Modelle (Opus):** Superman-Pose mit gestreckten Armen und geballten Fäusten.
- **Regler (Debug-Menü P):** Armwinkel, Handhaltung, Übergangszeit zur Pose.
- **Abnahme:** Bildfolge im Flug: beide Arme vorne, Fäuste geschlossen. Den Wechsel von der Flugpose zur Abwehr und zum Schutz der Kabine prüfen. Kein Clipping bei 1280 × 800.

## 02 · Antriebsdüsen an den Füßen

- **Was:** Sobald der Roboter auf dem Flugzeug ist, formen sich seine Füße zu zwei Antriebsdüsen. Beim Verlassen kehren sie zurück.
- **Modelle (Opus):** Fußform als zwei Düsen, Übergangsanimation.
- **Regler (Debug-Menü P):** Übergangsdauer, Düsenabstand, Düsenlänge, Glühstärke.
- **Abnahme:** Füße zeigen auf dem Flugzeug als Düsen, bei Verlassen zurück. Kein Clipping am Bein. Bei 1280 × 800 geprüft.

## 03 · Flugzeug schärfer modelliert

- **Was:** Das Flugzeug ist zu unscharf modelliert. Es wird mit mehr Details neu modelliert.
- **Modelle (Opus):** Flugzeug mit feineren Details (Rumpf, Flügel, Fenster, Leitwerk).
- **Regler (Debug-Menü P):** Detailstufe, Texturschärfe.
- **Abnahme:** Vorher-Nachher-Bilder bei 1280 × 800: Details klar erkennbar.

## 04 · Aussparung im Flugzeugdach für den Bauch

- **Was:** Das Flugzeugdach hat eine Aussparung in halber Höhe. Die Bauchkapsel des Roboters sitzt darin. Der Roboter sieht den Kurs und kann kämpfen.
- **Modelle (Opus):** Aussparung im Dach, Kapselform passend dazu.
- **Regler (Debug-Menü P):** Größe der Aussparung, Einbautiefe, Kapselhöhe, Sichtwinkel des Roboters.
- **Abnahme:** Kapsel sitzt ohne Clipping, Sicht nach vorne frei, Kampf möglich. Veränderte Werte im Debug-Menü P übernommen. Mit Controller bei 1280 × 800 geprüft.

## Nachtrag · Antriebe und Formensprache

Flugzeug, Rücken und Fußdüsen teilen sich den gerippten Düsenrand und einen gebündelten Schubstrahl mit getrennten Ringen. Die großen Formen sollen auch bei 1280 × 800 klar erkennbar sein. Bei reduzierter Bewegung ruhen Drehung und Pulsieren der Ringe.

**Abnahme.** Beim Start die drei Flugzeugdüsen vergleichen. Nach dem Aufsetzen des Roboters den Übergang von Schuhen zu Düsen prüfen. Beim Treffer soll der Flugzeugschub nachlassen. Schadensfeuer und Wiedereintritt bleiben als Flammen lesbar. Modellquellen stehen in [[ENTWICKLER]].
