# KI-Plan für das Unity-Spiel Go Home

## 1. Geh- und Laufanimationen

Überarbeite die Geh- und Laufanimationen. Die Beine wirken beim Hin- und Herlaufen zu magnetisch. Korrigiere die Animationen, damit die Bewegungen natürlicher wirken.

## 2. Neues Item: Respawnkanister

Beim Töten von Feinden besteht eine einstellbare Wahrscheinlichkeit, ein neues Item namens **Respawnkanister** zu erhalten. Die Drop-Wahrscheinlichkeit soll im Debug-Menü konfigurierbar sein.

### Platzierung und Funktionsweise

- Das Item kann mit der Taste `R` auf der Karte platziert werden.
- Die Taste soll in den Optionen konfigurierbar sein.
- Der Platzierungsort wird im Kompass markiert.
- Besitzt der Spieler bereits einen Respawnkanister, kann kein weiterer gedroppt werden.
- Das Item ist einmal verwendbar.
- Nach der Platzierung kann erneut ein Respawnkanister von Feinden gedroppt werden.
- Wird ein weiterer Respawnkanister platziert, verschwindet der vorherige. Nur die neue Platzierung bleibt aktiv.

### Aussehen und Animation

Das Item ist ein knallgelber Seestern mit lilanen Punkten und zwei übereinander angeordneten kleinen Propellern auf seinem Kopf.

- Solange der Seestern eingesammelt, aber noch nicht platziert wurde, schwebt er im Kleinformat rechts neben dem HP-Rucksack hinter dem Spieler her, ähnlich wie ein kleines Haustier.
- Bei der Platzierung wächst der Seestern auf seine volle Größe und positioniert sich am gewählten Spawnpunkt.
- Im platzierten Zustand dreht er sich kontinuierlich wie ein Windrad.
- Befindet sich der Spieler in seiner Nähe, richtet sich der Seestern zu ihm aus und winkt ihm zu.

### Debug-Menü

Alle Werte des Respawnkanisters sollen unter einem eigenen Menüpunkt namens **„Respawn Item“** konfigurierbar sein, darunter:

- Drop-Wahrscheinlichkeit
- Größe im Kleinformat
- Größe im platzierten Zustand
- Erkennungsradius des Spielers
- Radius für das Ausrichten zum Spieler
- Radius für das Zuwinken

### Respawn-Verhalten

Der platzierte Seestern dient als mobiler Respawn-Helfer.

Stirbt der Spieler an irgendeinem Ort auf der Karte, während ein Seestern platziert ist, läuft folgende Sequenz ab:

1. Der Seestern fliegt zum Spieler.
2. Er hebt den Spieler mithilfe eines Gravitationseffekts an.
3. Er transportiert den Spieler zurück zum Platzierungsort.
4. Anschließend verabschiedet er sich mit einer Umarmung und einem Winken.
5. Er fliegt dauerhaft davon.

Danach benötigt der Spieler einen neuen Respawnkanister für einen weiteren Respawn.

## 3. Sounds im Herbstbiom

Füge im Herbstbiom zusätzliche Geräusche für Laubblätter hinzu. Berücksichtige diese insbesondere bei den Schrittsounds, damit das Laufen auf Laub hörbar ist.

## 4. Atmungskanister im Debug-Menü

Erweitere das Debug-Menü um eine Einstellung für die Häufigkeit der Atmungskanister.

## 5. Dialogtexte im Debug-Menü

Ermögliche es, sämtliche Dialogtexte direkt im Debug-Menü zu bearbeiten. Dazu gehören:

- Der Text für „Restart Game“
- Die Dialoge zwischen dem Spieler und dem Inuit
- Sämtliche Feedback-Dialoge
- Alle weiteren Dialog- und Anzeigetexte

## 6. Neue Tiere und Anpassungen der Tierwelt

### Herbstbiom

Füge einen Braunbären hinzu, der chromfarbene Schuhe trägt.

### Winterbiom

Der Eisbär trägt chromfarbene Schlagringe mit Flammeneffekten.

### Wüstenbiom

Füge neue Wespen mit Düsenantrieb hinzu, die winzige Raketen abschießen können.

### Debug-Menü

Alle Werte der neuen und angepassten Tiere sollen wie bei den übrigen Tieren jederzeit im Debug-Menü konfigurierbar sein.
