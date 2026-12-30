---
tags:
  - dokumentation
  - go-home
beschreibung: Entscheidungen und Annahmen
---

# Festlegungen und noch offene Entscheidungen

[[CLAUDE|Kontext]] · [[KI-PLAN|Aktueller Hauptplan]] · [[ENTWICKLER|Technische Grenzen]]

Diese Festlegungen liegen dem Quellstand zugrunde. Sie ersetzen keine spätere gestalterische Entscheidung. Alle Zahlen in den KI-Plänen sind einstellbare Ausgangswerte, sofern sie nicht ausdrücklich den vorhandenen Quellstand beschreiben.

| Frage | Arbeitsannahme | Begründung |
|---|---|---|
| Wer ist der Entwickler-Affe? | Der vorhandene Erfinder. Das Seil trägt jetzt das Känguru. | Er ist bereits mit Magnetanalyse und Herstellung verbunden. |
| Was ist das Inventory Terminal? | Der vorhandene Monitor mit Rezept- und Teilesymbolen erhält ein festes Gehäuse links am Wrack. | Im Spielcode ist dafür `DrawCraftMonitor` vorhanden. Ein zusätzliches Inventarsystem würde die gewünschte Logik ändern. |
| Worauf bezieht sich der Magnetradius? | Auf den Abstand zum Entwickler, auch wenn er gerade um das Wrack läuft. | So ist das Treffen mit dem Affen der Auslöser. Die spätere Reichweite der Werkstatt bleibt unabhängig. |
| Wann ist links tatsächlich links? | Beim Blick von der Startseite auf das Wrack. | Diese Achse bleibt unabhängig von der frei drehbaren Kamera. |
| Was bedeutet „frösteln“? | Sichtbares Zittern, Atem und zugehörige Geräusche im Gewitter. | Der bisherige Sturz bleibt garantiert. Es kommt kein zusätzlicher Kältetod im Flug hinzu. |
| Welcher Klimaschaden bleibt? | `cfg.desert × cfg.exposure` pro Sekunde. Das Sprühen beseitigt bei Grundeinstellung den additiven Hitzeanteil vollständig. | Das entspricht der Trennung in `Climate`. Rechenbeispiel in Kapitel 3. |
| Ist vor dem Diamanten eine Fahrt möglich? | Ja, sobald der Schild im Inventar liegt. Erst der fertige, verstaute Diamant erlaubt den Auswurf. | Die Voraussetzung für die Fahrt bleibt unabhängig von der Voraussetzung für die Abholung. |
| Wie hängen neue Antenne und Funkgerät zusammen? | Das Gerät hat eine ausklappbare Ersatzantenne. Es fliegt aus einem der beiden Mäuler direkt zum Spieler. | Ein gelungener Sprung reicht für den neuen Ruf. Kein zusätzliches Sammelobjekt. |
| Wie lange dauert der zweite Ruf? | Zufällige 3–8 Sekunden bis zum Anflug als Startwert. Der Ablauf entspricht dem ersten Ruf. Beide Zeiten sind separat änderbar. | 100 HP geteilt durch 2,65 HP/s ergeben knapp 38 s ohne Heilung. Die bisherigen 2–7 Minuten wären am Fundort selbst mit Kühlung zu lang. |
| Was bedeutet „für immer“ beim Troll? | Nach dem K. o. bleibt der Troll in dieser Partie dauerhaft an der Sturzstelle. Ein danach gesicherter Stand erhält sie über Neustarts. | Das bestehende Spiel speichert nur rechts am Wrack. Wer einen früheren Stand lädt, kehrt zu dessen Zeitpunkt zurück. Bei alten Daten ohne Sturzort ist einmalig ein Ersatzort nötig. |
| Wie endet die Szene? | Der Spieler und der Inuit bleiben gemeinsam in der gelandeten Zelle. Eine englische Schlusszeile erscheint. Pause und Beenden bleiben möglich. | Die Geschichte nach der Landung ist ausdrücklich offen. |

## Auslegungen zu KI-PLAN.md

| Punkt | Arbeitsannahme | Begründung |
|---|---|---|
| 2 · Entwickler-Affe | Er darf dichter an das Wrack als andere Tiere. | Sonst könnte er es nicht untersuchen. |
| 9 · Pilotensitz | „Kopfüber“ ist der gewünschte Zustand: Der Sitz hängt an der Kuppel und jede Hälfte trägt einen halben Sitz. Während des Flugs bleiben die Hälften leicht geteilt. | Der Sitz muss mit der Kuppel aufgehen. |
| 11 · Magnetanalyse | Der Affe analysiert den Magneten zuerst in der Hand. Danach bringen Schmetterlinge das Terminal. | Damit steht vorher kein Terminal am Wrack. |
| 13 · Schildwerte | Kleine Tiere werden vollständig abgewehrt, große teilweise. Alle Anteile sind je Art einstellbar. | Der Plan nennt keine Zahlen. |
| 14 · Kühlung | Der Wasserbogen senkt die Hitze. Durst und Grundschaden der Wüste laufen weiter. | Entspricht der bisherigen Trennung in `Climate`. |
| 18 · Levelpunkte | Vorgabe ist an, wie bisher. | Der Plan verlangt eine Option. |
| 20 · Fahrzeuge | Alle Autos sind eigene Entwürfe ohne Marken. | Keine fremden Marken im Spiel. |

## Auslegungen zum Kapselroboter

| Punkt | Festlegung | Grund |
|---|---|---|
| Ort | Der Roboter schwebt im All und ruft das Flugzeug dorthin. | Passt zum bisherigen Hintergrund des Figureneditors. |
| Mitflug | Er legt sich mit der Figur im Bauch bäuchlings auf das Dach, Kopf nach vorne, Düsen nach hinten. | Auftrag vom 28.12.2026: Er dient als zusätzliches Triebwerk und ist beim Absturz dabei. |
| Rechte Seite | Zahnrad und roter Knopf sitzen auf der rechten Seite des Roboters, im Bild also links. | Auftrag vom 28.12.2026: seine rechte Seite, seine rechte Hand. |
| Welche Auswahl | Der Schlag gilt für Modell, Haut, Frisur, Farben und Winteransicht, nicht für die Nahansicht. | Nur diese Auswahlen ändern die Figur. |
| Schlag | Kein Ausholen. Die Handfläche trifft 0,04 s nach dem Klick, rund zwei bis drei Bilder. 0 ist einstellbar. | Auftrag vom 28.12.2026: direkt. Mit wenigen Bildern Weg springt der Arm nicht. |
| Schnelle Klicks | Jeder Klick löst einen Treffer aus, die Hand federt dafür kurz vom Knopf zurück. | Der Klang gehört direkt zur Auswahl. |
| Narben | Verheilende Schnitte, zwei davon genäht. Die Augen bleiben frei. Sie heilen im Spiel nicht. | Das Gesicht bleibt lesbar und erwachsen, die Verletzungsstufen nach HP kommen dazu. |
| Bauchhöhe | 0,24 m höher. Schultern, Hals und Kopf rücken mit, das Zahnrad bleibt unten. Die Kamera steht dafür 0,4 m weiter weg. | Der ganze Roboter bleibt bei 1280 × 800 im Bild. |
| Neue Kleidung | Auch LEDs, HP-Anzeige und Antenne sind im Editor heil. | Nagelneu gilt für die ganze Ausrüstung. |
| Terminal | Der grüne Speicherknopf auf dem linken Unterarm ruft das Flugzeug, darüber erscheint eine Anzeige. | Man erkennt den Arm später am Wrack wieder. |
| Kopf | Der Kopf ist das Speicherterminal. Am Roboter ist es heil und zeigt ein Gesicht, beim Aufprall bricht die bekannte Ecke ab. | Auftrag vom 28.12.2026. Man erkennt am Wrack den ganzen Helfer wieder. |
| Größe des Kopfs | Am Roboter 80 % der Größe am Wrack. Im Flug wächst er weich auf `termSize`. | Die Schrift am Terminal bleibt lesbar, der Roboter wirkt nicht kopflastig. |
| Zerstörung | Alle übrigen Teile verglühen nach 1,7 s. | Es bleiben keine neuen Hindernisse am Wrack. |
| Überspringen | Jede Taste beendet den Ablauf nach einer halben Sekunde. | Bei einer neuen Partie muss niemand warten. |

## Suche im Debug-Menü

| Punkt | Festlegung | Grund |
|---|---|---|
| Umfang | Regler, Schaltflächen, Hinweise und Spieltexte aller Seiten | Volltextsuche über das ganze Menü. |
| Sprache | Gesucht wird in den englischen Namen und den Speichernamen. | Das Menü ist englisch. Die deutschen Beschreibungen stehen nur in Debugmenu.md. |
| Mehrere Wörter | Alle müssen vorkommen, in beliebiger Reihenfolge. | Weitere Wörter grenzen die Treffer ein. |
| Story-Sprünge | Die Schaltflächen der vier Reiseseiten erscheinen einmal, unter Dragon Duel. | Sie sind auf allen vier Seiten gleich. |
| Schließen | Esc und B leeren zuerst die Suche. P und View schließen sofort und behalten den Begriff. | Man kehrt nach einem Versuch im Spiel zu denselben Treffern zurück. |

## Für die Fortsetzung zurückgestellt

KI-PLAN3.md hat entschieden, dass die Fahrzeuge die Zelle öffnen. Offen bleibt, wie es nach der Kopflandung weitergeht. Bis dahin weder eine neue Quest noch einen weiteren Planeten anlegen.

## Auslegungen zum früheren Plan · Zellflug und Figuren

- Die Kriegsmusik läuft vom Zauber bis zum Abheben, die Trompeten vom Universum bis zum Einschlag. Danach gehört das Bild ohne Musik den Fahrzeugen.
- Als Aufprall zählen auch der Einschlag auf dem Autoplaneten und zwei leisere Hüpfer im Krater.
- Die Figur springt mit einem Kopfsprung ein, damit sie nicht im Sitz umklappt. Beim Aussteigen dreht sie sich zurück.
- Der Schildkrötenschild bleibt im Netz bei der Figur und liegt auf ihrer Hüfte. Unter ihr wäre kein Platz.

## Auslegungen zu KI-PLAN2.md

- Das Bildrauschen dauert 0,4 s und ersetzt solange Gesicht und Text. Ohne Blitzlicht bleibt es ein ruhiges Bild.
- Random würfelt alles, was der Editor anbietet. Der Roboter schlägt dafür einmal auf den Knopf. Zusätzlich zum Knopf im Fenster gelten X am Controller und R auf der Tastatur.
- Als Tiere gelten auch Reittiere, Hofstaat, Elf und Troll mit Tierkopf. Proportionen, Farben und Ausrüstung bleiben, neu sind Form, Oberfläche und Augen.
- Der Schuh rollt über seine Spitze statt über den Ballen. Deshalb hebt die Ferse etwas weniger, dafür steckt die Spitze nicht mehr im Boden.

## Auslegungen zu KI-PLAN3.md

- Die Fahrzeuge behalten Größe, Farben und Eigenheiten. Neu sind Form, Oberfläche und Details.
- Der Bagger hat ebenfalls Augen bekommen, damit er neben dem Autokran nicht als einziges Fahrzeug leblos wirkt.
- Der Kran hebt kein Schrottauto mehr, er wartet auf die Zelle.
- Die Tür reißt ganz ab und bleibt am Haken liegen.
- Beide kippen nach dem Kopfstand auf den Rücken und bleiben kurz mit Sternen liegen. Danach stehen sie auf.
- Die Angel geht bei der Bruchlandung scheinbar verloren und wird nicht mehr gezeichnet, im Kopfstand steckte sie sonst im Boden. Der Besitz bleibt erhalten.
- Ist auf dem Schrottplatz kein Platz mehr frei, bleiben überzählige Fahrzeuge weg.


## Arbeitsannahme · Kartenmodelle

„Heute bereits neu modelliert“ umfasst die Assets aus `HeroModels`, `VehicleModels`, `WorkshopModels` und `VoyageModels` sowie die neuen Tiere. Figuren-Ausrüstung bleibt auch dann ausgenommen, wenn sie in der Welt liegt.

- Greifhaken, Seil, Angel, Stachel, Fanggeschirr, Handschuh und Stiefel zählen als Ausrüstung.
- Zur Karte zählen auch Holzburg, Riff und Gorillaplanet, weil der Spieler sie betritt.
- Das Feuer der Elfen und der brennende Baum, den Figuren tragen, bleiben unverändert.
- Himmel, Meer und Lichteffekte sind keine Modelle der Karte und bleiben unverändert.
- Die Größenregler ändern nur das Bild und nicht die Kollision.

## Auslegungen zu Känguru, Schnecke und Hologramm-Menü

- Es gibt genau ein Känguru je Welt. Im Dschungelfrieden wird es wie die anderen Tiere friedlich und springt weiter.
- Der Schlag wirkt nur aus dem toten Winkel hinter dem Känguru. Vorne prallt er ab und der Tritt folgt.
- Fängt der Schildkrötenschild den Tritt ab, bleibt ein Teil des Rückstoßes.
- Überfahrene Tiere liegen platt da und verschwinden dann wie andere besiegte Tiere.
- Fehlt neben der Figur der Platz für die Kamera, schwebt die Tafel direkt vor der Kamera. Das Menü öffnet sich also immer.
- Tastatur und Controller lösen dieselben Gesten aus wie die Maus. Die Eingabe wirkt sofort, die Hand zeigt sie nur.
- Bei reduzierter Bewegung blendet die Kamera über, statt zu fahren.
- Die Auflösung gilt sofort nach Apply, danach laufen die 3 Sekunden.
- Das Steam Deck meldet ohne Dock einen Bildschirm. Dann steht dort ein einzelner Monitor.

## Auslegungen zu Schrottplatz, Schild und Wölfen

- „Stets am Wölfe bekämpfen“ heißt: Solange der Inuit wach vor dem Iglu steht, greifen ihn Wölfe an und er wehrt sie ab. Die Wölfe können ihn nicht besiegen. Schläft er, ist er gefangen oder unterwegs, ruht der Kampf.
- Kommt die Figur einem Wolf näher als 4,5 m, wird sie zur Beute.
- Auf dem Schrottplatz läuft die Figur frei, Aufgaben gibt es dort noch nicht. Der Zaun ist unüberwindbar, das Tor bleibt verschlossen.
- Der Inuit folgt der Figur unbewaffnet. Seine Waffe blieb in der Burg.
- Nach einem Tod auf dem Schrottplatz beginnt das Kapitel wieder bei der Königin, außer ein Kanister rettet die Figur an Ort und Stelle.
- Gespeichert wird weiterhin nur am Terminal neben dem Wrack.
- „To be continued“ erscheint nach der Freigabe für 5 s.
- Die Westerngitarre beginnt schon mit der Bergung durch den Autokran.

## Auslegungen zu Daumen, Warnung und Menühand

- „Arm soll nicht zu sehen sein. Nur beim Klicken“: Zwischen zwei Eingaben ist keine Hand im Bild. Bei jeder Eingabe, auch mit dem Controller, kommt sie kurz. Das Schlagen nach Apply bleibt 3 s.
- „Vollbild-Wischgeste“ meint die Zweifinger-Geste beim Umschalten von Fullscreen.
- Die Warnung erscheint bei jedem Quit, auch direkt nach dem Speichern. Die Auswahl liegt zuerst auf „Oh sh#@“.
- Punkt 9 des Auftrags war leer.

## Auslegungen zu Armen, Elfen und Laser (30.12.2026)

- „Laserpistole“ ist die Pistole des Inuit, die einzige Pistole im Spiel. Die Figur wirft Schneebälle.
- Elfen: In Winterkleidung gilt der Klimaschaden wie im Dschungel; die frühere Heilung durch die Elefanten ist auf 0 gestellt, sonst höbe sie ihn auf.

## Auslegungen zu landenden Tieren und Auflösung (30.12.2026)

- Rückfrage beantwortet: Es landen Papageien, nachts zusätzlich Glühwürmchen. Der Auflösungsfehler zeigt sich als zu dunkles Bild ohne Schatten.
- Nachts landen auch die Papageien (abschaltbar).
- Rennen, Zielen, Werkzeugwechsel, Gespräch und Treffer zählen als „andere Aktion“, Umsehen mit der Kamera nicht.
- Die Liste wählt nur aus, Apply übernimmt wie bisher.

## Auslegungen zum Cloud-Auftrag mit 10 Punkten (30.12.2026)

- **Pinguin:** Die Kleidung bleibt samt Stiefelschäften, darunter schauen Schwimmfüße heraus. Die Flossen halten Waffe und Bauch wie bisher die Hände. Die Texte nennen ihn weiter Inuit.
- **Motorrad:** Es gibt keinen Sturz. Eine unsaubere Landung kostet Tempo und lässt es schlingern, der Straßenrand bremst. Gas liegt auf RT oder W, Bremse auf LT oder S, Hinterradbremse auf A oder Leertaste.
- **Ritterplanet:** Hügel nur dort, wo keine festen Orte und Wege liegen. Alte Stände setzen Troll und Schild beim Laden auf den neuen Boden.
- **Figureneditor:** Die Überschriften der Zeilen bleiben über Texts einstellbar, leer verschwinden sie. Die Bedienhinweise unten sind ab Werk aus (`Show control hints`).
- **Bärte:** Wer ohne Bart eine Bartfarbe wählt, bekommt einen Bart. Barttyp 0 ist der bisherige Vollbart.
- **Hahn:** Er kräht nur auf dem Heimatplaneten, zweimal, sobald es hell wird. Entscheidend ist die Helligkeit, nicht eine feste Uhrzeit.
- **Respawnkanister:** Stirbt die Figur in einer anderen Welt, hilft der Kanister an Ort und Stelle, statt sie nach Hause zu holen.
- **Papageien im Schneeanzug:** Schulterplätze weichen auf die Kapuze aus, wenn sie die Schulter verdeckt.
- **CSharpier** lief nicht, weil das .NET SDK fehlt und laut Projektregel nichts installiert wird.

## Auslegungen zur Etappe Car Planet (KI-Plan 01 bis 16)

- **A-Taste:** Vor der Wäsche zieht sie weiter die Hinterradbremse. Danach springt A (Leertaste), gebremst wird hinten mit X (linke Shift).
- **Schieben:** Höchsttempo ist der vorhandene Regler „Pushing backwards with the legs“.
- **Laden nach dem Schrankenbruch:** Der Highway bleibt zu. Damit man nicht ausgesperrt ist, führt der Sprung über den Zaun dann direkt in die Stadt.
- **Speichern:** Wäsche und Schranke stehen nur nach einem Besuch am Speicherterminal im Spielstand.
- **Sprung:** Gesprungen wird in der Stadt und auf dem Highway, nicht bei der ersten Fahrt auf dem Schrottplatz.
- **Neuer Sprungbereich:** ein Pokalgarten hinter einer niedrigen Mauer.
- **Waschstraße:** Der vorhandene Waschpalast ist die Waschstraße.
- **ESC-Menü zu Fuß:** Es richtet sich nach der Blickrichtung der Figur, auf dem Motorrad nach der Fahrtrichtung.
