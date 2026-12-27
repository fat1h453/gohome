# Vorschläge

**Alles hier ist optional** und nicht Teil des beschlossenen Umfangs. Umsetzung nur nach Zustimmung.

## Technik

- **V-01** Teilweise umgesetzt: `FernSoak.Run` spielt viele Seeds mit zufälligen Eingaben durch. Offen (optional) ist die Prüfung, ob jeder Questort zu Fuß erreichbar ist.
- **V-02** Umgesetzt: Alle Debug-Werte stehen in einer Liste (`Tools()` in `Debug/Fernlicht.Tools.cs`).
- **V-03** Umgesetzt: Sammelzeichnen für Weltobjekte, Wetter auf der Grafikkarte, Schneeflocken werfen keinen Schatten mehr.
- **V-04 (optional)** Collider aus `BuildWorldBodies` entfernen oder nur im Editor erzeugen, da die Spiellogik sie nicht nutzt.
- **V-05 (optional)** Spielstand als Datei statt in der Registry. Das erleichtert Steam Cloud und Sicherungen.
- **V-06 (optional)** Eine eigene Schriftdatei mitliefern, damit Windows und Proton gleich aussehen.
- **V-07 (optional)** Toten Code entfernen: Stufe 1/2 in `Impact`, `laserPower`, `Restore`, `Volume`, ungenutzte Namenslisten und Haar-Meshes.

## Spiel und Bedienung

- **V-08** Umgesetzt: Options > Display > "Reduce camera motion".
- **V-09 (optional)** Kurzer Text zum aktuellen Questziel, etwa in der Statistikprojektion.
- **V-10 (optional)** Aktuellen Seed im Pausemenü anzeigen und kopierbar machen.
- **V-11 (optional)** Flachere Fähigkeitskurve, zum Beispiel Faktor 1,6 statt 3.
- **V-12** Teilweise umgesetzt: Die Tasten für V-tistics und Respawnkanister stehen unter Options > Controls. Offen (optional) sind die übrigen Tasten und die Controllerbelegung.
- **V-13** Umgesetzt: Sprechblasen sind Text. Alle Texte stehen in `UI/Fernlicht.Texts.cs` und sind im Debug-Menü änderbar.
- **V-14** Umgesetzt: Tierlaute kommen räumlich aus der Richtung des Tiers.
- **V-15** Teilweise umgesetzt: Ein getragener oder platzierter Respawnkanister rettet die Figur ohne Verlust. Offen (optional): Ohne Kanister nach dem Tod an der Absturzstelle mit Verlust eines Teils des Fortschritts weiterspielen, statt alles zu löschen.
- **V-16 (optional)** Knopf "Load last save" auf dem Todesbildschirm und im Pausemenü. Nach dem Tod umgesetzt (R-14), offen ist das Pausemenü.
- **V-17 (optional)** Teilweise umgesetzt: Nach dem Intro sagt ein Hinweis, dass nichts von selbst gespeichert wird. Offen: Hinweis vor "Quit Game" und vor allem vor "Restart Game" (löscht den Spielstand), wenn seit dem letzten Speichern Fortschritt dazugekommen ist.
- **V-18 (optional)** Den Begleiter im Kampf halb durchsichtig zeichnen, wenn er zwischen Kamera und Figur steht.
- **V-19 (optional)** Auch die Farbe der Stiefel im Figureneditor wählbar machen.
- **V-20 (optional)** V-16 ist zum Teil erledigt: Nach dem Tod lädt der letzte Spielstand. Ein Knopf dafür im Pausenmenü fehlt noch.
- **V-21 (optional)** Für die spätere Freundschaft: Ein besiegtes Tier könnte beim Auftauchen vorsichtig schauen, statt sofort wieder anzugreifen. `BurrowOf` und `PoseFear` sind dafür vorbereitet.
- **V-22 (optional)** Rucksack-Upgrade als Fund oder Questbelohnung, das den Danger Glow einschaltet.
- **V-23 (optional)** Aufgaben im Ritter-Universum, zum Beispiel ein Übungskampf mit den Echsen oder ein Zielschießen mit den Büffeln.
- **V-24 (optional)** Den Drachen später mit einem Ruf selbst holen können.
- **V-25 (optional)** Beim Laden eines Spielstands wacht die Figur auf und steht auf, passend zum Schlafenlegen beim Beenden.
- **V-26 (optional)** Das UFO nach dem Heimflug behalten und mit ihm später Gorillaplanet oder Burg wieder besuchen.
- **V-27 (optional)** Teilweise umgesetzt: Der Diamant entsteht beim Erfinder-Affen. Offen: Übergabe an den König, Befreiung des Inuit, Rückkehr ins Iglu.
- **V-28 (optional)** Schildkrötenschild auch gegen Raketen der Wespen und Kanonenkugeln einsetzen.
