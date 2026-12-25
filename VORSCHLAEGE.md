# Vorschläge

**Alles hier ist optional** und nicht Teil des beschlossenen Umfangs. Umsetzung nur nach Zustimmung.

## Technik

- **V-01 (optional)** Seed-Massentest als Headless-Aufruf: viele Seeds erzeugen und Ankerabstände, Erreichbarkeit der Questorte und Platzierungen prüfen. Sichert alle weiteren Weltänderungen ab.
- **V-02 (optional)** Debug-Werte aus einer einzigen Tabelle mit Name, Schlüssel, Bereich, Einheit und Standard erzeugen. Heute steht jeder Wert an bis zu sechs Stellen; B-02 und B-08 sind Folgen davon.
- **V-03 (optional)** GPU-Instancing für Gras, Farne und Wetterpartikel, Schneeflocken nicht mehr in den Schattenpass.
- **V-04 (optional)** Collider aus `BuildWorldBodies` entfernen oder nur im Editor erzeugen, da die Spiellogik sie nicht nutzt.
- **V-05 (optional)** Spielstand als Datei statt in der Registry. Das erleichtert Steam Cloud und Sicherungen.
- **V-06 (optional)** Eine eigene Schriftdatei mitliefern, damit Windows und Proton gleich aussehen.
- **V-07 (optional)** Toten Code entfernen: Stufe 1/2 in `Impact`, `laserPower`, `Restore`, `Volume`, ungenutzte Namenslisten und Haar-Meshes.

## Spiel und Bedienung

- **V-08 (optional)** Schalter "Reduzierte Bewegung". Das Feld `mild` schaltet Kamerawackeln, Neigung und Rückstoß bereits ab, ist aber nirgends einstellbar.
- **V-09 (optional)** Kurzer Text zum aktuellen Questziel, etwa in der Statistikprojektion.
- **V-10 (optional)** Aktuellen Seed im Pausemenü anzeigen und kopierbar machen.
- **V-11 (optional)** Flachere Fähigkeitskurve, zum Beispiel Faktor 1,6 statt 3.
- **V-12 (optional)** Tasten- und Controllerbelegung in den Optionen statt nur einer Taste im Debug-Menü.
- **V-13 (optional)** Sprechblasen als echter Text statt als Bilder. Das macht Übersetzungen und skalierbare Schrift möglich.
- **V-14 (optional)** Tierlaute räumlich abspielen, damit Gefahr nachts aus einer hörbaren Richtung kommt.
- **V-15 (optional)** Nach dem Tod an der Absturzstelle mit Verlust eines Teils des Fortschritts weiterspielen, statt alles zu löschen.
