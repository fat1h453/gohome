# KI-Plan für das Unity-Spiel Go Home

Lies vor der Umsetzung die Kontextdatei CLAUDE.md. Ignoriere den Android-Build. Das Spiel soll für Steam Deck verifizierbar sein.

## 1. Feuer am Flugzeugwrack

Das Flugzeugwrack soll Feuergeräusche abspielen.

## 2. Tiere und Wrack

Tiere sollen weder durch das Wrack laufen noch darunter schlafen.

## 3. Abholung durch den Drachen

Wenn der Drache zur Abholung erscheint, soll die Karte vibrieren.

## 4. Stabile Darstellung beim Drachenflug

Wenn der Drache über die Karte fliegt, erscheinen und verschwinden derzeit überall Objekte aus allen Biomen. Behebe dieses Problem so, dass die Welt während des Flugs stabil dargestellt wird.

## 5. Landung auf dem Gorillaplaneten

Der Spieler soll bei der Landung auf dem Gorillaplaneten weiterhin im Fangnetz gefangen sein.

## 6. Szene vor dem Tempel

Im Fangnetz liegt die Spielfigur in Embryonalstellung. Das Folterkreuz und die Kamera sind zum Tempeleingang gerichtet. Die Gorillas stehen vor dem Eingang, bereiten die Folter vor, laden ihre Harpunen nach und zielen auf den Spieler.

## 7. Eingreifen des Gorillakönigs

Im letzten Moment kommt der Gorillakönig durch das Tempeleingangstor und stoppt die Gorillas. Danach führt er alle wie bisher in den Ausstellungsraum.

## 8. Gemälde und UFO-Schlüssel

Im Ausstellungsraum stellt sich der Gorillakönig neben das Gemälde und zeigt darauf. Alle Anwesenden bestaunen es. Anschließend zeigt der König auf den Spieler. Alle verbeugen sich, auch der König.

Während seiner Verbeugung streckt der König den UFO-Schlüssel aus und bleibt in dieser Haltung. Nähert sich der Spieler bis zum Interaktionsradius, hebt er den Schlüssel automatisch wie ein anderes Item auf. Danach läuft die bisherige Sequenz weiter.

## 9. Pilotensitz des UFOs

Der Pilotensitz hängt kopfüber im UFO. Seine Beine zeigen zum Glasdach nach oben. Öffnet sich das Glasdach, damit der Spieler hineinspringen kann, teilt sich auch der Sitz kurz in zwei Hälften und gibt die Öffnung frei.

## 10. UFO und Iglu

Wenn der Fuchskönig den Spieler ins UFO zaubert und es zum Iglu lenkt, muss auch das UFO abheben. Derzeit hebt nur die Spielfigur ab.

Verbessere außerdem die Lande- und Rotationsphysik beim Aufprall auf das Iglu.

## 11. Terminal des Entwickler-Affen

Das Terminal soll erst aufgebaut werden, nachdem der Entwickler-Affe den Magneten analysiert hat. Es wird von Schmetterlingen getragen und hat keine Beine.

## 12. Diamant im Inventar

Befindet sich der Diamant im Inventar, soll er über dem Rucksack sichtbar sein. Er glänzt, blitzt und rotiert.

## 13. Blocken mit dem Turtle Shield

Der Schild soll Angriffe blockieren können. Der Anteil des Schadens, den er blockiert, soll für jede Tierart separat als Prozentwert im Debug-Bereich „Turtle Shield“ einstellbar sein.

## 14. Kühlung durch den Schild

Hebt der Spieler den Schild im Wüstenbiom an, soll dieser Wasser in die Luft sprühen. Das Wasser fällt in einem Bogen auf den Spieler und kühlt ihn ab.

Dadurch erleidet der Spieler nur den normalen Klimaschaden und keinen zusätzlichen Hitzeschaden. Behebe das bisher fehlerhafte Verhalten einschließlich der Animation.

## 15. Flug der Libelle

Die Libelle soll langsamer fliegen und sich dabei wie ein Hubschrauber neigen.

## 16. Kamerakollisionen

Behebe die gelegentlichen Kamerakollisionen beim Flug mit dem Drachen oder der Libelle.

## 17. Ausrüstung im Ritteruniversum

Wenn der Snowball Glove im Ritteruniversum nicht funktioniert, soll die Figur bei der Landung automatisch ihre Fäuste ausgerüstet haben.

## 18. Levelpunkte in der Burg

Mache im Debug-Menü einstellbar, ob der Atmungskanister in der Burg Levelpunkte gibt.

## 19. Reaktion des Fuchskönigs

Schlägt der Spieler den König oder die Königin, soll der König ihn weiterhin vor den Burgeingang zaubern. Das gilt auch, wenn der Spieler bereits den Diamanten besitzt.

## 20. Zellflug und Autoplanet

Überarbeite die Sequenz, in der der König den Spieler ebenfalls in die Zelle zaubert und die Zelle samt Spieler und Iglu wegschleudert.

Die Zelle soll schneller fliegen. Die Kamera zoomt schnell hinein und wieder hinaus. Überarbeite die verdutzten Gesichter des Spielers und des Inuit, damit sie glaubwürdiger wirken. Ersetze die unpassenden Geräusche durch geschlechtsneutrale „Ahhh“-Rufe.

Während des Flugs prallt die Zelle wiederholt an Planeten, Sternen, Meteoriten, Sternenschauern und Raumschiffen ab. Dabei rotiert sie immer schneller. Schließlich erreicht sie Hyperschallgeschwindigkeit und zieht Feuerspuren hinter sich her.

Am Ende schlägt die Zelle auf dem Autoplaneten ein und hinterlässt einen Krater auf einem Schrottplatz. Dort kommen ein Bagger und ein Autokran vor.

### Lebendige Fahrzeuge

Die Autos sind Lebewesen. Ihre beiden vorderen Lampen stellen Augen dar. Motorräder haben ein Auge. Es gibt auch Propellermaschinen mit einem Auge.

### Armut und Reichtum

Auf einer Hälfte des Planeten leben alte, fast kaputte Schrottkisten. Dort landet der Spieler. Manche Autos betteln auf der Straße und haben Münzbecher auf der Motorhaube.

Auf der reichen Hälfte leben aufgemotzte Sportwagen und Supercars. Die Schrottkisten dürfen die Grenze zur reichen Hälfte nicht überqueren. Die Welt soll den Gegensatz zwischen Armut und Reichtum darstellen.

## Fortsetzung

Die restliche Geschichte wird später ausgearbeitet.

Alle Werte im Debug-Menü konfigurierbar.
