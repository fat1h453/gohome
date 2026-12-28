# Festlegungen und noch offene Entscheidungen

[Kontext](CLAUDE.md) · [Vier Arbeitsaufträge](KI-PLAN.md) · [Technische Grenzen](ENTWICKLER.md)

Diese Festlegungen liegen dem Quellstand zugrunde. Sie ersetzen keine spätere gestalterische Entscheidung. Alle Zahlen in den KI-Plänen sind einstellbare Ausgangswerte, sofern sie nicht ausdrücklich den vorhandenen Quellstand beschreiben.

| Frage | Arbeitsannahme | Begründung |
|---|---|---|
| Wer ist der Entwickler-Affe? | Der vorhandene Erfinder und frühere Seilträger. | Er ist bereits mit Magnetanalyse und Herstellung verbunden. |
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
| Mitflug | Er stellt sich mit der Figur im Bauch auf den Rücken des Flugzeugs. | So ist er beim Absturz dabei. |
| Terminal | Der grüne Speicherknopf auf dem linken Unterarm ruft das Flugzeug, darüber erscheint eine Anzeige. | Man erkennt den Arm später am Wrack wieder. |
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

Wer die Zelle öffnet, ob sie sich überhaupt öffnet und welche Rolle die Fahrzeuge spielen, bleibt unentschieden. Für diesen Abschnitt weder eine Befreiungssequenz noch eine neue Quest oder einen weiteren Planeten anlegen.
