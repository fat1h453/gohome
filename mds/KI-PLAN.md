---
tags:
  - ki-auftrag
  - go-home
status: offen
stand: 2026-12-29
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan · Go Home

Stand 29.12.2026. Vor der Umsetzung den Kontext [[CLAUDE]] lesen. Dieser Plan ist der aktuelle Auftrag. Alle Anforderungen stehen direkt in dieser Datei, je Punkt ein Abschnitt. Eine neue Etappe ersetzt den alten Inhalt. Pro Punkt nur den zugehörigen Abschnitt lesen.

Der Android-Build ist ausgenommen. Das Spiel muss auf dem Steam Deck verifizierbar sein.

## Ausführung

- Logik und Abläufe: Sonnet (Sonnet 5.6)
- Modelle und Modellierung: Opus (Opus 5.6), Blender 5.3.1 im Headless-Modus über den Blender-MCP

## Aufträge

| Nr. | Abschnitt | Inhalt | Ausführung |
|---|---|---|---|
| 01 | [[#01 · Iglu und Kochtopf]] | Iglu, Kochtopf, Feuersteine, Fischdisplay | Opus, Sonnet |
| 02 | [[#02 · Optionsmenü: Drehregler und Zahleneingabe]] | Drehregler-Saugnapf, Zahleneingabe | Opus, Sonnet |
| 03 | [[#03 · Bug: Auflösung ändern macht dunkel]] | Bug: Auflösung macht dunkel | Sonnet |
| 04 | [[#04 · Inuit neu modellieren]] | Inuit neu modellieren | Opus |
| 05 | [[#05 · Himmel, Erde und Hand]] | Erde am Horizont, Himmelsobjekte, Hand zur Erde | Opus, Sonnet |
| 06 | [[#06 · Roboter-Backflip nach dem Chareditor]] | Roboter-Backflip nach dem Chareditor | Sonnet |
| 07 | [[#07 · Känguru: Boxtraining und Pogo-Füße]] | Boxtraining, Pogo-Füße | Sonnet, Opus |
| 08 | [[#08 · Debug-Menü ordnen und Werte konfigurieren]] | Überpunkte, alle Werte konfigurierbar | Sonnet |
| 09 | [[#09 · Bug: Schildkröte und Wasserspray]] | Bug: Schild absorbiert Hitze | Sonnet |
| 10 | [[#10 · Schrottplatz: Motorrad und Teamwork]] | Motorrad, Teamwork, Rampe über den Zaun | Sonnet, Opus |
| 11 | [[#11 · Highway und Großstadt]] | Highway, luxuriöse Großstadt | Opus, Sonnet |

## Rahmen

- Alle Werte sind im Debug-Menü P konfigurierbar, siehe [[#08 · Debug-Menü ordnen und Werte konfigurieren]].
- Keine neuen Pflichteingaben ohne Controller-Belegung.
- Fortsetzung folgt. Der Auftrag endet nach der Großstadt.
- Vorheriger Auftrag: [[#Verlauf · Vorheriger Auftrag]].
- Status erst nach tatsächlicher Umsetzung und Prüfung in [[BUGFIXES]] eintragen.

## 01 · Iglu und Kochtopf

Status: umgesetzt, Prüfung offen

### Auftrag

Der Inuit hat Hunger und Magenknurren, muss aber sein Iglu vor Wölfen verteidigen.

Neben dem Iglu schwebt ein Kochtopf:

- Oben hat der Topf keine Öffnung wie ein Topf, sondern eine Öffnung wie bei einer Mikrowelle.
- Darunter fliegen zwei kleine Feuersteine, die im Takt aneinander schlagen und funken. So entsteht Feuer unter dem Kochtopf.
- Oben auf dem Topf sitzt ein rundes Display. Darauf steht ein Fischsymbol mit einem Fragezeichen daneben. Das zeigt, dass ein Fisch fehlt.
- Das Fischsymbol sieht aus wie die Fische aus dem Wasserbiom.

### Ausführung

| Teil | Modell | Aufgabe |
|---|---|---|
| Kochtopf mit Mikrowellenöffnung | Opus | Blender, headless, Export nach Ressource |
| Feuersteine | Opus | Blender, headless |
| Rundes Display mit Fischsymbol | Opus | Blender, headless. Fisch im Stil des Wasserbioms |
| Hungerzustand, Magenknurren | Sonnet | Logik und Ton |
| Wolfsverteidigung am Iglu | Sonnet | Logik |
| Feuer-Takt der Feuersteine | Sonnet | Logik, Takt an Feuerausbruch koppeln |

### Abnahme

- Steam Deck, 1280 × 800: Topf, Feuer und Display sind erkennbar.
- Ohne Maus lässt sich der Ablauf mit dem Controller verfolgen.
- Neue Werte (Takt, Hungerstufe, Schwebehöhe) stehen im Debug-Menü P, siehe [[#08 · Debug-Menü ordnen und Werte konfigurieren]].

### Offene Fragen

- Der Auftrag nennt die Feuersteine im Takt „fletschen und funken“. Umgesetzt wird als „aneinander schlagen und funken“. Bestätigung offen, siehe [[RUECKFRAGEN]].

## 02 · Optionsmenü: Drehregler und Zahleneingabe

Status: umgesetzt, Prüfung offen

### Auftrag A · Drehregler statt Touch-Schieber

- Horizontale Schieberegler im Optionsmenü (etwa Audio) werden nicht mehr seitlich per Touch geschoben.
- Stattdessen klebt die Figur einen mechanischen Drehregler wie einen Saugnapf am rechten Rand des Displays.
- Sobald ein horizontaler Schieberegler ausgelöst wird, saugt die Figur den Drehregler sofort an den Rand und dreht ihn in die passende Richtung.
- Das Drehen erzeugt Knarrgeräusche, wie bei einem Knarrenkasten.

### Auftrag B · Zahlenwerte direkt eintragen

- Alle Zahlenwerte im Optionsmenü lassen sich als Zahl eintragen.

### Ausführung

| Teil | Modell | Aufgabe |
|---|---|---|
| Drehregler mit Saugnapf-Arm | Opus | Blender, headless. Drehpunkt am Regler-Zentrum |
| Anheften am rechten Rand | Sonnet | Logik und Bewegungsbahn |
| Drehrichtung an Schieberegler koppeln | Sonnet | Logik |
| Knarrgeräusch je Drehschritt | Sonnet | Ton, Lautstärke im Debug-Menü |
| Zahleneingabe pro Feld | Sonnet | IMGUI-Eingabe, Begrenzung und Schrittweite |

### Abnahme

- Schieber lassen sich nur mit Controller bedienen, ohne Touch. Ein Controller-Weg für die Zahleneingabe ist Pflicht.
- Steam Deck: Der Drehregler darf die Menü-Lesbarkeit bei 1280 × 800 nicht verdecken.
- Optionsschlüssel bleiben unverändert, siehe [[CLAUDE]].

### Risiko

- Zahleneingabe braucht auf dem Steam Deck eine Controller-Belegung. Ohne sie ist der Auftrag nicht vollständig, siehe [[POTENZIELLE-PROBLEME]].

## 03 · Bug: Auflösung ändern macht dunkel

Status: offen

### Auftrag

Das Ändern der Auflösung und das Übernehmen (Apply) führt zu dunklen Farben und Lichteffekten. Der Fehler ist zu beheben.

### Ausführung

| Schritt | Modell | Aufgabe |
|---|---|---|
| Ursache finden | Sonnet | Auflösungswechsel, Kamera, Qualitätsstufe und Lichtmodus prüfen |
| Korrektur | Sonnet | Farb- und Lichtwerte nach dem Apply wiederherstellen |
| Prüfung | Sonnet | Auflösung wechseln, übernehmen, Farben vergleichen |

### Abnahme

- Steam Deck, 1280 × 800: Nach dem Apply sind Farben und Licht gleich hell wie vorher.
- Blitzlicht- und Bewegungsoptionen werden weiter beachtet, siehe [[CLAUDE]].
- Die Prüfung wird in [[BUGFIXES]] eingetragen, erst nach tatsächlicher Prüfung.

## 04 · Inuit neu modellieren

Status: umgesetzt, Prüfung offen

### Auftrag

Der Inuit wird im neuen Stil neu modelliert. Seine Erscheinung bleibt gleich. Nur die Grafik wird verbessert. Richtschnur ist die Figur des Spielers.

### Ausführung

| Schritt | Modell | Aufgabe |
|---|---|---|
| Referenz prüfen | Opus | Bestehenden Inuit und die Figur in Blender headless ansehen |
| Neumodell | Opus | Gleiche Silhouette, Farben und Kleidung, bessere Flächen |
| Export | Opus | Drehpunkte und Kollisionsmaße wie bisher, siehe [[ENTWICKLER]] |
| Fernmodell | Opus | Bei geändertem KEEP-Modell Fernmodell nachziehen |

### Abnahme

- Visuell: Gleiche Erscheinung wie vor der Änderung.
- Steam Deck: 60 Bilder/s bleiben erhalten.
- Quelle des Modells: `Blender/inuit_forms.py`, gebaut über `build_structures.py` nach `StructureModels.bytes`. Prüfstand in [[BUGFIXES]].

## 05 · Himmel, Erde und Hand

Status: umgesetzt, Prüfung offen

### Auftrag A · Horizont

- Am Horizont steht die **Erde** statt des Saturns.
- Die Erde dreht sich leicht, wie in der Wirklichkeit.
- Es gibt viele Sterne, Sternschnuppen und schnell vorbeifliegende Objekte: Raumschiffe, Flugzeuge, UFOs, Sonden, Kapseln, Turbinen, Fragmente, Meteoriden, Chemtrails und Flugzeugspuren.

### Auftrag B · Hand zur Erde

- Nach der Bruchlandung schaut die Figur zur Erde und streckt die Hand in ihre Richtung.

### Ausführung

| Teil | Modell | Aufgabe |
|---|---|---|
| Erde mit Rotation | Opus | Blender, headless. Kugel mit Oberfläche |
| Raumschiffe, UFOs, Sonden, Kapseln | Opus | Blender, headless. Je ein Modell pro Typ |
| Turbinen, Fragmente, Meteoride, Chemtrails | Opus | Blender, headless. Spuren als Mesh oder Partikel |
| Sterne, Sternschnuppen | Sonnet | Logik und Spawn, Anzahl im Debug-Menü |
| Flugbahnen der Objekte | Sonnet | Logik, Geschwindigkeit und Zufall |
| Erdrotation | Sonnet | Logik mit Zeitschritt |
| Blick und Hand zur Erde | Sonnet | Animation, Blick auf Erdposition |

### Abnahme

- Steam Deck: Viele Objekte, aber 60 Bilder/s bleiben erhalten. Sichtbarkeit lässt sich im Debug-Menü reduzieren.
- Reduzierte Bewegung wird respektiert, siehe [[CLAUDE]].
- Neue Werte (Anzahl, Tempo, Dichte) stehen im Debug-Menü, siehe [[#08 · Debug-Menü ordnen und Werte konfigurieren]].

## 06 · Roboter-Backflip nach dem Chareditor

Status: offen

### Auftrag

- Nach dem Chareditor springt der Roboter nicht normal auf das Flugzeug, sondern per Backflip.

### Ausführung

| Schritt | Modell | Aufgabe |
|---|---|---|
| Backflip-Animation | Sonnet | Sprungbogen, Drehung, Landung auf dem Flugzeug |
| Übergang | Sonnet | Start nach dem Chareditor, Landung am Ziel |

### Abnahme

- Steam Deck: Der Backflip läuft mit 60 Bildern/s und endet sicher auf dem Flugzeug.
- Jeder Knopf überspringt die Sequenz, wie bisher.

## 07 · Känguru: Boxtraining und Pogo-Füße

Status: offen

### Auftrag A · Boxtraining

- Das Känguru macht nach dem Rope Drop kein Seilspringen mehr.
- Stattdessen trainiert es Boxen an Bäumen.

### Auftrag B · Pogo-Füße

- Die Füße des Kängurus sind Pogo-Sticks.

### Ausführung

| Teil | Modell | Aufgabe |
|---|---|---|
| Boxen-Zustand nach Rope Drop | Sonnet | Logik, Verhalten an Bäumen |
| Schlagfolge am Baum | Sonnet | Animation |
| Pogo-Stick-Füße | Opus | Blender, headless. Drehpunkt an der Federbasis, `build_kangaroo.py` |
| Sprungphysik mit Pogo-Füßen | Sonnet | Logik, Federkraft und Bodenkontakt |

### Abnahme

- Steam Deck: Das Känguru boxt am Baum, hüpft auf Pogo-Sticks, ohne Füße im Boden.
- Bodenkontakt bleibt korrekt, siehe [[BUGFIXES]].

## 08 · Debug-Menü ordnen und Werte konfigurieren

Status: offen

### Auftrag A · Überpunkte

- Die Einträge im Debug-Menü P werden in sinnvolle Überpunkte sortiert.
- Die Gruppen folgen Spielbereichen, etwa Figur, Tiere, Welt, Menüs, Ton.

### Auftrag B · Alle Werte konfigurierbar

- Alle Werte im Debug-Menü sind konfigurierbar.

### Ausführung

| Schritt | Modell | Aufgabe |
|---|---|---|
| Gruppen festlegen | Sonnet | Überpunkte aus der Liste in [[Debugmenu]] ableiten |
| Eintrag verschieben | Sonnet | Gespeicherte Optionsschlüssel bleiben gleich, siehe [[CLAUDE]] |
| Werte konfigurierbar machen | Sonnet | Jeder Wert erhält einen Regler oder ein Eingabefeld |

### Abnahme

- Steam Deck: Das Menü ist mit dem Controller vollständig bedienbar.
- Keine gespeicherten Konstanten werden verändert.
- Neue Regler stehen auch in [[Debugmenu]] mit Beschreibung.

## 09 · Bug: Schildkröte und Wasserspray

Status: offen

### Auftrag

Das Anheben des Schildes soll den zusätzlichen Hitzeschaden absorbieren. Danach wirkt nur der Grund-Klimaschaden. Das funktioniert derzeit nicht und ist zu beheben.

### Ausführung

| Schritt | Modell | Aufgabe |
|---|---|---|
| Ursache prüfen | Sonnet | Reihenfolge von Schild, Hitze und Klima im Schadensablauf |
| Korrektur | Sonnet | Hitzeschaden beim angehobenen Schild absorbieren |
| Prüfung | Sonnet | Schild hoch, Wasserspray, Schaden vergleichen |

### Abnahme

- Steam Deck: Mit angehobenem Schild erleidet die Figur nur den Grund-Klimaschaden.
- Ohne Schild gilt wie bisher der volle Hitzeschaden.
- Ergebnis wird in [[BUGFIXES]] eingetragen, erst nach tatsächlicher Prüfung.

## 10 · Schrottplatz: Motorrad und Teamwork

Status: offen

### Auftrag A · Stillstand

- Auf dem Schrottplatz sind alle Motoren aus, weil kein Sprit mehr da ist. Alle wirken traurig und müde.
- Nur ein verrostetes Motorrad versucht ständig, seinen Motor zu starten. Der Motor würgt jedes Mal ab.

### Auftrag B · Teamwork

- Der Schrottplatz liegt auf einer Pampa.
- Man muss mehrmals gegen das Motorrad schlagen.
- Irgendwann schlägt der Inuit mit darauf. Durch das Teamwork springt der Motor an.
- Danach bietet das Motorrad seinen Sitz an, indem es seitlich driftet.
- Die Figur kann auf den Sitz springen. Der Inuit springt danach mit auf.
- Alle Fahrzeuge auf dem Schrottplatz sind begeistert.

### Auftrag C · Rampe und Zaun

- Das Fahrzeug mit dem Haken reißt verrostete Motorhauben von Fahrzeugen.
- Aus den Motorhauben entsteht eine Rampe.
- Mit dem Motorrad springt man über den Schrottplatzzaun. Danach ist man auf dem Highway, siehe [[#11 · Highway und Großstadt]].

### Ausführung

| Schritt | Modell | Aufgabe |
|---|---|---|
| Stillstand, Motorstartversuche | Sonnet | Zustandslogik, Startzyklus, Abwürgen |
| Schlag-Zähler gegen das Motorrad | Sonnet | Logik, Schwelle für Teamwork |
| Teamwork-Start | Sonnet | Logik, Motor springt an |
| Sitzangebot mit Seitendrift | Sonnet | Animation und Sprungfenster für Figur und Inuit |
| Haken reißt Motorhauben | Sonnet | Animation und Zustand der Fahrzeuge |
| Rampe aus Motorhauben | Sonnet | Logik und Kollision |
| Motorhauben-Modell | Opus | Nur falls kein passendes Modell im Bestand ist, siehe [[BESTAND]] |

### Abnahme

- Steam Deck: Jeder Schritt ist mit dem Controller ausführbar.
- Das Motorrad springt zuverlässig über den Zaun, Kollision mit der Rampe stimmt.
- Gespeicherte Spielstände bleiben unberührt, siehe [[CLAUDE]].

## 11 · Highway und Großstadt

Status: offen

### Auftrag

- Am Ende des Highways erscheint eine luxuriöse Großstadt.
- Der Auftrag endet hier mit dem Vermerk „Fortsetzung folgt“. Weitere Schritte sind nicht geplant.

### Ausführung

| Schritt | Modell | Aufgabe |
|---|---|---|
| Großstadt-Modell | Opus | Blender, headless. Silhouette, Skyline, Beleuchtung |
| Übergang vom Highway | Sonnet | Logik, Auslösung am Streckenende |
| Einblendung der Stadt | Sonnet | Sichtweite und Fernmodelle, siehe [[ENTWICKLER]] |

### Abnahme

- Steam Deck: Die Stadt erscheint ohne Ruckeln bei 60 Bildern/s.
- Fernmodelle für die Stadt werden nach dem Schema von [[BESTAND]] angelegt.

## Verlauf · Vorheriger Auftrag

Status: archiviert

Archiviert aus [[KI-PLAN]]. Diese acht Punkte gelten als Vorstufe des aktuellen Auftrags. Umgesetzte Punkte bleiben erhalten, Status siehe [[BUGFIXES]].

### 1. Daumen hoch

Nach dem Speichern geht der Daumen des Roboterarms sichtbar hoch.

### 2. Inuit und Wölfe

Der Inuit bekämpft stets Wölfe, solange er wach ist.

### 3. Schildkrötenschild aus Metall

Der Panzer hat eine metallische Oberfläche. Das erklärt, warum der Magnet daran haftet.

### 4. Blockeffekt

Der Effekt beim Abfangen hat das Grün der Schildkröte.

### 5. Büffel am Schießstand

Nach dem Gegenangriff auf die Figur schauen sie wieder zur Schießübung.

### 6. Schrottplatz

- Umzäunter, abgesperrter Bereich voll mit Schrottmetall und Autoleichen. Überall steigt Dampf auf.
- Figur und Inuit stehen nach dem Fall auf den Kopf auf und reiben sich den Kopf.
- Ab dann ist der Schrottplatz spielbar.

### 7. Warnung bei Quit Game

„Last saved at“ mit dem Zeitstempel der Speicherung, dazu „I'm good“ und „Oh sh#@“. Texte konfigurierbar.

### 8. Arm im Optionsmenü

Der rechte Arm ist nicht zu sehen, außer beim Klicken. Die Zweifinger-Geste beim Vollbild zeigt Daumen und Zeigefinger glaubwürdig.

### Rahmen

Alle Werte sind im Debug-Menü konfigurierbar. Kontextdatei und übrige Dokumente werden angepasst und liegen als Obsidian-Vault im Ordner `mds`.
