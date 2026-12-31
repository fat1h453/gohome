---
tags:
  - ki-auftrag
  - go-home
status: 24 bis 29 und 34 offen, 05 Auflösungswechsel offen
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
| 19 | [[#19 · Biene: Stachel per angeschlichenem Schlag]] | Opus, Sonnet |
| 20 | [[#20 · Stachel-Pickup und Grapple aus der Fusion]] | Opus, Sonnet |
| 21 | [[#21 · Seil unter dem Rucksack]] | Opus, Sonnet |
| 22 | [[#22 · CO2-Bläschen wandern in die Nase]] | Sonnet, Opus |
| 23 | [[#23 · Spielzeit ab dem Flugzeugabsturz]] | Sonnet |
| 24 | [[#24 · Cozy Sequenzen ab dem Cell Launch]] | Sonnet, Opus |
| 25 | [[#25 · Autosounds in der Stadt]] | Opus |
| 26 | [[#26 · Autoradio]] | Opus |
| 27 | [[#27 · Bremsen, Reifenqualm, Gummiabrieb]] | Opus |
| 28 | [[#28 · Umgebung und Ambiente der Stadt]] | Opus |
| 29 | [[#29 · Luftverkehr über der Stadt]] | Opus |
| 30 | [[#30 · Feste Kamera auf dem Motorrad]] | Opus |
| 31 | [[#31 · Figurenhöhe je Fahrzustand]] | Opus |
| 32 | [[#32 · Lean auf dem Motorrad (höchste Priorität)]] | Opus |
| 33 | [[#33 · Debug-Menü neu gliedern]] | Opus |
| 34 | [[#34 · Butter-Animation knackiger]] | Opus |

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

## 19 · Biene: Stachel per angeschlichenem Schlag

- **Was:** Die Biene im Herbstbiom gibt den Stachel nicht mehr per E her, sondern durch einen angeschlichenen Schlag wie beim Känguru. Sie fliegt weg und lässt den Stachel fallen. Übriges Verhalten bleibt gleich.
- **Modelle (Opus):** Trefferreaktion und Wegflug der Biene, fallender Stachel.
- **Regler (Debug-Menü P):** Anschleichabstand, Trefferreichweite, Fluchttempo, Wurfweite des Stachels, Lautstärken.
- **Abnahme:** E entnimmt nichts mehr. Ohne Anschleichen kein Stachel. Treffer: Biene flieht, genau ein Stachel fällt. Bei 1280 × 800 mit Controller geprüft.

## 20 · Stachel-Pickup und Grapple aus der Fusion

- **Was:** Der Stachel bekommt beim Aufheben dieselben Effekte und Animationen wie die übrigen Items. Die Kombinieren-Animation bleibt. Bugfix: Ihr Ende zeigt ein fertiges Grapple statt Seil und Stachel ineinandergeclippt.
- **Modelle (Opus):** Fertiges Grapple (Stachel als Haken sauber am Seil verknotet), Endphase der Kombinieren-Animation.
- **Regler (Debug-Menü P):** Pickup-Dauer und Effektstärke, Lautstärke, Dauer der Endphase, Sitz des Hakens am Seil.
- **Abnahme:** Pickup wirkt wie bei anderen Items. Bilder des Animationsendes und des Grapples in der Hand bei 1280 × 800: kein Clipping.

## 21 · Seil unter dem Rucksack

- **Was:** Das Seil hängt nicht mehr links an der Figur, sondern unter dem Rucksack.
- **Modelle (Opus):** Zusammengerolltes Seil mit Befestigung unter dem Rucksack.
- **Regler (Debug-Menü P):** Versatz, Drehung, Größe, Schwingstärke.
- **Abnahme:** Bilder von hinten und beiden Seiten bei 1280 × 800: links nichts mehr. Kein Clipping beim Laufen, Springen, Ducken und Sitzen.

## 22 · CO2-Bläschen wandern in die Nase

- **Was:** Die CO2-Bläschen aus den Atmungsfächern ziehen in die Nase der Figur. Der Effekt an der HP-Kugel bleibt.
- **Modelle (Opus):** Bläschen und Zielpunkt an der Nase, falls nicht vorhanden.
- **Regler (Debug-Menü P):** Menge, Größe, Tempo, Bogenhöhe, Nasenversatz, Lautstärke.
- **Abnahme:** Bläschen enden in jeder Blickrichtung und auch in Bewegung an der Nase. HP-Effekt unverändert. Reduzierte Bewegung wird beachtet.

## 23 · Spielzeit ab dem Flugzeugabsturz

- **Was:** Das Debug-Menü zeigt die Spielzeit (Playtime), gezählt ab dem Flugzeugabsturz. Pausen zählen nicht; der Wert übersteht Speichern und Laden.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Anzeige Stunden:Minuten:Sekunden, Knopf "Zurücksetzen".
- **Abnahme:** Vor dem Absturz steht 0. Zählt danach weiter, auch nach dem Laden. Alte Speicherstände bleiben gültig. Mit Controller ablesbar bei 1280 × 800.

## 24 · Cozy Sequenzen ab dem Cell Launch

- **Was:** Ab der Cell-Launch-Sequenz entfallen alle inszenierten Kamerafahrten und Zooms; die Spielkamera bleibt ruhig. Die Schrottplatz-Landung sieht genau wie die spielbare Schrottplatzszene aus (Umgebung, Wetter, Ambiente, Licht, Fahrzeuge) und geht fließend ins Gameplay über.
- **Modelle (Opus):** Landung und Ausstieg der Zelle in der echten Spielszene, falls anzupassen.
- **Regler (Debug-Menü P):** Kameraabstand und -höhe während der Sequenzen, Landedauer, Übergangszeit zur Steuerung.
- **Abnahme:** Keine Fahrt und kein Zoom ab dem Launch. Bildvergleich letztes Sequenzbild und erstes Spielbild bei 1280 × 800: kein Sprung in Kamera, Wetter, Licht oder Fahrzeugen; Ambiente läuft durch. Reifenplanet (17) bleibt im Flug erkennbar. Überspringen mit Controller wie bisher.

## 25 · Autosounds in der Stadt

- **Was:** Die Stadt klingt lebendiger: Motoren, Sportwagen (Hochdrehen, Vorbeifahren, Gangwechsel) und gelegentliches Auspuffknallen, räumlich am jeweiligen Fahrzeug.
- **Modelle (Opus):** Auspuffflamme und Rauchstoß zum Knallen.
- **Regler (Debug-Menü P):** Lautstärke und Tonhöhe je Geräusch, Häufigkeit, Hörweite, Stimmenzahl, Testknöpfe.
- **Abnahme:** Jedes Geräusch per Knopf hörbar, in der Stadt ohne Dauerlärm, außerhalb still. Flamme folgt der Blitzlicht-Option. 60 Bilder/s bei 1280 × 800.

## 26 · Autoradio

- **Was:** Aus der Stadt und ihren Fahrzeugen klingt Radio: Senderrauschen, Funksignale, Radiosprecher und hörbares Drehen am Senderregler beim Wechsel.
- **Modelle (Opus):** Radio mit drehendem Senderregler und wandernder Frequenznadel.
- **Regler (Debug-Menü P):** Lautstärke, Senderwechsel-Intervall, Rauschen, Signalhäufigkeit, Sprechertexte (Englisch), Testknöpfe.
- **Abnahme:** Wechsel klingt nach Regler und Rauschen ohne Knacken. Sprecher verdecken die Stadtmusik (15) nicht.

## 27 · Bremsen, Reifenqualm, Gummiabrieb

- **Was:** Starkes Bremsen quietscht, die Reifen qualmen und hinterlassen Gummispuren, beim Motorrad und bei den Stadtfahrzeugen.
- **Modelle (Opus):** Qualmwolken, Bremsspur, Gummikrümel.
- **Regler (Debug-Menü P):** Bremsschwelle, Qualmmenge und -dauer, Spurlänge und -lebenszeit, Lautstärke, Tonhöhe.
- **Abnahme:** Effekte nur beim starken Bremsen, Spuren liegen plan am Boden und verblassen. Mit Controller bei 1280 × 800 und 60 Bildern/s geprüft.

## 28 · Umgebung und Ambiente der Stadt

- **Was:** Die Umgebungsmodelle und das Ambiente der Stadt erreichen dieselbe Modellqualität wie ihre Fahrzeuge.
- **Modelle (Opus, Blender-MCP):** Gebäude, Straßen, Laternen, Schilder, Stadtmobiliar und Details überarbeiten.
- **Regler (Debug-Menü P):** Detaildichte, Lichter (Stärke, Farbe), Ambiente-Lautstärke.
- **Abnahme:** Vorher-Nachher-Bilder aus dem Spiel bei 1280 × 800; keine schlichten Platzhalter mehr. 60 Bilder/s, Weltdaten und `Rand`-Reihenfolge unverändert.

## 29 · Luftverkehr über der Stadt

- **Was:** Polizeihubschrauber, Nachrichtenhubschrauber und Zeppelin ziehen über die Stadt.
- **Modelle (Opus, Blender-MCP):** Alle drei mit drehenden Rotoren bzw. Propellern; Suchscheinwerfer (Polizei), Kamera (Nachrichten), Werbefläche (Zeppelin).
- **Regler (Debug-Menü P):** Anzahl, Höhe, Tempo, Route, Scheinwerfer, Lautstärke, Knopf zum Herbeirufen.
- **Abnahme:** Jeder Typ klar erkennbar, kein Durchfliegen von Gebäuden, Rotorklang räumlich, Blinklichter folgen der Blitzlicht-Option.

## 30 · Feste Kamera auf dem Motorrad

- **Was:** Auf dem Motorrad ist die Kamera nicht manuell steuerbar; sie folgt automatisch. Nach dem Absteigen ist sie wieder frei.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Abstand, Höhe, Neigung, Folgetempo, Übergangszeit.
- **Abnahme:** Rechter Stick und Maus wirken beim Fahren nicht. Auf- und Absteigen ohne Bildsprung.

## 31 · Figurenhöhe je Fahrzustand

- **Was:** Bugfix: Im Stand auf dem Motorrad sitzt die Figur zu tief. Jeder Fahrzustand (Free, Sit, Idle und alle weiteren) bekommt eine eigene Höheneinstellung.
- **Modelle (Opus):** Sitzposen anpassen, falls die Höhe allein nicht reicht.
- **Regler (Debug-Menü P):** Höhe je Zustand und Figur (Char, Inuit), Knopf zum Festhalten jedes Zustands.
- **Abnahme:** Seitenbilder jedes Zustands: Gesäß liegt auf der Bank, kein Einsinken, kein Schweben. Übergänge ohne Sprung.

## 32 · Lean auf dem Motorrad (höchste Priorität)

- **Was:** Größter Bug: Beim Neigen verlieren Char und Inuit den Kontakt zum Motorrad und glitchen heraus. Beide neigen sich mit dem Motorrad als eine Einheit um denselben Drehpunkt. War Teil von 18; zuerst die Ursache klären.
- **Modelle (Opus):** Neigeposen links und rechts, falls nötig.
- **Regler (Debug-Menü P):** Neigewinkel, Neigetempo, Drehpunkthöhe, Sitzversatz je Figur, Knopf zum Festhalten links und rechts.
- **Abnahme:** Bildfolgen aus dem laufenden Spiel von hinten und seitlich, volle Neigung beidseitig, schneller Richtungswechsel, Bremsen und Sprung: Gesäß, Füße und Hände bleiben am Platz. Ohne diese Bilder gilt der Punkt als offen.

## 33 · Debug-Menü neu gliedern

- **Was:** Das Debug-Menü erhält logische, praktische Überpunkte (z. B. Figur, Motorrad, Fahrzeuge und Stadt, Sound, Kamera, Wetter und Tageszeit, Items). Alle neuen Werte stehen darin. Die aktuell gespeicherten Werte des Nutzers bleiben erhalten.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Auf- und zuklappbare Überpunkte.
- **Abnahme:** Vor dem Umbau alle gespeicherten Werte sichern, danach vergleichen: kein Wert verloren oder verändert, Schlüssel unverändert. Vollständig mit Controller bedienbar bei 1280 × 800. [[Debugmenu]] folgt der neuen Gliederung.

## 34 · Butter-Animation knackiger

- **Was:** Nachbesserung zum Gimmick aus 05: Die „Smooth as butter“-Animation ist zu janky. Sie wird kürzer, knackiger und deutlich detaillierter: klares Ansetzen, ein flüssiger Streich, sauberes Ausklingen.
- **Modelle (Opus, Blender-MCP):** Hand mit sauberem Griff, Messer, Butter mit nachgebender Oberfläche und aufrollender Locke, Glanz auf Klinge und Schnittfläche; Zwischenposen ohne Ruckeln.
- **Regler (Debug-Menü P):** Gesamtdauer, Tempo je Phase (Ansetzen, Streichen, Ausklingen), Tiefe der Butterverformung, Textdauer, Lautstärke, Knopf „Gimmick abspielen“.
- **Abnahme:** Spürbar kürzer als bisher. Bildfolge aus dem laufenden Spiel bei 1280 × 800 und 60 Bildern/s: keine Sprünge, kein Clipping, Messer bleibt fest in der Hand. Weiterhin erst ab FPS-Limit 120.
