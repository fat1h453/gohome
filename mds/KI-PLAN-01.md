---
tags:
  - ki-auftrag
  - go-home
status: umgesetzt
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 01 · Intro: Opfer des Roboters und Biomplanet

Rahmen und Stimmung: [[KI-PLAN]]. Ausführung: Opus (Inszenierung, Modelle), Sonnet (Ablauf).

## 01 · Selbstopferung des Roboters (Punkt 1)

- **Was:** Nach dem kritischen Treffer salutiert der Roboter dem Char (Torso), überlädt seinen Arm und feuert einen starken Kanonenstrahl, bevor das Riesenraumschiff den zweiten, tödlichen Schuss abgibt. Das Schiff wird abgewehrt, die Überladung zerstört das System des Roboters, er verliert das Bewusstsein. Übergang und Bruchlandung schließen daran an: der bewusstlose Roboter mit verbranntem, qualmendem Arm ist sichtbar, er hilft und reagiert nicht mehr.
- **Modelle (Opus):** Salut zum Torso, Armüberladung (Glühen, Funken, Risse), Kanonenstrahl, Abwehr am Riesenschiff, Ausfall des Roboters, beschädigter Arm, Bewusstlos-Pose in Flugzeug und Bruchlandung.
- **Regler (Debug-Menü P):** Dauer Salut, Aufladung, Strahl und Ausfall; Strahlbreite und Leuchten; Blitz; Kamerawackeln; Sounds Überladung, Schuss, Abschaltung.
- **Abnahme:** Reihenfolge Treffer → Salut → Überladung → Strahl → Abwehr → Ausfall ist ohne Text verständlich. Die Bruchlandung zeigt keinen handelnden Roboter. Optionen Blitzlicht und reduzierte Bewegung wirken. Überspringen mit Controller bleibt.

## 02 · Fester Landeplanet im Intro (Punkt 2)

- **Was:** Der Landeplanet ist immer der Biomplanet und in der Introsequenz immer sichtbar. Erde und Biomplanet sind im Intro-Weltall vom Zufall ausgenommen (Art, Lage, Größe).
- **Modelle (Opus):** Biomplanet fürs Weltall, passend zur Landelandschaft; Erde bleibt.
- **Regler (Debug-Menü P):** Position und Größe beider Planeten je Einstellung, Drehgeschwindigkeit.
- **Abnahme:** Mehrere Neustarts mit verschiedenen Seeds: Erde und Biomplanet stehen gleich, Landung immer auf dem Biomplaneten. Keine zusätzlichen Rand-Aufrufe zwischen Roll und Layout.
