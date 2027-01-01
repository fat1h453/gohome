---
tags:
  - ki-auftrag
  - go-home
status: offen
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 09 · Stadt: Party über dem Aufzug

Teil von [[KI-PLAN]]. Stand 01.01.2027. Vor der Umsetzung [[CLAUDE]] lesen. Setzt [[KI-PLAN-07]] 03 voraus. Keine Portraitzooms ([[KI-PLAN-05]] 04).

## 01 · Exklusive Party im Obergeschoss

- **Was:** Über dem Aufzug steigt eine Party aufgebrezelter, superreicher Fahrzeuge: Diskomusik, Benzin-Drinks, tanzende weibliche Fahrzeuge, Fahrzeuge in Smokings, Diener-Fahrzeuge, ein DJ-Fahrzeug und ein Swimmingpool für Fahrzeuge.
- **Modelle (Opus):** Partyraum, Bar, DJ-Fahrzeug mit Pult, Tänzerinnen mit Tanzanimation, Smoking-Fahrzeuge, Diener-Fahrzeuge mit Tablett, Pool mit badenden Fahrzeugen, Benzin-Gläser, Discokugel.
- **Regler (Debug-Menü P):** Anzahl Gäste je Art, Musiklautstärke, Takt, Lichtfarben und -tempo, Poolwellen.
- **Abnahme:** Der Aufzug führt hinauf und zurück. Alle genannten Elemente sind da; Lichteffekte beachten Blitzlicht und reduzierte Bewegung. Bei 1280 × 800 mit 60 Bildern/s.

## 02 · Empfang: belächelt und angeglotzt

- **Was:** Charakter, Inuit und Bike werden von allen belächelt und schief angeschaut. Eine reiche Teenagerin (pinker Kleinwagen, geschminkt, lange gestylte Haare) findet den dreckigen Look des Bikes interessant, bleibt aber hochnäsig.
- **Modelle (Opus):** Rich Girl mit Make-up, langen Haaren, Blick- und Nasehoch-Animation; Spott- und Glotzgesten der Gäste.
- **Regler (Debug-Menü P):** Blickreichweite, Reaktionsverzögerung, Anteil spottender Gäste, Lachlautstärke, englische Kommentare.
- **Abnahme:** Beim Betreten drehen sich die Gäste sichtbar her, ohne den Weg zu blockieren. Das Rich Girl ist aus der Distanz eindeutig erkennbar.

## 03 · Getränkeeimer und Champagner-Sprit

- **Was:** An der Bar nimmt man einen Eimer mit Eiswürfeln und einem großen Benzinkanister in Champagnerform mit Korken. Beim Rich Girl lässt man den Korken knallen, Sprit schäumt heraus. Sie ist begeistert, trinkt elegant und streichelt mit dem Scheibenwischer die Frontverkleidung des Motorrads.
- **Modelle (Opus):** Eimer, Eiswürfel, Champagner-Kanister, Korken, Schaumstrahl, Trinkglas, Trink- und Scheibenwischer-Animation.
- **Regler (Debug-Menü P):** Schaummenge und -dauer, Korkenflug, Knall- und Zischlautstärke, Trinkdauer, Streicheldauer, englische Texte.
- **Abnahme:** Aufnehmen, Überbringen und Knallen gehen mit der vorhandenen Interaktionstaste am Controller. Ablauf nicht blockierbar (Eimer wieder holbar), kein Clipping am Bike.

## Nachtrag · Die Party läuft bereits bei der Einfahrt

| Ort oder Phase | Erwartetes Verhalten |
|---|---|
| Stadt | Musikloop, Tänzer, DJ, Pool, Beleuchtung und Clown laufen unabhängig von Bikes Besuch. In der Ferne bleibt die Musik unhörbar. |
| Unten am Schacht | Die Musik ist gedämpft. Warten löst weder Empfang noch Interaktion aus. |
| Auffahrt | Die Disco wird lauter und die Stadtmusik leiser. Das laufende Lied behält seine Position. |
| Deck | Die Begrüßungsverzögerung beginnt. An der Bar mit E oder X den Eimer holen, beim Coupé übergeben und erneut drücken, um den Korken zu lösen. |
| Abfahrt und Rückkehr | Der Besuch endet. Eimer und laufende Übergabe werden zurückgesetzt. Party und Lackfortschritt bleiben erhalten. |

**Abnahme.** Vor dem ersten Aufstieg warten und auf den Takt achten. Auf halber Fahrt pausieren, fortsetzen und nach der Rückfahrt erneut hochfahren. Der Aufzug darf weder Musik noch Clownauftritt neu starten. Die Lackanteile betragen standardmäßig 30 % nach der Wäsche, 50 % nach der ersten Auffahrt und 70 % nach Abschluss der Übergabe. Wiederholungen erhöhen sie nicht. Regler stehen in [[Debugmenu#Party vor und nach der Aufzugfahrt]].
