# KI-PLAN3 – Respawn, Atmung und Speichern

Lies vor der Umsetzung die Kontextdatei CLAUDE.md. Alle neuen Werte und Funktionen sollen im Debug-Menü konfigurierbar sein.

## Respawn-Item

Gestalte den Respawn-Stern in Form des Buchstabens R, damit die zugehörige Taste erkennbar ist. Passe auch das Kompasssymbol an. Die bisherige Funktionsweise und die Propeller bleiben erhalten.

Das Item besitzt nur ein Auge. Dafür dient die obere Öffnung des Buchstabens R. An der Spitze der Propellerstange sitzt ein kleiner gelber LED-Blinker.

Befindet sich der Spieler im Winkradius des platzierten Items, sind Propellergeräusche zu hören. Im Interaktionsbereich kann der Spieler das Item mit E wieder aufheben.

### Reihenfolge und Ablauf

Trägt der Spieler ein Respawn-Item bei sich, wird er zuerst direkt am Ort seines Todes respawnt. Ein bereits platziertes Item wird erst verwendet, wenn der Spieler kein weiteres bei sich trägt.

Beim Respawn vor Ort hilft das Item der Figur beim Aufstehen und beatmet sie mit CO2, ähnlich wie ein Atmungskanister.

Auch beim Transport durch ein platziertes Item wird die Figur mit CO2 beatmet. Die Umarmung und die Verabschiedung bleiben erhalten.

Nach einem Respawn durch ein Item hat die Figur wieder die maximal mögliche CO2-Menge ihres aktuellen Levels.

## Atem- und Todesgeräusche

Der Atmungskanister soll statt eines Plopp-Geräuschs einen Beatmungsklang abspielen. Dasselbe gilt, wenn ein Respawn-Item die Figur beatmet.

Beim Tod der Figur ist ein Erstickungsgeräusch zu hören. Ist kein Respawn möglich, lädt die zuletzt gespeicherte Spielsession. Gibt es keine gespeicherte Session, erscheint das bisherige Todesmenü.

## Speicherterminal

Füge am Flugzeugwrack ein halb kaputtes Terminal hinzu. Nur dort kann der Spieler speichern. Die Anzahl der Speicherungen ist unbegrenzt.

### Darstellung

- Das Terminal schwebt in der Luft, schwankt leicht und neigt sich etwas.
- Es besitzt einen Rahmen. Das holografische Display wird leicht vor dem Rahmen projiziert.
- Aus dem beschädigten Terminal springen Funken. Es funktioniert noch so weit, dass der letzte Speicherzeitpunkt ablesbar ist.
- Der holografische Text zeigt stets den Zeitpunkt der letzten Speicherung. Die Projektion ist sattgrün, das Datum weiß.
- Verwende eine futuristische digitale Schriftart.

### Datum und Uhrzeit

Datumsformat und Zeitzone sollen sich nach den Einstellungen des Betriebssystems des Spielers richten. Zeige das vollständige Datum und die Uhrzeit einschließlich Nanosekunden an.

### Speicherknopf

Der neongrüne Speicherknopf schwebt am Terminal und schwankt leicht. Er sieht wie ein E aus und zeigt damit an, dass der Spieler ihn mit der Taste E betätigen und speichern kann.
