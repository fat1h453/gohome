# KI-Plan: Fernlicht / Go Home

## Zielbild

Das bestehende Unity-Spiel wird in kleinen, nachvollziehbaren Schritten zu einem stimmigen Cozy-Survival-Abenteuer mit retro-futuristischem Stil weiterentwickelt. Der Dschungel bleibt Zentrum der Welt und Startpunkt; die prozedurale Welt, der Seed-Workflow, die verbundenen Routen sowie vorhandene Kernmechaniken werden zuerst verstanden und bei jeder Änderung erhalten oder bewusst verbessert.

**Leitplanken:** tagsüber warm, einladend und erkundungsfreundlich; nachts stiller, spannungsvoller und gefährlicher. Jedes Biom erhält eine eigene Farbwelt, Atmosphäre, Audioidentität, Partikel, Wetter- und Bildschirm-Effekte. Neue Inhalte sollen handgestaltet wirken und die bestehende visuelle Sprache weiterführen, statt generische Asset-Optik zu übernehmen.

## Arbeitsweise

1. Unity-Arbeit erfolgt im Headless-Modus, soweit Editor- und Build-Aufgaben das zulassen. Änderungen an Szenen, Assets und Skripten müssen sich reproduzierbar ausführen lassen; Logs und Build-Ergebnisse werden dokumentiert.
2. Vor Umbauten den Projektaufbau, Szenen, Skripte, Generierung, Seeds, Biome, Player- und Kampfmechaniken, UI, Audio sowie vorhandene Debug-Werkzeuge inventarisieren. Bestehende Abhängigkeiten und invarianten Routenkonfigurationen festhalten.
3. Änderungen in kleine Phasen mit klaren Abnahmepunkten aufteilen. Bestehende Spielstände und Seed-Replays soweit möglich kompatibel halten; notwendige Migrationen dokumentieren.
4. Modelle und Animationen anhand der tatsächlich verwendeten Blender-Version und Unity-Pipeline prüfen. Nur sinnvoll aktualisieren; Quellen, Exporte, Rigging, Maßstab, Materialien, Kollisionen und Lizenzen beachten.

## Umsetzungsphasen

### 1. Bestand und Kernlogik erfassen

- Einstiegsszene und Laufzeitpfade, Plattformen und Build-Konfiguration dokumentieren.
- Weltgenerierung, Dschungel-Zentrum, Positionsrotation der Außenregionen, Seed-Steuerung und zusammenhängende Traversal-/Grapple-Routen nachvollziehen.
- Kernmechaniken, Player-Zustände, Gegnerverhalten, Progression, Speichern/Laden, Debug-Menüs und vorhandene Audio-/FX-Systeme inventarisieren.
- Ergebnisse als Fakten, offene Fragen und Risiken in den Begleitdokumenten festhalten.

### 2. Startbildschirm und Präsentation

- Den Unity-Standardhinweis „Made with Unity“ entfernen, sofern er aus einer konfigurierbaren Unity-Branding-Einstellung stammt.
- Einen eigenen Introscreen mit **„Made with fantasy by FT <3“** gestalten. Er soll zum Spiel passen, lesbar sein und den Start nicht unnötig verzögern.
- Prüfen, ob Plattformregeln oder Unity-Lizenz-/Build-Einstellungen eine Einschränkung darstellen; Abweichungen vor Umsetzung dokumentieren.

### 3. Biome, Welt und Audio

Die bisherige Biome-Funktion und ihre Positionen zuerst verstehen. Bestehende Regionen nicht isoliert ersetzen, wenn dadurch Weltverbindungen, Seeds oder Quests brechen. Alle Biome erhalten stimmige Ambient-Schichten, passende Tiere, Wetter, Partikel und subtile Screen-Effekte. Sounds werden räumlich und dynamisch gemischt; lange/konstante Wetterbetten dürfen wichtige Spielsignale nicht verdecken.

| Biom | Audio- und Ambiente-Motive | Visuelle Richtung / Gameplay-Stimmung |
|---|---|---|
| Dschungel | Bäume, Lianen, Ranken, knackende Stöcke, Affen, Grillen, Eidechsen, Papageien | Üppig, feucht, lebendig; gefilterte Lichtstrahlen, Blätter, Nebel und dichteres Ambiente. Tagsüber neutral-cozy, nachts unruhiger und bedrohlicher. |
| Herbst | Herbstbäume, Wind, Blätter, Ahorn, Vögel, Holz, Eichhörnchen, Füchse, Bienen | Warme Kupfer-/Goldtöne, fallendes Laub, weiches Licht und gelegentliche Böen; ruhig und entspannt. |
| Schnee | Starker Schneefall, anhaltender Windsturm, Schnee unter den Füßen, Wölfe, Lawinenhunde, Huskys, Pfeifen, Kälte, Eisbären | Kühle Sicht, Schneetreiben, Atemdunst, Windschleier und gedämpfte Fernsicht; deutliche Kältewirkung ohne Spielbarkeit zu verlieren. |
| Wasser | Dauerregen, Nässe, Teiche, Wasserfälle, Krabben, Haie, Plätschern, Blitze, Donner | Regen auf Oberflächen, Pfützen/Teiche, Spritzer, Gischt, Reflexionen und gelegentliche Blitzbeleuchtung. |
| Wüste | Enorme Hitze, Brennen/Flimmern, Skorpione, Schlangen, Steppenläufer, Feuer-Dinos | Hitzeflimmern, Staub, harte Sonne, trockene Farbpalette und sichtbare Hitzebelastung. Feuer-Dinos als klar erkennbare, stilisierte Kreaturen gestalten. |

- Tiere und Umgebungsmodelle vollständig neu gestalten, in Silhouette, Material und Detailgrad auf das retro-futuristische Motto abstimmen.
- Partikel und Bildschirm-Effekte je Biom konfigurieren und hinsichtlich Lesbarkeit, Leistung und Barrierearmut begrenzen.
- Tageszeitabhängige Audio-Mischung vorsehen: tagsüber cozy Hintergrundmusik; nachts Musik stark reduzieren oder Stille, mit sparsam gesetzten bedrohlichen Umgebungsgeräuschen.

### 4. Modelle und Animationen

- Blender-Dateien, verwendete Blender-Version, Exportformate und Unity-Kompatibilität erfassen. Updates nur dort durchführen, wo sie den Workflow, Rig oder Ergebnis verbessern.
- Neue Modelle im Stil „retro-futuristisch“ entwickeln, mit bewussten Formen, Materialien und handwerklichen Details. Alte Modelle erst nach geprüftem Ersatz vollständig austauschen.
- Animationen für Bewegung, Interaktion, Kampf und Kreaturen überarbeiten: glaubwürdige Bewegung mit cozy Lesbarkeit, biome- und zustandsabhängigen Variationen.
- Beispiele: neutral im Dschungel, Schwitzen/Hitze-Reaktion in der Wüste, Zittern und Atemdunst im Winter, entspanntere Haltung im Herbst; aufgebrachte Reaktion im Dschungel nur als eindeutig eigener Gameplay-Zustand.
- Übergänge, Animation Events, Hitboxen, Root Motion und Performance prüfen, damit die Darstellung keine Mechanik verfälscht.

### 5. Tag-/Nacht-System und Gefahr

- Einen nachvollziehbaren Tag-/Nachtzyklus mit passenden Licht-, Farb-, Audio- und Spawn-Parametern integrieren.
- Tagsüber stärkere Cozy- und Erkundungsstimmung; nachts ruhigere Audiofläche, mehr Spannung und klar lesbare Gefahrenhinweise.
- Alle Tierarten dürfen den Spieler angreifen. Aggressivität und Stärke steigen nachts anhand konfigurierbarer Werte; Telegraphe, Reichweiten und Reaktionszeiten bleiben fair und verständlich.
- Balancing über Debug-Konfiguration ermöglichen und Schwierigkeitskurve dokumentieren.

### 6. Rucksack-Gerät und HUD

- Den Rucksack in ein retro-futuristisches Rückengerät umgestalten, passend zur bestehenden Welt und mit klarer Lesbarkeit in der Spielkamera.
- HP-Kugel-Indikator und Level-up-Anzeige beibehalten; Material, Symbole, Feedback und Animationen verfeinern.
- Zustandswechsel (Schaden, Heilung, Level-up) mit lesbaren, kurzen Animationen und passenden Audio-/Lichteffekten vermitteln.

### 7. UI, Optionen und Debug-Menü

- Alle UI-Elemente visuell auf Spielwelt, Retro-Futurismus und Biome abstimmen.
- Layouts auf unterschiedliche Auflösungen und Seitenverhältnisse skalieren; Mindestgrößen, Safe Areas, Textlesbarkeit und Eingabegeräte berücksichtigen.
- Jedes UI-Element einzeln in den Optionen konfigurierbar machen, soweit sinnvoll: Sichtbarkeit, Größe/Skalierung, Position bzw. Anordnung, Transparenz und relevante Anzeigeoptionen. Einstellungen speichern und zurücksetzen lassen.
- Vorhandenes Debug-Menü als Ausgangspunkt verwenden und feiner gliedern. Alle Gameplay- und Balancing-Werte sollen konfigurierbar sein; Wertebereiche, Einheiten, Presets und Reset-Verhalten sichtbar machen.
- Debug-Menü verschiebbar und in Transparenz einstellbar gestalten. Live-Änderungen sollen unmittelbar sichtbar sein; Änderungen klar zwischen temporär und gespeichert unterscheiden.

### 8. Qualitätsprüfung und Fehlerbehebung

- Projekt nach Fehlern in Unity-Skripten, Szenen, Prefabs, Referenzen, Audio, Animationen, UI, Weltgenerierung und Builds durchsuchen.
- Gefundene Probleme mit Reproduktionsschritten, Auswirkung, Priorität und Lösungsvorschlag im Bugfix-Dokument festhalten. Nur bestätigte Befunde als Bugs markieren; offene Vermutungen in „Potenzielle Probleme“ erfassen.
- Build-/Editor-Logs und manuelle Prüfergebnisse nachvollziehbar zuordnen. Keine Änderung gilt als fertig, wenn Kernmechaniken oder Weltverbindungen unbeabsichtigt ausfallen.

## Begleitdokumente

- [Bugfix-Dokument](BUGFIXES.md): bestätigte Fehler, Reproduktion, Priorität und Fix-Status.
- [Rückfragen](RUECKFRAGEN.md): Entscheidungen, die für sichere Umsetzung noch geklärt werden müssen.
- [Vorschläge](VORSCHLAEGE.md): optionale Verbesserungen und Erweiterungen.
- [Potenzielle Probleme](POTENZIELLE-PROBLEME.md): Risiken, Abhängigkeiten und noch nicht bestätigte Problemstellen.

## Abnahme auf hoher Ebene

- Das Spiel startet mit eigener FT-Introsequenz und ohne Unity-Standardhinweis.
- Seed-Generierung, Dschungelzentrum, Weltverbindungen und Kernmechaniken bleiben intakt.
- Jedes Biom ist durch Audio, Tiere, Ambiente und Effekte eindeutig unterscheidbar.
- Tag und Nacht verändern Atmosphäre und Gegnerverhalten spürbar und fair.
- Modelle und Animationen wirken zusammenhängend, lesbar und bewusst gestaltet.
- UI skaliert auf relevanten Auflösungen; Optionen und Debug-Werte sind verständlich bedienbar.
- Fehler, offene Entscheidungen und Risiken sind in den verlinkten Dokumenten nachvollziehbar.
