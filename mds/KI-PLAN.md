---
tags:
  - ki-auftrag
  - go-home
status: 24 und 34 offen, 05 Auflösungswechsel offen
stand: 2026-12-31
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan · Go Home

Stand 31.12.2026. Vor der Umsetzung den Kontext [[CLAUDE]] lesen. Dieser Plan ist der aktuelle Auftrag. Je Punkt ein Abschnitt; pro Punkt nur den zugehörigen Abschnitt lesen.

## Ausführung

- Logik und Abläufe: Sonnet (Sonnet 5.6)
- Komplexe Konzipierungen: an Opus (Opus 5.6) übergeben
- Modelle und Modellierung: Opus (Opus 5.6), Blender headless über den Blender-MCP
- Reihenfolge: 04 vor 05 (gleiche Hand), 12 und 18 gemeinsam, 20 und 21 gemeinsam (Grapple und Rope), 33 zuerst (neue Regler landen gleich richtig), Motorrad 32 vor 31 und 30, 25 bis 27 gemeinsam
- **Delegation:** Die umsetzende Session (Sonnet, steuert nur) delegiert alle offenen Aufträge (05, 19 bis 34) an Opus-Agenten (`model: opus`); Modelle weiter an `blender-opus`. Das geht den Angaben „Sonnet“ oben und in der Tabelle vor.

## Aufträge

| Nr. | Abschnitt | Ausführung |
|---|---|---|
| 01 | [[#01 · Zahnrad im Chareditor]] | Sonnet |
| 02 | [[#02 · Hände beim Frisieren und Bartschneiden]] | Opus, Sonnet |
| 03 | [[#03 · Arm beim Schlagen gegen Würfel]] | Sonnet |
| 04 | [[#04 · Roboterarme im Zoommodus vor dem Menü]] | Sonnet |
| 05 | [[#05 · Superman-Pose auf dem Flugzeug]] | Opus, Sonnet |
| 06 | [[#06 · Alarm- und SOS-Sounds beim Alienangriff]] | Sonnet |
| 07 | [[#07 · Antriebsdüsen an den Füßen]] | Opus, Sonnet |
| 08 | [[#08 · Monitordrehung ohne Halsclipping]] | Opus, Sonnet |
| 09 | [[#09 · Armdruck auf den Flugzeugbutton ohne Brustclipping]] | Opus, Sonnet |
| 10 | [[#10 · Planeten im Weltall schärfer]] | Opus |
| 11 | [[#11 · Erde nach der Bruchlandung sichtbar]] | Sonnet |
| 12 | [[#12 · Videosequenzen im Debug-Menü abspielbar]] | Sonnet |
| 13 | [[#13 · Roboter explodiert bei der Bruchlandung]] | Opus, Sonnet |
| 14 | [[#14 · Volleres Weltall im Intro]] | Opus |
| 15 | [[#15 · Flugzeug schärfer modelliert]] | Opus |
| 16 | [[#16 · Aussparung im Flugzeugdach für den Bauch]] | Opus, Sonnet |

## Rahmen

- Keine neuen Pflichteingaben ohne Controller-Belegung. Optionen für Blitzlicht und reduzierte Bewegung gelten weiter.
- Frühere Funktionen bleiben, soweit dieser Plan sie nicht ändert.
- Alle neuen Werte, Zeiten, Effekte, Lautstärken und englischen Texte sind im Debug-Menü P einstellbar und in [[Debugmenu]] beschrieben.
- Bestehende Speicherstände bleiben gültig. Gespeichert wird nur am Speicherterminal.

## Stimmung der Orte (Leitkonzept)

Gilt für jeden Auftrag, der einen dieser Orte berührt: Modelle, Farben, Licht, Wetter, Sound, Musik, Bewegung, Verhalten und Texte. Beide Orte sind klar gegensätzlich.

- **Schrottplatz:** depressiv, verlassen, traurig, trist, verzweifelt. Die Emotion muss ankommen: Man fühlt sich bedrückt.
- **Stadt:** glamourös, teuer, luxuriös, stolz, prollig, arrogant, ignorant, sorglos, wohlhabend, modern, geregelt, sauber, fortschrittlich, geschäftig (Business), lebhaft, belebt, voller Touristen, geschützt. Das muss in jeder Hinsicht transportiert werden.
- **Abnahme:** Bilder und Tonaufnahme beider Orte nebeneinander bei 1280 × 800: Die Stimmung ist ohne Erklärung erkennbar.


## 01 · Zahnrad im Chareditor

- **Was:** Das Zahnrad im Chareditor ist anklickbar und zeigt beim Überfahren einen Hovereffekt wie der Würfel. Es öffnet dasselbe Optionsmenü wie während des Spiels.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Hover-Helligkeit, Hover-Skalierung, Klickton-Lautstärke.
- **Abnahme:** Per Maus und Controller anwählbar, Hover sichtbar, Menü identisch mit dem Gameplay-Optionsmenü. Bei 1280 × 800 geprüft.

## 02 · Hände beim Frisieren und Bartschneiden

- **Was:** Beim Frisieren und Bartschneiden arbeiten die Hände seitlicher, sodass alle Arbeitsgeräte erkennbar sind. Kein Clipping durch den Roboterkörper o. Ä.
- **Modelle (Opus):** Angepasste Handposen bzw. Armhaltung, falls die Winkel allein nicht reichen.
- **Regler (Debug-Menü P):** Handwinkel je Gerät, Seitenversatz, Armdrehung, Live-Vorschau.
- **Abnahme:** Jedes Gerät in der Bildfolge frontal und seitlich erkennbar. Kein Clipping an Körper und Kopf. Mit Controller bei 1280 × 800 geprüft.

## 03 · Arm beim Schlagen gegen Würfel

- **Was:** Bugfix: Der Charakterarm verdreht sich beim Schlagen gegen den Würfel. Der Arm richtet sich auf den Würfel aus.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Ausrichtungswinkel, Drehkorrektur, Schlagweg.
- **Abnahme:** Bildfolge des Schlags zeigt die Faust in Trefferrichtung, ohne Verdrehung. Mit Controller bei 1280 × 800 geprüft.

## 04 · Roboterarme im Zoommodus vor dem Menü

- **Was:** Bugfix: Im Zoommodus clippen die Roboterarme nicht mehr durch das Menü. Das Menü liegt korrekt vor allem dahinter.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Armabstand zur Kamera im Zoom, Tiefenversatz des Menüs.
- **Abnahme:** Im Zoom und bei Menübedienung erscheinen keine Arme durch das Menü. Geprüft mit Controller bei 1280 × 800.

## 05 · Superman-Pose auf dem Flugzeug

- **Was:** Der Roboter hält das Flugzeug nicht fest, sondern streckt beide Arme nach vorne, Fäuste geballt, in Superman-Pose. Ausnahme: Bruchlandung bleibt unverändert.
- **Modelle (Opus):** Superman-Pose mit gestreckten Armen und geballten Fäusten.
- **Regler (Debug-Menü P):** Armwinkel, Handhaltung, Übergangszeit zur Pose.
- **Abnahme:** Bildfolge im Flug: beide Arme vorne, Fäuste geschlossen. Bruchlandung unverändert. Kein Clipping bei 1280 × 800.

## 06 · Alarm- und SOS-Sounds beim Alienangriff

- **Was:** Beim Alienangriff spielt der Roboter Alarmtöne und SOS-Signale.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Lautstärke Alarm, Lautstärke SOS, Abspielintervall, Testknöpfe.
- **Abnahme:** Beim Angriff hörbar, ohne Dauerschleife. Testknöpfe im Debug-Menü P spielen beide Töne ab.

## 07 · Antriebsdüsen an den Füßen

- **Was:** Sobald der Roboter auf dem Flugzeug ist, formen sich seine Füße zu zwei Antriebsdüsen. Beim Verlassen kehren sie zurück.
- **Modelle (Opus):** Fußform als zwei Düsen, Übergangsanimation.
- **Regler (Debug-Menü P):** Übergangsdauer, Düsenabstand, Düsenlänge, Glühstärke.
- **Abnahme:** Füße zeigen auf dem Flugzeug als Düsen, bei Verlassen zurück. Kein Clipping am Bein. Bei 1280 × 800 geprüft.

## 08 · Monitordrehung ohne Halsclipping

- **Was:** Bugfix: Beim Drehen des Monitors clippt der Roboter durch den Hals. Die Lösung funktioniert auch bei geänderten Debug-Werten.
- **Modelle (Opus):** Nur falls nötig: Halsgeometrie bzw. Monitorachse.
- **Regler (Debug-Menü P):** Drehwinkel min/max, Drehpunkt, Halsabstand, Drehtempo.
- **Abnahme:** Monitor dreht voll nach links und rechts ohne Clipping. Extremwerte im Debug-Menü P geprüft. Mit Controller bei 1280 × 800.

## 09 · Armdruck auf den Flugzeugbutton ohne Brustclipping

- **Was:** Bugfix: Beim Drücken des Flugzeugbuttons clippt der Roboterarm durch die Brust. Die Lösung funktioniert auch bei geänderten Debug-Werten.
- **Modelle (Opus):** Drückpose mit Abstand zur Brust.
- **Regler (Debug-Menü P):** Armwinkel der Drückpose, Reichweite, Brustabstand, Drücktiefe.
- **Abnahme:** Bildfolge des Drückens von vorne und seitlich ohne Clipping. Extremwerte im Debug-Menü P geprüft. Mit Controller bei 1280 × 800.

## 10 · Planeten im Weltall schärfer

- **Was:** Bugfix: Die Planeten im Weltall sind unscharf, insbesondere die Erde. Sie werden scharf dargestellt.
- **Modelle (Opus):** Nur falls nötig: Texturen der Erde und Planeten in besserer Auflösung.
- **Regler (Debug-Menü P):** Texturauflösung, Schärfe, Detailstufe der Erde.
- **Abnahme:** Erde im Intro bei 1280 × 800 scharf, ohne Artefakte, bei 60 Bildern/s.

## 11 · Erde nach der Bruchlandung sichtbar

- **Was:** Bugfix: Nach der Flugzeugbruchlandung dürfen Baumkronen die Erde nicht komplett verdecken, sodass die Kameraanimation sie sieht. Die Biome sind zufallsgeneriert, die Lösung gilt daher für alle.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Mindestabstand der Baumkronen zur Sichtlinie, Kameraanfangshöhe.
- **Abnahme:** Für mehrere zufällige Seeds und Biome ist die Erde in der Kameraanimation sichtbar. Bei 1280 × 800 geprüft.

## 12 · Videosequenzen im Debug-Menü abspielbar

- **Was:** Bugfix: Jede Videosequenz ist im Debug-Menü jederzeit abspielbar. Das Intro funktioniert bisher nicht.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Je ein Abspielknopf pro Sequenz.
- **Abnahme:** Jede Sequenz startet per Knopf, auch das Intro. Abbruch mit Controller möglich, bei 1280 × 800 geprüft.

## 13 · Roboter explodiert bei der Bruchlandung

- **Was:** Bei der Bruchlandung explodiert der Roboter. Die restlichen Teile fliegen ins Weltall.
- **Modelle (Opus):** Roboterteile als getrennte Objekte (Kopf, Arme, Beine, Rumpf), Explosionseffekt.
- **Regler (Debug-Menü P):** Explosionsstärke, Flugweite, Rotation, Dauer, Lautstärke, Teilanzahl.
- **Abnahme:** Explosion und Flug der Teile ins Weltall sichtbar, keine Teile bleiben am Boden. Bei 1280 × 800 mit 60 Bildern/s geprüft.

## 14 · Volleres Weltall im Intro

- **Was:** Das Weltall im Intro ist voller: mehr zufällige Planeten, Kometen, Sterne, Weltraummüll, Monde, Saturn, Mars und Venus.
- **Modelle (Opus):** Saturn, Mars, Venus, Mond, Komet, Weltraummüll-Stücke.
- **Regler (Debug-Menü P):** Anzahl je Objekttyp, Zufallssamen, Größe, Sternendichte.
- **Abnahme:** Alle Objekttypen erkennbar, bei jedem Start sichtbar anders. Bei 1280 × 800 mit 60 Bildern/s geprüft.

## 15 · Flugzeug schärfer modelliert

- **Was:** Das Flugzeug ist zu unscharf modelliert. Es wird mit mehr Details neu modelliert.
- **Modelle (Opus):** Flugzeug mit feineren Details (Rumpf, Flügel, Fenster, Leitwerk).
- **Regler (Debug-Menü P):** Detailstufe, Texturschärfe.
- **Abnahme:** Vorher-Nachher-Bilder bei 1280 × 800: Details klar erkennbar.

## 16 · Aussparung im Flugzeugdach für den Bauch

- **Was:** Das Flugzeugdach hat eine Aussparung in halber Höhe. Die Bauchkapsel des Roboters sitzt darin. Der Roboter sieht den Kurs und kann kämpfen.
- **Modelle (Opus):** Aussparung im Dach, Kapselform passend dazu.
- **Regler (Debug-Menü P):** Größe der Aussparung, Einbautiefe, Kapselhöhe, Sichtwinkel des Roboters.
- **Abnahme:** Kapsel sitzt ohne Clipping, Sicht nach vorne frei, Kampf möglich. Veränderte Werte im Debug-Menü P übernommen. Mit Controller bei 1280 × 800 geprüft.
