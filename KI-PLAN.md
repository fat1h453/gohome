# KI-Plan für das Unity-Spiel Go Home

Lies vor der Umsetzung die Kontextdatei CLAUDE.md. Jeder neue Punkt soll jederzeit im Debug-Menü konfigurierbar sein.

## 1. Respawn-Zeit der Tiere

Das Hochbohren der Tiere erfolgt abhängig von der eingestellten Respawn-Zeit des jeweiligen Tiers. Die Zeit soll im Debug-Menü konfigurierbar sein.

## 2. Vollständiges Speichern der Spielsession

Beim Speichern einer Session sollen sämtliche Spielwerte und Metadaten gesichert werden, einschließlich Tag oder Nacht, Uhrzeit, HP-Zustand und Level.

Die Werte des Debug-Menüs werden unabhängig von der Spielsession dauerhaft gespeichert.

## 3. Kopfbedeckungen

Entferne die vorhandenen Kopfbedeckungen aus dem Charaktereditor.

## 4. Baumkollisionen

Füge den Bäumen Collider hinzu.

## 5. Konsistenter Kompass

Die Kompasswerte ändern sich derzeit beim Laden einer gespeicherten Session. Verwende feste Werte der jeweiligen Karte, damit der Kompass nach dem Laden konsistent bleibt.

## 6. Schwinganimation der Affen

Korrigiere die versetzte Position des Affen am Seil. Der Affe soll tatsächlich am Seil hängen. Das Seil soll sich dabei physikalisch bewegen und weniger starr wirken.

## 7. Items durch Berührung aufheben

Gedroppte Items sollen beim Berühren automatisch aufgehoben werden. Die Interaktionstaste ist dafür nicht mehr erforderlich.

## 8. Biomeffekte am Bildschirmrand

Ergänze die Biomeffekte um einen zweidimensionalen Effekt an den Bildschirmrändern.

## 9. Bohrgeräusche

Ergänze beim Ein- und Hochbohren der Tiere tatsächliche Bohrgeräusche.

## 10. Kopfbewegung bei verbündeten Tieren

Bei verbündeten Tieren soll die Spielfigur den Kopf nicht mehr neigen oder schwenken.

## 11. Laden der letzten Session

Nach „Load Last Save“ soll das ESC-Menü nicht erscheinen.

## 12. Debug-Bereich für Atmungskanister

Erstelle einen übergeordneten Debug-Menüpunkt namens „Breathing Canisters“. Die Häufigkeit der Atmungskanister soll für jedes Biom einzeln einstellbar sein.

## 13. Leuchtdistanz der Atmungskanister

Das Erhöhen der Leuchtdistanz des Kanisters hat derzeit keinen sichtbaren Einfluss. Prüfe, ob die Entfernung an ein Kameralimit gekoppelt ist. Mache die Leuchtdistanz im Debug-Bereich „Breathing Canisters“ konfigurierbar.

## 14. Farbe der HP-Kugel

Die Farbe der HP-Kugel soll sich abhängig von den HP von Grün bis Rot verändern, wie bereits das Quadrat am Vorderkörper.

## 15. Interaktionshinweise in Texten

Im Debug-Bereich „Texts“ soll sich für jede Kategorie per Umschalter einstellen lassen, ob der Interaktionshinweis, etwa „E“, angezeigt wird. Dies gilt unter anderem für das Terminal und die Atmungskanister.

## 16. Neuer Speicherknopf am Terminal

Entferne den bisherigen E-Knopf. Ersetze ihn durch einen schwebenden, nach oben gerichteten Knopf vor dem Terminalbildschirm. Das Speichern wird ausgelöst, wenn die Figur mit den Füßen auf dem Knopf landet. Dabei wird sie zurück zum Boden gestoßen.

Der Knopf muss so hoch liegen, dass die Figur nicht darauf laufen kann und springen muss. Er befindet sich auf dem Unterarm eines breiten, beschädigten Roboterarms. Der Arm versprüht Funken, und Kabel ragen heraus. Der Knopf ist trichterförmig und kissenartig gestaltet. Beim Auslösen ertönt ein Federungsgeräusch.

Nach dem Speichern hebt der Arm kurz die Hand und zeigt einen Daumen nach oben. Nach einigen Sekunden fällt die Hand wieder herunter. Vom Roboter ist nur der an der Schulter abgetrennte Arm vorhanden.

## 17. Winterkleidung und Wärmebegleiter

Gestalte den Schneeanzug weniger wie Astronautenkleidung. Die Hose soll eine blaue, gefütterte Plusterhose sein. Der obere Teil soll wie eine weiß-blaue Winterjacke mit Fell an der Kapuze aussehen. Die Winterstiefel sind braun. Das gesprungene Display und die LEDs bleiben erhalten.

Korrigiere die Haare unter der Kapuze. Die eigentliche Frisur soll sichtbar bleiben und keinen halb kahlen Kopf vortäuschen.

Betritt die Figur mit dem Winteranzug das Winterbiom, sollen vier Elfen sie begleiten. Je zwei tragen links und rechts einen Kamin. Darin erzeugt ein Feuerelefant Wärme für die Figur.

## 18. Darstellung der Sprungstiefel

Die Darstellung der Jump Boots ist beim Laufen und Ducken versetzt. Korrigiere die Position. Beim Erhalt der Jump Boots sollen sie die ursprünglichen Schuhe vollständig ersetzen.

## 19. Inuit und Wintertiere

Der Inuit schießt derzeit nicht auf die Wintertiere in seinem Umkreis. Behebe diesen Fehler.

## 20. Schlaftexte

Die „ZzZ“-Texte bei schlafenden Tieren sind verkehrt herum dargestellt. Korrigiere ihre Ausrichtung.

## 21. Iglutür bei Nacht

Die Tür des Inuit darf sich nachts nicht öffnen lassen.

## 22. Sprunghöhe des Gorillas

Der Gorilla soll mit den Jump Boots höher springen als ohne sie.

## 23. Gorilla unter dem Felsen

Die Szene, in der der Gorilla unter dem Felsen liegt, soll nur tagsüber stattfinden. Das Zeitfenster von Beginn bis Ende soll im Debug-Menü konfigurierbar sein.

## 24. Flugbewegung der Eule

Die Eule soll fliegen, anstatt zu laufen. Sie hat keine Flügel, sondern Helicarrier-Propeller.

## 25. Individuelle Respawn-Zeiten

Ergänze im Debug-Bereich „Animals“ für jedes Tier eine eigene Respawn-Zeit. Diese überschreibt für das jeweilige Tier die allgemeine Respawn-Zeit unter „Wildlife“.

## 26. Schlafanimationen

Verfeinere die Schlafanimationen. Affen sollen kopfüber an Bäumen schlafen.

## 27. Riesenschnecke

Ersetze die vier Reifen der Riesenschnecke durch Panzerketten. Sie bewegt sich damit wie ein Panzer vorwärts. Drift und Angriffsschub bleiben erhalten.

## 28. Lichtsignale des Respawn-Items

Das Respawn-Item soll aus seiner gelben LED zusätzlich gelbe Lichtfunken in den Himmel senden. Dort bilden sie kosmisch wirkende Kreise, die sich mit der Zeit ausbreiten und langsam auflösen.

## 29. Aufheben von Items

Beim Aufheben soll das Item zu seiner Stauposition am Rucksack fliegen.

## 30. Wechsel zwischen Fäusten und Snowball Glove

Sobald die Figur den Snowball Glove besitzt, soll sie mit dem Mausrad oder den Tasten 1 und 2 zwischen Fäusten und Handschuh wechseln können. Die Belegung soll in den Optionen konfigurierbar sein.

Beim Wechsel wird die passende Animation abgespielt. Beim Wechsel zu den Fäusten wird der Handschuh ausgezogen, beim Wechsel zum Snowball Glove wird er angezogen.

## 31. Antenne und Reise zum Ritteruniversum

Das Besiegen des Jetis lässt eine neue Antenne fallen. Der Jeti kann in diesem Abschnitt nur mit dem Gorilla besiegt werden. Beim Aufheben ersetzt die neue Antenne die kaputte Rucksackantenne.

Die LED der Antenne blinkt dauerhaft und sendet Funkwellen sowie Lichtsignale in den Himmel. Nach einer zufälligen Anzahl von Minuten greift ein grüner Erddrache in Ritterrüstung die Figur mit seinen Krallen. Er fliegt hoch über alle Biome und bringt sie in ein neues Universum, das Ritteruniversum.

Baue für dieses Universum zunächst eine große Holzburg. Die Ritter bewegen sich königlich und stolz. Sie bestehen aus agilen Eidechsen und kräftigen Büffeln. Die Adeligen sind edle Füchse. Der König ist ein weißer Fuchs, die Königin ein Pfau mit großen, bunten Federn. Alle bewegen sich auf zwei Beinen.

Die Eidechsen tragen Doppelschwerter, die ihre Farbe ständig wechseln. Die Büffel tragen an jedem Bein einen Revolver und schießen wie Cowboys.

## 32. Eisbanane und Gorilla

Das Besiegen des Königstintenfischs lässt eine Eisbanane fallen. Die Figur kann sie aufheben. Anschließend hängt sie am unteren Ende des Rucksacks.

Bringt die Figur die Eisbanane zum verbündeten Gorilla, nimmt er sie automatisch und isst sie. Dadurch erhält er zwei zusätzliche Eisarme, wird muskulöser und etwas größer. Danach ist er stark genug, den Jeti zu besiegen.

Tritt der Gorilla vor dieser Verstärkung gegen den Jeti an und wird besiegt, bohrt er sich wie die anderen Tiere in den Boden. An seinem Bananenbaum bohrt er sich wieder nach oben.

Alle Werte sind im Debug Menü einstellbar.
