# KI-PLAN4 – Tiere, Verhalten und Besiegen

Lies vor der Umsetzung die Kontextdatei CLAUDE.md. Alle neuen Werte und Funktionen sollen im Debug-Menü konfigurierbar sein.

## Bewegungen und Angriffsanimationen

Das Ende der Angriffsanimationen wirkt zu abrupt. Beim finalen Schlag werden Frames übersprungen. Verfeinere die Animationen, damit der letzte Schlag vollständig und flüssig aussieht.

Beim Angreifen sollen alle Tiere deutlich bedrohlicher aussehen. Ihre aktuelle Darstellung wirkt dabei zu freundlich.

## Affen

Affen sollen nicht mehr nur herumlaufen. Sie klettern an Bäumen und schwingen an Lianen von Baum zu Baum. Sie können auch kopfüber mit dem Schwanz an Ästen hängen. Im Angriffsbereich greifen sie den Spieler weiterhin an.

## Krabben und Papageien

Im Wasserbiom sollen Krabben beim Umzingeln des Spielers aus dem Boden herausbuddeln. Sie dürfen beim Betreten des Bioms nicht plötzlich aus dem Nichts erscheinen.

Papageien sollen neben dem Fliegen auch auf Ästen verweilen.

## Dropped Items

Jedes von einem Tier gedroppte Item soll in der Luft rotieren, schwanken und leuchten.

Jedes Item, das ein Tier droppen kann, soll bereits am lebenden Tier erkennbar sein. Je Item trägt zunächst nur ein Tier dieses Item, da aktuell keine mehrfach benötigten Items vorgesehen sind. Das Respawn-Item ist ausgenommen und bleibt am Tier unsichtbar.

## Besiegen und Wiedererscheinen

Ersetze die bisherige Darstellung des Todes von Tieren vollständig durch das Besiegen. Ein besiegtes Tier rennt ein Stück vom Spieler weg und bohrt sich in den Boden.

Die bisherige Respawn-Logik bleibt erhalten. Das Tier erscheint jedoch nicht plötzlich, sondern bohrt sich an einer zufälligen Position innerhalb seines Bioms wieder nach oben.

Für das Ein- und Ausgraben ist eine neue Animation und Darstellung erforderlich. Jedes Tier formt seinen Unterkörper zu einem futuristischen Bohrer und gräbt sich damit ein oder aus. Der Boden sieht danach wieder aus wie zuvor. Veränderungen sind nur während des Bohrens sichtbar.

Der Bohrklang soll zum Biom passen. Das Bohren im Schnee klingt beispielsweise anders als das Bohren im Laub.

Die Gestaltung soll einen späteren Wendepunkt vorbereiten. Die Tiere waren verängstigt und keine eigentlichen Feinde. Langfristig soll sich eine Freundschaft entwickeln.

## Tiere, die nur nachts erscheinen

### Herbstbiom

Eine Eule mit Gummifüßen erscheint nachts. Sie greift an, indem sie ihre Beine gummiartig ausstreckt und den Spieler tritt.

### Dschungelbiom

Eine Riesenschnecke mit vier Reifen als Antrieb erscheint nachts. Sie kann driften und den Spieler überrollen. Auch nach der friedlichen Rückkehr des Spielers in den Dschungel bleibt sie feindlich.

### Winterbiom

Ein Jeti bewegt sich auf einem schwebenden Skateboard. Beim Angriff streckt er beide Arme aus und dreht seine Hände wie Kreissägenblätter.

### Wasserbiom

Ein Königstintenfisch trägt einen Monitor auf dem Kopf, auf dem ein digital animierter Tintenfischkopf zu sehen ist. Er bewegt sich hüpfend fort und erzeugt mit seinem Zepter viele Blubberbläschen, die den Spieler verfolgen und Schaden verursachen.

## Inuit bei Nacht

Der Inuit schläft nachts in seinem Iglu. Die Tür ist verschlossen. Von dort sind nur Schlafgeräusche zu hören. Dazu erscheint der Text „zZzZzZz“.
