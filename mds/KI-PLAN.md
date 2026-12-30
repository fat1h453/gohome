---
tags:
  - ki-auftrag
  - go-home
status: umgesetzt, 05 Auflösungswechsel offen
stand: 2026-12-31
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan · Go Home

Stand 31.12.2026. Vor der Umsetzung den Kontext [[CLAUDE]] lesen. Dieser Plan ist der aktuelle Auftrag. Je Punkt ein Abschnitt; pro Punkt nur den zugehörigen Abschnitt lesen.

## Ausführung

- Logik und Abläufe: Sonnet (Sonnet 5.6)
- Komplexe Konzipierungen: an Opus (Opus 5.6) übergeben
- Modelle und Modellierung: Opus (Opus 5.6), Blender headless über den Blender-MCP
- Reihenfolge: 04 vor 05 (gleiche Hand), 12 und 18 gemeinsam

## Aufträge

| Nr. | Abschnitt | Ausführung |
|---|---|---|
| 01 | [[#01 · Kamera erst nach der Animation]] | Sonnet |
| 02 | [[#02 · Hahnenschrei bei Sonnenaufgang]] | Sonnet |
| 03 | [[#03 · Sonnenzeiten im Debug-Menü]] | Sonnet |
| 04 | [[#04 · Saugnapf und Finger im Optionsmenü]] | Opus, Sonnet |
| 05 | [[#05 · Auflösungswechsel und Butter-Gimmick]] | Sonnet, Opus |
| 06 | [[#06 · Inuit-Topf und Feuersteine]] | Opus, Sonnet |
| 07 | [[#07 · Inventar auf dem Car Planet]] | Sonnet |
| 08 | [[#08 · Wüstenrutsche]] | Sonnet |
| 09 | [[#09 · Frosch im Schloss-Universum]] | Opus, Sonnet |
| 10 | [[#10 · Uppercut des Schmieds]] | Opus, Sonnet |
| 11 | [[#11 · Pinguinstimme des Inuit]] | Sonnet |
| 12 | [[#12 · Clipping auf dem Motorrad]] | Sonnet, Opus |
| 13 | [[#13 · Alltagsroutine der Fahrzeuge]] | Opus, Sonnet |
| 14 | [[#14 · Arrogante Luxusfahrzeuge]] | Opus, Sonnet |
| 15 | [[#15 · Musik auf dem Car Planet]] | Sonnet |
| 16 | [[#16 · Schrottplatz-Ambiente ab der Landung]] | Sonnet |
| 17 | [[#17 · Reifenplanet mit Chromfelgen]] | Opus, Sonnet |
| 18 | [[#18 · Sitzen, Neigen, Rückwärtsschieben]] | Opus, Sonnet |

## Rahmen

- Keine neuen Pflichteingaben ohne Controller-Belegung. Optionen für Blitzlicht und reduzierte Bewegung gelten weiter.
- Frühere Funktionen bleiben, soweit dieser Plan sie nicht ändert.
- Alle neuen Werte, Zeiten, Effekte, Lautstärken und englischen Texte sind im Debug-Menü P einstellbar und in [[Debugmenu]] beschrieben.
- Bestehende Speicherstände bleiben gültig. Gespeichert wird nur am Speicherterminal.

## 01 · Kamera erst nach der Animation

- **Was:** Bugfix: Die Kamera ist erst steuerbar, wenn die Kameraanimation vollständig beendet ist. Vorher wirken weder rechter Stick noch Maus.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Übergangszeit bis zur freien Kamera.
- **Abnahme:** Dauerhaft ausgelenkter Stick und Mausbewegung ändern während der Animation nichts. Danach kein Sprung im Bild.

## 02 · Hahnenschrei bei Sonnenaufgang

- **Was:** Bei jedem Sonnenaufgang kräht ein Hahn, hörbar in jedem Biom.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Lautstärke, Tonhöhe, Versatz zum Sonnenaufgang, Testknopf.
- **Abnahme:** Genau ein Schrei pro Sonnenaufgang, in allen Biomen geprüft.

## 03 · Sonnenzeiten im Debug-Menü

- **Was:** Im Bereich Day/Night sind die Uhrzeiten für Sonnenaufgang und Sonnenuntergang einstellbar. Licht, Himmel und Hahn folgen ihnen.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Uhrzeit Sonnenaufgang, Uhrzeit Sonnenuntergang.
- **Abnahme:** Änderungen wirken sofort und mit Controller bedienbar. Kein Lichtsprung, auch bei extremen Werten.

## 04 · Saugnapf und Finger im Optionsmenü

- **Was:** Bugfix: Die Gummiseite des Saugnapfs zeigt zum Displayrand und liegt dort plan an. Kein Finger dringt in irgendeiner Phase durchs Display. Die Finger sind sauber in die Hand integriert und bewegen sich mit ihr, mit stimmigen Winkeln. Daumen und Zeigefinger fassen den Mini-Drehregler von gegenüberliegenden Seiten und drehen ihn mit.
- **Modelle (Opus):** Hand mit Daumenballen und gegliederten Fingern, bei Bedarf neu; Posen für Saugnapf halten, Regler greifen und drehen; Saugnapf neu ausrichten.
- **Regler (Debug-Menü P):** Saugnapf-Drehung und -Abstand, Beugewinkel je Finger, Daumenstellung, Griffweite, Abstand zum Display.
- **Abnahme:** Bilder jeder Pose frontal und seitlich bei 1280 × 800: Gummi am Rand, kein Clipping, keine Lücke zwischen Finger und Hand. Beim Drehen per Controller bleiben beide Kuppen am Regler.

## 05 · Auflösungswechsel und Butter-Gimmick

- **Was:** Bugfix: Nach einem Auflösungswechsel bleiben Kontraste, Farben, Lichter und Schatten wie vorher. Ursache beheben, nicht mit Farbwerten überdecken. Gimmick: Bei einem FPS-Limit von 120 oder höher streicht die Figur mit einem Messer über zarte Butter, dazu „Smooth as butter“.
- **Modelle (Opus):** Butterstück, Messer, Streichanimation mit sauberem Griff (Hand aus 04); die Butter gibt unter der Klinge nach.
- **Regler (Debug-Menü P):** Dauer und Tempo, Textdauer, Lautstärke, Knopf „Gimmick abspielen“.
- **Abnahme:** Vergleichsbilder derselben Szene bei Tag und Nacht: vor dem Wechsel, nach mehreren Wechseln, zurück auf 1280 × 800, ohne Unterschied in Licht und Farbe. Gimmick ab 120, nicht darunter.

## 06 · Inuit-Topf und Feuersteine

- **Was:** Bringt man den Fisch zum Topf, öffnet sich eine Luke, der Fisch fliegt hinein und brutzelt sicht- und hörbar. Die Feuersteine klopfen nicht, sondern schnetzen aneinander entlang; der Abrieb erzeugt Funken und daraus das Kochfeuer.
- **Modelle (Opus):** Topf mit beweglicher Luke, Flug des Fischs, Reibeanimation mit zwei Steinen, Abrieb, Funken, Flamme vom Glimmen bis zum Kochfeuer.
- **Regler (Debug-Menü P):** Lukentempo, Flugdauer und -höhe, Reibetempo, Striche bis zur Flamme, Funkenmenge, Brutzeldauer, Lautstärken.
- **Abnahme:** Bildfolge zeigt offene Luke, Fisch im Flug, Brutzeln. Steine bleiben in Kontakt, kein Klopfsound. Feuer erst nach den Funken. Kein Clipping.

## 07 · Inventar auf dem Car Planet

- **Was:** Mit der Landung auf dem Car Planet verliert man alle aufgehobenen Items; nur der Schneeanzug bleibt. So gewollt.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** An/Aus.
- **Abnahme:** Nach Landung und nach Laden auf dem Car Planet ist nur der Schneeanzug vorhanden. Kein Ablauf dort setzt ein verlorenes Item voraus.

## 08 · Wüstenrutsche

- **Was:** Die Rutsche bekommt alle fehlenden Collider. Ohne Schild erleidet man auf ihr Verbrennungsschaden.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Schaden pro Sekunde, Verzögerung, Brennsound, Warntext.
- **Abnahme:** Über die ganze Länge kein Durchfallen oder Hängenbleiben. Mit Schild kein Schaden, ohne Schild immer.

## 09 · Frosch im Schloss-Universum

- **Was:** Der Frosch bewegt sich in Froschsprüngen. Er schlägt beidhändig mit der Gitarre auf den Kopf der Figur; beim Treffer klingen Gitarrensaiten.
- **Modelle (Opus):** Hocke, Sprung, Landung; beidhändiger Gitarrenhieb.
- **Regler (Debug-Menü P):** Sprungweite, -höhe, -pause, Schlagtempo, Schaden, Lautstärke.
- **Abnahme:** Kein Gleiten am Boden. Beide Hände an der Gitarre, sie trifft den Kopf; Sound nur beim Treffer.

## 10 · Uppercut des Schmieds

- **Was:** Der Schmied schlägt einen Uppercut mit dem Schmiedehammer. Die Figur fliegt auf der Stelle hoch und fällt zurück, währenddessen ohne Steuerung. Beim Treffer ertönt ein Baseballschlag.
- **Modelle (Opus):** Uppercut des Schmieds; Flug und Landung der Figur.
- **Regler (Debug-Menü P):** Flughöhe, Flugdauer, Schaden, Lautstärke.
- **Abnahme:** Kein seitlicher Versatz. Steuerung erst nach der Landung wieder aktiv, auch unter niedrigen Decken sauber.

## 11 · Pinguinstimme des Inuit

- **Was:** Alle menschlichen Laute des Inuit werden durch inhaltlich passende Pinguinlaute ersetzt. Magenknurren bleibt.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Lautstärke und Tonhöhe je Anlass, Testknöpfe.
- **Abnahme:** In keiner Situation ist noch ein menschlicher Laut zu hören.

## 12 · Clipping auf dem Motorrad

- **Was:** Bugfix: Figur und Inuit durchdringen sich auf dem Motorrad nicht mehr.
- **Modelle (Opus):** Sitz- und Haltepose anpassen.
- **Regler (Debug-Menü P):** Sitzversatz und Armhaltung je Figur.
- **Abnahme:** Kein Clipping beim Fahren, Bremsen, Springen, Landen und in Kurven.

## 13 · Alltagsroutine der Fahrzeuge

- **Was:** Fahrzeuge wählen zufällig Ziele: Tiefgarage, per Aufzug in Villa oder Appartement, Benzincafé (chillen, Benzin trinken), Boxenstopp (Pflege wie beim Friseur). Unterwegs unterhalten sie sich. Flugmaschinen heben ab, fliegen und landen. Vorhandene Appartements, Landeplätze, Café und Reifen-Friseur ausbauen, nicht doppeln.
- **Modelle (Opus):** Tiefgarage mit Einfahrt, Fahrzeugaufzug, Villa, Trinkplätze, Pflegegeräte; Animationen für Trinken, Reden, Pflege, Start und Landung.
- **Regler (Debug-Menü P):** Fahrzeugzahl, Häufigkeit je Ziel, Aufenthaltsdauer, Fahr-, Aufzug- und Flugtempo, Gesprächshäufigkeit, Lautstärken, Knopf „Ziel erzwingen“.
- **Abnahme:** Jedes Ziel per Knopf auslösbar und im Bild belegt. In 10 Minuten kommt jede Aktivität vor, nichts steckt fest oder fährt durch Wände. 60 Bilder/s bei 1280 × 800.

## 14 · Arrogante Luxusfahrzeuge

- **Was:** Alle Luxusfahrzeuge schauen arrogant und verhalten sich so.
- **Modelle (Opus):** Halb gesenkte Lider, gehobene Front, abschätziger Blick, Wegdrehen.
- **Regler (Debug-Menü P):** Lidstellung, Blickabstand, Reaktionshäufigkeit, Sprüche, Lautstärke.
- **Abnahme:** Jeder Luxusfahrzeugtyp ist bei 1280 × 800 erkennbar arrogant; andere Fahrzeuge nicht.

## 15 · Musik auf dem Car Planet

- **Was:** Auf dem Car Planet spielt keine Biom-Musik. In der Stadt läuft die eigene „Reiche Fahrzeuge Musik“.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Lautstärke, Ein- und Ausblendzeit, Stadtbereich.
- **Abnahme:** Außerhalb der Stadt keine Biom-Musik, auch nach dem Laden. In der Stadt nur das neue Stück, Übergänge ohne Knacken.

## 16 · Schrottplatz-Ambiente ab der Landung

- **Was:** Bugfix: Das Ambiente beginnt im Moment des Aufsetzens der Zelle auf dem Schrottplatz, nicht erst nach der Landeszene.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Lautstärke, Einblendzeit.
- **Abnahme:** Schon während der Landeszene hörbar, ohne Neustart an deren Ende.

## 17 · Reifenplanet mit Chromfelgen

- **Was:** Während des Zellenflugs dreht sich der Reifenplanet wie ein Sportwagenreifen; seine polierten Chromfelgen blitzen.
- **Modelle (Opus):** Reifenplanet mit Profil und Chromfelgen auf beiden Seiten, Glanzlichter.
- **Regler (Debug-Menü P):** Drehtempo, Glanz, Blitzhäufigkeit.
- **Abnahme:** Drehung und Felgen sind bei 1280 × 800 klar erkennbar. Blitzen folgt der Blitzlicht-Option.

## 18 · Sitzen, Neigen, Rückwärtsschieben

- **Was:** Nachbesserung: war schon beauftragt, fehlt aber oder ist unvollständig; zuerst die Ursache klären. Figur und Inuit sitzen richtig (Gesäß auf der Bank, Füße auf den Rasten, Hände am Lenker bzw. am Fahrer). In Kurven neigen sich Motorrad und beide Körper nach innen. Beim Rückwärtsschieben schiebt die Figur sichtbar mit den Füßen, der Inuit geht in der Haltung mit.
- **Modelle (Opus):** Sitzposen, Neigung links und rechts, Schrittzyklus, Übergänge.
- **Regler (Debug-Menü P):** Sitzposition je Figur, Neigewinkel und -tempo, Schritttempo und -weite, Knopf zum Festhalten jeder Pose.
- **Abnahme:** Gerenderte Bilder aus dem laufenden Spiel: jede Pose seitlich und von hinten, Schieben als Bildfolge, ohne Clipping. Ohne diese Bilder gilt der Punkt als offen.
