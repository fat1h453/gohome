# KI-Plan für das Unity-Spiel Go Home

Lies die Kontextdatei `CLAUDE.md`.

## 1. Wasserbiom

Verstärke den Regen, sodass er deutlich stärker strömt. Das Gewitter soll kräftiger wirken und die Umgebung durch Blitze stärker aufhellen. Erhöhe die Lautstärke der Regen- und Donnergeräusche deutlich.

## 2. Respawn-Item als Buchstabe R

Gestalte den Respawn-Stern in Form eines „R“, damit die zugehörige Taste erkennbar ist. Seine bisherige Funktionsweise bleibt erhalten. Das Item hat nur ein Auge. Dafür dient die obere Öffnung des Buchstabens R.

## 3. Leere Texte

Wenn eine Textkonfiguration leer ist, soll kein Popup erscheinen.

## 4. Gesichtsausdrücke

Modelliere neue Gesichtsausdrücke, die sich je nach HP-Schwelle ändern.

## 5. Kleidung und Ausrüstung

Modelliere neue Kleidung im retro-futuristischen Stil. Die Startkleidung soll weiterhin kaputt und zerrissen sein.

- Am Gürtel befinden sich kaputte LEDs.
- Die Antenne des Rucksacks ist geknickt und beschädigt.
- Am linken Unterarm befindet sich ein Bedienfeld mit einem gesprungenen und zerkratzten Display. Es ist nicht funktionsfähig.
- Der vordere Schnallpunkt auf der Brust bleibt eckig. Er zeigt wie der Rucksack den CO2-Zustand an, ist jedoch kleiner und ebenfalls eckig.

Die Winterkleidung soll weiß und blau gestaltet sein und ebenfalls einen stärker retro-futuristischen Stil erhalten.

## 6. Leuchtdistanzen

Mache die Distanz, ab der ein Objekt zu leuchten beginnt, für jedes Objekt einzeln im Debug-Menü einstellbar.

## 7. Angriffsanimationen der Tiere

Das Ende der Angriffsanimationen wirkt zu abrupt. Beim finalen Schlag werden Frames übersprungen. Verfeinere die Animationen, sodass der letzte Schlag vollständig und flüssig wirkt.

## 8. Priorität und Ablauf des Respawns

Wenn der Spieler ein Respawn-Item bei sich trägt, soll er zuerst direkt am Ort seines Todes respawnen. Ein bereits platziertes Respawn-Item wird erst verwendet, wenn der Spieler kein Item bei sich trägt.

Beim Respawn vor Ort hilft das Item dem Spieler beim Aufstehen und beatmet ihn mit CO2, ähnlich wie die Atmungskanister.

Beim Transport durch ein platziertes Respawn-Item wird der Spieler ebenfalls mit CO2 beatmet. Die Umarmung und die Verabschiedung bleiben erhalten.

## 9. Charaktereditor

Der Charaktereditor soll zu Beginn jedes Mal einen anderen Charakter zufällig zusammenstellen.

## 10. Schwebendes Speicherterminal

Füge am Flugzeugwrack ein halb kaputtes Terminal hinzu, an dem die Spielsession gespeichert werden kann. An anderen Orten soll das Speichern nicht möglich sein. Der Spieler kann beliebig oft speichern.

### Darstellung

- Das Terminal schwebt in der Luft, schwankt leicht und neigt sich etwas.
- Es besitzt einen Rahmen. Das holografische Display wird leicht vor dem Rahmen projiziert.
- Aus dem beschädigten Terminal springen Funken. Es funktioniert noch so weit, dass der letzte Speicherzeitpunkt ablesbar ist.
- Der holografische Text zeigt stets den Zeitpunkt der letzten Speicherung an. Die Projektion ist sattgrün, das Datum weiß.
- Verwende eine futuristische digitale Schriftart.

### Datum und Uhrzeit

Das Datumsformat und die Zeitzone sollen sich nach den Einstellungen des Betriebssystems des Spielers richten. Zeige das vollständige Datum und die Uhrzeit einschließlich Nanosekunden an.

### Speicherknopf

Der neongrüne Speicherknopf schwebt am Terminal und schwankt leicht. Er sieht wie ein „E“ aus und zeigt damit an, dass der Spieler ihn mit der Taste `E` betätigen und speichern kann.

## Debug-Menü

Alle neuen Punkte und ihre Werte sollen jederzeit im Debug-Menü konfigurierbar sein.
