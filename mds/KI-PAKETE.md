# KI-Pakete für externe Agenten

Wunsch „packe KI-PLAN N als RAR“: nichts ermitteln, nur vom Projektstamm aus

```powershell
py -3 Tools/pack_ki_plan.py 2 3
```

Erzeugt `KI-PLAN02.rar` und `KI-PLAN03.rar` im Projektordner (nicht versioniert) samt Auftragsdatei. Dateiauswahl und Auftragstext stehen im Skript. Es packt fast das ganze Projekt ohne Builds und Caches.

## Ergebnisse zurückholen

- Nacheinander: Ergebnis entpacken, prüfen, committen, erst dann das nächste Paket packen.
- Parallel vom selben Stand: nicht übereinander entpacken. Jedes Ergebnis auf einem eigenen Branch ab dem Ausgangsstand einspielen und mit Git zusammenführen.
- `.bytes` und `.blend` lassen sich nicht zusammenführen: aus den Blender-Skripten neu erzeugen.
- [[KI-PLAN-03]] vor [[KI-PLAN-04]] (gleiches Flugzeugmodell).
