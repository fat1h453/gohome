# Rückfragen

Entscheidungen des Auftraggebers. Ohne Antwort gilt die Standardannahme.

| Nr. | Frage | Standardannahme |
|---|---|---|
| R-01 | Darf der Schneeballhandschuh schon vor dem Anzug geholt werden? Das überspringt Herbst und Wüste (B-05). | Nein. Ansprechen geht immer, den Handschuh gibt es erst mit dem Anzug. So umgesetzt. |
| R-02 | Soll der Tod weiterhin den ganzen Durchlauf kosten? Der Todesbildschirm bietet nur einen Neustart, der ein neues Spiel beginnt. | Bleibt so, außer die Figur trägt einen Respawnkanister oder hat einen platziert. Der letzte Spielstand vom Terminal bleibt erhalten, siehe R-14. |
| R-03 | Soll beim Fortsetzen dieselbe Welt geladen werden? | Geändert durch den KI-Plan vom 27.12.2026: Ja. Seed, Ort, Uhrzeit, HP, Tiere und liegende Gegenstände stehen im Spielstand. Ein neues Spiel bekommt weiter eine neue Welt. |
| R-04 | Ist der nächtliche Schaden von insgesamt 2,40 gewollt? Er entsteht aus zwei Faktoren von je 1,55. | Werte bleiben, das Zusammenspiel wird im Debug-Menü sichtbar gemacht. |
| R-05 | "Alle Tierarten dürfen angreifen": Gilt das auch für Fische und Vögel? Beide sind heute harmlos. | Geändert: Ja, wie im KI-Plan. Beide greifen nur nachts an, mit Warnzeichen und wenig Schaden (je 2). Abschalten: Schaden der Art im Debug-Menü auf 0. |
| R-06 | Soll Durst eine Wirkung bekommen? Der Wert sinkt in der Wüste, hat aber keine Folgen. | Nein, der Wert bleibt ohne Wirkung. |
| R-07 | In welcher Sprache soll das Spiel erscheinen? Heute ist alles Englisch, teils als Bild. | Englisch. |
| R-08 | Soll das Debug-Menü (Taste P) in der veröffentlichten Fassung erreichbar sein? | Ja, wie bisher. |
| R-09 | Welche Bildrate ist das Ziel auf dem Steam Deck? | 60 fps bei 1280x800, bei Bedarf mit reduzierten Effekten. |
| R-10 | Müssen bestehende Seeds nach neuen Inhalten exakt dieselbe Welt ergeben? | Ja für Gelände, Route und Questorte. Dekoration und zusätzliche Tiere dürfen abweichen. |
| R-11 | Was passiert mit einem platzierten Respawnkanister beim nächsten Spielstart? | Geändert: Er steht nach dem Laden wieder an seinem Platz, weil die Welt dieselbe ist. Nur bei älteren Spielständen liegt er im Rucksack. |
| R-12 | Muss man gedroppte Gegenstände selbst aufheben? | Berühren genügt, für alle Gegenstände. Sie fliegen dann an ihren Platz am Rucksack. |
| R-13 | Elf Kommentare der Figur waren bisher nur zu hören. Sollen sie auch als Sprechblase erscheinen? | Nein, wie bisher. Einschalten: Debug > Texts, "Show spoken comments". |
| R-14 | Soll der Todesbildschirm den letzten Spielstand laden können? | Ja, umgesetzt. Danach geht es sofort weiter, ohne Pausemenü. |
| R-15 | Was passiert nach dem Spielende mit dem Spielstand? Früher wurde er gelöscht. | Der letzte Stand vom Terminal bleibt liegen. Seit dem Plan `bc7a83c` löscht ihn erst ein neues Spiel. |
| R-16 | Wie viel Leben hat die Figur nach der CO2-Beatmung? | 60 % (Cozy 80, Hard 45), dazu 6 Sekunden Schutz. Vorher waren es 30 %. |
| R-17 | Wo steht die Figur auf, wenn sie mit getragenem Kanister über der Schlucht, am Seil oder in tiefem Wasser stirbt? | Am nächsten sicheren Punkt, dorthin wird sie getragen. |
| R-18 | Sind Gürtel-LEDs, Antenne und Bedienfeld auch am neuen Winteranzug kaputt? | Ja. |
| R-19 | "Vollständiges Datum" am Terminal: kurz oder ausgeschrieben? | Kurzes Format des Systems mit vierstelligem Jahr. Ausgeschrieben über die Debug-Seite Terminal. |
| R-20 | Ab welcher Entfernung sollen Objekte leuchten? | Standard 160 m ab der Spielfigur, das sieht aus wie bisher. Lampen 35 m, Tieraugen 45 m, Atmungskanister und Funkmast deutlich weiter. |
| R-21 | Wann wird der Dschungel friedlich? | Erst nach dem Gespräch im Iglu. |
| R-22 | Kann man friedliche Tiere verletzen? | Nein. |
| R-23 | Begrüßen die Tiere auch nachts? | Nein, die Begrüßung wartet bis zum Morgen. |
| R-24 | Was, wenn die Figur die Sprungstiefel nie gewonnen hat? | Der befreite Gorilla schenkt sie ihr. |
| R-25 | Zeigt die Kugel am Rücken die Gesundheitsfarben? | Geändert: Ja, von Grün bis Rot wie die Anzeige auf der Brust. Debug > Character, "HP orb always yellow" stellt das alte Verhalten her. |
| R-26 | Was passiert beim Tod ohne Spielstand? | Es bleibt beim Menü mit Neustart, denn es gibt nichts zu laden. Das Laden ist mit `deathLoads` abschaltbar. |
| R-27 | Wie oft fällt das Seil? | Sicher, sobald der Affe mit dem Seil besiegt ist. Vorher waren es 50 % je Affe, das passt nicht dazu, dass man es am Affen sieht. |
| R-28 | Bohren sich Fische, Haie und Vögel auch ein? | Ja, wie alle Tiere. Fische und Haie tauchen in ihrem eigenen Gewässer wieder auf. |
| R-29 | Graben sich alle Krabben aus? | Nur die acht, die die Figur umzingeln. Die drei übrigen sieht man wie bisher schon von weitem. |
| R-30 | Wie viele Nachttiere gibt es? | Eins je Art. Es streift in der Nähe der Figur, sonst träfe man es kaum. |
| R-31 | Wer kann den Jeti besiegen? | Nur der Gorilla als Begleiter, und erst mit den Eisarmen der Eisbanane. Ohne sie verliert er, bohrt sich ein und taucht an seinem Bananenbaum wieder auf. |
| R-32 | Wann ist der Danger Glow zu sehen? | Gar nicht. Das Rucksack-Upgrade gibt es noch nicht, im Debug-Menü lässt er sich zum Testen einschalten. |
| R-33 | Welche Menüs werden gelb? | Pausemenü mit Optionen und Debug-Menü. Hauptmenü und Figureneditor behalten ihre Farben. |
| R-34 | Was passiert mit Spielständen von vor dem 27.12.2026? | Sie kennen ihren Seed nicht. Einmalig entsteht eine neue Karte, Fortschritt und Ausrüstung bleiben. Ab dem nächsten Speichern ist alles fest. |
| R-35 | Wie viele Atmungskanister stehen in der Wüste? | Von Haus aus keine, wie bisher. Der Regler für die Wüste steht deshalb auf 0 und lässt sich hochstellen. |
| R-36 | Wie kommt die Figur aus dem Ritter-Universum zurück? | Der Plan sagt nichts dazu. Der Drache wartet am Landeplatz und bringt sie mit E zurück. |
| R-37 | Kommt der Drache mehrmals? | Von selbst nur einmal, sonst reißt er die Figur immer wieder aus dem Spiel. Umschalten: Debug > Antenna / Dragon, "Dragon comes again after the first visit". |
| R-38 | Wann findet die Szene mit dem Felsen statt? | Von 7 bis 18 Uhr, einstellbar auf der Seite Jungle. |
| R-39 | Schießt der Inuit auch auf den Jeti? | Nein. Der Jeti ist nur durch den Gorilla zu besiegen. |
| R-40 | Greifen die Ritter an? | Nein, sie üben nur untereinander. Der Plan nennt keinen Kampf mit der Figur. |
| R-41 | Kann man im Ritter-Universum speichern? | Nein, gespeichert wird weiter nur am Terminal beim Flugzeugwrack. |
| R-42 | Was sind "Nachtgegner" beim Drop des Respawn-Items? | Alle Gegner, die nachts besiegt werden, dazu immer die vier Nachttiere. Der allgemeine Nachtwert steht wie der Tagwert auf 12 %. |
| R-43 | Wo endet "Quit Game" ohne Schlafenlegen? | In der Luft, am Seil, im Wasser, im Iglu, beim Drachenflug und auf dem Todesbildschirm. Dort endet das Spiel sofort. |
| R-44 | Wann kommt der Hinweis nach dem Intro? | Bei jedem Programmstart direkt nach dem Schriftzug, nicht nach "Restart Game". Ein Tastendruck überspringt ihn. |
| R-45 | Wann taucht der Königstintenfisch nach der Übergabe wieder auf? | Nach seiner Respawn-Zeit, aber nur nachts, er ist ein Nachttier. Läuft sie am Tag ab, kommt er in der nächsten Nacht. |
| R-46 | Was macht der Königstintenfisch, wenn die Eisbanane nicht mehr gebraucht wird? | Er flieht und bohrt sich ein wie jedes andere Tier. |
| R-47 | Kann die Figur beim Kombinieren verletzt werden? | Nein, die Gegenstände verdecken die Sicht. Bewegen kann sie sich weiter. |
| R-48 | Freuen sich die Dschungeltiere auch nachts? | Nein, sie schlafen dann weiter, wie es ein früherer Plan verlangt. Der Schalter "Passing by: wakes them at night" auf der Seite Jungle ändert das. Ein Gorilla, der gerade folgt, freut sich nicht ständig neu. |
| R-49 | Gilt "ruckartig" nur für die Eidechsen im Dschungel? | Nein, auch für die Echsenritter in der Burg. |
| R-50 | Kann der Angriff auf König oder Königin die Figur töten? | Nein. Federn und Wurf kosten einstellbar Leben, lassen aber immer einen Rest, sonst käme der Drachenflug nie. Gegenangriffe der anderen können töten. |
| R-51 | Wer handelt, wenn nur einer der beiden angegriffen wird? | Beide: Die Königin fesselt, der König wirft. |
| R-52 | Wie viele Kugelfische sind es insgesamt? | Drei: der erste, einer im Inneren und einer in der Wiederholung. Einstellbar. |
| R-53 | Was gilt ohne Sprungstiefel auf dem Wasserplaneten? | Gleiche Steuerung mit Armzügen und weniger Tempo, damit die Reise nie hängen bleibt. |
| R-54 | Muss auch der Kapitän über Bord? | Nein, laut Plan nur die Koalas. Ein Treffer verdirbt ihm den nächsten Schuss. |
| R-55 | Wie kommt die Figur von der Burg nach Hause, wenn der Burgdrache ertrunken ist? | Mit dem UFO. Es wartet vor der Burg, ein Sprung in die Kuppel fliegt zum Wrack. Mehr Handlung gibt es dort noch nicht. |
| R-56 | Prüft das UFO den Zugang? | Auf dem Gorillaplaneten startet es erst nach der Übergabe, danach immer. |
| R-57 | Welche Gorillas stehen am Tempel? | Dieselben wie auf dem UFO, mit Piratenhut und Harpune. |
| R-58 | Womit besiegt die Figur Wintertiere, wenn Schneebälle nicht mehr wirken? | Wölfe, Huskys und Eisbären gar nicht selbst, nur Inuit und Gorilla helfen. Regler `snowballWinter`: Anteil des Schadens, 0 bis 1. |
| R-59 | Endet auch der dritte Kugelfisch ohne Schwarzbild? | Nein. Der frühere Plan verlangt dort die Bewusstlosigkeit vor dem Piratenschiff. |
| R-60 | Bleibt der Inuit bis zum Fund des Diamanten weg? | Ja. Zu Hause ist er so lange nicht anzutreffen, sein Iglu steht leer. Der Diamant lässt sich inzwischen herstellen, die Befreiung steht noch in keinem Plan. |
| R-61 | Wie weit folgen Fuchs und Eidechse? | Bis 32 m Abstand, 8 s lang ab dem letzten Angriff und nur in ihrem Biom. Alles einstellbar. |
| R-62 | Für wen gilt die Wahrscheinlichkeit der Teile? | Je Versuch des Magneten (alle 1,5 s, 40 %) und je besiegtem Tier. Der Schnabel der Eule fällt zu 100 %. |
| R-63 | Welche Tiere verlieren Flocke, Schraube und Muschel? | Wintertiere die Flocke, Wassertiere außer dem Questfisch die Muschel, Käfer die Schraube. Käfer leben im Spiel in der Wüste, der Magnet zieht die Schraube wie verlangt im Dschungel an. |
| R-64 | Wehrt der Schild schon den ersten Wurf des Königs ab? | Nein. Der Wurf nach oben startet die Reise. Erst wenn der Inuit in der Zelle sitzt, prallt die Magie ab. |
| R-65 | Was passiert, wenn man vor dem Magneten mit dem UFO heimfliegt? | Das UFO wartet beim Wrack und bringt die Figur wieder zur Burg. |
| R-66 | Wie groß ist das UFO im Iglu? | Halb so groß wie sonst, in voller Größe verschwände das Iglu darunter. Es schrumpft im Anflug. Regler auf der Seite Troll / Shield. |
| R-67 | Wird ein liegender Schild gespeichert? | Nein. Der Troll steht nach jeder Ankunft wieder am Feuer, der Schild lässt sich neu erkämpfen. Aufgehobene Gegenstände und Teile stehen im Spielstand. |
| R-68 | Was macht der fertige Diamant? | Er wird nur gezeigt. Was danach geschieht, steht in keinem Plan. |
| R-69 | Zwischen welchen Zeiten holt der Drache die Figur? | Wie bisher zufällig nach 2 bis 7 Minuten mit Antenne, ohne Taste. |
