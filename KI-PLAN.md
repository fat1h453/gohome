# KI-Plan für das Unity-Spiel Go Home

Lies vor der Umsetzung die Kontextdatei CLAUDE.md. Die weiteren Teilpläne stehen in KI-PLAN2.md bis KI-PLAN4.md.

## Eisbanane

Der besiegte Tintenfisch soll die Eisbanane wie ein besiegter Ritter übergeben. Er geht auf die Knie und streckt dem Spieler die Eisbanane mit beiden Händen entgegen. Nähert sich der Spieler, hebt er sie automatisch auf. Danach bohrt sich der Tintenfisch in den Boden. Nach Ablauf seiner Respawn-Zeit bohrt er sich wieder nach oben.

## Respawn-Item und Drop-Wahrscheinlichkeiten

Erweitere den Debug-Bereich „Respawn Item“ um eine Drop-Wahrscheinlichkeit für Nachtgegner.

Im Bereich „Animals“ sollen sich für jedes Tier die Drop-Wahrscheinlichkeit am Tag und die Drop-Wahrscheinlichkeit bei Nacht einzeln einstellen lassen. Diese Werte überschreiben für das jeweilige Tier die globalen Einstellungen aus „Respawn Item“.

## Intro und Spielende

Zeige nach dem Intro folgende Meldung an.

> Your journey won't save automatically. Why would it? It's your journey.

Bei „Quit Game“ zieht die Figur ihren Rucksack wieder an und legt sich schlafen. Beim nächsten Spielstart wird der zuletzt gespeicherte Spielzustand geladen.

## Kombination von Items

Wenn zwei Items kombiniert werden, sollen beide vergrößert und mittig im Vordergrund vor der Kamera erscheinen. Zeige, wie sie sich vermischen, zusammenziehen und immer schneller drehen. Durch die Zentrifugalwirkung entsteht ein Atom.

Das Atom wird größer, bis das neue Item daraus hervorspringt. Ein Beispiel ist die Kombination aus Stachel und Seil zum Grapple.

## Roboterarm

Die Hand des Roboterarms soll gelb leuchten, wenn sie den Daumen nach oben zeigt.

## Ausrüstung und Anzeige

- Besitzt der Spieler den Snowball Glove, trägt ihn aber gerade nicht, hängt er rechts seitlich an der Hose.
- Im Ritteruniversum sendet die Rucksackantenne keine Signale mehr.
- Jede neue Level-Kategorie soll im Vtistics-Menü die vorhandene digitale Schrift verwenden. Das gilt auch für den Jump Boost.

## Eidechsen und Elfen

Die Eidechsen sollen sich ruckartig bewegen, mit schnellen Richtungswechseln ähnlich wie in der Tierwelt.

Die Elfen sollen fliegen und dafür Feenflügel erhalten. Je zwei halten gemeinsam einen Kamin und fliegen dem Spieler links beziehungsweise rechts hinterher. Passe die Debug-Menüoptionen entsprechend an.

## Debug-Menü

Alle Werte sollen im Debug-Menü konfigurierbar sein.

## Freundliche Dschungeltiere

Sobald die Dschungeltiere keine Feinde mehr sind, sollen sie sich jedes Mal freuen, wenn der Spieler an ihnen vorbeiläuft. Zeige ihre Freude durch passende Animationen und Geräusche.

Der Radius, in dem die Tiere den Spieler bemerken und reagieren, sowie weitere Werte dieses Verhaltens sollen jederzeit im Debug-Menü konfigurierbar sein.
