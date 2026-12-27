# KI-Plan für das Unity-Spiel Go Home

Lies vor der Umsetzung die Kontextdatei CLAUDE.md.

## 1. Übergabe der Eisbanane

Der besiegte Tintenfisch soll die Eisbanane wie ein besiegter Ritter übergeben. Er geht auf die Knie und streckt dem Spieler die Eisbanane in beiden Händen entgegen. Sobald sich der Spieler nähert, hebt er sie automatisch auf. Danach bohrt sich der Tintenfisch in den Boden und bohrt sich nach Ablauf seiner Respawn-Zeit wieder nach oben.

## 2. Drop-Wahrscheinlichkeit des Respawn-Items

Erweitere den Debug-Bereich „Respawn Item“ um eine Drop-Wahrscheinlichkeit für Nachtgegner.

Im Bereich „Animals“ sollen sich für jedes Tier die Drop-Wahrscheinlichkeit am Tag und die Drop-Wahrscheinlichkeit bei Nacht einzeln einstellen lassen. Diese Werte überschreiben für das jeweilige Tier die globalen Einstellungen aus „Respawn Item“.

## 3. Meldung nach dem Intro

Zeige nach dem Intro folgende Meldung an.

> Your journey won't save automatically. Why would it? It's your journey.

## 4. Spiel beenden

Bei „Quit Game“ zieht die Figur ihren Rucksack wieder an und legt sich schlafen. Beim nächsten Spielstart wird der letzte gespeicherte Spielzustand geladen.

## 5. Animation beim Kombinieren von Items

Wenn zwei Items kombiniert werden, etwa Stachel und Seil zum Grapple, sollen beide Items vergrößert und mittig im Vordergrund vor der Kamera gezeigt werden.

Die Items ziehen sich zusammen, vermischen sich und drehen sich immer schneller. Durch die zunehmende Drehung und die Zentrifugalwirkung entsteht ein Atom. Das Atom wird größer, bis das neue Item daraus hervorspringt.

Beispiel: Stachel + Seil = Grapple.

## 6. Leuchtende Hand des Roboterarms

Die Hand des Roboterarms soll gelb leuchten, wenn sie den Daumen nach oben zeigt.

Alle Werte im Debug-Menü einstellbar.
