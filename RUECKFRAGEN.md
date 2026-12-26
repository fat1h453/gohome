# Rückfragen

Entscheidungen des Auftraggebers. Ohne Antwort gilt die Standardannahme.

| Nr. | Frage | Standardannahme |
|---|---|---|
| R-01 | Darf der Schneeballhandschuh schon vor dem Anzug geholt werden? Das überspringt Herbst und Wüste (B-05). | Nein. Ansprechen geht immer, den Handschuh gibt es erst mit dem Anzug. So umgesetzt. |
| R-02 | Soll der Tod weiterhin den ganzen Durchlauf kosten? Der Todesbildschirm bietet nur einen Neustart, der ein neues Spiel beginnt. | Bleibt so, außer die Figur trägt einen Respawnkanister oder hat einen platziert. Der letzte Spielstand vom Terminal bleibt erhalten, siehe R-14. |
| R-03 | Soll beim Fortsetzen dieselbe Welt geladen werden? Heute gibt es bei jedem Start eine neue Welt und den Start an der Absturzstelle; so steht es auch in der README. | Bleibt so. |
| R-04 | Ist der nächtliche Schaden von insgesamt 2,40 gewollt? Er entsteht aus zwei Faktoren von je 1,55. | Werte bleiben, das Zusammenspiel wird im Debug-Menü sichtbar gemacht. |
| R-05 | "Alle Tierarten dürfen angreifen": Gilt das auch für Fische und Vögel? Beide sind heute harmlos. | Geändert: Ja, wie im KI-Plan. Beide greifen nur nachts an, mit Warnzeichen und wenig Schaden (je 2). Abschalten: Schaden der Art im Debug-Menü auf 0. |
| R-06 | Soll Durst eine Wirkung bekommen? Der Wert sinkt in der Wüste, hat aber keine Folgen. | Nein, der Wert bleibt ohne Wirkung. |
| R-07 | In welcher Sprache soll das Spiel erscheinen? Heute ist alles Englisch, teils als Bild. | Englisch. |
| R-08 | Soll das Debug-Menü (Taste P) in der veröffentlichten Fassung erreichbar sein? | Ja, wie bisher. |
| R-09 | Welche Bildrate ist das Ziel auf dem Steam Deck? | 60 fps bei 1280x800, bei Bedarf mit reduzierten Effekten. |
| R-10 | Müssen bestehende Seeds nach neuen Inhalten exakt dieselbe Welt ergeben? | Ja für Gelände, Route und Questorte. Dekoration und zusätzliche Tiere dürfen abweichen. |
| R-11 | Was passiert mit einem platzierten Respawnkanister beim nächsten Spielstart? Jeder Start erzeugt eine neue Welt, der alte Ort existiert dann nicht mehr. | Er liegt wieder im Rucksack, wenn am Terminal gespeichert wurde. |
| R-12 | Muss man einen gedroppten Respawnkanister selbst aufheben? | Nein, er fliegt nach einem Moment von selbst zur Figur. |
| R-13 | Elf Kommentare der Figur waren bisher nur zu hören. Sollen sie auch als Sprechblase erscheinen? | Nein, wie bisher. Einschalten: Debug > Texts, "Show spoken comments". |
| R-14 | Soll der Todesbildschirm den letzten Spielstand laden können ("Load last save")? Heute geht das nur, indem man das Programm neu startet. | Nein, nicht beauftragt. Vorschlag V-16. |
| R-15 | Was passiert nach dem Spielende mit dem Spielstand? Früher wurde er gelöscht. | Der letzte Stand vom Terminal bleibt liegen. |
| R-16 | Wie viel Leben hat die Figur nach der CO2-Beatmung? | 60 % (Cozy 80, Hard 45), dazu 6 Sekunden Schutz. Vorher waren es 30 %. |
| R-17 | Wo steht die Figur auf, wenn sie mit getragenem Kanister über der Schlucht, am Seil oder in tiefem Wasser stirbt? | Am nächsten sicheren Punkt, dorthin wird sie getragen. |
| R-18 | Sind Gürtel-LEDs, Antenne und Bedienfeld auch am neuen Winteranzug kaputt? | Ja. |
| R-19 | "Vollständiges Datum" am Terminal: kurz oder ausgeschrieben? | Kurzes Format des Systems mit vierstelligem Jahr. Ausgeschrieben über die Debug-Seite Terminal. |
| R-20 | Ab welcher Entfernung sollen Objekte leuchten? | Standard 160 m ab der Spielfigur, das sieht aus wie bisher. Lampen 35 m, Tieraugen 45 m, Atmungskanister und Funkmast deutlich weiter. |
| R-21 | Wann wird der Dschungel friedlich? | Erst nach dem Gespräch im Iglu. |
| R-22 | Kann man friedliche Tiere verletzen? | Nein. |
| R-23 | Begrüßen die Tiere auch nachts? | Nein, die Begrüßung wartet bis zum Morgen. |
| R-24 | Was, wenn die Figur die Sprungstiefel nie gewonnen hat? | Der befreite Gorilla schenkt sie ihr. |
| R-25 | Zeigt die gelbe Kugel am Rücken weiter die Gesundheitsfarben? | Nein, sie ist immer gelb, nur der Füllstand zeigt die Gesundheit. Die Anzeige auf der Brust behält ihre Farben. Beides ist umschaltbar. |
| R-26 | Was passiert beim Tod ohne Spielstand? | Es bleibt beim Menü mit Neustart, denn es gibt nichts zu laden. Das Laden ist mit `deathLoads` abschaltbar. |
| R-27 | Wie oft fällt das Seil? | Sicher, sobald der Affe mit dem Seil besiegt ist. Vorher waren es 50 % je Affe, das passt nicht dazu, dass man es am Affen sieht. |
| R-28 | Bohren sich Fische, Haie und Vögel auch ein? | Ja, wie alle Tiere. Fische und Haie tauchen in ihrem eigenen Gewässer wieder auf. |
| R-29 | Graben sich alle Krabben aus? | Nur die acht, die die Figur umzingeln. Die drei übrigen sieht man wie bisher schon von weitem. |
| R-30 | Wie viele Nachttiere gibt es? | Eins je Art. Es streift in der Nähe der Figur, sonst träfe man es kaum. |
| R-31 | Kann man den Jeti besiegen? | Nicht mit Faust oder Schneeball, über Schneebälle lacht er. Der Gorilla als Begleiter kann es. |
| R-32 | Wann ist der Danger Glow zu sehen? | Gar nicht. Das Rucksack-Upgrade gibt es noch nicht, im Debug-Menü lässt er sich zum Testen einschalten. |
| R-33 | Welche Menüs werden gelb? | Pausemenü mit Optionen und Debug-Menü. Hauptmenü und Figureneditor behalten ihre Farben. |
